using System.Collections.Generic;
using UnityEngine;

// symbol -> frame + body + mark
// frame  -> none | circle | square | triangle | halfbox
// body   -> stroke | stroke + stroke
// stroke -> horizontal | vertical | diagonal | arc | bend
// mark   -> none | dot | bar | ring
public class SymbolGrammar
{
    // each language gets 3 options for every part
    public List<string> frameOptions = new List<string>();
    public List<string> bodyOptions = new List<string>();
    public List<string> markOptions = new List<string>();

    string[] frameTypes = { "none", "circle", "square", "triangle", "halfbox" };
    string[] strokeTypes = { "horizontal", "vertical", "diagonal", "arc", "bend" };
    string[] markTypes = { "none", "dot", "bar", "ring" };

    System.Random rand;

    public SymbolGrammar(int seed)
    {
        rand = new System.Random(seed);

        while (frameOptions.Count < 3)
        {
            string frame = MakeFrame();
            if (!frameOptions.Contains(frame))
                frameOptions.Add(frame);
        }

        while (bodyOptions.Count < 3)
        {
            string body = MakeBody();
            if (!bodyOptions.Contains(body))
                bodyOptions.Add(body);
        }

        while (markOptions.Count < 3)
        {
            string mark = MakeMark();
            if (!markOptions.Contains(mark))
                markOptions.Add(mark);
        }
    }

    string MakeFrame()
    {
        string type = frameTypes[rand.Next(frameTypes.Length)];
        if (type == "halfbox")
            return type + "_" + rand.Next(4); // which side is open
        return type;
    }

    string MakeBody()
    {
        string a = MakeStroke();
        if (rand.Next(2) == 0)
            return a;

        // don't use the same stroke type twice, two arcs could make a circle
        string b = MakeStroke();
        while (b.Split('_')[0] == a.Split('_')[0])
            b = MakeStroke();

        // a+b and b+a are the same body
        if (string.Compare(a, b) > 0)
        {
            string temp = a;
            a = b;
            b = temp;
        }
        return a + "+" + b;
    }

    string MakeStroke()
    {
        string type = strokeTypes[rand.Next(strokeTypes.Length)];
        // v = which position or direction
        int v;
        if (type == "horizontal" || type == "vertical")
            v = rand.Next(3);
        else if (type == "diagonal")
            v = rand.Next(2);
        else
            v = rand.Next(4);
        return type + "_" + v;
    }

    string MakeMark()
    {
        string type = markTypes[rand.Next(markTypes.Length)];
        if (type == "none")
            return type;
        return type + "_" + rand.Next(2); // 0 above, 1 below
    }

    // n should be 0-26
    public List<List<Vector2>> GetSymbol(int n)
    {
        string frame = frameOptions[n % 3];
        string body = bodyOptions[(n / 3) % 3];
        string mark = markOptions[(n / 9) % 3];

        List<List<Vector2>> strokes = new List<List<Vector2>>();
        AddFrame(frame, strokes);
        string[] bodyStrokes = body.Split('+');
        for (int i = 0; i < bodyStrokes.Length; i++)
            AddStroke(bodyStrokes[i], strokes);
        AddMark(mark, strokes);
        return strokes;
    }

    void AddFrame(string name, List<List<Vector2>> strokes)
    {
        float s = 0.5f;
        if (name == "circle")
            strokes.Add(Arc(Vector2.zero, s, 0, 360));
        else if (name == "square")
            strokes.Add(new List<Vector2> { new Vector2(-s, -s), new Vector2(-s, s), new Vector2(s, s), new Vector2(s, -s), new Vector2(-s, -s) });
        else if (name == "triangle")
            strokes.Add(new List<Vector2> { new Vector2(0, 0.55f), new Vector2(-0.55f, -0.45f), new Vector2(0.55f, -0.45f), new Vector2(0, 0.55f) });
        // halfbox 0-3 is open at the top, bottom, right, left
        else if (name == "halfbox_0")
            strokes.Add(new List<Vector2> { new Vector2(-s, s), new Vector2(-s, -s), new Vector2(s, -s), new Vector2(s, s) });
        else if (name == "halfbox_1")
            strokes.Add(new List<Vector2> { new Vector2(-s, -s), new Vector2(-s, s), new Vector2(s, s), new Vector2(s, -s) });
        else if (name == "halfbox_2")
            strokes.Add(new List<Vector2> { new Vector2(s, s), new Vector2(-s, s), new Vector2(-s, -s), new Vector2(s, -s) });
        else if (name == "halfbox_3")
            strokes.Add(new List<Vector2> { new Vector2(-s, s), new Vector2(s, s), new Vector2(s, -s), new Vector2(-s, -s) });
    }

    void AddStroke(string name, List<List<Vector2>> strokes)
    {
        string type = name.Split('_')[0];
        int v = int.Parse(name.Split('_')[1]);
        float b = 0.3f;

        if (type == "horizontal")
        {
            float y = 0.15f - v * 0.15f;
            strokes.Add(new List<Vector2> { new Vector2(-b, y), new Vector2(b, y) });
        }
        else if (type == "vertical")
        {
            float x = -0.15f + v * 0.15f;
            strokes.Add(new List<Vector2> { new Vector2(x, -b), new Vector2(x, b) });
        }
        else if (type == "diagonal")
        {
            if (v == 0)
                strokes.Add(new List<Vector2> { new Vector2(-b, -b), new Vector2(b, b) });
            else
                strokes.Add(new List<Vector2> { new Vector2(-b, b), new Vector2(b, -b) });
        }
        else if (type == "arc")
        {
            // half circle that opens up, down, right or left
            float[] startAngles = { 180, 0, 90, -90 };
            strokes.Add(Arc(Vector2.zero, 0.25f, startAngles[v], 180));
        }
        else if (type == "bend")
        {
            // an L shape turned 4 ways
            if (v == 0)
                strokes.Add(new List<Vector2> { new Vector2(-b, b), new Vector2(-b, -b), new Vector2(b, -b) });
            else if (v == 1)
                strokes.Add(new List<Vector2> { new Vector2(-b, -b), new Vector2(-b, b), new Vector2(b, b) });
            else if (v == 2)
                strokes.Add(new List<Vector2> { new Vector2(b, b), new Vector2(b, -b), new Vector2(-b, -b) });
            else
                strokes.Add(new List<Vector2> { new Vector2(-b, b), new Vector2(b, b), new Vector2(b, -b) });
        }
    }

    void AddMark(string name, List<List<Vector2>> strokes)
    {
        if (name == "none")
            return;

        string type = name.Split('_')[0];
        int v = int.Parse(name.Split('_')[1]);
        float y = 0.75f;
        if (v == 1)
            y = -0.75f;

        if (type == "dot")
            strokes.Add(new List<Vector2> { new Vector2(-0.01f, y), new Vector2(0.01f, y) });
        else if (type == "bar")
            strokes.Add(new List<Vector2> { new Vector2(-0.15f, y), new Vector2(0.15f, y) });
        else if (type == "ring")
            strokes.Add(Arc(new Vector2(0, y), 0.07f, 0, 360));
    }

    List<Vector2> Arc(Vector2 center, float radius, float startAngle, float angle)
    {
        List<Vector2> points = new List<Vector2>();
        int steps = 32;
        for (int i = 0; i <= steps; i++)
        {
            float a = (startAngle + angle * i / steps) * Mathf.Deg2Rad;
            points.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }
        return points;
    }
}
