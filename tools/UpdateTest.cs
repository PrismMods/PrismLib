using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using PrismLib.UI.Toolkit;

// Offline check of the rules a mod updates itself by (UpdateFeed): run by tools/check-update.sh.
static class UpdateTest
{
    static int _fail;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what); if (!ok) _fail++; }

    static string Asset(string name, string digest = "sha256:aa") => "{\"name\":\"" + name + "\",\"browser_download_url\":\"https://github.com/x/" + name + "\",\"digest\":" + (digest == null ? "null" : "\"" + digest + "\"") + "}";
    static string Release(string tag, params string[] assets) => "{\"tag_name\":\"" + tag + "\",\"draft\":false,\"prerelease\":true,\"body\":\"\\\"tag_name\\\": \\\"v9.9.9\\\"\",\"assets\":[" + string.Join(",", assets) + "]}";
    static string Pick(string installed, string asset, params string[] releases)
    {
        var found = UpdateFeed.Newest("[" + string.Join(",", releases) + "]", installed, asset);
        return found == null ? "none" : found.Tag + " " + Path.GetFileName(found.Url);
    }

    static byte[] Zip(params string[] files)
    {
        using (var ms = new MemoryStream())
        {
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                foreach (string file in files)
                {
                    var entry = zip.CreateEntry(file);
                    if (!file.EndsWith("/")) using (var w = new StreamWriter(entry.Open())) w.Write("new " + file);
                }
            return ms.ToArray();
        }
    }

    static int Main()
    {
        string[] order = { "0.9", "v1.0.0-a2", "v1.0.0-a10", "1.0.0-b1", "1.0.0-rc1", "1.0.0", "1.0.0.1", "v1.0.2", "1.0.10", "2.0" };
        Check(Enumerable.Range(1, order.Length - 1).All(i => UpdateFeed.Compare(order[i - 1], order[i]) < 0 && UpdateFeed.Compare(order[i], order[i - 1]) > 0), "versions come in the right order");
        Check(UpdateFeed.Compare("v1.2", "1.2.0.0") == 0, "missing parts are zero");

        string cam3 = Release("v0.3.0", Asset("CamDisplay.zip"), Asset("CamDisplayUmm.zip")), cam4 = Release("v0.4.0", Asset("CamDisplayUmm.zip"));
        Check(Pick("0.2.0", "CamDisplay", cam3) == "v0.3.0 CamDisplay.zip" && Pick("0.2.0", "CamDisplayUmm", cam3) == "v0.3.0 CamDisplayUmm.zip", "each loader gets its own file");
        Check(Pick("0.2.0", "CamDisplay", cam4, cam3) == "v0.3.0 CamDisplay.zip", "a release without one is passed over");
        Check(Pick("0.2.0", "CamDisplayUmm", cam3, cam4) == "v0.4.0 CamDisplayUmm.zip", "the newest, whatever the order");
        Check(Pick("0.3.0", "CamDisplay", cam3) == "none" && Pick("0.3.1", "CamDisplay", cam3) == "none", "nothing for the same version or a newer one");
        string stats = Release("v1.1.0", Asset("ML-Stats-1.1.0.zip"), Asset("Stats-1.1.0.zip"));
        Check(Pick("1.0.0", "Stats", stats) == "v1.1.0 Stats-1.1.0.zip" && Pick("1.0.0", "ML-Stats", stats) == "v1.1.0 ML-Stats-1.1.0.zip", "a version in the file's name");
        string beta = Release("v1.2.0-b1", Asset("Stats-1.2.0-b1.zip"));
        Check(Pick("1.0.0", "Stats", beta, stats) == "v1.1.0 Stats-1.1.0.zip" && Pick("1.1.0-b2", "Stats", beta, stats) == "v1.2.0-b1 Stats-1.2.0-b1.zip", "a beta only for who has one");
        Check(Pick("1.0.0", "Stats", Release("latest", Asset("Stats.zip"))) == "none", "a tag that is no version");
        Check(Pick("1.0.0", "Stats", Release("v1.1.0", Asset("Stats.zip", null))) == "none" && Pick("1.0.0", "Stats", Release("v1.1.0", Asset("Stats.zip", "md5:aa"))) == "none", "a file nothing can be checked against");
        Check(Pick("dev", "Stats", stats) == "none", "an unknown version is left alone");

        byte[] some = Encoding.UTF8.GetBytes("some file");
        string sha = BitConverter.ToString(SHA256.Create().ComputeHash(some)).Replace("-", "");
        Check(UpdateFeed.Matches(some, sha.ToLowerInvariant()) && UpdateFeed.Matches(some, sha) && !UpdateFeed.Matches(some, "aa"), "the file is the one that was published");

        string root = Path.Combine(Path.GetTempPath(), "prismupdatetest-" + Guid.NewGuid().ToString("N"));
        string mod = Path.Combine(root, "Mods", "My Stats");
        try
        {
            Directory.CreateDirectory(mod);
            File.WriteAllText(Path.Combine(mod, "Stats.dll"), "old"); File.WriteAllText(Path.Combine(mod, "Settings.xml"), "mine");
            UpdateFeed.Unpack(Zip("Stats/", "Stats/Stats.dll", "Stats/sub/a.txt", "Other/x.txt", "readme.txt"), mod, "Stats/");
            Check(File.ReadAllText(Path.Combine(mod, "Stats.dll")) == "new Stats/Stats.dll" && File.Exists(Path.Combine(mod, "sub", "a.txt")), "files land in the mod's own folder, whatever it is called");
            Check(File.ReadAllText(Path.Combine(mod, "Settings.xml")) == "mine", "the player's stay");
            Check(Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length == 3, "nothing else is written, and nothing left over");
            UpdateFeed.Unpack(Zip("Mods/Stats.dll", "UserLibs/a.dll"), root, "");
            Check(File.Exists(Path.Combine(root, "Mods", "Stats.dll")) && File.Exists(Path.Combine(root, "UserLibs", "a.dll")), "MelonLoader's go into the game's folder");
            bool refused = false;
            try { UpdateFeed.Unpack(Zip("Stats/b.txt", "Stats/../../../evil.txt"), mod, "Stats/"); } catch (InvalidDataException) { refused = true; }
            Check(refused && !File.Exists(Path.Combine(mod, "b.txt")) && !File.Exists(Path.Combine(root, "evil.txt")) && !File.Exists(Path.Combine(root, "..", "evil.txt")), "a file that would leave the folder stops all of it");
            refused = false;
            try { UpdateFeed.Unpack(Zip("Else/Stats.dll"), mod, "Stats/"); } catch (InvalidDataException) { refused = true; }
            Check(refused, "a zip with nothing for this mod is no update");
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine(_fail == 0 ? "ALL PASS" : _fail + " FAILED");
        return _fail == 0 ? 0 : 1;
    }
}
