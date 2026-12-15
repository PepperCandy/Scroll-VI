using UnityEngine;

public class SymbolDrawer : MonoBehaviour
{
    public int seed;
    [Range(.07f, .16f)] public float lineWidth = .12f;
    public bool useTurtle;
    public Font labelFont;

    Texture2D atlas;
    GUIStyle label;
    public static readonly Color Ink = new Color(.18f, .14f, .11f);
    public static readonly Color Rust = new Color(.55f, .25f, .12f);

    void Start() => Draw();

    public void Draw()
    {
        if (atlas == null) atlas = SymbolInk.Create(128);
        SymbolInk.Draw(atlas, seed, useTurtle, Ink, lineWidth);
    }

    void OnDestroy() => Destroy(atlas);

    public void ShowChart(Rect area)
    {
        if (Event.current.type != EventType.Repaint || atlas == null) return;
        if (label == null)
        {
            label = new GUIStyle { font = labelFont, alignment = TextAnchor.MiddleCenter };
            label.normal.textColor = Rust;
        }

        const int columns = 13;
        float pitch = area.width / columns;
        float rowHeight = area.height / (useTurtle ? 2 : 4);
        float size = Mathf.Min(pitch, rowHeight * .76f);
        label.fontSize = Mathf.RoundToInt(size * .22f);
        int count = useTurtle ? SymbolInk.TurtleCount : SymbolGrammar.Count;
        for (int i = 0; i < count; i++)
        {
            float x = area.x + (i % columns + .5f) * pitch;
            float y = area.y + (i / columns + .5f) * rowHeight - size * .62f;
            ShowGlyph(i, x, y, size);
            char c = (char)((i < SymbolGrammar.CaseSize ? 'A' : 'a') + i % SymbolGrammar.CaseSize);
            GUI.Label(new Rect(x - pitch / 2, y + size, pitch, size * .25f), c.ToString(), label);
        }
    }

    public void ShowSample(Rect area, string text)
    {
        if (Event.current.type != EventType.Repaint || atlas == null || text.Length == 0) return;
        float size = Mathf.Min(area.height, area.width / (1 + .8f * (text.Length - 1)));
        float x = area.center.x - .4f * size * (text.Length - 1);
        foreach (char c in text)
        {
            int index = SymbolGrammar.Index(c);
            if (index >= 0)
                ShowGlyph(useTurtle ? index % SymbolGrammar.CaseSize : index, x, area.center.y - size / 2, size);
            x += size * .8f;
        }
    }

    void ShowGlyph(int index, float x, float y, float size)
    {
        float w = 1f / SymbolInk.Columns, h = 1f / SymbolInk.Rows;
        var uv = new Rect(index % SymbolInk.Columns * w, index / SymbolInk.Columns * h, w, h);
        Color saved = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTextureWithTexCoords(new Rect(x - size / 2, y, size, size), atlas, uv);
        GUI.color = saved;
    }
}
