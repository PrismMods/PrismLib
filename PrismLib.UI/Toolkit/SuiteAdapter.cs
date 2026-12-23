using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /// One page of the suite menu: a tab of its category, or the category itself when it has no tabs.
    public sealed class SuitePage
    {
        /// Stable page key, also the value stored under SuiteShell.PageStore.
        public string Key { get; set; }
        /// What the adapter's host translates.
        public string Label { get; set; }
        /// The owning feature's id, or null: a page without its own key finds its feature's tab.
        public string Feature { get; set; }
        /// Null: always.
        public Func<bool> Visible { get; set; }
        /// A search hit that lands on this tab.
        public Action<Facet.SearchIndex.Hit> OnHit { get; set; }
    }

    /// One button of the hub a mod's hotkey opens (SuiteHub), before its Settings.
    public sealed class SuiteHubButton
    {
        /// The element is named "hub-" + Id.
        public string Id { get; set; }
        /// What the adapter's host translates.
        public string Label { get; set; }
        /// Drawn at 16 in the muted text colour. Default: none.
        public Background Icon { get; set; }
        /// Runs after the hub hides.
        public Action Click { get; set; }
        /// Asked on every Show. Null: always.
        public Func<bool> Visible { get; set; }
        /// Whatever Click opened is still up: when it goes, the hub shows again (SuiteHub.Tick). Null: no return.
        public Func<bool> Showing { get; set; }
    }

    /// One entry of the rail.
    public sealed class SuiteCategory
    {
        public string Key { get; set; }
        public string Label { get; set; }
        /// Default: none (as NavItem.Icon).
        public Background Icon { get; set; }
        /// 0, 1 or 2 is a rail group; anything else keeps it off the rail, and Go ignores its pages.
        public int Group { get; set; }
        /// Its pages are a tab row; false: its first shown page is the category.
        public bool Tabs { get; set; }
        public Func<bool> Visible { get; set; }
        /// Asked on each build, never cached across one.
        public Func<IList<SuitePage>> Pages { get; set; }
        public Action<Facet.SearchIndex.Hit> OnHit { get; set; }
    }

    /* What a mod gives the suite shell: its host, pages, words and switches. The shell owns the frame. Every label is
       a stable id with an English fallback that Key turns into whatever the mod's own host translates. A member the
       shell reads from Tick or Escape (LayoutEditorShowing, KeepEscape, ReturnFromLayout, OnReturning) may throw: it
       is logged once and the shell carries on. */
    public abstract class SuiteAdapter
    {
        public abstract Facet.Host Host { get; }
        /// The geometry key is "window." + WindowId.
        public abstract string WindowId { get; }
        public abstract string Title { get; }
        public abstract string HomePage { get; }
        /// Asked at build and on every Open.
        public abstract IList<SuiteCategory> Categories();
        /// Also called on a detached panel (panel.panel == null) when the search index reads the page.
        public abstract void BuildPage(VisualElement panel, SuitePage page);
        /// The title bars' "menu-logo" when HeaderLogo gives none.
        public virtual Background? Logo { get { return null; } }
        /// The mark drawn small in the menu's and the hub's title bars, best without a background of its own.
        public virtual Background? HeaderLogo { get { return Logo; } }
        /// Shown small beside the title ("v1.2.3"), as returned; null shows none.
        public virtual string Version { get { return null; } }
        /// The title bar's button that folds the sidebar to its icons. False: the sidebar always stays open.
        public virtual bool SidebarButton { get { return true; } }
        /// The window's first size, before Suite.FullSize. Default: Celestine's.
        public virtual UnityEngine.Vector2 Size { get { return new UnityEngine.Vector2(1000f, 660f); } }
        public virtual float RailWidth { get { return 190f; } }
        /// Grows when the mod's pages change; the shell adds its own Changed count.
        public virtual int Revision { get { return 0; } }
        public virtual IEnumerable<Facet.SearchIndex.Entry> SearchRows() { yield break; }
        public virtual string Key(string id, string english) { return english; }
        public virtual float Scale { get { return 1f; } }
        public virtual float Opacity { get { return 1f; } }
        public virtual bool BlockInput { get { return true; } }
        /// A key capture owns the keyboard: Escape keeps the window.
        public virtual bool KeepEscape { get { return false; } }
        /// True draws the pages' rows as Quartz's menu does (SuiteRows): filled blocks, a slider the width of its block.
        public virtual bool BlockRows { get { return false; } }
        /// With BlockRows: the theme whose accent the slider bars wear. Null is the page's own accent.
        public virtual Facet.Theme BarTheme { get { return null; } }
        public virtual bool CanEditLayout { get { return false; } }
        /// A master switch pinned under the rail ("menu-master"), or none. Not undoable.
        public virtual Facet.Bind<bool> Master { get { return null; } }
        /// The master switch's word, which the host translates.
        public virtual string MasterLabel { get { return null; } }
        /// With an icon the master switch is instead a power button pinned under the rail, as Quartz's classic menu had.
        public virtual Background? MasterIcon { get { return null; } }
        /// Before the window hides for Edit layout.
        public virtual void OnLeaving() { }
        /// After it hides.
        public virtual void OpenLayoutEditor() { }
        public virtual bool LayoutEditorShowing { get { return false; } }
        /// Read when the layout session ends.
        public virtual bool ReturnFromLayout { get { return true; } }
        /// Just before the shell reopens after the layout wait.
        public virtual void OnReturning() { }
        /// The hub's own buttons, asked once when it builds.
        public virtual IList<SuiteHubButton> HubButtons() { return new SuiteHubButton[0]; }
        /// The hub comes back centred each time it shows, not where it was dragged while last open.
        public virtual bool HubCentred { get { return false; } }
        /// The mod's hotkey as the player reads it ("Alt+T"), named in the hub's footer; null names none.
        public virtual string HotkeyText { get { return null; } }
        /// The theme the report popup's Send button wears, for a menu whose filled buttons are not the full accent; null: the window's.
        public virtual Facet.Theme ReportTheme { get { return null; } }
    }
}
