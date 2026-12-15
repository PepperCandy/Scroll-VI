using System.Collections.Generic;
using UnityEngine;
using static GlyphRules.Symbol;

// A production replaces one symbol in an oriented field with its children.
// Lower-case symbols are the drawing alphabet shared by the two grammars.
internal static class GlyphRules
{
    internal enum Symbol
    {
        Start, Body, Frame, Branch, Split, Rim, Inset, Link, Spine, Bud, Crown, Foot, Limb, Curl, Side, Seal, Sprig,
        Stack, Tile, Stroke,
        staff, slash, beam, ridge, arch, facet, spur, beak, shoulder, lobe, crescent, hook, sweep, wave, stud,
        coil, bow, barb
    }

    internal readonly struct Part
    {
        public readonly Symbol symbol;
        readonly float left, bottom, right, top;
        readonly bool turned;

        public Part(Symbol symbol, float left, float bottom, float right, float top, bool turn = false)
        {
            this.symbol = symbol;
            this.left = left;
            this.bottom = bottom;
            this.right = right;
            this.top = top;
            turned = turn;
        }

        public static implicit operator Part(Symbol symbol) => new Part(symbol, 0, 0, 1, 1);

        public Field Place(Field parent)
        {
            var f = parent.Part(left, bottom, right, top);
            return turned ? f.Turn() : f;
        }
    }

    static Part At(Symbol s, float l, float b, float r, float t) => new Part(s, l, b, r, t);
    static Part Turn(Symbol s, float l = 0, float b = 0, float r = 1, float t = 1) =>
        new Part(s, l, b, r, t, true);
    static Part Band(Symbol s, float b, float t) => At(s, 0, b, 1, t);
    static Part Strip(Symbol s, float l, float r) => At(s, l, 0, r, 1);
    static Part Dot(float x, float y) => At(stud, x, y, x, y);
    static Part[] Seq(params Part[] symbols) => symbols;

    // Independently placed strokes share the edges and midpoints of a field.
    // A partial field can attach to another stroke at any of these anchors.
    static readonly Part[][] layers = {
        Seq(Tile), Seq(Tile, Tile), Seq(Tile, Tile), Seq(Tile, Tile, Tile), Seq(Tile, Tile, Tile, Tile)
    };
    static readonly Part[][] tiles = {
        Seq(Stroke), Seq(Stroke), Seq(Stroke),
        Seq(Band(Stroke, 0, .5f)), Seq(Band(Stroke, .5f, 1)),
        Seq(Strip(Stroke, 0, .5f)), Seq(Strip(Stroke, .5f, 1)), Seq(Strip(Stroke, .25f, .75f)),
        Seq(At(Stroke, .5f, 0, 1, .5f)), Seq(At(Stroke, .5f, .5f, 1, 1))
    };

