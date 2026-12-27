using System;
using System.Collections.Generic;
using System.Globalization;

namespace PrismLib
{
    /* PrismLib — the shared layer under Topaz, Sapphire and Quartz.

       It exists because those three mods fight over things the GAME owns exactly one of:
       autoplay, no-fail, the editor camera, the path lock, HUD visibility — and over the
       keyboard. Two mods writing the same global every frame is not a Harmony conflict a loader
       can detect; it just looks like "autoplay is broken". So the library is an ARBITER first and
       a UI toolkit second: claims say who owns a piece of game state, the key registry says who
       owns a hotkey, and the settings schema lets all three describe settings once and be
       rendered (and searched) together.

       Deliberately NOT a framework the mods must live inside. Every call degrades: a mod that
       cannot load PrismLib, or is denied a claim, must still work on its own. */
    public static class Prism
    {
        /* Bump the MINOR for additive API, the MAJOR for a break. The bootstrapper in each mod
           compares this against what it requires and loads the newest copy it can find, so three
           mods shipping three different builds converge on one assembly at runtime. */
        public static readonly Version Version = new Version(1, 1, 4, 0);

        private static readonly Dictionary<string, ModHandle> _mods = new Dictionary<string, ModHandle>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _lock = new object();

        /// Where PrismLib writes its own diagnostics. Each mod points this at its own log; the
        /// last one to register wins, which is fine — it is one process-wide library.
        public static Action<string> Log = _ => { };

        /// Register (or fetch) this mod's handle. Id is stable and human-readable: "Sapphire".
        public static ModHandle Register(string id, Version version)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("mod id required", nameof(id));
            ModHandle h;
            lock (_lock)
            {
                if (_mods.TryGetValue(id, out h)) return h;
                h = new ModHandle(id, version ?? new Version(0, 0, 0));
                _mods[id] = h;
                Log("PrismLib: " + id + " " + h.Version + " registered (lib " + Version + ")");
            }
            DescribeOwnSettings();
            return h;
        }

        /* The library's own settings, first in the settings window (Order below any mod's). Owned by
           a handle that is not in the loaded-mods list: PrismLib is the host, not one of the mods. */
        public const string FpsKey = "fps.show";
        /// What to do once a mod installs an update: 0 ask, 1 restart, 2 later (RestartPrompt's values).
        public const string RestartKey = "update.restart";
        /// A standard transition's length in ms, for every Facet window. Bridges copy it into Anim.Duration each frame.
        public const string AnimKey = "anim.duration";

