using System;
using TMPro;
using UnityEngine;
using Facet;

namespace PrismLib.UI.Toolkit
{
    /// Dense editor controls. The host supplies click routing so drag, focus and undo stay local.
    public sealed class OverlayPalette
    {
        public const float Pad = 10, Gap = 5, Row = 24;
        readonly OverlaySuite ui;
        readonly Transform parent;
        readonly TMP_FontAsset font;
        readonly Action<GameObject, Action> click;
        readonly float width;
        public OverlayPalette(OverlaySuite ui, Transform parent, TMP_FontAsset font, float width,
            Action<GameObject, Action> click)
        {
            this.ui = ui;
            this.parent = parent;
            this.font = font;
            this.width = width;
            this.click = click;
        }

        public Color ColorFor(Role role) => ui.Skin[role];

        public TextMeshProUGUI Label(Rect rect, string text, float size = 12)
            => ui.Label(parent, rect, font, text, ui.Skin[Role.TextMuted], size);

        public float Hint(float y, string text)
        {
            var w = width - Pad * 2;
            var label = ui.Label(parent, new Rect(Pad, y, w, 18), font, text, ui.Skin[Role.TextMuted],
                11.5f, TextAnchor.UpperLeft, true);
            float h = Mathf.Max(16, Mathf.Ceil(label.GetPreferredValues(text, w, 0).y));
            label.rectTransform.sizeDelta = new Vector2(w, h);
            return y - h - 8;
        }

        public TMP_InputField Field(Rect rect, string value, Action<string> commit)
        {
            var f = ui.Field(parent, rect, font, value, TextAnchor.MiddleLeft);
            f.onEndEdit.AddListener(v => commit(v));
            return f;
        }

        public RoundedRectGraphic Button(Rect rect, string text, Action action, bool primary = false)
        {
            var bg = ui.Cell(parent, rect, font, text, TextAnchor.MiddleCenter, true, false);
            if (primary)
            {
                // The suite menu's lit tile: the accent sunk into the grey (full accent glares on a dark panel).
                bg.color = Color.Lerp(ui.Skin[Role.RowHover], ui.Skin[Role.Accent], .4f);
                bg.GetComponentInChildren<TextMeshProUGUI>(true).color = ui.Skin[Role.Text];
            }
            click(bg.gameObject, action);
            return bg;
        }

        public float Actions(float y, string title, Action run, string secondary = null, Action other = null)
        {
            var w = width - Pad * 2;
            float side = other == null ? 0 : Mathf.Min(w * .42f, Mathf.Max(74, w / 3));
            Button(new Rect(Pad, y, other == null ? w : w - side - Gap, Row + 2), title, run, true);
            if (other != null) Button(new Rect(width - Pad - side, y, side, Row + 2), secondary, other);
            return y - Row - 12;
        }

        public float Toggle(float y, string label, bool value, Action<bool> set)
        {
            var row = ui.Place(parent, "Switch", new Rect(Pad, y, width - 2 * Pad, Row));
            ui.Plate(row, Role.Row);
            ui.Label(row.transform, new Rect(8, 0, width - 2 * Pad - 52, Row), font, label, ui.Skin[Role.Text]);
            var track = ui.Place(row.transform, "Track", new Rect(width - 2 * Pad - 33, -5, 25, 14));
            var rail = ui.Plate(track, Role.Off);
            rail.Radius = 7;
            rail.raycastTarget = false;
            var knob = ui.Place(track.transform, "Knob", new Rect(2, -2, 10, 10));
            var dot = ui.Plate(knob, Role.Text);
            dot.Radius = 5;
            dot.raycastTarget = false;
            Action paint = () =>
            {
                rail.color = ui.Skin[value ? Role.Accent : Role.Off];
                ((RectTransform)knob.transform).anchoredPosition = new Vector2(value ? 13 : 2, -2);
            };
            paint();
            click(row, () => { value = !value; paint(); set(value); });
            return y - Row - Gap;
        }

