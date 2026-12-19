using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BiomeFoodMenu
{
    internal static class Ui
    {
        public static readonly Color Idle = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color Selected = new Color(1f, 0.75f, 0.3f, 0.45f);

        private const float MaxFontSize = 15f;

        // Sizes the font to the button by measuring, and keeps multi-word labels on one line:
        // in the game client TMP wrapped them even with wrapping off.
        public static void SetLabel(TMP_Text text, string label)
        {
            text.text = label.Replace(' ', ' ');
            text.fontSize = MaxFontSize;
            float available = text.rectTransform.rect.width - 4f;
            float needed = text.preferredWidth;
            if (available > 0f && needed > available)
            {
                text.fontSize = MaxFontSize * available / needed;
            }
        }

        public static Image MakeButton(RectTransform parent, TMP_Text template, string label, Color textColor,
            Vector2 anchorMin, Vector2 anchorMax, out TMP_Text text, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(1f, 1f);
            rect.offsetMax = new Vector2(-1f, -1f);

            Image background = go.GetComponent<Image>();
            background.color = Idle;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(onClick);

            text = MakeText(rect, template, textColor);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(2f, 0f);
            textRect.offsetMax = new Vector2(-2f, 0f);
            SetLabel(text, label);
            return background;
        }

        public static TMP_Text MakeText(RectTransform parent, TMP_Text template, Color color)
        {
            var go = new GameObject("text", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            TMP_Text text = go.AddComponent<TextMeshProUGUI>();
            if (template)
            {
                text.font = template.font;
            }
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }
    }
}