    // Alternatives are sampled at every occurrence. A split subdivides its
    // parent's field and gives each child its own derivation.
    static readonly Dictionary<Symbol, Part[][]> stone = new Dictionary<Symbol, Part[][]>
    {
        [Start] = new[] {
            Seq(Body), Seq(Stack), Seq(Body), Seq(Split), Seq(Seal),
            Seq(Band(Crown, .76f, 1), Band(Foot, 0, .56f)), Seq(Sprig)
        },
        [Stack] = layers,
        [Tile] = tiles,
        [Stroke] = new[] {
            Seq(staff), Seq(Strip(staff, .5f, 1)), Seq(Strip(staff, 1, 0)),
            Seq(Turn(staff)), Seq(Turn(staff, 0, .5f, 1, 1)), Seq(Turn(staff, 0, 1, 1, 0)),
            Seq(slash), Seq(Band(slash, 1, 0)), Seq(ridge), Seq(Band(ridge, 1, 0)),
            Seq(Turn(ridge)), Seq(Turn(ridge, 1, 0, 0, 1)), Seq(facet), Seq(Strip(facet, 1, 0)),
            Seq(arch), Seq(Band(arch, 1, 0)), Seq(Turn(arch)), Seq(Turn(arch, 1, 0, 0, 1))
        },
        [Body] = new[] {
            Seq(staff, Branch), Seq(Strip(staff, .5f, 1), Strip(Limb, .5f, 1), At(Limb, .5f, 1, 0, 0)),
            Seq(Frame, Inset), Seq(Frame, Inset), Seq(Spine, Link),
            Seq(Rim, At(Rim, 1, 1, 0, 0)), Seq(slash, Band(slash, .8f, .2f)),
            Seq(Strip(staff, .5f, 1), Band(Crown, .59f, 1), Band(Link, 0, .56f)),
            Seq(At(staff, .5f, .34f, 1, 1), Band(Frame, .39f, 1), Dot(.5f, .08f)),
            Seq(Turn(ridge), At(slash, .64f, .24f, 1, .76f))
        },
        [Seal] = new[] {
            Seq(Rim, At(Rim, 1, 1, 0, 0), stud),
            Seq(At(Rim, .07f, .3f, .93f, 1), At(Rim, .93f, .3f, .07f, 1), At(staff, .5f, 0, 1, .3f)),
            Seq(Band(arch, .59f, 1), Band(arch, .41f, 0), Band(beam, .47f, .74f))
        },
        [Sprig] = new[] {
            Seq(Strip(staff, .5f, 1), At(slash, .5f, .51f, 1, .9f), At(slash, .5f, .27f, 0, .66f)),
            Seq(slash, At(slash, 0, 1, .5f, .5f), At(staff, .5f, 0, 1, .5f)),
            Seq(Strip(staff, .5f, 1), Band(ridge, .54f, 1), Band(ridge, 0, .46f)),
            Seq(At(staff, .5f, 0, 1, .7f), At(arch, 0, 1, 1, .54f), Dot(.5f, .98f))
        },
        [Split] = new[] {
            Seq(Band(Frame, .55f, 1), Band(Crown, 0, .34f)),
            Seq(Strip(Frame, 0, .39f), Strip(Frame, 1, .61f)),
            Seq(At(Branch, 0, .6f, 1, 1), At(Branch, 1, .4f, 0, 0)),
            Seq(Band(Crown, .78f, 1), Band(Branch, 0, .57f), Band(staff, 0, .57f)),
            Seq(Turn(ridge, 0, 0, .31f, 1), Dot(.5f, .5f), Turn(ridge, 1, 0, .69f, 1))
        },
        [Frame] = new[] { Seq(ridge), Seq(arch), Seq(Turn(ridge)), Seq(Turn(arch)), Seq(facet) },
        [Branch] = new[] {
            Seq(Turn(ridge, 1, 0, 0, 1)), Seq(facet), Seq(Band(Limb, .45f, 1), Band(Limb, 0, .39f)),
            Seq(Band(Branch, .51f, 1), Band(Branch, 0, .51f))
        },
        [Limb] = new[] { Seq(slash), Seq(beak), Seq(Band(facet, .26f, .78f)), Seq(spur) },
        [Spine] = new[] { Seq(staff, Strip(staff, 1, 0)), Seq(Band(staff, 0, .77f), At(staff, 1, .23f, 0, 1)) },
        [Link] = new[] { Seq(Band(slash, .24f, .76f)), Seq(Band(ridge, .31f, .66f)), Seq(Band(beam, .39f, 1)) },
        [Rim] = new[] { Seq(Turn(ridge, 0, 0, .5f, 1)), Seq(Strip(facet, .5f, 0)) },
        [Inset] = new[] { Seq(stud), Seq(At(slash, .32f, .29f, .68f, .56f)), Seq(At(staff, .5f, .05f, 1, .47f)) },
        [Crown] = new[] { Seq(ridge), Seq(Band(ridge, 1, 0)), Seq(spur), Seq(beam), Seq(arch) },
        [Foot] = new[] {
            Seq(Strip(staff, .5f, 1), At(slash, .5f, 0, 1, .53f)),
            Seq(Turn(ridge), Dot(.83f, .45f)), Seq(Band(arch, 1, 0)), Seq(Strip(slash, 0, .5f))
        }
    };