        public float Choices(float y, string[] names, Func<int> read, Action<int> write,
            int perRow = 0, float left = Pad, bool tabs = false)
        {
            if (names == null || names.Length == 0) return y;
            float available = width - left - Pad;
            int columns = Mathf.Min(perRow > 0 ? perRow : names.Length,
                Mathf.Max(1, Mathf.FloorToInt((available + Gap) / (tabs ? 65 : 46))));
            // Balance wrapped rows, so seven actions become 3/2/2 instead of 3/3/1.
            int rowCount = (names.Length + columns - 1) / columns;
            var cells = new RoundedRectGraphic[names.Length];
            var markers = new RoundedRectGraphic[names.Length];
            int shown = -1;
            Action paint = () =>
            {
                int current = read();
                for (int j = 0; j < cells.Length; ++j)
                {
                    if (!cells[j]) continue;
                    cells[j].color = ui.Skin[j == current ? Role.PanelBorder : Role.RowHover];
                    if (markers[j]) markers[j].gameObject.SetActive(j == current);
                }
                // The line travels from the tab that was open instead of blinking across.
                if (shown >= 0 && shown != current && current >= 0 && current < markers.Length
                    && markers[shown] && markers[current])
                    TabGlide.Run(markers[current].rectTransform, markers[shown].rectTransform);
                shown = current;
            };
            int row = 0, col = 0, count = columns;
            for (int i = 0; i < names.Length; ++i)
            {
                int index = i;
                if (col == count)
                {
                    ++row;
                    col = 0;
                    count = (names.Length - i + rowCount - row - 1) / (rowCount - row);
                }
                float w = (available + Gap) / count - Gap;
                var bounds = new Rect(left + col++ * (w + Gap), y - row * (Row + Gap), w, Row);
                cells[i] = Button(bounds, names[i], () => { write(index); paint(); });
                if (!tabs) continue;
                var line = ui.Place(cells[i].transform, "Active", new Rect(4, 2 - Row, w - 8, 2));
                markers[i] = ui.Plate(line, Role.Accent);
                markers[i].raycastTarget = false;
                markers[i].AAFringe = 0f;   // a crisp 2-unit line: the soft fringe read as a thick pill
                markers[i].Radius = 0f;
            }
            paint();
            return y - (Row + Gap) * rowCount - (tabs ? 4 : 0);
        }

        /* A tab marker easing over from the old tab's marker: a temporary offset and x-stretch on
           top of where the layout put it, both taken back off when it lands (or if it hides
           mid-way). Paced by PrismLib's animation length; 0 there means it just appears. */
        private sealed class TabGlide : MonoBehaviour
        {
            private Vector3 _home, _from;
            private float _stretch = 1f, _t, _sec;

            internal static void Run(RectTransform to, RectTransform from)
            {
                float sec = Anim.Duration / 1000f * 1.2f;
                if (sec < 0.01f || to.parent == null) return;
                var g = to.GetComponent<TabGlide>();
                if (g != null && g.enabled) g.Land();
                else if (g == null) g = to.gameObject.AddComponent<TabGlide>();
                var p = to.parent;
                Vector3 here = p.InverseTransformPoint(to.TransformPoint(to.rect.center));
                Vector3 there = p.InverseTransformPoint(from.TransformPoint(from.rect.center));
                g._home = to.localPosition;
                g._from = there - here;
                g._stretch = to.rect.width > 0.5f ? from.rect.width / to.rect.width : 1f;
                g._t = 0f; g._sec = sec;
                g.enabled = true;
                g.Paint(0f);
            }

            private void Update()
            {
                _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / _sec);
                if (_t >= 1f) { Land(); return; }
                Paint(1f - (1f - _t) * (1f - _t));   // ease out: quick start, soft landing
            }

            private void Paint(float k)
            {
                var rt = (RectTransform)transform;
                float s = Mathf.Lerp(_stretch, 1f, k);
                rt.localScale = new Vector3(s, 1f, 1f);
                // Stretching about the pivot moves the centre by (1 − s)·centre: put it back.
                rt.localPosition = _home + _from * (1f - k) + new Vector3((1f - s) * rt.rect.center.x, 0f, 0f);
            }

            private void Land()
            {
                transform.localScale = Vector3.one;
                transform.localPosition = _home;
                enabled = false;
            }

            private void OnDisable() { if (_t < 1f) { _t = 1f; transform.localScale = Vector3.one; transform.localPosition = _home; } }
        }
    }
}
