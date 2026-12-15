using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;

// The reading canvas keeps native screen coordinates for glyph and scrollbar hit tests.
[RequireComponent(typeof(Canvas))]
public sealed class Folio : MonoBehaviour
{
    public static readonly Color Red = new Color32(125, 35, 18, 255);
    public static readonly Color Brown = new Color32(67, 38, 19, 255);
    static readonly Vector2 Center = new Vector2(.5f, .5f);

    Camera view;
    Material press;
    PixelPass pass;
    Texture2D ornaments;
    TMP_FontAsset font;

    public static RectTransform Box(string name, Transform parent, float x, float y,
        float width, float height, float ax = .5f, float ay = .5f)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(ax, ay);
        r.pivot = Center;
        r.sizeDelta = new Vector2(width, height);
        r.anchoredPosition = new Vector2(x, y);
        return r;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public RawImage Picture(RectTransform rect, Texture texture)
    {
        var face = rect.gameObject.AddComponent<RawImage>();
        face.texture = texture;
        face.raycastTarget = false;
        return face;
    }

    // The engraving sheet is authored at twice the layout size, from the top left.
    public RawImage Cut(RectTransform rect, float x, float y, float width, float height)
    {
        var face = Picture(rect, ornaments);
        face.uvRect = new Rect(x / 512, 1 - (y + height) / 384, width / 512, height / 384);
        return face;
    }

    public TMP_Text Label(RectTransform rect, string text, float size, Color tint)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.alignment = TextAlignmentOptions.Center;
        label.color = tint;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    public void Bind(TMP_FontAsset face, int targetHeight)
    {
        font = face;
        ornaments = Resources.Load<Texture2D>("Folio/Fleurons");
        var back = Box("Vellum", transform, 0, 0, 0, 0);
        Stretch(back);
        back.SetAsFirstSibling();
        Picture(back, Resources.Load<Texture2D>("Folio/Vellum"));

        view = Camera.main;
        if (view == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        // Overlay canvases are composited after URP. Put the whole manuscript in the camera color buffer.
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = view;
        canvas.planeDistance = 10;
        view.allowHDR = false;
        view.allowMSAA = false;
        press = new Material(Resources.Load<Shader>("Folio/Press"));
        pass = new PixelPass(press, targetHeight);
    }

    void OnEnable() => RenderPipelineManager.beginCameraRendering += QueuePass;
    void OnDisable() => RenderPipelineManager.beginCameraRendering -= QueuePass;

    void QueuePass(ScriptableRenderContext context, Camera camera)
    {
        if (camera == view && pass != null)
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
    }

    void OnDestroy()
    {
        if (press != null) Destroy(press);
    }

    sealed class PixelPass : ScriptableRenderPass
    {
        readonly Material material;
        readonly int height;

        public PixelPass(Material material, int height)
        {
            this.material = material;
            this.height = Mathf.Max(1, height);
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            var source = resources.activeColorTexture;
            var desc = graph.GetTextureDesc(source);
            int step = Mathf.Max(1, Mathf.RoundToInt((float)desc.height / height));
            // Round the reduced buffer up. Only the very last row or column may be cropped.
            desc.width = (desc.width + step - 1) / step;
            desc.height = (desc.height + step - 1) / step;
            desc.name = "Printed pixels";
            desc.filterMode = FilterMode.Point;
            desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB;
            desc.clearBuffer = false;
            var dots = graph.CreateTexture(desc);
            material.SetInt("_Step", step);
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, dots, material, 0),
                passName: "Sample page");
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(dots, source, material, 1),
                passName: "Expand whole pixels");
        }
    }
}
