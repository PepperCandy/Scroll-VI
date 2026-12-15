using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Folio;

public sealed class CipherNotebook : MonoBehaviour
{
    const float TempoScale = 1.75f;
    const float FirstBeat = .5f, Beat = .76f, Flight = .6f, Duration = 4f;
    const float EndingDuration = 2f * TempoScale;
    const int Letters = SymbolGrammar.Count;
    readonly TMP_Text[] keys = new TMP_Text[Letters];
    readonly RawImage[] entries = new RawImage[Letters];
    readonly Inscription[] marks = new Inscription[3];
    readonly int[] batch = new int[3];

    SymbolEncoder encoder;
    Folio folio;
    RectTransform host, book, tab, stage, seal;
    RectTransform curtain, backdrop;
    readonly RectTransform[] sparks = new RectTransform[12];
    TMP_Text summary, heading;
    RectTransform ending, finalSeal, finalRule, choices;
    TMP_Text tally;
    AudioSource sound, pen;
    AudioClip cadence, coda;
    readonly AudioClip[] strokes = new AudioClip[4];
    Camera pageCamera;
    int count, completed, nextStroke;
    ulong recorded;
    bool turtle, finalBatch;
    public bool Finished { get; private set; }
    float slide, start;
    public bool Writing => count != 0 || (ending != null && ending.gameObject.activeSelf);
    public float Width { get; private set; }

    public void Bind(Folio page, SymbolEncoder reader, UnityEngine.Events.UnityAction read,
        UnityEngine.Events.UnityAction restart)
    {
        folio = page;
        encoder = reader;
        host = (RectTransform)page.transform;
        pageCamera = page.GetComponent<Canvas>().worldCamera;
        book = Box("Notebook", host, 0, 0, 384, 640, 1, .5f);
        folio.Picture(book, Resources.Load<Texture2D>("Folio/Ledger")).raycastTarget = true;

        folio.Label(Box("Heading", book, -15, 260, 226, 48), "Cipher Notes", 31, Red);
        folio.Cut(Box("Blossom", book, 103, 259, 28, 28), 369, 211, 42, 42);
        summary = folio.Label(Box("Count", book, 0, -268, 255, 37), "", 19, Brown);
        for (int i = 0; i < Letters; ++i)
        {
            char letter = (char)((i < 26 ? 'A' : 'a') + i % 26);
            keys[i] = folio.Label(Box(letter.ToString(), book, 0, 0, 28, 33), letter.ToString(), i < 26 ? 24 : 21, Red);
            float size = i < 26 ? 37 : 33;
            var r = Box("Entry", book, 0, 0, size, size);
            entries[i] = folio.Picture(r, encoder.Alphabet);
            entries[i].uvRect = new Rect(i % SymbolInk.Columns / (float)SymbolInk.Columns,
                i / SymbolInk.Columns / (float)SymbolInk.Rows, 1f / SymbolInk.Columns, 1f / SymbolInk.Rows);
        }

        tab = Box("Index tab", book, -159, 234, 58, 130);
        folio.Cut(tab, 196, 64, 72, 136);
        var text = folio.Label(Box("Tab title", tab, 0, 19, 80, 32), "Notes", 22, new Color32(255,231,166,255));
        text.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
        BuildStage();
        BuildEnding(read, restart);
        encoder.LetterWritten += WriteLetter;
        ResetPage();
        Fit(false);
    }

    public void ResetPage()
    {
        finalBatch = false;
        if (count != 0) End();
        if (ending.gameObject.activeSelf) CloseEnding();
        if (encoder.Confirmed == 0) Finished = false;
        turtle = encoder.useTurtle;
        recorded = encoder.Confirmed;
        completed = 0;
        for (int i = 0; i < Letters; ++i)
        {
            bool used = !turtle || i < SymbolGrammar.CaseSize;
            keys[i].gameObject.SetActive(used);
            int column = i / 13;
            float x = turtle ? -95 + column * 143 : -122 + column * 70 + (column >= 2 ? 6 : 0);
            float y = 206 - i % 13 * 36;
            keys[i].rectTransform.anchoredPosition = new Vector2(x, y);
            entries[i].rectTransform.anchoredPosition = new Vector2(x + (turtle ? 61 : 33), y);
            bool known = used && (recorded & (1UL << (i + 1))) != 0;
            entries[i].enabled = known;
            if (known) ++completed;
        }
        SetCount();
    }

    void SetCount()
    {
        summary.text = completed + (completed == 1 ? " Letter Confirmed" : " Letters Confirmed");
    }

