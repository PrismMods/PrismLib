using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Facet;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* The suite menu's Report button: a note, an optional Discord name and Send, which posts the mod's logs, the game's
       and the loader's to the Celestine worker (ProblemReport), as Celestine Client's own Report does. Every Prism
       mod's menu gets it from here; the mod's logs are the *Log.txt and *.log files beside its DLL. */
    internal static class SuiteReport
    {
        internal static void Add(Facet.Window w, SuiteAdapter a)
        {
            if (w == null || a == null) return;
            try
            {
                var b = Facet.Ui.Btn(w.TitleBarRight, Words.Own("Report"), null, true);
                b.name = "report";
                Facet.Words.OnRelabel(b, () => b.text = Words.Own("Report"));
                w.TitleBarRight.Insert(0, b);
                SuiteChrome.Plain(b);
                b.style.marginRight = 6f;
                b.clicked += () => Facet.Popup.Open(b, c => Build(c, a));
            }
            catch (Exception e) { Ui.Log("Suite: report button: " + e.Message); }
        }

        private static void Build(VisualElement c, SuiteAdapter a)
        {
            var sz = Facet.Theme.For(c).Sizes;
            Facet.Ui.SetPadding(c, sz.Pad);
            c.style.width = 440f;
            var title = Facet.Ui.Text(c, Words.Own("Report a problem"), sz.Body, Role.Text, true);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            var about = Facet.Ui.Text(c, Words.Own("Sends this mod's log, the game's log and the loader's log to the developer. Your home folder, user name and Steam ID are removed first."),
                                      sz.Small, Role.TextMuted, true);
            about.style.whiteSpace = WhiteSpace.Normal;
            about.style.marginBottom = sz.Gap;

            string note = "", discord = "";
            Field(c, Words.Own("What went wrong?"), 1000, 96f, t => note = t);
            Field(c, Words.Own("Discord name (optional, for a reply)"), 64, 0f, t => discord = t);

            var row = Facet.Ui.Row(c);
            row.style.marginTop = sz.Gap;
            var status = Facet.Ui.Text(row, "", sz.Small, Role.TextMuted, true);
            status.style.flexGrow = 1f;
            status.style.flexShrink = 1f;
            status.style.whiteSpace = WhiteSpace.Normal;
            Button send = null;
            send = Facet.Ui.Btn(row, Words.Own("Send"), () =>
            {
                send.SetEnabled(false);
                status.text = Words.Own("Sending…");
                string id = null, error = null;
                bool done = false, shown = false;
                var job = Gather(a, note, discord);   // Unity's own answers, on this thread
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try { id = ProblemReport.Send(job(), out error); }
                    catch (Exception e) { error = "The report server rejected the report."; Ui.Log("Report: " + e.Message); }
                    done = true;
                });
                status.schedule.Execute(() =>
                {
                    if (!done) return;
                    shown = true;
                    if (id != null)
                    {
                        status.text = Words.OwnF("Report sent. Your report ID is {0} (copied).", id);
                        GUIUtility.systemCopyBuffer = id;
                    }
                    else { status.text = Words.Own(error); send.SetEnabled(true); }
                }).Every(100).Until(() => shown);
            }, true);
            var look = Facet.Safe.Get(a.Host, "SuiteAdapter.ReportTheme", () => a.ReportTheme, null);
            if (look != null) Facet.Theme.Set(send, look);
            Facet.Paint.Look(send, Facet.Theme.For(send).Looks.AccentButton);
        }

        /* A label over a full-width field, not a settings row: a row's label column cut these labels short. A height
           makes the field a multiline box (Controls.Text is single-line only). */
        private static void Field(VisualElement c, string label, int max, float height, Action<string> live)
        {
            var sz = Facet.Theme.For(c).Sizes;
            var l = Facet.Ui.Text(c, label, sz.Body, Role.Text, true);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginBottom = 4f;
            var f = new TextField { maxLength = max, multiline = height > 0f };
            f.style.fontSize = sz.Small;
            f.style.marginBottom = sz.Gap;
            if (f.multiline) { f.style.height = height; f.style.whiteSpace = WhiteSpace.Normal; }
            Skin.When<TextField>(f, x =>
            {
                Skin.Field(x);
                var input = x.multiline ? x.Q(className: "unity-base-text-field__input") : null;
                if (input == null) return;
                input.style.flexGrow = 1f;   // the box's height, not one line's
                input.style.unityTextAlign = TextAnchor.UpperLeft;
            });
            Cursors.Set(f, Cursors.Kind.Text);
            f.RegisterValueChangedCallback(e => live(e.newValue));
            c.Add(f);
        }

        /* Reads what only the main thread may (Application, SystemInfo) and returns the rest of the work: reading the
           logs and packing them, for a worker thread. */
        private static Func<byte[]> Gather(SuiteAdapter a, string note, string discord)
        {
            var meta = new Dictionary<string, object>
            {
                { "mod", (a.Title + " " + a.Version).Trim() },
                { "os", Application.platform == RuntimePlatform.OSXPlayer ? "macos" : Application.platform == RuntimePlatform.WindowsPlayer ? "windows" : "linux" },
                { "osVersion", SystemInfo.operatingSystem },
                { "game", new Dictionary<string, string> { { "version", Application.version } } },
                { "loader", Loader() },
                { "note", note ?? "" },
                { "discord", discord ?? "" },
            };
            string player = Application.consoleLogPath, data = Application.dataPath, modDir = null;
            bool mac = Application.platform == RuntimePlatform.OSXPlayer;
            try { modDir = Path.GetDirectoryName(a.GetType().Assembly.Location); } catch { }
            var home = Environment.GetEnvironmentVariable("HOME") ?? Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
            var user = Environment.GetEnvironmentVariable("USER") ?? Environment.GetEnvironmentVariable("USERNAME") ?? Path.GetFileName(home.TrimEnd('/', '\\'));
            return () =>
            {
                var logs = new Dictionary<string, string>();
                Put(logs, "Player.log", player);
                // The game folder: Contents/.. /.. of the .app on macOS, the _Data folder's parent elsewhere.
                var root = Path.GetDirectoryName(data);
                if (mac) root = Path.GetDirectoryName(root);
                foreach (var l in new[] { Path.Combine(root, "celestine", "Logs", "latest.log"), Path.Combine(root, "MelonLoader", "Latest.log"),
                                          Path.Combine(root, "UnityModManager", "Log.txt") })
                    if (Put(logs, "loader.log", l)) break;
                if (modDir != null && Directory.Exists(modDir))
                    foreach (var f in Directory.GetFiles(modDir))
                        if (f.EndsWith("Log.txt", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
                            Put(logs, Path.GetFileName(f), f);
                return ProblemReport.Pack(meta, logs, home, user);
            };
        }

        private static bool Put(Dictionary<string, string> logs, string name, string path)
        {
            var t = ProblemReport.Tail(path, ProblemReport.LogLines);
            if (t == null || logs.ContainsKey(name)) return false;
            logs[name] = t;
            return true;
        }

        private static string Loader()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var n = asm.GetName().Name;
                if (n == "Celestine.Core") return "celestine";
                if (n == "MelonLoader") return "melonloader";
            }
            return "umm";
        }
    }
}
