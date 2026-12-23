using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* What a page builds with: the page frames (a stub or classic page's header, a feature page's header and cards
       beside its preview, the classic-menu card), the Edit layout row and the Settings page's cards and shared rows.
       Each row's Id is the adapter's key for its word, so a mod's own checks find it by the name it always had; the
       shell's own element names (menu-header, menu-classic, menu-classic-layout, menu-settings-<title>) never change.
       Nothing here reads Surface, Window or Nav: the first page is built before the shell holds them. */
    public sealed partial class SuiteShell
    {
        /// A stub or classic page's header, "menu-header"; a given description is re-read on every refresh.
        public Facet.Control<bool> Header(VisualElement page, string title, Facet.Bind<bool> on, Func<string> description = null)
        {
            return Wraps(Facet.Controls.PageHeader(page, title, on, o =>
            {
                o.Id = "menu-header";
                if (description != null) o.DescriptionText = description;
            }));
        }

        // Facet draws a page's description on one line, cut off: a page's whole explanation goes there, so it wraps.
        private static Facet.Control<bool> Wraps(Facet.Control<bool> header)
        {
            if (header == null) return null;
            int i = 0;
            Suite.AlignHeader(header.Root);
            header.Root.Query<Label>().ForEach(l => { if (i++ > 0) l.style.whiteSpace = WhiteSpace.Normal; });   // the first is the title
            return header;
        }

        /// A feature page: its header (Id = title) and cards; with a preview, two columns, header and cards left and
        /// the preview right, stacked below 760.
        public void FeatureFrame(VisualElement page, string title, Facet.Bind<bool> on, string description,
                                 Action<VisualElement> cards, Action<VisualElement> preview = null)
        {
            VisualElement left = page, right = null;
            if (preview != null)
            {
                var cols = Facet.Controls.Columns(page, o =>
                {
                    o.Left = 1.25f;
                    o.Right = 1f;
                    o.StackBelow = 760f;
                });
                left = cols.Left;
                right = cols.Right;
            }
            Wraps(Facet.Controls.PageHeader(left, title, on, o =>
            {
                o.Id = title;
                o.Description = description;
            }));
            if (cards != null) cards(left);
            if (preview != null) preview(right);
        }

        /// "This page is still in the classic menu": an Open row ("menu-classic") and, with layout, the Edit layout
        /// row ("menu-classic-layout"). Not on the search index's detached build: the card is the same on every page.
        public void ClassicCard(VisualElement page, Action open, bool layout)
        {
            if (page.panel == null) return;
            var card = Facet.Controls.Card(page, null);
            Facet.Controls.Action(card, _adapter.Key("suite.classic.page", "This page is still in the classic menu"),
                                  _adapter.Key("suite.classic.open", "Open"), open, o => o.Id = "menu-classic");
            if (layout) LayoutRow(card, "menu-classic-layout");
        }

        /// The Edit layout row, shown only while the adapter can edit layout; a click is EditLayout().
        public void LayoutRow(VisualElement card, string id)
        {
            Facet.Controls.Action(card, _adapter.Key("suite.layout.hint", "Move this feature's on-screen elements"),
                                  _adapter.Key("suite.layout.edit", "Edit layout"), EditLayout, o =>
                                  {
                                      o.Id = id;
                                      o.VisibleWhen = () => _adapter.CanEditLayout;
                                  });
        }

        /// A card of the Settings page, "menu-settings-" + title.
        public VisualElement SettingsCard(VisualElement page, string title, Action<Facet.CardOptions> more = null)
        {
            return Facet.Controls.Card(page, title, o =>
            {
                o.Id = "menu-settings-" + title;
                if (more != null) more(o);
            });
        }

        /// The Sidebar setting (SidebarMode): Toggleable, Always visible, Always hidden.
        public Facet.Control<int> SidebarRow(VisualElement card)
        {
            string id = _adapter.Key("suite.sidebar", "Sidebar");
            return Facet.Controls.Dropdown(card, id, Facet.Bind.To(() => SidebarMode, v => SidebarMode = v), o =>
            {
                o.Id = id;
                o.Items = new[]
                {
                    _adapter.Key("suite.sidebar.toggle", "Toggleable"),
                    _adapter.Key("suite.sidebar.shown", "Always visible"),
                    _adapter.Key("suite.sidebar.hidden", "Always hidden"),
                };
                o.Tooltip = _adapter.Key("suite.sidebar.tip",
                    "Toggleable adds a button that folds the sidebar to its icons. Always hidden keeps it folded, "
                    + "and it opens over the page while the pointer rests on it");
            });
        }

        /// Smooth scrolling, over the mod's own bind.
        public Facet.Control<bool> SmoothRow(VisualElement card, Facet.Bind<bool> on)
        {
            string id = _adapter.Key("suite.smooth", "Smooth Scrolling");
            return Facet.Controls.Toggle(card, id, on, o =>
            {
                o.Id = id;
                o.Tooltip = _adapter.Key("suite.smooth.tip",
                    "Glides every Prism window to where the mouse wheel sends it instead of jumping. "
                    + "The same setting as in Prism · Settings.");
            });
        }

        /// The "Animation duration" row whose button opens Prism · Settings, shown while shown() is true.
        public void PrismLinkRow(VisualElement card, Action open, Func<bool> shown)
        {
            string id = _adapter.Key("suite.animation", "Animation duration");
            Facet.Controls.Action(card, id, _adapter.Key("suite.animation.open", "Open Prism · Settings"), open, o =>
            {
                o.Id = id;
                o.VisibleWhen = shown;
            });
        }

        /// Scroll speed, 20 to 300 px, over the mod's own bind. Typed values clamp; the bind is written as given.
        public Facet.Control<float> ScrollSpeedRow(VisualElement card, Facet.Bind<float> speed)
        {
            string id = _adapter.Key("suite.scroll", "Scroll speed");
            return Facet.Controls.Slider(card, id, speed, o =>
            {
                o.Id = id;
                o.Min = 20f;
                o.Max = 300f;
                o.Step = 1f;
                o.Format = "0 px";
            });
        }

        /// The menu's own size. The slider only picks one: resizing the window under a drag would move the slider away from
        /// the pointer. "Apply" stands beside it while the pick differs from the size in use, writes it and resizes.
        public Facet.Control<float> ScaleRow(VisualElement card, string label, Facet.Bind<float> scale, float min, float max, float step)
            => Suite.ScaleRow(card, label, scale, min, max, step, _adapter.Key("suite.apply", "Apply"), ApplyLook);

        /// The window's link to the classic menu. The round trip is the mod's: open hides the shell if it should.
        public void ClassicMenuRow(VisualElement card, Action open)
        {
            string id = _adapter.Key("suite.classic.menu", "Classic menu");
            Facet.Controls.Action(card, id, _adapter.Key("suite.classic.open", "Open"), open, o => o.Id = id);
        }

        // The adapter's master switch, pinned under the rail's list. Not undoable: turning the mod on or off is no edit of the page.
        private void PinMaster(Facet.Window window)
        {
            var master = _adapter.Master;
            if (master == null) return;
            if (_adapter.MasterIcon.HasValue)
            {
                PinPower(window, master, _adapter.MasterIcon.Value, _adapter.Key("suite.power", "Turn the mod on or off"),
                    _adapter.Key("suite.power.off", "Turn off"), _adapter.Key("suite.power.on", "Turn on"),
                    _adapter.Key("suite.power.confirm", "Click again to turn off"));
                return;
            }
            var rail = window.Body.Q<ScrollView>();   // the Nav builds its rail before its page scroll
            if (rail == null) return;
            // In the rail's own hierarchy: a rail rebuild clears the list and leaves this.
            var foot = new VisualElement { name = "menu-master-foot" };
            foot.style.position = Position.Absolute;
            foot.style.left = 0f;
            foot.style.right = 0f;
            foot.style.bottom = 0f;
            foot.style.height = PowerHeight;
            foot.style.justifyContent = Justify.Center;
            foot.style.paddingLeft = 10f;   // where the rail's names start
            foot.style.paddingRight = 12f;
            rail.hierarchy.Add(foot);
            rail.contentContainer.style.paddingBottom = PowerHeight;   // the list scrolls clear of the switch
            var c = Facet.Controls.Toggle(foot, _adapter.MasterLabel, master, o =>
            {
                o.Id = "menu-master";
                o.Undoable = false;
            });
            var row = c.Root;
            row.style.paddingLeft = 0f;
            row.style.paddingRight = 0f;
            row.style.minHeight = 0f;
            row.style.marginBottom = 0f;
        }

        private const float PowerHeight = 48f;

        // The master switch as a power button pinned under the rail's list ("menu-master"), red while off. It sits in the
        // rail's own hierarchy, so the compact strip keeps it and a rail rebuild (which clears the list) leaves it.
        private static void PinPower(Facet.Window window, Facet.Bind<bool> master, Background icon, string tip, string off, string on, string confirm)
        {
            var rail = window.Body.Q<ScrollView>();   // the Nav builds its rail before its page scroll
            if (rail == null) return;
            // An icon alone does not say that one click stops the whole mod: the tooltip does. Reachable by Tab, as a button is.
            var b = new VisualElement { name = "menu-master", focusable = true };
            Facet.Words.Tip(b, tip);
            b.style.position = Position.Absolute;
            b.style.left = 0f;
            b.style.right = 0f;
            b.style.bottom = 0f;
            b.style.height = PowerHeight;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            var glyph = new VisualElement { name = "menu-master-icon", pickingMode = PickingMode.Ignore };
            glyph.style.width = 22f;
            glyph.style.height = 22f;
            glyph.style.backgroundImage = new StyleBackground(icon);
            b.Add(glyph);
            // What a click does, in words beside the icon: one click stops the whole mod, and an icon alone does not say so.
            b.style.flexDirection = FlexDirection.Row;
            var word = new Label { name = "menu-master-word", pickingMode = PickingMode.Ignore };
            word.style.marginLeft = 8f;
            word.style.fontSize = 13f;
            b.Add(word);
            rail.hierarchy.Add(b);
            rail.contentContainer.style.paddingBottom = PowerHeight;   // the list scrolls clear of the button
            bool hover = false;
            // One click must not stop the whole mod: the first arms the button (it lights and says so), the second within three
            // seconds turns the mod off. Turning it back on is one click.
            float armedUntil = 0f;
            bool Armed() => master.Get() && Time.unscaledTime < armedUntil;
            void Press()
            {
                if (!master.Get()) master.Set(true);
                else if (Armed()) { armedUntil = 0f; master.Set(false); }
                else armedUntil = Time.unscaledTime + 3f;
            }
            void Paint()
            {
                b.style.backgroundColor = master.Get() && !Armed() ? new Color(0f, 0f, 0f, hover ? 0.2f : 0.1f)
                    : new Color(1f, 0.478f, 0.271f, Armed() ? 0.55f : hover ? 1f : 0.85f);
                glyph.style.unityBackgroundImageTintColor = new Color(1f, 1f, 1f, hover ? 0.9f : 0.6f);
                word.style.color = new Color(1f, 1f, 1f, hover ? 0.9f : 0.6f);
                string key = Armed() ? confirm : master.Get() ? off : on;
                if ((string)word.userData != key) { word.userData = key; Facet.Words.Label(word, key); }
                word.style.display = b.layout.width >= 110f ? DisplayStyle.Flex : DisplayStyle.None;   // the folded rail has room for the icon alone
            }
            Paint();
            b.RegisterCallback<MouseEnterEvent>(_ => { hover = true; Paint(); });
            b.RegisterCallback<MouseLeaveEvent>(_ => { hover = false; Paint(); });
            b.RegisterCallback<FocusInEvent>(_ => { hover = true; Paint(); });
            b.RegisterCallback<FocusOutEvent>(_ => { hover = false; Paint(); });
            b.RegisterCallback<ClickEvent>(_ => { Press(); Paint(); });
            b.RegisterCallback<NavigationSubmitEvent>(e => { Press(); Paint(); e.StopPropagation(); });
            b.schedule.Execute(Paint).Every(250);   // the mod may flip it elsewhere (a self-test, a refused press)
        }
    }
}
