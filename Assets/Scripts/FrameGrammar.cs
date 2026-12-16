using System.Collections.Generic;
using UnityEngine;

// symbol -> frame + body + mark
// frame  -> none | circle | square | triangle | halfbox
// body   -> stroke | stroke + stroke
// stroke -> horizontal | vertical | diagonal | arc | bend
// mark   -> none | dot | bar | ring
//
// body lines all start at the center and stop right on the frame,
// so they only meet at the center or on the frame and never stick out
internal sealed class FrameGrammar
{
    // each language gets 3 options for every part
    readonly List<string> frameOptions = new List<string>();
    readonly List<string> bodyOptions = new List<string>();
    readonly List<string> markOptions = new List<string>();

    readonly string[] frameTypes = { "none", "circle", "square", "triangle", "halfbox" };
    readonly string[] strokeTypes = { "horizontal", "vertical", "diagonal", "arc", "bend" };
    readonly string[] markTypes = { "none", "dot", "bar", "ring" };

    readonly Vector2 triTop = new Vector2(0, 0.56f);
    readonly Vector2 triLeft = new Vector2(-0.485f, -0.28f);
    readonly Vector2 triRight = new Vector2(0.485f, -0.28f);

    readonly System.Random rand;

    public FrameGrammar(int seed)
    {
        rand = new System.Random(seed);

        while (frameOptions.Count < 3)
        {
            string frame = MakeFrame();
            if (!frameOptions.Contains(frame))
                frameOptions.Add(frame);
        }

        // different names can still draw the same thing, so compare how they look
        List<string> bodyLooks = new List<string>();
        while (bodyOptions.Count < 3)
        {
            string body = MakeBody();
            if (!bodyLooks.Contains(BodyLook(body)))
            {
                bodyOptions.Add(body);
                bodyLooks.Add(BodyLook(body));
            }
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
            return type + "_" + rand.Next(4);
        return type;
    }

    string MakeBody()
    {
        while (true)
        {
            string a = MakeStroke();
            if (rand.Next(2) == 0)
                return a;

            // don't use the same stroke type twice
            string b = MakeStroke();
            while (b.Split('_')[0] == a.Split('_')[0])
                b = MakeStroke();

            if (LooksOk(a + "+" + b))
                return a + "+" + b;
        }
    }

    // the number after _ is which way it faces, 8 directions: 0 = right, 2 = up, 4 = left, 6 = down
    string MakeStroke()
    {
        string type = strokeTypes[rand.Next(strokeTypes.Length)];
        int v = 0;
        if (type == "diagonal")
            v = rand.Next(2);
        else if (type == "arc" || type == "bend")
            v = rand.Next(8);
        return type + "_" + v;
    }

    string MakeMark()
    {
        string type = markTypes[rand.Next(markTypes.Length)];
        if (type == "none")
            return type;
        return type + "_" + rand.Next(2);
    }

    // marks which directions have a line going out from the center, returns the arc direction or -1
    int GetLines(string body, bool[] used)
    {
        int arc = -1;
        string[] strokes = body.Split('+');
        for (int i = 0; i < strokes.Length; i++)
        {
            string type = strokes[i].Split('_')[0];
            int v = int.Parse(strokes[i].Split('_')[1]);

            if (type == "horizontal")
            {
                used[0] = true;
                used[4] = true;
            }
            else if (type == "vertical")
            {
                used[2] = true;
                used[6] = true;
            }
            else if (type == "diagonal")
            {
                used[1 + v * 2] = true;
                used[5 + v * 2] = true;
            }
            else if (type == "bend")
            {
                used[v] = true;
                used[(v + 2) % 8] = true;
            }
            else if (type == "arc")
            {
                arc = v;
            }
        }
        return arc;
    }

    string BodyLook(string body)
    {
        bool[] used = new bool[8];
        int arc = GetLines(body, used);
        string look = "arc" + arc + " ";
        for (int d = 0; d < 8; d++)
        {
            if (used[d])
                look += d;
        }
        return look;
    }

    // a line right next to the end of the arc looks like they almost touch, so skip those
    bool LooksOk(string body)
    {
        bool[] used = new bool[8];
        int arc = GetLines(body, used);
        if (arc == -1)
            return true;
        return !used[(arc + 1) % 8] && !used[(arc + 7) % 8];
    }

    // n should be 0-26
    public List<List<Vector2>> GetSymbol(int n)
    {
        string frame = frameOptions[n % 3];
        string body = bodyOptions[(n / 3) % 3];
        string mark = markOptions[(n / 9) % 3];

        List<List<Vector2>> strokes = new List<List<Vector2>>();
        AddFrame(frame, strokes);

        bool[] used = new bool[8];
        int arc = GetLines(body, used);
        for (int d = 0; d < 8; d++)
        {
            if (used[d])
                strokes.Add(new List<Vector2> { Vector2.zero, EdgePoint(frame, d) });
        }

        if (arc != -1)
        {
            // the arc goes half way out to the closest point of the frame
            float closest = 999;
            for (int d = 0; d < 8; d++)
                closest = Mathf.Min(closest, EdgePoint(frame, d).magnitude);
            strokes.Add(Arc(Vector2.zero, closest * 0.5f, arc * 45 + 90, 180));
        }

        AddMark(mark, strokes);
        return strokes;
    }

    // where a line from the center going in direction d hits the frame
    Vector2 EdgePoint(string frame, int d)
    {
        float angle = d * 45 * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        if (frame == "square" || frame.StartsWith("halfbox"))
            return dir * (0.5f / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y)));

        if (frame == "triangle")
        {
            float t = Mathf.Min(RayHit(dir, triTop, triLeft), RayHit(dir, triLeft, triRight));
            t = Mathf.Min(t, RayHit(dir, triRight, triTop));
            return dir * t;
        }

        return dir * 0.5f;
    }

    // how far you go from the center along dir before hitting the side a-b, 999 if you never hit it
    float RayHit(Vector2 dir, Vector2 a, Vector2 b)
    {
        Vector2 side = b - a;
        float cross = dir.x * side.y - dir.y * side.x;
        if (Mathf.Abs(cross) < 0.0001f)
            return 999;

        float t = (a.x * side.y - a.y * side.x) / cross;
        float s = (a.x * dir.y - a.y * dir.x) / cross;
        if (t < 0 || s < -0.001f || s > 1.001f)
            return 999;
        return t;
    }

    void AddFrame(string name, List<List<Vector2>> strokes)
    {
        float s = 0.5f;
        if (name == "circle")
            strokes.Add(Arc(Vector2.zero, s, 0, 360));
        else if (name == "square")
            strokes.Add(new List<Vector2> { new Vector2(-s, -s), new Vector2(-s, s), new Vector2(s, s), new Vector2(s, -s), new Vector2(-s, -s) });
        else if (name == "triangle")
            strokes.Add(new List<Vector2> { triTop, triLeft, triRight, triTop });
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

    void AddMark(string name, List<List<Vector2>> strokes)
    {
        if (name == "none")
            return;

        string type = name.Split('_')[0];
        int v = int.Parse(name.Split('_')[1]);
        float y = 0.8f;
        if (v == 1)
            y = -0.8f;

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
