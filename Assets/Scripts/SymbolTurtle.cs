using System.Collections.Generic;
using UnityEngine;

// every symbol is drawn like a turtle doing 3 moves
// n (0-26) is written in base 3, each digit is one move:
// turn left and draw a step, turn right and draw a step, or skip a step with the pen up and then draw a step
// which digit does which move and how sharp the turns are depends on the seed
// symbols next to each other share the first moves, e.g. 0 1 2 only differ at the last move
public class SymbolTurtle
{
    // "left", "right" or "jump" for digit 0, 1, 2
    public string[] digitMoves = new string[3];
    public int startDirection;
    // how much left / right turns, 1 = 45, 2 = 90, 3 = 135 degrees
    public int turnSize;

    // 8 directions, 0 = right, 2 = up, 4 = left, 6 = down
    Vector2[] directions =
    {
        new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(-1, 1),
        new Vector2(-1, 0), new Vector2(-1, -1), new Vector2(0, -1), new Vector2(1, -1)
    };

    float scale;

    System.Random rand;

    public SymbolTurtle(int seed)
    {
        rand = new System.Random(seed);

        // shuffle the 3 moves between the 3 digits
        List<string> moves = new List<string> { "left", "right", "jump" };
        for (int i = 0; i < 3; i++)
        {
            int pick = rand.Next(moves.Count);
            digitMoves[i] = moves[pick];
            moves.RemoveAt(pick);
        }

        startDirection = rand.Next(8);
        turnSize = rand.Next(1, 4);

        // every symbol uses the same scale, so find the biggest one first
        float biggest = 0;
        for (int n = 0; n < 27; n++)
        {
            Vector2 center;
            biggest = Mathf.Max(biggest, GetBox(Walk(n), out center));
        }
        scale = 1f / biggest;
    }

    List<List<Vector2>> Walk(int n)
    {
        int[] digits = { n / 9, (n / 3) % 3, n % 3 };

        List<List<Vector2>> strokes = new List<List<Vector2>>();
        List<Vector2> line = new List<Vector2>();
        Vector2 pos = Vector2.zero;
        int dir = startDirection;
        line.Add(pos);

        for (int i = 0; i < 3; i++)
        {
            string move = digitMoves[digits[i]];
            if (move == "left")
            {
                dir = (dir + turnSize) % 8;
            }
            else if (move == "right")
            {
                dir = (dir + 8 - turnSize) % 8;
            }
            else
            {
                // lift the pen for one step and start a new line after it
                if (line.Count > 1)
                    strokes.Add(line);
                pos += directions[dir];
                line = new List<Vector2>();
                line.Add(pos);
            }

            pos += directions[dir];
            line.Add(pos);
        }
        strokes.Add(line);
        return strokes;
    }

    // returns how big the box around all the lines is, center is the middle of the box
    float GetBox(List<List<Vector2>> strokes, out Vector2 center)
    {
        Vector2 min = strokes[0][0];
        Vector2 max = strokes[0][0];
        for (int i = 0; i < strokes.Count; i++)
        {
            for (int j = 0; j < strokes[i].Count; j++)
            {
                min = Vector2.Min(min, strokes[i][j]);
                max = Vector2.Max(max, strokes[i][j]);
            }
        }

        center = (min + max) / 2;
        return Mathf.Max(max.x - min.x, max.y - min.y);
    }

    // n should be 0-26
    public List<List<Vector2>> GetSymbol(int n)
    {
        List<List<Vector2>> strokes = Walk(n);

        Vector2 center;
        GetBox(strokes, out center);
        for (int i = 0; i < strokes.Count; i++)
        {
            for (int j = 0; j < strokes[i].Count; j++)
                strokes[i][j] = (strokes[i][j] - center) * scale;
        }

        // a dot a bit behind the start, otherwise a path and the same path walked backwards look the same
        Vector2 back = (strokes[0][0] - strokes[0][1]).normalized;
        Vector2 dot = strokes[0][0] + back * 0.15f;
        strokes.Add(new List<Vector2> { dot - new Vector2(0.01f, 0), dot + new Vector2(0.01f, 0) });

        return strokes;
    }
}
