using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

// turns the story letters into our symbols
// every symbol gets drawn into a texture and put in a TMP sprite asset,
// then a letter is swapped for a private unicode char (0xE000 + n) that only the sprite asset has
// Encode() only marks the dialogue, the real swap happens when the text shows up,
// so switching modes can redo the old text too
[DefaultExecutionOrder(-100)]
public class SymbolEncoder : VillageScroll.DialogueEncoder
{
    public Transform storyContent;
    public int seed = 0;
    // false = grammar, true = turtle
    public bool useTurtle = false;
    // 0 = all text, 1 = only dialogue, 2 = none
    public int mode = 1;
    public Color symbolColor = new Color(0.286f, 0.235f, 0.176f);
    public float lineWidth = 0.12f;
    // extra gap added to spaces between symbol words, 1 = one symbol wide
    public float spaceWidth = 0.6f;

    const int cellSize = 96;
    const char dialogStart = '\uE100';
    const char dialogEnd = '\uE101';
    const int FirstSymbol = 0xE001;
    const char spaceChar = (char)(FirstSymbol + SymbolInk.Space);

    Texture2D texture;
    TMP_SpriteAsset spriteAsset;
    TMP_SpriteAsset oldSpriteAsset;
    // the text before we changed it, so we can switch back
    Dictionary<TMP_Text, string> originals = new Dictionary<TMP_Text, string>();

    void Awake()
    {
        texture = SymbolInk.Create(cellSize);
        DrawSymbols();

        spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        spriteAsset.name = "Symbols";
        // without a version tmp thinks it's an old asset and wipes the tables
        JsonUtility.FromJsonOverwrite("{\"m_Version\":\"1.1.0\"}", spriteAsset);
        spriteAsset.spriteSheet = texture;

        for (int n = 0; n <= SymbolInk.Space; n++)
        {
            int x = (n % SymbolInk.Columns) * cellSize;
            int y = (n / SymbolInk.Columns) * cellSize;
            float advance = n == SymbolInk.Space ? spaceWidth : .87f;
            GlyphMetrics metrics = new GlyphMetrics(cellSize, cellSize, 0, cellSize * .8f, cellSize * advance);
            TMP_SpriteGlyph glyph = new TMP_SpriteGlyph((uint)n, metrics, new GlyphRect(x, y, cellSize, cellSize), 1, 0);
            spriteAsset.spriteGlyphTable.Add(glyph);
            spriteAsset.spriteCharacterTable.Add(new TMP_SpriteCharacter((uint)(FirstSymbol + n), spriteAsset, glyph));
        }
        spriteAsset.UpdateLookupTables();

        Material material = new Material(Shader.Find("TextMeshPro/Sprite"));
        material.SetTexture("_MainTex", texture);
        spriteAsset.material = material;

        // tmp looks here when the font doesn't have a char
        oldSpriteAsset = TMP_Settings.defaultSpriteAsset;
        TMP_Settings.defaultSpriteAsset = spriteAsset;
    }

    void OnDestroy()
    {
        // put the old one back so the tmp settings file isn't changed
        if (TMP_Settings.defaultSpriteAsset == spriteAsset)
            TMP_Settings.defaultSpriteAsset = oldSpriteAsset;
        if (spriteAsset != null) Destroy(spriteAsset.material);
        Destroy(spriteAsset);
        Destroy(texture);
    }

    public override string Encode(string plaintext)
    {
        return dialogStart + plaintext + dialogEnd;
    }

    // runs before VillageController so the layout uses the changed text
    void LateUpdate()
    {
        expired.Clear();
        foreach (var entry in originals)
            if (entry.Key == null) expired.Add(entry.Key);
        foreach (var old in expired)
        {
            originals.Remove(old);
            symbolOffsets.Remove(old);
        }
        storyContent.GetComponentsInChildren<TMP_Text>(true, storyRows);
        foreach (TMP_Text text in storyRows)
        {
            if (!originals.ContainsKey(text))
            {
                originals[text] = text.text;
                symbolOffsets[text] = new Dictionary<int, int>();
                text.text = ChangeText(text, text.text);
            }
        }
    }

    public void NextMode()
    {
        mode = (mode + 1) % 3;
        hovered = 0;
        hoveredRow = null;
        hoveredIndex = -1;
        previewOriginal = false;
        RefreshStory();
    }

    public void SwitchMethod()
    {
        useTurtle = !useTurtle;
        ResetAlphabet();
    }

    public void NewSeed()
    {
        seed = Random.Range(0, 100000);
        ResetAlphabet();
    }

    // Every guess belongs to an original symbol, even when two guesses are identical.
    readonly Dictionary<int, char> guesses = new Dictionary<int, char>();
    readonly Dictionary<TMP_Text, Dictionary<int, int>> symbolOffsets =
        new Dictionary<TMP_Text, Dictionary<int, int>>();
    readonly List<TMP_Text> expired = new List<TMP_Text>();
    readonly List<TMP_Text> storyRows = new List<TMP_Text>();
    ScrollRect scroll;
    Canvas rootCanvas;
    int hovered;
    TMP_Text hoveredRow;
    int hoveredIndex = -1;
    bool previewOriginal;
    const string MarkStart = "<mark=#FFD34F88>";

    void Start()
    {
        scroll = storyContent.GetComponentInParent<ScrollRect>();
        rootCanvas = storyContent.GetComponentInParent<Canvas>().rootCanvas;
    }

    void Update()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        int id = 0;
        TMP_Text hitRow = null;
        int hitIndex = -1;
        if (mode != 2 && Application.isFocused && mouse != null && !mouse.leftButton.isPressed)
            id = PickSymbol(mouse.position.ReadValue(), out hitRow, out hitIndex);

