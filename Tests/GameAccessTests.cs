using Overlayer.Module.ADOFAI;
using Overlayer.Module.ADOFAI.Patch;
using Overlayer.Utility.Access;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;
using Xunit.Abstractions;

namespace Overlayer.Module.ADOFAI.Tests;

public sealed class GameAccessTests {
    private readonly ITestOutputHelper _output;

    public GameAccessTests(ITestOutputHelper output) {
        _output = output;
    }

    private static string _gameDir;
    private static Assembly _gameAssembly;
    private static readonly object _gate = new();
    private static bool _ready;
    private static string _skipReason;

    /// <summary>
    /// Every test class that touches GameAccess calls this first: a member looked up before the game is loaded
    /// stays missing, and one looked up during Init can deadlock with it.
    /// </summary>
    internal static void EnsureGame() {
        lock(_gate) {
            if(_ready) return;
            _ready = true;
            string managed = FindManagedDir();
            if(managed == null) {
                _skipReason = "game DLL not found (set GAME_MANAGED_DIR or check ADOFAI/Directory.Build.props)";
                return;
            }
            string dir = managed;
            AppDomain.CurrentDomain.AssemblyResolve += (_, args) => {
                string name = new AssemblyName(args.Name).Name + ".dll";
                string candidate = Path.Combine(dir, name);
                return File.Exists(candidate) ? Assembly.LoadFrom(candidate) : null;
            };
            string dll = Path.Combine(managed, "Assembly-CSharp.dll");
            if(!File.Exists(dll)) {
                _skipReason = $"Assembly-CSharp.dll not found in {managed}";
                return;
            }
            _gameDir = managed;
            _gameAssembly = Assembly.LoadFrom(dll);
            GameAccess.Init(_gameAssembly);
        }
    }

    private static string FindManagedDir() {
        string env = Environment.GetEnvironmentVariable("GAME_MANAGED_DIR");
        if(!string.IsNullOrEmpty(env) && Directory.Exists(env)) return env;
        string dir = AppContext.BaseDirectory;
        for(int i = 0; i < 8 && dir != null; i++) {
            foreach(string props in new[] { Path.Combine(dir, "Directory.Build.props"), Path.Combine(dir, "ADOFAI", "Directory.Build.props") }) {
                if(!File.Exists(props)) continue;
                string text = File.ReadAllText(props);
                string gamePath = Regex.Match(text, @"<GamePath[^>]*>(.*?)</GamePath>").Groups[1].Value;
                string gameData = Regex.Match(text, @"<GameData[^>]*>(.*?)</GameData>").Groups[1].Value;
                if(!string.IsNullOrEmpty(gamePath) && !string.IsNullOrEmpty(gameData)) {
                    string managed = Path.Combine(gamePath, gameData, "Managed");
                    if(Directory.Exists(managed)) return managed;
                }
            }
            dir = Directory.GetParent(dir)?.FullName;
        }
        return null;
    }

    [Fact]
    public void AllRegisteredMembers_ResolveAgainstRealGame() {
        EnsureGame();
        if(_gameAssembly == null) {
            _output.WriteLine($"SKIPPED: {_skipReason}");
            return;
        }

        var missing = new List<string>();
        foreach(var field in typeof(GameAccess).GetFields(BindingFlags.Public | BindingFlags.Static)) {
            object value = field.GetValue(null);
            var members = value is GameSingleton
                ? typeof(GameSingleton).GetFields(BindingFlags.NonPublic | BindingFlags.Instance).Select(f => f.GetValue(value))
                : [value];
            foreach(var member in members.OfType<SafeMemberBase>()) {
                if(!member.IsResolved) missing.Add($"{field.Name} -> {member.DisplayName}");
            }
        }

        Assert.True(missing.Count == 0,
            "Unresolved game members:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void HitMarginType_Resolves() {
        EnsureGame();
        if(_gameAssembly == null) {
            _output.WriteLine($"SKIPPED: {_skipReason}");
            return;
        }

        Assert.NotNull(GameAccess.HitMarginType);
        Assert.Equal(4, GameAccess.HitMarginIndex("XPerfect"));
        Assert.Equal(-1, GameAccess.HitMarginIndex("NoSuchMargin_xyz"));
        Assert.NotNull(GameAccess.ParseHitMargin("XPerfect"));
        Assert.Null(GameAccess.ParseHitMargin("NoSuchMargin_xyz"));
    }

    [Fact]
    public void AllPatchTargets_ExistInRealGame() {
        EnsureGame();
        if(_gameAssembly == null) {
            _output.WriteLine($"SKIPPED: {_skipReason}");
            return;
        }

        const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var targets = PatchRegistrationTests.PatchSources()
            .SelectMany(s => Regex.Matches(s, @"GetMethodSafe\(""(\w+)"", ""(\w+)""\)"))
            .Select(m => (type: m.Groups[1].Value, method: m.Groups[2].Value))
            .Distinct()
            .ToArray();

        Assert.NotEmpty(targets);
        Assert.All(targets, t => Assert.Contains(SafeAccess.FindType(t.type)?.GetMethods(bf) ?? [], m => m.Name == t.method));
    }

    [Fact]
    public void AllInputBlockTargets_ResolveAgainstRealGame() {
        EnsureGame();
        if(_gameAssembly == null) {
            _output.WriteLine($"SKIPPED: {_skipReason}");
            return;
        }

        var errors = new List<string>();
        var targets = InputBlockTargets.AsyncInputTargets
            .Append(InputBlockTargets.LegacyInputTarget)
            .Append(InputBlockTargets.InputKeysTarget)
            .Concat(InputBlockTargets.BoolBlockMethods)
            .Concat(InputBlockTargets.IntBlockMethods)
            .Concat(InputBlockTargets.Vector2BlockMethods)
            .Concat(InputBlockTargets.BlockMethods)
            .Concat(InputBlockTargets.DirectInputs);

        foreach(var target in targets) {
            var type = SafeAccess.FindType(target.TypeName);
            if(type == null) {
                errors.Add($"{target.TypeName}.{target.MethodName}: type not found");
                continue;
            }
            BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            if(target.AllowStatic) bf |= BindingFlags.Static;
            var matches = type.GetMethods(bf).Where(m => m.Name == target.MethodName).ToArray();
            if(matches.Length != 1) {
                errors.Add($"{target.TypeName}.{target.MethodName}: expected 1 match, found {matches.Length}");
            }
        }

        Assert.True(errors.Count == 0,
            "Invalid input block targets:\n" + string.Join("\n", errors));
    }
}
