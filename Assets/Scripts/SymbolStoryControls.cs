using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VillageScroll;
using static Folio;

// Runs after VillageController.Start has created the first (empty) simulation.
// This lives on GameManager, never on either scroll page.
[DefaultExecutionOrder(100)]
public sealed class SymbolStoryControls : MonoBehaviour
{
    [Header("Scene references")]
    public SymbolEncoder encoder;
    public Transform canvas;
    public VillageController village;

    [Header("Reading")]
    public bool startInPoem;
    public bool freshCipherOnRestart = true;
    [Min(0.5f)] public float noticeSeconds = 2.6f;

    [Header("Completion rose")]
    [Range(1f, 12f)] public float roseFallSeconds = 4.8f;
    [Range(48f, 86f)] public float roseSize = 86f;

    [Header("Music")]
    public AudioClip musicClip;
    [Range(0, 1)] public float musicVolume = .42f;
    public bool startMuted;

    [Header("Optional UI - leave empty for the built-in toolbar")]
    public Button cipherButton;
    public Button methodButton;
    public Button seedButton;
    public Button restartButton;
    public TMP_Text seedLabel;
    public TMP_Text feedbackLabel;

    [Header("Manuscript")]
    public TMP_FontAsset buttonFont;
    [Min(240)] public int pixelHeight = 520;
    Folio folio;
    CipherNotebook notebook;
    RectTransform reader;

    ScrollRect scroll;
    readonly System.Collections.Generic.List<VillageClickArea> pausedClickAreas =
        new System.Collections.Generic.List<VillageClickArea>();
    RectTransform villageContent, poemContent, toolbar;
    RectTransform musicRoot, tabs;
    Button readingButton;
    TMP_Text readingInitial;
    RawImage methodInitial;
    Texture2D initialInk;
    Color32[] initialPixels;
    Camera pageCamera;
    AudioSource music;
    ScrollNoteGlyph musicIcon;
    ScrollRoseButton rose;
    bool solved;
    float bottomScale = 1f;
    string lastTriple;
    int lastTripleFrame = -1;
    float previewUntil;
    TMP_Text cipherText;
    readonly System.Random verseRandom = new System.Random(System.Guid.NewGuid().GetHashCode());
    int poemId = -1;
    float villageTop = 1, poemTop = 1, noticeUntil;
    bool ready, readingPoem;
    string previousHint;
    void Start()
    {
        if (encoder == null) encoder = GetComponent<SymbolEncoder>();
        if (village == null) village = GetComponent<VillageController>();
        scroll = village != null ? village.scrollView : null;
        if (canvas == null && scroll != null)
        {
            Canvas c = scroll.GetComponentInParent<Canvas>();
            if (c != null) canvas = c.transform;
        }
        if (encoder == null || village == null || scroll == null || scroll.content == null ||
            canvas == null || village.dayHeaderPrefab == null || village.eventPrefab == null ||
            village.eventPrefab.ValidateReferences() != null || !village.isActiveAndEnabled ||
            !encoder.isActiveAndEnabled || village.Error != null)
        {
            Debug.LogError("Scroll VI: check GameManager, ScrollView/Content, Canvas and the two village prefabs.", this);
            enabled = false;
            return;
        }
        villageContent = scroll.content;
        if (village.dialogueEncoder != encoder)
            Debug.LogWarning("Assign GameManager's SymbolEncoder to Village Controller > Dialogue Encoder for dialogue encryption.", this);
        if (buttonFont == null) buttonFont = village.dayHeaderPrefab.font;
        folio = canvas.gameObject.AddComponent<Folio>();
        folio.Bind(buttonFont, pixelHeight);
        SetupReadingScroll();
        CreateToolbar();
        CreateRose();
        CreateMusic();
        CreateTabs();
        notebook = canvas.gameObject.AddComponent<CipherNotebook>();
        notebook.Bind(folio, encoder, ReadPoem, RestartReading);
        FitBars();
        encoder.ThreeCorrect += ShowTriple;
        encoder.SelectPage(false, villageContent);
        ready = true;
        if (startInPoem) ToggleReading();
        else RefreshUI();
    }

