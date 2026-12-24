using HarmonyLib;
using Overlayer.Module.ADOFAI.Tag.Gameplay;
using Overlayer.Patch.Safe;
using System.Collections.Generic;
using System.Reflection;

namespace Overlayer.Module.ADOFAI.Patch;

public static class FailHistoryState {
    public static int LastTile { get; private set; }
    public static double LastProgress { get; private set; }
    public static int Count { get; private set; }
    private static readonly Dictionary<int, int> TileFails = [];

    // Fail2Action is called for every dead player but only acts once the whole run has failed (co-op).
    internal static bool IsFailing(object controller)
        => GameAccess.ControllerState.Get(controller)?.ToString() == "Fail";

    public static int GetTileFails(int tile) => TileFails.TryGetValue(tile, out var count) ? count : 0;

    public static void Record(int tile, double progress) {
        LastTile = tile;
        LastProgress = progress;
        Count++;
        TileFails[tile] = GetTileFails(tile) + 1;
    }

    public static void Reset() {
        LastTile = 0;
        LastProgress = 0;
        Count = 0;
        TileFails.Clear();
    }
}

public class SP_FailHistoryLoad() : SafeConditionalPatch(nameof(SP_FailHistoryLoad)) {
    protected override bool ShouldApply() => true;

    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe("scnGame", "LoadLevel");

    protected override HarmonyMethod Postfix() => new HarmonyMethod(typeof(SP_FailHistoryLoad)
        .GetMethod(nameof(PostfixImpl), BindingFlags.Static | BindingFlags.NonPublic));

    private static void PostfixImpl() => FailHistoryState.Reset();
}

public class SP_FailHistoryRecord() : SafeConditionalPatch(nameof(SP_FailHistoryRecord)) {
    protected override bool ShouldApply() => true;

    // Every death (miss, overload, multipress, hitbox) ends up in FailAction.
    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe("scrController", "FailAction");

    protected override HarmonyMethod Prefix() => new HarmonyMethod(typeof(SP_FailHistoryRecord)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));

    private static void PrefixImpl() {
        if(!Core.IsPlaying) return;
        FailHistoryState.Record(Progress.CurTile, Progress.TileProgress);
        var conductor = GameAccess.Conductor.Get(null);
        if(conductor != null) Status.GameplayState.DeathSongPosition ??= GameAccess.SongPosition.Get(conductor);
    }
}

public class SP_DeathFreeze2() : SafeConditionalPatch(nameof(SP_DeathFreeze2)) {
    protected override bool ShouldApply() => true;

    // Some deaths reach Fail2Action without FailAction; freeze smooth progress there too.
    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe("scrController", "Fail2Action");

    protected override HarmonyMethod Prefix() => new HarmonyMethod(typeof(SP_DeathFreeze2)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));

    private static void PrefixImpl(object __instance) {
        if(!FailHistoryState.IsFailing(__instance)) return;
        var conductor = GameAccess.Conductor.Get(null);
        if(conductor != null) Status.GameplayState.DeathSongPosition ??= GameAccess.SongPosition.Get(conductor);
    }
}

public sealed class SP_RevertToCheckpoint() : SafeConditionalPatch(nameof(SP_RevertToCheckpoint)) {
    // Changes whenever hits may have been taken back from the judgment list.
    internal static int Version { get; private set; }

    protected override bool ShouldApply() => true;

    // Every start and retry goes through here; Reset is skipped by checkpoint and in-place retries.
    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe("scrMarginTracker", "RevertToLastCheckpoint");

    protected override HarmonyMethod Postfix() {
        // Anything counted while the patch was off may already be outdated.
        Version++;
        return new HarmonyMethod(typeof(SP_RevertToCheckpoint)
            .GetMethod(nameof(PostfixImpl), BindingFlags.Static | BindingFlags.NonPublic));
    }

    private static void PostfixImpl() {
        Version++;
        Status.GameplayState.StartRun();
    }
}
