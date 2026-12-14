using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* The small window a mod's hotkey opens, the suite menu's header over a short list: the adapter's buttons, then
       Settings, and the hotkey named under them. Settings is a round trip: this window grows into the menu, and the
       menu's close shrinks back to the hub, once. Edit layout stepping the menu aside is no close, and the hotkey or
       Dispose ends the trip. A button with Showing makes the same trip through whatever it opened (Tick). Built on
       first Show, kept until Dispose. */
    public sealed class SuiteHub : IDisposable
    {
        // At a scale of 1.
        private const float Width = 344f, ButtonHeight = 40f, IconSize = 16f;

        private readonly SuiteShell _shell;
        private Facet.Surface _surface;
        private Facet.Window _window;
        // Every button in the column, with its Visible (null: always).
        private readonly List<KeyValuePair<VisualElement, Func<bool>>> _row = new List<KeyValuePair<VisualElement, Func<bool>>>();
        private VisualElement _rowElement;
        // Settings opened the menu: its next close brings the hub back.
        private bool _trip;
        // A clicked button whose Showing the hub waits on, with SuiteModel.StepLayout's frame count and sighting.
        private SuiteHubButton _waiting;
        private int _frames;
        private bool _seen;
        private bool _disposed;
        private bool _hintLogged;
        private EventCallback<GeometryChangedEvent> _centre;

        /// Builds nothing.
        public SuiteHub(SuiteShell shell)
        {
            if (shell == null) throw new ArgumentNullException("shell");
            _shell = shell;
            _shell.Hidden += OnShellHidden;
        }

        public Facet.Surface Surface { get { return _surface; } }
        public bool Visible { get { return _surface != null && _surface.Visible; } }

        private SuiteAdapter Adapter { get { return _shell.Adapter; } }
        private Facet.Host Host { get { return _shell.Adapter.Host; } }

        public void Show()
        {
            bool was = Visible;
            Raise();
            if (Visible && !was) SuiteMotion.Open(_surface);
        }

        private void Raise()
        {
            if (_disposed) return;
            if (_surface == null) Build();
            if (_window == null) return;
            bool back = !_surface.Visible;
            foreach (var b in _row)
            {
                bool on = b.Value == null || Facet.Safe.Get(Host, "SuiteHubButton.Visible", b.Value, true);
                b.Key.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }
            float scale = Adapter.Scale;
            if (!Mathf.Approximately(_window.Scale, scale)) _window.Scale = scale;   // each set is a store write
            _window.Root.style.opacity = Adapter.Opacity;
            SetHint();
            Fit();
            _surface.Visible = true;
            if (back && Adapter.HubCentred) Centre();
        }

        // One width, and as tall as the visible buttons (a label wrapped onto more lines, here or after a relabel, makes it
        // taller).
        private void Fit()
        {
            if (_window == null) return;   // a layout event after Dispose
            var sz = Facet.Theme.For(_window.Root).Sizes;
            float row = _rowElement.layout.height, foot = _window.Footer.layout.height, scale = _window.Scale;
            if (!(row >= ButtonHeight)) row = ButtonHeight;   // NaN before the first layout
            if (!(foot > 0f)) foot = 1.6f * sz.Small + 14f;
            Rect r = _window.Rect;
            float width = Width * scale;
            float height = (sz.TitleBarHeight + _window.Body.style.paddingTop.value.value + row + foot + 2f * sz.Line) * scale;
            // As the window will clamp them, so a Fit that changes nothing sets no rect (each set is a store write).
            width = Mathf.Max(width, Facet.Window.MinWidth);
            height = Mathf.Max(height, Facet.Window.MinHeight);
            // Nor does a part of a pixel: centring moves the column, its rounded height changes with its place, and the
            // two chased each other for as long as the hub was open.
            if (Mathf.Abs(r.width - width) < 1f && Mathf.Abs(r.height - height) < 1f) return;
            // A hub left centred stays centred as it grows or shrinks; one the player moved keeps its place.
            Vector2 panel = _surface.Root.layout.size;   // NaN before the first layout: nothing is centred yet
            bool cx = Mathf.Abs(r.center.x - panel.x / 2f) <= 1f, cy = Mathf.Abs(r.center.y - panel.y / 2f) <= 1f;
            _window.Rect = new Rect(r.x, r.y, width, height);
            if (!cx && !cy) return;
            Rect n = _window.Rect;   // the size as the window clamped it
            _window.Rect = new Rect(cx ? r.center.x - n.width / 2f : n.x, cy ? r.center.y - n.height / 2f : n.y, n.width, n.height);
        }

        public bool Hide()
        {
            if (!Visible) return false;
            _surface.Visible = false;
            return true;
        }

        /// The mod's hotkey: closes the hub and the menu, however the menu was opened, and ends any trip; with
        /// neither showing, shows the hub. While an editor is up (a button's Showing, or Edit layout's step-aside)
        /// it only ends the trip: nothing comes back, and the next press shows the hub.
        public void Toggle()
        {
            bool away = _waiting != null || _shell.WaitingForLayout;
            _trip = false;
            _waiting = null;
            _shell.EndLayoutWait();
            bool hid = Hide();
            hid |= _shell.Hide();
            if (!hid && !away) Show();
        }

        /// Per frame while a clicked button's Showing is waited on: when what it opened goes, the hub shows again.
        public void Tick()
        {
            var b = _waiting;
            if (b == null) return;
            if (SuiteModel.StepLayout(ref _frames, ref _seen, Facet.Safe.Get(Host, "SuiteHubButton.Showing", b.Showing, false)) == LayoutReturn.Wait)
                return;
            _waiting = null;
            Show();
        }

        private void Build()
        {
            var a = Adapter;
            string id = a.WindowId + ".hub";
            var surface = new Facet.Surface(Host, id, Facet.Layer.Window);
            _surface = surface;
            if (surface.Root == null)
            {
                Host.Log("[Menu] the hub has no surface root, so it shows nothing");
                return;
            }
            surface.Visible = false;   // shown by Show, once sized
            FocusRing.PointerBlurs(surface.Root);
            var w = new Facet.Window(surface.Root, id, a.Title, new Rect(0f, 0f, Width, 160f));
            _window = w;
            w.Raised += () => surface.BringToFront();
            // The menu's own header, part for part: the window that grows into the menu keeps it in place.
            SuiteChrome.Dress(w);
            SuiteShell.AddLogo(w, a.HeaderLogo);
            SuiteShell.AddVersion(w, a.Version);
            w.TitleBarRight.parent.style.paddingLeft = 18f;
            // Nothing here to undo or size.
            foreach (var arrow in new[] { "undo", "redo" })
            {
                var b = w.TitleBarRight.Q<Button>(arrow);
                if (b != null) b.style.display = DisplayStyle.None;
            }
            var close = w.TitleBarRight.Q<Button>("close");
            if (close != null) close.name = "hub-close";
            w.Root[w.Root.childCount - 1].style.display = DisplayStyle.None;   // the resize grip, which Window adds last
            w.Body.style.paddingRight = 10f;
            w.Body.style.paddingBottom = 0f;
            var row = Facet.Ui.Box(w.Body);
            row.style.flexShrink = 0f;
            _rowElement = row;
            Facet.Events.On(row, (GeometryChangedEvent _) => Fit());
            Facet.Events.On(w.Footer, (GeometryChangedEvent _) => Fit());
            IList<SuiteHubButton> buttons = Facet.Safe.Get(Host, "SuiteAdapter.HubButtons", a.HubButtons, null);
            if (buttons != null)
                foreach (var b in buttons)
                {
                    if (b == null) continue;
                    var hb = b;
                    Add(row, "hub-" + b.Id, b.Label, Picture(b.Icon), () => Run(hb), b.Visible);
                }
            Add(row, "hub-settings", a.Key("suite.hub.settings", "Settings"), Sliders(), OpenSettings, null);
            Facet.Words.OnRelabel(w.Footer, SetHint);
            // The hint is all the footer holds: under the buttons' icons.
            w.Footer[0].style.display = DisplayStyle.None;
            w.Footer.style.paddingLeft = 22f;
            w.Footer.style.paddingTop = 6f;
            w.Footer.style.paddingBottom = 10f;
            SuiteMotion.Attach(surface, w.Root);
            if (!w.HasStoredGeometry) Centre();
        }

        /* Centred now when the panel has a size, else on the first layout that gives it one: a hidden surface
           (display none) lays out at zero. */
        private void Centre()
        {
            if (_centre != null) Facet.Events.Off(_surface.Root, _centre);
            _centre = _ =>
            {
                if (_window == null) return;   // a layout event after Dispose
                var size = _surface.Root.layout.size;
                if (!_surface.Visible || !(size.x > 0f && size.y > 0f)) return;
                Facet.Events.Off(_surface.Root, _centre);
                _centre = null;
                var r = _window.Rect;
                _window.Rect = new Rect((size.x - r.width) / 2f, (size.y - r.height) / 2f, r.width, r.height);
            };
            Facet.Events.On(_surface.Root, _centre);
            _centre(null);
        }

        // A sidebar entry's shape: its icon, its name, and an arrow for the window it leads to.
        private void Add(VisualElement column, string name, string label, VisualElement icon, Action click, Func<bool> visible)
        {
            var b = Facet.Ui.Btn(column, "", click);
            b.name = name;
            Facet.Paint.Look(b, new Facet.Look { Text = Facet.Role.Text, HoverBg = Facet.Role.RowHover, PressedBg = Facet.Role.Line, FocusBorder = Facet.Role.Focus });
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.minHeight = ButtonHeight;
            b.style.height = StyleKeyword.Auto;
            b.style.marginLeft = 0f; b.style.marginRight = 0f; b.style.marginTop = 0f; b.style.marginBottom = 2f;
            b.style.paddingLeft = 12f; b.style.paddingRight = 12f;
            icon.pickingMode = PickingMode.Ignore;
            icon.style.width = IconSize;
            icon.style.height = IconSize;
            icon.style.marginRight = 11f;
            icon.style.flexShrink = 0f;
            b.Add(icon);
            var text = Facet.Ui.Text(b, label);
            text.pickingMode = PickingMode.Ignore;
            // A translation longer than the window is wide wraps instead of running out.
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.textOverflow = TextOverflow.Clip;
            text.style.flexGrow = 1f;
            text.style.flexShrink = 1f;
            text.style.flexBasis = 0f;
            var arrow = Facet.Ui.Text(b, "\u203A", Facet.Theme.For(b).Sizes.Body, Facet.Role.TextMuted, true);
            arrow.pickingMode = PickingMode.Ignore;
            arrow.style.marginLeft = 8f;
            arrow.style.flexShrink = 0f;
            _row.Add(new KeyValuePair<VisualElement, Func<bool>>(b, visible));
        }

        // Without a picture its place stays empty, so the names still line up.
        private static VisualElement Picture(Background icon)
        {
            var e = new VisualElement();
            if (icon == default(Background)) return e;
            e.style.backgroundImage = icon;
            Facet.Paint.Tint(e, Facet.Role.TextMuted);
            return e;
        }

        // Two sliders, on a 16-unit grid.
        private static VisualElement Sliders()
        {
            var e = new VisualElement();
            e.generateVisualContent += c =>
            {
                float u = e.contentRect.width / 16f;
                var p = c.painter2D;
                p.strokeColor = Facet.Theme.For(e)[Facet.Role.TextMuted];
                p.lineWidth = 1.4f * u;
                p.lineCap = LineCap.Round;
                for (int i = 0; i < 2; i++)
                {
                    float y = (i == 0 ? 4.5f : 11.5f) * u, x = (i == 0 ? 10f : 6f) * u, r = 2f * u;
                    p.BeginPath();
                    p.MoveTo(new Vector2(1.5f * u, y)); p.LineTo(new Vector2(x - r, y));
                    p.MoveTo(new Vector2(x + r, y)); p.LineTo(new Vector2(14.5f * u, y));
                    p.Stroke();
                    p.BeginPath();
                    p.Arc(new Vector2(x, y), r, 0f, 360f);
                    p.Stroke();
                }
            };
            return e;
        }

        private void Run(SuiteHubButton b)
        {
            Hide();
            _trip = false;
            _waiting = b.Showing == null ? null : b;
            _frames = 0;
            _seen = false;
            if (b.Click != null) b.Click();
        }

        private void OpenSettings()
        {
            Hide();
            _waiting = null;
            _shell.Open();
            _trip = _shell.Visible;   // armed after Open: a first build's own hide is no close
            if (_trip) SuiteMotion.Morph(_surface, _window, _shell.Surface, _shell.Window);
        }

        // The footer hint, formatted in the host's language: Show and every relabel set it, since it is no label's key.
        private void SetHint()
        {
            if (_window == null) return;
            string keys = Adapter.HotkeyText, hint = "";
            if (!string.IsNullOrEmpty(keys))
            {
                string english = Adapter.Key("suite.hub.hint", "{0} opens or closes this");
                try { hint = string.Format(Host.Translate(english), keys); }
                catch (FormatException)
                {
                    if (!_hintLogged) Host.Log("[Menu] the hub's hint does not format in this language, so it shows in English");
                    _hintLogged = true;
                    hint = string.Format(english, keys);
                }
            }
            _window.SetFooter(hint, null);
        }

        private void OnShellHidden()
        {
            if (!_trip || _shell.WaitingForLayout) return;   // Edit layout stepping aside: the trip stays armed
            _trip = false;
            Raise();
            if (Visible) SuiteMotion.Morph(_shell.Surface, _shell.Window, _surface, _window);
        }

        /// Unhooks from the shell and drops the hub without bringing anything back.
        public void Dispose()
        {
            _disposed = true;
            _trip = false;
            _waiting = null;
            _shell.Hidden -= OnShellHidden;
            var s = _surface;
            _surface = null;
            _window = null;
            _rowElement = null;
            _row.Clear();
            if (s != null) s.Dispose();
        }
    }
}