    void SetupReadingScroll()
    {
        // The original scene also has an unassigned, active horizontal bar.
        // Detaching the reference alone would leave a clickable white handle.
        Scrollbar horizontal = scroll.horizontalScrollbar;
        Scrollbar vertical = scroll.verticalScrollbar;
        scroll.horizontal = false;
        scroll.horizontalScrollbar = null;
        if (horizontal != null && horizontal != vertical && horizontal.gameObject != scroll.gameObject)
            horizontal.gameObject.SetActive(false);
        foreach (Transform child in scroll.transform)
        {
            var bar = child.GetComponent<Scrollbar>();
            if (bar == null || bar == vertical) continue;
            if (bar.direction == Scrollbar.Direction.LeftToRight ||
                bar.direction == Scrollbar.Direction.RightToLeft)
                bar.gameObject.SetActive(false);
            else if (vertical == null)
                vertical = bar;
        }

        if (vertical == null || vertical.handleRect == null) return;
        scroll.vertical = true;
        if (scroll.verticalScrollbar != vertical) scroll.verticalScrollbar = vertical;
        // Keep the viewport width fixed so hiding the rail never rewraps a poem.
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        SkinReadingScroll(vertical);
    }

    void SkinReadingScroll(Scrollbar bar)
    {
        var track = (RectTransform)bar.transform;
        var handle = bar.handleRect;
        track.anchorMin = new Vector2(1, 0);
        track.anchorMax = Vector2.one;
        track.pivot = new Vector2(1, .5f);
        track.sizeDelta = new Vector2(32, -30);
        track.anchoredPosition = Vector2.zero;
        bar.transition = Selectable.Transition.None;
        track.GetComponent<Image>().color = Color.clear;
        handle.GetComponent<Image>().color = Color.clear;
        var rail = Box("Gilt edge", track, 0, 0, 4, 0);
        rail.anchorMin = new Vector2(.5f, 0);
        rail.anchorMax = new Vector2(.5f, 1);
        rail.SetAsFirstSibling();
        Rule(rail, Red);
        var line = Box("Highlight", rail, 0, 0, 2, 0);
        line.anchorMin = rail.anchorMin;
        line.anchorMax = rail.anchorMax;
        Rule(line, new Color32(255, 219, 136, 255));
        folio.Cut(Box("Finial", rail, 0, 1, 23, 33, .5f, 1), 273, 66, 26, 41);
        var foot = Box("Finial", rail, 0, -1, 23, 33, .5f, 0);
        foot.localRotation = Quaternion.Euler(0, 0, 180);
        folio.Cut(foot, 273, 66, 26, 41);
        var grip = folio.Cut(Box("Grip", handle, 0, 0, 22, 62), 274, 112, 24, 70);
        grip.raycastTarget = true;
        bar.targetGraphic = grip;
        bar.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(1, .86f, .58f);
        colors.pressedColor = new Color(.83f, .61f, .31f);
        bar.colors = colors;
    }

    static void Rule(RectTransform r, Color color)
    {
        var line = r.gameObject.AddComponent<Image>();
        line.raycastTarget = false;
        line.color = color;
    }

    // A separate content root keeps every village row, including rows mid-fade.
    // Changing pages never starts another simulation.
    RectTransform MakePoemPage()
    {
        RectTransform root = Box("Poem Content", villageContent.parent, 0, 0, 0, 0);
        root.anchorMin = new Vector2(0,1);
        root.anchorMax = new Vector2(1,1);
        root.pivot = new Vector2(.5f,1);
        root.sizeDelta = Vector2.zero;
        root.anchoredPosition = Vector2.zero;
        var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlHeight = layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.spacing = 32;
        layout.padding = new RectOffset(0, 0, 6, 39);
        var fitter = root.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return root;
    }

    void GeneratePoem()
    {
        // Fresh TMP instances mean SymbolEncoder never reuses a stale original string.
        for (int i = poemContent.childCount - 1; i >= 0; --i)
        {
            GameObject old = poemContent.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }
        poemId = ScrollPoem.Next(verseRandom, poemId);
        foreach (string paragraph in ScrollPoem.Read(poemId))
        {
            VillageEventView row = Instantiate(village.eventPrefab, poemContent, false);
            // A static English font atlas may only include the straight apostrophe.
            const char curly = (char)0x2019, straight = (char)0x27;
            bool fallback = row.bodyText.font != null && !row.bodyText.font.HasCharacter(curly);
            row.Bind(fallback ? paragraph.Replace(curly, straight) : paragraph, null);
            row.bodyText.font = buttonFont;
            row.bodyText.fontSize = 39;
            row.bodyText.lineSpacing = 85;
            row.bodyText.color = Brown;
            row.gameObject.SetActive(true);
            row.SetOpacity(1f);
        }
    }