    void BuildStage()
    {
        var shade = Box("Confirmation", host, 0, 0, 0, 0);
        Stretch(shade);
        curtain = shade;
        backdrop = Box("Shutter", host, 0, 0, 0, 0);
        Stretch(backdrop);
        backdrop.SetSiblingIndex(book.GetSiblingIndex());
        var velvet = backdrop.gameObject.AddComponent<Image>();
        velvet.color = new Color32(42, 19, 16, 255);
        backdrop.gameObject.SetActive(false);

        stage = Box("Proof", shade, 0, 0, 880, 360);
        folio.Picture(stage, Resources.Load<Texture2D>("Folio/Vellum"));
        for (int i = 0; i < 2; ++i)
        {
            var spray = Box("Ivy", stage, i == 0 ? -366 : 366, 125, 124, 88);
            if (i == 1) spray.localScale = new Vector3(-1, 1, 1);
            folio.Cut(spray, 0, 64, 185, 132);
        }
        heading = folio.Label(Box("Heading", stage, 0, 119, 620, 61), "", 38, Red);
        folio.Cut(Box("Rule", stage, 0, 75, 265, 40), 12, 283, 318, 48);
        folio.Label(Box("Skip", stage, 0, -139, 345, 31), "Space To Continue", 17, Brown);
        for (int i = 0; i < marks.Length; i++)
            marks[i] = new Inscription(folio, stage, encoder.Alphabet.width / SymbolInk.Columns);
        seal = Box("Seal", stage, 361, -88, 100, 119);
        folio.Cut(seal, 410, 90, 82, 99);
        seal.localRotation = Quaternion.Euler(0, 0, -13);
        for (int i = 0; i < sparks.Length; ++i)
        {
            sparks[i] = Box("Gilt", stage, 0, 0, 13, 16);
            folio.Cut(sparks[i], 254, 218, 24, 26);
        }
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 0;
        pen = gameObject.AddComponent<AudioSource>();
        pen.playOnAwake = false;
        pen.spatialBlend = 0;
        cadence = Resources.Load<AudioClip>("Folio/Cadence");
        coda = Resources.Load<AudioClip>("Folio/Coda");
        for (int i = 0; i < strokes.Length; i++)
            strokes[i] = Resources.Load<AudioClip>("Folio/Nib" + (i + 1));
        shade.gameObject.SetActive(false);
    }

    void BuildEnding(UnityEngine.Events.UnityAction read, UnityEngine.Events.UnityAction restart)
    {
        ending = Box("Colophon", host, 0, 0, 780, 420);
        folio.Picture(ending, Resources.Load<Texture2D>("Folio/Vellum")).raycastTarget = true;
        finalSeal = Box("Signet", ending, 0, 120, 87, 105);
        folio.Cut(finalSeal, 410, 90, 82, 99);
        folio.Label(Box("Title", ending, 0, 28, 644, 84), "Scroll Deciphered", 57, Red);
        finalRule = Box("Rule", ending, 0, -20, 313, 38);
        folio.Cut(finalRule, 12, 283, 318, 48);
        tally = folio.Label(Box("Letters", ending, 0, -61, 580, 45), "", 26, Brown);
        choices = Box("Actions", ending, 0, -136, 570, 64);
        folio.Cut(Box("Star", choices, 0, 0, 24, 26), 254, 218, 24, 26);
        Choice("Read", -135, read);
        Choice("Next", 135, restart);
        ending.gameObject.SetActive(false);
    }

    void Choice(string text, float x, UnityEngine.Events.UnityAction action)
    {
        var rect = Box(text, choices, x, 0, 226, 58);
        var face = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = colors.selectedColor = Color.clear;
        colors.highlightedColor = new Color32(250, 217, 153, 255);
        colors.pressedColor = new Color32(231, 181, 107, 255);
        colors.fadeDuration = 0;
        button.colors = colors;
        folio.Label(Box("Caption", rect, 0, 0, 226, 58), text, 31, Red);
        button.onClick.AddListener(CloseEnding);
        button.onClick.AddListener(action);
    }

    public void FinishPoem() => finalBatch = true;

    void ShowEnding()
    {
        finalBatch = false;
        Finished = true;
        encoder.Recording = true;
        start = Time.unscaledTime;
        backdrop.localScale = Vector3.one;
        backdrop.gameObject.SetActive(true);
        ending.gameObject.SetActive(true);
        tally.text = summary.text;
        Play(coda);
        SetEnding(0);
    }

