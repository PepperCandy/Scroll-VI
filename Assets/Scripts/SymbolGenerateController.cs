using System.Collections.Generic;
using UnityEngine;

public class SymbolGenerateController : MonoBehaviour
{
    public SymbolDrawer drawer;
    // seconds between two new symbol sets
    public float interval = 0.5f;

    List<int> seeds = new List<int>();
    int current = 0;
    bool running = true;
    float timer = 0;

    void Update()
    {
        if (!running)
            return;

        timer += Time.deltaTime;
        if (timer < interval)
            return;
        timer = 0;

        int seed = Random.Range(0, 100000);
        seeds.Add(seed);
        current = seeds.Count - 1;
        ShowSeed();
    }

    void ShowSeed()
    {
        drawer.seed = seeds[current];
        drawer.Draw();
    }

    void OnGUI()
    {
        GUILayout.Label("Seed: " + drawer.seed + "  (" + (current + 1) + "/" + seeds.Count + ")");

        string mode = "Grammar";
        if (drawer.useTurtle)
            mode = "Turtle";
        if (GUILayout.Button(mode, GUILayout.Width(80)))
        {
            drawer.useTurtle = !drawer.useTurtle;
            drawer.Draw();
        }

        if (running)
        {
            if (GUILayout.Button("Stop", GUILayout.Width(80)))
                running = false;
            return;
        }

        // after stop, go back and forth through the seeds we already made
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("<", GUILayout.Width(40)) && current > 0)
        {
            current--;
            ShowSeed();
        }
        if (GUILayout.Button(">", GUILayout.Width(40)) && current < seeds.Count - 1)
        {
            current++;
            ShowSeed();
        }
        GUILayout.EndHorizontal();
    }
}
