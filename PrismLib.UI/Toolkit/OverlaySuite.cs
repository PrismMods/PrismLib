using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismLib.UI.Toolkit
{
    /// Per-host bridge for overlays that share the game's EventSystem and TMP fonts.
    public sealed class OverlaySuite
    {
        readonly List<CanvasScaler> canvases = new List<CanvasScaler>();
        public readonly Facet.Theme Skin = Suite.Wear(new Facet.Theme());
        public float Scale { get; private set; } = 1f;
        public Vector2 ReferenceSize => new Vector2(1920f, 1080f) / Scale;

        public float PixelsPerUnit(Vector2 screen)
            => Facet.OverlayScale.PixelsPerUnit(screen.x, screen.y, 1920f, 1080f, Scale);

        public void SetScale(float value)
        {
            Scale = Facet.OverlayScale.Normalize(value);
            canvases.RemoveAll(c => !c);
            foreach (var scaler in canvases) scaler.referenceResolution = ReferenceSize;
        }

        public void Attach(GameObject root)
        {
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            canvases.RemoveAll(c => !c);
            canvases.Add(scaler);
        }

        public GameObject Place(Transform parent, string name, Rect bounds)
        {
            var go = Rect(name, parent);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = bounds.position;
            rt.sizeDelta = bounds.size;
            return go;
        }

        public RoundedRectGraphic Plate(GameObject go, Facet.Role role)
        {
            var bg = go.AddComponent<RoundedRectGraphic>();
            bg.Radius = Skin.Sizes.Radius;
            bg.color = Skin[role];
            bg.raycastTarget = true;
            return bg;
        }

        private TextMeshProUGUI Caption(GameObject go, TMP_FontAsset font, string text, float size,
            TextAnchor anchor, float left, float right)
        {
            var label = Rect("L", go.transform);
            var r = (RectTransform)label.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, 0f);
            r.offsetMax = new Vector2(-right, 0f);
            return Tmp(font, label, text, size, anchor, Skin[Facet.Role.Text]);
        }

        public RoundedRectGraphic Cell(Transform parent, Rect bounds, TMP_FontAsset font, string text,
            TextAnchor anchor, bool button, bool selected)
        {
            var go = Place(parent, "Cell", bounds);
            var bg = Plate(go, selected ? Facet.Role.PanelBorder : button ? Facet.Role.RowHover : Facet.Role.Row);
            var inset = anchor == TextAnchor.MiddleLeft ? Skin.Sizes.Gap : 0f;
            Caption(go, font, text, Skin.Sizes.Small, anchor, inset, inset).overflowMode = TextOverflowModes.Truncate;
            return bg;
        }

        public TMP_InputField Field(Transform parent, Rect bounds, TMP_FontAsset font, string value, TextAnchor anchor, bool multi = false)
        {
            var go = Place(parent, "F", bounds);
            Plate(go, Facet.Role.TitleBar);
            go.AddComponent<RectMask2D>();
            var pad = Skin.Sizes.ControlPad;
            var label = Caption(go, font, value, Skin.Sizes.Body, anchor, pad, pad);
            label.name = "T";
            label.richText = false;
            if (multi)
            {
                var inset = new Vector2(0, Skin.Sizes.FieldPad);
                label.rectTransform.offsetMin += inset;
                label.rectTransform.offsetMax -= inset;
                Wrap(label, true);
            }
            var field = BuildInputField(Skin[Facet.Role.Accent], go, label);
            field.lineType = multi ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            field.text = value;
            return field;
        }

        public TextMeshProUGUI Label(Transform parent, Rect bounds, TMP_FontAsset font, string text,
            Color color, float size = 12f, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var label = Tmp(font, Place(parent, "L", bounds), text, size, anchor, color, wrap);
            label.overflowMode = TextOverflowModes.Truncate;
            return label;
        }

        public RoundedRectGraphic WindowFrame(GameObject panel, TMP_FontAsset font, string title,
            out RoundedRectGraphic header)
        {
            var frame = panel.GetComponent<RoundedRectGraphic>() ?? panel.AddComponent<RoundedRectGraphic>();
            frame.Radius = Skin.Sizes.Radius;
            frame.color = Skin[Facet.Role.Panel];
            frame.BorderWidth = Skin.Sizes.Line;
            frame.BorderColor = Skin[Facet.Role.Line];
            frame.raycastTarget = true;
            var head = Rect("Head", panel.transform);
            var r = (RectTransform)head.transform;
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(.5f, 1);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(0, 28);
            header = Plate(head, Facet.Role.Row);
            var caption = Caption(head, font, title, Skin.Sizes.Body, TextAnchor.MiddleLeft, 10, 30);
            caption.name = "T";
            caption.fontStyle = FontStyles.Bold;
            caption.overflowMode = TextOverflowModes.Truncate;
            return frame;
        }

        // uGUI TextAnchor → TMP alignment. TMP's Left/Center/Right are the
        // vertically-centered ("Middle*") variants.
        public static TextAlignmentOptions Align(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft:    return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter:  return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight:   return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft:   return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight:  return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft:    return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter:  return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight:   return TextAlignmentOptions.BottomRight;
                default:                      return TextAlignmentOptions.Left;
            }
        }

        private static void Wrap(TMP_Text text, bool wrap)
        {
#if UNITY_6000_0_OR_NEWER
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
#else
            // The game build also loads on versions predating TextWrappingModes.
            text.enableWordWrapping = wrap;
#endif
        }

        // Add a configured TMP label to an existing GameObject. Matches the legacy
        // Text defaults the builders assumed: no wrap, overflow, rich text on,
        // non-interactive.
        public static TextMeshProUGUI Tmp(TMP_FontAsset font, GameObject go, string text, float size,
            TextAnchor anchor, Color color, bool wrap = false)
        {
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = Align(anchor);
            Wrap(t, wrap);
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static TMP_InputField BuildInputField(Color accent, GameObject fieldGo, TextMeshProUGUI txt)
        {
            var input = fieldGo.AddComponent<TMP_InputField>();
            input.textViewport = (RectTransform)fieldGo.transform;
            input.textComponent = txt;
            input.caretWidth = 1;
            input.customCaretColor = true;
            input.caretColor = Suite.Text;
            input.selectionColor = new Color(accent.r, accent.g, accent.b, 0.45f);
            // AddComponent runs OnEnable BEFORE textComponent is assigned, so on an active
            // canvas the caret object is never created — a re-enable builds it properly.
            input.enabled = false;
            input.enabled = true;
            return input;
        }

        public static GameObject Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

    }
}
