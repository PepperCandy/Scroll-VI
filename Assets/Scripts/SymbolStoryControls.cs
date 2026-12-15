using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VillageScroll;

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
    [Tooltip("Leave empty for the bundled rose. In Play Mode, use Tools > Scroll VI > Preview Rose (Play Mode).")]
    public Texture2D roseTexture;
    [Range(1f, 12f)] public float roseFallSeconds = 4.8f;
    [Range(48f, 86f)] public float roseSize = 86f;

    [Header("Music")]
    [Tooltip("Leave empty for Evening Air. The note only mutes this music source.")]
    public AudioClip musicClip;
    [Range(0, 1)] public float musicVolume = .42f;
    public bool startMuted;

    [Header("Optional UI - leave empty for the built-in toolbar")]
    public Button readingButton;
    public Button cipherButton;
    public Button methodButton;
    public Button seedButton;
    public Button restartButton;
    public TMP_Text seedLabel;
    public TMP_Text feedbackLabel;

    [Header("Parchment toolbar")]
    public bool skinButtons = true;
    public TMP_FontAsset buttonFont;
    public Color ink = new Color32(39, 70, 63, 255);
    public Color wine = new Color32(119, 50, 46, 255);
    public Color gold = new Color32(221, 178, 100, 255);
    public Color ivory = new Color32(255, 241, 201, 255);

    ScrollRect scroll;
    readonly System.Collections.Generic.List<VillageClickArea> pausedClickAreas =
        new System.Collections.Generic.List<VillageClickArea>();
    RectTransform villageContent, poemContent, toolbar, footer;
    RectTransform musicRoot;
    AudioSource music;
    ScrollNoteGlyph musicIcon;
    ScrollRoseButton rose;
    bool solved;
    float bottomScale = 1f;
    string lastTriple;
    int lastTripleFrame = -1;
    float previewUntil;
    TMP_Text readingText, cipherText, methodText;
    readonly System.Random verseRandom = new System.Random(System.Guid.NewGuid().GetHashCode());
    int poemId = -1;
    float villageTop = 1, poemTop = 1, noticeUntil;
    bool ready, readingPoem;
    string previousHint;
    const float BarWidth = 1040f;
    const float FooterWidth = 720f;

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
        SetupReadingScroll();
        CreateToolbar();
        CreateRose();
        CreateMusic();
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
        RectTransform track = (RectTransform)bar.transform;
        RectTransform handle = bar.handleRect;
        // Recover the bottom space reserved for the former horizontal scrollbar.
        if (track.anchorMin.y == 0f && track.anchorMax.y == 1f)
            track.offsetMin = new Vector2(track.offsetMin.x, 0f);

        // The native track and Handle retain their full hit areas, drag logic,
        // and VillageClickArea. Only their artwork is replaced.
        bar.transition = Selectable.Transition.None;
        if (bar.targetGraphic != null) bar.targetGraphic.color = Color.clear;
        KeepScrollHitArea(track);
        KeepScrollHitArea(handle);

        Color edge = new Color32(71, 46, 27, 255);
        Color bronze = Color.Lerp(edge, gold, .30f);
        Color glint = Color.Lerp(gold, ivory, .42f);
        var rail = ScrollStrip(track, "Bronze rule", 2.2f, 5f, bronze);
        rail.rectTransform.SetAsFirstSibling();
        ScrollStrip(rail.rectTransform, "Fine gold line", .8f, 0f, gold);
        ScrollDiamonds(rail.rectTransform, 6f, bronze);
        ScrollDiamonds(rail.rectTransform, 3.3f, glint);

        // The two pointed ends fit even at the scene's minimum handle height (20).
        var rim = ScrollStrip(handle, "Ink outline", 10f, 5f, edge);
        ScrollDiamonds(rim.rectTransform, 10f, edge);
        var trim = ScrollStrip(rim.rectTransform, "Gold leaf", 8f, .4f, gold);
        ScrollDiamonds(trim.rectTransform, 8f, gold);
        var core = ScrollStrip(trim.rectTransform, "Green ribbon", 6f, .65f, ink);
        ScrollDiamond(core.rectTransform, .5f, 4.4f, glint);

        // Tint the ribbon, never the default Unity sprite. Selected stays green.
        var colors = ColorBlock.defaultColorBlock;
        colors.colorMultiplier = 1.25f;
        colors.normalColor = colors.selectedColor = new Color(.8f, .8f, .8f, .8f);
        colors.highlightedColor = new Color(1f, 1f, .94f, .8f);
        colors.pressedColor = new Color(.52f, .58f, .57f, .8f);
        colors.disabledColor = new Color(.68f, .68f, .68f, .8f);
        colors.fadeDuration = .12f;
        bar.targetGraphic = core;
        bar.colors = colors;
        bar.transition = Selectable.Transition.ColorTint;
    }

    static void KeepScrollHitArea(RectTransform rect)
    {
        var graphic = rect.GetComponent<Graphic>();
        if (graphic == null) graphic = rect.gameObject.AddComponent<Image>();
        graphic.color = Color.clear;
        graphic.raycastTarget = true;
    }

    static Image ScrollOrnament(RectTransform rect, Color tint)
    {
        var art = rect.gameObject.AddComponent<Image>();
        art.color = tint;
        art.raycastTarget = false;
        return art;
    }

    static Image ScrollStrip(RectTransform parent, string name, float width, float inset, Color tint)
    {
        var rect = MakeRect(name, parent);
        rect.anchorMin = new Vector2(.5f, 0f);
        rect.anchorMax = new Vector2(.5f, 1f);
        rect.sizeDelta = new Vector2(width, -2f * inset);
        rect.anchoredPosition = Vector2.zero;
        return ScrollOrnament(rect, tint);
    }

    static void ScrollDiamonds(RectTransform parent, float diameter, Color tint)
    {
        ScrollDiamond(parent, 0f, diameter, tint);
        ScrollDiamond(parent, 1f, diameter, tint);
    }

    static void ScrollDiamond(RectTransform parent, float y, float diameter, Color tint)
    {
        float side = diameter * .70710678f;
        var rect = Box("Diamond", parent, 0f, 0f, side, side, .5f, y);
        rect.pivot = new Vector2(.5f, .5f);
        rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        ScrollOrnament(rect, tint);
    }

    // A separate content root keeps every village row, including rows mid-fade.
    // Changing pages never starts another simulation.
    RectTransform MakePoemPage()
    {
        RectTransform root = MakeRect("Poem Content", villageContent.parent);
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
        layout.spacing = 24;
        layout.padding = new RectOffset(0, 0, 4, 14);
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
        if (!ready || !isActiveAndEnabled) return;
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

    public void RestartReading()
    {
        if (!ready || !isActiveAndEnabled) return;
        if (readingPoem) GeneratePoem();
        else village.RestartGame(); // back to empty Day 0; the next parchment click creates Day 1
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
        if (!ready || !isActiveAndEnabled) return;
        encoder.SwitchMethod();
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
        readingText.text = readingPoem ? "To Village" : "To Poem";
        cipherText.text = encoder.mode == 0 ? "Cipher / All" :
            encoder.mode == 1 ? "Cipher / Dialog" : "Cipher / Off";
        methodText.text = encoder.useTurtle ? "Turtle" : "Grammar";
        // This number belongs to the glyph generator. Text generation has its own random state.
        seedLabel.text = "Cipher Seed " + encoder.seed;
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
        feedbackLabel.text = "Three letters correct!     " + letters;
    }

    void UpdateHint()
    {
        if (Time.unscaledTime < noticeUntil) return;
        string hint;
        if (solved) hint = readingPoem
            ? "Poem deciphered!    Click the rose to begin again."
            : "All symbols deciphered!    Read on or click the rose to restart.";
        else if (!readingPoem && village.Error != null) hint = "Check the village settings in the Console.";
        else if (!readingPoem && village.Simulation != null && village.Simulation.Day == 0)
            hint = "Click the parchment to begin Day 1.";
        else if (encoder.mode != 2)
            hint = encoder.useTurtle
                ? "Hover a symbol and type a letter.    Backspace clears a guess."
                : "Hover and type.    Shift for capitals.    Backspace clears a guess.";
        else hint = readingPoem ? "Restart to read another poem." : "Click the parchment for the next day.";
        if (hint == previousHint) return;
        previousHint = hint;
        feedbackLabel.text = hint;
    }

    void LateUpdate()
    {
        if (!ready) return;
        FitBars();
        CheckReading();
        UpdateHint();
        if (music != null && !music.mute && music.volume != musicVolume)
            music.volume = Mathf.MoveTowards(music.volume, musicVolume, Time.unscaledDeltaTime * 1.4f);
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
        rose.Show(animate, roseFallSeconds, bottomScale);
        if (!animate) return;
        string message = readingPoem ? "You deciphered the poem!" : "You deciphered the village chronicle!";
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
        feedbackLabel.text = "Rose preview";
        rose.Show(true, roseFallSeconds, bottomScale);
    }
#endif

    static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        return r;
    }

    static void Stretch(RectTransform r, float padding)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(padding, 0);
        r.offsetMax = new Vector2(-padding, 0);
    }

    static RectTransform Box(string name, Transform parent, float x, float y, float width,
        float height, float anchorX, float anchorY)
    {
        RectTransform r = MakeRect(name, parent);
        r.anchorMin = r.anchorMax = new Vector2(anchorX, anchorY);
        r.pivot = new Vector2(anchorX, anchorY);
        r.sizeDelta = new Vector2(width, height);
        r.anchoredPosition = new Vector2(x, y);
        return r;
    }

    void FitBars()
    {
        var rect = canvas as RectTransform;
        if (rect == null) return;
        float width = Mathf.Max(1, rect.rect.width - 20);
        float top = Mathf.Min(1f, width / BarWidth);
        // Keep the footer clear of both corner buttons even on a narrow Game view.
        float lower = Mathf.Min(1f, width / (FooterWidth + 350f));
        bottomScale = lower;
        if (toolbar.localScale.x != top) toolbar.localScale = new Vector3(top, top, 1);
        if (footer.localScale.x != lower) footer.localScale = new Vector3(lower, lower, 1);
        if (musicRoot != null && musicRoot.localScale.x != lower)
        {
            musicRoot.localScale = new Vector3(lower, lower, 1);
            musicRoot.anchoredPosition = new Vector2(95f * lower, 44f);
        }
        if (rose != null && rose.gameObject.activeSelf) rose.Fit(lower);
    }

    TMP_Text MakeLabel(RectTransform parent, float size, float padding)
    {
        var rect = MakeRect("Label", parent);
        Stretch(rect, padding);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (buttonFont != null) label.font = buttonFont;
        label.fontSize = size;
        label.fontSizeMin = 12;
        label.fontSizeMax = size;
        label.enableAutoSizing = true;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.alignment = TextAlignmentOptions.Center;
        label.color = ivory;
        label.raycastTarget = false;
        return label;
    }

    ScrollPlaque AddSkin(RectTransform parent, Color fill, bool clickable)
    {
        RectTransform r = MakeRect("Gilt frame", parent);
        r.SetAsFirstSibling();
        Stretch(r, 0);
        var plate = r.gameObject.AddComponent<ScrollPlaque>();
        plate.Style(fill, gold, true);
        plate.raycastTarget = clickable;
        return plate;
    }

    void CreateRose()
    {
        RectTransform host = (RectTransform)canvas;
        RectTransform root = Box("Rose Restart", host, -100, 46, 126, 84, 1, 0);
        root.pivot = new Vector2(.5f, .5f);
        var texture = roseTexture != null ? roseTexture : Resources.Load<Texture2D>("ScrollVI/Rose");
        GameObject image = null;
        if (texture != null)
        {
            // Rest the long stem diagonally on the page. Keep the caption level.
            bool tall = texture.height > 1.5f * texture.width;
            float tilt = tall ? 55f : 0f;
            float radians = tilt * Mathf.Deg2Rad;
            float boundsHeight = texture.width * Mathf.Sin(radians) + texture.height * Mathf.Cos(radians);
            float fit = Mathf.Min(roseSize / Mathf.Max(texture.width, texture.height), 84f / boundsHeight);
            var face = Box("Rose", root, 0, 0, texture.width*fit, texture.height*fit, .5f, .5f);
            face.localRotation = Quaternion.Euler(0, 0, tilt);
            var art = face.gameObject.AddComponent<RawImage>();
            art.texture = texture;
            art.raycastTarget = false;
            image = face.gameObject;
        }
        else Debug.LogWarning("Scroll VI: missing ScrollVI/Rose. Using the Restart label.", this);

        RectTransform label = Box("Restart caption", root, 0, 0, 126, 46, .5f, .5f);
        AddSkin(label, wine, false);
        MakeLabel(label, 21, 17).text = "Restart";
        rose = root.gameObject.AddComponent<ScrollRoseButton>();
        rose.Configure(host, image, label.gameObject, RestartReading);
    }

    void CreateMusic()
    {
        var clip = musicClip != null ? musicClip : Resources.Load<AudioClip>("ScrollVI/EveningAir");
        if (clip == null)
        {
            Debug.LogWarning("Scroll VI: assign Music Clip or restore Resources/ScrollVI/EveningAir.ogg.", this);
            return;
        }
        musicRoot = Box("Music", canvas, 95, 44, 48, 46, 0, 0);
        musicRoot.pivot = new Vector2(.5f, .5f);
        var plate = AddSkin(musicRoot, ink, true);
        var button = musicRoot.gameObject.AddComponent<Button>();
        button.targetGraphic = plate;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.normalColor = new Color(.91f, .91f, .91f);
        colors.highlightedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(ToggleMusic);
        var note = Box("Eighth note", musicRoot, 0, 0, 32, 32, .5f, .5f);
        musicIcon = note.gameObject.AddComponent<ScrollNoteGlyph>();
        musicIcon.raycastTarget = false;
        musicIcon.color = ivory;
        musicIcon.SetMuted(startMuted, gold);

        music = musicRoot.gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        music.loop = true;
        music.clip = clip;
        music.volume = 0;
        music.mute = startMuted;
        if (!startMuted) music.Play();
    }

    public void ToggleMusic()
    {
        if (music == null) return;
        music.mute = !music.mute;
        if (!music.mute && !music.isPlaying) music.Play();
        musicIcon.SetMuted(music.mute, gold);
    }

    TMP_Text Bind(ref Button button, string name, float x, float width, Color fill,
        UnityEngine.Events.UnityAction action)
    {
        bool generated = button == null;
        if (generated)
        {
            RectTransform box = Box(name, toolbar, x, 0, width, 50, 0, .5f);
            button = box.gameObject.AddComponent<Button>();
        }
        RectTransform r = (RectTransform)button.transform;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null) label = MakeLabel(r, 22, skinButtons ? 19 : 5);
        label.raycastTarget = false;
        if (skinButtons)
        {
            var previous = button.GetComponent<Image>();
            if (previous != null) previous.enabled = false;
            button.targetGraphic = AddSkin(r, fill, true);
            label.color = ivory;
            if (buttonFont != null) label.font = buttonFont;
            if (!generated && label.transform.parent == r)
            {
                Stretch(label.rectTransform, 18);
                label.fontSizeMin = 10;
                label.fontSizeMax = 22;
                label.enableAutoSizing = true;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.alignment = TextAlignmentOptions.Center;
            }
        }
        else if (generated)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.color = fill;
            button.targetGraphic = image;
        }
        if (generated || skinButtons)
        {
            button.transition = Selectable.Transition.ColorTint;
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = new Color(.91f,.91f,.91f);
            colors.highlightedColor = new Color(1,1,.91f);
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(.73f,.70f,.64f);
            colors.fadeDuration = .09f;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
        }
        // Inspector On Click() should be empty for these five actions.
        button.onClick.AddListener(action);
        return label;
    }

    void CreateToolbar()
    {
        toolbar = Box("Scroll VI Toolbar", canvas, 0, -18, BarWidth, 50, .5f, 1);
        footer = Box("Scroll VI Notice", canvas, 0, 20, FooterWidth, 46, .5f, 0);
        readingText = Bind(ref readingButton, "Reading", 0, 150, ink, ToggleReading);
        cipherText = Bind(ref cipherButton, "Cipher", 161, 192, ink, CycleCipher);
        methodText = Bind(ref methodButton, "Method", 364, 148, ink, CycleMethod);
        Bind(ref seedButton, "Seed", 523, 146, ink, RerollSeed).text = "New Cipher";
        Bind(ref restartButton, "Restart", 680, 136, wine, RestartReading).text = "Restart";
        if (seedLabel == null)
        {
            RectTransform panel = Box("Seed display", toolbar, 827, 0, 213, 45, 0, .5f);
            AddSkin(panel, ink, false);
            seedLabel = MakeLabel(panel, 19, 19);
        }
        if (feedbackLabel == null)
        {
            AddSkin(footer, ink, false);
            feedbackLabel = MakeLabel(footer, 21, 20);
        }
        seedLabel.raycastTarget = feedbackLabel.raycastTarget = false;
        FitBars();
    }

    void OnDestroy()
    {
        if (!ready) return;
        if (encoder != null) encoder.ThreeCorrect -= ShowTriple;
        if (readingButton != null) readingButton.onClick.RemoveListener(ToggleReading);
        if (cipherButton != null) cipherButton.onClick.RemoveListener(CycleCipher);
        if (methodButton != null) methodButton.onClick.RemoveListener(CycleMethod);
        if (seedButton != null) seedButton.onClick.RemoveListener(RerollSeed);
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartReading);
        if (toolbar != null) Destroy(toolbar.gameObject);
        if (footer != null) Destroy(footer.gameObject);
        if (rose != null) Destroy(rose.gameObject);
        if (musicRoot != null) Destroy(musicRoot.gameObject);
        if (poemContent != null) Destroy(poemContent.gameObject);
    }
}
