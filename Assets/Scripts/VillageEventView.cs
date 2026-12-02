using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VillageScroll
{
    // Attach to EventRow prefab
    public sealed class VillageEventView : MonoBehaviour
    {
        public TMP_Text bodyText;
        public Image locationIcon;
        public CanvasGroup fadeGroup;
        [Min(0)] public float iconTextGap = 8f;

        public string ValidateReferences()
        {
            if (bodyText == null) return "Event prefab: assign Body Text.";
            if (locationIcon == null) return "Event prefab: assign Location Icon.";
            if (fadeGroup == null) return "Event prefab: assign Fade Group (CanvasGroup on EventRow).";
            return null;
        }

        public void Bind(string text, Sprite icon)
        {
            locationIcon.sprite = icon;
            locationIcon.enabled = icon != null;
            // <space> advances the pen here only; wrapped lines start at the normal left margin.
            float indent = icon == null ? 0f : locationIcon.rectTransform.rect.width + iconTextGap;
            bodyText.richText = true;
            string prefix = indent <= 0 ? "" : "<space=" + indent.ToString("0.###", CultureInfo.InvariantCulture) + ">";
            bodyText.text = prefix + EscapeLiteral(text ?? "");
            fadeGroup.alpha = 0;
            // Reading this paragraph must not intercept the Scroll View's click/drag handling.
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = false;
        }

        public void SetOpacity(float alpha) { fadeGroup.alpha = Mathf.Clamp01(alpha); }

        private static string EscapeLiteral(string text)
        {
            // Preserve literal '<' in names/cipher output instead of letting it introduce TMP tags.
            return text.Replace("<", "<noparse><</noparse>");
        }
    }
}
