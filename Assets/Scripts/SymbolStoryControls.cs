using TMPro;
using UnityEngine;
using UnityEngine.UI;

// a few buttons in the top left of the story scene
// made with ugui so clicking them doesn't also click the parchment (next day)
public class SymbolStoryControls : MonoBehaviour
{
    public SymbolEncoder encoder;
    public Transform canvas;

    string[] modeNames = { "All", "Dialog", "None" };

    TMP_Text modeText;
    TMP_Text methodText;
    TMP_Text seedText;

    void Start()
    {
        modeText = MakeButton(10, OnModeClick);
        methodText = MakeButton(140, OnMethodClick);
        TMP_Text newSeedText = MakeButton(270, OnSeedClick);
        newSeedText.text = "New Seed";

        // seed label next to the buttons
        GameObject labelObject = new GameObject("Seed Label");
        labelObject.transform.SetParent(canvas, false);
        seedText = labelObject.AddComponent<TextMeshProUGUI>();
        seedText.fontSize = 20;
        seedText.color = Color.black;
        seedText.alignment = TextAlignmentOptions.Left;
        seedText.raycastTarget = false;
        PlaceTopLeft(seedText.rectTransform, 400, 200);

        UpdateTexts();
    }

    void OnModeClick()
    {
        encoder.NextMode();
        UpdateTexts();
    }

    void OnMethodClick()
    {
        encoder.SwitchMethod();
        UpdateTexts();
    }

    void OnSeedClick()
    {
        encoder.NewSeed();
        UpdateTexts();
    }

    void UpdateTexts()
    {
        modeText.text = modeNames[encoder.mode];
        if (encoder.useTurtle)
            methodText.text = "Turtle";
        else
            methodText.text = "Grammar";
        seedText.text = "Seed: " + encoder.seed;
    }

    // returns the text on the button so we can change it later
    TMP_Text MakeButton(float x, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject("Button");
        buttonObject.transform.SetParent(canvas, false);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(1, 1, 1, 0.8f);
        Button button = buttonObject.AddComponent<Button>();
        button.onClick.AddListener(onClick);
        PlaceTopLeft(image.rectTransform, x, 120);

        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(buttonObject.transform, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 20;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        // fill the whole button
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;

        return text;
    }

    void PlaceTopLeft(RectTransform rect, float x, float width)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -10);
        rect.sizeDelta = new Vector2(width, 36);
    }
}
