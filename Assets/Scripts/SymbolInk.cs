using System.Collections.Generic;
using UnityEngine;

public enum SymbolMethod { ReedAndStone, Grammar, Turtle }

// The specimen and TMP use the same nib. Cell coordinates run from -.5 to .5.
public static class SymbolInk
{
    public const int Columns = 8;
    public const int Rows = 8;
    public const int Space = SymbolGrammar.Count;
    public const int TurtleCount = SymbolGrammar.CaseSize;

    public static Texture2D Create(int size)
    {
        return new Texture2D(Columns * size, Rows * size, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear
        };
    }

    public static void Draw(Texture2D texture, int seed, bool useTurtle, Color color, float width)
    {
        var pixels = new Color32[texture.width * texture.height];
        Paint(pixels, texture.width / Columns, seed, useTurtle, color, width);
        texture.SetPixels32(pixels);
        texture.Apply();
    }

    // Rank only inked texels so a pen lift never pauses the drawing.
    public static void StrokeOrder(Color32[] ink, float[] travel, int size, byte[] order)
    {
        var keys = new float[size * size];
        var indices = new int[keys.Length];
        System.Array.Clear(order, 0, order.Length);
        for (int cell = 0; cell < SymbolGrammar.Count; ++cell)
        {
            int origin = cell % Columns * size + cell / Columns * size * size * Columns;
            int count = 0;
            for (int y = 0; y < size; ++y)
            {
                int row = origin + y * size * Columns;
                for (int i = row; i < row + size; ++i)
                {
                    if (ink[i].a == 0) continue;
                    indices[count] = i;
                    keys[count++] = travel[i];
                }
            }
            System.Array.Sort(keys, indices, 0, count);
            for (int i = 0; i < count; ++i)
                order[indices[i]] = (byte)(1 + 254 * i / count);
        }
    }

    public static void Paint(Color32[] pixels, int size, int seed, bool useTurtle, Color32 ink, float width,
        float[] order = null)
    {
        Paint(pixels, size, seed, useTurtle ? SymbolMethod.Turtle : SymbolMethod.ReedAndStone, ink, width, order);
    }

    public static void Paint(Color32[] pixels, int size, int seed, SymbolMethod method, Color32 ink, float width,
        float[] order = null)
    {
        Color32 paper = new Color32(ink.r, ink.g, ink.b, 0);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = paper;
        if (width <= 0 || ink.a == 0) return;

        int Offset(int i) => i % Columns * size + i / Columns * size * size * Columns;
        if (method == SymbolMethod.Grammar || method == SymbolMethod.Turtle)
        {
            System.Func<int, List<List<Vector2>>> symbol;
            if (method == SymbolMethod.Grammar)
            {
                symbol = new FrameGrammar(seed).GetSymbol;
                // The frame alphabet's small rings close up at the quill's full width.
                width = Mathf.Min(width, .12f);
            }
            else symbol = new SymbolTurtle(seed).GetSymbol;

            // Both base-three alphabets reserve zero and map A through Z to 1..26.
            for (int i = 0; i < SymbolGrammar.CaseSize; i++)
            {
                float travel = 0;
                foreach (var path in symbol(i + 1))
                    travel = RoundStroke(pixels, Offset(i), size, ink.a, path, width * size / 3.6f, order, travel);
            }
            return;
        }

        // Keep selection in ordinal order. Only the independent atlas cells
        // can be painted in parallel, with a separate ink buffer per worker.
        var grammar = new SymbolGrammar(seed);
        int workers = 1;
#if !UNITY_WEBGL || UNITY_EDITOR
        if (size >= 64) workers = Mathf.Min(4, System.Environment.ProcessorCount);
#endif
        void PaintCells(int first)
        {
            var quill = new SymbolQuill(size, width / 1.8f);
            for (int i = first; i < SymbolGrammar.Count; i += workers)
            {
                int key = unchecked(seed * (SymbolGrammar.Count + 1) + i);
                quill.Draw(grammar.GetSymbol(i), pixels, Offset(i), Columns * size, ink, key, order);
            }
        }
        if (workers == 1) PaintCells(0);
        else System.Threading.Tasks.Parallel.For(0, workers, PaintCells);
    }

    // Use a fixed nib for both scenes so page scale and texture never affect the grammar.
    internal sealed class Nib
    {
        readonly int size;
        readonly float width;
        readonly ushort[] coverage, twice;
        int contact; // Negative while recording ink, otherwise counting contact with the mask.
        readonly int[] inkColumns, doubleColumns;
        readonly int[] left, right;

        public Nib(int size, float width)
        {
            this.size = size;
            this.width = width;
            coverage = new ushort[size * size];
            twice = new ushort[size * size];
            inkColumns = new int[size];
            doubleColumns = new int[size];
            left = new int[size * 4];
            right = new int[size * 4];
        }

        void SweepPaths(List<List<Vector2>> strokes)
        {
            System.Array.Clear(coverage, 0, coverage.Length);
            System.Array.Clear(twice, 0, twice.Length);
            foreach (var path in strokes) OutlineStroke(path, strokes);
        }

