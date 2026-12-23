using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* The selected target's exact values, and undo/redo. Fields are plain TextFields, not
       Widgets.Text: that one records History keyed `host/page/label#n`, which would undo into whichever
       target happens to be selected later. Every gesture (drag, grip, knob, crop edge, field
       commit) records exactly one History step, keyed per gesture so two quick gestures on one
       target never coalesce into one. */
    public sealed partial class LayoutEditor
    {
        private VisualElement _inspector, _inspectorBody;
        private TextField _fx, _fy, _fsize, _frot;
        private VisualElement[] _anchorCells;
        private Button _closestBtn;
        private Snapshot _before;
        private int _gesture;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private sealed class Snapshot
        {
            public float Cx, Cy, Scale, Rot;
            public int Anchor;
            public bool Closest;
            public float[] Crop;

            public bool Same(Snapshot o) =>
                o != null && Cx == o.Cx && Cy == o.Cy && Scale == o.Scale && Rot == o.Rot && Anchor == o.Anchor
                && Closest == o.Closest && (Crop == null ? o.Crop == null : o.Crop != null && Crop[0] == o.Crop[0]
                && Crop[1] == o.Crop[1] && Crop[2] == o.Crop[2] && Crop[3] == o.Crop[3]);
        }

        private Snapshot Snap(Frame f)
        {
            var b = Guard(f, () => f.T.GetBox(), null);
            if (b == null) return null;
            return new Snapshot
            {
                Cx = b[0], Cy = b[1],
                Scale = Guard(f, () => f.T.GetScale(), 1f),
                Rot = f.T.GetRotation != null ? Guard(f, () => f.T.GetRotation(), 0f) : 0f,
                Anchor = f.T.GetAnchor != null ? Guard(f, () => f.T.GetAnchor(), 4) : 4,
                Closest = f.T.GetAnchorClosest != null && Guard(f, () => f.T.GetAnchorClosest(), false),
                Crop = f.T.GetCrop != null ? Guard(f, () => (float[])f.T.GetCrop().Clone(), null) : null,
            };
        }

        // Anchor first (its setter keeps the on-screen spot), position last: size, rotation and
        // crop setters may re-derive the position from the anchor.
        private void Restore(Frame f, Snapshot s)
        {
            if (s == null || f.Broken) return;
            Guard(f, () =>
            {
                if (f.T.SetAnchorClosest != null) f.T.SetAnchorClosest(s.Closest);
                if (f.T.SetAnchor != null) f.T.SetAnchor(s.Anchor);
                f.T.SetScale(s.Scale);
                if (f.T.SetRotation != null) f.T.SetRotation(s.Rot);
                if (f.T.SetCrop != null && s.Crop != null) f.T.SetCrop((float[])s.Crop.Clone());
                f.T.MoveTo(s.Cx, s.Cy);
                return true;
            }, false);
        }

        partial void BeginGesture(Frame f) { _before = Snap(f); }

        partial void EndGesture(Frame f)
        {
            var before = _before;
            _before = null;
            var after = Snap(f);
            if (before == null || after == null || before.Same(after)) return;
            string label = "Arrange " + (string.IsNullOrEmpty(f.T.Label) ? f.T.Id : f.T.Label);
            History.Record(label, f.T.Key + "#" + (++_gesture), () => Restore(f, before), () => Restore(f, after));
        }

        // ── Panel ───────────────────────────────────────────────────────────

        /* The panel is made of what a mod's menu is made of: a title, filled rows with the name on the left and the value in
           an inset box on the right, switch rows, and a pair of buttons at the foot. It wears the colours and sizes of the mod
           whose overlay is selected (its Facet host's theme), so a Quartz overlay is edited in a panel that reads as Quartz's
           menu; an owner with no host of its own gets the editor's. */
        private Facet.Theme _pt;
        private VisualElement _closestDot;
        private static readonly Facet.Look RowFill = new Facet.Look { Bg = Facet.Role.Row };
        private static readonly Facet.Look RowButton = new Facet.Look
            { Bg = Facet.Role.Row, Text = Facet.Role.Text, HoverBg = Facet.Role.RowHover, PressedBg = Facet.Role.Off, FocusBorder = Facet.Role.Focus };
        // A number is text at the row's end, not a box: lighter under the pointer, on a fill that says it takes typing.
        private static readonly Facet.Look ValueText = new Facet.Look
            { Text = Facet.Role.Text, HoverText = Facet.Role.Accent, HoverBg = Facet.Role.RowHover, FocusBorder = Facet.Role.Focus };
        private const float PanelWidth = 300f, Cell = 16f, Dot = 18f;

        partial void BuildInspector()
        {
            _inspector = new VisualElement { name = "layout-inspector", pickingMode = PickingMode.Position };
            _inspector.style.position = Position.Absolute;
            _inspector.style.top = 80f;
            _inspector.style.width = PanelWidth;
            _inspector.style.display = DisplayStyle.None;
            _layer.Add(_inspector);
            // The panel moves by a drag on anything of it that is not a control (its title, its edges, the gaps between
            // rows), and then stays where it was put: it no longer changes sides with the selection.
            int moving = -1;
            Vector2 grab = Vector2.zero;
            _inspector.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                for (var x = e.target as VisualElement; x != null && x != _inspector; x = x.hierarchy.parent)
                    if (x is Button || x is TextField || x.name == "layout-slide") return;
                moving = e.pointerId;
                grab = (Vector2)e.position - _inspector.worldBound.position;
                _inspector.CapturePointer(moving);
                e.StopPropagation();
            });
            _inspector.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != moving) return;
                var at = _layer.WorldToLocal((Vector2)e.position - grab);
                _panelAt = new Vector2(Mathf.Clamp(at.x, 0f, Mathf.Max(0f, _layer.layout.width - _inspector.layout.width)),
                                       Mathf.Clamp(at.y, 0f, Mathf.Max(0f, _layer.layout.height - _inspector.layout.height)));
                PlacePanel(false);
            });
            _inspector.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != moving) return;
                if (_inspector.HasPointerCapture(moving)) _inspector.ReleasePointer(moving);
                moving = -1;
            });
            _inspector.RegisterCallback<PointerCaptureOutEvent>(_ => moving = -1);
            SelectionChangedExtras();
        }

        private Vector2? _panelAt;   // where the user put the panel, in the layer; null: docked beside the selection

        private void PlacePanel(bool right)
        {
            if (_panelAt.HasValue)
            {
                _inspector.style.left = _panelAt.Value.x; _inspector.style.top = _panelAt.Value.y;
                _inspector.style.right = StyleKeyword.Auto;
                return;
            }
            _inspector.style.left = right ? StyleKeyword.Auto : (StyleLength)24f;
            _inspector.style.right = right ? (StyleLength)24f : StyleKeyword.Auto;
        }

        partial void SelectionChangedExtras()
        {
            _cropMode = false;
            if (_inspector == null) return;
            _inspector.Clear();
            _fx = _fy = _fsize = _frot = null;
            _anchorCells = null; _closestBtn = null; _closestDot = null;
            var f = _selected;
            _inspector.style.display = f == null ? DisplayStyle.None : DisplayStyle.Flex;
            var host = f == null ? null : Facet.Host.Named(f.T.Owner);
            _pt = host != null && host.Theme != null ? host.Theme : _th.Twin;
            Facet.Theme.Set(_inspector, _pt);
            var sz = _pt.Sizes;
            var card = Ui.Card(_inspector);
            _inspectorBody = Ui.Box(card);
            if (f != null)
            {
                var title = Ui.Text(string.IsNullOrEmpty(f.T.Label) ? f.T.Id : f.T.Label, _inspectorBody, sz.Title);
                title.style.marginLeft = sz.Line;
                if (!string.IsNullOrEmpty(f.T.Owner)) Ui.Muted(f.T.Owner, _inspectorBody).style.marginLeft = sz.Line;
                _fx = Field("X", v => { var s = Snap(f); if (s != null) f.T.MoveTo(v, s.Cy); }, "X position", () => 0f, () => Screen.width);
                _fx.parent.style.marginTop = 2f * sz.Gap;
                _fy = Field("Y", v => { var s = Snap(f); if (s != null) f.T.MoveTo(s.Cx, v); }, "Y position", () => 0f, () => Screen.height);
                _fsize = Field("Size", v => f.T.SetScale(Mathf.Clamp(v, f.T.MinScale, f.T.MaxScale)), null, () => f.T.MinScale, () => f.T.MaxScale, 0.01f);
                if (f.T.SetRotation != null) _frot = Field("Rotation", v => f.T.SetRotation(LayoutMath.SnapRotation(v)), null, () => 0f, () => 360f);
                if (f.T.SetAnchor != null) BuildAnchorGrid(f);
                BuildCropRows(f);
            }

            // Undo and Redo share the panel's foot, each half of it. They are built with no selection too (hidden with the
            // panel), so whatever reads their names finds them.
            var foot = Ui.Row(card);
            if (f != null) foot.style.marginTop = 2f * sz.Gap;
            Half(Ui.Btn("Undo", () => History.Undo(), foot), "layout-undo", false);
            Half(Ui.Btn("Redo", () => History.Redo(), foot), "layout-redo", true);
        }

        private void Half(Button b, string name, bool second)
        {
            var sz = _pt.Sizes;
            b.name = name;
            b.style.flexGrow = 1f; b.style.flexBasis = 0f;
            b.style.height = sz.RowHeight;
            b.style.fontSize = sz.Body;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.style.marginRight = 0f;
            b.style.marginLeft = second ? sz.Gap : 0f;
        }

        /// One filled row with its name on the left; what it holds is added after the name, at the right.
        private VisualElement PanelRow(string label)
        {
            var sz = _pt.Sizes;
            var row = Ui.Row(_inspectorBody);
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.alignItems = Align.Center;
            row.style.minHeight = sz.RowHeight;
            row.style.marginTop = sz.Gap;
            row.style.paddingLeft = sz.Line + sz.Pad; row.style.paddingRight = sz.Line + sz.Pad;
            Ui.SetRadius(row, sz.Radius);
            Facet.Paint.Look(row, RowFill);
            Ui.Text(label, row, sz.Body).style.flexShrink = 1f;
            return row;
        }

        /// A row that is one button and shows a switch's state: a ring while off, filled in the accent while on (SetDot).
        private Button SwitchRow(string label, string name, Action click, out VisualElement dot)
        {
            var sz = _pt.Sizes;
            var b = Ui.Btn(label, click, _inspectorBody);
            b.name = name;
            b.style.height = sz.RowHeight;   // a button with a child no longer measures its text
            b.style.marginTop = sz.Gap; b.style.marginRight = 0f;
            b.style.paddingLeft = sz.Pad; b.style.paddingRight = sz.Gap;   // its border is the Line a row's name stands in from
            b.style.fontSize = sz.Body;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            Facet.Paint.Look(b, RowButton);
            dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.style.position = Position.Absolute;
            dot.style.right = sz.Pad;   // its right edge under the numbers' above it (the button's border is the Line)
            dot.style.top = (sz.RowHeight - Dot) / 2f - sz.Line;
            dot.style.width = Dot; dot.style.height = Dot;
            Ui.SetRadius(dot, Dot / 2f);
            Ui.SetBorderWidth(dot, 2f);
            b.Add(dot);
            SetDot(dot, false);
            return b;
        }

        private void SetDot(VisualElement dot, bool on)
        {
            if (dot == null) return;
            var c = on ? _pt[Facet.Role.Accent] : _pt[Facet.Role.TextMuted];
            dot.style.backgroundColor = on ? c : Color.clear;
            dot.style.borderLeftColor = dot.style.borderRightColor = dot.style.borderTopColor = dot.style.borderBottomColor = c;
        }

        partial void BuildCropRows(Frame f);   // LayoutEditor.Crop.cs

        /// A number's row. `label` names the field (layout-<label>), `says` is what the row says when that is longer.
        /* A value's row is a slider as a menu's is: the row is the track, filled from its left as far as the value, with the
           number as plain text at the right for typing. A press or a drag anywhere on the row but the number sets the value,
           one undo step a drag. The fill is the theme's slider fill, and runs the row's whole width. */
        private sealed class Slide
        {
            public VisualElement Row, Fill, Grip, Name, Number;
            public Func<float> Min, Max;
            public float Value;
            // The track ends where the number begins: a fill under the number would put the row's ink on the accent.
            public float Span()
            {
                float w = Row.layout.width, x = Number == null ? float.NaN : Number.layout.xMin;
                return float.IsNaN(x) || x <= 0f ? w : x;
            }
            public void Set(float v)
            {
                Value = v;
                float w = Span(), lo = Min(), hi = Max();
                if (float.IsNaN(w) || w <= 0f || hi <= lo) return;
                float end = Mathf.Max(6f, Mathf.Clamp01((v - lo) / (hi - lo)) * w);
                Fill.style.width = end;
                // The end mark gives way while it would stand in the name: a line between two letters reads as one of them.
                var n = Name.layout;
                Grip.style.opacity = end > n.xMin - 4f && end < n.xMax + 6f ? 0f : 1f;
            }
        }

        private TextField Field(string label, Action<float> apply, string says = null, Func<float> min = null, Func<float> max = null, float step = 1f)
        {
            var sz = _pt.Sizes;
            var row = PanelRow(says ?? label);
            Slide slide = null;
            if (min != null && max != null)
            {
                slide = new Slide { Row = row, Name = row[0], Min = min, Max = max };
                row.name = "layout-slide";
                row.style.overflow = Overflow.Hidden;
                row[0].pickingMode = PickingMode.Ignore;   // the name: a press on it is a press on the track
                slide.Fill = new VisualElement { pickingMode = PickingMode.Ignore };
                slide.Fill.style.position = Position.Absolute;
                slide.Fill.style.left = 0f; slide.Fill.style.top = 0f; slide.Fill.style.bottom = 0f;
                var fill = _pt.Looks.Fill != null && _pt.Looks.Fill.Bg.HasValue ? _pt.Looks.Fill.Bg.Value : Facet.Role.Accent;
                slide.Fill.style.backgroundColor = _pt[fill];
                Ui.SetRadius(slide.Fill, sz.Radius);
                var grip = new VisualElement { pickingMode = PickingMode.Ignore };
                grip.style.position = Position.Absolute;
                grip.style.right = 3f; grip.style.width = 2f;
                grip.style.top = Length.Percent(28f); grip.style.bottom = Length.Percent(28f);
                grip.style.backgroundColor = _pt[fill == Facet.Role.Accent ? Facet.Role.AccentText : Facet.Role.Accent];
                Ui.SetRadius(grip, 1f);
                slide.Fill.Add(grip);
                slide.Grip = grip;
                // The name is drawn twice: in the row's ink under the fill, and in the fill's ink inside it, cut off where the
                // fill ends. An accent fill takes the accent's ink (dark on Topaz's amber), which the row's dark ground cannot.
                slide.Fill.style.overflow = Overflow.Hidden;
                var over = Ui.Text(says ?? label, slide.Fill, sz.Body, _pt[fill == Facet.Role.Accent ? Facet.Role.AccentText : Facet.Role.Text]);
                over.pickingMode = PickingMode.Ignore;
                over.style.position = Position.Absolute;
                over.style.left = sz.Line + sz.Pad; over.style.top = 0f; over.style.bottom = 0f;
                over.style.unityTextAlign = TextAnchor.MiddleLeft;
                over.style.whiteSpace = WhiteSpace.NoWrap;
                row.Insert(1, slide.Fill);   // over the name, under the number
                row.RegisterCallback<GeometryChangedEvent>(_ => slide.Set(slide.Value));

                bool held = false;
                Action<Vector2> to = at =>
                {
                    var f = _selected;
                    float w = slide.Span(), lo = min(), hi = max();
                    if (f == null || float.IsNaN(w) || w <= 0f || hi <= lo) return;
                    float v = lo + Mathf.Clamp01(row.WorldToLocal(at).x / w) * (hi - lo);
                    v = Mathf.Clamp(Mathf.Round(v / step) * step, lo, hi);
                    Guard(f, () => { apply(v); return true; }, false);
                };
                row.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button != 0 || e.target != row || _selected == null) return;
                    held = true;
                    row.CapturePointer(e.pointerId);
                    BeginGesture(_selected);
                    to(e.position);
                    e.StopPropagation();
                });
                row.RegisterCallback<PointerMoveEvent>(e => { if (held) to(e.position); });
                Action<int> up = id =>
                {
                    if (!held) return;
                    held = false;
                    if (row.HasPointerCapture(id)) row.ReleasePointer(id);
                    if (_selected != null) EndGesture(_selected);
                };
                row.RegisterCallback<PointerUpEvent>(e => up(e.pointerId));
                row.RegisterCallback<PointerCaptureOutEvent>(_ => { if (held) { held = false; if (_selected != null) EndGesture(_selected); } });
            }
            var tf = new TextField { name = "layout-" + label.ToLowerInvariant().Replace(' ', '-').Replace("%", "pct"), userData = slide };
            tf.style.width = sz.NumberWidth;
            tf.style.height = sz.RowHeight - 2f * sz.Gap;
            tf.style.flexShrink = 0f;
            tf.style.marginLeft = sz.Gap; tf.style.marginRight = 0f; tf.style.marginTop = 0f; tf.style.marginBottom = 0f;
            tf.style.fontSize = sz.Body;
            Skin.When<TextField>(tf, t =>
            {
                Skin.Field(t);
                var input = t.Q(className: "unity-base-text-field__input") ?? t.Q("unity-text-input");
                if (input == null) return;
                Facet.Paint.Look(input, ValueText);
                input.style.paddingRight = 0f;
                foreach (var part in input.Query<VisualElement>().ToList()) part.style.unityTextAlign = TextAnchor.MiddleRight;
                input.style.unityTextAlign = TextAnchor.MiddleRight;
            });

            // Commit only what was typed: the shown text is rounded, so committing it on every blur
            // would nudge the value and add an undo step for nothing. Escape puts the text back.
            string shown = null;
            bool cancelled = false;
            Action commit = () =>
            {
                var f = _selected;
                float v;
                if (f == null || tf.value == shown || !float.TryParse(tf.value, NumberStyles.Float, Inv, out v)) return;
                shown = tf.value;
                BeginGesture(f);
                Guard(f, () => { apply(v); return true; }, false);
                EndGesture(f);
            };
            tf.RegisterCallback<FocusInEvent>(_ => { shown = tf.value; cancelled = false; });
            // Ui.HandleEscape blurs the field itself, possibly before the Escape key event reaches
            // it, so a blur while Escape is down is a cancel too.
            tf.RegisterCallback<BlurEvent>(_ =>
            {
                if (!cancelled && !InputGate.Exempt(() => KeyHeld(KeyCode.Escape))) commit();
                else if (shown != null) tf.SetValueWithoutNotify(shown);
                cancelled = false;
            });
            tf.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) commit();
                else if (e.keyCode == KeyCode.Escape) { cancelled = true; if (shown != null) tf.SetValueWithoutNotify(shown); }
            });
            row.Add(tf);
            if (slide != null) slide.Number = tf;
            return tf;
        }

        private void BuildAnchorGrid(Frame f)
        {
            var sz = _pt.Sizes;
            var row = PanelRow("Anchor");
            row.style.paddingTop = sz.Gap; row.style.paddingBottom = sz.Gap;
            // Three explicit rows: a wrapping row of 9 cells relied on the cells' exact outer width
            // (the button skin's border made it 2 columns).
            var grid = new VisualElement();
            grid.style.flexShrink = 0f;
            grid.style.marginRight = -2f;   // the last column's own margin: its cells end where the numbers do
            row.Add(grid);
            VisualElement line = null;
            _anchorCells = new VisualElement[9];
            for (int i = 0; i < 9; i++)
            {
                int a = i;
                var cell = new Button(() =>
                {
                    BeginGesture(f);
                    Guard(f, () => { f.T.SetAnchorClosest?.Invoke(false); f.T.SetAnchor(a); return true; }, false);
                    EndGesture(f);
                }) { name = "layout-anchor-" + i, text = "" };
                cell.style.width = Cell; cell.style.height = Cell;
                cell.style.marginLeft = 2f; cell.style.marginRight = 2f; cell.style.marginTop = 2f; cell.style.marginBottom = 2f;
                Ui.SetBorderWidth(cell, 0f);
                Ui.SetRadius(cell, 3f);
                if (i % 3 == 0) { line = new VisualElement(); line.style.flexDirection = FlexDirection.Row; grid.Add(line); }
                line.Add(cell);
                _anchorCells[i] = cell;
            }
            if (f.T.SetAnchorClosest != null)
                _closestBtn = SwitchRow("Nearest anchor", "layout-closest", () =>
                {
                    BeginGesture(f);
                    Guard(f, () => { f.T.SetAnchorClosest(!f.T.GetAnchorClosest()); return true; }, false);
                    EndGesture(f);
                }, out _closestDot);
        }

        partial void TickCropRows();   // LayoutEditor.Crop.cs

        partial void TickInspector(float k)
        {
            var f = _selected;
            if (_inspector != null && _visible) TickUndoKeys();
            if (_inspector == null || f == null || f.Broken || f.B == null)
            {
                if (_inspector != null) _inspector.style.display = DisplayStyle.None;
                return;
            }
            _inspector.style.display = DisplayStyle.Flex;
            // Docked on the side away from the selected box.
            PlacePanel(f.B[0] < Screen.width / 2f);

            Show(_fx, f.B[0]); Show(_fy, f.B[1]);
            Show(_fsize, Guard(f, () => f.T.GetScale(), 1f));
            if (_frot != null) Show(_frot, Guard(f, () => f.T.GetRotation(), 0f));
            if (_anchorCells != null)
            {
                int a = Guard(f, () => f.T.GetAnchor(), 4);
                bool closest = _closestBtn != null && Guard(f, () => f.T.GetAnchorClosest(), false);
                // With Closest on the overlay picks its own corner, so no cell is the chosen one.
                for (int i = 0; i < 9; i++) _anchorCells[i].style.backgroundColor = i == a && !closest ? _pt[Facet.Role.Accent] : _pt[Facet.Role.RowHover];
            }
            if (_closestBtn != null) SetDot(_closestDot, Guard(f, () => f.T.GetAnchorClosest(), false));
            TickCropRows();
        }

        // Live values, except in the field being typed into.
        private static void Show(TextField tf, float v)
        {
            if (tf == null) return;
            (tf.userData as Slide)?.Set(v);
            if (tf.focusController?.focusedElement == tf) return;
            tf.SetValueWithoutNotify(v.ToString(Math.Abs(v) >= 100f ? "0" : "0.##", Inv));
        }

        // Cmd/Ctrl+Z undoes, with Shift redoes, while the editor is open.
        // The key reads go through these so LayoutProbe's autotest can drive and observe them.
        internal static Func<KeyCode, bool> KeyHeld = Input.GetKey;
        internal static Func<KeyCode, bool> KeyPressed = Input.GetKeyDown;

        // Exempt: the editor's own surface raises the input gate, which would otherwise read
        // every key as up and leave Ctrl+Z dead.
        private void TickUndoKeys()
        {
            bool mod = false, z = false, shift = false;
            InputGate.Exempt(() =>
            {
                mod = KeyHeld(KeyCode.LeftCommand) || KeyHeld(KeyCode.RightCommand)
                      || KeyHeld(KeyCode.LeftControl) || KeyHeld(KeyCode.RightControl);
                z = mod && KeyPressed(KeyCode.Z);
                shift = z && (KeyHeld(KeyCode.LeftShift) || KeyHeld(KeyCode.RightShift));
            });
            if (!z) return;
            if (shift) History.Redo();
            else History.Undo();
        }
    }
}
