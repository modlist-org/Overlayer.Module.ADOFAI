using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Overlayer.Module.ADOFAI.Tests;

public sealed class PatchRegistrationTests {
    private static string SourceDir([CallerFilePath] string file = "")
        => Path.Combine(Path.GetDirectoryName(file), "..", "ADOFAI");

    internal static IEnumerable<string> PatchSources()
        => Directory.GetFiles(Path.Combine(SourceDir(), "Patch"), "*.cs").Select(File.ReadAllText);

    // An unregistered patch is silent at runtime: NeedsPatch cannot find it, so its tags just stay at 0.
    [Fact]
    public void EveryPatchClass_IsRegisteredAndRemovedInCore() {
        string core = File.ReadAllText(Path.Combine(SourceDir(), "Core.cs"));
        var patches = PatchSources()
            .SelectMany(s => Regex.Matches(s, @"class (SP_\w+)\("))
            .Select(m => m.Groups[1].Value)
            .ToArray();

        Assert.NotEmpty(patches);
        Assert.All(patches, p => Assert.Contains($"SafePatchController.Add(new {p}(", core));
        Assert.All(patches, p => Assert.Contains($"typeof(Patch.{p})", core));
    }
}