        void OutlineStroke(List<Vector2> path, List<List<Vector2>> strokes)
        {
            if (path.Count > 1)
            {
                Outline(path, strokes);
                return;
            }
            Vector2 c = path[0];
            Vector2 high = new Vector2(.14f, 1.07f) * width;
            Vector2 side = new Vector2(.84f, .06f) * width;
            Quad(c + high, c + side, c - high, c - side);
        }

        // Trace the original, unwelded stroke over the double-ink mask.
        public int Contact(List<Vector2> path, List<List<Vector2>> strokes)
        {
            contact = 0;
            OutlineStroke(path, strokes);
            return contact;
        }

        static int Bits(int mask)
        {
            int bits = mask - ((mask >> 1) & 0x5555);
            bits = (bits & 0x3333) + ((bits >> 2) & 0x3333);
            bits = (bits + (bits >> 4)) & 0x0f0f;
            return (bits + (bits >> 8)) & 31;
        }

        public int Overprint(List<List<Vector2>> strokes)
        {
            contact = -1;
            SweepPaths(strokes);
            System.Array.Clear(inkColumns, 0, size);
            System.Array.Clear(doubleColumns, 0, size);
            int ink = 0, repeated = 0, excess = 0;
            for (int y = 0; y < size; y++)
            {
                int area = 0, overlap = 0;
                for (int x = 0; x < size; x++)
                {
                    int at = y * size + x;
                    int paint = Bits(coverage[at]), reink = Bits(twice[at]);
                    ink += paint;
                    repeated += reink;
                    if (y >= 5)
                    {
                        paint -= Bits(coverage[at - 5 * size]);
                        reink -= Bits(twice[at - 5 * size]);
                    }
                    inkColumns[x] += paint;
                    doubleColumns[x] += reink;
                    area += inkColumns[x];
                    overlap += doubleColumns[x];
                    if (x >= 5)
                    {
                        area -= inkColumns[x - 5];
                        overlap -= doubleColumns[x - 5];
                    }
                    // A 5x5 window contains 400 samples. A dark stroke on
                    // its own cannot trigger the junction test.
                    if (overlap >= 112 || (area >= 320 && overlap >= 40)) excess += overlap;
                }
            }
            if (repeated * 100 >= ink * 15) excess += repeated;
            return excess;
        }

        // Elliptical nib with a fixed writing angle.
        float Radius(Vector2 d)
        {
            float t = .88f * d.y - .475f * d.x;
            return width * Mathf.Sqrt(.079f + .27f * t * t);
        }

        static Vector2 Normal(Vector2 d) => new Vector2(-d.y, d.x);

        Vector2 Corner(int index, List<Vector2> path, List<List<Vector2>> strokes)
        {
            Vector2 point = path[index];
            Vector2 incoming = (point - path[index == 0 ? path.Count - 2 : index - 1]).normalized;
            Vector2 outgoing = (path[index + 1] - point).normalized;
            Vector2 bisector = (incoming + outgoing).normalized;
            float cos = Vector2.Dot(incoming, bisector);
            if (cos > .96f) return Normal(bisector) * (Radius(bisector) / cos);

            // Intersect the two offsets. Bound the projection at acute angles.
            float r = Radius(incoming), s = Radius(outgoing);
            float cross = Vector2.Dot(Normal(incoming), outgoing);
            if (Mathf.Abs(cross) < .001f) return Normal(incoming) * r;
            // Bevel a sharp turn on a stem. A full miter would project
            // through the opposite side, while two butt ends leave a notch.
            bool bevel = Vector2.Dot(incoming, outgoing) < 0 && GlyphRules.Attached(index, path, strokes);
            Vector2 intersection = (outgoing * r - incoming * s) / cross;
            if (!bevel && intersection.sqrMagnitude < width * width * 1.44f) return intersection;

            // An acute miter needs two sections. Clamping a single shared
            // offset would pinch both strokes for their entire length.
            float side = -Mathf.Sign(cross);
            Vector2 left = Normal(incoming) * (side * r);
            Vector2 right = Normal(outgoing) * (side * s);
            Vector2 tip = bevel ? point + right : point + Normal(bisector) * (side * width * 1.11f);
            Quad(point, point + left, tip, point + right);
            return Vector2.zero;
        }

