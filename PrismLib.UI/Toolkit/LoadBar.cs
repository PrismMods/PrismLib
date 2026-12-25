using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PrismLib.UI.Toolkit
{
    /* A loading screen over the game's loads: scene loads (entering and leaving a level) and opening a level in the
       editor, so the game doesn't look frozen. It covers the game's view, so the new scene shows as the bar finishes
       rather than under it. The load holds the main thread, so nothing Unity draws can move. On macOS it is a Core
       Animation layer over the game's view, as Celestine's loading screen does it: once committed and flushed, the
       window server plays its animation at the display's rate while the game is stuck. Built through the Objective-C
       runtime, so there is no native library to ship. Elsewhere: nothing.

       The bar fills over the time LoadTimes expects, slows near the end rather than stopping, and fills the rest once
       the load is done: the new scene has loaded and frames come steadily again (a level's own loading runs in the
       frames after its scene's).

       The mod applies the patches (PrismLib.UI has no Harmony) and ticks it, like WindowSizes. */
    public static class LoadBar
    {
        private const float TrackW = 260f, BarH = 4f, LogoSize = 72f, LogoGap = 14f;
        private const float SettleDt = 0.1f, MaxUp = 90f, FadeOut = 0.25f, Finish = 0.15f;
        private const int SettleFrames = 3;
        private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        /// PrismLib's load.logo and load.bar, copied in by each mod's bridge every frame. With both off nothing shows.
        public static bool Logo, Bar;

        /// Set while a mod loads something ahead of the game (Sapphire's decorations): the screen stays up.
        public static bool Hold;

        public static bool Up { get { return _up; } }

        private static string _installedBy;
        private static bool _failed, _hooked, _up, _waitScene;
        private static int _smooth, _frame = -1;
        private static float _shownAt, _busyUntil, _fadeAt = -1f, _parkAt = -1f, _lastTick;
        private static string _kind, _level, _status;
        private static long _bytes;
        private static LoadTimes _times;
        private static FieldInfo _levelPaths;
        private static IntPtr _root, _logo, _track, _fill, _text;

        public static void EnsureInstalled(string owner, Action<MethodBase, MethodInfo, string> patch)
        {
            if (_installedBy != null || patch == null) return;
            _installedBy = owner ?? "?";
            if (Application.platform != RuntimePlatform.OSXPlayer) return;
            try
            {
                // Every synchronous scene load: the string and index overloads all land on these two.
                patch(typeof(SceneManager).GetMethod("LoadScene", new[] { typeof(string), typeof(LoadSceneParameters) }), Own(nameof(ByName)), "prefix");
                patch(typeof(SceneManager).GetMethod("LoadScene", new[] { typeof(int), typeof(LoadSceneParameters) }), Own(nameof(ByIndex)), "prefix");
                _levelPaths = Type.GetType("GCS, Assembly-CSharp")?.GetField("customLevelPaths", AnyStatic);
                var open = Type.GetType("scnGame, Assembly-CSharp")?.GetMethod("LoadLevel");
                if (open != null) patch(open, Own(nameof(OpenLevel)), "prefix");
                Ui.Log("LoadBar: installed by " + _installedBy);
            }
            catch (Exception e) { Ui.Log("LoadBar: could not patch the game's loads: " + e.Message); }
        }

        public static void Uninstalled(string owner)
        {
            if (_installedBy != owner) return;
            _installedBy = null;
            _up = false;
            Park();   // nobody ticks it now
        }

        private static MethodInfo Own(string name) => typeof(LoadBar).GetMethod(name, AnyStatic);

        // Harmony hands these over by the game's parameter names.
        private static void ByName(string sceneName, LoadSceneParameters parameters) => SceneLoad(sceneName, parameters);
        private static void ByIndex(int sceneBuildIndex, LoadSceneParameters parameters)
            => SceneLoad(Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(sceneBuildIndex)), parameters);
        // Opening a level in the editor (and a level loading as its scene starts, already covered).
        private static void OpenLevel(string levelPath) => Show("open", levelPath, false);

        private static void SceneLoad(string scene, LoadSceneParameters p)
        {
            if (p.loadSceneMode != LoadSceneMode.Single) return;
            string level = null;
            // Into a level: keyed by the level, whose size drives a first guess.
            if (_levelPaths != null && (scene == "scnEditor" || scene == "scnGame"))
                try { var paths = _levelPaths.GetValue(null) as string[]; if (paths != null && paths.Length > 0) level = paths[0]; } catch { }
            Show(scene, level, true);
        }

        /// A mod is about to load `level` itself, ahead of the game's own call.
        public static void Show(string level) => Show("open", level, false);

        /* `kind` groups loads that take alike (a scene's name, or "open"); `level` is the level file being loaded, when
           there is one. A load inside one already covered (a level opening as its scene starts) keeps the screen it has. */
        private static void Show(string kind, string level, bool scene)
        {
            if (_failed || _up || !(Logo || Bar) || Application.platform != RuntimePlatform.OSXPlayer) return;
            try
            {
                if (SceneManager.GetActiveScene().name == "scnSplash") return;   // Celestine's own screen covers startup
                if (!_hooked) { SceneManager.sceneLoaded += (s, m) => _waitScene = false; _hooked = true; }
                _kind = kind;
                _level = level;
                _bytes = 0;
                try { if (!string.IsNullOrEmpty(level) && File.Exists(level)) _bytes = new FileInfo(level).Length; } catch { }
                if (_times == null) _times = new LoadTimes(TimesPath());
                if (!Draw(_times.Expect(kind, level, _bytes))) return;
                _up = true;
                _waitScene = scene;
                _smooth = 0;
                _fadeAt = _parkAt = -1f;
                _shownAt = _busyUntil = Time.realtimeSinceStartup;
            }
            catch (Exception e) { Fail(e); }
        }

        /// Per frame, from every mod that has it: only the first call of a frame counts.
        public static void Tick()
        {
            if (Time.frameCount == _frame) return;
            _frame = Time.frameCount;
            float now = Time.realtimeSinceStartup;
            // The real gap since the last frame: unscaledDeltaTime can come back small for the frame
            // right after a scene load, which ended the bar before the load had been counted.
            float gap = now - _lastTick;
            _lastTick = now;
            if (_fadeAt >= 0f && now >= _fadeAt) { _fadeAt = -1f; Fade(); }
            if (_parkAt >= 0f && now >= _parkAt) { _parkAt = -1f; Park(); }
            if (!_up || _waitScene && now - _shownAt < MaxUp) return;
            if (Hold && now - _shownAt < MaxUp) { _smooth = 0; _busyUntil = now; return; }
            if (gap < SettleDt) _smooth++;
            else { _smooth = 0; _busyUntil = now; }
            if (_smooth >= SettleFrames || now - _shownAt > MaxUp) Done(now);
        }

        private static void Done(float now)
        {
            _up = false;
            _times.Learn(_kind, _level, _bytes, Mathf.Max(0.05f, _busyUntil - _shownAt));
            try
            {
                // The rest of the bar, from wherever it shows now, then the fade.
                double cur = Num(Send(_fill, Sel("presentationLayer")), "bounds.size.width");
                Begin(true);
                Send(_fill, Sel("removeAllAnimations"));
                Set(_fill, "bounds.size.width", TrackW);
                Send(_fill, Sel("addAnimation:forKey:"), Anim("bounds.size.width", cur, TrackW, Finish), Str("fill"));
                Commit();
                _fadeAt = now + Finish;
            }
            catch (Exception e) { Fail(e); }
        }

        private static void Fade()
        {
            try
            {
                Begin(false);
                Send(_root, Sel("setOpacity:"), 0f);   // eases out over FadeOut
                Commit();
                _parkAt = Time.realtimeSinceStartup + FadeOut + 0.05f;
            }
            catch (Exception e) { Fail(e); }
        }

        /// A line under the bar (Sapphire's decoration count): set each frame the main thread is free.
        public static void Status(string text)
        {
            if (!_up || _text == IntPtr.Zero || text == _status) return;
            _status = text;
            try
            {
                Begin(true);
                Send(_text, Sel("setString:"), Str(text ?? ""));
                Commit();
            }
            catch (Exception e) { Fail(e); }
        }

        // Faded out: hidden, so the window server stops drawing it.
        private static void Park()
        {
            if (_up || _root == IntPtr.Zero) return;
            try
            {
                Begin(true);
                Send(_root, Sel("setHidden:"), true);
                Send(_fill, Sel("removeAllAnimations"));
                Commit();
            }
            catch (Exception e) { Fail(e); }
        }

        private static bool Draw(float expect)
        {
            IntPtr host;
            double w;
            IntPtr win = GameWindow(out host, out w);
            if (win == IntPtr.Zero || w <= 0) return false;
            double scale = SendD(win, Sel("backingScaleFactor"));

            Begin(true);
            if (_root == IntPtr.Zero)
            {
                // Retained for good: the pointers outlive any host they are attached to.
                _logo = Layer("CALayer");
                _track = Layer("CALayer");
                _fill = Layer("CALayer");
                _text = Layer("CATextLayer");
                _root = Layer("CALayer");
                Send(_root, Sel("setZPosition:"), 1e6);
                Send(_root, Sel("addSublayer:"), _text);
                Send(_text, Sel("setFont:"), Send(Cls("NSFont"), Sel("systemFontOfSize:"), 12.0));
                Send(_text, Sel("setFontSize:"), 12.0);
                Send(_text, Sel("setAlignmentMode:"), Str("center"));
                Send(_text, Sel("setForegroundColor:"), CGColor(0.82, 0.84, 0.88, 1));
                Send(_track, Sel("setMasksToBounds:"), true);
                Send(_track, Sel("addSublayer:"), _fill);
                Send(_root, Sel("addSublayer:"), _logo);
                Send(_root, Sel("addSublayer:"), _track);
                Send(_logo, Sel("setContentsGravity:"), Str("resizeAspect"));
                IntPtr img = Mark();
                if (img != IntPtr.Zero) Send(_logo, Sel("setContents:"), img);
            }
            if (Send(_root, Sel("superlayer")) != host) Send(host, Sel("addSublayer:"), _root);
            // The whole view, counted from its bottom left whichever way the view itself counts.
            Send(_root, Sel("setGeometryFlipped:"), SendBool(host, Sel("contentsAreFlipped")));
            Set(_root, "anchorPoint.x", 0);
            Set(_root, "anchorPoint.y", 0);
            Set(_root, "position.x", 0);
            Set(_root, "position.y", 0);
            Set(_root, "bounds.size.width", w);
            double hh = Num(host, "bounds.size.height");
            Set(_root, "bounds.size.height", hh);
            // Logo and bar centred as one group; either one alone sits in the middle itself.
            double barY = hh / 2 - (Logo ? (LogoSize + LogoGap) / 2 : 0);
            double logoY = Bar ? barY + BarH / 2 + LogoGap + LogoSize / 2 : hh / 2;
            double bottom = Bar ? barY - BarH / 2 : logoY - LogoSize / 2;
            Send(_logo, Sel("setHidden:"), !Logo);
            Send(_track, Sel("setHidden:"), !Bar);
            Send(_logo, Sel("setContentsScale:"), scale);
            Set(_logo, "bounds.size.width", LogoSize);
            Set(_logo, "bounds.size.height", LogoSize);
            Set(_logo, "position.x", w / 2);
            Set(_logo, "position.y", logoY);

            Color acc = Tokens.Accent;
            Send(_track, Sel("setBackgroundColor:"), CGColor(0.17, 0.17, 0.17, 0.9));
            Send(_fill, Sel("setBackgroundColor:"), CGColor(acc.r, acc.g, acc.b, 1));
            Send(_track, Sel("setCornerRadius:"), (double)BarH / 2);
            Send(_fill, Sel("setCornerRadius:"), (double)BarH / 2);
            Send(_track, Sel("setContentsScale:"), scale);
            Set(_track, "bounds.size.width", TrackW);
            Set(_track, "bounds.size.height", BarH);
            Set(_track, "position.x", w / 2);
            Set(_track, "position.y", barY);
            Send(_text, Sel("setContentsScale:"), scale);
            Set(_text, "bounds.size.width", 400);
            Set(_text, "bounds.size.height", 18);
            Set(_text, "position.x", w / 2);
            Set(_text, "position.y", bottom - 10 - 9);
            _status = "";
            Send(_text, Sel("setString:"), Str(""));
            Set(_fill, "anchorPoint.x", 0);            // grows from the left
            Set(_fill, "position.x", 0);
            Set(_fill, "position.y", BarH / 2);
            Set(_fill, "bounds.size.height", BarH);
            Set(_fill, "bounds.size.width", TrackW * 0.95);
            Send(_root, Sel("setHidden:"), false);
            Send(_root, Sel("setOpacity:"), 1f);
            // Opaque, so the new scene shows only once the bar has filled and fades, not under it.
            Send(_root, Sel("setBackgroundColor:"), CGColor(0, 0, 0, 1));

            // 85% over the expected time, then a crawl to 95% over twice that: a late load slows
            // the bar rather than stopping it.
            IntPtr a = Send(Cls("CAKeyframeAnimation"), Sel("animationWithKeyPath:"), Str("bounds.size.width"));
            Send(a, Sel("setValues:"), NumArray(0, TrackW * 0.85, TrackW * 0.95));
            Send(a, Sel("setKeyTimes:"), NumArray(0, 1.0 / 3, 1));
            Send(a, Sel("setDuration:"), (double)Mathf.Max(0.3f, expect) * 3);
            Send(a, Sel("setTimingFunctions:"), Send(Send(Cls("NSArray"), Sel("arrayWithObject:"), Timing("easeOut")), Sel("arrayByAddingObject:"), Timing("easeOut")));
            Send(_fill, Sel("removeAllAnimations"));
            Send(_fill, Sel("addAnimation:forKey:"), a, Str("fill"));
            Commit();
            return true;
        }

        private static IntPtr Layer(string kind) => Send(Send(Cls(kind), Sel("layer")), Sel("retain"));

        // The Prism mark as an NSImage, which a layer shows as its contents.
        private static IntPtr Mark()
        {
            byte[] png;
            using (var st = typeof(LoadBar).Assembly.GetManifestResourceStream("PrismLib.UI.PrismMark.png"))
            {
                if (st == null) return IntPtr.Zero;
                png = new byte[st.Length];
                int got = 0;
                while (got < png.Length) { int r = st.Read(png, got, png.Length - got); if (r <= 0) break; got += r; }
            }
            IntPtr buf = Marshal.AllocHGlobal(png.Length);
            try
            {
                Marshal.Copy(png, 0, buf, png.Length);
                IntPtr data = Send(Cls("NSData"), Sel("dataWithBytes:length:"), buf, (IntPtr)png.Length);   // copies
                return Send(Send(Cls("NSImage"), Sel("alloc")), Sel("initWithData:"), data);   // kept for good
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        /* The game's window: the visible one with the largest layer-backed content, as Celestine
           picks it. mainWindow/keyWindow can't be trusted mid-load: opening a level runs right
           after the file dialog closes, before the game's window is key again. */
        private static IntPtr GameWindow(out IntPtr host, out double width)
        {
            host = IntPtr.Zero; width = 0;
            IntPtr best = IntPtr.Zero, wins = Send(Send(Cls("NSApplication"), Sel("sharedApplication")), Sel("windows"));
            double area = 0;
            long n = (long)Send(wins, Sel("count"));
            for (long i = 0; i < n; i++)
            {
                IntPtr win = Send(wins, Sel("objectAtIndex:"), (IntPtr)i);
                if (!SendBool(win, Sel("isVisible"))) continue;
                IntPtr view = Send(win, Sel("contentView"));
                IntPtr layer = view != IntPtr.Zero ? Send(view, Sel("layer")) : IntPtr.Zero;
                if (layer == IntPtr.Zero) continue;
                double w = Num(layer, "bounds.size.width"), a = w * Num(layer, "bounds.size.height");
                if (a > area) { best = win; host = layer; width = w; area = a; }
            }
            return best;
        }

        // Beside PrismLib.dll, in the folder every Prism mod shares; null when it has none (Config.FilePath's rule).
        private static string TimesPath()
        {
            try
            {
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    if (a.GetName().Name == "PrismLib")
                    {
                        string dir = Path.GetDirectoryName(a.Location);
                        return string.IsNullOrEmpty(dir) ? null : Path.Combine(dir, "load-times.txt");
                    }
            }
            catch { }
            return null;
        }

        private static IntPtr Anim(string path, double from, double to, double seconds)
        {
            IntPtr a = Send(Cls("CABasicAnimation"), Sel("animationWithKeyPath:"), Str(path));
            Send(a, Sel("setFromValue:"), NumObj(from));
            Send(a, Sel("setToValue:"), NumObj(to));
            Send(a, Sel("setDuration:"), seconds);
            Send(a, Sel("setTimingFunction:"), Timing("easeOut"));
            return a;
        }

        private static IntPtr Timing(string name) => Send(Cls("CAMediaTimingFunction"), Sel("functionWithName:"), Str(name));

        private static IntPtr NumArray(params double[] v)
        {
            IntPtr arr = Send(Cls("NSMutableArray"), Sel("array"));
            foreach (double d in v) Send(arr, Sel("addObject:"), NumObj(d));
            return arr;
        }

        private static void Begin(bool instant)
        {
            IntPtr t = Cls("CATransaction");
            Send(t, Sel("begin"));
            Send(t, Sel("setDisableActions:"), instant);
            if (!instant) Send(t, Sel("setAnimationDuration:"), (double)FadeOut);
        }

        // Out to the window server now: the main thread is held next.
        private static void Commit()
        {
            IntPtr t = Cls("CATransaction");
            Send(t, Sel("commit"));
            Send(t, Sel("flush"));
        }

        private static void Fail(Exception e)
        {
            _failed = true;
            _up = false;
            Ui.Log("LoadBar: off for this session: " + e.Message);
        }

        private static IntPtr Cls(string n) => objc_getClass(n);
        private static IntPtr Sel(string n) => sel_registerName(n);
        private static IntPtr Str(string s) => Send(Cls("NSString"), Sel("stringWithUTF8String:"), s);
        private static IntPtr NumObj(double v) => Send(Cls("NSNumber"), Sel("numberWithDouble:"), v);
        private static void Set(IntPtr l, string path, double v) => Send(l, Sel("setValue:forKeyPath:"), NumObj(v), Str(path));
        private static double Num(IntPtr l, string path) => SendD(Send(l, Sel("valueForKeyPath:"), Str(path)), Sel("doubleValue"));
        private static IntPtr CGColor(double r, double g, double b, double a)
            => Send(Send(Cls("NSColor"), Sel("colorWithSRGBRed:green:blue:alpha:"), r, g, b, a), Sel("CGColor"));

        private const string ObjC = "/usr/lib/libobjc.A.dylib";
        [DllImport(ObjC)] private static extern IntPtr objc_getClass(string name);
        [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s, IntPtr a);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s, IntPtr a, IntPtr b);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s, string a);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s, double a);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s, float a);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s, [MarshalAs(UnmanagedType.I1)] bool a);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr o, IntPtr s, double r, double g, double b, double a);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern double SendD(IntPtr o, IntPtr s);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool SendBool(IntPtr o, IntPtr s);
    }
}
