using UnityEngine;
using UnityEngine.UI;

// A small vector skin for uGUI. No texture import or material reference is needed.
[AddComponentMenu("")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrollPlaque : MaskableGraphic
{
    Color face, trim;
    bool gems;
    readonly Vector2[] corners = new Vector2[8];

    public void Style(Color fill, Color metal, bool ornaments)
    {
        face = fill;
        trim = metal;
        gems = ornaments;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (r.width < 16 || r.height < 16) return;
        float u = Mathf.Min(1f, r.height / 42f, r.width / 80f);
        Color ink = new Color32(52, 32, 19, 255);
        Color shine = Color.Lerp(trim, Color.white, .32f);
        Frame(vh, r, 0, -2.2f * u, 8*u, new Color(0,0,0,.18f), new Color(0,0,0,.26f));
        Frame(vh, r, 0, 0, 8*u, ink, ink);
        Frame(vh, r, 1.2f*u, 0, 7*u, shine, Color.Lerp(trim, ink, .33f));
        Frame(vh, r, 2.7f*u, 0, 6*u, Color.Lerp(face, ink, .42f), face);
        Frame(vh, r, 4.6f*u, 0, 5*u, Color.Lerp(trim, face, .25f), Color.Lerp(trim, face, .5f));
        Frame(vh, r, 5.5f*u, 0, 4*u, Color.Lerp(face, Color.white, .09f), Color.Lerp(face, Color.black, .10f));
        if (gems && r.width > 75)
        {
            Diamond(vh, r.xMin + 13*u, r.center.y, 3.2f*u, shine);
            Diamond(vh, r.xMax - 13*u, r.center.y, 3.2f*u, shine);
        }
    }

    void Frame(VertexHelper vh, Rect rect, float inset, float dy, float cut, Color top, Color bottom)
    {
        float left = rect.xMin + inset, right = rect.xMax - inset;
        float high = rect.yMax - inset + dy, low = rect.yMin + inset + dy;
        corners[0] = new Vector2(left + cut, high);
        corners[1] = new Vector2(right - cut, high);
        corners[2] = new Vector2(right, high - cut);
        corners[3] = new Vector2(right, low + cut);
        corners[4] = new Vector2(right - cut, low);
        corners[5] = new Vector2(left + cut, low);
        corners[6] = new Vector2(left, low + cut);
        corners[7] = new Vector2(left, high - cut);
        int start = vh.currentVertCount;
        foreach (var p in corners)
        {
            var tint = Color.Lerp(bottom, top, (p.y - low) / (high - low)) * color;
            vh.AddVert(p, tint, Vector2.zero);
        }
        for (int i = 1; i < 7; i++) vh.AddTriangle(start, start+i, start+i+1);
    }

    void Diamond(VertexHelper vh, float x, float y, float d, Color tint)
    {
        int n = vh.currentVertCount;
        tint *= color;
        vh.AddVert(new Vector2(x-d,y), tint, Vector2.zero);
        vh.AddVert(new Vector2(x,y+d), tint, Vector2.zero);
        vh.AddVert(new Vector2(x+d,y), tint, Vector2.zero);
        vh.AddVert(new Vector2(x,y-d), tint, Vector2.zero);
        vh.AddTriangle(n,n+1,n+2);
        vh.AddTriangle(n,n+2,n+3);
    }
}
