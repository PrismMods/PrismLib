using System.IO;
using UnityEngine;
using Facet;

namespace PrismLib.UI.Toolkit
{
    /* The Prism suite's look: Celestine's menu (its MenuStyles.cs), one quiet dark grey where tonal fills
       and space part things instead of lines. Controls are a step lighter than the window, fields a step
       darker, hover a step lighter again; 3px corners, pill switches, the accent only on state. Every
       theme PrismLib.UI makes wears it, and a Facet-native host (Quartz) dresses its own theme with Wear.
       Each mod keeps its accent. */
    public static class Suite
    {
        // Celestine's names: Bg, Inset, RowHover, Raised, RaisedHover, Line, Text, Dim, Bad.
        internal static readonly Color Window = Grey(0x1C), Inset = Grey(0x16), Group = Grey(0x23), Raised = Grey(0x2A), RaisedHover = Grey(0x32),
            Line = Grey(0x38), CardEdge = Grey(0x3A), Text = Grey(0xE6), Muted = Grey(0x9A), Danger = new Color32(0xEF, 0x6A, 0x50, 0xFF);

        /// The window scale that draws text and controls at Celestine's own 100%. A mod's size setting multiplies it.
        public static readonly float FullSize = 1.25f;

        private static Color Grey(byte v) => new Color32(v, v, v, 0xFF);

        /// Every neutral role, Sizes and Looks to the suite's, in place; Accent, Focus and AccentText
        /// stay the caller's. Facet's shared Dark refuses writes, so it comes back as it was.
        public static Facet.Theme Wear(Facet.Theme t)
        {
            if (t == null || ReferenceEquals(t, Facet.Theme.Dark)) return t;
            // The title bar and the rail sit on the window's own grey (Looks.Chrome draws in Panel), so
            // TitleBar is free to be the inset step text fields are filled with.
            t[Role.Panel] = Window; t[Role.TitleBar] = Inset; t[Role.Rail] = Window;
            t[Role.Row] = Group; t[Role.RowHover] = Raised; t[Role.RowAlt] = RaisedHover;
            t[Role.Line] = Line; t[Role.Off] = Line;
            t[Role.Text] = Text; t[Role.TextMuted] = Muted; t[Role.Danger] = Danger;
            Tint(t);
            Shape(t);
            return t;
        }

        /* What follows the accent: Celestine's chosen-option tint (a little accent in the window's grey) and its lighter
           accent, for a hover and a focus ring. The tint lives in PanelBorder: every border here is drawn in Line. */
        internal static void Tint(Facet.Theme t)
        {
            var accent = t[Role.Accent];
            t[Role.PanelBorder] = Color.Lerp(Window, accent, 0.23f);
            t[Role.Focus] = Color.Lerp(accent, Color.white, 0.14f);
        }

        /// SUIT, Celestine's menu face, from the game's celestine/Fonts, for HostOptions.SansFonts. Null without
        /// it: a host that names files gives up Facet's own list, which the Steam runtime on Linux depends on.
        public static string[][] SansFonts()
        {
            try
            {
                // dataPath is <game>/…_Data, or <game>/….app/Contents/Resources/Data on a Mac.
                for (var d = new DirectoryInfo(Application.dataPath); d != null; d = d.Parent)
                {
                    string dir = Path.Combine(Path.Combine(d.FullName, "celestine"), "Fonts");
                    string regular = Path.Combine(dir, "SUIT-Regular.ttf");
                    if (File.Exists(regular)) return new[] { new[] { regular, Path.Combine(dir, "SUIT-Bold.ttf") } };
                }
            }
            catch (System.Exception e) { Ui.Log("Suite: no SUIT font: " + e.Message); }
            return null;
        }

