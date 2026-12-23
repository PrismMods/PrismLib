using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace PrismLib.UI.Toolkit
{
    /* A problem report for the Celestine worker, the one Celestine Client's "Report a problem" posts to: gzipped
       JSON {meta, logs}, with the home folder, the user's name and Steam IDs taken out first. A mod's report
       carries meta.mod ("Topaz 1.4.0") where the app's carries meta.final. BCL only: tools/PrismLibTest.cs
       compiles it. */
    public static class ProblemReport
    {
        public const string Endpoint = "https://celestine.preluminance.workers.dev/report";
        /// The worker's body cap.
        public const int MaxBytes = 5 * 1024 * 1024;
        public const int LogLines = 2000;

        // Letters, digits and _ on either side mean "part of a longer word" (a Korean name included).
        private const string Word = @"[\p{L}\p{N}_]";

        public static string Redact(string s, string home, string user)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var r = s;
            var h = (home ?? "").TrimEnd('/', '\\');
            if (h.Length > 0) r = Regex.Replace(r, Regex.Escape(h) + "(?!" + Word + ")", "~", RegexOptions.IgnoreCase);
            r = Regex.Replace(r, @"userdata[/\\]\d+", "userdata/<steamid>");
            r = Regex.Replace(r, @"(?<!\d)7656119\d{10}(?!\d)", "<steamid>");
            if (!string.IsNullOrEmpty(user))
                r = Regex.Replace(r, "(?<!" + Word + ")" + Regex.Escape(user) + "(?!" + Word + ")", "<user>", RegexOptions.IgnoreCase);
            return r;
        }

        /// The last `lines` lines of a file another program may still be writing; null when it can't be read.
        public static string Tail(string path, int lines)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                string text;
                using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var rd = new StreamReader(f, Encoding.UTF8)) text = rd.ReadToEnd();
                var all = text.Replace("\r\n", "\n").Split('\n');
                int from = Math.Max(0, all.Length - lines);
                return string.Join("\n", all, from, all.Length - from);
            }
            catch { return null; }
        }

        /// Gzipped {"meta": meta, "logs": logs}, every string redacted. Over MaxBytes, each log keeps ever less of
        /// its end until it fits. Meta values are strings or nested string dictionaries.
        public static byte[] Pack(IDictionary<string, object> meta, IDictionary<string, string> logs, string home, string user)
        {
            var kept = new Dictionary<string, string>();
            foreach (var kv in logs) if (kv.Value != null) kept[kv.Key] = Redact(kv.Value, home, user);
            for (int round = 0; ; round++)
            {
                var sb = new StringBuilder("{\"meta\":");
                Json(sb, meta, home, user);
                sb.Append(",\"logs\":");
                Json(sb, kept, null, null);
                sb.Append('}');
                var gz = Gzip(Encoding.UTF8.GetBytes(sb.ToString()));
                if (gz.Length <= MaxBytes || round == 8) return gz;
                foreach (var k in new List<string>(kept.Keys)) kept[k] = kept[k].Substring(kept[k].Length / 2);
            }
        }

        private static byte[] Gzip(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                using (var z = new GZipStream(ms, CompressionMode.Compress)) z.Write(data, 0, data.Length);
                return ms.ToArray();
            }
        }

        private static void Json(StringBuilder sb, object v, string home, string user)
        {
            if (v is string s) { Str(sb, home == null && user == null ? s : Redact(s, home, user)); return; }
            if (v is IDictionary d)
            {
                sb.Append('{');
                bool first = true;
                foreach (DictionaryEntry e in d)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Str(sb, e.Key.ToString());
                    sb.Append(':');
                    Json(sb, e.Value, home, user);
                }
                sb.Append('}');
                return;
            }
            sb.Append("null");
        }

        private static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        /// The report ID the worker gives back, from its {"id": "..."}; null when the answer has none.
        public static string IdOf(string answer)
        {
            var m = Regex.Match(answer ?? "", "\"id\"\\s*:\\s*\"([a-z2-7]+)\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        /* Posts `body`; blocks, so call it off the main thread. Returns the report ID, or null with `error` an
           English key: curl first, as the mods' update checks do (Mono's web clients have hung in this game),
           then WebClient. */
        public static string Send(byte[] body, out string error)
        {
            error = null;
            int status = 0;
            string answer = null;
            var file = Path.Combine(Path.GetTempPath(), "prism-report-" + Guid.NewGuid().ToString("N") + ".json.gz");
            try
            {
                File.WriteAllBytes(file, body);
                try
                {
                    var psi = new ProcessStartInfo("curl", "-sS --max-time 30 -X POST -H \"content-type: application/gzip\" --data-binary \"@"
                                                   + file + "\" -w \"\\n%{http_code}\" " + Endpoint)
                    { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                    using (var p = Process.Start(psi))
                    {
                        var output = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(40000);
                        var cut = output.LastIndexOf('\n');
                        if (cut >= 0 && int.TryParse(output.Substring(cut + 1).Trim(), out status)) answer = output.Substring(0, cut);
                    }
                }
                catch { status = 0; }
                if (status == 0)
                {
                    try
                    {
                        using (var wc = new WebClient())
                        {
                            wc.Headers[HttpRequestHeader.ContentType] = "application/gzip";
                            answer = Encoding.UTF8.GetString(wc.UploadData(Endpoint, "POST", body));
                            status = 200;
                        }
                    }
                    catch (WebException e) { status = e.Response is HttpWebResponse r ? (int)r.StatusCode : 0; }
                }
            }
            catch { status = 0; }
            finally { try { File.Delete(file); } catch { } }

            var id = status >= 200 && status < 300 ? IdOf(answer) : null;
            if (id != null) return id;
            error = status == 0 ? "Could not reach the report server. Check your internet connection."
                  : status == 429 ? "Too many reports have been sent. Wait a minute and try again."
                  : status == 413 ? "The report exceeds the 5 MB size limit. Restart the game so its log starts fresh, repeat the problem, then send again."
                  : "The report server rejected the report. Try again in a few minutes; if it keeps failing, tell the developer directly.";
            return null;
        }
    }
}
