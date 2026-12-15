using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The image and the caption share one fixed hit area after landing.
// Neither child can steal the pointer when the appearance changes.
[AddComponentMenu("")]
[RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
public sealed class ScrollRoseButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    RectTransform root, canvas;
    GameObject flower, caption;
    Image hit;
    Button restart;
    bool landed;
    float start, duration, scale = 1f;

    public void Configure(RectTransform host, GameObject image, GameObject label,
        UnityEngine.Events.UnityAction action)
    {
        canvas = host;
        root = (RectTransform)transform;
        flower = image;
        caption = label;
        hit = gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        hit.raycastTarget = false;

        restart = gameObject.AddComponent<Button>();
        restart.targetGraphic = hit;
        restart.transition = Selectable.Transition.None;
        restart.navigation = new Navigation { mode = Navigation.Mode.None };
        restart.onClick.AddListener(action);
        Hide();
    }

    public void Show(bool animate, float seconds, float uiScale)
    {
        start = Time.unscaledTime;
        duration = animate && flower != null ? Mathf.Max(.5f, seconds) : 0f;
        landed = false;
        restart.interactable = false;
        hit.raycastTarget = false;
        Face(false);
        gameObject.SetActive(true);
        Fit(uiScale);
        Update();
    }

    public void Hide()
    {
        if (hit != null) hit.raycastTarget = false;
        if (restart != null) restart.interactable = false;
        landed = false;
        gameObject.SetActive(false);
    }

    public void Fit(float uiScale)
    {
        if (scale == uiScale) return;
        scale = uiScale;
        root.localScale = new Vector3(scale, scale, 1);
        if (landed) root.anchoredPosition = LandingPoint();
    }

    // Anchors at the lower-right corner. The bottom strip stays below the text viewport.
    Vector2 LandingPoint() { return new Vector2(-100f * scale, 46f); }

    void Update()
    {
        if (landed || root == null) return;
        float t = duration <= 0 ? 1f : Mathf.Clamp01((Time.unscaledTime - start) / duration);
        Vector2 end = LandingPoint();
        if (t >= 1f)
        {
            root.anchoredPosition = end;
            root.localRotation = Quaternion.identity;
            landed = true;
            restart.interactable = true;
            hit.raycastTarget = true;
            return;
        }

        // Ease into gravity, drift in a small arc and settle without bouncing.
        float phase = (4.8f * t + .2f) * Mathf.PI;
        float breeze = Mathf.Sin(Mathf.PI * t);
        float descent = t * t * (3f - 2f * t);
        float y = Mathf.Lerp(canvas.rect.height + 55f, end.y, descent);
        float x = Mathf.Lerp(-85f * scale, end.x, t * t) +
            scale * breeze * (21f * Mathf.Sin(phase) + 4f * Mathf.Sin(phase * 2));
        float angle = 21f * Mathf.Cos(phase) * breeze - 27f * (1f - t);
        root.anchoredPosition = new Vector2(x, y);
        root.localRotation = Quaternion.Euler(0, 0, angle);
    }

    void Face(bool hovered)
    {
        if (flower != null) flower.SetActive(!hovered);
        caption.SetActive(hovered || flower == null);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (landed) Face(true);
    }
    public void OnPointerExit(PointerEventData eventData)
    {
        if (landed) Face(false);
    }
}
