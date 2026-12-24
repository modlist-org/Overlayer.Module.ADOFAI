using Overlayer.Patch.Lazy;
using Overlayer.Tag.Core;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Overlayer.Module.ADOFAI.Tag.Judgment;

public static class Combo {
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint))]
    [Tag(Name = "Combo", Desc = "Current combo")] public static int ComboTag => ComboValue;
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint))]
    [Tag(TagType = TagType.ProcessFormat, Desc = "Max combo")] public static int MaxCombo => Run(PerfectMask)?.Max ?? 0;
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint))]
    [Tag(Desc = "Combo you finish with if every remaining tile is Perfect")] public static int MaxPossibleCombo => !Core.IsPlaying ? 0 : ComboValue + Gameplay.Progress.LeftTile;
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint))]
    [Tag(TagType = TagType.ProcessFormat, Desc = "Current combo of a judgment")] public static int MarginCombo(string margin) => Run(Mask(margin))?.Tail ?? 0;
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint))]
    [Tag(TagType = TagType.ProcessFormat, Desc = "Max combo of a judgment")] public static int MarginMaxCombo(string margin) => Run(Mask(margin))?.Max ?? 0;
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint))]
    [Tag(TagType = TagType.ProcessFormat, Desc = "Current combo of judgments (a|b|...)")] public static int MarginCombos(string margins) => Run(MaskOfMany(margins))?.Tail ?? 0;
    [NeedsPatch(typeof(Patch.SP_RevertToCheckpoint))]
    [Tag(TagType = TagType.ProcessFormat, Desc = "Max combo of judgments (a|b|...)")] public static int MarginMaxCombos(string margins) => Run(MaskOfMany(margins))?.Max ?? 0;

    public static int ComboValue => Run(PerfectMask)?.Tail ?? 0;

    private static readonly int Midspin = GameAccess.HitMarginIndex("Midspin");
    private static readonly ulong PerfectMask = Bit("PerfectMinus") | Bit("PerfectPlus") | Bit("XPerfect") | Bit("Auto");

    private static readonly Dictionary<ulong, HitRun> runs = [];

    private static HitRun Run(ulong mask) {
        var tracker = Counts.SnapshotTracker();
        if(tracker == null || GameAccess.HitMargins.Get(tracker) is not IList hits) return null;
        if(!runs.TryGetValue(mask, out var run)) {
            if(runs.Count > 256) runs.Clear();
            runs[mask] = run = new HitRun(mask, Midspin);
        }
        run.Update(hits, Patch.SP_RevertToCheckpoint.Version);
        return run;
    }

    private static readonly Dictionary<string, ulong> masks = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, ulong> manyMasks = new(StringComparer.Ordinal);

    private static ulong Mask(string margin) {
        margin ??= string.Empty;
        if(!masks.TryGetValue(margin, out ulong mask)) {
            if(masks.Count > 128) masks.Clear();
            masks[margin] = mask = Bit(Aliases.TryGetValue(margin.Trim(), out var alias) ? alias : margin);
        }
        return mask;
    }

    private static ulong MaskOfMany(string margins) {
        margins ??= string.Empty;
        if(!manyMasks.TryGetValue(margins, out ulong mask)) {
            if(manyMasks.Count > 128) manyMasks.Clear();
            foreach(string margin in margins.Split('|')) mask |= Bit(margin.Trim());
            manyMasks[margins] = mask;
        }
        return mask;
    }

    private static ulong Bit(string margin) {
        int index = GameAccess.HitMarginIndex(margin);
        return (uint)index < 64 ? 1UL << index : 0;
    }

    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase) {
        ["XP"] = "XPerfect",
        ["PM"] = "PerfectMinus",
        ["PP"] = "PerfectPlus",
        ["EP"] = "EarlyPerfect",
        ["LP"] = "LatePerfect",
        ["TE"] = "TooEarly",
        ["TL"] = "TooLate",
        ["VE"] = "VeryEarly",
        ["VL"] = "VeryLate",
        ["A"] = "Auto",
        ["FM"] = "FailMiss",
        ["FO"] = "FailOverload",
        ["MP"] = "Multipress",
        ["OP"] = "OverPress",
    };
}
