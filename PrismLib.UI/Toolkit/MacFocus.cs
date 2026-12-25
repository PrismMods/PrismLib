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
       Never after that: a click on the window already activates it.

       The other fault: something re-opens the game while it is still loading (Celestine Client's "bring the game to
       the front", a Dock click). macOS makes it the front app, but AppKit waits about a second for the event
       that goes with it, gives up ("AppleEvent activation suspension timed out") and never activates the app: gray title bar,
       no key window. Asking for the front again does nothing, since the game has it, so hand AppKit the activation
       event it lost. This takes nothing from another app, so it is not limited to the launch. */
    internal static class MacFocus
    {
        private const float LaunchSeconds = 30f, SpaceSwitchSeconds = 2f, CheckSeconds = 0.25f, LostSeconds = 0.5f;
        private static bool _off = Application.platform != RuntimePlatform.OSXPlayer, _taken, _told;
        private static float _next, _until, _lostAt, _frontAt;

        internal static void Tick()
        {
            if (_off) return;
            float now = Time.realtimeSinceStartup;
            if (now < _next) return;
            _next = now + CheckSeconds;
            try
            {
                if (_until == 0f) _until = now + LaunchSeconds;
                IntPtr app = Send(objc_getClass("NSApplication"), "sharedApplication");
                if (Is(app, "isActive")) { _lostAt = _frontAt = 0f; _told = false; return; }
                if (Is(Send(objc_getClass("NSRunningApplication"), "currentApplication"), "isActive"))   // the system's own answer
                {
                    if (_frontAt == 0f) _frontAt = now;
                    if (now - _frontAt < LostSeconds) return;   // the event may still be on its way
                    _frontAt = 0f;
                    PostActivation(app);
                    if (!_told) Ui.Log("MacFocus: the game was in front but not active, sent it the activation event");
                    _told = true;   // it tries again if this did not help, without filling the log
                    return;
                }
                _frontAt = 0f;
                if (_taken || now > _until) return;

                bool neverActive = Application.isFocused;   // while isActive says no; see above
                if (!OnShownSpace(app) || !(neverActive || Screen.fullScreen)) { _lostAt = 0f; return; }
                if (_lostAt == 0f) _lostAt = now;
                if (!neverActive && now - _lostAt < SpaceSwitchSeconds) return;

                _taken = true;
                // Not [NSApp activate]: macOS 14+ ignores it while another app is in front.
                var self = new ProcessSerialNumber { Low = CurrentProcess };
                int error = SetFrontProcessWithOptions(ref self, FrontWindowOnly);
                Ui.Log("MacFocus: the game started without the focus, " + (error == 0 ? "took it" : "error " + error));
            }
            catch (Exception e) { _off = true; Ui.Log("MacFocus: " + e.Message); }
        }

        private static void PostActivation(IntPtr app)
        {
            const ulong appKitDefined = 13; const short applicationActivated = 1;
            IntPtr e = objc_msgSend_event(objc_getClass("NSEvent"), sel_registerName("otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:"),
                appKitDefined, 0, 0, 0, 0, 0, IntPtr.Zero, applicationActivated, 0, 0);
            objc_msgSend_post(app, sel_registerName("postEvent:atStart:"), e, 1);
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
        [DllImport(Objc, EntryPoint = "objc_msgSend")] private static extern void objc_msgSend_post(IntPtr to, IntPtr selector, IntPtr e, byte atStart);
        [DllImport(Objc, EntryPoint = "objc_msgSend")]
        private static extern IntPtr objc_msgSend_event(IntPtr to, IntPtr selector, ulong type, double x, double y, ulong modifiers,
            double timestamp, long window, IntPtr context, short subtype, long data1, long data2);

        [StructLayout(LayoutKind.Sequential)] private struct ProcessSerialNumber { public uint High, Low; }
        private const uint CurrentProcess = 2, FrontWindowOnly = 1;
        [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")]
        private static extern int SetFrontProcessWithOptions(ref ProcessSerialNumber process, uint options);
    }
}
