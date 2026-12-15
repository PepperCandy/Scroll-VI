using System.Collections.Generic;
using UnityEngine;

// Sweep the edge of a cut quill along the chosen paths. All dimensions stay
// in glyph coordinates until the final coverage calculation.
internal sealed class SymbolQuill
{
    const float Margin = 1.5f;

    struct Mark
    {
        public float depth, lane, travel, load;
        public float pool;
    }

    readonly int size;
    readonly float width;
    readonly Mark[] marks;
    float phase, slope, angle;
    Vector2 shift;
    uint grain;

    public SymbolQuill(int size, float width)
    {
        this.size = size;
        this.width = width;
        marks = new Mark[size * size];
    }

    public void Draw(List<List<Vector2>> paths, Color32[] pixels, int offset, int stride, Color32 ink, int key,
        float[] order = null)
    {
        System.Array.Clear(marks, 0, marks.Length);
        grain = unchecked((uint)key * 2654435761u);
        phase = 3.14f * Tooth(9, 3);
        slope = .074f + .039f * Tooth(2, 7);
        angle = .52f + .075f * Tooth(7, 1);

        // Bend every path in the same field so that shared joints stay welded.
        shift = Vector2.zero;
        Vector2 low = Vector2.zero, high = Vector2.zero;
        foreach (var path in paths)
        {
            foreach (var p in path)
            {
                Vector2 v = Bend(p);
                float pad = width * (path.Count == 1 ? 1.14f : .92f) + .016f;
                low = Vector2.Min(low, v - Vector2.one * pad);
                high = Vector2.Max(high, v + Vector2.one * pad);
            }
        }
        shift = Vector2.Max(Vector2.zero, -Vector2.one * .48f - low)
            - Vector2.Max(Vector2.zero, high - Vector2.one * .48f);

        float start = 0;
        for (int i = 0; i < paths.Count; i++)
            start += Stroke(paths[i], paths, start, phase + i * 1.82f) + 1;
        Absorb(pixels, offset, stride, ink, order);
    }

    Vector2 Bend(Vector2 p)
    {
        float x = p.x, y = p.y;
        return shift + new Vector2(x + slope * y + .013f * Mathf.Sin(9 * y + phase + 3 * x)
            + .005f * Mathf.Sin(14 * x - 6 * y + phase),
            y + .011f * Mathf.Cos(9 * x + phase - 4 * y) + .006f * Mathf.Sin(14 * y + 6 * x + phase));
    }

    float Stroke(List<Vector2> path, List<List<Vector2>> all, float start, float turn)
    {
        int last = path.Count - 1;
        if (last == 0)
        {
            Vector2 c = Bend(path[0]);
            Vector2 v = new Vector2(.1f, .68f) * width;
            Sweep(c + v, c, .34f, 1.32f, angle, start, width);
            Sweep(c, c - v, 1.32f, .19f, angle, start + width, width);
            return 2 * width;
        }

        Vector2 chord = path[last] - path[0];
        int step = chord.y > .37f * chord.x ? -1 : 1;
        int first = step > 0 ? 0 : last, end = last - first;
        bool loop = path[0] == path[last];
        bool enter = !loop && !GlyphRules.Attached(first, path, all);
        bool lift = !loop && !GlyphRules.Attached(end, path, all);
        float total = 0;
        for (int i = 1; i <= last; i++) total += (path[i] - path[i - 1]).magnitude;
        if (total < .0001f) return 0;

        float lead = Mathf.Min(.22f * total, width);
        float taper = Mathf.Min(.42f * total, width * (1.85f + .38f * Mathf.Sin(turn)));
        float travel = 0, pressure = 0;
        Vector2 prev = Bend(path[first]);
        for (int k = first; k != end; k += step)
        {
            Vector2 v = path[k + step] - path[k];
            float span = v.magnitude;
            if (span < .00001f) continue;
            Vector2 tangent = v / span;
            int count = Mathf.CeilToInt(span / .021f);
            for (int j = 0; j <= count; j++)
            {
                float t = j / (float)count;
                float d = travel + t * span;
                float u = d / total;
                float tail = lift ? Mathf.Clamp01(1 - (total - d) / taper) : 0;
                float force = 1 + .12f * Mathf.Sin(turn + 6.28f * u - 1)
                    + .064f * Mathf.Sin(19 * d + turn) - .105f * tangent.y;
                if (!loop)
                {
                    // Ease off where a branch lands on another stroke. A full
                    // impression would protrude beyond the supporting line.
                    float startWeight = enter ? .68f : .46f;
                    force *= Mathf.Lerp(startWeight, 1, d / lead);
                    force *= lift ? 1 - .965f * tail * tail : Mathf.Lerp(.46f, 1, (total - d) / lead);
                }
                Vector2 point = Bend(path[k] + v * t);
                if (tail > 0)
                    point += new Vector2(-tangent.y, tangent.x) * (.22f * width * tail * tail);

                if (j > 0)
                    Sweep(prev, point, pressure, force, angle + .123f * u + .067f * Mathf.Sin(8 * d + turn),
                        start + d - span / count, span / count);
                prev = point;
                pressure = force;
            }
            travel += span;
        }
        return travel;
    }

