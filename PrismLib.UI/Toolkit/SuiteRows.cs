using Facet;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* A suite page's rows as Quartz's menu draws them: every setting is a filled, rounded block with a gap under it, a
       slider is the whole block (its fill runs behind the name, its number is plain text at the end), and a card's
       title stands close over its blocks with no rule. The pages still build Facet's cards of flat rows; this redraws them once they exist, as Quartz's own ClassicRows does over the same shell.

       An adapter asks for it with SuiteAdapter.BlockRows; a card on a surface of its own calls Dress itself. */
    public static class SuiteRows
    {
        private const string Done = "suite-block", HeadDone = "suite-block-head", Picker = "facet-picker";
        private const float RowGap = 8f;
        private const int Deep = 16;

        private static readonly Look Block = new Look { Bg = Role.Row, HoverBg = Role.RowHover };
        private static readonly Look Bare = new Look();
        // A number is text at the block's end, not a box: lighter under the pointer, on a fill that says it takes typing.
        private static readonly Look Value = new Look { Text = Role.Text, HoverText = Role.Accent, HoverBg = Role.RowHover, FocusBorder = Role.Focus };

        /// Dresses the rows under root that are not dressed yet. Cheap to call every frame: a dressed row is not entered.
        public static void Dress(VisualElement root)
        {
            if (root == null || root.panel == null) return;
            Walk(root, Facet.Theme.For(root).Sizes, 0);
        }

        /// The same, with the bars' fill, name and grip in `bars`' accent in place of the page's: a theme whose accent is
        /// sunk toward the grey (Sapphire's tiles) keeps a page of bars from glaring.
        public static void Dress(VisualElement root, Facet.Theme bars)
        {
            _bars = bars;
            try { Dress(root); } finally { _bars = null; }
        }

        private static Facet.Theme _bars;

        /// DressRow with the bar in `bars`' accent.
        public static void DressRow(VisualElement row, Facet.Theme bars)
        {
            _bars = bars;
            try { DressRow(row); } finally { _bars = null; }
        }

        /// Dresses one row that stands outside a card (a panel of a mod's own): a block, and a bar if it holds a slider.
        public static void DressRow(VisualElement row)
        {
            if (row == null || row.panel == null || row.ClassListContains(Done)) return;
            Row(row, Facet.Theme.For(row).Sizes);
        }

        private static void Walk(VisualElement e, Sizes sz, int depth)
        {
            if (IsRow(e, sz))
            {
                if (IsHead(e, sz)) { if (!e.ClassListContains(HeadDone)) Head(e, sz); }
                else if (!e.ClassListContains(Done)) Row(e, sz);
                return;
            }
            // A row's help line stands under its block: the block's gap moves to under the line.
            if (e is Label)
            {
                var p = e.parent;
                int i = p == null ? 0 : p.IndexOf(e);
                if (i > 0 && p[i - 1].ClassListContains(Done)) { e.style.marginTop = -RowGap / 2f; e.style.marginBottom = RowGap; }
                return;
            }
            if (depth >= Deep || e is TextElement || e is TextField) return;
            for (int i = 0; i < e.childCount; i++) Walk(e[i], sz, depth + 1);
        }

        // A card's row: Facet gives it the row height, the card's padding at both sides and no margin under it.
        private static bool IsRow(VisualElement e, Sizes sz)
        {
            var s = e.style;
            bool pads = s.paddingLeft.keyword == StyleKeyword.Undefined && s.paddingLeft.value.value == sz.Pad
                && s.paddingRight.keyword == StyleKeyword.Undefined && s.paddingRight.value.value == sz.Pad;
            if (!pads) return false;
            if (s.minHeight.keyword == StyleKeyword.Undefined && s.minHeight.value.value == sz.RowHeight)
                return s.flexDirection.value == FlexDirection.Row;
            // A colour or gradient row has no height of its own: it is as tall as its picker, open or shut.
            return e.childCount > 0 && (e[0].name == Picker || !string.IsNullOrEmpty(e.name) && e[0].name == e.name + "-input");
        }

        // A card's title strip: its first child, with the card's rule under it.
        private static bool IsHead(VisualElement e, Sizes sz)
        {
            var p = e.parent;
            return p != null && p.childCount >= 2 && p[0] == e && p[1].childCount == 0
                && p[1].style.height.keyword == StyleKeyword.Undefined && p[1].style.height.value.value == sz.Line;
        }

        /* A title belongs to the blocks under it: one row gap over them and no rule between, as Quartz's titles stand. */
        private static void Head(VisualElement head, Sizes sz)
        {
            head.AddToClassList(HeadDone);
            head.style.minHeight = StyleKeyword.Auto;
            head.parent[1].style.display = DisplayStyle.None;
            // A grid of tiles brings its own gap over it.
            var body = head.parent.childCount > 2 ? head.parent[2] : null;
            var first = body != null && body.childCount > 0 ? body[0] : null;
            bool spaced = first != null && (first.style.marginTop.value.value > 0f || first.style.paddingTop.value.value > 0f);
            head.style.paddingBottom = spaced ? 0f : RowGap;
        }

        private static void Row(VisualElement row, Sizes sz)
        {
            row.AddToClassList(Done);
            Paint.Look(row, Block);
            Facet.Ui.SetRadius(row, sz.Radius);
            row.style.borderTopWidth = 0f;
            row.style.marginBottom = RowGap;
            // A gradient's strip and buttons stand clear of their block's edges.
            if (row.childCount > 0 && row[0].name == Picker) row.style.paddingTop = row.style.paddingBottom = sz.Gap;

            VisualElement cell = null, slider = null;
            Label label = null;
            TextField number = null;
            for (int i = 0; i < row.childCount; i++)
            {
                var c = row[i];
                if (c.name == "control") cell = c;
                else if (label == null && c is Label && c.name != "arrow") label = (Label)c;
            }
            if (cell == null) return;
            for (int i = 0; i < cell.childCount; i++)
            {
                var k = cell[i];
                if (k is Slider || k is SliderInt) slider = k;
                else if (k is TextField) number = (TextField)k;
            }
            if (slider != null && label != null) Bar(row, cell, label, slider, number, sz);
        }

        /* Quartz's slider: the whole block is the control. The slider is laid over the block, its track bare and its fill
           the block's height, with a mark at the fill's end; the thumb is gone. The name is drawn twice, in the row's ink
           under the fill and in the fill's ink inside it (cut off where the fill ends), because an accent fill takes the
           accent's ink (dark on Topaz's amber) and the row's dark ground cannot. */
        private static void Bar(VisualElement row, VisualElement cell, Label label, VisualElement slider, TextField number, Sizes sz)
        {
            row.style.overflow = Overflow.Hidden;
            slider.RemoveFromHierarchy();
            row.Insert(row.IndexOf(label) + 1, slider);   // over the name, under the number
            var s = slider.style;
            s.position = Position.Absolute;
            s.left = 0f; s.top = 0f; s.right = 0f; s.bottom = 0f;
            s.width = StyleKeyword.Auto;
            s.maxWidth = StyleKeyword.None;
            s.minWidth = 0f;
            s.flexDirection = FlexDirection.Row;
            Facet.Ui.SetBorderWidth(slider, 0f);
            Facet.Ui.SetPadding(slider, 0f);
            Facet.Ui.SetMargin(slider, 0f);
            var input = slider.Q(className: "unity-base-field__input");
            if (input != null) { input.style.flexGrow = 1f; Facet.Ui.SetMargin(input, 0f); }
            var drag = slider.Q(className: "unity-base-slider__drag-container");
            if (drag != null) { drag.style.flexGrow = 1f; drag.style.height = StyleKeyword.Auto; }
            var track = slider.Q(className: "unity-base-slider__tracker");
            if (track != null)
            {
                Paint.Look(track, Bare);
                track.style.top = 0f; track.style.bottom = 0f;
                track.style.height = StyleKeyword.Auto;
                track.style.marginTop = 0f;
                Facet.Ui.SetRadius(track, 0f);
                if (track.childCount > 0) Fill(track[track.childCount - 1], label, sz);
            }
            var thumb = slider.Q(className: "unity-base-slider__dragger");
            if (thumb != null) { thumb.style.width = 0f; thumb.style.opacity = 0f; }
            var edge = slider.Q(className: "unity-base-slider__dragger-border");
            if (edge != null) edge.style.display = DisplayStyle.None;
            if (number != null) Flat(number, sz);
            // The bar ends where the number (and whatever stands beside it) begins: a fill under the number would put
            // the row's ink on the accent.
            System.Action fit = () =>
            {
                float w = row.layout.width, x = cell.layout.xMin;
                if (float.IsNaN(w) || float.IsNaN(x) || x <= 0f) return;
                slider.style.right = Mathf.Max(0f, w - x);
            };
            Events.On<GeometryChangedEvent>(row, _ => fit());
            Events.On<GeometryChangedEvent>(cell, _ => fit());
        }

        private static void Fill(VisualElement fill, Label label, Sizes sz)
        {
            Facet.Ui.SetRadius(fill, sz.Radius);
            fill.style.overflow = Overflow.Hidden;
            if (_bars != null) Facet.Theme.Set(fill, _bars);
            // At its least the bar still shows an end to take hold of: with no fill it reads as a line of text.
            fill.style.minWidth = 6f;
            var grip = new VisualElement { name = "grip", pickingMode = PickingMode.Ignore };
            grip.style.position = Position.Absolute;
            grip.style.right = 3f; grip.style.width = 2f;
            grip.style.top = Length.Percent(28f); grip.style.bottom = Length.Percent(28f);
            Facet.Ui.SetRadius(grip, 1f);
            Paint.Bg(grip, Role.AccentText);
            fill.Add(grip);

            var over = Facet.Ui.Text(fill, label.text, sz.Body, Role.AccentText, own: true);
            over.name = "name";
            over.pickingMode = PickingMode.Ignore;
            over.style.position = Position.Absolute;
            over.style.unityTextAlign = TextAnchor.MiddleLeft;
            over.style.whiteSpace = WhiteSpace.NoWrap;
            // Where the row's own name is, and saying what it says: the name moves with a changed dot and changes with the language.
            System.Action place = () =>
            {
                var at = label.layout;
                if (float.IsNaN(at.width)) return;
                over.style.left = at.xMin; over.style.top = at.yMin; over.style.height = at.height;
                if (over.text != label.text) over.text = label.text;
                // The end mark gives way while it would stand in the name: a line between two letters reads as one of them.
                float end = fill.layout.width;
                float wide = label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
                grip.style.opacity = end > at.xMin - 4f && end < at.xMin + wide + 6f ? 0f : 1f;
            };
            Events.On<GeometryChangedEvent>(label, _ => place());
            Events.On<GeometryChangedEvent>(fill, _ => place());
            if (_bars != null) Paint.Apply(fill);   // Facet drew the fill in the page's accent before it had this theme
        }

        private static void Flat(TextField field, Sizes sz)
        {
            var input = field.Q(className: "unity-base-text-field__input") ?? field.Q("unity-text-input");
            if (input == null) return;
            Paint.Look(input, Value);
            input.style.unityTextAlign = TextAnchor.MiddleRight;
            input.style.paddingRight = 0f;
            field.style.fontSize = sz.Body;
        }
    }
}