        // SUIT has no window icons (✕ ▾ ▸ ↶ ↷). Elsewhere the monospace face behind it draws them; Consolas has not got
        // them all, so on Windows its symbol face stands behind both. For a host whose SansFonts is SansFonts().
        internal static void AddSymbols(Host host)
        {
            const string file = @"C:\Windows\Fonts\seguisym.ttf";
            try
            {
                if (host.SansFonts == null || !File.Exists(file)) return;
                var sans = Fonts.Regular(host);
                if (sans == null || sans.fallbackFontAssetTable == null) return;
                if (_symbols == null)
                    _symbols = UnityEngine.TextCore.Text.FontAsset.CreateFontAsset(file, 0, 64, 6,
                        UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 512, 512);
                if (_symbols != null && !sans.fallbackFontAssetTable.Contains(_symbols)) sans.fallbackFontAssetTable.Add(_symbols);
            }
            catch (System.Exception e) { Ui.Log("Suite: no symbol font: " + e.Message); }
        }
        private static UnityEngine.TextCore.Text.FontAsset _symbols;

        /// A copy of `from` for a card that floats over the game (Celestine's notice card): every step
        /// lighter, so its buttons and switches still stand off the lighter card.
        internal static Theme Floating(Theme from)
        {
            var t = new Theme();
            t.Accent = from.Accent;
            var w = t.Twin;
            w[Role.Panel] = RaisedHover; w[Role.Line] = CardEdge;
            w[Role.RowHover] = Grey(0x3E); w[Role.RowAlt] = Grey(0x48); w[Role.Off] = Grey(0x4C);
            return t;
        }

        /// Lines a page header up with the text of the sections under it.
        public static void AlignHeader(UnityEngine.UIElements.VisualElement header)
        {
            if (header == null) return;
            var s = Facet.Theme.For(header).Sizes;
            header.style.paddingLeft = s.Line + s.Pad;
        }

        /// Lines a tab row up with the page by its names, not its pills: the first name starts where the page's text does.
        internal static void AlignTabs(UnityEngine.UIElements.VisualElement row)
        {
            if (row == null) return;
            var s = Facet.Theme.For(row).Sizes;
            row.style.paddingLeft = s.Pad - s.ControlPad;   // a tab's name sits a Line and a ControlPad into it
        }

        /// Puts a mod's accent on its suite theme, with white text on it wherever white reads.
        public static void SetAccent(Facet.Theme t, Color accent)
        {
            t.SetAccent(accent);
            t[Role.AccentText] = InkOn(accent, t[Role.AccentText]);
            Tint(t);
            t.Notify();
        }

        /// White on an accent it reads on, as Celestine's primary button; `dark` (Facet's pick) on a light accent.
        internal static Color InkOn(Color accent, Color dark)
        {
            // WCAG contrast of white on the accent; 3 is the floor for a control's label.
            float l = 0.2126f * accent.linear.r + 0.7152f * accent.linear.g + 0.0722f * accent.linear.b;
            return 1.05f / (l + 0.05f) >= 3f ? Color.white : dark;
        }