    float Top()
    {
        RectTransform view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        if (scroll.content.rect.height <= view.rect.height + .5f) return 1f;
        return Mathf.Clamp01(scroll.verticalNormalizedPosition);
    }

    void RestoreTop(float value)
    {
        scroll.StopMovement();
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = value;
        scroll.StopMovement();
    }

    public void ToggleReading()
    {
        if (!ready || !isActiveAndEnabled || notebook.Writing) return;
        if (!readingPoem)
        {
            villageTop = Top();
            // Disable only the village event handlers, keeping the ScrollRect and
            // scrollbar live. Poem scrolls must not cancel village auto-follow.
            foreach (var click in canvas.GetComponentsInChildren<VillageClickArea>(true))
            {
                if (click.controller != village || !click.enabled) continue;
                pausedClickAreas.Add(click);
                click.enabled = false;
            }
            // This freezes both TryNextDay and the current day's fade timers.
            village.enabled = false;
            villageContent.gameObject.SetActive(false);
            if (poemContent == null)
            {
                poemContent = MakePoemPage();
                GeneratePoem();
            }
            poemContent.gameObject.SetActive(true);
            scroll.content = poemContent;
        }
        else
        {
            poemTop = Top();
            poemContent.gameObject.SetActive(false);
            scroll.content = villageContent;
            villageContent.gameObject.SetActive(true);
            village.enabled = true;
            foreach (var click in pausedClickAreas) if (click != null) click.enabled = true;
            pausedClickAreas.Clear();
        }
        readingPoem = !readingPoem;
        encoder.SelectPage(readingPoem, scroll.content);
        RestoreTop(readingPoem ? poemTop : villageTop);
        RefreshUI();
    }

    void ReadPoem()
    {
        if (!readingPoem) return;
        if (encoder.mode != 2) CycleCipher();
        RestoreTop(1f);
    }

    public void RestartReading()
    {
        if (!ready || !isActiveAndEnabled) return;
        if (readingPoem)
        {
            if (encoder.mode == 2) encoder.NextMode();
            GeneratePoem();
        }
        else village.RestartGame();
        encoder.RestartCurrent(freshCipherOnRestart);
        encoder.SyncText();
        RestoreTop(1f);
        RefreshUI();
    }

    public void CycleCipher()
    {
        if (!ready || !isActiveAndEnabled) return;
        float top = Top();
        encoder.NextMode();
        RestoreTop(top);
        RefreshUI();
    }

    public void CycleMethod()
    {
        if (!ready || !isActiveAndEnabled || notebook.Writing) return;
        float top = Top();
        encoder.SwitchMethod();
        RestoreTop(top);
        RefreshUI();
    }

    public void RerollSeed()
    {
        if (!ready || !isActiveAndEnabled) return;
        encoder.NewSeed();
        RefreshUI();
    }

    void RefreshUI()
    {
        previewUntil = 0;
        lastTripleFrame = -1;
        solved = false;
        if (rose != null) rose.Hide();
        notebook.ResetPage();
        readingInitial.text = readingPoem ? "P" : "V";
        UpdateInitial();
        cipherText.text = encoder.mode == 0 ? "Cipher: All" :
            encoder.mode == 1 ? "Cipher: Dialog" : "Cipher: Off";
        // This number belongs to the glyph generator. Text generation has its own random state.
        seedLabel.text = "Seed " + encoder.seed;
        noticeUntil = 0;
        previousHint = null;
        UpdateHint();
    }

    void ShowTriple(string letters)
    {
        lastTriple = letters;
        lastTripleFrame = Time.frameCount;
        noticeUntil = Time.unscaledTime + Mathf.Max(noticeSeconds, encoder.flashSeconds);
        previousHint = null;
        feedbackLabel.text = "Three Letters Correct!     " + letters;
    }

