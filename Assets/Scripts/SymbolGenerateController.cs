using System.Collections.Generic;
using UnityEngine;

public class SymbolGenerateController : MonoBehaviour
{
    public SymbolDrawer drawer;
    public float interval = 2;

    readonly List<int> seeds = new List<int>();
    int current;
    bool running;
    float timer;
    string seedText;
    string sample = "Have some bread";
    GUIStyle title, button;

    void Start()
    {
        seeds.Add(drawer.seed);
        seedText = drawer.seed.ToString();
    }

    void Update()
    {
        if (!running) return;
        timer += Time.deltaTime;
        if (timer >= Mathf.Max(4f, interval)) NewSeed();
    }

    void NewSeed()
    {
        seeds.Add(Random.Range(0, 100000));
        ShowSeed(seeds.Count - 1);
    }

    void ShowSeed(int index)
    {
        current = index;
        drawer.seed = seeds[index];
        seedText = drawer.seed.ToString();
        drawer.Draw();
        timer = 0;
    }

    static void Fill(Rect area, Color color)
    {
        Color saved = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = saved;
    }

    void OnGUI()
    {
        if (title == null)
        {
            title = new GUIStyle { font = drawer.labelFont, alignment = TextAnchor.MiddleLeft };
            title.normal.textColor = SymbolDrawer.Ink;
            button = new GUIStyle { alignment = TextAnchor.MiddleCenter };
            button.normal.textColor = SymbolDrawer.Rust;
            button.hover.textColor = button.active.textColor = SymbolDrawer.Ink;
        }

        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.95f, .914f, .846f));
        float unit = Mathf.Min(Screen.width / 1440f, Screen.height / 840f);
        float left = (Screen.width - 1340 * unit) / 2;
        float top = (Screen.height - 800 * unit) / 2;
        Rect Box(float x, float y, float w, float h) =>
            new Rect(left + unit * x, top + unit * y, unit * w, unit * h);

        title.fontSize = Mathf.RoundToInt(36 * unit);
        button.fontSize = Mathf.RoundToInt(19 * unit);
        GUI.Label(Box(0, 0, 380, 64), drawer.useTurtle ? "Turtle" : "Reed & Stone", title);
        GUI.Label(Box(300, 0, 65, 64), "Seed", button);
        GUI.SetNextControlName("seed");
        bool submit = GUI.GetNameOfFocusedControl() == "seed" && Event.current.type == EventType.KeyDown
            && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
        if (submit) Event.current.Use();
        string input = GUI.TextField(Box(365, 11, 130, 42), seedText, 11, button);
        if (input != seedText) running = false;
        seedText = input;
        if ((GUI.Button(Box(500, 0, 90, 64), "Apply", button) || submit)
            && int.TryParse(seedText, out int seed))
        {
            running = false;
            if (seed != drawer.seed) seeds.Add(seed);
            ShowSeed(seed == drawer.seed ? current : seeds.Count - 1);
        }
        if (GUI.Button(Box(610, 0, 150, 64), drawer.useTurtle ? "Use Grammar" : "Use Turtle", button))
        {
            drawer.useTurtle = !drawer.useTurtle;
            drawer.Draw();
        }
        GUI.enabled = current > 0;
        if (GUI.Button(Box(770, 0, 115, 64), "Previous", button)) ShowSeed(current - 1);
        GUI.enabled = current < seeds.Count - 1;
        if (GUI.Button(Box(885, 0, 98, 64), "Next", button)) ShowSeed(current + 1);
        GUI.enabled = true;
        if (GUI.Button(Box(1010, 0, 135, 64), running ? "Pause" : "Auto", button))
        {
            running = !running;
            timer = 0;
        }
        if (GUI.Button(Box(1160, 0, 180, 64), "New Seed", button)) NewSeed();

        Color rule = new Color(.78f, .7f, .58f);
        Fill(Box(365, 54, 130, 1.5f), rule);
        Fill(Box(0, 76, 1340, 1.5f), rule);
        if (!drawer.useTurtle) Fill(Box(0, 360, 1340, 1), rule);
        Fill(Box(0, 644, 1340, 1.5f), rule);
        drawer.ShowChart(Box(0, 86, 1340, 548));
        drawer.ShowSample(Box(0, 653, 1340, 86), sample);
        sample = GUI.TextField(Box(430, 750, 480, 42), sample, 36, button);
        Fill(Box(430, 793, 480, 1.5f), rule);
    }
}
