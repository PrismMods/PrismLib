using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /// Info: read-only text that may be long (a status, a path); it wraps instead of running out of
    /// the window. Dropdown: a Choice shown as one button that opens a list, for options too many or
    /// too long to sit side by side. Append new kinds at the end: mods compiled against an older
    /// build pass the numbers.
    public enum SettingControl { Bool, Int, Float, Choice, Text, Action, Colour, Key, Info, Dropdown }

    /* One setting, flattened to what a widget needs.

       Deliberately NOT PrismLib.SettingEntry: PrismLib.UI must not reference PrismLib.dll, or
       shipping it inside a mod folder would drag in the assembly that may have failed to install.
       The bridge converts. That is the same contract DebugTab has, and it is why this half keeps
       working when the other one is missing. */
    public sealed class SettingRow
    {
        public string Owner, Page, Group, Label, Tooltip;
        public SettingControl Kind;
        public Func<object> Get;
        public Action<object> Set;
        public float Min, Max;
        public string[] Options;          // Choice, Dropdown
        public string ActionLabel;        // Action
        /// Key only. The host starts a capture and calls back with the new binding's display name;
        /// it owns that, because the keys worth binding are ones this panel would treat as
        /// navigation.
        public Action<Action<string>> Capture;
    }

    /* Every mod's settings in one window, grouped and searchable.

       This is the screen the widget port exists for. Topaz's and Sapphire's settings panels were
       described as "almost identical" and they are: the same rows, drawn by two copies of the same
       UIBuilder. Here a mod DESCRIBES its settings and this draws them, so the layout is written
       once and a new setting is a line of data rather than a screenful of layout code.

       It is the mods' own menus' window: a sidebar with a page for each SettingRow.Page, whichever
       mods the rows come from (every menu's shortcut is on "Shortcuts"), and their search. */
    public sealed class SettingsPanel : IDisposable
    {
        private readonly Func<IEnumerable<SettingRow>> _source;
        private Surface _surface;
        /* The scheme this panel draws in — the owning mod's; null is Theme.Default, the Tokens a mod
           pushed. The window is built in the constructor, so build it inside `Theme.Use` to colour the
           chrome too; setting this afterwards reaches only what is built or hovered later. */
        public Theme Theme
        {
            get { return _surface != null ? _surface.Theme : null; }
            set { if (_surface != null) _surface.Theme = value; }
        }
        private Window _window;
        // Schema mode: the rows of each page by its English name, in the order the rows came in, and its place on the sidebar.
        private readonly Dictionary<string, List<SettingRow>> _rows = new Dictionary<string, List<SettingRow>>();
        private Dictionary<string, NavItem> _items = new Dictionary<string, NavItem>();
        private string _built;    // the names on the sidebar
        private int _revision;    // of the rows, for the search's index

        /// Not asked any more, and kept for the mods built with it: the search is Facet's (label, group, page and tooltip in
        /// both languages, Korean initials).
        public Func<SettingRow, string, bool> Matcher;

        // Prism · Settings itself: one mod draws it for every Prism mod.
        private static SettingsPanel _shared;
        internal static bool Shared { get { return _shared != null; } }

        /* PrismLib's own settings as results for a mod menu's search (SuiteShell): each opens Prism · Settings on its
           row. Only those: another mod's settings are found in its own menu. Translated here, because the menu's host
           asks its mod's table, so the English goes in the tip to stay searchable. */
        internal static IEnumerable<Facet.SearchIndex.Entry> OwnRows()
        {
            if (_shared == null) yield break;
            foreach (var r in _shared._source())
            {
                if (r == null || r.Owner != Words.Self) continue;
                string label = r.Label;
                yield return new Facet.SearchIndex.Entry
                {
                    Label = Words.Own(label), Where = "Prism · " + Words.Own(string.IsNullOrEmpty(r.Group) ? r.Page : r.Group),
                    Tip = label + " " + r.Group + " " + r.Tooltip + " " + Words.Own(r.Tooltip),
                    Open = () => { if (_shared != null) _shared.Reveal(label); },
                };
            }
        }

        private Func<IEnumerable<NavItem>> _navPages;
        private Nav _nav;

        public SettingsPanel(string title, Func<IEnumerable<SettingRow>> source,
                             UnityEngine.TextCore.Text.FontAsset font = null)
        {
            _source = source ?? (() => new SettingRow[0]);
            Build(title, font);
            _shared = this;
        }

        /* A mod's OWN menu: it hands over nav pages it built with Widgets, and this supplies the
           window, rail, breadcrumb and scrolling. That is the shape the settings screens are being
           rebuilt in — the library provides the framework, not a place to dump every setting. */
        public SettingsPanel(string title, Func<IEnumerable<NavItem>> pages,
                             UnityEngine.TextCore.Text.FontAsset font = null)
        {
            _navPages = pages;
            _source = () => new SettingRow[0];
            Build(title, font);
        }

        /// While open, keep keys and the wheel from the game (InputGate). On by default.
        public bool BlocksGameInput
        {
            get { return _surface == null || _surface.BlocksGameInput; }
            set { if (_surface != null) _surface.BlocksGameInput = value; }
        }

        public bool Visible
        {
            get { return _surface != null && _surface.Visible; }
            set
            {
                if (_surface == null) return;
                bool was = _surface.Visible;
                _surface.Visible = value;
                if (value && !was) SuiteMotion.Open(_surface.Inner);
                if (value)
                {
                    if (_window == null) return;
                    _window.Reclamp();
                    Reload();
                }
            }
        }

        public void Toggle() => Visible = !Visible;

        // Opens on one of PrismLib's own rows, by its English label, and lights it for a moment.
        private void Reveal(string label)
        {
            if (_surface == null || _window == null) return;
            Visible = true;
            _surface.BringToFront();
            _window.Search.value = "";
            foreach (var p in _rows)
                if (p.Value.Exists(r => r.Owner == Words.Self && r.Label == label)) _nav.Go(_items[p.Key]);
            _window.Body.schedule.Execute(() =>   // once it is laid out
            {
                var page = _window == null ? null : _window.Body.Query<ScrollView>().Last();   // after the sidebar's
                var text = page == null ? null : page.Query<Label>().Where(l => l.text == Words.Own(label)).First();
                if (text == null) return;
                var row = text.parent;
                page.ScrollTo(row);
                var rest = row.style.backgroundColor;
                var lit = Tokens.Accent;
                row.experimental.animation.Start(1f, 0f, 900, (el, t) => { lit.a = t * 0.5f; el.style.backgroundColor = lit; })
                    .onAnimationCompleted = () => row.style.backgroundColor = rest;
            }).ExecuteLater(60);
        }

        /// Hint on the left, version on the right — the shape both mods' own panels already use.
        public void SetFooter(string hint, string right)
        {
            if (_window != null) _window.SetFooter(hint, right);
        }

        /// Called every frame by the host. Schema rows need nothing: Facet re-reads them while the
        /// window is open, so a value changed behind it shows in place.
        public void Tick()
        {
            if (Visible && _nav != null) _nav.Tick();
        }

        public void SetFont(Font font) { if (_surface != null) _surface.SetFont(font); }

        private static string Slug(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in s ?? "") if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.Length > 0 ? sb.ToString() : "Settings";
        }

        private void Build(string title, UnityEngine.TextCore.Text.FontAsset font)
        {
            // Named from the title, so a mod's own menu and the library's window are distinct
            // GameObjects with distinct saved geometry rather than two things called the same.
            _surface = new Surface(Slug(title) + "Panel", Layer.Window, font);
            if (_surface.Root == null) return;

            bool shared = title == "Prism · Settings";   // its pages are a few rows each
            _window = new Window(_surface.Root, Slug(title), title,
                                 new Rect(120f, 80f, 760f, shared ? 420f : 560f), () => Visible = false);
            SuiteMotion.Attach(_surface.Inner, _window.Root);
            _window.OnRaise = () => _surface.BringToFront();

            _window.ShowSearch(Words.Own("Search settings…"), q => { if (_nav != null) _nav.Filter(q); });
            // One step back at a time, as in the mods' menus: out of a search, then out of the window.
            _surface.EscapeHandler = () =>
            {
                if (string.IsNullOrEmpty(_window.Search.value)) Visible = false;
                else _window.Search.value = "";
                return true;
            };
            if (shared)
            {
                _window.SetFooter(null, Version());
                _window.Footer.style.paddingLeft = 20f;   // under the title and the sidebar's names
            }
            // The rows are read when the window opens: a mod may describe its settings long after this is built.
            if (_navPages != null) Rail(_navPages(), 200f);
            _surface.Visible = false;
        }

        private void Rail(IEnumerable<NavItem> pages, float width)
        {
            _window.Body.Clear();
            _nav = new Nav(_window.Body, pages, width);
            SuiteChrome.Railed(_window.Inner);
            _nav.SearchKeys(_window.Search);
            _nav.OnInsetChanged = inset => _window.SetContentInset(inset);
            _window.SetContentInset(_nav.LastInset); // Facet reported the first inset before the handler was set
        }

        // PrismLib.UI has no reference to PrismLib.dll, and which copy of it runs depends on what the mods brought.
        private static string Version()
        {
            var lib = Array.Find(AppDomain.CurrentDomain.GetAssemblies(), a => a.GetName().Name == "PrismLib");
            return "PrismLib " + (lib ?? typeof(SettingsPanel).Assembly).GetName().Version;
        }

        /// Re-read the schema. Cheap enough to do on every open; a mod can add settings at any time.
        public void Reload()
        {
            if (_navPages == null) Read();
            if (_nav != null) _nav.Refresh();
        }

        private void Read()
        {
            _rows.Clear();
            _revision++;
            var pages = new List<NavItem>();
            var items = new Dictionary<string, NavItem>();
            foreach (var r in _source())
            {
                if (r == null) continue;
                string page = string.IsNullOrEmpty(r.Page) ? "General" : r.Page;
                List<SettingRow> rows;
                if (!_rows.TryGetValue(page, out rows))
                {
                    _rows[page] = rows = new List<SettingRow>();
                    pages.Add(items[page] = new NavItem(string.IsNullOrEmpty(r.Page) ? Words.Own(page) : In(r.Owner, page), body => Paint(page, body)) { Revision = () => _revision });
                }
                rows.Add(r);
            }
            string built = string.Join("\n", pages.ConvertAll(p => p.Title).ToArray());
            if (_nav != null && built == _built) return;
            _built = built;
            _items = items;
            _window.Search.SetValueWithoutNotify("");
            Rail(pages, 170f);
        }

        // `english` in the words of the mod whose row it is on.
        private static string In(string owner, string english)
        {
            string s = english;
            Words.As(owner, () => s = Words.T(english));
            return s;
        }

        private void Paint(string page, VisualElement body)
        {
            var rows = _rows[page];
            /* One form per run of rows with one owner: the run builds under that owner's words, so
               its card titles come from its own table too. They go in translated already: under Quartz
               Facet asks Quartz's table, which lacks our words. */
            for (int i = 0; i < rows.Count;)
            {
                string owner = rows[i].Owner;
                // Rows without a heading are one list, whoever's they are (the menus' shortcuts): no gap, nor borders, between.
                if (i > 0 && string.IsNullOrEmpty(rows[i].Group) && string.IsNullOrEmpty(rows[i - 1].Group))
                    body[body.childCount - 1].style.marginBottom = -2f * Facet.Theme.For(body).Sizes.Line;
                var run = new List<Facet.Field>();
                for (; i < rows.Count && rows[i].Owner == owner; i++) run.Add(Field(rows[i]));
                Words.As(owner, () => Facet.Form.Build(body, run, o => o.Cards = true));
            }
            // SuiteChrome gives every heading this air but a page's second part, which in a mod's menu follows the page's own title.
            int two = rows.FindIndex(r => r.Owner != rows[0].Owner || (r.Group ?? "") != (rows[0].Group ?? ""));
            if (two > 0 && !string.IsNullOrEmpty(rows[two].Group)) body[1].style.marginTop = 12f;
            // A text here is a list ("1280x720, 1920x1080, ..."): Facet's field shows half of one.
            foreach (var r in rows)
                if (r.Kind == SettingControl.Text) { var f = body.Q(r.Label)?.Q<TextField>(); if (f != null) f.style.width = 300f; }
        }

        /* SettingControl's ten members are FieldKind's first ten, in order. English goes in: the
           row's owner host translates it, now and on any relabel. Every Get is somebody else's
           delegate into a live mod; Facet turns one that throws into a dimmed row, not a dead window. */
        private static Facet.Field Field(SettingRow r)
        {
            var get = r.Get;
            var set = r.Set;
            var f = new Facet.Field
            {
                Owner = PrismHost.Owner(r.Owner), Page = r.Page, Group = In(r.Owner, r.Group),
                Label = r.Label, Tooltip = r.Tooltip, Kind = (Facet.FieldKind)r.Kind, Get = get, Set = set,
                Min = r.Min, Max = r.Max, Options = r.Options,
                ActionLabel = r.ActionLabel ?? Words.Own("Run"), Capture = r.Capture,
            };
            // Facet reads null as a broken getter; text with nothing in it is only empty.
            if (get != null && (r.Kind == SettingControl.Text || r.Kind == SettingControl.Key || r.Kind == SettingControl.Info))
                f.Get = () => get() ?? "";
            if (r.Kind == SettingControl.Key)
            {
                // The host's Capture sets the binding itself and calls back only with what to show.
                f.Set = null;
                // With no Capture nothing can start one: say so, rather than show a key that ignores clicks.
                if (r.Capture == null) { f.Kind = Facet.FieldKind.Info; f.Label = Words.OwnF("{0} — not rebindable here", In(r.Owner, r.Label)); }
            }
            else if (r.Kind == SettingControl.Colour)
            {
                /* Form writes back in the form Get gave and offers alpha for a Color. Hand it opaque
                   "#rrggbb" and turn every write back into a Color: setters see what they always did. */
                if (get != null) f.Get = () => "#" + ColorUtility.ToHtmlStringRGB(ToColour(get()));
                if (set != null) f.Set = v => set(ToColour(v));
            }
            return f;
        }

        /* A mod may hand a colour over as a Color or as the "#rrggbb" it serialises. Accept both:
           this is a schema filled in by three codebases, and refusing one form means a row that
           silently says "unavailable". */
        private static Color ToColour(object v)
        {
            if (v is Color) return (Color)v;
            Color c;
            if (v != null && ColorUtility.TryParseHtmlString(Convert.ToString(v), out c)) return c;
            return Tokens.Accent;
        }

        /* The first window drawn in a session costs ~85 ms more than any after it, so the first
           surface draws a throwaway one off screen at load — see Facet.WarmUp. */
        internal static bool WarmedUp => Facet.WarmUp.Done;

        internal static void WarmUp() => Facet.WarmUp.Run();

        public void Dispose()
        {
            if (_shared == this) _shared = null;
            if (_surface != null) _surface.Dispose();
            if (_nav != null && Nav.Last == _nav) Nav.Last = null;
            _nav = null;
            _surface = null; _window = null;
        }
    }
}