        /// anim.duration, 0-400; missing or unparsable reads as 120.
        public static int AnimDuration
        {
            get
            {
                long v;
                if (!long.TryParse(Config.Get(AnimKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return 120;
                return (int)(v < 0 ? 0 : v > 400 ? 400 : v);
            }
        }

        /// Whether every Facet window glides to where the mouse wheel sends it. Bridges copy it into Anim.SmoothScroll each frame.
        public const string SmoothKey = "scroll.smooth";

        /* scroll.smooth: off only when the stored value, trimmed, is "0" or "false" (any case); missing, empty or
           anything else reads on, the default. Not Config.GetBool, which reads garbage as off. Bridges parse
           Config.Get(SmoothKey) by this same rule themselves: a published 0.3.12 install lacks this member. */
        public static bool SmoothScroll
        {
            get
            {
                string v = Config.Get(SmoothKey);
                if (v == null) return true;
                v = v.Trim();
                return v != "0" && !v.Equals("false", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// Sizes added to the game's Resolution setting. Bridges copy the stored text into WindowSizes.List each frame.
        public const string WindowSizesKey = "window.sizes";
        /// What a missing window.sizes means. PrismLib.UI holds the same text (WindowSizeMath.Default); it cannot see this one.
        public const string WindowSizesDefault = "1280x720, 1920x1080, 2560x1440, 3840x2160";

        /// The one shape the Resolution setting lists, as text ("16:9"); missing or empty means every shape.
        /// Bridges copy it into WindowSizes.Ratio beside the sizes.
        public const string WindowRatioKey = "window.ratio";
        private static readonly string[] Ratios = { "All", "16:9", "16:10", "21:9", "4:3" };

        /// The Prism logo and the bar over the game's loads (PrismLib.UI's LoadBar), a switch each. Bridges copy both
        /// into LoadBar every frame. Never set, each is on when Sapphire is installed: the bar came from there.
        public const string LoadingLogoKey = "load.logo", LoadingBarKey = "load.bar";
        public static bool LoadingLogo { get { return Config.GetBool(LoadingLogoKey, HasSapphire); } }
        public static bool LoadingBar { get { return Config.GetBool(LoadingBarKey, HasSapphire); } }

        private static bool HasSapphire { get { Version v; return IsLoaded("Sapphire", out v); } }

        private static bool _ownDescribed;

        private static void DescribeOwnSettings()
        {
            lock (_lock) { if (_ownDescribed) return; _ownDescribed = true; }
            var own = new List<SettingEntry>
            {
                new SettingEntry
                {
                    Id = FpsKey, Kind = SettingKind.Bool, Label = "Show FPS", Page = "General",
                    Tooltip = "Frame rate in the bottom-right corner, for every Prism mod",
                    Keywords = new[] { "fps", "frame rate", "framerate", "performance" },
                    Order = int.MinValue,
                    Get = () => Config.GetBool(FpsKey),
                    Set = v => Config.SetBool(FpsKey, Convert.ToBoolean(v)),
                },
                new SettingEntry
                {
                    Id = AnimKey, Kind = SettingKind.Int, Label = "Animation duration (ms)", Page = "General", Group = "Animation",
                    Tooltip = "Length of a standard transition in every Prism window. 0 turns animation off.",
                    Keywords = new[] { "animation", "duration", "speed", "motion", "transition", "ms" },
                    Order = int.MinValue + 1, Min = 0, Max = 400,
                    Get = () => AnimDuration,
                    Set = v => Config.Set(AnimKey, ((int)Math.Max(0, Math.Min(400, Convert.ToDouble(v, CultureInfo.InvariantCulture)))).ToString(CultureInfo.InvariantCulture)),
                },
                new SettingEntry
                {
                    Id = SmoothKey, Kind = SettingKind.Bool, Label = "Smooth scrolling", Page = "General", Group = "Animation",
                    Tooltip = "Glide to where the mouse wheel sends you instead of jumping, in every Prism window.",
                    Keywords = new[] { "smooth", "scroll", "scrolling", "wheel", "glide", "animation" },
                    Order = int.MinValue + 2,
                    Get = () => SmoothScroll,
                    Set = v => Config.SetBool(SmoothKey, Convert.ToBoolean(v)),
                },
                new SettingEntry
                {
                    Id = RestartKey, Kind = SettingKind.Enum, Label = "After a mod update", Page = "General", Group = "Updates",
                    Tooltip = "What to do once a Prism mod has installed an update",
                    Keywords = new[] { "restart", "update", "relaunch", "remember" },
                    Order = int.MinValue + 3,
                    Options = new[] { "Ask", "Restart now", "Restart later" },
                    Get = () => GetRestartChoice(),
                    Set = v => Config.Set(RestartKey, Convert.ToInt32(v).ToString()),
                },
                new SettingEntry
                {
                    Id = WindowSizesKey, Kind = SettingKind.Text, Label = "Extra window sizes", Page = "Screen", Group = "Window",
                    Tooltip = "Added to the game's Resolution setting when they fit your screen. Add your own, like 2880x1620, or clear this for none. 16:9 sizes suit YouTube.",
                    Keywords = new[] { "resolution", "window", "size", "16:9", "record", "youtube", "obs" },
                    Order = int.MinValue + 4,
                    Get = () => Config.Get(WindowSizesKey, WindowSizesDefault),
                    Set = v => Config.Set(WindowSizesKey, Convert.ToString(v, CultureInfo.InvariantCulture)),
                },
                new SettingEntry
                {
                    Id = WindowRatioKey, Kind = SettingKind.Enum, Label = "Aspect ratio", Page = "Screen", Group = "Window",
                    Tooltip = "Lists only sizes of this shape in the game's Resolution setting. The size in use always stays listed.",
                    Keywords = new[] { "resolution", "window", "filter", "shape", "widescreen", "ultrawide", "16:9" },
                    Order = int.MinValue + 5,
                    Options = Ratios,
                    Get = () => Math.Max(0, Array.IndexOf(Ratios, Config.Get(WindowRatioKey))),
                    Set = v => { int i = Convert.ToInt32(v); Config.Set(WindowRatioKey, i > 0 && i < Ratios.Length ? Ratios[i] : ""); },
                },
            };
            own.Add(Shortcut(Keys.SettingsWindow, "Alt+P", "Prism settings", "Opens this window.", 8));
            own.Add(Shortcut(Keys.DebugWindow, "Alt+D", "Prism debug window", "Opens the window with every Prism mod's log.", 9));
            // LoadBar draws on a Mac only, so elsewhere its switches would do nothing.
            if (System.IO.Directory.Exists("/System/Library/CoreServices"))
            {
                own.Add(new SettingEntry
                {
                    Id = LoadingLogoKey, Kind = SettingKind.Bool, Label = "Prism logo", Page = "Screen", Group = "Loading screen",
                    Tooltip = "Shows the Prism logo while a level opens or closes.",
                    Keywords = new[] { "loading", "load", "logo", "screen" },
                    Order = int.MinValue + 6,
                    Get = () => LoadingLogo,
                    Set = v => Config.SetBool(LoadingLogoKey, Convert.ToBoolean(v)),
                });
                own.Add(new SettingEntry
                {
                    Id = LoadingBarKey, Kind = SettingKind.Bool, Label = "Loading bar", Page = "Screen", Group = "Loading screen",
                    Tooltip = "Shows a bar that fills while a level opens or closes.",
                    Keywords = new[] { "loading", "load", "bar", "progress", "screen" },
                    Order = int.MinValue + 7,
                    Get = () => LoadingBar,
                    Set = v => Config.SetBool(LoadingBarKey, Convert.ToBoolean(v)),
                });
            }
            Settings.Register(new ModHandle("PrismLib", Version), own);
        }

        private static SettingEntry Shortcut(string slot, string preset, string label, string tip, int order) => new SettingEntry
        {
            Id = slot, Kind = SettingKind.Shortcut, Label = label, Page = "Shortcuts",   // every mod puts its menu's here
            Tooltip = tip + " Click, then press a key together with Ctrl, Alt or Cmd, or one of F1 to F15.",
            Keywords = new[] { "shortcut", "hotkey", "key", "keybind" },
            Order = int.MinValue + order,
            Get = () => Config.Get(slot, preset),
            Set = v => Keys.Choose(slot, Convert.ToString(v, CultureInfo.InvariantCulture)),
        };

        // Bridges read the key through Config themselves, so they also work against a 0.3.9 install.
        private static int GetRestartChoice()
        {
            int v;
            return int.TryParse(Config.Get(RestartKey), out v) && v >= 0 && v <= 2 ? v : 0;
        }

        /// Is another Prism mod present, and which version? Replaces each mod's own reflection probe.
        public static bool IsLoaded(string id, out Version version)
        {
            lock (_lock)
            {
                ModHandle h;
                if (_mods.TryGetValue(id, out h)) { version = h.Version; return true; }
                version = null;
                return false;
            }
        }

        /* Whether any mod's own UI is under the pointer.

           A mod cannot see another mod's panels, and the editor's scroll-zoom has to stand down for
           all of them, not just for the ones drawn by PrismLib. Each mod reports for itself; the
           editor asks once. Pull, not push, so a mod that is mid-teardown answers false rather
           than leaving a stale flag set. */
        private static readonly Dictionary<string, Func<bool>> _pointerOverUi =
            new Dictionary<string, Func<bool>>(StringComparer.OrdinalIgnoreCase);

        internal static void SetPointerOverUi(string modId, Func<bool> probe)
        {
            lock (_lock)
            {
                if (probe == null) _pointerOverUi.Remove(modId);
                else _pointerOverUi[modId] = probe;
            }
        }

        /// True when ANY registered mod says the pointer is over its own interface.
        public static bool PointerOverModUi()
        {
            List<Func<bool>> probes;
            lock (_lock) probes = new List<Func<bool>>(_pointerOverUi.Values);
            foreach (var p in probes)
            {
                try { if (p()) return true; }
                catch { }
            }
            return false;
        }

        public static IEnumerable<string> LoadedMods
        {
            get { lock (_lock) return new List<string>(_mods.Keys); }
        }
    }

    /// A registered mod. Claims and key bindings are taken through this so every entry has an owner.
    public sealed class ModHandle
    {
        public string Id { get; }
        public Version Version { get; }

        internal ModHandle(string id, Version version) { Id = id; Version = version; }

        public Claim ClaimState(StateKey key, string reason = null) => Claims.Take(this, key, reason);
        public bool OwnsState(StateKey key) => Claims.OwnerOf(key) == Id;
        public KeyBinding BindKey(string id, int keyCode, KeyMods mods, string label) => Keys.Register(this, id, keyCode, mods, label);
        public void DescribeSettings(IEnumerable<SettingEntry> entries) => Settings.Register(this, entries);

        /// Offer this mod's movable elements to the shared layout editor. Replaces the previous list.
        public void DescribeLayout(IEnumerable<LayoutTarget> targets) => Layout.Register(this, targets);

        /// Report whether the pointer is over this mod's own UI, so others can stand down.
        public void ReportPointerOverUi(Func<bool> probe) => Prism.SetPointerOverUi(Id, probe);

        /// Offer this mod's log to the shared debug view. tail returns the most recent lines.
        public void AddLog(string name, Func<IEnumerable<string>> tail, string path = null, Action clear = null)
            => Diagnostics.AddLog(this, name, tail, path, clear);

        /// Offer named values — level, player, save state — to the shared debug view.
        public void AddFields(string name, Func<IEnumerable<KeyValuePair<string, string>>> read)
            => Diagnostics.AddFields(this, name, read);

        public override string ToString() => Id + " " + Version;
    }
}