        int previous = hovered;
        // A typed guess stays visible until the pointer enters another cell.
        // Use the visible character index, which stays stable when TMP tags change.
        bool wasPreviewing = previewOriginal;
        if (id != hovered || hitRow != hoveredRow || hitIndex != hoveredIndex)
            previewOriginal = id != 0 && guesses.ContainsKey(id);
        hoveredRow = hitRow;
        hoveredIndex = hitIndex;
        hovered = id;
        bool edited = false;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (id != 0 && keyboard != null && !keyboard.ctrlKey.isPressed &&
            !keyboard.altKey.isPressed && !keyboard.leftMetaKey.isPressed && !keyboard.rightMetaKey.isPressed)
        {
            if (keyboard.backspaceKey.wasPressedThisFrame)
                edited = guesses.Remove(id);
            else
            {
                for (int i = 0; i < 26; i++)
                {
                    var key = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.A + i);
                    if (!keyboard[key].wasPressedThisFrame) continue;
                    char letter = (char)((keyboard.shiftKey.isPressed ? 'A' : 'a') + i);
                    guesses[id] = letter;
                    edited = true;
                    break;
                }
            }
        }
        if (edited) previewOriginal = false;
        if (previous != hovered || edited || wasPreviewing != previewOriginal)
            RefreshStory(previous, hovered);
    }

    int PickSymbol(Vector2 point, out TMP_Text hitRow, out int hitIndex)
    {
        hitRow = null;
        hitIndex = -1;
        if (rootCanvas == null || scroll == null) return 0;
        Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
        RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        if (!RectTransformUtility.RectangleContainsScreenPoint(viewport, point, cam)) return 0;

        // Rows deliberately ignore pointer raycasts. Use TMP's laid-out cells, including
        // the side bearings of narrow letters, so a replacement stays easy to edit.
        foreach (var pair in symbolOffsets)
        {
            TMP_Text row = pair.Key;
            if (row == null || !row.isActiveAndEnabled || pair.Value.Count == 0) continue;
            RectTransform rect = row.rectTransform;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, point, cam, out local)
                || !rect.rect.Contains(local)) continue;
            var info = row.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var line = info.lineInfo[ch.lineNumber];
                if (local.y < line.descender || local.y > line.ascender) continue;
                float left = i > 0 && info.characterInfo[i - 1].lineNumber == ch.lineNumber
                    ? info.characterInfo[i - 1].xAdvance : ch.origin;
                if (local.x < left || local.x >= ch.xAdvance) continue;
                int id;
                if (pair.Value.TryGetValue(ch.index, out id))
                {
                    hitRow = row;
                    hitIndex = i;
                    return id;
                }
            }
        }
        return 0;
    }

    void OnDisable()
    {
        int previous = hovered;
        hovered = 0;
        hoveredRow = null;
        hoveredIndex = -1;
        previewOriginal = false;
        if (previous != 0) RefreshStory(previous, 0);
    }

    void ResetAlphabet()
    {
        hovered = 0;
        hoveredRow = null;
        hoveredIndex = -1;
        previewOriginal = false;
        guesses.Clear();
        DrawSymbols();
        RefreshStory();
    }

    void RefreshStory(int oldId = 0, int newId = 0)
    {
        foreach (var pair in originals)
        {
            if (pair.Key == null) continue;
            var offsets = symbolOffsets[pair.Key];
            if ((oldId != 0 || newId != 0) &&
                !offsets.ContainsValue(oldId) && !offsets.ContainsValue(newId)) continue;
            pair.Key.text = ChangeText(pair.Key, pair.Value);
        }
    }

    string ChangeText(TMP_Text row, string text)
    {
        var offsets = symbolOffsets[row];
        offsets.Clear();
        var result = new System.Text.StringBuilder(text.Length * 3);
        bool inDialog = false;
        bool inTag = false;
        foreach (char c in text)
        {
            if (c == dialogStart)
            {
                inDialog = true;
                continue;
            }
            if (c == dialogEnd)
            {
                inDialog = false;
                continue;
            }

            // don't touch rich text tags like <space=40>
            if (c == '<')
                inTag = true;

            bool change = false;
            if (mode == 0)
                change = true;
            if (mode == 1 && inDialog)
                change = true;

            int index = SymbolGrammar.Index(c);
            if (change && !inTag && index >= 0)
            {
                // Zero means no hover. Only the legacy turtle cipher folds case.
                if (useTurtle) index %= SymbolGrammar.CaseSize;
                int n = index + 1;
                // TMP characterInfo.index counts source UTF-16 units, including rich text tags.
                // Use the same advance for symbols and guesses so typing does not move the target.
                result.Append("<mspace=0.87em>");
                if (hovered == n) result.Append(MarkStart);
                offsets[result.Length] = n;
                char guess;
                // Preview never modifies the saved guess.
                bool reveal = previewOriginal && hovered == n;
                result.Append(!reveal && guesses.TryGetValue(n, out guess) ? guess : (char)(FirstSymbol + index));
                if (hovered == n) result.Append("</mark>");
                result.Append("</mspace>");
            }
            else if (change && !inTag && c == ' ')
            {
                // keep the normal space after it so lines can still wrap there
                result.Append(spaceChar);
                result.Append(c);
            }
            else
            {
                result.Append(c);
            }

            if (c == '>')
                inTag = false;
        }
        // VillageController creates Day headers with rich text disabled. Enable
        // TMP formatting for encoded rows on first render and on mode changes.
        if (offsets.Count > 0 && !row.richText) row.richText = true;
        return result.ToString();
    }

    void DrawSymbols()
    {
        SymbolInk.Draw(texture, seed, useTurtle, symbolColor, lineWidth);
    }
}
