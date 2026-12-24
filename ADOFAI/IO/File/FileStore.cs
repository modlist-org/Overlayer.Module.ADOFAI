using System;
using System.IO;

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

    public void Load() {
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
                    System.IO.File.Delete(legacy);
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
        try {
            System.IO.File.WriteAllText(path, Data.Serialize().ToString(Newtonsoft.Json.Formatting.None));
        } catch(Exception e) {
            try { Core.Logger.Err($"[FileStore] Save failed: {e.Message}"); } catch { }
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
