using Overlayer.Patch.Lazy;
using Overlayer.Tag.Core;
using Overlayer.Utility.Access;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Overlayer.Module.ADOFAI.Tag.Gameplay;

public static class Progress {
    private static object Controller => GameAccess.Controller.Get(null);

    internal static IList Floors() {
        var maker = GameAccess.LevelMaker.Get(null);
        return maker == null ? null : GameAccess.FloorList.Get(maker) as IList;
    }

    private static Type CheckpointType
        => _checkpointType ??= SafeAccess.FindType("ffxCheckpoint") ?? Type.GetType("ffxCheckpoint, Assembly-CSharp");
    private static Type _checkpointType;

    private static object checkpointFloors;
    private static int checkpointVersion;
    private static List<bool> checkpointFlags = new();

    private static IReadOnlyList<bool> CheckpointFlags() {
        var floors = Floors();
        if(floors == null) return null;
        int version = Patch.SP_FloorDataVersion.Version;
        if(!ReferenceEquals(checkpointFloors, floors) || checkpointVersion != version || checkpointFlags.Count != floors.Count) {
            checkpointFloors = floors;
            checkpointVersion = version;
            checkpointFlags = new List<bool>(floors.Count);
            foreach(object floor in floors) {
                checkpointFlags.Add(HasCheckpoint(floor));
            }
        }
        return checkpointFlags;
    }

    private static bool HasCheckpoint(object floor) {
        if(floor == null || CheckpointType == null) return false;
        return SafeAccess.TryCall(floor, "GetComponents", out object result, CheckpointType)
            && result is Array arr && arr.Length > 0;
    }

    [Tag(Desc = "Tile progress (0-1)")] public static double TileProgress => !Core.IsPlaying ? double.NaN : GameAccess.PercentComplete.Get(Controller, 0f);
    [Tag(Desc = "Tile progress (%)")] public static double TileProgressPercent => TileProgress * 100d;
    [Tag(Desc = "Start progress (0-1)")] public static double StartProgress => !Core.IsPlaying ? double.NaN : (TotalTile == 0 ? 0 : (double)StartTile / TotalTile);
    [Tag(Desc = "Start progress (%)")] public static double StartProgressPercent => StartProgress * 100d;
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint), typeof(Patch.SP_ResetTagState))]
    [Tag(Desc = "Best progress (0-1)")] public static double BestProgress {
        get {
            if(!Core.IsPlaying) return double.NaN;
            Status.GameplayState.BestProgress = Math.Max(Status.GameplayState.BestProgress, TileProgress);
            return Status.GameplayState.BestProgress;
        }
    }
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint), typeof(Patch.SP_ResetTagState))]
    [Tag(Desc = "Best progress (%)")] public static double BestProgressPercent => BestProgress * 100d;
    [Tag(Desc = "Time-based progress (0-1)")] public static double ActualProgress
        => !Core.IsPlaying ? double.NaN : TimeProgressAt(Controller == null ? null : GameAccess.CurrFloor.Get(Controller));
    [Tag(Desc = "Time-based start progress (0-1)")] public static double StartActualProgress {
        get {
            if(!Core.IsPlaying) return double.NaN;
            var floors = Floors();
            int idx = StartTile - 1;
            return floors == null || idx < 0 || idx >= floors.Count ? 0 : TimeProgressAt(floors[idx]);
        }
    }
    [Tag(Desc = "Time-based start progress (%)")] public static double StartActualProgressPercent => StartActualProgress * 100d;

    private static double TimeProgressAt(object floor) {
        var floors = Floors();
        if(floors == null || floors.Count < 2 || floor == null) return 0;
        double start = GameAccess.EntryTime.Get(floors[0]);
        double end = GameAccess.EntryTime.Get(floors[floors.Count - 1]);
        double now = GameAccess.EntryTime.Get(floor);
        return end <= start ? 0 : Math.Max(0, Math.Min(1, (now - start) / (end - start)));
    }
    [Tag(Desc = "Time-based progress (%)")] public static double ActualProgressPercent => ActualProgress * 100d;

    [NeedsPatch(typeof(Patch.SP_FailHistoryRecord), typeof(Patch.SP_DeathFreeze2), typeof(Patch.SP_RevertToCheckpoint), typeof(Patch.SP_ResetTagState))]
    [Tag(Desc = "Time-based progress, updated every frame (0-1)")] public static double SmoothActualProgress {
        get {
            if(!Core.IsPlaying) return double.NaN;
            var floors = Floors();
            var conductor = GameAccess.Conductor.Get(null);
            if(floors == null || floors.Count < 2 || conductor == null) return 0;
            double start = GameAccess.EntryTime.Get(floors[0]);
            double end = GameAccess.EntryTime.Get(floors[floors.Count - 1]);
            double now = Status.GameplayState.DeathSongPosition ?? GameAccess.SongPosition.Get(conductor);
            return end <= start ? 0 : Math.Max(0, Math.Min(1, (now - start) / (end - start)));
        }
    }
    [NeedsPatch(typeof(Patch.SP_FailHistoryRecord), typeof(Patch.SP_DeathFreeze2), typeof(Patch.SP_RevertToCheckpoint), typeof(Patch.SP_ResetTagState))]
    [Tag(Desc = "Time-based progress, updated every frame (%)")] public static double SmoothActualProgressPercent => SmoothActualProgress * 100d;

    [Tag(Desc = "Checkpoints used")] public static int CheckpointsUsed => !Core.IsPlaying ? 0 : GameAccess.CheckpointsUsedCount.Get(Controller, 0);
    [NeedsPatch(typeof(Patch.SP_FloorDataVersion))]
    [Tag(Desc = "Current checkpoint")] public static int CurCheckpoint {
        get {
            if(!Core.IsPlaying) return 0;
            var flags = CheckpointFlags();
            if(flags == null) return 0;
            var floors = Floors();
            int seq = Controller == null ? 0 : GameAccess.CurrentSeqID.Get(Controller);
            int count = 0;
            for(int i = 0; i < flags.Count && i < floors.Count; i++) {
                var floor = floors[i];
                if(floor != null && GameAccess.SeqID.Get(floor) <= seq && flags[i]) count++;
            }
            return count;
        }
    }
    [NeedsPatch(typeof(Patch.SP_FloorDataVersion))]
    [Tag(Desc = "Total checkpoints")] public static int TotalCheckpoints {
        get {
            if(!Core.IsPlaying) return 0;
            var flags = CheckpointFlags();
            if(flags == null) return 0;
            int count = 0;
            foreach(bool has in flags) {
                if(has) count++;
            }
            return count;
        }
    }

    [Tag(Desc = "Start tile")] public static int StartTile {
        get {
            if(!Core.IsPlaying) return 0;
            var floors = Floors();
            if(floors == null || floors.Count == 0) return 0;
            int checkpoint = GameAccess.CheckpointNum.Get(null);
            return Math.Min(checkpoint + 1, floors.Count);
        }
    }
    [Tag(Desc = "Current tile")] public static int CurTile
        => !Core.IsPlaying || Controller == null ? 0 : GameAccess.CurrentSeqID.Get(Controller) + 1;
    [Tag(Desc = "Tiles left")] public static int LeftTile => !Core.IsPlaying ? 0 : Math.Max(0, TotalTile - CurTile);
    [Tag(Desc = "Total tiles")] public static int TotalTile => !Core.IsPlaying ? 0 : Floors()?.Count ?? 0;
}
