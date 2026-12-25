using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace PrismLib.UI.Toolkit
{
    /* What ModUpdate decides and writes, without the game: tools/check-update.sh runs it offline. */
    internal static class UpdateFeed
    {
        internal sealed class Release { internal string Tag, Url, Sha256; }

        private static readonly Regex Tags = new Regex(@"^v?(\d+(?:\.\d+){1,3})(?:-([0-9A-Za-z.-]+))?$", RegexOptions.CultureInvariant);

        private static bool Read(string tag, out Version core, out string pre)
        {
            Match m = Tags.Match(tag ?? "");
            core = null;
            pre = m.Groups[2].Value;
            // A missing part would otherwise count as less than zero.
            return m.Success && Version.TryParse(m.Groups[1].Value, out core)
                && (core = new Version(core.Major, core.Minor, Math.Max(0, core.Build), Math.Max(0, core.Revision))) != null;
        }

        /// As semver orders them, but a10 comes after a2. Neither may be anything but a version.
        internal static int Compare(string a, string b)
        {
            Version x, y; string p, q;
            if (!Read(a, out x, out p) || !Read(b, out y, out q)) throw new FormatException(a + " / " + b);
            int c = x.CompareTo(y);
            if (c != 0 || p == q) return c;
            if (p == "" || q == "") return p == "" ? 1 : -1;
            MatchCollection ps = Regex.Matches(p, @"\d+|\D+"), qs = Regex.Matches(q, @"\d+|\D+");
            for (int i = 0; i < Math.Min(ps.Count, qs.Count); i++)
            {
                long m, n;
                c = long.TryParse(ps[i].Value, out m) && long.TryParse(qs[i].Value, out n) ? m.CompareTo(n) : string.CompareOrdinal(ps[i].Value, qs[i].Value);
                if (c != 0) return c;
            }
            return ps.Count.CompareTo(qs.Count);
        }

        /// The newest release in GitHub's list that is newer than the installed one and has a zip for this build: "<asset>.zip" or
        /// "<asset>-<version>.zip". A beta is only for who has one. null when there is none.
        internal static Release Newest(string json, string installed, string asset)
        {
            Version core; string pre;
            if (!Read(installed, out core, out pre)) return null;
            bool betas = pre != "";
            Release best = null;
            foreach (JToken release in JArray.Parse(json))
            {
                string tag = (string)release["tag_name"];
                if ((bool?)release["draft"] == true || !Read(tag, out core, out pre) || pre != "" && !betas) continue;
                if (Compare(tag, best != null ? best.Tag : installed) <= 0) continue;
                foreach (JToken file in release["assets"] as JArray ?? new JArray())
                {
                    string name = (string)file["name"] ?? "", digest = (string)file["digest"] ?? "";
                    if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || !digest.StartsWith("sha256:", StringComparison.Ordinal)) continue;
                    if (name.Length != asset.Length + 4 && !name.StartsWith(asset + "-", StringComparison.OrdinalIgnoreCase) || !name.StartsWith(asset, StringComparison.OrdinalIgnoreCase)) continue;
                    best = new Release { Tag = tag, Url = (string)file["browser_download_url"], Sha256 = digest.Substring(7) };
                    break;
                }
            }
            return best;
        }

        internal static bool Matches(byte[] file, string sha256)
        {
            using (var sha = SHA256.Create())
                return string.Equals(BitConverter.ToString(sha.ComputeHash(file)).Replace("-", ""), sha256, StringComparison.OrdinalIgnoreCase);
        }

        /// Writes what the zip has under top ("" for all of it) into a folder. All of it is unpacked beside its place before the first file is replaced.
        internal static void Unpack(byte[] zip, string into, string top)
        {
            const string fresh = ".prismnew", old = ".prismold";
            string root = Path.GetFullPath(into).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var ready = new List<string>();
            try
            {
                using (var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string name = entry.FullName.Replace('\\', '/');
                        if (name.EndsWith("/") || !name.StartsWith(top, StringComparison.OrdinalIgnoreCase)) continue;
                        string to = Path.GetFullPath(Path.Combine(root, name.Substring(top.Length)));
                        if (!to.StartsWith(root, StringComparison.Ordinal)) throw new InvalidDataException("leaves the folder: " + name);
                        Directory.CreateDirectory(Path.GetDirectoryName(to));
                        ready.Add(to);
                        using (Stream from = entry.Open()) using (FileStream file = File.Create(to + fresh)) from.CopyTo(file);
                    }
                if (ready.Count == 0) throw new InvalidDataException("nothing in it for this mod");
                foreach (string to in ready)
                {
                    if (File.Exists(to))
                    {
                        // Windows does not let go of a DLL that is running, but lets it be renamed.
                        try { File.Delete(to); }
                        catch { File.Delete(to + old); File.Move(to, to + old); }
                    }
                    File.Move(to + fresh, to);
                }
            }
            finally { foreach (string to in ready) if (File.Exists(to + fresh)) File.Delete(to + fresh); }
        }
    }
}
