using System.Collections.Generic;
using UnityEngine;
using static GlyphRules;

public sealed class SymbolGrammar
{
    public const int CaseSize = 26;
    public const int Count = CaseSize * 2;

    readonly int seed;
    readonly float cut, rise, bend, slant;
    readonly List<List<Vector2>>[] glyphs = new List<List<Vector2>>[Count];

    public SymbolGrammar(int seed)
    {
        this.seed = seed;
        var random = new System.Random(seed);
        cut = .19f + .16f * (float)random.NextDouble();
        rise = .12f + .19f * (float)random.NextDouble();
        bend = .08f + .22f * (float)random.NextDouble();
        slant = .02f + .11f * (float)random.NextDouble();

        var shapes = new List<Silhouette>(Count);
        var used = new HashSet<ulong>();
        var layouts = new HashSet<Part[]>();
        var nib = new SymbolInk.Nib(Silhouette.Size, .12f / 1.8f);
        for (int index = 0; index < Count; index++)
        {
            float best = float.MaxValue;
            Pen selected = null;
            Silhouette chosen = null;
            // Keep sampling crowded sets when all the first choices are
            // near copies or leave too little room between strokes.
            for (int attempt = 0; attempt < 64; attempt++)
            {
                if (best < .55f || (attempt >= 24 && best < .66f)) break;
                var pen = Expand(index, attempt);
                bool repeat = used.Contains(pen.trace);
                if (repeat && attempt < 12) continue;
                float penalty = HasSpace(pen.strokes, index < CaseSize) ? 0 : 1;
                if (repeat) penalty += .23f;
                if (layouts.Contains(pen.layout)) penalty += .075f;
                if (penalty >= best) continue;
                var shape = new Silhouette(pen.strokes, nib);
                if (shape.PoorCoverage(index < CaseSize)) penalty += 1;
                if (penalty >= best) continue;
                float overlap = 0;
                foreach (var other in shapes)
                {
                    overlap = Mathf.Max(overlap, shape.Overlap(other));
                    if (overlap + penalty >= best) break;
                }
                if (overlap + penalty < best)
                {
                    best = overlap + penalty;
                    selected = pen;
                    chosen = shape;
                }
            }
            glyphs[index] = selected.strokes;
            used.Add(selected.trace);
            if (selected.layout != null) layouts.Add(selected.layout);
            shapes.Add(chosen);
        }
    }

    public static int Index(char c)
    {
        if (c >= 'A' && c <= 'Z') return c - 'A';
        if (c >= 'a' && c <= 'z') return CaseSize + c - 'a';
        return -1;
    }

    public List<List<Vector2>> GetSymbol(int index)
    {
        if (index < 0 || index >= Count) throw new System.ArgumentOutOfRangeException(nameof(index));
        return glyphs[index];
    }

    Pen Expand(int index, int attempt)
    {
        bool upper = index < CaseSize;
        // Mix the ordinal before drawing. Consecutive Random seeds otherwise
        // give adjacent symbols correlated facing and stroke choices.
        uint key = unchecked((uint)(seed * 7919 + index * 104729 + attempt * 15485863));
        key = unchecked((key ^ (key >> 16)) * 0x7feb352dU);
        key = unchecked((key ^ (key >> 15)) * 0x846ca68bU);
        var pen = new Pen(unchecked((int)(key ^ (key >> 16))), cut, rise, bend);
        float width = (upper ? .54f : .46f) + .015f * pen.Pick(5);
        float height = upper ? .645f : .445f;
        var field = new Field(new Vector2(-width / 2 - slant * .25f, -.255f),
            new Vector2(width, 0), new Vector2(slant * height, height));
        if (pen.Pick(2) == 1) field = field.Part(1, 0, 0, 1);
        if (upper && pen.Pick(2) == 1) field = field.Turn();
        if (pen.Pick(2) == 1) field = field.Part(0, 1, 1, 0);
        Derive(upper, pen, field);
        return pen;
    }

    // Compare ink at text size. The same contour drawn in reverse must also
    // count as a match. Sample at a fixed weight so both scenes pick the same forms.
    sealed class Silhouette
    {
        public const int Size = 24;
        readonly Color32[] ink = new Color32[Size * Size];
        readonly List<int> cells = new List<int>(144);
        readonly int weight;
        readonly int cx, cy;

        public Silhouette(List<List<Vector2>> paths, SymbolInk.Nib nib)
        {
            nib.Draw(paths, ink, 0, Size, 255);
            int x = 0, y = 0;
            for (int i = 0; i < ink.Length; i++)
            {
                if (ink[i].a == 0) continue;
                cells.Add(i);
                weight += ink[i].a;
                x += ink[i].a * (i % Size);
                y += ink[i].a * (i / Size);
            }
            cx = (x + weight / 2) / Mathf.Max(1, weight);
            cy = (y + weight / 2) / Mathf.Max(1, weight);
        }

        public bool PoorCoverage(bool upper)
        {
            if (weight < 255 * (upper ? 49 : 34)) return true;
            // Small gaps disappear in the story's mipmaps. Even a light
            // glyph can have a cluster of strokes that fills a whole joint.
            foreach (int i in cells)
            {
                if (i % Size < 2 || i % Size >= Size - 2 || i < 2 * Size || i >= (Size - 2) * Size) continue;
                int sum = 0;
                for (int k = i - 2 * Size; k <= i + 2 * Size; k += Size)
                    sum += ink[k - 2].a + ink[k - 1].a + ink[k].a + ink[k + 1].a + ink[k + 2].a;
                if (sum > 16 * 255) return true;
            }
            return false;
        }

        public float Overlap(Silhouette other)
        {
            // A shifted copy still reads as the same sign. Compare aligned
            // silhouettes as well as the ink at its original position.
            int shared = 0, aligned = 0, flipped = 0, reflected = 0, turned = 0;
            int dx = other.cx - cx, dy = other.cy - cy;
            foreach (int i in cells)
            {
                int a = ink[i].a;
                shared += Mathf.Min(a, other.ink[i].a);
                int y = i / Size, x = i % Size;
                int mx = cx + other.cx - x, my = cy + other.cy - y;
                aligned += Mathf.Min(a, other.Alpha(x + dx, y + dy));
                flipped += Mathf.Min(a, other.Alpha(x + dx, my));
                reflected += Mathf.Min(a, other.Alpha(mx, y + dy));
                turned += Mathf.Min(a, other.Alpha(mx, my));
            }
            float closest = Mathf.Max(shared, aligned * .96f);
            int mirror = Mathf.Max(flipped, Mathf.Max(reflected, turned));
            return 2f * Mathf.Max(closest, mirror * .8f) / (weight + other.weight);
        }

        int Alpha(int x, int y) => (uint)x < Size && (uint)y < Size ? ink[y * Size + x].a : 0;
    }
}
