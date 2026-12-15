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
    // 0 = all puzzle text, 1 = only dialogue, 2 = none
    public int mode = 1;
    public Color symbolColor = new Color(0.286f, 0.235f, 0.176f);
    public float lineWidth = 0.12f;
    // extra gap added to spaces between symbol words, 1 = one symbol wide
    public float spaceWidth = 0.6f;

    [Header("Three different correct letters")]
    [Range(0.4f, 2f)] public float flashSeconds = 1f;
    public event System.Action<string> ThreeCorrect;

    const int cellSize = 96;
    const char dialogStart = '\uE100';
    const char dialogEnd = '\uE101';
    const int FirstSymbol = 0xE001;
    const char spaceChar = (char)(FirstSymbol + SymbolInk.Space);

    Texture2D texture;
    TMP_SpriteAsset spriteAsset;
    TMP_SpriteAsset oldSpriteAsset;
    // Only the active page is rendered. Each page owns its source strings and symbol
    // offsets so an inactive TMP string is never used as fresh plaintext on return.
    sealed class Page
    {
        public int seed, mode;
        public bool turtle;
        public Color32[] atlas;
        public ScrollGuesses guesses;
        public readonly Dictionary<TMP_Text, string> originals = new Dictionary<TMP_Text, string>();
        public readonly Dictionary<TMP_Text, Dictionary<int, int>> offsets =
            new Dictionary<TMP_Text, Dictionary<int, int>>();
        public readonly Dictionary<TMP_Text, ulong> letterMasks = new Dictionary<TMP_Text, ulong>();

        public Page(int seed, bool turtle, int mode)
        {
            this.seed = seed;
            this.turtle = turtle;
            this.mode = mode;
            guesses = new ScrollGuesses(turtle);
        }
    }

    Page story, poem, page;
    Dictionary<TMP_Text, string> originals => page.originals;
    Dictionary<TMP_Text, Dictionary<int, int>> symbolOffsets => page.offsets;
    ScrollGuesses guesses => page.guesses;
    public bool InPoem => page != null && page == poem;
    ulong activeLetters;
    VillageScroll.VillageController village;

    void Awake()
    {
        village = GetComponent<VillageScroll.VillageController>();
        mode = Mathf.Clamp(mode, 0, 2);
        story = new Page(seed, useTurtle, mode);
        poem = new Page(DifferentSeed(seed, seed), useTurtle, 0);
        page = story;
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
        if (spriteAsset != null && TMP_Settings.defaultSpriteAsset == spriteAsset)
            TMP_Settings.defaultSpriteAsset = oldSpriteAsset;
        if (spriteAsset != null)
        {
            if (spriteAsset.material != null) Destroy(spriteAsset.material);
            Destroy(spriteAsset);
        }
        if (texture != null) Destroy(texture);
    }

    public override string Encode(string plaintext)
    {
        return dialogStart + plaintext + dialogEnd;
    }

    // runs before VillageController so the layout uses the changed text
    void LateUpdate() { LateUpdateRows(); }

    void LateUpdateRows()
    {
        activeLetters = 0;
        if (storyContent == null) return;
        expired.Clear();
        foreach (var entry in originals)
            if (entry.Key == null) expired.Add(entry.Key);
        foreach (var old in expired)
        {
            originals.Remove(old);
            symbolOffsets.Remove(old);
            page.letterMasks.Remove(old);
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
            // Include all active history, even above or below the viewport.
            // Skip hidden/pending rows and rows waiting for end-of-frame destruction.
            if (text.isActiveAndEnabled)
                activeLetters |= page.letterMasks[text];
        }
    }

    // Called after our LateUpdate, once the day's final row has been presented.
    public bool CheckComplete(out bool celebrate)
    {
        celebrate = false;
        if (mode == 2 || !isActiveAndEnabled || page == null) return false;
        if (!guesses.CheckComplete(activeLetters, Time.unscaledTime, out celebrate)) return false;
        if (celebrate) RefreshStory();
        return true;
    }

    static int DifferentSeed(int current, int other)
    {
        int next = Random.Range(0, 100000);
        while (next == current || next == other) next = (next + 1) % 100000;
        return next;
    }

    public void SelectPage(bool isPoem, RectTransform content)
    {
        if (content == null) return;
        Page target = isPoem ? poem : story;
        if (target != page)
        {
            page.mode = mode;
            page.seed = seed;
            page.turtle = useTurtle;
            page = target;
            mode = page.mode;
            seed = page.seed;
            useTurtle = page.turtle;
            // Reuse the page's ink when returning to a reading.
            if (page.atlas == null) DrawSymbols();
            else
            {
                texture.SetPixels32(page.atlas);
                texture.Apply(true);
            }
        }
        storyContent = content;
        BindInput();
        ClearPointer();
        guesses.Tick(Time.unscaledTime, flashSeconds);
        SyncText();
    }

    public void SyncText()
    {
        // Register new stanzas before the ScrollRect measures their height.
        LateUpdateRows();
        RefreshStory();
    }

    public void NextMode()
    {
        mode = InPoem ? (mode == 0 ? 2 : 0) : (mode + 1) % 3;
        ClearPointer();
        RefreshStory();
    }

    public void SwitchMethod()
    {
        useTurtle = !useTurtle;
        ResetAlphabet(true);
    }

    public void NewSeed()
    {
        seed = DifferentSeed(seed, InPoem ? story.seed : poem.seed);
        ResetAlphabet(true);
    }

    public void RestartCurrent(bool freshSeed)
    {
        if (freshSeed) NewSeed();
        else ResetAlphabet(false);
    }

    readonly List<TMP_Text> expired = new List<TMP_Text>();
    readonly List<TMP_Text> storyRows = new List<TMP_Text>();
    ScrollRect scroll;
    Canvas rootCanvas;
    int hovered;
    TMP_Text hoveredRow;
    int hoveredIndex = -1;
    bool previewOriginal;
    const string MarkStart = "<mark=#FFD34F88>";

    void Start() { BindInput(); }

    void BindInput()
    {
        if (storyContent == null) return;
        scroll = storyContent.GetComponentInParent<ScrollRect>();
        Canvas parent = storyContent.GetComponentInParent<Canvas>();
        rootCanvas = parent != null ? parent.rootCanvas : null;
    }

    void Update()
    {
        bool redraw = guesses.Tick(Time.unscaledTime, flashSeconds);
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
            previewOriginal = id != 0 && guesses.Get(id) != 0 && !guesses.Flashing(id);
        hoveredRow = hitRow;
        hoveredIndex = hitIndex;
        hovered = id;
        bool edited = false;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (id != 0 && keyboard != null && !keyboard.ctrlKey.isPressed &&
            !keyboard.altKey.isPressed && !keyboard.leftMetaKey.isPressed && !keyboard.rightMetaKey.isPressed)
        {
            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                edited = guesses.Get(id) != 0;
                guesses.Set(id, (char)0, Time.unscaledTime);
            }
            else
            {
                for (int i = 0; i < SymbolGrammar.CaseSize; i++)
                {
                    var key = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.A + i);
                    if (!keyboard[key].wasPressedThisFrame) continue;
                    char letter = (char)((keyboard.shiftKey.isPressed ? 'A' : 'a') + i);
                    string batch = guesses.Set(id, letter, Time.unscaledTime);
                    if (batch != null)
                    {
                        redraw = true;   // include all occurrences, including earlier days
                        ThreeCorrect?.Invoke(batch);
                    }
                    edited = true;
                    break;
                }
            }
        }
        if (edited) previewOriginal = false;
        if (redraw) RefreshStory();
        else if (previous != hovered || edited || wasPreviewing != previewOriginal)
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

    void ClearPointer()
    {
        hovered = 0;
        hoveredRow = null;
        hoveredIndex = -1;
        previewOriginal = false;
    }

    void OnDisable()
    {
        int previous = hovered;
        ClearPointer();
        if (previous != 0 && page != null) RefreshStory(previous, 0);
    }

    void ResetAlphabet(bool redraw)
    {
        ClearPointer();
        page.guesses = new ScrollGuesses(useTurtle);
        if (redraw) DrawSymbols();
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

    bool IsVillageNotice(TMP_Text row, string text)
    {
        // Match the entire quiet-day row, never a phrase inside an event or dialogue.
        string quiet = village != null ? village.quietDayText : "The village is quiet today.";
        if (string.Equals(text, quiet, System.StringComparison.Ordinal)) return true;

        // Day headers are direct children of Content. Event text is inside an EventRow.
        if (text.Length <= 4 || !text.StartsWith("Day ", System.StringComparison.Ordinal) ||
            row.transform.parent != storyContent) return false;
        for (int i = 4; i < text.Length; i++)
            if (text[i] < '0' || text[i] > '9') return false;
        return true;
    }

    string ChangeText(TMP_Text row, string text)
    {
        var offsets = symbolOffsets[row];
        offsets.Clear();
        if (!InPoem && IsVillageNotice(row, text))
        {
            // No guess targets or required letters, even in Cipher / All.
            page.letterMasks[row] = 0;
            return text;
        }
        ulong letterMask = 0;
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
                letterMask |= 1UL << n;
                // Use the same advance for symbols and guesses so typing does not move the target.
                result.Append("<mspace=0.87em>");
                char guess = guesses.Get(n);
                bool pulse = guesses.Flashing(n);
                bool highlight = hovered == n && !pulse;
                bool preview = previewOriginal && highlight;
                bool italic = !preview && guesses.Italic(n);
                if (highlight) result.Append(MarkStart);
                if (pulse)
                    result.Append(guesses.Lit(n) ? "<mark=#FFCC55DD><color=#5A260A>" : "<color=#5A260A44>");
                if (italic) result.Append("<i>");
                // TMP_TextInfo indexes the tagged UTF-16 source, not the visible characters.
                offsets[result.Length] = n;
                result.Append(!preview && guess != 0 ? guess : (char)(FirstSymbol + index));
                if (italic) result.Append("</i>");
                if (pulse)
                    result.Append(guesses.Lit(n) ? "</color></mark>" : "</color>");
                if (highlight) result.Append("</mark>");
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
        // Enable TMP formatting only for rows with encoded letters.
        page.letterMasks[row] = letterMask;
        if (offsets.Count > 0 && !row.richText) row.richText = true;
        return result.ToString();
    }

    void DrawSymbols()
    {
        if (page.atlas == null) page.atlas = new Color32[texture.width * texture.height];
        SymbolInk.Paint(page.atlas, cellSize, seed, useTurtle, symbolColor, lineWidth);
        texture.SetPixels32(page.atlas);
        texture.Apply(true);
    }
}