        void Outline(List<Vector2> path, List<List<Vector2>> strokes)
        {
            int last = path.Count - 1;
            bool loop = path[0] == path[last];
            bool firstJoin = !loop && GlyphRules.Attached(0, path, strokes);
            bool lastJoin = !loop && GlyphRules.Attached(last, path, strokes);
            Vector2 seam = loop ? Corner(0, path, strokes) : Vector2.zero;
            Vector2 prior = seam;
            float total = 0, walked = 0;
            for (int i = 1; i <= last; i++) total += (path[i] - path[i - 1]).magnitude;
            float reach = Mathf.Min(.96f * width, .36f * total);
            for (int i = 1; i <= last; i++)
            {
                Vector2 a = path[i - 1], b = path[i];
                float span = (b - a).magnitude;
                if (span < .00001f) continue;
                Vector2 dir = (b - a) / span;
                Vector2 next = i == last ? seam : Corner(i, path, strokes);
                Vector2 half = Normal(dir) * Radius(dir);
                Vector2 from = prior == Vector2.zero ? half : prior;
                Vector2 to = next == Vector2.zero ? half : next;
                if (!loop)
                {
                    if (walked < reach)
                        Cap(ref a, ref from, dir, half, reach, firstJoin, walked, span, ref to);
                    float remaining = Mathf.Max(0, total - walked - span);
                    if (remaining < reach)
                        Cap(ref b, ref to, -dir, half, reach, lastJoin, remaining, span, ref from);
                }
                Quad(a - from, a + from, b + to, b - to);
                prior = next;
                walked += span;
            }
        }

        void Cap(ref Vector2 end, ref Vector2 edge, Vector2 dir, Vector2 half, float reach, bool attached,
            float walked, float span, ref Vector2 next)
        {
            float pressure = attached ? .68f : .04f;
            Vector2 shoulder = end + dir * (reach - walked);
            if (walked < .00001f)
                end += attached ? -dir * (.1f * width) : Normal(dir) * (.09f * width);
            edge *= Mathf.Lerp(pressure, 1, walked / reach);
            if (walked + span <= reach)
            {
                next *= Mathf.Lerp(pressure, 1, (walked + span) / reach);
                return;
            }
            Quad(end - edge, end + edge, shoulder + half, shoulder - half);
            end = shoulder;
            edge = half;
        }

        // Four scan lines per pixel. Each nib sweep contributes a span of
        // bits in each row of the 4x4 sample grid, including at intersections.
        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int low = 4 * size, high = 0;
            Edge(a, b, ref low, ref high);
            Edge(b, c, ref low, ref high);
            Edge(c, d, ref low, ref high);
            Edge(d, a, ref low, ref high);
            for (int y = low; y < high; y++)
            {
                int x = left[y], end = right[y];
                int row = (y >> 2) * size;
                int shift = (y & 3) * 4;
                while (x < end)
                {
                    int n = Mathf.Min(4 - (x & 3), end - x);
                    int cell = row + (x >> 2);
                    ushort span = (ushort)(((1 << n) - 1) << (shift + (x & 3)));
                    if (contact >= 0) contact += Bits(twice[cell] & span);
                    else
                    {
                        twice[cell] |= (ushort)(coverage[cell] & span);
                        coverage[cell] |= span;
                    }
                    x += n;
                }
            }
        }

        void Edge(Vector2 a, Vector2 b, ref int low, ref int high)
        {
            if (a.y == b.y) return;
            if (a.y > b.y) { Vector2 swap = a; a = b; b = swap; }
            float scale = size * 4;
            float start = (a.y + .5f) * scale - .5f;
            int bottom = Mathf.Clamp(Mathf.CeilToInt(start), 0, size * 4);
            int top = Mathf.Clamp(Mathf.CeilToInt((b.y + .5f) * scale - .5f), 0, size * 4);
            float slope = (b.x - a.x) / (b.y - a.y);
            float x = (a.x + .5f) * scale - .5f + (bottom - start) * slope;
            for (int y = bottom; y < top; y++, x += slope)
            {
                int at = Mathf.Clamp(Mathf.CeilToInt(x), 0, size * 4);
                if (y < low || y >= high) left[y] = right[y] = at;
                else
                {
                    left[y] = Mathf.Min(left[y], at);
                    right[y] = Mathf.Max(right[y], at);
                }
            }
            low = Mathf.Min(low, bottom);
            high = Mathf.Max(high, top);
        }
    }

    static float RoundStroke(Color32[] pixels, int offset, int size, byte opacity, List<Vector2> path,
        float radius, float[] order, float travel)
    {
        Vector2 center = new Vector2(size * .5f, size * .5f);
        Vector2 a = center + path[0] * (size / 1.8f);
        for (int i = 1; i < path.Count; i++)
        {
            Vector2 b = center + path[i] * (size / 1.8f);
            Vector2 d = b - a;
            float span = d.magnitude;
            if (span > 0) d /= span;
            int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - radius - 1));
            int right = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + radius));
            int bottom = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - radius - 1));
            int top = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + radius));
            for (int y = bottom; y <= top; y++)
            {
                int row = offset + y * Columns * size;
                for (int x = left; x <= right; x++)
                {
                    float u = x + .5f - a.x, v = y + .5f - a.y;
                    float t = Mathf.Clamp(u * d.x + v * d.y, 0, span);
                    u -= d.x * t;
                    v -= d.y * t;
                    float edge = radius - Mathf.Sqrt(u * u + v * v);
                    byte alpha = (byte)(opacity * Mathf.Clamp01(edge + .5f));
                    if (alpha <= pixels[row + x].a) continue;
                    pixels[row + x].a = alpha;
                    if (order != null) order[row + x] = travel + t;
                }
            }
            a = b;
            travel += span;
        }
        return travel;
    }
}
