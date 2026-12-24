using System;
using System.IO;
using System.Threading.Tasks;

namespace Overlayer.Module.ADOFAI.IO.File;

public sealed class FileStore(Func<string?> levelPath) {
    private const string FileName = "Overlayer_File.json";
    private const string LegacyFileName = "Overlayer_Attempts.json";

    public FileData Data { get; private set; } = new();
    public bool HasRecord { get; private set; }

    private string? loadedPath;

    /// <summary>
    /// Loads the open level's file unless it is loaded already. The level can change without a load being seen:
    /// the feature or Overlayer was off at the time, or the editor created or saved a level.
    /// </summary>
    public void EnsureLoaded() {
        if(GetPath(FileName) != loadedPath) Load();
    }

    private Task pendingSave = Task.CompletedTask;

    public void Load() {
        Flush();
        Data = new();
        HasRecord = false;
        string? path = GetPath(FileName);
        loadedPath = path;
        if(path != null && System.IO.File.Exists(path)) {
            try {
                Data.Deserialize(Newtonsoft.Json.Linq.JToken.Parse(System.IO.File.ReadAllText(path)));
                HasRecord = true;
            } catch {
                Data = new();
                HasRecord = false;
            }
        }
        if(!HasRecord) {
            string? legacy = GetPath(LegacyFileName);
            if(legacy != null && System.IO.File.Exists(legacy)) {
                try {
                    Data.Deserialize(Newtonsoft.Json.Linq.JToken.Parse(System.IO.File.ReadAllText(legacy)));
                    HasRecord = true;
                    Save();
                    Flush();
                    // A failed save only logs, so the old file stays until the new one is really there.
                    if(System.IO.File.Exists(path)) System.IO.File.Delete(legacy);
                } catch {
                    Data = new();
                    HasRecord = false;
                }
            }
        }
        if(!HasRecord && HasGameRecord()) {
            HasRecord = true;
        }
    }

    public void Save() {
        string? path = GetPath(FileName);
        // Never write one level's data into another level's folder.
        if(path == null || path != loadedPath) return;
        // Saves also happen mid-song, so only the copy is made on the game's thread. Chained to keep their order.
        var snapshot = Data.Copy();
        pendingSave = pendingSave.ContinueWith(_ => Write(path, snapshot), TaskScheduler.Default);
    }

    /// <summary>Waits until every save so far is on disk.</summary>
    public void Flush() => pendingSave.Wait();

    private static void Write(string path, FileData data) {
        try {
            using var text = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            using(var json = new Newtonsoft.Json.JsonTextWriter(text)) data.WriteTo(json);
            Replace(path, text.ToString());
        } catch(Exception e) {
            try { Core.Logger.Err($"[FileStore] Save failed: {e.Message}"); } catch { }
        }
    }

    // Writes beside the file and swaps it in, so quitting mid-save cannot leave half a file.
    // Overlayer's AtomicFile does this too, but Overlayer 5.10.0 and older do not have it.
    private static void Replace(string path, string text) {
        string temp = path + ".tmp";
        System.IO.File.WriteAllText(temp, text);
        try {
            if(System.IO.File.Exists(path)) System.IO.File.Replace(temp, path, null);
            else System.IO.File.Move(temp, path);
        } catch(IOException) {
            System.IO.File.WriteAllText(path, text);
            System.IO.File.Delete(temp);
        }
    }

    internal static bool HasGameRecord() {
        if(GameAccess.IsOfficialLevelFlag.Get(null)) {
            try {
                var controller = GameAccess.Controller.Get(null);
                int world = controller == null ? -1 : GameAccess.CurrentWorld.Get(controller, -1);
                if(world < 0) return false;
                return GameAccess.WorldAttemptsFn.TryInvoke(null, out object result, world)
                    && result is int count && count > 0;
            } catch {
                return false;
            }
        }
        var scnGame = GameAccess.Game;
        var level = scnGame == null ? null : GameAccess.GameLevelData.Get(scnGame);
        if(level == null) return false;
        string hash = GameAccess.LevelHash.Get(level);
        if(string.IsNullOrEmpty(hash)) return false;
        return GameAccess.CustomAttemptsFn.TryInvoke(null, out object attempts, hash)
            && attempts is int n && n > 0;
    }

    private string? GetPath(string fileName) {
        string? level = levelPath();
        string? dir = string.IsNullOrEmpty(level) ? null : System.IO.Path.GetDirectoryName(level);
        return string.IsNullOrEmpty(dir) ? null : System.IO.Path.Combine(dir, fileName);
    }
}

public static class FileStoreState {
    public static readonly FileStore Current = new(() => GameAccess.LevelPath.Get(GameAccess.Game));
}

public static class SessionAttemptState {
    public static int Count { get; private set; }

    public static void Reset() => Count = 0;
    public static void Increase() => Count++;
}
