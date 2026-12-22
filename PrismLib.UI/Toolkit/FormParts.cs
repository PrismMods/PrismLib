using System;
using Facet;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* A small form's parts (the suite menu's Report popup is built from them): a title and note, labels over
       full-width fields, a red * after a required field's label, a multi-line box that scrolls, and a footer row of
       status and buttons. Text is shown as given: the caller translates it. */
    public static class FormParts
    {
        /// Pads c, sets its width, and adds a bold title and a wrapped, muted note under it (none when about is null).
        public static void Frame(VisualElement c, string title, string about, float width)
        {
            var sz = Facet.Theme.For(c).Sizes;
            Facet.Ui.SetPadding(c, sz.Pad);
            c.style.width = width;
            var t = Facet.Ui.Text(c, title, sz.Body, Role.Text, true);
            t.style.unityFontStyleAndWeight = FontStyle.Bold;
            if (about == null) return;
            var a = Facet.Ui.Text(c, about, sz.Small, Role.TextMuted, true);
            a.style.whiteSpace = WhiteSpace.Normal;
            a.style.marginBottom = sz.Gap;
        }

        /// A field's label, with a red * after it when required. The * is its own label: a Label that gains a child loses its text measure.
        public static VisualElement Label(VisualElement c, string text, bool required)
        {
            var sz = Facet.Theme.For(c).Sizes;
            var row = Facet.Ui.Row(c);
            row.style.alignItems = Align.FlexStart;
            row.style.marginBottom = 4f;
            var l = Facet.Ui.Text(row, text, sz.Body, Role.Text, true);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.flexShrink = 1f;
            if (required)
            {
                var star = Facet.Ui.Text(row, "*", sz.Body, Role.Danger, true);
                star.name = "required";
                star.style.marginLeft = 2f;
            }
            return row;
        }

        /// A label over a full-width one-line field. A settings row's label column cut these labels short.
        public static TextField Field(VisualElement c, string label, bool required, int max, Action<string> live)
        {
            Label(c, label, required);
            return Box(c, new TextField { maxLength = max }, live);
        }

        /* A label over a full-width box of the given height that wraps, and scrolls with the wheel and trackpad once
           the text is taller than it, with a bar while it is (Auto). A multiline TextField keeps its text in a
           ScrollView of its own that only the theme lays out; Box does it here, and Unity's own caret tracking then
           keeps the caret in view. */
        public static TextField TextArea(VisualElement c, string label, bool required, int max, float height, Action<string> live)
        {
            Label(c, label, required);
            var f = new TextField { maxLength = max, multiline = true };
            // Not the verticalScrollerVisibility setter: Unity 2022 (ADOFAI 2.6 to 2.9.8) has only this.
#pragma warning disable 618
            f.SetVerticalScrollerVisibility(ScrollerVisibility.Auto);
#pragma warning restore 618
            f.style.height = height;
            f.style.whiteSpace = WhiteSpace.Normal;   // Normal (or PreWrap) is what makes the inner view scroll vertically
            return Box(c, f, live);
        }

        /// A row for the form's buttons, with a wrapped status line taking the space before them.
        public static VisualElement Footer(VisualElement c, out Label status)
        {
            var sz = Facet.Theme.For(c).Sizes;
            var row = Facet.Ui.Row(c);
            row.style.marginTop = sz.Gap;
            status = Facet.Ui.Text(row, "", sz.Small, Role.TextMuted, true);
            status.style.flexGrow = 1f;
            status.style.flexShrink = 1f;
            status.style.whiteSpace = WhiteSpace.Normal;
            return row;
        }

        private static TextField Box(VisualElement c, TextField f, Action<string> live)
        {
            var sz = Facet.Theme.For(c).Sizes;
            f.style.fontSize = sz.Small;
            f.style.marginBottom = sz.Gap;
            Skin.When<TextField>(f, x =>
            {
                Skin.Field(x);
                if (!x.multiline) return;
                var input = x.Q(className: "unity-base-text-field__input");
                if (input == null) return;
                input.style.flexGrow = 1f;   // the box's height, not one line's
                input.style.unityTextAlign = TextAnchor.UpperLeft;
                var sv = input.Q<ScrollView>();
                if (sv == null) return;
                // The view and its viewport take the input's height (flexGrow, minHeight 0).
                sv.style.flexGrow = 1f;
                sv.style.flexShrink = 1f;
                sv.style.minHeight = 0f;
                var vp = sv.contentViewport;
                vp.style.flexGrow = 1f;
                if (vp.parent != null && vp.parent != sv) vp.parent.style.flexGrow = 1f;
                /* In flow, the text was measured against the viewport's height and cut to it (content = view = 87 px
                   at six lines, 2026-12-14), so there was never anything to scroll. Absolute, pinned left, right and
                   top only, the content is as tall as its text. */
                var cc = sv.contentContainer;
                cc.style.position = Position.Absolute;
                cc.style.left = 0f;
                cc.style.right = 0f;
                cc.style.top = 0f;
                Skin.Scroll(sv);
            });
            Cursors.Set(f, Cursors.Kind.Text);
            if (live != null) f.RegisterValueChangedCallback(e => live(e.newValue));
            c.Add(f);
            return f;
        }
    }
}