    static readonly Dictionary<Symbol, Part[][]> reed = new Dictionary<Symbol, Part[][]>
    {
        [Start] = new[] {
            Seq(Body), Seq(Body), Seq(Body, Bud), Seq(Spine, Side),
            Seq(Stack), Seq(Split), Seq(Curl, Foot), Seq(Sprig), Seq(Seal),
            Seq(Strip(Curl, 0, .65f), At(staff, 1, -.14f, 0, .86f)),
            Seq(Band(Curl, 0, .83f), Band(Crown, 1.11f, 1.36f))
        },
        [Stack] = layers,
        [Tile] = tiles,
        [Stroke] = new[] {
            Seq(staff), Seq(Strip(staff, .5f, 1)), Seq(Strip(staff, 1, 0)),
            Seq(Band(staff, 0, 1.4f)), Seq(Band(staff, -.4f, 1)),
            Seq(At(staff, 1, 0, 0, 1.4f)), Seq(At(staff, 1, -.4f, 0, 1)),
            Seq(Turn(staff)), Seq(Turn(staff, 0, .5f, 1, 1)), Seq(Turn(staff, 0, 1, 1, 0)),
            Seq(slash), Seq(Band(slash, 1, 0)), Seq(lobe), Seq(Strip(lobe, 1, 0)),
            Seq(shoulder), Seq(crescent), Seq(hook), Seq(Band(hook, 1, 0)), Seq(sweep), Seq(wave),
            Seq(Dot(.5f, 1.36f)), Seq(Strip(hook, 1, 0))
        },
        [Body] = new[] {
            Seq(Curl, Inset), Seq(staff, shoulder), Seq(wave),
            Seq(Strip(lobe, .5f, 0), Strip(lobe, .5f, 1), Inset),
            Seq(sweep, At(beak, 0, 1, .54f, 1.29f)),
            Seq(Strip(hook, .35f, 1), Band(beam, .62f, 1.18f)), Seq(coil)
        },
        [Sprig] = new[] {
            Seq(Strip(barb, 0, .64f), At(staff, 1, 0, 0, .64f)),
            Seq(Strip(staff, .5f, 1), At(bow, .5f, .49f, 1, 1), At(bow, .5f, .28f, 0, .87f)),
            Seq(At(staff, .5f, 0, 1, .8f), Band(sweep, .47f, 1.22f), Dot(.5f, 1.18f)),
            Seq(At(slash, 0, .14f, 1, .86f), At(bow, .5f, .5f, 0, 1), At(bow, .5f, .5f, 1, 0))
        },
        [Seal] = new[] {
            Seq(coil, Bud),
            Seq(At(lobe, .5f, .24f, 0, 1), At(lobe, .5f, .24f, 1, 1), At(slash, .5f, .24f, .86f, -.15f)),
            Seq(Strip(barb, 0, .58f), At(beam, .16f, -.28f, .87f, .03f)),
            Seq(Strip(lobe, .5f, 0), Strip(lobe, .5f, 1), Band(beam, -.31f, -.13f))
        },
        [Spine] = new[] {
            Seq(Band(staff, 0, 1.39f)), Seq(Band(staff, -.32f, 1)),
            Seq(staff, At(slash, 0, 1, .45f, 1.37f)), Seq(staff, At(spur, 0, 0, .57f, -.31f))
        },
        [Side] = new[] {
            Seq(shoulder), Seq(lobe), Seq(Band(lobe, .26f, 1)),
            Seq(Turn(sweep, 1, 0, 0, 1)), Seq(At(bow, 0, .52f, 1, 1), At(bow, 0, 0, .75f, .46f))
        },
        [Split] = new[] {
            Seq(Band(Curl, .63f, 1.14f), At(Curl, 1, .37f, 0, -.14f)),
            Seq(staff, Strip(shoulder, 0, .5f), Strip(shoulder, .5f, 1)),
            Seq(Strip(sweep, 0, .5f), Strip(sweep, .5f, 1)),
            Seq(Strip(Curl, 0, .36f), Strip(Curl, 1, .64f))
        },
        [Curl] = new[] { Seq(crescent), Seq(Band(crescent, 1, 0)), Seq(sweep), Seq(hook), Seq(barb) },
        [Inset] = new[] { Seq(stud), Seq(At(slash, .26f, .34f, .74f, .66f)), Seq() },
        [Crown] = new[] { Seq(beam), Seq(Strip(ridge, .16f, .84f)), Seq(Strip(sweep, .12f, .88f)) },
        [Bud] = new[] { Seq(Dot(.5f, 1.36f)), Seq(At(slash, .24f, 1.25f, .71f, 1.42f)) },
        [Foot] = new[] { Seq(At(hook, 1, -.32f, 0, .32f)), Seq(At(spur, .47f, 0, 1, -.31f)), Seq(Band(beam, -.31f, -.04f)) }
    };