    void SetEnding(float t)
    {
        float scale = Mathf.Min((host.rect.width - Width - 36) / 780, host.rect.height / 500, 1.16f);
        ending.anchoredPosition = new Vector2(-Width * .5f, 0);
        ending.localScale = new Vector3(scale, scale * Ease(t / .55f), 1);
        finalSeal.localScale = Vector3.one * Ease((t - .34f) / .55f);
        finalRule.localScale = new Vector3(Ease((t - .63f) / .62f), 1, 1);
        tally.rectTransform.localScale = Vector3.one * Ease((t - .93f) / .49f);
        choices.localScale = Vector3.one * Ease((t - 1.39f) / .61f);
        choices.gameObject.SetActive(t >= 1.39f);
    }

    void CloseEnding()
    {
        ending.gameObject.SetActive(false);
        backdrop.gameObject.SetActive(false);
        encoder.Recording = false;
        sound.Stop();
    }

    void Play(AudioClip clip)
    {
        sound.clip = clip;
        sound.Play();
    }

    void WriteLetter()
    {
        pen.PlayOneShot(strokes[nextStroke], .77f);
        nextStroke = (nextStroke + 1) % strokes.Length;
    }

    public void Mute(bool mute) => sound.mute = pen.mute = mute;

    static float Ease(float x) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(x));

    void Fit(bool forceOpen)
    {
        float h = host.rect.height, w = host.rect.width;
        float s = Mathf.Min(h / 675, w / 945);
        float peek = 61 * s;
        float edge = Mathf.Lerp(peek, 389 * s, Ease(slide));
        book.localScale = Vector3.one * s;
        book.anchoredPosition = new Vector2(192 * s - edge, 0);
        bool hover = Mouse.current != null && Application.isFocused &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(book, Mouse.current.position.ReadValue(),
                pageCamera, out var p) && p.x >= book.rect.xMin && Mathf.Abs(p.y) <= book.rect.yMax;
        float speed = forceOpen ? 2.15f / TempoScale : 3.4f;
        slide = Mathf.MoveTowards(slide, forceOpen || hover ? 1 : 0, Time.unscaledDeltaTime * speed);
        tab.gameObject.SetActive(slide < .15f);
        Width = edge;
    }

    public void Tick()
    {
        var keyboard = Keyboard.current;
        bool skip = keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
        if (ending.gameObject.activeSelf)
        {
            Fit(true);
            float age = Time.unscaledTime - start;
            if (age > .2f && skip)
            {
                if (age < EndingDuration) start = Time.unscaledTime - EndingDuration;
                else { CloseEnding(); return; }
            }
            SetEnding((Time.unscaledTime - start) / TempoScale);
            return;
        }
        ulong fresh = encoder.Confirmed & ~recorded;
        if (count == 0 && fresh != 0) Begin(fresh);
        Fit(count != 0);
        if (count == 0)
        {
            if (finalBatch) ShowEnding();
            return;
        }
        float elapsed = Time.unscaledTime - start;
        float t = elapsed / TempoScale;
        if ((elapsed > .18f && skip) || t >= Duration)
        {
            End();
            if (finalBatch && (encoder.Confirmed & ~recorded) == 0) ShowEnding();
            return;
        }
        float width = host.rect.width, height = host.rect.height;
        float scale = Mathf.Min((width - Width - 36) / 880, height / 435, 1.16f);
        float last = FirstBeat + 3 * Beat;
        float fade = Ease(t / .38f);
        float outFade = Ease((t - last - .43f) / .52f);
        float uncover = finalBatch ? 0 : Ease((t - Duration + .25f) / .25f);
        backdrop.localScale = new Vector3(1, fade * (1 - uncover), 1);
        curtain.offsetMax = new Vector2(-Width + 19 * book.localScale.x, 0);
        float enter = Ease((t - .07f) / .42f);
        float impact = Mathf.Max(0, t - last - .12f);
        stage.localScale = new Vector3(scale * (.94f + .06f * enter), scale * enter * (1 - outFade), 1);
        for (int i = 0; i < sparks.Length; ++i)
        {
            float angle = i * 2.4f;
            float phase = Mathf.Clamp01(impact * 2.55f);
            sparks[i].anchoredPosition = seal.anchoredPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
                * (43 + (21 + 9 * (i % 4)) * (2 - phase) * phase);
            sparks[i].localScale = Vector3.one * Mathf.Sin(Mathf.PI * phase);
        }
        seal.localScale = Vector3.one * (1 + .36f * (1 - Ease((t - last) / .22f)));
        seal.gameObject.SetActive(t >= last);
        for (int i = 0; i < count; i++)
        {
            float span = Beat * 3 / count;
            float draw = Mathf.Clamp01((t - FirstBeat - span * i) / (span - .08f));
            int index = batch[i] - 1;
            float flight = Ease((t - last - .3f - .08f * i) / Flight);
            var mark = marks[i];
            mark.Write(draw);
            var target = entries[index].rectTransform;
            mark.Fly(target, flight, stage);
            if (flight >= 1 && !entries[index].enabled)
            {
                entries[index].enabled = true;
                ++completed;
                SetCount();
            }
        }
    }

    void Begin(ulong fresh)
    {
        for (int i = 1; i <= Letters && count < batch.Length; i++)
            if ((fresh & (1UL << i)) != 0) batch[count++] = i;

        heading.text = count == 3 ? "Three Letters Confirmed" : count == 2 ? "The Final Letters" : "The Final Letter";
        encoder.Recording = true;
        start = Time.unscaledTime;
        Play(cadence);
        summary.text = "Recording...";
        backdrop.gameObject.SetActive(true);
        curtain.gameObject.SetActive(true);
        for (int i = 0; i < marks.Length; i++)
        {
            marks[i].Show(i < count);
            if (i >= count) continue;
            int id = batch[i];
            marks[i].Prepare(encoder, id, keys[id - 1].text, (i - (count - 1) * .5f) * 231);
        }
    }

    void End()
    {
        for (int i = 0; i < count; i++)
        {
            int id = batch[i];
            recorded |= 1UL << id;
            if (entries[id - 1].enabled) continue;
            entries[id - 1].enabled = true;
            completed++;
        }
        SetCount();
        count = 0;
        sound.Stop();
        backdrop.gameObject.SetActive(false);
        curtain.gameObject.SetActive(false);
        encoder.Recording = false;
    }

    void OnDestroy()
    {
        if (encoder != null)
        {
            encoder.Recording = false;
            encoder.LetterWritten -= WriteLetter;
        }
        foreach (var mark in marks) mark?.Dispose();
    }

    // Sort the painted texels once. This removes pen lifts from the playback
    // clock and retains the dry edges and pressure of the original strokes.
    sealed class Inscription
    {
        readonly Texture2D texture;
        readonly RawImage image;
        readonly TMP_Text letter;
        readonly Color32[] ink, visible;
        readonly int[] indices;
        readonly float[] travel;
        int used, written;
        Vector2 origin;

        public Inscription(Folio page, RectTransform stage, int size)
        {
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            ink = new Color32[size * size];
            visible = new Color32[ink.Length];
            indices = new int[ink.Length];
            travel = new float[ink.Length];
            letter = page.Label(Box("Letter", stage, 0, 0, 90, 80), "", 55, Red);
            image = page.Picture(Box("Inscription", stage.parent, 0, 0, 100, 100), texture);
        }

        public void Show(bool active)
        {
            letter.enabled = active;
            image.enabled = active;
        }

        public void Prepare(SymbolEncoder encoder, int id, string text, float x)
        {
            origin = new Vector2(x, 1);
            letter.rectTransform.anchoredPosition = new Vector2(x, -82);
            letter.fontSize = char.IsUpper(text[0]) ? 63 : 55;
            letter.text = text;
            encoder.CopyLetter(id, ink, travel);
            used = written = 0;
            for (int p = 0; p < ink.Length; p++)
            {
                visible[p] = ink[p];
                visible[p].a = 0;
                if (ink[p].a == 0) continue;
                indices[used] = p;
                travel[used++] = travel[p];
            }
            Array.Sort(travel, indices, 0, used);
            texture.SetPixels32(visible);
            texture.Apply(false);
        }

        public void Write(float t)
        {
            letter.enabled = t > .1f;
            letter.rectTransform.localScale = Vector3.one * Ease((t - .1f) * 3);
            int to = (int)(t * used);
            if (to <= written) return;
            while (written < to)
            {
                int p = indices[written++];
                visible[p] = ink[p];
            }
            texture.SetPixels32(visible);
            texture.Apply(false);
        }

        public void Fly(RectTransform target, float t, RectTransform stage)
        {
            var rect = image.rectTransform;
            var parent = rect.parent;
            Vector2 end = parent.InverseTransformPoint(target.position);
            float ratio = target.lossyScale.x / parent.lossyScale.x;
            float scale = stage.localScale.x;
            rect.anchoredPosition = Vector2.Lerp(origin * scale, end, t)
                + Vector2.up * (Mathf.Sin(Mathf.PI * t) * 106 * scale);
            rect.localScale = Vector3.one * Mathf.Lerp(1.08f * scale, target.rect.width * .01f * ratio, t);
            image.enabled = t < 1;
        }

        public void Dispose() => Destroy(texture);
    }
}
