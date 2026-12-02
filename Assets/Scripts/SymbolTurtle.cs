using System.Collections.Generic;
using UnityEngine;

// every symbol is a path of 3 steps, like turtle drawing
// n (0-26) is written in base 3, each digit says how to turn before the next step
// so symbols next to each other share the first steps, e.g. 0 1 2 only differ at the last step
public class SymbolTurtle
{
    // what digit 0, 1, 2 does. -1 = turn left, 0 = go straight, 1 = turn right
    public int[] digitTurns = new int[3];
    public int startDirection;
    // 1 = 45 degree turns, 2 = 90 degree turns
    public int turnSize;
    public int[] stepLengths = new int[3];

    // 8 directions, 0 = right, 2 = up, 4 = left, 6 = down
    Vector2[] directions =
    {
        new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(-1, 1),
        new Vector2(-1, 0), new Vector2(-1, -1), new Vector2(0, -1), new Vector2(1, -1)
    };

    List<List<Vector2>> paths = new List<List<Vector2>>();
    float scale;

    System.Random rand;

    public SymbolTurtle(int seed)
    {
        rand = new System.Random(seed);

        // shuffle left / straight / right between the 3 digits
        List<int> turns = new List<int> { -1, 0, 1 };
        for (int i = 0; i < 3; i++)
        {
            int pick = rand.Next(turns.Count);
            digitTurns[i] = turns[pick];
            turns.RemoveAt(pick);
        }

        startDirection = rand.Next(8);
        turnSize = rand.Next(1, 3);
        for (int i = 0; i < 3; i++)
            stepLengths[i] = rand.Next(1, 3);

        // walk all 27 first so every symbol uses the same scale
        float biggest = 0;
        for (int n = 0; n < 27; n++)
        {
            List<Vector2> path = Walk(n);
            biggest = Mathf.Max(biggest, CenterPath(path));
            paths.Add(path);
        }
        scale = 1f / biggest;
    }

    List<Vector2> Walk(int n)
    {
        int[] digits = { n / 9, (n / 3) % 3, n % 3 };

        List<Vector2> path = new List<Vector2>();
        Vector2 pos = Vector2.zero;
        int dir = startDirection;
        path.Add(pos);

        for (int i = 0; i < 3; i++)
        {
            dir = (dir + digitTurns[digits[i]] * turnSize + 8) % 8;
            pos += directions[dir] * stepLengths[i];
            path.Add(pos);
        }
        return path;
    }

    // moves the path so its box is centered on 0,0 and returns how big the box is
    float CenterPath(List<Vector2> path)
    {
        Vector2 min = path[0];
        Vector2 max = path[0];
        for (int i = 1; i < path.Count; i++)
        {
            min = Vector2.Min(min, path[i]);
            max = Vector2.Max(max, path[i]);
        }

        Vector2 center = (min + max) / 2;
        for (int i = 0; i < path.Count; i++)
            path[i] -= center;

        return Mathf.Max(max.x - min.x, max.y - min.y);
    }

    // n should be 0-26
    public List<List<Vector2>> GetSymbol(int n)
    {
        List<List<Vector2>> strokes = new List<List<Vector2>>();

        List<Vector2> line = new List<Vector2>();
        for (int i = 0; i < paths[n].Count; i++)
            line.Add(paths[n][i] * scale);
        strokes.Add(line);

        // a dot a bit behind the start, otherwise a path and the same path walked backwards look the same
        Vector2 back = (line[0] - line[1]).normalized;
        Vector2 dot = line[0] + back * 0.15f;
        strokes.Add(new List<Vector2> { dot - new Vector2(0.01f, 0), dot + new Vector2(0.01f, 0) });

        return strokes;
    }
}
