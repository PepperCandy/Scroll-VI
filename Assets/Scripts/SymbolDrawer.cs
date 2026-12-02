using System.Collections.Generic;
using UnityEngine;

public class SymbolDrawer : MonoBehaviour
{
    public int seed = 0;
    public float symbolSize = 0.8f;
    public float lineWidth = 0.06f;
    // false = grammar, true = turtle
    public bool useTurtle = false;

    Material lineMaterial;

    void Start()
    {
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        Draw();
    }

    // clears the old symbols and draws all 27 again with the current seed
    public void Draw()
    {
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        SymbolGrammar grammar = new SymbolGrammar(seed);
        SymbolTurtle turtle = new SymbolTurtle(seed);

        // draw all 27 numbers, 9 in each row
        for (int n = 0; n < 27; n++)
        {
            float x = (n % 9 - 4) * 1.4f * symbolSize;
            float y = (1 - n / 9) * 2f * symbolSize;

            List<List<Vector2>> strokes = grammar.GetSymbol(n);
            if (useTurtle)
                strokes = turtle.GetSymbol(n);
            DrawSymbol(strokes, new Vector3(x, y, 0), "Symbol " + n);
        }
    }

    void DrawSymbol(List<List<Vector2>> strokes, Vector3 position, string symbolName)
    {
        GameObject symbol = new GameObject(symbolName);
        symbol.transform.SetParent(transform);
        symbol.transform.localPosition = position;

        for (int i = 0; i < strokes.Count; i++)
        {
            GameObject strokeObject = new GameObject("Stroke " + i);
            strokeObject.transform.SetParent(symbol.transform, false);

            LineRenderer line = strokeObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.material = lineMaterial;
            line.widthMultiplier = lineWidth * symbolSize;
            line.numCapVertices = 4;
            line.numCornerVertices = 4;

            line.positionCount = strokes[i].Count;
            for (int j = 0; j < strokes[i].Count; j++)
                line.SetPosition(j, strokes[i][j] * symbolSize);
        }
    }
}
