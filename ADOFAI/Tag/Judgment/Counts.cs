using Overlayer.Tag.Core;

namespace Overlayer.Module.ADOFAI.Tag.Judgment;

public static class Counts {
    private static readonly int TooEarly = GameAccess.HitMarginIndex("TooEarly");
    private static readonly int VeryEarly = GameAccess.HitMarginIndex("VeryEarly");
    private static readonly int EarlyPerfect = GameAccess.HitMarginIndex("EarlyPerfect");
    private static readonly int PerfectMinus = GameAccess.HitMarginIndex("PerfectMinus");
    private static readonly int XPerfect = GameAccess.HitMarginIndex("XPerfect");
    private static readonly int PerfectPlus = GameAccess.HitMarginIndex("PerfectPlus");
    private static readonly int LatePerfect = GameAccess.HitMarginIndex("LatePerfect");
    private static readonly int VeryLate = GameAccess.HitMarginIndex("VeryLate");
    private static readonly int TooLate = GameAccess.HitMarginIndex("TooLate");
    private static readonly int MultipressIndex = GameAccess.HitMarginIndex("Multipress");
    private static readonly int FailMiss = GameAccess.HitMarginIndex("FailMiss");
    private static readonly int FailOverload = GameAccess.HitMarginIndex("FailOverload");
    private static readonly int Auto = GameAccess.HitMarginIndex("Auto");
    private static readonly int OverPressIndex = GameAccess.HitMarginIndex("OverPress");
    private static readonly int Midspin = GameAccess.HitMarginIndex("Midspin");
    private static readonly int FailedFloor = GameAccess.HitMarginIndex("FailedFloor");

    private static int snapshotFrame = -1;
    private static object snapshotTracker;
    private static int[] snapshotHits;

    /// <summary>Judgment tracker of the first player, null while not playing. Looked up once per frame.</summary>
    internal static object SnapshotTracker() {
        int frame = UnityEngine.Time.frameCount;
        if(snapshotFrame != frame) {
            snapshotFrame = frame;
            snapshotTracker = !Core.IsPlaying ? null
                : GameAccess.MarginTracker.Get(GameAccess.PlayerOne.Get(GameAccess.Controller.Get(null)));
            snapshotHits = GameAccess.HitMarginCounts.Get(snapshotTracker);
        }
        return snapshotTracker;
    }

    // The game's own counter array, which GetHits reads too.
    private static int Count(int a, int b = -1, int c = -1, int d = -1) {
        SnapshotTracker();
        var hits = snapshotHits;
        return hits == null ? 0 : At(hits, a) + At(hits, b) + At(hits, c) + At(hits, d);
    }

    private static int At(int[] hits, int margin) => (uint)margin < (uint)hits.Length ? hits[margin] : 0;

    [Tag(Desc = "Too Early")]     public static int TE => Count(TooEarly);
    [Tag(Desc = "Very Early")]    public static int VE => Count(VeryEarly);
    [Tag(Desc = "Early Perfect")] public static int EP => Count(EarlyPerfect);
    [Tag(Desc = "Perfect Minus")] public static int PM => Count(PerfectMinus);
    [Tag(Desc = "XPerfect")]      public static int XP => Count(XPerfect, Auto);
    [Tag(Desc = "Perfect Plus")]  public static int PP => Count(PerfectPlus);
    [Tag(Desc = "Late Perfect")]  public static int LP => Count(LatePerfect);
    [Tag(Desc = "Very Late")]     public static int VL => Count(VeryLate);
    [Tag(Desc = "Too Late")]      public static int TL => Count(TooLate);

    [Tag(Desc = "Auto")]                           public static int A => Count(Auto);
    [Tag(Desc = "Pure XPerfect (excluding Auto)")] public static int PXP => Count(XPerfect);

