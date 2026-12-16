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

        var nib = new SymbolInk.Nib(24, .155f / 1.8f);
        for (int index = 0; index < Count; index++)
        {
            var pen = Expand(index, nib);
            glyphs[index] = pen.strokes;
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

    Pen Expand(int index, SymbolInk.Nib nib)
    {
        bool upper = index < CaseSize;
        // Mix the ordinal before drawing. Consecutive Random seeds otherwise
        // give adjacent symbols correlated facing and stroke choices.
        uint key = unchecked((uint)(seed * 7919 + index * 104729));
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
        Derive(upper, pen, field, nib);
        return pen;
    }
}
