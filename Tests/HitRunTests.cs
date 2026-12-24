using Overlayer.Module.ADOFAI.Tag.Judgment;
using Xunit;

namespace Overlayer.Module.ADOFAI.Tests;

public sealed class HitRunTests {
    private enum Hit { Bad, Good, Auto, Midspin }

    private const ulong Mask = 1UL << (int)Hit.Good | 1UL << (int)Hit.Auto;

    private static (int tail, int max) Rescan(List<Hit> hits) {
        int tail = 0, max = 0;
        foreach(var hit in hits) {
            if(hit == Hit.Midspin) continue;
            tail = hit is Hit.Good or Hit.Auto ? tail + 1 : 0;
            max = Math.Max(max, tail);
        }
        return (tail, max);
    }

    [Fact]
    public void Update_MatchesAFullRescan_AcrossHitsRevertsAndRestarts() {
        var random = new Random(1);
        var run = new HitRun(Mask, (int)Hit.Midspin);
        var hits = new List<Hit>();
        int version = 0;

        for(int step = 0; step < 20000; step++) {
            int action = random.Next(100);
            if(action == 0) {
                hits = [];
            } else if(action < 4) {
                int keep = random.Next(hits.Count + 1);
                hits.RemoveRange(keep, hits.Count - keep);
                version++;
            }
            // Zero to three hits per frame, so a revert can be hidden by as many new hits.
            for(int i = random.Next(4); i > 0; i--) hits.Add((Hit)(random.Next(12) switch { 0 => 0, 1 => 3, 2 => 2, _ => 1 }));

            run.Update(hits, version);
            Assert.Equal(Rescan(hits), (run.Tail, run.Max));
        }
    }

    [Fact]
    public void Update_NoticesAShorterListEvenWithoutARevert() {
        var run = new HitRun(Mask, (int)Hit.Midspin);
        List<Hit> hits = [Hit.Good, Hit.Good, Hit.Good];
        run.Update(hits, 0);
        hits.RemoveRange(1, 2);
        run.Update(hits, 0);

        Assert.Equal((1, 1), (run.Tail, run.Max));
    }

    [Fact]
    public void EmptyMask_CountsNothing() {
        var run = new HitRun(0, (int)Hit.Midspin);
        run.Update(new List<Hit> { Hit.Good, Hit.Auto }, 0);

        Assert.Equal((0, 0), (run.Tail, run.Max));
    }
}