    // Project the segment into nib space. Each pixel remembers its position
    // across the slit and along the line, even when the stroke curves.
    void Sweep(Vector2 a, Vector2 b, float r0, float r1, float rotation, float start, float length)
    {
        float ca = Mathf.Cos(rotation), sa = Mathf.Sin(rotation);
        float wide = width * .61f, thin = width * .248f;
        float pad = wide * Mathf.Max(r0, r1) + Margin / size;
        int x0 = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - pad + .5f) * size));
        int y0 = Mathf.Max(0, (int)((Mathf.Min(a.y, b.y) - pad + .5f) * size));
        int x1 = Mathf.Min(size - 1, (int)((Mathf.Max(a.x, b.x) + pad + .5f) * size));
        int y1 = Mathf.Min(size - 1, (int)((Mathf.Max(a.y, b.y) + pad + .5f) * size));
        Vector2 span = b - a;
        float dx = (span.x * ca + span.y * sa) / wide;
        float dy = (span.y * ca - span.x * sa) / thin;
        float inv = 1 / Mathf.Max(1e-8f, dx * dx + dy * dy);
        float inverseLength = Mathf.Sqrt(inv);
        float fringe = Margin / (size * thin);
        for (int y = y0; y <= y1; y++)
        {
            float py = (y + .5f) / size - .5f - a.y;
            for (int x = x0; x <= x1; x++)
            {
                float px = (x + .5f) / size - .5f - a.x;
                float q = (px * ca + py * sa) / wide, v = (py * ca - px * sa) / thin;
                float t = Mathf.Clamp01((q * dx + v * dy) * inv);
                q -= dx * t;
                v -= dy * t;
                float radius = r0 + (r1 - r0) * t;
                float squared = q * q + v * v;
                if (squared >= (radius + fringe) * (radius + fringe)) continue;
                float dist = Mathf.Sqrt(squared);
                // Transform the distance back along the ellipse normal for a one-pixel edge.
                float normal = Mathf.Sqrt(q * q * thin * thin + v * v * wide * wide);
                float scale = normal > 1e-6f ? wide * thin * dist / normal : thin;
                float depth = Margin + size * (radius - dist) * scale;
                if (depth <= 0) continue;
                ref Mark mark = ref marks[y * size + x];
                float travel = start + length * t;
                if (Mathf.Abs(travel - mark.travel) > width * 2)
                {
                    float overlap = Mathf.Min(depth, mark.depth) - (Margin - .25f);
                    mark.pool = Mathf.Max(mark.pool, overlap);
                }
                if (depth <= mark.depth) continue;
                mark.depth = depth;
                mark.lane = (q * dy - v * dx) * inverseLength / radius;
                mark.travel = travel;
                mark.load = radius;
            }
        }
    }

    float Tooth(int x, int y)
    {
        unchecked
        {
            uint h = grain + (uint)x * 0x8da6b343u + (uint)y * 0xd8163841u;
            h = (h ^ (h >> 16)) * 0x7feb352du;
            h = (h ^ (h >> 15)) * 0x846ca68bu;
            return (h >> 8) * (2f / 16777216) - 1;
        }
    }

    float Grain(float x, float y)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
        float u = x - i, v = y - j;
        float a = Tooth(i, j), b = Tooth(i, j + 1);
        return (a + (Tooth(i + 1, j) - a) * u) * (1 - v) + (b + (Tooth(i + 1, j + 1) - b) * u) * v;
    }

    // Paper grain stays fixed on the page. Lighter streaks follow the nib,
    // fading out at text sizes so fine strokes remain continuous.
    void Absorb(Color32[] pixels, int offset, int stride, Color32 ink, float[] order)
    {
        float detail = Mathf.Clamp01(size / 180f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Mark m = marks[y * size + x];
                if (m.depth == 0) continue;
                float u = (x + .5f) / size, v = (y + .5f) / size;
                float fiber = Grain(525 * u + 85 * v, 403 * v - 88 * u);
                float tooth = Grain(112 * u, 141 * v) + .67f * fiber;
                float wash = Grain(4.4f * m.travel, 1.4f * m.lane);
                float depth = m.depth - Margin + Mathf.Min(.91f, .00185f * size) * tooth * (1 + .44f * wash);
                float coverage = Mathf.Clamp01(.5f + depth / 1.34f);
                if (coverage == 0) continue;
                if (order != null) order[offset + y * stride + x] = m.travel;
                float rim = Mathf.Clamp01(1 - depth / (.006f * size));
                float drag = Grain(9 * m.travel, 8 * m.lane);
                float overlap = Mathf.Clamp01(m.pool / (.009f * size));
                float dry = .099f + .173f * wash + detail * (.042f * drag + .028f * tooth + .042f * fiber)
                    - .095f * (m.load - 1) - .068f * rim;
                float split = Mathf.Clamp01(1 - Mathf.Abs(m.lane - .06f - .044f * drag) * 16);
                dry += split * Mathf.Max(0, .32f * wash - .04f + .11f * fiber) * detail;
                float faint = Mathf.Clamp01(dry) * (.38f + .62f * detail) * (1 - .82f * overlap);
                Color32 c = ink;
                c.a = (byte)(ink.a * coverage * (1 - .54f * faint) + .5f);
                c.r = (byte)Mathf.Min(255, c.r + 130 * faint);
                c.g = (byte)Mathf.Min(255, c.g + 65 * faint);
                c.b = (byte)Mathf.Min(255, c.b + 21 * faint);
                pixels[offset + y * stride + x] = c;
            }
        }
    }
}
