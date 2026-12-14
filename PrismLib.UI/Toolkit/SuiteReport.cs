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
                Facet.Popup form = null;
                b.clicked += () => form = Facet.Popup.Open(b, c => Build(c, a, b, () => form?.Close()));
            }
            catch (Exception e) { Ui.Log("Suite: report button: " + e.Message); }
        }

        private static void Build(VisualElement c, SuiteAdapter a, VisualElement owner, Action close)
        {
            FormParts.Frame(c, Words.Own("Report a problem"), Words.Own("Sends this mod's log, the game's log and the loader's log to the developer. Your home folder, user name and Steam ID are removed first."), 440f);
            // The draft survives closing the form and restarting the game, in the menu host's store, until it is sent.
            string note = Draft(a, NoteKey), discord = Draft(a, DiscordKey);
            var what = FormParts.TextArea(c, Words.Own("What went wrong?"), true, 1000, 96f, t => { note = t; Keep(a, NoteKey, t); });
            var who = FormParts.Field(c, Words.Own("Discord name (optional, for a reply)"), false, 64, t => { discord = t; Keep(a, DiscordKey, t); });
            what.SetValueWithoutNotify(note);
            who.SetValueWithoutNotify(discord);

            var row = FormParts.Footer(c, out var status);
            if (c.parent != null) FocusRing.PointerBlurs(c.parent);
            Button send = null;
            Action post = () =>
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
                        GUIUtility.systemCopyBuffer = id;
                        Keep(a, NoteKey, "");
                        Keep(a, DiscordKey, "");
                        close();   // the form is done; the ID stays on screen in a notice until OK
                        PointerBlurs(Facet.Popup.Confirm(owner, Words.OwnF("Report sent. Your report ID is {0} (copied).", id), null, null, o => o.Cancel = null));
                    }
                    else { status.text = Words.Own(error); send.SetEnabled(true); }
                }).Every(100).Until(() => shown);
            };
            // A click on Send asks first, so a stray click sends nothing.
            send = Facet.Ui.Btn(row, Words.Own("Send"), () =>
            {
                if (string.IsNullOrWhiteSpace(note)) { status.text = Words.Own("Describe what went wrong first."); what.Focus(); return; }
                status.text = "";
                var ask = Facet.Popup.Confirm(c, Words.Own("Send this report to the developer?"), null, yes => { if (yes) post(); }, o => o.Ok = Words.Own("Send"));
                PointerBlurs(ask);
            }, true);
            var look = Facet.Safe.Get(a.Host, "SuiteAdapter.ReportTheme", () => a.ReportTheme, null);
            if (look != null) Facet.Theme.Set(send, look);
            Facet.Paint.Look(send, Facet.Theme.For(send).Looks.AccentButton);
        }

        /* Facet's popup and modal surfaces are not PrismLib's, so a pressed button took focus and faded its focus
           border in under the pointer (the dialog's Cancel flickered). Wired like PrismLib's own surfaces: only
           keyboard focus shows a ring. */
        private static void PointerBlurs(Facet.Popup p)
        {
            if (p?.Content?.parent != null) FocusRing.PointerBlurs(p.Content.parent);
        }

        private const string NoteKey = "report.note", DiscordKey = "report.discord";

        // The store is flat key=value lines, so a value is kept URI-escaped: a note's line breaks would end its line.
        private static string Draft(SuiteAdapter a, string key)
        {
            var v = a.Host?.Read(key);
            try { return string.IsNullOrEmpty(v) ? "" : Uri.UnescapeDataString(v); } catch { return ""; }
        }

        private static void Keep(SuiteAdapter a, string key, string value) => a.Host?.Write(key, Uri.EscapeDataString(value ?? ""));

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
