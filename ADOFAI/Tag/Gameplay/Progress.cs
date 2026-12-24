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

    private static object checkpointFloors;
    private static int checkpointFloorCount;
    private static int checkpointVersion;
    private static int[] checkpointTiles = [];

    // Tile numbers that have a checkpoint, in ascending order. Rebuilt when the level or its floors change.
    private static int[] CheckpointTiles() {
        var floors = Floors();
        if(floors == null) return [];
        int version = Patch.SP_FloorDataVersion.Version;
        if(!ReferenceEquals(checkpointFloors, floors) || checkpointVersion != version || checkpointFloorCount != floors.Count) {
            checkpointFloors = floors;
            checkpointFloorCount = floors.Count;
            checkpointVersion = version;
            var type = SafeAccess.FindType("ffxCheckpoint");
            var tiles = new List<int>();
            if(type != null) {
                foreach(object floor in floors) {
                    if(floor is UnityEngine.Component component && component && component.GetComponent(type)) {
                        tiles.Add(GameAccess.SeqID.Get(floor));
                    }
                }
            }
            tiles.Sort();
            checkpointTiles = [.. tiles];
        }
        return checkpointTiles;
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
        => !Core.IsPlaying ? double.NaN : TimeProgressAt(GameAccess.CurrFloor.Get(Controller));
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
            int[] tiles = CheckpointTiles();
            int passed = Array.BinarySearch(tiles, GameAccess.CurrentSeqID.Get(Controller));
            return passed < 0 ? ~passed : passed + 1;
        }
    }
    [NeedsPatch(typeof(Patch.SP_FloorDataVersion))]
    [Tag(Desc = "Total checkpoints")] public static int TotalCheckpoints => !Core.IsPlaying ? 0 : CheckpointTiles().Length;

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
        => !Core.IsPlaying ? 0 : GameAccess.CurrentSeqID.Get(Controller, -1) + 1;
    [Tag(Desc = "Tiles left")] public static int LeftTile => Math.Max(0, TotalTile - CurTile);
    [Tag(Desc = "Total tiles")] public static int TotalTile => !Core.IsPlaying ? 0 : Floors()?.Count ?? 0;
}