    internal static void Derive(bool upper, Pen pen, Field field)
    {
        Expand(upper ? stone : reed, Start, pen, field);
        Connect(pen.strokes);
        // Reflections can put a high accent below the writing line. Move
        // the entire sign by the overhang, keeping the counters intact.
        float shift = 0;
        foreach (var path in pen.strokes)
        {
            float floor = path.Count == 1 ? -.37f : -.407f;
            foreach (Vector2 point in path) shift = Mathf.Max(shift, floor - point.y);
        }
        if (shift > 0)
            foreach (var path in pen.strokes)
                for (int i = 0; i < path.Count; i++) path[i] += Vector2.up * shift;
    }

    static void Expand(Dictionary<Symbol, Part[][]> grammar, Symbol symbol, Pen pen, Field f)
    {
        if (grammar.TryGetValue(symbol, out var choices))
        {
            // End recursive branching before a child would be narrower than two pen widths.
            int count = choices.Length;
            if (symbol == Branch && f.Height < .5f) count = 2;
            var rule = choices[pen.Pick(count)];
            // The first split describes the layout before its strokes are chosen.
            if (pen.layout == null && rule.Length > 1) pen.layout = rule;
            foreach (Part part in rule)
                Expand(grammar, part.symbol, pen, part.Place(f));
            return;
        }

        // Ignore translation, scale and reflection when identifying repeated
        // sequences of terminals within a single generated script.
        pen.trace = (pen.trace << 6) | (uint)symbol;
        switch (symbol)
        {
            case staff: Staff(pen, f); break;
            case slash: Slash(pen, f); break;
            case beam: Beam(pen, f); break;
            case ridge: Ridge(pen, f); break;
            case arch: Arch(pen, f); break;
            case facet: Facet(pen, f); break;
            case spur: Spur(pen, f); break;
            case beak: Beak(pen, f); break;
            case shoulder: Shoulder(pen, f); break;
            case lobe: Lobe(pen, f); break;
            case crescent: Crescent(pen, f); break;
            case hook: Hook(pen, f); break;
            case sweep: Sweep(pen, f); break;
            case wave: Wave(pen, f); break;
            case coil: Coil(pen, f); break;
            case barb: Barb(pen, f); break;
            case bow: Bow(pen, f); break;
            case stud: Stud(pen, f); break;
            default: throw new System.InvalidOperationException("Missing production for " + symbol);
        }
    }

    static Vector2 Project(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 step = b - a;
        if (step.sqrMagnitude < 1e-9f) return a;
        return a + step * Mathf.Clamp01(Vector2.Dot(step, point - a) / step.sqrMagnitude);
    }

    static Vector2 Nearest(Vector2 point, List<Vector2> self, List<List<Vector2>> paths)
    {
        float best = float.MaxValue;
        Vector2 nearest = point + Vector2.up;
        foreach (var other in paths)
        {
            if (other == self) continue;
            for (int i = 1; i < other.Count; i++)
            {
                Vector2 v = Project(point, other[i - 1], other[i]);
                float distance = (point - v).sqrMagnitude;
                if (distance >= best) continue;
                nearest = v;
                best = distance;
            }
        }
        return nearest;
    }

    internal static bool Attached(int index, List<Vector2> self, List<List<Vector2>> paths)
    {
        Vector2 point = self[index];
        if ((Nearest(point, self, paths) - point).sqrMagnitude < 1e-8f) return true;
        // Welding can put the supporting stroke in the same contour.
        for (int i = 1; i < self.Count; i++)
        {
            if (i == index || i == index + 1) continue;
            if (index == 0 && i == self.Count - 1 && point == self[i]) continue;
            if ((Project(point, self[i - 1], self[i]) - point).sqrMagnitude < 1e-8f) return true;
        }
        return false;
    }