        /* Every field of Sizes and Looks, none left to Facet's defaults (Dark's Rule is invisible, its
           cards sit on the window fill). Sizes Tokens names are read here, when a theme is made. */
        internal static void Shape(Facet.Theme t)
        {
            var s = t.Sizes;
            s.Radius = Tokens.Radius;
            s.Line = 1f;
            s.Pad = Tokens.Pad; s.Gap = Tokens.Gap;
            s.ControlPad = 7f; s.FieldPad = 4f;
            s.RowHeight = 38f; s.ListRowHeight = Tokens.RowHeight; s.NavRowHeight = 34f; s.TitleBarHeight = 49f; s.ItemHeight = 38f;
            s.Title = Tokens.FontSizeTitle; s.Body = Tokens.FontSize; s.Small = Tokens.FontSizeSmall; s.Caps = 12f; s.CapsSpacing = 0f;
            s.SwitchWidth = 24f; s.SwitchHeight = 14f;
            // Pill switches (the user's pick): a fully round track and knob. The knob is SwitchHeight - 4 across.
            s.SwitchRadius = s.SwitchHeight / 2f; s.KnobRadius = (s.SwitchHeight - 4f) / 2f;
            s.Track = 4f; s.ThumbWidth = 6f; s.ThumbHeight = 16f;
            // 64 fits a four-digit value with its unit ("1000 px/s") inside the box's border and padding.
            s.SliderWidth = 160f; s.NumberWidth = 64f; s.DropdownWidth = 140f;
            s.Indicator = 2f; s.Icon = 16f;
            // Text that wraps stands off its row's top and bottom.
            s.RowPadY = 6f;
            // A page stands a Pad further under its tab row than Facet's Gap, so it reads apart from the tabs.
            s.TabGap = s.Gap + s.Pad;
            // The editor parts at Facet's own sizes: the canvas's handles, edges, hit area and outline, dialogs, cards.
            s.CanvasHandle = 10f; s.CanvasEdgeLong = 18f; s.CanvasEdgeShort = 8f; s.CanvasHit = 18f; s.CanvasOutline = 3f;
            s.DialogMinWidth = 280f; s.DialogMaxWidth = 420f;
            s.CardWidth = 168f;

            var k = t.Looks;
            // No outlines: a control is its fill. Only focus draws one.
            k.Button = new Look { Bg = Role.RowHover, Text = Role.Text, HoverBg = Role.RowAlt, PressedBg = Role.Line,
                SelectedBg = Role.PanelBorder, SelectedText = Role.Text, FocusBorder = Role.Focus };
            k.DangerButton = new Look { Bg = Role.RowHover, Text = Role.Danger, HoverBg = Role.RowAlt, PressedBg = Role.Line,
                SelectedBg = Role.Danger, SelectedText = Role.AccentText, FocusBorder = Role.Focus };
            k.FlatButton = new Look { Text = Role.Text, FocusBorder = Role.Focus };
            k.AccentButton = new Look { Bg = Role.Accent, Text = Role.AccentText, HoverBg = Role.Focus, PressedBg = Role.Accent, FocusBorder = Role.Focus };
            // Rows lie flat on the window: no card behind them, no line between them. They light on hover
            // in Group, Celestine's own row hover.
            k.Row = new Look { HoverBg = Role.Row };
            k.RailItem = new Look { Text = Role.TextMuted, HoverBg = Role.Row, HoverText = Role.Text, SelectedBg = Role.RowHover, SelectedText = Role.Text };
            k.Field = new Look { Bg = Role.TitleBar, Text = Role.Text, Border = Role.TitleBar, FocusBorder = Role.Focus };
            k.Ring = new Look { FocusBorder = Role.Focus };
            k.Chrome = new Look { Bg = Role.Panel };
            k.Card = new Look { Bg = Role.Panel, Border = Role.Line };
            k.Group = new Look();
            // The preview stage's look.
            k.Stage = new Look { Bg = Role.Row, Border = Role.Line };
            k.Switch = new Look { Bg = Role.Off, HoverBg = Role.TextMuted, SelectedBg = Role.Accent, FocusBorder = Role.Focus };
            k.Knob = new Look { Bg = Role.Text };
            k.Track = new Look { Bg = Role.Off };
            k.Fill = new Look { Bg = Role.Accent };
            k.Thumb = new Look { Bg = Role.Accent, HoverBg = Role.Focus };
            // A tab is the rail's pill; nothing underlines it, and the rail has no bar.
            k.Tab = new Look { Text = Role.TextMuted, HoverBg = Role.Row, HoverText = Role.Text, SelectedBg = Role.RowHover, SelectedText = Role.Text, FocusBorder = Role.Focus };
            k.Indicator = new Look();
            k.Tile = new Look { Bg = Role.RowHover, Text = Role.TextMuted, HoverBg = Role.RowAlt, SelectedText = Role.Text, FocusBorder = Role.Focus };
            k.Link = new Look { Text = Role.Accent, HoverText = Role.Text, FocusBorder = Role.Focus };
            k.Rule = new Look();
            k.Caps = new Look { Text = Role.TextMuted };
        }
    }
}