    void UpdateHint()
    {
        if (Time.unscaledTime < noticeUntil) return;
        string hint;
        if (OverTab(methodButton))
            hint = encoder.method == SymbolMethod.ReedAndStone ? "Reed & Stone    Click For Frame Grammar" :
                encoder.method == SymbolMethod.Grammar ? "Frame Grammar    Click For Turtle" :
                "Turtle    Click For Reed & Stone";
        else if (OverTab(readingButton))
            hint = readingPoem ? "Poem    Click For Village" : "Village    Click For Poem";
        else if (solved) hint = readingPoem
            ? "Scroll Deciphered!    Click The Seal To Begin Again."
            : "All Symbols Deciphered!    Read On Or Click The Seal To Restart.";
        else if (!readingPoem && village.Error != null) hint = "Check The Village Settings In The Console.";
        else if (!readingPoem && !village.IsPresenting && encoder.mode != 2)
            hint = "Hover And Type To Guess.    Click The Parchment For The Next Day.";
        else if (encoder.mode != 2)
            hint = encoder.FoldsCase
                ? "Hover A Symbol And Type A Letter.    Backspace Clears A Guess."
                : "Hover And Type.    Shift For Capitals.    Backspace Clears A Guess.";
        else hint = readingPoem ? "Choose New Scroll To Begin Again." : "Click The Parchment For The Next Day.";
        if (hint == previousHint) return;
        previousHint = hint;
        feedbackLabel.text = hint;
    }

    void LateUpdate()
    {
        if (!ready) return;
        if (!readingPoem && village.Error == null && village.Simulation.Day == 0) village.TryNextDay();
        if (!notebook.Writing) CheckReading();
        notebook.Tick();
        if (notebook.Writing) scroll.StopMovement();
        FitBars();
        UpdateHint();
        if (music != null && !music.mute)
        {
            float volume = notebook.Writing ? musicVolume * .32f : musicVolume;
            music.volume = Mathf.MoveTowards(music.volume, volume, Time.unscaledDeltaTime * 1.4f);
        }
    }

    void CheckReading()
    {
        if (Time.unscaledTime < previewUntil) return;
        bool animate = false;
        bool complete = (readingPoem || (!village.IsPresenting && village.Error == null)) &&
            encoder.CheckComplete(out animate);
        if (complete == solved && !animate) return;
        solved = complete;
        previousHint = null;
        noticeUntil = 0;
        if (!complete)
        {
            rose.Hide();
            return;
        }
        rose.Show(animate && !readingPoem, roseFallSeconds, bottomScale);
        if (animate && readingPoem) notebook.FinishPoem();
        if (!animate) return;
        string message = readingPoem ? "Scroll Deciphered!" : "You Deciphered The Village Chronicle!";
        // If the very last guess also completed a trio, preserve both rewards.
        if (lastTripleFrame == Time.frameCount) message += "     " + lastTriple;
        feedbackLabel.text = message;
        noticeUntil = Time.unscaledTime + roseFallSeconds;
    }

#if UNITY_EDITOR
    const string RosePreviewMenu = "Tools/Scroll VI/Preview Rose (Play Mode)";

    [UnityEditor.MenuItem(RosePreviewMenu, true)]
    static bool CanPreviewRoseFromMenu()
    {
        return Application.isPlaying;
    }

    [UnityEditor.MenuItem(RosePreviewMenu)]
    static void PreviewRoseFromMenu()
    {
        var controls = UnityEngine.Object.FindFirstObjectByType<SymbolStoryControls>();
        if (controls == null || !controls.isActiveAndEnabled || !controls.ready)
        {
            Debug.LogWarning("Scroll VI: open SymbolStoryScene and run the scene with Symbol Story Controls enabled.");
            return;
        }
        controls.PreviewRose();
    }

    [ContextMenu("Preview Rose (Play Mode)")]
    void PreviewRose()
    {
        if (!Application.isPlaying || !ready || rose == null)
        {
            Debug.Log("Scroll VI: enter Play Mode first.", this);
            return;
        }
        // Editor-only visual check. It neither fills in guesses nor awards a win.
        solved = true;
        previousHint = null;
        noticeUntil = Time.unscaledTime + roseFallSeconds;
        previewUntil = noticeUntil + 15f;
        feedbackLabel.text = "Rose Preview";
        rose.Show(true, roseFallSeconds, bottomScale);
    }
#endif

