// Runs bootstrap/PrismShortcut.cs on stand-ins for the few Unity and PrismLib.UI members it uses. See check-shortcut.sh.
using System;
using System.Collections.Generic;
using PrismLib.Bootstrap;
using UnityEngine;

namespace UnityEngine
{
    // Unity's own values.
    public enum KeyCode
    {
        None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32, Quote = 39, Comma = 44, Minus = 45, Period = 46, Slash = 47,
        Alpha1 = 49, Semicolon = 59, Equals = 61, LeftBracket = 91, Backslash = 92, RightBracket = 93, BackQuote = 96, K = 107, P = 112,
        F5 = 286, RightShift = 303, LeftShift = 304, RightControl = 305, LeftControl = 306, RightAlt = 307, LeftAlt = 308,
        RightCommand = 309, RightApple = 309, LeftCommand = 310, LeftApple = 310, LeftWindows = 311, RightWindows = 312, AltGr = 313, Mouse0 = 323, JoystickButton0 = 330,
    }
    public enum RuntimePlatform { OSXEditor, OSXPlayer, WindowsPlayer }
    public static class Application { public static RuntimePlatform platform = RuntimePlatform.OSXPlayer; }
    public static class Input { public static KeyCode Pressed; public static bool GetKey(KeyCode k) => false; public static bool GetKeyDown(KeyCode k) => k != KeyCode.None && k == Pressed; }
}
namespace PrismLib.UI.Toolkit
{
    public static class MacKeys
    {
        public static readonly HashSet<KeyCode> Pressed = new HashSet<KeyCode>(), Holding = new HashSet<KeyCode>();
        public static bool Down(KeyCode k) => Pressed.Contains(k);
        public static bool Held(KeyCode k) => Holding.Contains(k);
    }
}
static class ShortcutTest
{
    static int _bad;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) _bad++; }
    static void Keys(KeyCode down, params KeyCode[] held)
    {
        PrismLib.UI.Toolkit.MacKeys.Pressed.Clear(); PrismLib.UI.Toolkit.MacKeys.Holding.Clear();
        if (down != KeyCode.None) PrismLib.UI.Toolkit.MacKeys.Pressed.Add(down);
        foreach (var k in held) PrismLib.UI.Toolkit.MacKeys.Holding.Add(k);
    }

    static int Main()
    {
        Keys(KeyCode.K, KeyCode.LeftAlt); Check(PrismShortcut.Read() == "Alt+K", "Option and K are recorded together");
        Keys(KeyCode.K, KeyCode.RightControl, KeyCode.LeftShift, KeyCode.LeftCommand, KeyCode.AltGr); Check(PrismShortcut.Read() == "Ctrl+Cmd+Alt+Shift+K", "so is every modifier held");
        Keys(KeyCode.F5); Check(PrismShortcut.Read() == "F5", "a key alone is itself");
        Keys(KeyCode.LeftAlt, KeyCode.LeftAlt); Check(PrismShortcut.Read() == null, "a modifier alone is waited out");
        Keys(KeyCode.Mouse0); Check(PrismShortcut.Read() == null, "a click is no key");
        Keys(KeyCode.Escape); Check(PrismShortcut.Read() == null, "Escape is not taken from the window server, a frame before Unity has it: that one would close the window");
        Keys(KeyCode.None); Input.Pressed = KeyCode.Escape; Check(PrismShortcut.Read() == "", "Escape cancels in the frame every window sees it");
        Check(PrismShortcut.Read(k => false) == "", "whatever keys the mod can use"); Input.Pressed = KeyCode.None;
        Keys(KeyCode.K, KeyCode.LeftAlt); Check(PrismShortcut.Read(k => k != KeyCode.K) == null, "a key the mod can't use is passed over");

        string chosen = null;
        var s = new PrismShortcut("Alt+P", () => chosen);
        Keys(KeyCode.P, KeyCode.RightAlt); Check(s.Pressed(), "the preset, until there is a choice");
        Keys(KeyCode.P); Check(!s.Pressed(), "not without its modifier");
        Keys(KeyCode.P, KeyCode.LeftAlt, KeyCode.LeftControl); Check(!s.Pressed(), "nor with one more");
        Keys(KeyCode.None, KeyCode.LeftAlt, KeyCode.P); Check(!s.Pressed(), "nor while it stays held");
        chosen = "Ctrl+Shift+K";
        Keys(KeyCode.P, KeyCode.LeftAlt); Check(!s.Pressed(), "a choice replaces the preset");
        Keys(KeyCode.K, KeyCode.LeftShift, KeyCode.LeftControl); Check(s.Pressed(), "and works at once");
        chosen = "nonsense+"; Keys(KeyCode.P, KeyCode.LeftAlt); Check(s.Pressed(), "one that can't be read leaves the preset");

        chosen = null; Check(s.Shown == "Option + P", "a Mac player reads Option");
        Application.platform = RuntimePlatform.WindowsPlayer; Check(s.Shown == "Alt + P" && PrismShortcut.Show("Cmd+Shift+Alpha1") == "Win + Shift + 1", "others Alt and Win");
        Check(PrismShortcut.Show("Alt+LeftBracket") == "Alt + [" && PrismShortcut.Show("Option + K") == "Option + K" && PrismShortcut.Show(null) == "", "a mark is its mark; other text is left as it is");
        int m; KeyCode k2; Check(!PrismShortcut.Parse("Alt+75", out m, out k2) && !PrismShortcut.Parse("", out m, out k2) && !PrismShortcut.Parse("K+Alt", out m, out k2), "a number, nothing and a key before its modifier are no shortcuts");
        Console.WriteLine(_bad == 0 ? "ALL PASS" : _bad + " FAILED");
        return _bad;
    }
}
