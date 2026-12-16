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
        Motif, Pair, Wing, Stack, Tile, Stroke,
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

    // Free and paired strokes have more distinct outcomes than fixed motifs.
    static readonly Part[][] starts = {
        Seq(Stack), Seq(Stack), Seq(Stack), Seq(Pair), Seq(Pair), Seq(Pair), Seq(Motif)
    };

    // Independently placed strokes share the edges and midpoints of a field.
    static readonly Part[][] layers = {
        Seq(Tile), Seq(Stroke, Tile), Seq(Tile, Tile), Seq(Tile, Tile, Tile), Seq(Tile, Tile, Tile, Tile)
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
        [Start] = starts,
        [Pair] = new[] {
            Seq(Strip(Wing, 0, .5f), Strip(Wing, 1, .5f)),
            Seq(Strip(staff, .5f, 1), At(Wing, .5f, .3f, 1, 1), At(Wing, .5f, .7f, 0, 0)),
            Seq(Band(Wing, 0, .5f), At(Wing, 1, 1, 0, .5f)),
            Seq(At(Wing, 0, 0, .6f, .5f), At(Wing, 1, 1, .4f, .5f)),
            Seq(Strip(Wing, .5f, 0), At(Wing, .5f, 1, 1, .18f)),
            Seq(At(Wing, .5f, .45f, 0, 1), At(Wing, .5f, .45f, 1, 1), At(staff, .5f, 0, 1, .45f)),
            Seq(At(Wing, 0, .5f, 1, 1), At(Wing, 0, .5f, .62f, 0))
        },
        [Wing] = new[] {
            Seq(slash), Seq(ridge), Seq(arch), Seq(facet), Seq(beak), Seq(spur),
            Seq(Turn(ridge, 1, 0, 0, 1)), Seq(Turn(arch, 1, 0, 0, 1)), Seq(Band(slash, 0, .5f))
        },
        [Motif] = new[] {
            Seq(Body), Seq(Body), Seq(Split), Seq(Seal),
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
        [Start] = starts,
        [Pair] = new[] {
            Seq(Strip(Wing, 0, .5f), Strip(Wing, 1, .5f)),
            Seq(Strip(staff, .5f, 1), At(Wing, .5f, .34f, 1, 1.21f), At(Wing, .5f, .66f, 0, -.21f)),
            Seq(Band(Wing, -.1f, .5f), At(Wing, 1, 1.1f, 0, .5f)),
            Seq(At(Wing, 0, -.2f, .72f, .5f), At(Wing, 1, 1.2f, .28f, .5f)),
            Seq(Strip(Wing, .5f, 0), At(Wing, .5f, 1, 1, -.3f)),
            Seq(At(Wing, .5f, .34f, 0, 1), At(Wing, .5f, .34f, 1, 1), At(staff, .5f, -.39f, 1, .34f)),
            Seq(At(Wing, 0, .55f, 1, 1.16f), At(Wing, 0, .55f, .62f, -.18f))
        },
        [Wing] = new[] {
            Seq(bow), Seq(lobe), Seq(Band(hook, 1, 0)), Seq(barb), Seq(Band(sweep, 1, 0)),
            Seq(Band(shoulder, 1, 0)), Seq(At(sweep, 1, 1, 0, 0)), Seq(At(bow, 1, 1, 0, 0))
        },
        [Motif] = new[] {
            Seq(Body), Seq(Body), Seq(Body, Bud), Seq(Spine, Side),
            Seq(Split), Seq(Curl, Foot), Seq(Sprig), Seq(Seal),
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

    internal readonly struct Mark
    {
        public readonly Symbol symbol, source;
        public readonly Field field, slot;

        public Mark(Symbol symbol, Field field, Symbol source, Field slot)
        {
            this.symbol = symbol;
            this.field = field;
            this.source = source;
            this.slot = slot;
        }
    }

    internal static void Derive(bool upper, Pen pen, Field field, SymbolInk.Nib nib)
    {
        var grammar = upper ? stone : reed;
        var roots = grammar[Start];
        var family = roots[pen.Pick(roots.Length)][0].symbol;
        var layouts = grammar[family];
        var layout = layouts[pen.Pick(layouts.Length)];
        Expand(grammar, layout, pen, field);
        Draw(pen);
        int excess = nib.Overprint(pen.strokes);
        if (excess == 0) return;

        int count = pen.marks.Count;
        int blocked = 0;
        for (int step = 0; step < 2 * count; step++)
        {
            int index = Conflict(pen, nib, blocked);
            if (index < 0) break;
            int previous = excess;
            bool tile = family == Stack && layout[index].symbol == Tile;
            excess = Revise(grammar, pen, nib, index, field, tile, excess);
            if (excess == 0) return;
            // If one side of a joint cannot move, try the other side.
            blocked = excess == previous ? blocked | (1 << index) : 0;
            Draw(pen);
            nib.Overprint(pen.strokes);
        }

        // Two conflicting strokes can require a simultaneous change. Keep
        // unaffected slots fixed while trying the enclosing production.
        int keep = 0;
        if (family == Stack || family == Pair)
        {
            Trace(pen);
            for (int i = 0; i < count; i++)
                if (nib.Contact(pen.strokes[i], pen.strokes) == 0) keep |= 1 << i;
        }
        var saved = pen.marks.ToArray();
        // Fixed motifs can exhaust their child rules. Even when changing
        // their layout, keep the original number of terminals.
        for (int retry = 0; retry < 192; ++retry)
        {
            pen.marks.Clear();
            if (family == Motif && retry >= 4) layout = layouts[pen.Pick(layouts.Length)];
            Expand(grammar, layout, pen, field);
            if (pen.marks.Count != count) continue;
            if (retry < 32 && keep != 0)
                for (int i = 0; i < count; i++)
                    if ((keep & (1 << i)) != 0) pen.marks[i] = saved[i];
            Draw(pen);
            int score = nib.Overprint(pen.strokes);
            if (score == 0) return;
            if (score >= excess) continue;
            excess = score;
            pen.marks.CopyTo(saved);
        }
        pen.marks.Clear();
        pen.marks.AddRange(saved);
        Draw(pen);
    }

    // Welding hides the boundaries between terminals. Sample each original
    // path against the overlap mask of the joined glyph.
    static int Conflict(Pen pen, SymbolInk.Nib nib, int blocked)
    {
        Trace(pen);
        int index = -1, most = 0;
        for (int i = 0; i < pen.marks.Count; i++)
        {
            if (pen.marks[i].source == Start || (blocked & (1 << i)) != 0) continue;
            int contact = nib.Contact(pen.strokes[i], pen.strokes);
            if (contact <= most) continue;
            most = contact;
            index = i;
        }
        return index;
    }

    static int Revise(Dictionary<Symbol, Part[][]> grammar, Pen pen, SymbolInk.Nib nib,
        int index, Field field, bool tile, int excess)
    {
        var old = pen.marks[index];
        var choices = grammar[old.source];
        int first = pen.Pick(choices.Length);
        var best = old;
        int original = excess;
        // Exhaust the strokes in the current slot before moving a free tile.
        for (int j = 0; j < choices.Length + (tile ? 16 : 0); ++j)
        {
            Field slot = old.slot;
            if (j >= choices.Length)
            {
                if (excess < original) break;
                slot = tiles[pen.Pick(tiles.Length)][0].Place(field);
            }
            var rule = choices[(first + j) % choices.Length];
            if (rule.Length != 1 || grammar.ContainsKey(rule[0].symbol)) continue;
            var part = rule[0];
            pen.marks[index] = new Mark(part.symbol, part.Place(slot), old.source, slot);
            Draw(pen);
            int score = nib.Overprint(pen.strokes);
            if (score == 0) return 0;
            if (score >= excess) continue;
            best = pen.marks[index];
            excess = score;
        }
        pen.marks[index] = best;
        return excess;
    }

    static void Expand(Dictionary<Symbol, Part[][]> grammar, Part[] rule, Pen pen, Field field,
        Symbol source = Start)
    {
        foreach (Part part in rule)
        {
            var symbol = part.symbol;
            var f = part.Place(field);
            if (!grammar.TryGetValue(symbol, out var choices))
            {
                pen.marks.Add(new Mark(symbol, f, rule.Length == 1 ? source : Start, field));
                continue;
            }
            // Stop branching before the child would be narrower than two nib widths.
            int count = symbol == Branch && f.Height < .5f ? 2 : choices.Length;
            Expand(grammar, choices[pen.Pick(count)], pen, f, symbol);
        }
    }

    static void Trace(Pen pen)
    {
        pen.strokes.Clear();
        foreach (var mark in pen.marks) StrokePath(mark.symbol, pen, mark.field);
    }

    static void Draw(Pen pen)
    {
        Trace(pen);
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

    static void StrokePath(Symbol symbol, Pen pen, Field f)
    {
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
        internal readonly List<Mark> marks = new List<Mark>(4);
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
