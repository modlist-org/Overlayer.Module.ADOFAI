using Overlayer.Module.ADOFAI.IO.File;
using Overlayer.Patch.Lazy;
using Overlayer.Tag.Core;
using System;

namespace Overlayer.Module.ADOFAI.Tag.Gameplay;

public static class Status {
    private static object Controller => GameAccess.Controller.Get(null);

    [Tag(Desc = "Speed trial pitch")] public static double SpeedPitch => GameAccess.CurrentSpeedTrial.Get(null);
    [Tag(Desc = "Playing")] public static bool IsPlaying => Overlayer.ModuleAPI.PlaybackState.IsPlaying;
    [Tag(Desc = "Paused")] public static bool IsPaused => Overlayer.ModuleAPI.PlaybackState.IsPaused;
    [Tag(Desc = "Difficulty (localized)")] public static string Difficulty
        => LocalizedDifficulty(GameAccess.DifficultyName);
    [Tag(Desc = "Difficulty (raw)")] public static string DifficultyRaw
        => GameAccess.DifficultyName;

    [Tag(Desc = "Playing started")] public static bool IsStarted
        => Controller is { } controller && GameAccess.CurrentSeqID.Get(controller) > GameAccess.CheckpointNum.Get(null);
    [Tag(Desc = "Autoplay enabled")] public static bool IsAutoEnabled => GameAccess.RDAuto.Get(GameAccess.RDData.Get(null));
    [Tag(Desc = "Practice mode enabled")] public static bool IsPracticeModeEnabled
        => GameAccess.PracticeMode.Get(null) || GameAccess.RDPractice.Get(GameAccess.RDData.Get(null));
    [Tag(Desc = "Old autoplay enabled")] public static bool IsOldAutoEnabled => GameAccess.RDOldAuto.Get(GameAccess.RDData.Get(null));
    [Tag(Desc = "No-fail enabled")] public static bool IsNoFailEnabled {
        get {
            var controller = Controller;
            if(controller != null) return GameAccess.NoFail.Get(controller);
            return GameAccess.UseNoFail.Get(null);
        }
    }
    [Tag(Desc = "Current tile is auto")] public static bool IsAutoTile {
        get {
            if(!Core.IsPlaying) return false;
            var floors = Progress.Floors();
            int idx = Progress.CurTile;
            return floors != null && idx >= 0 && idx < floors.Count && GameAccess.FloorAuto.Get(floors[idx]);
        }
    }
    [Tag(Desc = "Speed trial mode")] public static bool IsSpeedTrialEnabled => GameAccess.SpeedTrialMode.Get(null);
    [Tag(Desc = "Level editor open")] public static bool IsLevelEditor => GameAccess.IsLevelEditorFlag.Get(null);
    [Tag(Desc = "Official level")] public static bool IsOfficialLevel => GameAccess.IsOfficialLevelFlag.Get(null);
    [Tag(Desc = "In game world")] public static bool IsGameWorld {
        get {
            var conductor = GameAccess.Conductor.Get(null);
            return conductor != null && GameAccess.IsGameWorldFlag.Get(conductor);
        }
    }
    [Tag(Desc = "Attempts")] public static int Attempts => attempts.Value;
    private static readonly Sampled<int> attempts = new(ReadAttempts);
    private static readonly Sampled<bool> hasGameRecord = new(FileStore.HasGameRecord);

    // The save file lookups build several strings per read, and their values only move when a run starts.
    private sealed class Sampled<T>(Func<T> read) {
        private const int IntervalFrames = 10;
        private int frame = -IntervalFrames;
        private T value;

        public T Value {
            get {
                int now = UnityEngine.Time.frameCount;
                if(now - frame >= IntervalFrames) {
                    frame = now;
                    value = read();
                }
                return value;
            }
        }
    }

