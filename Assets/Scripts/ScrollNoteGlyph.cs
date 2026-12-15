using UnityEngine;
using UnityEngine.UI;

// Draw the eighth note directly so it works with a Latin-only TMP font.
[AddComponentMenu("")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrollNoteGlyph : MaskableGraphic
{
    bool muted;
    Color line;
    public void SetMuted(bool value, Color stripe)
    {
        muted = value;
        line = stripe;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        float s = Mathf.Min(r.width, r.height) / 32f;
        Color c = color;
        if (muted) c = new Color32(183, 132, 87, 255);
        Vector2 origin = r.center;
        // An oval notehead angled slightly upward to the right.
        Vector2 head = origin + s * new Vector2(-4.5f, -7f);
        mesh.AddVert(head, c, Vector2.zero);
        for (int i = 0; i < 20; ++i)
        {
            float a = -i * Mathf.PI * .1f;
            float x = 5.8f * Mathf.Cos(a);
            mesh.AddVert(head + s * new Vector2(x, 4.2f * Mathf.Sin(a) + .32f*x), c, Vector2.zero);
        }
        for (int i = 0; i < 20; ++i) mesh.AddTriangle(0, i+1, (i+1)%20+1);
        Quad(mesh, origin, s, c, -1,-6, -1,12, 1.4f,12, 1.4f,-6);
        Quad(mesh, origin, s, c, .8f,12, 5,8, 7.8f,2, .8f,6);
        Quad(mesh, origin, s, c, 5,8, 8.8f,5, 10,-.5f, 7.8f,2);
        Quad(mesh, origin, s, c, 7.8f,2, 10,-.5f, 8.6f,-4, 8.6f,-.5f);
        if (muted)
        {
            Quad(mesh, origin, s, new Color(.14f,.10f,.08f), -13,9, -9,13, 13,-9, 9,-13);
            Quad(mesh, origin, s, line, -12,10, -10,12, 12,-10, 10,-12);
        }
    }

    static void Quad(VertexHelper mesh, Vector2 center, float s, Color c,
        float ax,float ay,float bx,float by,float cx,float cy,float dx,float dy)
    {
        int n = mesh.currentVertCount;
        mesh.AddVert(center + s*new Vector2(ax,ay),c,Vector2.zero);
        mesh.AddVert(center + s*new Vector2(bx,by),c,Vector2.zero);
        mesh.AddVert(center + s*new Vector2(cx,cy),c,Vector2.zero);
        mesh.AddVert(center + s*new Vector2(dx,dy),c,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);
        mesh.AddTriangle(n,n+2,n+3);
    }
}
