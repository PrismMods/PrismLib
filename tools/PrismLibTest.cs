using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PrismLib;
using PrismLib.UI.Toolkit;

// Offline check for the arbitration rules. The game cannot be scripted, so this is where the
// claim/key/search logic is allowed to fail loudly.
//   mcs -r:PrismLib/bin/Release/PrismLib.dll -out:/tmp/t.exe tools/PrismLibTest.cs && mono /tmp/t.exe
#pragma warning disable 618   // PrismLib.Search is obsolete for callers, still pinned here for the bridges that use it
static class PrismLibTest
{
    static int _fail;

    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what);
        if (!ok) _fail++;
    }

    static int Main()
    {
        Prism.Log = _ => { };
        var b = Prism.Register("Topaz", new Version(2, 3, 0));
        bool loadingAlone = Prism.LoadingLogo || Prism.LoadingBar;
        var a = Prism.Register("Sapphire", new Version(1, 0, 0));
        bool loadingWithSapphire = Prism.LoadingLogo && Prism.LoadingBar;

        Console.WriteLine("restart under Celestine");
        string why;
        Check(!LoaderRestart.Try(new[] { typeof(string).Assembly }, out why), "another loader, or a Celestine without the entry point: PrismLib restarts itself");
        var celestine = new[] { typeof(string).Assembly, typeof(PrismLibTest).Assembly };
        Check(LoaderRestart.Try(celestine, out why) && why == null && Celestine.GameRestart.Calls == 1, "Celestine restarts the game, called once");
        Celestine.GameRestart.Error = "no launcher";
        Check(LoaderRestart.Try(celestine, out why) && why == "no launcher", "its reason comes back, and Steam isn't tried instead");
        Celestine.GameRestart.Throw = true;
        Check(LoaderRestart.Try(celestine, out why) && why == "broken", "a throw is a reason too");

        Console.WriteLine("registry");
        Check(ReferenceEquals(a, Prism.Register("Sapphire", new Version(9, 9, 9))), "re-registering returns the same handle");
        Version v;
        Check(Prism.IsLoaded("topaz", out v) && v == new Version(2, 3, 0), "IsLoaded is case-insensitive and reports the version");
        Check(!Prism.IsLoaded("Quartz", out v) && v == null, "an absent mod reports false");

        Console.WriteLine("PrismLib's own settings");
        bool fpsListed = false, fpsFirst = false, first = true;
        foreach (var kv in Settings.Search(""))
        {
            if (kv.Value.Id == Prism.FpsKey) { fpsListed = kv.Key == "PrismLib"; fpsFirst = first; }
            first = false;
        }
        Check(fpsListed, "the FPS setting is described, owned by PrismLib");
        Check(fpsFirst, "it comes before every mod's settings");
        Check(!Prism.IsLoaded("PrismLib", out v), "PrismLib's own handle is not listed as a loaded mod");
        bool found = false;
        foreach (var kv in Settings.Search("fps")) if (kv.Value.Id == Prism.FpsKey) found = true;
        Check(found, "searching 'fps' finds it");
        found = false;
        foreach (var kv in Settings.Search("restart")) if (kv.Value.Id == Prism.RestartKey) found = kv.Key == "PrismLib" && Convert.ToInt32(kv.Value.Get()) == 0;
        Check(found, "the restart choice is PrismLib's and defaults to Ask");

        Console.WriteLine("animation duration");
        string wasAnim = Config.Get(Prism.AnimKey);
        string[] animIn = { "", "200", "-50", "100000", "fast", "120.5", "99999999999", "-99999999999" };
        int[] animWant = { 120, 200, 0, 400, 120, 120, 400, 0 };
        for (int i = 0; i < animIn.Length; i++) { Config.Set(Prism.AnimKey, animIn[i]); Check(Prism.AnimDuration == animWant[i], "anim.duration '" + animIn[i] + "' reads " + animWant[i]); }
        var order = new List<string>(); SettingEntry anim = null;
        foreach (var kv in Settings.Search("")) { order.Add(kv.Value.Id); if (kv.Value.Id == Prism.AnimKey && kv.Key == "PrismLib") anim = kv.Value; }
        Check(anim != null && anim.Kind == SettingKind.Int && anim.Min == 0 && anim.Max == 400, "the animation setting is PrismLib's Int, 0-400");
        Check(anim != null && anim.Group == "Animation", "it sits in the Animation group");
        Check(order.IndexOf(Prism.FpsKey) < order.IndexOf(Prism.AnimKey) && order.IndexOf(Prism.AnimKey) < order.IndexOf(Prism.RestartKey), "it comes after fps.show and before update.restart");
        found = false;
        foreach (var kv in Settings.Search("animation")) if (kv.Value.Id == Prism.AnimKey) found = true;
        Check(found, "searching 'animation' finds it");
        anim.Set(9999); Check(Config.Get(Prism.AnimKey) == "400", "setting 9999 stores 400");
        anim.Set(250); Check(Prism.AnimDuration == 250, "setting 250 reads 250");
        bool threw = false;
        try { anim.Set(1e30); anim.Set(-1e30); anim.Set(long.MaxValue); } catch (Exception) { threw = true; }
        Check(!threw, "setting a huge number does not throw");
        anim.Set(1e30); Check(Config.Get(Prism.AnimKey) == "400", "setting 1e30 stores 400");
        anim.Set(-1e30); Check(Config.Get(Prism.AnimKey) == "0", "setting -1e30 stores 0");
        Config.Set(Prism.AnimKey, "120");
        for (int i = 0; i < 1000; i++) { int w = Prism.AnimDuration; }
        long mem0 = GC.GetTotalMemory(false);
        int sink = 0;
        for (int i = 0; i < 300000; i++) sink += Prism.AnimDuration;
        long grew = GC.GetTotalMemory(false) - mem0;
        Check(sink == 120 * 300000 && grew < 4096, "reading AnimDuration allocates nothing (" + grew + " bytes over 300000 reads)");
        Words.Language = () => "ko";
        Check(Words.Own(anim.Tooltip) == "모든 Prism 창의 기본 전환 길이입니다. 0이면 애니메이션이 꺼집니다.", "the animation tooltip has its Korean string");
        Check(Words.Own("Animation") == "애니메이션", "the Animation group has its Korean name");
        Words.Language = null;
        Config.Set(Prism.AnimKey, wasAnim ?? "120");

        Console.WriteLine("smooth scrolling");
        // Config has no way to remove a key, so "missing" drops it from Config's cache; the file is put back after.
        string cfg = Config.FilePath, wasSmooth = Config.Get(Prism.SmoothKey);
        byte[] wasCfg = cfg != null && File.Exists(cfg) ? File.ReadAllBytes(cfg) : null;
        var cache = typeof(Config).GetField("_values", BindingFlags.NonPublic | BindingFlags.Static);
        string[] smoothIn = { null, "", "1", "0", "true", "False", "garbage", " 0 " };
        bool[] smoothWant = { true, true, true, false, true, false, true, false };
        for (int i = 0; i < smoothIn.Length; i++)
        {
            if (smoothIn[i] == null) ((Dictionary<string, string>)cache.GetValue(null)).Remove(Prism.SmoothKey);
            else Config.Set(Prism.SmoothKey, smoothIn[i]);
            Check(Prism.SmoothScroll == smoothWant[i], "scroll.smooth " + (smoothIn[i] == null ? "missing" : "'" + smoothIn[i] + "'") + " reads " + (smoothWant[i] ? "on" : "off"));
        }
        SettingEntry smooth = null; var groups = new List<string>(); order.Clear();
        foreach (var kv in Settings.Search(""))
        {
            order.Add(kv.Value.Id);
            if (kv.Key == "PrismLib") groups.Add(kv.Value.Group);
            if (kv.Value.Id == Prism.SmoothKey && kv.Key == "PrismLib") smooth = kv.Value;
        }
        Check(smooth != null && smooth.Kind == SettingKind.Bool && smooth.Page == "General" && smooth.Group == "Animation", "smooth scrolling is PrismLib's Bool, on page General in group Animation");
        Check(order.IndexOf(Prism.AnimKey) < order.IndexOf(Prism.SmoothKey) && order.IndexOf(Prism.SmoothKey) < order.IndexOf(Prism.RestartKey), "it comes after anim.duration and before update.restart");
        bool onMac = Directory.Exists("/System/Library/CoreServices");   // LoadBar's two switches are a Mac's alone
        Check(string.Join(",", groups.ToArray()) == ",Animation,Animation,Updates,Window,Window" + (onMac ? ",Loading screen,Loading screen" : "") + ",,", "PrismLib's rows read Show FPS, Animation, Updates, Window, Loading screen and the two shortcuts; the first and the last have no heading");
        foreach (var q in new[] { "smooth", "scroll" })
        {
            found = false;
            foreach (var kv in Settings.Search(q)) if (kv.Value.Id == Prism.SmoothKey) found = true;
            Check(found, "searching '" + q + "' finds it");
        }
        if (smooth != null) smooth.Set(false);
        Check(smooth != null && Config.Get(Prism.SmoothKey) == "0" && !(bool)smooth.Get(), "Set(false) stores \"0\" and reads off");
        if (smooth != null) smooth.Set(true);
        Check(smooth != null && Config.Get(Prism.SmoothKey) == "1" && (bool)smooth.Get(), "Set(true) stores \"1\" and reads on");
        Words.Language = () => "ko";
        Check(smooth != null && Words.Own(smooth.Label) == "부드러운 스크롤", "the smooth scrolling label has its Korean string");
        Check(smooth != null && Words.Own(smooth.Tooltip) == "마우스 휠로 스크롤할 때 모든 Prism 창에서 바로 건너뛰지 않고 부드럽게 움직입니다.", "...and its tooltip");
        Check(smooth != null && Words.Own(smooth.Group) == "애니메이션", "...and its group");
        Words.Language = null;

        Console.WriteLine("loading screen");
        Check(!loadingAlone, "never set and without Sapphire, neither the logo nor the bar shows");
        Check(loadingWithSapphire, "never set and with Sapphire, both do");
        SettingEntry loadLogo = null, loadBar = null; order.Clear();
        foreach (var kv in Settings.Search(""))
        {
            order.Add(kv.Value.Id);
            if (kv.Value.Id == Prism.LoadingLogoKey && kv.Key == "PrismLib") loadLogo = kv.Value;
            if (kv.Value.Id == Prism.LoadingBarKey && kv.Key == "PrismLib") loadBar = kv.Value;
        }
        if (onMac)
        {
            Check(loadLogo != null && loadBar != null && loadLogo.Kind == SettingKind.Bool && loadBar.Kind == SettingKind.Bool && loadLogo.Page == "Screen" && loadLogo.Group == loadBar.Group, "on a Mac each has a switch, in one group");
            Check(order.IndexOf(Prism.WindowRatioKey) < order.IndexOf(Prism.LoadingLogoKey), "they come after window.ratio");
            loadLogo.Set(false);
            Check(!Prism.LoadingLogo && Prism.LoadingBar && !(bool)loadLogo.Get() && (bool)loadBar.Get(), "the logo goes off alone");
            loadBar.Set(false); loadLogo.Set(true);
            Check(Prism.LoadingLogo && !Prism.LoadingBar, "and so does the bar");
            loadLogo.Set(false);
            Check(!Prism.LoadingLogo && !Prism.LoadingBar, "or both, Sapphire or not");
            Words.Language = () => "ko";
            Check(new[] { loadLogo.Label, loadLogo.Tooltip, loadBar.Label, loadBar.Tooltip, loadLogo.Group }.All(t => Words.Own(t) != t), "their texts have Korean strings");
            Words.Language = null;
            foreach (var key in new[] { Prism.LoadingLogoKey, Prism.LoadingBarKey }) ((Dictionary<string, string>)cache.GetValue(null)).Remove(key);
        }
        else Check(loadLogo == null && loadBar == null, "elsewhere there is nothing to switch");

        Console.WriteLine("how long a load should take");
        string timesFile = Path.Combine(Path.GetTempPath(), "prismlib-load-times-" + Guid.NewGuid().ToString("N") + ".txt");
        var times = new LoadTimes(timesFile);
        Check(times.Expect("open", "a.adofai", 4 << 20) == LoadTimes.Guess, "nothing known: a guess");
        times.Learn("open", "a.adofai", 4 << 20, 2f);
        Check(times.Expect("open", "a.adofai", 4 << 20) == 2f, "the same level: as long as last time");
        Check(times.Expect("open", "b.adofai", 8 << 20) == 4f, "another level: by its size, at the last one's speed");
        Check(times.Expect("open", "c.adofai", 1) == 0.5f, "a tiny one still gets half a second");
        Check(times.Expect("open", null, 0) == 2f && times.Expect("scnLevelSelect", null, 0) == LoadTimes.Guess, "no level: as the last of its kind");
        Check(new LoadTimes(timesFile).Expect("open", "a.adofai", 0) == 2f, "kept on disk");
        File.WriteAllText(timesFile, "no tab\nopen|a.adofai\tx\nopen|d.adofai\t1.5\n");
        Check(new LoadTimes(timesFile).Expect("open", "d.adofai", 0) == 1.5f && new LoadTimes(timesFile).Expect("open", "a.adofai", 0) == LoadTimes.Guess, "a broken line is skipped");
        File.Delete(timesFile);
        new LoadTimes(null).Learn("open", "a.adofai", 0, 1f);   // no folder: learned for this run only, and nothing thrown

        Console.WriteLine("extra window sizes");
        ((Dictionary<string, string>)cache.GetValue(null)).Remove(Prism.WindowSizesKey);
        SettingEntry win = null; order.Clear();
        foreach (var kv in Settings.Search("")) { order.Add(kv.Value.Id); if (kv.Value.Id == Prism.WindowSizesKey && kv.Key == "PrismLib") win = kv.Value; }
        Check(win != null && win.Kind == SettingKind.Text && win.Page == "Screen", "extra window sizes is PrismLib's Text, on page Screen");
        Check(order.IndexOf(Prism.RestartKey) < order.IndexOf(Prism.WindowSizesKey), "it comes after update.restart");
        Check(win != null && Prism.WindowSizesDefault == WindowSizeMath.Default && (string)win.Get() == Prism.WindowSizesDefault, "never set, it shows the sizes PrismLib.UI falls back to");
        if (win != null) win.Set("2880x1620");
        Check(win != null && (string)win.Get() == "2880x1620", "a list the player typed reads back");
        if (win != null) win.Set("");
        cache.SetValue(null, null);   // as after a restart
        Check(win != null && (string)win.Get() == "" && Config.Get(Prism.WindowSizesKey) == "", "cleared stays cleared after a restart, not back to the default");
        ((Dictionary<string, string>)cache.GetValue(null)).Remove(Prism.WindowRatioKey);
        SettingEntry shape = null; order.Clear();
        foreach (var kv in Settings.Search("")) { order.Add(kv.Value.Id); if (kv.Value.Id == Prism.WindowRatioKey && kv.Key == "PrismLib") shape = kv.Value; }
        Check(shape != null && shape.Kind == SettingKind.Enum && shape.Page == "Screen" && shape.Group == "Window", "aspect ratio is PrismLib's Enum, in the Window group");
        Check(order.IndexOf(Prism.WindowSizesKey) >= 0 && order.IndexOf(Prism.WindowSizesKey) < order.IndexOf(Prism.WindowRatioKey), "it comes after window.sizes");
        Check(shape != null && (int)shape.Get() == 0 && WindowSizeMath.Shown(1512, 982, Config.Get(Prism.WindowRatioKey)), "never set, it lists every shape");
        bool ratiosRead = shape != null;
        for (int i = 1; shape != null && i < shape.Options.Length; i++)
        {
            shape.Set(i);
            ratiosRead &= (int)shape.Get() == i && Config.Get(Prism.WindowRatioKey) == shape.Options[i] && !WindowSizeMath.Shown(1000, 1000, shape.Options[i]);
        }
        Check(ratiosRead && shape.Options.Length == 5, "each ratio is stored as written, reads back, and filters");
        if (shape != null) shape.Set(0);
        Check(shape != null && (int)shape.Get() == 0 && WindowSizeMath.Shown(1512, 982, Config.Get(Prism.WindowRatioKey)), "back to All lists every shape");
        Config.Set(Prism.WindowRatioKey, "5:4");
        Check(shape != null && (int)shape.Get() == 0, "a ratio the row does not offer shows as All");
        Config.Set(Prism.WindowRatioKey, "");
        Words.Language = () => "ko";
        Check(shape != null && Words.Own(shape.Label) != shape.Label && Words.Own(shape.Tooltip) != shape.Tooltip && Words.Own(shape.Options[0]) != shape.Options[0], "aspect ratio, its tooltip and All have Korean strings");
        Words.Language = null;
        foreach (var q in new[] { "resolution", "16:9", "youtube" })
        {
            found = false;
            foreach (var kv in Settings.Search(q)) if (kv.Value.Id == Prism.WindowSizesKey) found = true;
            Check(found, "searching '" + q + "' finds it");
        }
        Words.Language = () => "ko";
        Check(win != null && Words.Own(win.Label) != win.Label && Words.Own(win.Tooltip) != win.Tooltip && Words.Own(win.Group) != win.Group, "its label, tooltip and group have Korean strings");
        Words.Language = null;
        if (wasCfg != null) File.WriteAllBytes(cfg, wasCfg); else if (cfg != null) File.Delete(cfg);
        cache.SetValue(null, null);   // reloads from the file on the next read
        Check(Config.Get(Prism.SmoothKey) == wasSmooth, "the config is put back as it was, a missing key still missing");

        Console.WriteLine("claims");
        string denied = null;
        Claims.Denied += (asker, key, owner) => denied = asker + "/" + key + "/" + owner;
        var c1 = a.ClaimState(StateKey.Autoplay, "toggle");
        Check(c1 != null, "a free key is granted");
        Check(b.ClaimState(StateKey.Autoplay, "trainer") == null, "a held key is denied to the second asker");
        Check(denied == "Topaz/Autoplay/Sapphire", "the denial names asker, key and owner");
        Check(a.ClaimState(StateKey.Autoplay, "again") != null, "the owner may re-claim what it holds");
        Check(a.OwnsState(StateKey.Autoplay) && !b.OwnsState(StateKey.Autoplay), "OwnsState follows the owner");
        c1.Release();
        c1.Release();                                                   // releasing twice must not free someone else's later claim
        Check(Claims.OwnerOf(StateKey.Autoplay) == null, "release frees the key");
        var c2 = b.ClaimState(StateKey.Autoplay, "trainer");
        Check(c2 != null && Claims.OwnerOf(StateKey.Autoplay) == "Topaz", "the key is grantable again after release");
        c1.Release();
        Check(Claims.OwnerOf(StateKey.Autoplay) == "Topaz", "a stale Claim cannot release the new owner's key");
        using (a.ClaimState(StateKey.EditorCamera, "path preview")) { }
        Check(Claims.OwnerOf(StateKey.EditorCamera) == null, "using() releases on scope exit");
        a.ClaimState(StateKey.PathLock, "lock");
        a.ClaimState(StateKey.EditorHud, "hide");
        Claims.ReleaseAll("Sapphire");
        Check(Claims.OwnerOf(StateKey.PathLock) == null && Claims.OwnerOf(StateKey.EditorHud) == null, "ReleaseAll drops every key one mod held");
        Check(Claims.OwnerOf(StateKey.Autoplay) == "Topaz", "ReleaseAll leaves other mods alone");

        Check(Claims.OwnerOf(StateKey.InputCapture) == null, "nobody holds the keyboard by default");
        using (b.ClaimState(StateKey.InputCapture, "panel open"))
            Check(Claims.OwnerOf(StateKey.InputCapture) == "Topaz" && !a.OwnsState(StateKey.InputCapture),
                  "a keyboard grab is visible to the mod that must stand down");

        /* The debug window aggregates EVERY mod's sources, so a second copy would show the same
           text twice. Both mods poll the same hotkey; the claim decides which one draws. */
        var dbg = a.ClaimState(StateKey.DebugPanel, "hotkey");
        Check(dbg != null && b.ClaimState(StateKey.DebugPanel, "hotkey") == null,
              "only one mod can own the shared debug window");
        dbg.Release();
        Check(b.ClaimState(StateKey.DebugPanel, "hotkey") != null,
              "the other mod can take it once the owner is gone");
        Claims.ReleaseAll("Topaz");

        Console.WriteLine("keys");
        Keys.KeyName = i => "K" + i;
        KeyBinding clashA = null, clashB = null;
        Keys.Conflict += (n, o) => { clashA = n; clashB = o; };
        a.BindKey("pan", 97, KeyMods.None, "Pan");
        Check(clashA == null, "the first binding is not a conflict");
        b.BindKey("auto", 97, KeyMods.None, "Autoplay");
        Check(clashA != null && clashA.Owner == "Topaz" && clashB.Owner == "Sapphire", "an overlap reports newcomer and incumbent");
        clashA = null;
        a.BindKey("pan", 97, KeyMods.Shift, "Pan");                     // same id, rebound: replaces, no self-conflict
        Check(clashA == null, "a modifier makes it a different key");
        int n97 = 0;
        foreach (var k in Keys.Wanting(97, KeyMods.None, "Topaz")) n97++;
        Check(n97 == 0, "the rebind left nothing of Sapphire's on plain K97");
        int pairs = 0;
        foreach (var p in Keys.Conflicts()) pairs++;
        Check(pairs == 0, "Conflicts() is empty once the overlap is rebound");
        clashA = null;
        a.BindKey("DebugPanel", 100, KeyMods.Alt, "Debug"); b.BindKey("DebugPanel", 100, KeyMods.Alt, "Debug");
        a.BindKey("SettingsPanelPrism", 112, KeyMods.Alt, "Prism"); b.BindKey("SettingsPanelPrism", 112, KeyMods.Alt, "Prism");
        foreach (var p in Keys.Conflicts()) pairs++;
        Check(clashA == null && pairs == 0, "the shared windows' chords are not a conflict between mods");
        a.BindKey("SettingsPanel", 100, KeyMods.Alt, "Own menu");
        foreach (var p in Keys.Conflicts()) pairs++;
        Check(clashA != null && clashB.Owner == "Topaz" && pairs == 2, "another action on a shared chord still is");
        a.BindKey("SettingsPanel", 101, KeyMods.Alt, "Own menu");
        Check(a.BindKey("edit", 117, KeyMods.Ctrl | KeyMods.Alt, "Edit").ToString() == "Sapphire:edit [Ctrl+Alt+K117]", "ToString spells the modifiers via KeyName");

        // The windows' shortcuts are the player's to change: one choice under one name for the shared ones, one per mod for its own.
        byte[] wasKeys = cfg != null && File.Exists(cfg) ? File.ReadAllBytes(cfg) : null;
        SettingEntry keyPrism = null, keyDebug = null;
        foreach (var kv in Settings.Search(""))
            if (kv.Key == "PrismLib") { if (kv.Value.Id == Keys.SettingsWindow) keyPrism = kv.Value; if (kv.Value.Id == Keys.DebugWindow) keyDebug = kv.Value; }
        Check(keyPrism != null && keyDebug != null && keyPrism.Kind == SettingKind.Shortcut && keyDebug.Kind == SettingKind.Shortcut && keyPrism.Page == "Shortcuts" && keyDebug.Page == "Shortcuts", "each shared window's shortcut is a setting, on page Shortcuts");
        Check((string)keyPrism.Get() == "Alt+P" && (string)keyDebug.Get() == "Alt+D", "Alt+P and Alt+D until one is chosen");
        Func<string, string, string> bound = (owner, id) => { foreach (var k in Keys.All) if (k.Owner == owner && k.Id == id) return k.Mods + " " + k.KeyCode; return null; };
        keyPrism.Set("Ctrl+Shift+K120");
        Check((string)keyPrism.Get() == "Ctrl+Shift+K120" && Config.Get(Keys.SettingsWindow) == "Ctrl+Shift+K120", "a chosen one is kept, modifiers and all");
        Check(bound("Topaz", "SettingsPanelPrism") == "Shift, Ctrl 120" && bound("Sapphire", "SettingsPanelPrism") == "Shift, Ctrl 120", "and every mod's binding of it follows");
        a.BindKey("SettingsPanelPrism", 112, KeyMods.Alt, "Prism");
        Check(bound("Sapphire", "SettingsPanelPrism") == "Shift, Ctrl 120", "a mod that binds its default later gets the chosen one");
        Check(!Keys.Choose(Keys.SettingsWindow, "K121") && !Keys.Choose(Keys.SettingsWindow, "Shift+K121") && Keys.Choose(Keys.SettingsWindow, "K286"), "a key alone would open it while typing, so only F1 to F15 may be alone");
        Check(!Keys.Choose(Keys.SettingsWindow, "Alt+Nothing") && !Keys.Choose(Keys.SettingsWindow, "") && !Keys.Choose(Keys.SettingsWindow, null) && !Keys.Choose(Keys.SettingsWindow, "Alt+") && (string)keyPrism.Get() == "K286", "what is no shortcut changes nothing");
        Check(!Keys.Choose(Keys.SettingsWindow, "Alt+K100") && !Keys.Choose(Keys.SettingsWindow, "Alt+K101"), "nor does one the debug window or a mod's menu has");
        Check(Keys.Choose("keys.Sapphire.SettingsPanel", "Cmd+K101") && bound("Sapphire", "SettingsPanel") == "Cmd 101" && Keys.Choose("keys.Sapphire.SettingsPanel", "Cmd+K101"), "a mod's own menu has its own choice, which it may keep");
        Check(Keys.Choose(Keys.SettingsWindow, "Alt+K112"), "back to Alt+P");
        Check(Keys.Choose("keys.Sapphire.SettingsPanel", "Alt+K101"), "and Alt+E");
        Words.Language = () => "ko";
        Check(new[] { keyPrism.Label, keyPrism.Tooltip, keyDebug.Label, keyDebug.Tooltip, "General", "Screen", keyPrism.Page }.All(t => Words.Own(t) != t), "their texts have Korean strings");
        Words.Language = null;
        foreach (var key in new[] { Keys.SettingsWindow, Keys.DebugWindow, "keys.Sapphire.SettingsPanel" }) ((Dictionary<string, string>)cache.GetValue(null)).Remove(key);
        if (wasKeys != null) File.WriteAllBytes(cfg, wasKeys);

        Console.WriteLine("search");
        Check(Search.Score("Effective BPM", "Effective BPM") == 0, "an exact hit scores best");
        Check(Search.Score("Effective BPM", "eff") < Search.Score("Effective BPM", "bpm"),
              "a prefix beats a hit in the middle");
        Check(Search.Score("Grid snap", "snap") < Search.Score("Gridsnap", "snap"),
              "a word start beats mid-word");
        Check(Search.Score("Effective BPM", "efbpm") > Search.Score("Effective BPM", "bpm"),
              "a scattered subsequence ranks below a real substring");
        Check(Search.Matches("Effective BPM", "efbpm"), "subsequence matches out of contiguity");
        Check(!Search.Matches("Effective BPM", "zq"), "absent characters do not match");
        Check(Search.Score("anything", "") == 0 && Search.Matches("anything", null),
              "an empty query matches everything");
        Check(Search.Score("", "x") == Search.NoMatch, "an empty haystack matches nothing");
        Check(Search.ScoreAny("bpm", null, "Effective BPM", "x") != Search.NoMatch,
              "ScoreAny skips nulls and takes the best field");
        var ranked = Search.Rank(new[] { "Buffer Padding Mode", "Effective BPM", "bpm" }, "bpm", x => new[] { x });
        Check(ranked.Count == 3 && ranked[0] == "bpm", "Rank puts the exact hit first");
        Check(Search.Filter(new[] { "keep me", "drop", "me too" }, "me").Count == 2,
              "Filter keeps input order and drops non-matches");
        Check(Search.ScoreAny("key rain", "Note Rain", "Key Viewer") != Search.NoMatch,
              "query words may land in different fields");
        Check(Search.ScoreAny("rain", "Note Rain", "Key Viewer") < Search.ScoreAny("rain", "Scale", "Rain"),
              "a label hit outranks a context hit");
        Check(Search.Matches("Key Viewer", "keyviewer"), "spaces in the label do not count");
        Check(Search.Matches("Accent Color", "colour"), "a word answers to its alias");
        Check(Search.Matches("a -> b", "->"), "a punctuation-only query is a plain substring");
        var typo = Search.Rank(new[] { "Key Viewer", "Scale" }, "keyveiwer", x => new[] { x });
        Check(typo.Count == 1 && typo[0] == "Key Viewer", "Rank allows typos when nothing matches exactly");
        Check(!Search.Matches("Key Viewer", "keyveiwer"), "a per-item match never allows typos");
        var midWord = Search.Rank(new[] { "Brain", "Reverse Rain", "Rainbow" }, "rain", x => new[] { x });
        Check(midWord.Count == 3 && midWord[2] == "Brain", "a hit inside a word ranks below whole words and prefixes");

        // Quartz's settings-search cases, through the structured API it will call.
        Console.WriteLine("search (structured)");
        Check(First(Find("Key Rain")) == "Note Rain", "'Key Rain' finds Note Rain on the Key Viewer page");
        Check(First(Find("Keyviewer Rain")) == "Note Rain", "'Keyviewer Rain' ignores the missing space");
        Check(First(Find("kv scale")) == "Scale", "the kv alias reaches Key Viewer");
        Check(Find("key viewer size").Contains("Scale"), "size answers to scale");
        Check(First(Find("note rain")) == "Note Rain", "an exact label outranks rows that only share words");
        Check(!Find("Key Rain").Contains("Rain Offset Y"), "every word must land: 'key' is nowhere near Rain Offset Y");
        Check(First(Find("keyveiwer rain")) == "Note Rain", "a swapped pair is one typo");
        Check(First(Find("judgment font")) == "Judgement Popup Font", "the American spelling still finds Judgement");
        Check(First(Find("acent colr")) == "Accent Color", "one typo per short word");
        bool clean = true;
        foreach (var l in Find("rain")) if (!l.Contains("Rain") && l != "This Tabub Is Mine") clean = false;
        Check(clean, "an exact hit keeps typo matches out");
        Check(Find("xyzzy").Count == 0, "nonsense finds nothing");
        Check(Search.Rate(new Search.Query("cat"), new[] { new Search.Text("car") }, null, null, true) == 0,
              "three-letter words get no typo allowance");
        var tip = Find("pattern picture");
        Check(tip.Count == 1 && tip[0] == "This Tabub Is Mine", "tooltip text is searchable");
        var rain = Find("rain");
        Check(rain[rain.Count - 1] == "This Tabub Is Mine", "a tooltip-only hit ranks below every label hit");

        Console.WriteLine("settings");
        bool stored = false;
        a.DescribeSettings(new[] {
            new SettingEntry { Id = "editor.effectiveBpm", Kind = SettingKind.Bool, Label = "Effective BPM",
                               Page = "Features", Group = "Editor", Keywords = new[] { "tempo" },
                               Get = () => stored, Set = x => stored = (bool)x },
            new SettingEntry { Id = "editor.gridSnap", Kind = SettingKind.Float, Label = "Grid snap",
                               Page = "Features", Group = "Editor", Order = 1, Get = () => 0.5 },
            new SettingEntry { Id = "broken", Get = null },             // no getter: unrenderable, dropped
        });
        b.DescribeSettings(new[] {
            new SettingEntry { Id = "ui.scale", Kind = SettingKind.Float, Label = "UI scale", Get = () => 1.0 },
        });
        Check(Count(Settings.Of("Sapphire")) == 2, "an entry without a getter is dropped");
        Check(Count(Settings.Search(null)) == (onMac ? 13 : 11), "an empty query returns everything from every mod (and PrismLib's own)");
        var hits = new List<KeyValuePair<string, SettingEntry>>(Settings.Search("bpm"));
        Check(hits.Count == 1 && hits[0].Key == "Sapphire", "search finds one setting and names its owner");
        Check(Count(Settings.Search("tempo")) == 1, "a keyword matches when the label does not");
        hits = new List<KeyValuePair<string, SettingEntry>>(Settings.Search("scale"));
        Check(hits.Count > 0 && hits[0].Key == "Topaz" && hits[0].Value.Id == "ui.scale", "search spans mods, the word itself ahead of its synonym \"size\"");
        hits = new List<KeyValuePair<string, SettingEntry>>(Settings.Search("editor"));
        Check(hits.Count == 2 && hits[0].Value.Id == "editor.effectiveBpm", "an id hit outranks a group hit");
        hits[0].Value.Set(true);
        Check(stored && (bool)hits[0].Value.Get(), "Get/Set round-trip through the owning mod");
        a.DescribeSettings(new SettingEntry[0]);
        Check(Count(Settings.Of("Sapphire")) == 0 && Count(Settings.Search(null)) == (onMac ? 11 : 9), "re-describing replaces only that mod's entries");

        Console.WriteLine("guards");
        Check(Guards.Major("2.9.8") == 2 && Guards.Major("3.4.0") == 3 && Guards.Major("10.1") == 10, "Major reads the leading integer");
        Check(Guards.Major("") == -1 && Guards.Major(null) == -1 && Guards.Major("v3") == -1, "no leading digit is -1");

        Console.WriteLine("diagnostics");
        int reads = 0;
        a.AddLog("SapphireLog", () => { reads++; return new[] { "one", "two" }; }, "/tmp/s.txt");
        b.AddLog("TopazLog", () => new[] { "x" }, null);
        a.AddFields("Level", () => new[] { new KeyValuePair<string, string>("bpm", "120") });
        Check(Count(Diagnostics.Logs) == 2 && Count(Diagnostics.Fields) == 1, "sources register per mod");
        Check(reads == 0, "a source is pulled, not pushed — nothing read until someone looks");
        foreach (var l in Diagnostics.Logs) if (l.Owner == "Sapphire") Count(l.Tail());
        Check(reads == 1, "reading a source calls its delegate");
        a.AddLog("SapphireLog", () => new[] { "replaced" }, null);
        Check(Count(Diagnostics.Logs) == 2, "re-registering one name replaces rather than duplicates");
        Diagnostics.Unregister("Sapphire");
        Check(Count(Diagnostics.Logs) == 1 && Count(Diagnostics.Fields) == 0, "a mod going away takes its sources");

        Console.WriteLine("layout");
        Func<float[]> box = () => new float[] { 100, 100, 50, 30 };
        Func<string, LayoutTarget> T = id => new LayoutTarget { Id = id, Label = id, GetBox = box, MoveTo = (x, y) => { }, GetScale = () => 1f, SetScale = s => { } };
        int changed = 0; Layout.Changed += () => changed++;
        a.DescribeLayout(new[] { T("cam"), T("hud") });
        b.DescribeLayout(new[] { T("cam") });
        var ids = new List<string>(); foreach (var kv in Layout.All()) ids.Add(kv.Key + ":" + kv.Value.Id);
        Check(string.Join(",", ids) == "Sapphire:cam,Sapphire:hud,Topaz:cam", "targets list in registration order, Ids scoped per owner");
        Check(changed == 2, "each DescribeLayout raises Changed once");
        a.DescribeLayout(new[] { T("cam") });
        ids.Clear(); foreach (var kv in Layout.All()) ids.Add(kv.Key + ":" + kv.Value.Id);
        Check(string.Join(",", ids) == "Topaz:cam,Sapphire:cam", "a second call replaces the mod's list");
        a.DescribeLayout(new[] { new LayoutTarget { Id = "x", GetBox = box }, new LayoutTarget { Id = "", GetBox = box, MoveTo = (x, y) => { }, GetScale = () => 1, SetScale = s => { } } });
        bool none = true; foreach (var kv in Layout.All()) if (kv.Key == "Sapphire") none = false;
        Check(none, "targets missing Id, GetBox, MoveTo, GetScale or SetScale are skipped");
        Layout.Unregister("Topaz");
        bool empty = true; foreach (var kv in Layout.All()) empty = false;
        Check(empty, "Unregister removes the owner's targets");
        int opens = 0; Layout.OpenRequested += () => opens++; Layout.RequestOpen();
        Check(opens == 1, "RequestOpen raises OpenRequested");
        string seenOwner = "unset"; Action look = () => seenOwner = Layout.RequestedOwner; Layout.OpenRequested += look;
        Layout.RequestOpen("Sapphire");
        Check(seenOwner == "Sapphire", "a request names the owner the host reads while it is raised");
        Layout.RequestOpen();
        Check(seenOwner == null, "a request naming no owner reads as null (All)");
        Layout.OpenRequested -= look;
        var lc = a.ClaimState(StateKey.LayoutEditor, "editor");
        Check(lc != null && b.ClaimState(StateKey.LayoutEditor, "editor") == null, "LayoutEditor is an ordinary first-come claim");
        lc.Release();
        Check((int)StateKey.LayoutEditor == (int)StateKey.DebugPanel + 1, "LayoutEditor is appended after DebugPanel");

        Console.WriteLine("layout math");
        Check(LayoutMath.SnapThreshold(2160) == 16f, "threshold scales with screen height");
        Check(LayoutMath.Snap(103, new float[] { 0, 100, 960 }, 8) == 100, "snaps to a guide within the threshold");
        Check(LayoutMath.Snap(109, new float[] { 0, 100, 960 }, 8) == 109, "leaves a value outside the threshold alone");
        Check(LayoutMath.ClosestAnchor(1800, 100, 1920, 1080) == 8, "bottom-right third is anchor 8");
        Check(LayoutMath.ClosestAnchor(960, 540, 1920, 1080) == 4, "middle is anchor 4");
        Check(LayoutMath.ClosestAnchor(10, 1070, 1920, 1080) == 0, "top-left third is anchor 0");
        var ap = LayoutMath.AnchorPoint(2, 1920, 1080); Check(ap[0] == 1920 && ap[1] == 1080, "anchor 2 is the top-right corner");
        ap = LayoutMath.AnchorPoint(7, 1920, 1080); Check(ap[0] == 960 && ap[1] == 0, "anchor 7 is the bottom centre");
        Check(LayoutMath.SnapRotation(87) == 90 && LayoutMath.SnapRotation(-3) == 0 && LayoutMath.SnapRotation(184) == 180, "rotation snaps within 5 degrees of a quarter turn");
        Check(LayoutMath.SnapRotation(80) == 80 && LayoutMath.SnapRotation(-90) == 270, "outside the window it is kept; results normalise into [0, 360)");
        var cr = LayoutMath.ClampCrop(new float[] { 0.7f, -0.2f, 0.6f, 0.1f });
        Check(Math.Abs(cr[0] - 0.7f) < 1e-5 && Math.Abs(cr[2] - 0.25f) < 1e-5, "left kept, right clamped so 5% stays visible");
        Check(cr[1] == 0f && Math.Abs(cr[3] - 0.1f) < 1e-5, "negative crop clamps to 0");

        Console.WriteLine("window sizes");
        Func<List<int[]>, string> sizes = l => string.Join(" ", l.Select(x => x[0] + "x" + x[1]).ToArray());
        var mac = new List<int[]> { new[] { 1920, 1200 }, new[] { 2560, 1600 }, new[] { 3024, 1890 } };
        Check(sizes(WindowSizeMath.Extra(mac, null, 3024, 1824)) == "1280x720 1920x1080 2560x1440", "a MacBook gets the 16:9 sizes that fit, not 4K");
        Check(sizes(WindowSizeMath.Extra(mac, null, 3840, 2160)) == "1280x720 1920x1080 2560x1440 3840x2160", "a size exactly as large as the screen fits");
        Check(WindowSizeMath.Extra(mac, null, 0, 0).Count == 0, "an unknown screen adds nothing");
        Check(WindowSizeMath.Extra(mac, "", 3024, 1824).Count == 0, "an empty list adds nothing");
        Check(sizes(WindowSizeMath.Extra(mac, "1920x1200, 1280x720, 1280x720", 3024, 1824)) == "1280x720", "a size the game lists, or one written twice, is not repeated");
        Check(sizes(WindowSizeMath.Parse("2880x1620, 2560 X 1440;1920\u00d71080")) == "2880x1620 2560x1440 1920x1080", "spaces, any separator, and x, X or \u00d7 all read");
        Check(sizes(WindowSizeMath.Parse("3024x1701, 853x480")) == "3024x1702 854x480", "an odd side rounds up, as a Retina window does");
        Check(sizes(WindowSizeMath.Parse("639x360, 640x359, 640x360")) == "640x360", "sizes the game would reset at startup are left out");
        Func<string, string, string> shown = (ratio, text) => sizes(WindowSizeMath.Parse(text).FindAll(s => WindowSizeMath.Shown(s[0], s[1], ratio)));
        Check(shown("16:9", "1920x1080, 1366x768, 3024x1702, 2560x1600, 2048x1330") == "1920x1080 1366x768 3024x1702", "16:9 lists 16:9 sizes, the slightly off ones too");
        Check(shown("16:10", "2560x1600, 2294x1432, 1512x982, 1920x1080, 1280x768") == "2560x1600 2294x1432", "16:10 leaves out a notched Mac's 1.54 sizes and 5:3");
        Check(shown("21:9", "2560x1080, 3440x1440, 3840x1600, 1920x1080") == "2560x1080 3440x1440 3840x1600", "21:9 covers every ultrawide, none of them exactly 21:9");
        Check(shown("4:3", "1440x1080, 1024x768, 1280x1024") == "1440x1080 1024x768", "4:3 leaves out 5:4");
        bool every = true;
        foreach (var any in new[] { null, "", "all", "16:", "0:9", "16:0", "-16:9" }) every &= WindowSizeMath.Shown(1512, 982, any) && WindowSizeMath.Shown(1920, 1080, any);
        Check(every, "no ratio, or one that does not read, lists everything");
        Check(sizes(WindowSizeMath.Parse("abc, 2560, x720, 99999999999x1, 1x99999999999, 1280x720")) == "1280x720", "garbage and huge numbers are skipped, the rest still reads");

        Console.WriteLine("words");
        // This exe stands in for a mod: its translator is owned by this assembly's name.
        string self = typeof(PrismLibTest).Assembly.GetName().Name;
        Words.Language = () => "ko";
        Words.AddTranslator(s => s == "Position" ? "TEST-위치" : null);
        Check(Words.T("Undo") == "Undo", "a mod's string never picks up PrismLib's own table");
        Check(Words.Own("Undo") == "실행 취소", "PrismLib's own words still translate");
        Check(Words.T("Prism · Settings") == "Prism · 설정", "the shared window titles translate whoever builds them");
        Check(Words.T("Position") == "TEST-위치", "outside a settings row every mod's table answers");
        Words.Owner = "CamDisplay";
        Check(Words.T("Position") == "Position", "a row is not translated by another mod's table");
        Words.Owner = self;
        Check(Words.T("Position") == "TEST-위치", "a row is translated by its own mod's table");
        Words.Owner = "PrismLib";
        Check(Words.T("Show FPS") == "FPS 표시", "PrismLib's own rows use its table");
        Check(Words.T("Animation duration (ms)") == "애니메이션 길이 (ms)", "the animation label translates");
        Words.Owner = null;
        Words.Language = null;
        Check(Words.Own("Undo") == "Undo", "in English PrismLib's words stay English");

        Console.WriteLine("suite shell");
        Func<string, bool> has = k => k == "things.beta";
        Check(SuiteModel.LastPage("things.beta", has, "start.home") == "things.beta", "a known page reopens");
        Check(SuiteModel.LastPage("gone.page", has, "start.home") == "start.home" && SuiteModel.LastPage(null, has, "start.home") == "start.home"
              && SuiteModel.LastPage("", has, "start.home") == "start.home", "gone, unset or empty: home");
        var tabs = new List<KeyValuePair<string, string>> { Kv("things.alpha", "alpha"), Kv("things.off", "beta") };
        Check(SuiteModel.TabIndex(tabs, "things.beta", "beta") == 1, "a stub takes its feature's tab");
        Check(SuiteModel.TabIndex(tabs, "things.alpha", null) == 0 && SuiteModel.TabIndex(tabs, "x", null) == -1, "by key, else Facet's memory");
        Check(SuiteModel.TabIndex(tabs, "things.off", "alpha") == 1, "a key match beats an earlier feature match");
        var shared = new List<KeyValuePair<string, string>> { Kv("a.one", "kv"), Kv("a.two", "kv") };
        Check(SuiteModel.TabIndex(shared, "x", "kv") == 0, "pages sharing a feature: the first");
        Check(SuiteModel.ParseSidebar("1") == 1 && SuiteModel.ParseSidebar("2") == 2 && SuiteModel.ParseSidebar(null) == 0
              && SuiteModel.ParseSidebar("0") == 0 && SuiteModel.ParseSidebar("x") == 0, "sidebar modes parse, anything else is 0");
        Check(SuiteModel.FormatSidebar(0) == null && SuiteModel.FormatSidebar(1) == "1" && SuiteModel.FormatSidebar(2) == "2"
              && SuiteModel.FormatSidebar(7) == null, "mode 0 and junk remove the key");
        Check(SuiteModel.Compact(2, null) && SuiteModel.Compact(0, "1") && !SuiteModel.Compact(0, null) && !SuiteModel.Compact(1, "1"),
              "icons only always, foldable when stored, never when always shown");
        int f = 0; bool seen = false;
        Check(SuiteModel.StepLayout(ref f, ref seen, true) == LayoutReturn.Wait && seen, "the editor showing: wait");
        Check(SuiteModel.StepLayout(ref f, ref seen, false) == LayoutReturn.Back, "and gone: back");
        f = 0; seen = false; int waits = 0; LayoutReturn r;
        while ((r = SuiteModel.StepLayout(ref f, ref seen, false)) == LayoutReturn.Wait) waits++;
        Check(waits == 119 && r == LayoutReturn.BackLate, "never shown: back late on the 120th frame");

        KeyLayout();

        Console.WriteLine("problem report");
        {
            const string home = "/Users/kim", user = "kim";
            Check(ProblemReport.Redact("/Users/kim/Library/x kim said; kimchi /Users/kimberly", home, user)
                  == "~/Library/x <user> said; kimchi /Users/kimberly", "home and name go, longer words stay");
            Check(ProblemReport.Redact("userdata/12345/7 id 76561198012345678 n 176561198012345678", home, user)
                  == "userdata/<steamid>/7 id <steamid> n 176561198012345678", "Steam IDs go, a longer number stays");
            Check(ProblemReport.Redact("C:\\Users\\KIM\\a", "C:\\Users\\kim", "kim") == "~\\a", "a Windows home, any case");
            var gz = ProblemReport.Pack(new Dictionary<string, object> { { "mod", "Topaz 1.4.0" }, { "note", "from /Users/kim \"hi\"\n" },
                                                                         { "game", new Dictionary<string, string> { { "version", "3.4.0" } } } },
                                        new Dictionary<string, string> { { "TopazLog.txt", "at /Users/kim/x" } }, home, user);
            string json;
            using (var z = new System.IO.Compression.GZipStream(new MemoryStream(gz), System.IO.Compression.CompressionMode.Decompress))
            using (var rd = new StreamReader(z)) json = rd.ReadToEnd();
            Check(json == "{\"meta\":{\"mod\":\"Topaz 1.4.0\",\"note\":\"from ~ \\\"hi\\\"\\n\",\"game\":{\"version\":\"3.4.0\"}},\"logs\":{\"TopazLog.txt\":\"at ~/x\"}}",
                  "packs redacted JSON: " + json);
            var big = new string('x', 12 * 1024 * 1024);
            var rnd = new Random(1); var noise = new System.Text.StringBuilder();
            for (int i = 0; i < 8 * 1024 * 1024; i++) noise.Append((char)rnd.Next(33, 126));
            Check(ProblemReport.Pack(new Dictionary<string, object> { { "mod", "T" } }, new Dictionary<string, string> { { "a", noise.ToString() }, { "b", big } }, home, user).Length
                  <= ProblemReport.MaxBytes, "a log too big to send keeps only its end");
            Check(ProblemReport.IdOf("{\"id\": \"ab2cd7ef\"}") == "ab2cd7ef" && ProblemReport.IdOf("{}") == null, "reads the report ID");
            var log = Path.GetTempFileName();
            File.WriteAllText(log, "1\r\n2\n3\n4");
            Check(ProblemReport.Tail(log, 2) == "3\n4" && ProblemReport.Tail(log + "-none", 2) == null, "a log's last lines, none for no file");
            File.Delete(log);
        }

        Console.WriteLine(_fail == 0 ? "ALL PASS" : _fail + " FAILED");
        return _fail == 0 ? 0 : 1;
    }

    static void KeyLayout()
    {
        Console.WriteLine("key layout");
        var ids = KeyLayoutText.Ids;
        Check(ids.Count == ids.Distinct().Count(), "key layout ids are unique");
        Check(ids.All(i => KeyLayoutText.English(i) != i && KeyLayoutText.English(i).All(c => c < 128)), "every id has an ASCII English fallback");
        Check(KeyLayoutText.English("kle.nope") == "kle.nope", "an unknown id falls back to itself");
        var b = new[] { Box(10, 0, 20, 20), Box(40, 5, 10, 30), Box(0, 50, 60, 10) };
        Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Left).All(x => x.X == 0f), "align left meets the leftmost edge");
        Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Right).All(x => x.X + x.W == 60f), "align right meets the rightmost edge");
        Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Top).All(x => x.Y == 0f), "align top meets the highest edge");
        Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Bottom).All(x => x.Y + x.H == 60f), "align bottom meets the lowest edge");
        var row = new[] { Box(0, 0, 10, 10), Box(100, 0, 10, 10), Box(13, 0, 10, 10), Box(30, 0, 20, 10) };
        var s = KeyLayoutMath.Spread(row, true);
        Check(s[0].X == 0f && s[1].X == 100f, "spread keeps the outermost two");
        Check(Math.Abs((s[2].X - 10f) - (s[3].X - (s[2].X + 10f))) < 0.001f && Math.Abs((s[3].X - s[2].X - 10f) - (100f - s[3].X - 20f)) < 0.001f, "spread makes equal gaps");
        Check(KeyLayoutMath.Spread(row.Take(2).ToArray(), true)[1].X == 100f, "spread leaves two boxes alone");
        var keys = new[] { Box(50, 2, 20, 20), Box(0, 0, 20, 20), Box(0, 30, 20, 20), Box(25, -3, 20, 20) };
        Check(KeyLayoutMath.ReadingOrder(keys).SequenceEqual(new[] { 1, 3, 0, 2 }), "reading order goes by rows, then left to right");
    }

    static KeyLayoutMath.Box Box(float x, float y, float w, float h) { return new KeyLayoutMath.Box(x, y, w, h); }

    static int Count<T>(IEnumerable<T> e) { int n = 0; foreach (var _ in e) n++; return n; }

    static string First(List<string> l) { return l.Count > 0 ? l[0] : null; }

    static KeyValuePair<string, string> Kv(string k, string v) { return new KeyValuePair<string, string>(k, v); }

    // Label, section, page, tooltip — the shape of a Quartz settings row.
    static readonly string[][] Rows =
    {
        new[] { "Note Rain", "Key Viewer", "Key Viewer", null },
        new[] { "Reverse Rain", "Key Viewer", "Key Viewer", null },
        new[] { "Scale", "Key Viewer", "Key Viewer", null },
        new[] { "Key Viewer", null, "Key Viewer", null },
        new[] { "Judgement Popup Font", "Judgement", "Visuals", null },
        new[] { "Accent Color", "Theme", "Settings", null },
        new[] { "This Tabub Is Mine", "Key Viewer", "Key Viewer",
                "Past a point in the level, note rain stops and a picture drops over the key viewer, so nobody watching can read your tapping pattern." },
        new[] { "Rain Offset Y", "Rain", "Overlay", null },
    };

    // Quartz's two passes: exact first, typos only when that found nothing. Best first.
    static List<string> Find(string query)
    {
        var q = new Search.Query(query);
        var hits = new List<KeyValuePair<int, int>>();     // score, row
        foreach (bool typos in new[] { false, true })
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                var r = Rows[i];
                int s = Search.Rate(q, new[] { new Search.Text(r[0]) },
                                    new[] { new Search.Text(r[1]), new Search.Text(r[2]) },
                                    r[3] == null ? null : new Search.Text(r[3]), typos);
                if (s > 0) hits.Add(new KeyValuePair<int, int>(s, i));
            }
            if (hits.Count > 0) break;
        }
        hits.Sort((a, b) => a.Key != b.Key ? b.Key.CompareTo(a.Key) : a.Value.CompareTo(b.Value));   // stable, as Quartz's
        var outp = new List<string>();
        foreach (var h in hits) outp.Add(Rows[h.Value][0]);
        return outp;
    }
}

// Stands in for the loader's public entry point, under its real name.
namespace Celestine
{
    public static class GameRestart
    {
        public static int Calls;
        public static string Error;
        public static bool Throw;
        public static string Now() { Calls++; if (Throw) throw new Exception("broken"); return Error; }
    }
}
