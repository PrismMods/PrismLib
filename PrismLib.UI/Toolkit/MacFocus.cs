using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PrismLib.UI.Toolkit
{
    /* macOS: Steam starts the game as its own child process, so the system does not bring it to the front, and
       Unity's player never asks. Its window can then show while another app still has the keyboard.
       Application.isFocused does not tell: it only changes on an activation event, so it stays true in a game that
       was never active. Take the focus once, just after launch, when either
         - the game was never active, or
         - it is fullscreen and lost the focus while its Space stayed on screen (Steam's helper can do that).
           A switch to another app moves to another Space within about 1.5 s, hence the wait.
       Never after that: a click on the window already activates it. */
    internal static class MacFocus
    {
        private const float LaunchSeconds = 30f, SpaceSwitchSeconds = 2f;
        private static bool _done = Application.platform != RuntimePlatform.OSXPlayer;
        private static float _until, _lostAt;

        internal static void Tick()
        {
            if (_done) return;
            try
            {
                float now = Time.realtimeSinceStartup;
                if (_until == 0f) _until = now + LaunchSeconds;
                if (now > _until) { _done = true; return; }

                IntPtr app = Send(objc_getClass("NSApplication"), "sharedApplication");
                bool neverActive = Application.isFocused;   // while isActive says no; see above
                if (Is(app, "isActive") || !OnShownSpace(app) || !(neverActive || Screen.fullScreen)) { _lostAt = 0f; return; }
                if (_lostAt == 0f) _lostAt = now;
                if (!neverActive && now - _lostAt < SpaceSwitchSeconds) return;

                _done = true;
                // Not [NSApp activate]: macOS 14+ ignores it while another app is in front.
                var self = new ProcessSerialNumber { Low = CurrentProcess };
                int error = SetFrontProcessWithOptions(ref self, FrontWindowOnly);
                Ui.Log("MacFocus: the game started without the focus, " + (error == 0 ? "took it" : "error " + error));
            }
            catch (Exception e) { _done = true; Ui.Log("MacFocus: " + e.Message); }
        }

        private static bool OnShownSpace(IntPtr app)
        {
            IntPtr windows = Send(app, "windows");
            long n = (long)Send(windows, "count");
            for (long i = 0; i < n; i++)
            {
                IntPtr w = objc_msgSend(windows, sel_registerName("objectAtIndex:"), (IntPtr)i);
                if (Is(w, "isVisible") && Is(w, "isOnActiveSpace")) return true;
            }
            return false;
        }

        private static IntPtr Send(IntPtr to, string selector) => objc_msgSend(to, sel_registerName(selector));
        private static bool Is(IntPtr to, string selector) => objc_msgSend_bool(to, sel_registerName(selector)) != 0;

        private const string Objc = "/usr/lib/libobjc.A.dylib";
        [DllImport(Objc)] private static extern IntPtr objc_getClass(string name);
        [DllImport(Objc)] private static extern IntPtr sel_registerName(string name);
        [DllImport(Objc)] private static extern IntPtr objc_msgSend(IntPtr to, IntPtr selector);
        [DllImport(Objc)] private static extern IntPtr objc_msgSend(IntPtr to, IntPtr selector, IntPtr argument);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] private static extern byte objc_msgSend_bool(IntPtr to, IntPtr selector);

        [StructLayout(LayoutKind.Sequential)] private struct ProcessSerialNumber { public uint High, Low; }
        private const uint CurrentProcess = 2, FrontWindowOnly = 1;
        [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")]
        private static extern int SetFrontProcessWithOptions(ref ProcessSerialNumber process, uint options);
    }
}
