using System;
using System.Reflection;
using Facet;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* Celestine's window over the one Facet builds: its header (drawn undo and redo arrows, a Close button in words),
       margins, sidebar divider, resize lines and section headings. Parts that are missing are left as they are. */
    internal static class SuiteChrome
    {
        private const float ControlHeight = 31f, DividerInset = 14f, RailGap = 7f, PagePad = 8f;

        private static readonly Look Quiet = new Look { Text = Role.TextMuted, HoverText = Role.Text, HoverBg = Role.RowHover,
            PressedBg = Role.Line, FocusBorder = Role.Focus, DisabledOpacity = 0.3f };

        internal static void Dress(Facet.Window w)
        {
            if (w == null) return;
            try
            {
                foreach (var b in w.TitleBarRight.Query<Button>().ToList())
                {
                    if (b.text == "\u21B6") Arrow(b, false);
                    else if (b.text == "\u21B7") Arrow(b, true);
                    else if (b.text == "\u2715") Close(b);
                }
                var name = w.TitleBarLeft.Q<Label>();
                if (name != null) name.style.fontSize = Facet.Theme.For(w.Root).Sizes.Title;
                var bar = w.TitleBarRight.parent;
                bar.style.paddingLeft = 18f;
                bar.style.paddingRight = 12f;
                bar.style.paddingTop = 6f;
                Facet.Ui.SetRadius(w.Root, 6f);
                w.Body.style.paddingLeft = 10f;
                w.Body.style.paddingTop = 6f;
                w.Footer.style.paddingLeft = 18f;
                w.Footer.style.paddingBottom = 8f;
                w.Search.style.height = ControlHeight;
                // The field's own box keeps its text's height, at the top, unless told to fill the field.
                var input = w.Search.Q(className: "unity-base-text-field__input");
                if (input != null) { input.style.flexGrow = 1f; input.style.justifyContent = Justify.Center; }
                Grip(w.Root);
                if (w.Body.Q<ScrollView>() != null) Railed(w);
                else
                {
                    // No sidebar to stand over: the name starts where the page's text does, and the search follows it.
                    bar.style.paddingLeft = 23f;
                    w.SetContentInset(0f);
                }
            }
            catch (Exception e) { Ui.Log("Suite: window look: " + e.Message); }
        }

        /// A window opened for the first time takes its mod's size at the suite's scale, centred.
        internal static void Place(Facet.Window w, Vector2 size)
        {
            var screen = w.Root.parent;
            if (w.HasStoredGeometry || screen == null) return;
            // The panel has no size until it is first shown.
            EventCallback<GeometryChangedEvent> once = null;
            once = e =>
            {
                float pw = e.newRect.width, ph = e.newRect.height;
                if (!(pw > 0f && ph > 0f)) return;
                screen.UnregisterCallback(once);
                float width = Mathf.Min(size.x * Suite.FullSize, pw * 0.92f), height = Mathf.Min(size.y * Suite.FullSize, ph * 0.92f);
                w.Rect = new Rect((pw - width) / 2f, (ph - height) / 2f, width, height);
            };
            screen.RegisterCallback(once);
        }

        private static void Arrow(Button b, bool redo)
        {
            b.name = redo ? "redo" : "undo";
            b.text = "";
            Paint.Look(b, Quiet);
            b.style.width = ControlHeight;
            b.style.height = ControlHeight;
            b.style.marginLeft = redo ? 0f : 10f;
            b.style.marginRight = redo ? 10f : 2f;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.style.width = 17f;
            icon.style.height = 17f;
            icon.generateVisualContent += c => Draw(c, b.resolvedStyle.color, redo);
            b.Add(icon);
            // The stroke takes the button's text colour, which only a hover changes.
            Events.On<MouseEnterEvent>(b, _ => icon.MarkDirtyRepaint());
            Events.On<MouseLeaveEvent>(b, _ => icon.MarkDirtyRepaint());
        }

        // An arrow head on a line that turns back under itself, on a 24-unit grid; redo is its mirror.
        private static void Draw(MeshGenerationContext c, Color color, bool redo)
        {
            var r = c.visualElement.contentRect;
            float u = r.width / 24f;
            Vector2 P(float x, float y) => new Vector2((redo ? 24f - x : x) * u, y * u);
            var p = c.painter2D;
            p.strokeColor = color;
            p.lineWidth = 2.1f * u;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(P(9f, 14f)); p.LineTo(P(4f, 9f)); p.LineTo(P(9f, 4f));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(P(4f, 9f)); p.LineTo(P(14.5f, 9f));
            p.BezierCurveTo(P(17.5f, 9f), P(20f, 11.5f), P(20f, 14.5f));
            p.BezierCurveTo(P(20f, 17.5f), P(17.5f, 20f), P(14.5f, 20f));
            p.LineTo(P(11f, 20f));
            p.Stroke();
        }

        private static void Close(Button b)
        {
            b.name = "close";
            Facet.Words.Label(b, "Close");
            Plain(b);
        }

        /// A title-bar button with words, as Close is.
        internal static void Plain(Button b)
        {
            Paint.Look(b, Facet.Theme.For(b).Looks.Button);
            b.style.width = StyleKeyword.Auto;
            b.style.height = ControlHeight;
            // A button's own padding above its text pushes the text low at this fixed height.
            b.style.paddingTop = 0f;
            b.style.paddingBottom = 0f;
            b.style.paddingLeft = 14f;
            b.style.paddingRight = 14f;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.style.fontSize = Facet.Theme.For(b).Sizes.Body;
        }

        // Three short diagonals in the corner, over the grip that takes the drag.
        private static void Grip(VisualElement root)
        {
            var grip = root[root.childCount - 1];
            if (grip.style.position.value != Position.Absolute || grip.childCount == 0) return;
            for (int i = 0; i < grip.childCount; i++) grip[i].style.display = DisplayStyle.None;
            grip.generateVisualContent += c =>
            {
                var r = grip.contentRect;
                var p = c.painter2D;
                p.strokeColor = Facet.Theme.For(grip)[Role.TextMuted];
                p.lineWidth = 1f;
                p.BeginPath();
                for (float d = 4f; d <= 12f; d += 4f)
                {
                    p.MoveTo(new Vector2(r.width - 3f - d, r.height - 3f));
                    p.LineTo(new Vector2(r.width - 3f, r.height - 3f - d));
                }
                p.Stroke();
            };
        }

        /// A window with a sidebar: its line stops short of the window's edges, the page starts a little past it, and the
        /// search box over the page starts at the line.
        internal static void Railed(Facet.Window w)
        {
            w.TitleBarRight.parent.style.paddingLeft = 18f;
            w.Search.parent.style.marginLeft = RailGap - PagePad - 4f;   // back over the page's padding and the handle's half
            var rail = w.Body.Q<ScrollView>();
            var split = rail == null ? null : rail.parent;
            if (split == null || split.childCount < 3) return;
            var handle = split[split.IndexOf(rail) + 1];
            if (handle.childCount > 0)
            {
                var line = handle[0];
                line.style.top = DividerInset;
                line.style.bottom = DividerInset;
                line.style.opacity = 0.5f;
                Paint.Look(line, new Look { Bg = Role.Line, HoverBg = Role.Accent });
                // The sidebar stands as far from its line as from the window's edge.
                handle.style.marginLeft = RailGap;
            }
            var pane = split[split.childCount - 1];
            pane.style.paddingLeft = PagePad;
            var page = pane.Q<ScrollView>();
            if (page == null) return;
            Outset(page);
            // A page is laid out after it is built and before it is drawn: the headings change in between.
            Events.On<GeometryChangedEvent>(page.contentContainer, _ => Headings(page.contentContainer));
        }

        /// The scrollbar moves out to the window's edge while the page stays put: on its usual line it crowds the controls
        /// beside it and leaves an empty strip outside.
        internal static void Outset(ScrollView page)
        {
            page.style.marginRight = -10f;
            page.contentContainer.style.paddingRight = 10f;
        }

        // A page opened from a row starts with a back link and its name: both line up with the rows under them.
        private static void SubPage(VisualElement page)
        {
            if (page.childCount < 2 || page[0].childCount != 1) return;
            var back = page[0][0] as Label;
            if (back == null || back.text == null || !back.text.StartsWith("\u2039")) return;
            Suite.AlignHeader(page[0]);
            Suite.AlignHeader(page[1]);
        }

        /* Section headings as their writer spelled them. Facet upper-cases every one and has no setting for it.
           ponytail: reads Facet's private label record; without it the headings stay in capitals. Use a Sizes or Looks
           field once Facet has one. */
        private static readonly Type Key = typeof(Facet.Words).GetNestedType("Key", BindingFlags.NonPublic);
        private static readonly MethodInfo Find = Key == null ? null : typeof(Facet.Words).Assembly.GetType("Facet.Data")
            ?.GetMethod("Find", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.MakeGenericMethod(Key);
        private static readonly FieldInfo Upper = Key?.GetField("Upper"), Text = Key?.GetField("Text"), Own = Key?.GetField("OwnText");

        internal static void Headings(VisualElement page)
        {
            SubPage(page);
            // Facet keeps room for a "›" beside every row of a card where one row has it. A suite row's switch stands before
            // its label there, so every control ends on the page's one right edge instead.
            page.Query<Label>("arrow").ForEach(l => { if (string.IsNullOrEmpty(l.text)) l.style.display = DisplayStyle.None; });
            if (Find == null || Upper == null || Text == null || Own == null) return;
            page.Query<Label>().ForEach(l =>
            {
                object k = Find.Invoke(null, new object[] { l });
                if (k == null || !(bool)Upper.GetValue(k)) return;
                Upper.SetValue(k, false);
                Facet.Words.Label(l, (string)Text.GetValue(k), (bool)Own.GetValue(k));
                l.style.unityFontStyleAndWeight = FontStyle.Bold;
                // Its row, then its section: more air above a heading than under it.
                var section = l.parent == null ? null : l.parent.parent;
                if (section != null && section.parent != null && section.parent.IndexOf(section) > 1) section.style.marginTop = 12f;
            });
        }
    }
}