    void FitBars()
    {
        Rect screen = ((RectTransform)canvas).rect;
        float unit = Mathf.Min(screen.height / 720, screen.width / 1040);
        float available = screen.width - notebook.Width;
        float width = Mathf.Min(1110, screen.width / unit - 160);
        float scale = Mathf.Min(unit, (available - 38 * unit) / width);
        bottomScale = unit;
        reader.sizeDelta = new Vector2(width, screen.height / unit);
        reader.localScale = Vector3.one * scale;
        reader.anchoredPosition = new Vector2(-notebook.Width * .5f + 7 * unit, 0);
        toolbar.localScale = Vector3.one * Mathf.Min(1, width / 1035);
        tabs.localScale = Vector3.one * unit;
        tabs.anchoredPosition = new Vector2(0, screen.height * .31f);
        musicRoot.localScale = Vector3.one * unit;
        musicRoot.anchoredPosition = new Vector2(-notebook.Width - unit * 31, -unit * 49);
        if (rose != null && rose.gameObject.activeSelf) rose.Fit(unit);
    }

    void CreateRose()
    {
        var host = (RectTransform)canvas;
        var root = Box("Rose Restart", host, 68, 56, 114, 74, 0, 0);
        var seal = Box("Rose seal", root, 0, 0, roseSize * .78f, roseSize, .5f, .5f);
        folio.Cut(seal, 410, 90, 82, 99);
        var label = Box("Restart caption", root, 0, 0, 96, 36);
        folio.Label(label, "Next", 23, Red);
        rose = root.gameObject.AddComponent<ScrollRoseButton>();
        rose.Configure(host, seal.gameObject, label.gameObject, RestartReading);
    }

    void CreateTabs()
    {
        pageCamera = canvas.GetComponent<Canvas>().worldCamera;
        tabs = Box("Page tabs", canvas, 0, 0, 0, 0, 0, 0);
        if (methodButton == null) methodButton = Tab("Symbols", 38);
        methodButton.onClick.AddListener(CycleMethod);
        readingButton = Tab("Reading mode", -38);
        readingButton.onClick.AddListener(ToggleReading);

        Color gold = new Color32(255, 232, 155, 255);
        int size = encoder.Alphabet.width / SymbolInk.Columns;
        initialPixels = new Color32[size * size];
        initialInk = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        methodInitial = folio.Picture(Box("A", methodButton.transform, -14, 0, 36, 36), initialInk);
        methodInitial.color = gold;
        readingInitial = folio.Label(Box("Initial", readingButton.transform, -14, 0, 38, 42), "", 31, gold);
    }

    Button Tab(string title, float y)
    {
        var tab = Box(title, tabs, 40, y, 80, 58);
        var ribbon = Box("Ribbon", tab, 0, 0, 66, 80);
        ribbon.localRotation = Quaternion.Euler(0, 0, 90);
        var face = folio.Cut(ribbon, 196, 72, 72, 117);
        face.raycastTarget = true;
        var button = tab.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(1, .8f, .54f);
        colors.pressedColor = new Color(.75f, .51f, .32f);
        colors.fadeDuration = .08f;
        button.colors = colors;
        return button;
    }