    // At text size a narrow slit can look like an accidental broken joint.
    // Reject that expansion instead of connecting through intentional space.
    static bool HasRoom(Vector2 point, int step, List<Vector2> path, List<List<Vector2>> paths)
    {
        float distance = (point - Nearest(point, path, paths)).magnitude;
        if (path.Count == 1) return distance >= .145f;
        if (distance > .0001f && distance < .104f) return false;
        if (path[0] == path[path.Count - 1]) return true;

        // A path may fold back towards its own tip. Exclude only the local
        // arc so that a tight return and a legitimate branch stay distinct.
        float length = 0, closest = 1;
        for (int i = step > 0 ? 1 : path.Count - 2; i >= 0 && i < path.Count; i += step)
        {
            Vector2 a = path[i - step], b = path[i];
            float span = (b - a).magnitude;
            length += span;
            if (length < .18f) continue;
            Vector2 start = Vector2.MoveTowards(b, a, length - .18f);
            closest = Mathf.Min(closest, (Project(point, start, b) - point).magnitude);
        }
        return closest < .0001f || closest >= .098f;
    }

    internal static bool HasSpace(List<List<Vector2>> paths, bool upper)
    {
        int corners = 0;
        float length = 0;
        foreach (var path in paths)
        {
            if (!HasRoom(path[0], 1, path, paths)) return false;
            if (path.Count > 1 && !HasRoom(path[path.Count - 1], -1, path, paths)) return false;
            for (int i = 1; i < path.Count; i++) length += (path[i] - path[i - 1]).magnitude;
            for (int i = 1; i < path.Count - 1; i++)
            {
                Vector2 a = (path[i] - path[i - 1]).normalized;
                Vector2 b = (path[i + 1] - path[i]).normalized;
                float turn = Vector2.Dot(a, b);
                if (turn > .78f) continue;
                // Keep acute returns from folding back into the same ink.
                if (turn < -.91f || ++corners > 6) return false;
                float gap = (path[i] - Nearest(path[i], path, paths)).sqrMagnitude;
                if (gap > 1e-8f && gap < .09f * .09f) return false;
            }
        }
        return length < (upper ? 2.8f : 2.05f);
    }

    // Meet a supporting stroke exactly. Preserve separately placed accents.
    static void Snap(List<Vector2> path, int index, List<List<Vector2>> paths)
    {
        Vector2 v = Nearest(path[index], path, paths);
        if ((path[index] - v).sqrMagnitude < .045f * .045f) path[index] = v;
    }

    static void Connect(List<List<Vector2>> paths)
    {
        foreach (var path in paths)
        {
            if (path.Count < 2) continue;
            Snap(path, 0, paths);
            Snap(path, path.Count - 1, paths);
        }

        // Fuse paths with common endpoints before calculating ink widths.
        // Joining both ends converts matching half-outlines into a closed loop.
        for (int i = 0; i < paths.Count; i++)
        {
            var a = paths[i];
            if (a.Count < 2) continue;
            for (int j = i + 1; j < paths.Count && a[0] != a[a.Count - 1]; j++)
            {
                var b = paths[j];
                if (b.Count < 2 || b[0] == b[b.Count - 1]) continue;
                if (a[0] == b[0] || a[0] == b[b.Count - 1]) a.Reverse();
                if (a[a.Count - 1] == b[b.Count - 1]) b.Reverse();
                if (a[a.Count - 1] != b[0]) continue;
                for (int k = 1; k < b.Count; k++) a.Add(b[k]);
                paths.RemoveAt(j);
                j = i;
            }
        }
    }

    public readonly struct Field
    {
        readonly Vector2 origin, across, up;

        public Field(Vector2 origin, Vector2 across, Vector2 up)
        {
            this.origin = origin;
            this.across = across;
            this.up = up;
        }

        public float Height => up.magnitude;
        public Vector2 At(float x, float y) => origin + across * x + up * y;
        public Field Part(float l, float b, float r, float t) =>
            new Field(At(l, b), across * (r - l), up * (t - b));
        public Field Turn() => new Field(At(1, 0), up, -across);
    }

    public sealed class Pen
    {
        public readonly List<List<Vector2>> strokes = new List<List<Vector2>>();
        public ulong trace;
        public Part[] layout;
        public readonly float cut, rise, bend;
        readonly System.Random random;
        List<Vector2> path;
        Field field;

        public Pen(int seed, float cut, float rise, float bend)
        {
            random = new System.Random(seed);
            this.cut = cut;
            this.rise = rise;
            this.bend = bend;
        }

        public int Pick(int count) => random.Next(count);

        public void Start(Field f, float x, float y)
        {
            field = f;
            path = new List<Vector2> { f.At(x, y) };
            strokes.Add(path);
        }

