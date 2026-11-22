using Overlayer.Tag.Core;
using Overlayer.Utility.Access;

namespace Overlayer.Module.ADOFAI.Tag.Judgment;

public static class Counts {
    private static int snapshotFrame = -1;
    private static object snapshotTracker;
    private static readonly System.Collections.Generic.Dictionary<string, int> snapshotCounts = new(System.StringComparer.Ordinal);

    private static object Tracker() {
        var controller = GameAccess.Controller.Get(null);
        if(controller == null) return null;
        var player = GameAccess.PlayerOne.Get(controller);
        return player == null ? null : GameAccess.MarginTracker.Get(player);
    }

    private static object SnapshotTracker() {
        if(!Core.IsPlaying) return null;
        int frame = UnityEngine.Time.frameCount;
        if(snapshotFrame != frame) {
            snapshotFrame = frame;
            snapshotTracker = Tracker();
            snapshotCounts.Clear();
        }
        return snapshotTracker;
    }

    [Tag(Desc = "Too Early")]     public static int TE => CurrentCount("TooEarly");
    [Tag(Desc = "Very Early")]    public static int VE => CurrentCount("VeryEarly");
    [Tag(Desc = "Early Perfect")] public static int EP => CurrentCount("EarlyPerfect");
    [Tag(Desc = "Perfect Minus")] public static int PM => CurrentCount("PerfectMinus");
    [Tag(Desc = "XPerfect")]      public static int XP => CurrentCount("XPerfect") + A;
    [Tag(Desc = "Perfect Plus")]  public static int PP => CurrentCount("PerfectPlus");
    [Tag(Desc = "Late Perfect")]  public static int LP => CurrentCount("LatePerfect");
    [Tag(Desc = "Very Late")]     public static int VL => CurrentCount("VeryLate");
    [Tag(Desc = "Too Late")]      public static int TL => CurrentCount("TooLate");

    [Tag(Desc = "Auto")]                           public static int A => CurrentCount("Auto");
    [Tag(Desc = "Pure XPerfect (excluding Auto)")] public static int PXP => CurrentCount("XPerfect");

    [Tag(Desc = "Perfect (XP + IP)")]                  public static int P => XP + IP;
    [Tag(Desc = "Fast (TE + VE + EP + PM)")]           public static int Fast => TE + VE + EP + PM;
    [Tag(Desc = "Slow (PP + LP + VL + TL)")]           public static int Slow => PP + LP + VL + TL;
    [Tag(Desc = "Inner Perfects (PM + PP)")]           public static int IP => PM + PP;
    [Tag(Desc = "Outer Perfects (EP + LP)")]           public static int OP => EP + LP;
    [Tag(Desc = "Very Early & Very Late (VE + VL)")]   public static int V => VE + VL;
    [Tag(Desc = "Too Early & Too Late (TE + TL)")]     public static int T => TE + TL;

    [Tag(Desc = "Number of Misses")]       public static int Miss => CurrentCount("FailMiss");
    [Tag(Desc = "Number of Overloads")]    public static int Overload => CurrentCount("FailOverload");
    [Tag(Desc = "Total Deaths/Fails")]     public static int Fail => Deaths();
    [Tag(Desc = "Number of Multipresses")] public static int Multipress => CurrentCount("Multipress");
    [Tag(Desc = "Number of OverPress")]    public static int OverPress => CurrentCount("OverPress");

    [Tag(Desc = "Accuracy (0-1)")]  public static double Accuracy => !Core.IsPlaying ? double.NaN : GameAccess.PercentAcc.Get(SnapshotTracker(), float.NaN);
    [Tag(Desc = "XAccuracy (0-1)")] public static double XAccuracy => !Core.IsPlaying ? double.NaN : GameAccess.PercentXAcc.Get(SnapshotTracker(), float.NaN);
    [Tag(Desc = "Accuracy (%)")]  public static double AccuracyPercent => Accuracy * 100d;
    [Tag(Desc = "XAccuracy (%)")] public static double XAccuracyPercent => XAccuracy * 100d;

    // The game's own maxPossibleXAcc, with the same checkpoint penalty percentXAcc gets outside the editor.
    [Tag(Desc = "Max reachable XAccuracy if every remaining tile is XPerfect (0-1)")]
    public static double MaxXAccuracy {
        get {
            if(!Core.IsPlaying) return double.NaN;
            double max = GameAccess.MaxPossibleXAcc.Get(SnapshotTracker(), float.NaN);
            if(GameAccess.ScnEditor.Get(null) != null) return max;
            var controller = GameAccess.Controller.Get(null);
            int checkpoints = controller == null ? 0 : GameAccess.CheckpointsUsedCount.Get(controller);
            return max * System.Math.Pow(0.9875, checkpoints);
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
            int perfect = PXP + PM + PP + A + CurrentCount("Midspin") + Multipress;
            int counted = perfect + EP + LP;
            int total = (GameAccess.HitMargins.Get(tracker) is System.Collections.ICollection hits ? hits.Count : 0) + Deaths();
            int left = Gameplay.Progress.LeftTile;
            double ratio = counted + left == total + left ? 1d : (double)(counted + left) / (total + left);
            return ratio + (perfect + left - CurrentCount("FailedFloor")) * 0.0001;
        }
    }
    [Tag(Desc = "Max reachable Accuracy (%)")] public static double MaxAccuracyPercent => MaxAccuracy * 100d;

    [Tag(Desc = "X-Score")]       public static int XScore => !Core.IsPlaying ? 0 : GameAccess.XScoreValue.Get(SnapshotTracker(), 0);
    [Tag(Desc = "Max X-Score")]   public static int MaxXScore => !Core.IsPlaying ? 0 : GameAccess.MaxXScoreValue.Get(SnapshotTracker(), 0);
    [Tag(Desc = "Last X-Score")]  public static int LastXScore => !Core.IsPlaying ? 0 : GameAccess.LastXScoreValue.Get(SnapshotTracker(), 0);

    private static int CurrentCount(string margin) {
        var tracker = SnapshotTracker();
        if(tracker == null) return 0;
        if(!snapshotCounts.TryGetValue(margin, out int count)) {
            var value = GameAccess.ParseHitMargin(margin);
            count = value == null ? 0
                : SafeAccess.TryCall(tracker, "GetHits", out object result, value) && result is int c ? c : 0;
            snapshotCounts[margin] = count;
        }
        return count;
    }

    private static int Deaths() {
        var tracker = SnapshotTracker();
        if(tracker == null) return 0;
        return SafeAccess.TryCall(tracker, "GetDeaths", out object result) && result is int count
            ? count
            : 0;
    }
}
