using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One layer per paragraph. The ciphertext stays in TMP, so a note never changes
// the line breaks, the scroll position or the character under the pointer.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrollMarks : MaskableGraphic
{
    static readonly Color32 Crimson = new Color32(162, 38, 18, 255);
    static readonly Color32 Rust = new Color32(184, 54, 25, 255);
    static readonly Color32 Pencil = new Color32(130, 47, 21, 255);
    const float CircleTime = .13f, WriteTime = .26f;
    TMP_Text row;
    RectTransform viewport;
    Dictionary<int, int> offsets;
    ScrollGuesses guesses;
    readonly float[] typedAt = new float[SymbolGrammar.Count + 1];
    float[] starts;
    float focusAt;
    int selected, focus = -1;
    bool changed;
    float opened;

    public void Bind(TMP_Text label, RectTransform view, Dictionary<int, int> cells,
        ScrollGuesses notes)
    {
        row = label;
        viewport = view;
        offsets = cells;
        guesses = notes;
        enabled = true;
        raycastTarget = false;
        row.OnPreRenderText -= Layout;
        row.OnPreRenderText += Layout;
        selected = 0;
        focus = -1;
        starts = null;
        opened = Time.unscaledTime;
        System.Array.Fill(typedAt, -1f);
        // Frame and Turtle can swap ink without changing a single TMP character.
        // Rebuild the mesh so Layout starts the new strokes and restores hit tests.
        row.havePropertiesChanged = true;
        SetVerticesDirty();
    }

    protected override void OnDisable()
    {
        if (row != null) row.OnPreRenderText -= Layout;
        base.OnDisable();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (row != null) row.OnPreRenderText += Layout;
    }

    public void Focus(int id, int index, int edited)
    {
        if (id != selected || index != focus) focusAt = Time.unscaledTime;
        focus = index;
        selected = id;
        if (edited != 0) typedAt[edited] = Time.unscaledTime;
        SetVerticesDirty();
    }

    bool Capital(int id) => !guesses.FoldsCase && id <= SymbolGrammar.CaseSize;

    void Layout(TMP_TextInfo text)
    {
        if (starts == null || starts.Length != text.characterCount)
        {
            starts = new float[text.characterCount];
            System.Array.Fill(starts, float.PositiveInfinity);
        }
        for (int i = 0; i < text.characterCount; ++i)
        {
            var ch = text.characterInfo[i];
            if (!ch.isVisible || !offsets.TryGetValue(ch.index, out int id) || !Capital(id)) continue;
            var v = text.meshInfo[ch.materialReferenceIndex].vertices;
            Vector3 mid = (ch.bottomLeft + ch.topRight) * .5f;
            for (int j = ch.vertexIndex; j < ch.vertexIndex + 4; ++j)
                v[j] = mid + (v[j] - mid) * 1.15f + Vector3.up * row.fontSize * .045f;
        }
        changed = true;
        Advance(text, true);
    }

    void LateUpdate()
    {
        if (starts == null || row == null || !row.isActiveAndEnabled) return;
        var info = row.textInfo;
        if (info.characterCount != starts.Length) return;
        if (Advance(info, false))
            row.UpdateVertexData(TMP_VertexDataUpdateFlags.Uv2 | TMP_VertexDataUpdateFlags.Colors32);
        if (!changed) return;
        changed = false;
        SetVerticesDirty();
    }

    // Each occurrence has a clock. Scrolling reveals new lines without
    // restarting a line when it returns to the viewport.
    bool Advance(TMP_TextInfo text, bool layout)
    {
        float now = Time.unscaledTime;
        bool dirty = false;
        Rect bounds = viewport.rect;
        Matrix4x4 page = viewport.worldToLocalMatrix * row.transform.localToWorldMatrix;
        bool opening = now - opened < .15f;
        for (int i = 0; i < text.characterCount; ++i)
        {
            var ch = text.characterInfo[i];
            if (!ch.isVisible) continue;
            bool glyph = offsets.TryGetValue(ch.index, out int id);
            if (!glyph && !char.IsPunctuation(ch.character)) continue;
            if (float.IsPositiveInfinity(starts[i]))
            {
                Vector3 point = page.MultiplyPoint3x4((ch.bottomLeft + ch.topRight) * .5f);
                if (point.y > bounds.yMin - row.fontSize * .42f && point.y < bounds.yMax + row.fontSize * .42f)
                {
                    float across = Mathf.InverseLerp(bounds.xMin, bounds.xMax, point.x);
                    float down = Mathf.InverseLerp(bounds.yMax, bounds.yMin, point.y);
                    starts[i] = opening ? now + .92f * across + 2.8f * down : now + .32f * across;
                    if (!glyph) starts[i] += .35f;
                }
                else if (!layout) continue;
            }
            if (!glyph)
            {
                var colors = text.meshInfo[ch.materialReferenceIndex].colors32;
                byte alpha = now < starts[i] ? (byte)0 : ch.color.a;
                if (colors[ch.vertexIndex].a == alpha) continue;
                for (int j = ch.vertexIndex; j < ch.vertexIndex + 4; ++j) colors[j].a = alpha;
                dirty = true;
                continue;
            }
            float progress = Mathf.Clamp01((now - starts[i]) / (Capital(id) ? .49f : .38f));
            var uv = text.meshInfo[ch.materialReferenceIndex].uvs2;
            if (!layout && uv[ch.vertexIndex].x == progress) continue;
            for (int j = ch.vertexIndex; j < ch.vertexIndex + 4; ++j) uv[j].x = progress;
            dirty = true;
            if (guesses.Get(id) != 0) changed = true;
        }
        return dirty;
    }

    public bool Visible(int i) => starts != null && i < starts.Length && Time.unscaledTime >= starts[i] + .05f;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (row == null || starts == null || starts.Length != row.textInfo.characterCount) return;
        float now = Time.unscaledTime, scale = row.fontSize / 39;
        float trace = Mathf.Clamp01((now - focusAt) / CircleTime);
        if (selected != 0 && trace < 1) changed = true;
        for (int i = 0; i < starts.Length; ++i)
        {
            var ch = row.textInfo.characterInfo[i];
            if (!ch.isVisible || !offsets.TryGetValue(ch.index, out int id)) continue;
            Vector2 p = (ch.bottomLeft + ch.topRight) * .5f;
            if (id == selected)
            {
                if (i == focus)
                {
                    Vector2 mid = Capital(id) ? p + Vector2.up * (1.8f * scale) : p;
                    Circle(mesh, mid, scale * (Capital(id) ? 1.15f : 1), trace);
                }
                else Line(mesh, p - Vector2.up * scale * (Capital(id) ? 20 : 17), scale, Mathf.Min(1, trace * 1.7f));
            }
            char letter = guesses.Get(id);
            if (letter == 0 || now < starts[i]) continue;
            float age = now - Mathf.Max(typedAt[id], starts[i] + .3f);
            if (age < WriteTime) changed = true;
            if (age > 0)
                PenLetters.Write(mesh, letter, p - Vector2.up * (41 * scale), scale,
                    guesses.Italic(id) ? Folio.Brown : Pencil, Mathf.Clamp01(age / WriteTime));
        }
    }

    static void Pair(VertexHelper mesh, Vector2 p, Vector2 n, Color32 ink, bool first)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(p + n, ink, Vector2.zero);
        mesh.AddVert(p - n, ink, Vector2.zero);
        if (first) return;
        mesh.AddTriangle(i - 2, i, i - 1);
        mesh.AddTriangle(i, i + 1, i - 1);
    }

    static void Line(VertexHelper mesh, Vector2 p, float scale, float t)
    {
        for (int i = 0; i <= 10; ++i)
        {
            float s = i * .1f * t;
            float dy = 1.6f * (s - .5f) + .22f * Mathf.Sin(s * 5) + .3f * s * s;
            float width = 1.33f * (.10f + .87f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * s)), .62f)) * (1.3f - .7f * s);
            Pair(mesh, p + scale * new Vector2(24 * (s - .5f), dy), scale * width * new Vector2(.7f, 1), Rust, i == 0);
        }
    }

    static void Circle(VertexHelper mesh, Vector2 p, float scale, float t)
    {
        for (int j = 0; j <= 56; ++j)
        {
            float s = j / 56f * t, a = 1.17f + 7.2f * s;
            float x = Mathf.Cos(a), y = Mathf.Sin(a);
            float press = Mathf.Pow(Mathf.Max(0, Mathf.Sin(s * Mathf.PI)), .48f);
            float w = (.34f + 1.1f * press) * (.71f + .34f * Mathf.Abs(x - .5f * y));
            var q = new Vector2(x * (16.9f + s * 1.3f) + y * 1.6f + .35f * Mathf.Sin(3 * a),
                y * (18 + s * 3.1f) + x * .9f + .42f * Mathf.Cos(4 * a));
            Pair(mesh, p + q * scale, new Vector2(x,y) * (w * scale), Crimson, j == 0);
        }
    }
}