        public void Line(float x, float y) => path.Add(field.At(x, y));

        public void Bow(float cx, float cy, float x, float y)
        {
            Vector2 a = path[path.Count - 1], b = field.At(cx, cy), c = field.At(x, y);
            const int steps = 12;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1 - t;
                path.Add(a * (u * u) + b * (2 * u * t) + c * (t * t));
            }
        }
    }

    // Staves and cuts. A single point is a full impression of the nib.
    public static void Stud(Pen p, Field f) => p.Start(f, .5f, .5f);

    public static void Staff(Pen p, Field f)
    {
        p.Start(f, 0, 1);
        p.Line(0, 0);
    }

    public static void Slash(Pen p, Field f)
    {
        p.Start(f, 0, 0);
        p.Line(1, 1);
    }

    public static void Beam(Pen p, Field f)
    {
        p.Start(f, 0, 0);
        p.Line(1, p.rise);
    }

    public static void Ridge(Pen p, Field f)
    {
        p.Start(f, 0, 0);
        p.Line(.5f, 1);
        p.Line(1, 0);
    }

    public static void Arch(Pen p, Field f)
    {
        float h = 1 - p.cut;
        p.Start(f, 0, 0);
        p.Line(0, h);
        p.Line(.5f, 1);
        p.Line(1, h);
        p.Line(1, 0);
    }

    public static void Facet(Pen p, Field f)
    {
        p.Start(f, 0, 1);
        p.Line(1 - p.cut, .82f);
        p.Line(1, .5f);
        p.Line(1 - p.cut, .18f);
        p.Line(0, 0);
    }

    public static void Spur(Pen p, Field f)
    {
        p.Start(f, 0, 0);
        p.Line(1 - p.cut, p.rise);
        p.Line(1, 1);
    }

    public static void Beak(Pen p, Field f)
    {
        p.Start(f, 0, 0);
        p.Line(1 - p.cut, 1);
        p.Line(1, .45f);
    }

    // A bent reed changes direction at the shoulder. The short straight
    // between bows keeps a corner even in the roundest hand.
    public static void Shoulder(Pen p, Field f)
    {
        p.Start(f, 0, .64f);
        p.Bow(.16f, .93f, .63f, 1);
        p.Line(1, 1 - p.cut);
        p.Bow(1 - p.bend, .38f, 1, 0);
    }

    public static void Lobe(Pen p, Field f)
    {
        p.Start(f, 0, 1);
        p.Bow(.84f, 1 - p.bend, 1, .63f);
        p.Line(.96f, .35f);
        p.Bow(.85f, .06f, 0, 0);
    }

    public static void Crescent(Pen p, Field f)
    {
        p.Start(f, 1, 1 - p.cut);
        p.Line(.66f, 1);
        p.Bow(0, .94f, 0, .5f);
        p.Bow(0, .14f, .47f, 0);
        p.Line(1, p.cut);
    }

    public static void Hook(Pen p, Field f)
    {
        p.Start(f, 0, 1);
        p.Line(0, .42f);
        p.Bow(.08f, -.28f, 1, .25f);
    }

    public static void Sweep(Pen p, Field f)
    {
        p.Start(f, 0, 1);
        p.Bow(p.bend, .28f, .5f, 0);
        p.Line(.9f, .43f);
        p.Bow(1, .65f, 1, 1);
    }

    public static void Wave(Pen p, Field f)
    {
        p.Start(f, 1, .83f);
        p.Line(.62f, 1);
        p.Bow(-.45f, .75f, .5f, .5f);
        p.Bow(1.45f, .25f, .38f, 0);
        p.Line(0, .17f);
    }

    static void Bow(Pen p, Field f)
    {
        p.Start(f, 0, 0);
        p.Bow(.76f, .11f, 1, 1);
    }

    static void Barb(Pen p, Field f)
    {
        p.Start(f, 0, 0);
        p.Bow(.76f, .09f, 1, .72f);
        p.Line(.56f, 1);
        p.Line(.08f, .68f);
    }

    static void Coil(Pen p, Field f)
    {
        p.Start(f, 1, .11f);
        p.Line(.48f, 0);
        p.Bow(-.04f, .13f, .02f, .66f);
        p.Line(.52f, 1);
        p.Bow(1, .89f, .94f, .55f);
        p.Line(.48f, .44f);
    }
}