    private static int ReadAttempts() {
        var scnGame = GameAccess.Game;
        if(scnGame == null) {
            var c = Controller;
            var cond = GameAccess.Conductor.Get(null);
            bool official = c != null && cond != null
                && (GameAccess.SceneName.Get(null) ?? string.Empty).Contains("-")
                && !GameAccess.NoFail.Get(c)
                && GameAccess.IsGameWorldFlag.Get(cond);
            if(!official) return 0;
            return GameAccess.WorldAttemptsFn.TryInvoke(null, out object result, GameAccess.CurrentWorld.Get(c))
                && result is int count ? count : 0;
        }
        var editor = GameAccess.Editor;
        if(editor != null) return 0;
        var level = Song.Level();
        if(level == null) return 0;
        return GameAccess.CustomAttemptsFn.TryInvoke(null, out object custom, GameAccess.LevelHash.Get(level))
            && custom is int customCount ? customCount : 0;
    }
    [Tag(Desc = "Session attempts (volatile)")]
    [NeedsPatch(typeof(Patch.SP_SessionAttemptLoad), typeof(Patch.SP_SessionAttemptPlay))]
    public static int SessionAttempts => SessionAttemptState.Count;
    [Tag(Desc = "[File] Attempts")]
    [NeedsPatch(typeof(Patch.SP_FileAttemptLoad), typeof(Patch.SP_FileAttemptPlay))]
    public static int FileAttempts => FileStoreState.Current.Data.Attempts;
    [Tag(Desc = "[File] Attempts for a tile, current tile if -1")]
    [NeedsPatch(typeof(Patch.SP_FileAttemptLoad), typeof(Patch.SP_FileAttemptPlay))]
    public static int FileTileAttempts(int tile = -1)
        => FileStoreState.Current.Data.GetTileAttempts(tile < 0 ? Progress.CurTile : tile);
    [Tag(Desc = "Tile of the last fail (session)")]
    [NeedsPatch(typeof(Patch.SP_FailHistoryLoad), typeof(Patch.SP_FailHistoryRecord))]
    public static int LastFailTile => Patch.FailHistoryState.LastTile;
    [Tag(Desc = "Progress of the last fail (0-1, session)")]
    [NeedsPatch(typeof(Patch.SP_FailHistoryLoad), typeof(Patch.SP_FailHistoryRecord))]
    public static double LastFailProgress => Patch.FailHistoryState.LastProgress;
    [Tag(Desc = "Progress of the last fail (%, session)")]
    [NeedsPatch(typeof(Patch.SP_FailHistoryLoad), typeof(Patch.SP_FailHistoryRecord))]
    public static double LastFailProgressPercent => Patch.FailHistoryState.LastProgress * 100d;
    [Tag(Desc = "Total fails (session)")]
    [NeedsPatch(typeof(Patch.SP_FailHistoryLoad), typeof(Patch.SP_FailHistoryRecord))]
    public static int SessionFails => Patch.FailHistoryState.Count;
    [Tag(Desc = "Fails on a tile (session), current tile if -1")]
    [NeedsPatch(typeof(Patch.SP_FailHistoryLoad), typeof(Patch.SP_FailHistoryRecord))]
    public static int FailCountAtTile(int tile = -1)
        => Patch.FailHistoryState.GetTileFails(tile < 0 ? Progress.CurTile : tile);
    [Tag(Desc = "[File] Runs started from tile 0 that reached a tile, current tile if -1")]
    [NeedsPatch(typeof(Patch.SP_FileAttemptLoad), typeof(Patch.SP_FileAttemptPlay), typeof(Patch.SP_FileRunReach), typeof(Patch.SP_FileRunFail), typeof(Patch.SP_FileRunFail2), typeof(Patch.SP_FileRunWin))]
    public static int FileRunToHere(int tile = -1)
        => FileStoreState.Current.Data.GetReachCount(tile < 0 ? Progress.CurTile : tile);
    [Tag(Desc = "New map (no record)")]
    [NeedsPatch(typeof(Patch.SP_FileAttemptLoad), typeof(Patch.SP_FileAttemptPlay))]
    public static bool IsNewMap => !FileStoreState.Current.HasRecord && !hasGameRecord.Value;

    [Tag(Desc = "Last hit timing (ms)")]
    [NeedsPatch(typeof(Patch.SP_RecordTiming), typeof(Patch.SP_RevertToCheckpoint), typeof(Patch.SP_ResetTagState))]
    public static double TimingMs => !Core.IsPlaying ? double.NaN : GameplayState.Timing;
    [Tag(Desc = "Average hit timing (ms)")]
    [NeedsPatch(typeof(Patch.SP_RecordTiming), typeof(Patch.SP_RevertToCheckpoint), typeof(Patch.SP_ResetTagState))]
    public static double TimingAvgMs => !Core.IsPlaying ? double.NaN : GameplayState.TimingAverage;
    [Tag(Desc = "Timing Window Scale")] public static double MarginScale {
        get {
            if(!Core.IsPlaying) return double.NaN;
            return GameAccess.FloorMarginScale.Get(GameAccess.CurrFloor.Get(Controller), 1d);
        }
    }
    [Tag(Desc = "Timing Window Scale (%)")] public static double MarginScalePercent => MarginScale * 100d;

    private static string localizedName;
    private static int localizedLanguage;
    private static string localizedText;

    private static string LocalizedDifficulty(string name) {
        if(string.IsNullOrEmpty(name)) return string.Empty;
        int language = GameAccess.RDStringLanguage.Get(null);
        if(name == localizedName && language == localizedLanguage) return localizedText;
        // Not remembered when empty: the game may not have loaded its translations yet.
        if(!GameAccess.RDStringGet.TryInvoke(null, out object result, $"enum.Difficulty.{name}")
            || result is not string { Length: > 0 } text) {
            return name;
        }
        localizedText = text;
        localizedLanguage = language;
        localizedName = name;
        return text;
    }

    internal static class GameplayState {
        internal static double Timing;
        internal static double BestProgress;
        internal static int TimingCount;
        internal static double TimingSum;
        internal static double? DeathSongPosition;

        internal static void RecordTiming(double value) {
            Timing = value;
            TimingCount++;
            TimingSum += value;
        }

        internal static double TimingAverage => TimingCount == 0 ? 0 : TimingSum / TimingCount;

        // The game cleared its judgments: a level scene was loaded, or the editor started playing.
        internal static void Reset() {
            ResetTiming();
            DeathSongPosition = null;
            if(GameAccess.Editor != null) BestProgress = 0;
        }

        private static string bestLevel;

        // Every start and retry. Custom levels retry in place, without a Reset.
        internal static void StartRun() {
            DeathSongPosition = null;
            if(GameAccess.CheckpointNum.Get(null) == 0) ResetTiming();
            string level = GameAccess.LevelPath.Get(GameAccess.Game) ?? GameAccess.SceneName.Get(null);
            if(level == bestLevel) return;
            bestLevel = level;
            BestProgress = 0;
        }

        private static void ResetTiming() {
            Timing = 0;
            TimingSum = 0;
            TimingCount = 0;
        }
    }
}
