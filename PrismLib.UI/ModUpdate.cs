using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading;
using PrismLib.UI.Toolkit;
using TMPro;
using UnityEngine;

namespace PrismLib.UI
{
    /* A mod that keeps itself up to date: once per session it asks GitHub for the mod's releases, offers a newer one on a toast,
       and when that is clicked installs it and offers to restart. With Auto it installs it unasked, for the next start of the game, and
       only says that it did. Being offline is not news and says nothing.

       Topaz, Sapphire and Quartz have their own, with pages about it; this is for a mod that has none.

           _update = new ModUpdate("Stats", version, "Stats", modFolder, "Stats/", Log);   // UMM: the zip holds the mod's folder
           _update = new ModUpdate("Stats", version, "ML-Stats", gameFolder, "", Log);     // MelonLoader: the zip holds the game's folders
           _update.Tick();                                                                 // every frame

       The download runs on a thread that touches nothing of Unity's; Tick shows what it is at. */
    public sealed class ModUpdate : IDisposable
    {
        private const int Quiet = 0, Found = 1, Loading = 2, Installed = 3, Failed = 4;
        private readonly string _mod, _version, _asset, _into, _top;
        private readonly Action<string> _log;
        private volatile int _state;
        private UpdateFeed.Release _release;
        private volatile float _progress;
        private bool _asked, _offered;
        // A mod reloaded while its update comes in has two of these.
        private static readonly object One = new object();
        // The bench has releases of its own.
        internal static string From = "https://api.github.com/repos/PrismMods/";

        /// Installs a newer version without being asked. Set it before the first Tick.
        public bool Auto { get; set; }
        private Toast _toast;

        /// mod: its name, which is also its repository's under PrismMods. asset: how its zip for this loader is called, without the version.
        /// into: where the files under `top` of the zip go.
        public ModUpdate(string mod, string version, string asset, string into, string top, Action<string> log)
        {
            _mod = mod; _version = version; _asset = asset; _into = into; _top = top; _log = log;
        }

        /// Main thread, every frame.
        public void Tick()
        {
            // The first frames are busy enough.
            if (!_asked && Time.frameCount > 120) { _asked = true; Work(Check); }
            if (_state == Quiet && _toast == null) return;
            if (_state == Installed && !_offered && !Auto)
            {
                _offered = true;
                MethodInfo get = Shared("Get", 2), set = Shared("Set", 2);
                const string key = "update.restart";   // PrismLib's Prism.RestartKey
                int choice;
                if (get == null || set == null) RestartPrompt.Request(_mod, null, null);
                else RestartPrompt.Request(_mod, () => int.TryParse((string)get.Invoke(null, new object[] { key, null }), out choice) ? choice : RestartPrompt.Ask, v => set.Invoke(null, new object[] { key, v.ToString() }));
            }
            if (_toast == null)
            {
                _toast = new Toast(_mod);
                _toast.Theme.Font = GameFont();
            }
            _toast.Set(Said());
            _toast.Tick();
        }

        // PrismLib.UI has no reference to PrismLib.dll, which may be missing.
        private static MethodInfo Shared(string method, int arguments)
        {
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                if (a.GetName().Name == "PrismLib")
                {
                    MethodInfo m = a.GetType("PrismLib.Config")?.GetMethod(method, BindingFlags.Public | BindingFlags.Static);
                    return m != null && m.GetParameters().Length == arguments ? m : null;
                }
            return null;
        }

        // TextMeshPro's own default has no Hangul; the game has a font for every language. null (the default) in a game without it.
        private static TMP_FontAsset GameFont()
        {
            try
            {
                foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    MethodInfo of = a.GetType("RDString")?.GetMethod("GetFontDataForLanguage", new[] { typeof(SystemLanguage) });
                    if (of == null) continue;
                    object data = of.Invoke(null, new object[] { Words.IsKorean() ? SystemLanguage.Korean : SystemLanguage.English });
                    return data.GetType().GetField("fontTMP")?.GetValue(data) as TMP_FontAsset;
                }
            }
            catch { }
            return null;
        }

        private ToastContent Said()
        {
            string tag = _release?.Tag;
            switch (_state)
            {
                case Found: return new ToastContent { Key = "found", Title = Words.OwnF("{0} {1} is available", _mod, tag), Hint = Words.Own("Click to update"), AutoHide = true, OnClick = () => { _state = Loading; Work(Install); } };
                case Loading: return new ToastContent { Key = "loading", Title = Words.OwnF("Downloading {0} {1}…", _mod, tag), Hint = Mathf.RoundToInt(_progress * 100f) + "%", Progress = _progress };
                case Installed: return new ToastContent { Key = "installed", Title = Words.OwnF("{0} {1} is installed", _mod, tag), Hint = Words.Own("Restart the game to apply it"), AutoHide = true };
                case Failed: return new ToastContent { Key = "failed", Title = Words.OwnF("{0} could not be updated", _mod), Hint = Words.Own("Restart the game to try again"), AutoHide = true };
                default: return null;
            }
        }

        private void Work(Action what)
        {
            new Thread(() =>
            {
                try { what(); }
                catch (Exception e)
                {
                    _log("update: " + e.Message);
                    if (_state == Loading) _state = Failed;
                }
            }) { IsBackground = true, Name = _mod + " update" }.Start();
        }

        private void Check()
        {
            _release = UpdateFeed.Newest(System.Text.Encoding.UTF8.GetString(Get(From + _mod + "/releases?per_page=30")), _version, _asset);
            _log(_release == null ? "update: up to date (" + _version + ")" : "update: " + _release.Tag + " is available");
            if (_release == null) return;
            if (Auto) Install(); else _state = Found;
        }

        private void Install()
        {
            byte[] zip = Get(_release.Url);
            if (!UpdateFeed.Matches(zip, _release.Sha256)) throw new InvalidDataException("the download is not the file that was published");
            lock (One) UpdateFeed.Unpack(zip, _into, _top);
            _log("update: installed " + _release.Tag + ", from the next start on");
            _state = Installed;
        }

        private byte[] Get(string url)
        {
            // Mono's default list predates GitHub dropping everything below TLS 1.2.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var ask = (HttpWebRequest)WebRequest.Create(url);
            ask.UserAgent = "PrismMods-update";   // GitHub refuses a request without one
            ask.Timeout = ask.ReadWriteTimeout = 20000;
            using (WebResponse answer = ask.GetResponse())
            using (Stream from = answer.GetResponseStream())
            using (var to = new MemoryStream())
            {
                var part = new byte[65536];
                for (int n; (n = from.Read(part, 0, part.Length)) > 0;)
                {
                    to.Write(part, 0, n);
                    if (answer.ContentLength > 0) _progress = Mathf.Min(1f, to.Length / (float)answer.ContentLength);
                }
                return to.ToArray();
            }
        }

        public void Dispose()
        {
            _toast?.Dispose();
            _toast = null;
        }
    }
}