    [Tag(Desc = "Perfect (XP + IP)")]                  public static int P => Count(XPerfect, Auto, PerfectMinus, PerfectPlus);
    [Tag(Desc = "Fast (TE + VE + EP + PM)")]           public static int Fast => Count(TooEarly, VeryEarly, EarlyPerfect, PerfectMinus);
    [Tag(Desc = "Slow (PP + LP + VL + TL)")]           public static int Slow => Count(PerfectPlus, LatePerfect, VeryLate, TooLate);
    [Tag(Desc = "Inner Perfects (PM + PP)")]           public static int IP => Count(PerfectMinus, PerfectPlus);
    [Tag(Desc = "Outer Perfects (EP + LP)")]           public static int OP => Count(EarlyPerfect, LatePerfect);
    [Tag(Desc = "Very Early & Very Late (VE + VL)")]   public static int V => Count(VeryEarly, VeryLate);
    [Tag(Desc = "Too Early & Too Late (TE + TL)")]     public static int T => Count(TooEarly, TooLate);

    [Tag(Desc = "Number of Misses")]       public static int Miss => Count(FailMiss);
    [Tag(Desc = "Number of Overloads")]    public static int Overload => Count(FailOverload);
    [Tag(Desc = "Total Deaths/Fails")]     public static int Fail => Count(FailMiss, FailOverload);
    [Tag(Desc = "Number of Multipresses")] public static int Multipress => Count(MultipressIndex);
    [Tag(Desc = "Number of OverPress")]    public static int OverPress => Count(OverPressIndex);

    [Tag(Desc = "Accuracy (0-1)")]  public static double Accuracy => GameAccess.PercentAcc.Get(SnapshotTracker(), float.NaN);
    [Tag(Desc = "XAccuracy (0-1)")] public static double XAccuracy => GameAccess.PercentXAcc.Get(SnapshotTracker(), float.NaN);
    [Tag(Desc = "Accuracy (%)")]  public static double AccuracyPercent => Accuracy * 100d;
    [Tag(Desc = "XAccuracy (%)")] public static double XAccuracyPercent => XAccuracy * 100d;

    // The game's own maxPossibleXAcc, with the same checkpoint penalty percentXAcc gets outside the editor.
    [Tag(Desc = "Max reachable XAccuracy if every remaining tile is XPerfect (0-1)")]
    public static double MaxXAccuracy {
        get {
            var tracker = SnapshotTracker();
            if(tracker == null) return double.NaN;
            double max = GameAccess.MaxPossibleXAcc.Get(tracker, float.NaN);
            if(GameAccess.Editor != null) return max;
            return max * System.Math.Pow(0.9875, GameAccess.CheckpointsUsedCount.Get(GameAccess.Controller.Get(null)));
        }
    }
    [Tag(Desc = "Max reachable XAccuracy (%)")] public static double MaxXAccuracyPercent => MaxXAccuracy * 100d;

    // Mirrors scrMarginTracker.CalculatePercentAcc with every remaining tile counted as a Perfect.
    // ponytail: remaining hits = LeftTile, so holds/midspins can skew it slightly; read the tracker's floor counts if that matters.
    [Tag(Desc = "Max reachable Accuracy if every remaining tile is Perfect (0-1)")]
    public static double MaxAccuracy {
        get {
            var tracker = SnapshotTracker();
            if(tracker == null) return double.NaN;
            int perfect = P + Count(Midspin, MultipressIndex);
            int counted = perfect + OP;
            int total = (GameAccess.HitMargins.Get(tracker) is System.Collections.ICollection hits ? hits.Count : 0) + Fail;
            int left = Gameplay.Progress.LeftTile;
            double ratio = counted + left == total + left ? 1d : (double)(counted + left) / (total + left);
            return ratio + (perfect + left - Count(FailedFloor)) * 0.0001;
        }
    }
    [Tag(Desc = "Max reachable Accuracy (%)")] public static double MaxAccuracyPercent => MaxAccuracy * 100d;

    [Tag(Desc = "X-Score")]       public static int XScore => GameAccess.XScoreValue.Get(SnapshotTracker());
    [Tag(Desc = "Max X-Score")]   public static int MaxXScore => GameAccess.MaxXScoreValue.Get(SnapshotTracker());
    [Tag(Desc = "Last X-Score")]  public static int LastXScore => GameAccess.LastXScoreValue.Get(SnapshotTracker());
}
