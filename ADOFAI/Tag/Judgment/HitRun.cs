using System;
using System.Collections;
using System.Linq.Expressions;

namespace Overlayer.Module.ADOFAI.Tag.Judgment;

/// <summary>Current and longest run of the judgments in a bit mask. Each hit is looked at once.</summary>
public sealed class HitRun(ulong mask, int midspin) {
    private static Type readerType;
    private static Func<object, int, int> reader;

    private object source;
    private int version;
    private int seen;

    public int Tail { get; private set; }
    public int Max { get; private set; }

    /// <summary>
    /// <paramref name="hits"/> only grows between two updates unless <paramref name="revertVersion"/> changed.
    /// </summary>
    public void Update(IList hits, int revertVersion) {
        int count = hits.Count;
        if(!ReferenceEquals(source, hits) || version != revertVersion || count < seen) {
            source = hits;
            version = revertVersion;
            seen = 0;
            Tail = 0;
            Max = 0;
        }
        if(count == seen) return;

        var read = Reader(hits.GetType());
        int tail = Tail, max = Max;
        for(int i = seen; i < count; i++) {
            int hit = read(hits, i);
            // Midspins neither extend nor break a run.
            if(hit == midspin) continue;
            tail = (uint)hit < 64 && (mask >> hit & 1) != 0 ? tail + 1 : 0;
            if(tail > max) max = tail;
        }
        Tail = tail;
        Max = max;
        seen = count;
    }

    // (int)((List<HitMargin>)hits)[index], so the game's enum is never boxed.
    private static Func<object, int, int> Reader(Type listType) {
        if(readerType == listType) return reader;
        var hits = Expression.Parameter(typeof(object));
        var index = Expression.Parameter(typeof(int));
        var item = Expression.Property(Expression.Convert(hits, listType), "Item", index);
        reader = Expression.Lambda<Func<object, int, int>>(Expression.Convert(item, typeof(int)), hits, index).Compile();
        readerType = listType;
        return reader;
    }
}
