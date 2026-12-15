using UnityEngine;
using UnityEngine.UI;

// Small pen models for the reader's annotations. Coordinates are written
// in pairs on a ten-unit grid, with the baseline at 9, A-C below it and a space for lifts.
static class PenLetters
{
    static readonly string[] Ductus =
    {
        "195089 2666", "1019 105071735415 457587795919",
        "8170301206184988", "1019 10407385874819",
        "80101989 1464", "801019 1464", "8270401206184978878545",
        "1019 8089 1484", "2070 4049 2979", "3080 6067482907",
        "1019 8016 3489", "101989", "0910458099",
        "19108980", "4011020618497887827040", "19106081836515",
        "4011020618497887827040 568A", "19106081836515 4589",
        "8170301213447587793918", "1090 5059", "10172959788780",
        "104980", "0029456980", "1089 8019", "104580 4549", "10801989 3565",

        "7363331517496773 737989", "1119 1633637577581918",
        "73633315175978", "707988 73633315174967",
        "176574633315174978", "816040322B1C 1464",
        "7363331517496773 737A5C2C0B", "1019 163353656979",
        "33535978 4142", "635A3C1B 6162", "1019 7317 4579",
        "30374968", "1319 15334449 4673858998", "1319 153363757988",
        "336374775928161433", "131C 15336376785919",
        "7363331517496773 737C", "2329 26436374",
        "73633324355768592918", "40475978 1373",
        "1317496773 737988", "134973", "0319456983",
        "1379 7319", "1317486773 737A5C2C1B", "13731979"
    };

    public static void Write(VertexHelper mesh, char letter, Vector2 baseline, float scale, Color32 ink, float t)
    {
        int index = SymbolGrammar.Index(letter);
        if (index < 0) return;
        string model = Ductus[index];
        float size = scale * (index < 26 ? 2.1f : 1.9f);
        float remaining = t * ((model.Length - 2) / 2);
        Vector2 last = default;
        bool lift = true;
        for (int i = 0; i < model.Length && remaining > 0;)
        {
            if (model[i] == ' ')
            {
                lift = true;
                ++i;
                continue;
            }
            float x = model[i++] - '0' - 4.5f;
            char level = model[i++];
            float y = level <= '9' ? '9' - level : 'A' - level - 1;
            Vector2 p = baseline + size * new Vector2(x + .15f * y, y);
            if (!lift)
            {
                Vector2 d = p - last;
                Vector2 n = new Vector2(-d.y, d.x).normalized;
                n *= scale * (.89f + .34f * Mathf.Abs(n.x));
                Vector2 end = Vector2.Lerp(last, p, remaining);
                Vector2 tip = .52f * scale * d.normalized;
                int a = mesh.currentVertCount;
                mesh.AddVert(last - tip - n, ink, Vector2.zero);
                mesh.AddVert(last - tip + n, ink, Vector2.zero);
                mesh.AddVert(end + tip + n, ink, Vector2.zero);
                mesh.AddVert(end + tip - n, ink, Vector2.zero);
                mesh.AddTriangle(a, a+1, a+2);
                mesh.AddTriangle(a, a+2, a+3);
                remaining--;
            }
            last = p;
            lift = false;
        }
    }
}