    bool OverTab(Button button)
    {
        return !notebook.Writing && Mouse.current != null &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform,
                Mouse.current.position.ReadValue(), pageCamera);
    }

    // Keep the actual A, including the quill texture. Centre the ink, since
    // some letters occupy only a corner of their typesetting cell.
    void UpdateInitial()
    {
        encoder.CopyLetter(1, initialPixels, null);
        int size = initialInk.width;
        int left = size, right = 0, bottom = size, top = 0;
        for (int i = 0; i < initialPixels.Length; i++)
        {
            byte alpha = initialPixels[i].a;
            initialPixels[i] = new Color32(255, 255, 255, alpha);
            if (alpha == 0) continue;
            int x = i % size, y = i / size;
            left = Mathf.Min(left, x);
            right = Mathf.Max(right, x + 1);
            bottom = Mathf.Min(bottom, y);
            top = Mathf.Max(top, y + 1);
        }
        initialInk.SetPixels32(initialPixels);
        initialInk.Apply();
        if (right <= left) return;
        float width = right - left + 4, height = top - bottom + 4;
        methodInitial.uvRect = new Rect((left - 2f) / size, (bottom - 2f) / size, width / size, height / size);
        methodInitial.rectTransform.sizeDelta = new Vector2(width, height) * (27 / Mathf.Max(width, height));
    }

    void CreateMusic()
    {
        musicRoot = Box("Music", canvas, -122, -49, 64, 122, 1, 1);
        var ribbon = folio.Cut(musicRoot, 196, 64, 72, 136);
        ribbon.raycastTarget = true;
        var button = musicRoot.gameObject.AddComponent<Button>();
        button.targetGraphic = ribbon;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(ToggleMusic);
        var note = Box("Eighth note", musicRoot, 0, 13, 34, 34);
        musicIcon = note.gameObject.AddComponent<ScrollNoteGlyph>();
        musicIcon.raycastTarget = false;
        musicIcon.color = new Color32(255, 232, 143, 255);
        musicIcon.SetMuted(startMuted, Color.white);

        music = musicRoot.gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        music.loop = true;
        music.clip = musicClip;
        music.volume = 0;
        music.mute = startMuted;
        if (!startMuted && musicClip != null) music.Play();
    }

    public void ToggleMusic()
    {
        if (music == null) return;
        music.mute = !music.mute;
        if (!music.mute && !music.isPlaying && music.clip != null) music.Play();
        musicIcon.SetMuted(music.mute, Color.white);
    }

    TMP_Text Action(ref Button button, string name, int slot, float x, float width,
        UnityEngine.Events.UnityAction action)
    {
        RectTransform r;
        if (button == null)
        {
            r = Box(name, toolbar, x, 4, width, 51);
            button = r.gameObject.AddComponent<Button>();
        }
        else r = (RectTransform)button.transform;
        var hit = r.GetComponent<Image>();
        if (hit == null) hit = r.gameObject.AddComponent<Image>();
        button.targetGraphic = hit;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = colors.selectedColor = Color.clear;
        colors.highlightedColor = new Color32(250, 217, 153, 255);
        colors.pressedColor = new Color32(231, 181, 107, 255);
        colors.fadeDuration = 0;
        button.colors = colors;
        button.onClick.AddListener(action);
        folio.Cut(Box("Emblem", r, 26, 0, 35, 35, 0, .5f), 48 * slot, 208, 48, 48);
        return folio.Label(Box("Label", r, 20, 0, width - 46, 46), name, 23, Red);
    }

    void CreateToolbar()
    {
        reader = Box("Reading", canvas, 0, 0, 1100, 720);
        var body = (RectTransform)scroll.transform;
        body.SetParent(reader, false);
        Stretch(body);
        body.offsetMin = new Vector2(76, 132);
        body.offsetMax = new Vector2(-46, -56);
        scroll.viewport.offsetMax = new Vector2(-52, 0);
        scroll.scrollSensitivity = 32;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        toolbar = Box("Tools", reader, 0, 79, 1010, 60, .5f, 0);
        Rule(Box("Rule", toolbar, 0, 36, 1010, 1.6f), new Color32(145,62,27,255));
        Rule(Box("Hairline", toolbar, 0, 32, 1010, 1.4f), new Color32(179,112,44,255));
        for (int i = -1; i <= 1; i += 2)
            folio.Cut(Box("Star", toolbar, i * 168, 5, 21, 21), 254, 218, 24, 26);
        if (restartButton != null) restartButton.gameObject.SetActive(false);
        cipherText = Action(ref cipherButton, "Cipher", 0, -336, 206, CycleCipher);
        if (seedLabel == null) seedLabel = folio.Label(Box("Seed", toolbar, 0, 4, 180, 47), "", 22, Red);
        Action(ref seedButton, "New Scroll", 3, 336, 186, RestartReading);
        if (feedbackLabel == null)
        {
            feedbackLabel = folio.Label(Box("Notes", reader, 0, 39, 788, 33, .5f, 0), "", 19, Red);
            feedbackLabel.fontStyle = FontStyles.Italic;
        }
        seedLabel.raycastTarget = feedbackLabel.raycastTarget = false;
    }

    void OnDestroy()
    {
        if (initialInk != null) Destroy(initialInk);
        if (!ready) return;
        if (methodButton != null) methodButton.onClick.RemoveListener(CycleMethod);
        if (readingButton != null) readingButton.onClick.RemoveListener(ToggleReading);
        if (encoder != null) encoder.ThreeCorrect -= ShowTriple;
        if (cipherButton != null) cipherButton.onClick.RemoveListener(CycleCipher);
        if (seedButton != null) seedButton.onClick.RemoveListener(RestartReading);
    }
}
