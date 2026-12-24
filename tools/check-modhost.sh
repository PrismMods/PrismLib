#!/usr/bin/env bash
# PrismModHost, offline: its folders, the settings file and import, retiring a UMM copy, and the payload
# resolver, each against a throwaway game folder.
#
#   ./tools/check-modhost.sh [path/to/PrismModHost.cs]
#
# The import and the rename touch a player's own files, so what they leave alone is checked as
# closely as what they do. Fake assemblies stand in for PrismLib.UI and Facet.
set -euo pipefail
cd "$(dirname "$0")/.."
HOST="${1:-bootstrap/PrismModHost.cs}"
W=$(mktemp -d)
trap 'chmod -R u+rwx "$W" 2>/dev/null; rm -rf "$W"' EXIT

cat > "$W/t.cs" <<'CS'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PrismLib.Bootstrap;
public static class T {   // public: XmlSerializer reads only public types
    const string Off = "Info.json.disabled";
    static int bad, n;
    static string work;
    static List<string> logs, warnings;

    static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what); if (!ok) bad++; }
    static string Game() { string g = Path.Combine(work, "game" + n++); Directory.CreateDirectory(g); return g; }
    static void Put(string root, string rel, string text) {
        string p = Path.Combine(root, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p));
        File.WriteAllText(p, text);
    }
    static string Info(string id) { return "{\n  \"Id\": \"" + id + "\",\n  \"Version\": \"1.4.1\"\n}"; }
    static string Read(string root, string rel) { string p = Path.Combine(root, rel); return File.Exists(p) ? File.ReadAllText(p) : null; }
    // Every file under a folder with its text, so "unchanged" means names and contents.
    static string Tree(string dir) {
        if (!Directory.Exists(dir)) return "";
        return string.Join("|", Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
            .Select(f => f.Substring(dir.Length + 1).Replace('\\', '/') + "=" + File.ReadAllText(f)).OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }
    static string Names(string dir) {
        if (!Directory.Exists(dir)) return "";
        return string.Join(" ", Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
            .Select(f => f.Substring(dir.Length + 1).Replace('\\', '/')).OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }
    static PrismModHost Watch(PrismModHost h) {
        logs = new List<string>(); warnings = new List<string>();
        h.Log = logs.Add; h.Warning = warnings.Add;
        return h;
    }
    static PrismModHost Ml(string game) { return Watch(PrismModHost.Melon("Topaz", "1.5.0", game)); }
    static void Chmod(string mode, string path) { using (var p = Process.Start("chmod", mode + " \"" + path + "\"")) p.WaitForExit(); }

    static void Folders() {
        string g = Game();
        var m = PrismModHost.Melon("Topaz", "1.5.0", g + "/");
        Check(m.Id == "Topaz" && m.Version == "1.5.0", "melon: id and version");
        Check(m.Data == Path.Combine(g, "UserData", "Topaz") && Directory.Exists(m.Data), "melon: player files in UserData/Topaz, created");
        Check(m.Payload == Path.Combine(g, "Mods", "TopazFiles"), "melon: shipped files in Mods/TopazFiles");
        Check(m.ModsRoot == Path.Combine(g, "Mods") && m.InstallRoot == g, "melon: PrismLib under Mods, zip unpacks at the game root");
        Check(m.AssetPrefix == "ML-Topaz", "melon: zip name starts ML-Topaz");
        string dir = Path.Combine(g, "UMMMods", "Topaz");
        var u = PrismModHost.Umm("Topaz", "1.5.0", dir + "/");
        Check(u.Data == dir && u.Payload == dir, "umm: one folder for both, without the trailing slash");
        Check(u.ModsRoot == Path.Combine(g, "UMMMods") && u.InstallRoot == u.ModsRoot && u.AssetPrefix == "Topaz", "umm: installs beside itself, zip name starts Topaz");
    }

    static void ImportFromUmmMods() {
        string g = Game(), src = Path.Combine(g, "UMMMods", "Topaz");
        Put(src, "Info.json", Info("Topaz")); Put(src, "Settings.xml", "<s/>"); Put(src, "keycounts.txt", "9");
        Put(src, "Profiles/a.xml", "a"); Put(src, "Fonts/x.ttf", "x"); Put(src, "Fonts/mine.bundle", "b");
        foreach (var junk in new[] { "Topaz.dll", "Topaz.dll.34889.cache", "PrismLib.bundle", "Resources/s.ttf", "TopazLog.txt",
                                     "selftest.log", "Settings.xml.tmp", "PrismLib.UI.dll.old", "Topaz.dll.new", "Topaz.dll.sapnew" })
            Put(src, junk, "junk");
        string before = Tree(src);
        var h = Ml(g); h.ImportUserFiles();
        Check(Names(h.Data) == "Fonts/mine.bundle Fonts/x.ttf Profiles/a.xml Settings.xml keycounts.txt", "import-from-ummmods: the player's files and nothing else (" + Names(h.Data) + ")");
        Check(Read(h.Data, "Settings.xml") == "<s/>" && Read(h.Data, "Profiles/a.xml") == "a", "import-from-ummmods: contents came over");
        Check(Tree(src) == before, "import-from-ummmods: the old copy is unchanged");
        Check(logs.Count == 1 && warnings.Count == 0, "import-from-ummmods: one log line, no warning");
    }

    static void ImportOnce() {
        string g = Game(); var h = Ml(g);
        Put(g, "UMMMods/Topaz/Info.json", Info("Topaz")); Put(g, "UMMMods/Topaz/Settings.xml", "old"); Put(g, "UMMMods/Topaz/keycounts.txt", "9");
        Put(h.Data, "Settings.xml", "mine");
        h.ImportUserFiles();
        Check(Tree(h.Data) == "Settings.xml=mine", "import-once: a mod with settings of its own takes nothing");
    }

    static void ImportKeepsExisting() {
        string g = Game(); var h = Ml(g);
        Put(g, "UMMMods/Topaz/Info.json", Info("Topaz")); Put(g, "UMMMods/Topaz/Settings.xml", "old"); Put(g, "UMMMods/Topaz/keycounts.txt", "9");
        Put(h.Data, "keycounts.txt", "50");
        h.ImportUserFiles();
        Check(Tree(h.Data) == "Settings.xml=old|keycounts.txt=50", "import-keeps: a file already there is never overwritten");
    }

    static void ImportNewest() {
        foreach (var newer in new[] { "Mods", "UMMMods" }) {
            string g = Game(); var h = Ml(g);
            foreach (var root in new[] { "Mods", "UMMMods" }) {
                Put(g, root + "/Topaz/Info.json", Info("Topaz")); Put(g, root + "/Topaz/Settings.xml", root);
                File.SetLastWriteTimeUtc(Path.Combine(g, root, "Topaz", "Settings.xml"), new DateTime(2026, 1, root == newer ? 2 : 1));
            }
            h.ImportUserFiles();
            Check(Read(h.Data, "Settings.xml") == newer, "import-newest: the later settings win (" + newer + ")");
        }
    }

    static void ImportForeign() {
        string g = Game(); var h = Ml(g);
        Put(g, "UMMMods/Topaz/Info.json", Info("SomethingElse")); Put(g, "UMMMods/Topaz/Settings.xml", "x");
        Put(g, "Mods/Topaz/Settings.xml", "no info at all");
        h.ImportUserFiles(); h.RetireUmmCopy();
        Check(Names(h.Data) == "" && File.Exists(Path.Combine(g, "UMMMods/Topaz/Info.json")), "import-foreign-id: another mod's folder is left alone");
    }

    static void ImportNeedsSettings() {
        string g = Game(); var h = Ml(g);
        Put(g, "UMMMods/Topaz/Info.json", Info("Topaz")); Put(g, "UMMMods/Topaz/keycounts.txt", "9");
        h.ImportUserFiles();
        Check(Names(h.Data) == "" && logs.Count == 0, "import-needs-settings: a copy that never saved is no source");
    }

    // A 1.x Topaz that updated itself in place still runs from <loader>/Bismuth.
    static void OldFolderName() {
        string g = Game(); var h = Ml(g);
        Put(g, "UMMMods/Bismuth/Info.json", Info("Topaz")); Put(g, "UMMMods/Bismuth/Settings.xml", "s");
        h.ImportUserFiles(); h.RetireUmmCopy();
        Check(Read(h.Data, "Settings.xml") == "s", "old-folder-name: found by its id, not its folder");
        // FromBismuth deletes a Bismuth folder that holds "Info.json.retired".
        Check(Names(Path.Combine(g, "UMMMods/Bismuth")) == Off + " Settings.xml", "old-folder-name: retired under a name FromBismuth does not delete");
    }

    static void ImportUnreadable() {
        string g = Game(), src = Path.Combine(g, "UMMMods", "Topaz"); var h = Ml(g);
        Put(src, "Info.json", Info("Topaz")); Put(src, "Settings.xml", "s"); Put(src, "Profiles/a.xml", "a"); Put(src, "keycounts.txt", "9");
        Chmod("000", Path.Combine(src, "Profiles/a.xml"));
        bool early = false;
        h.Warning = m => { warnings.Add(m); early |= File.Exists(Path.Combine(h.Data, "Settings.xml")); };
        h.ImportUserFiles();
        Check(Names(h.Data) == "Settings.xml keycounts.txt", "import-unreadable: the other files still come over (" + Names(h.Data) + ")");
        Check(warnings.Count == 1 && warnings[0].Contains("a.xml"), "import-unreadable: one warning names the file");
        Check(warnings.Count == 1 && !early, "import-unreadable: settings come last, so an import cut short runs again");
    }

    static void ImportBack() {
        string g = Game(), dir = Path.Combine(g, "UMMMods", "Topaz");   // under UMMBridge, where a retire would hit it
        Put(dir, "Info.json", Info("Topaz")); Put(g, "UserData/Topaz/Settings.xml", "ml"); Put(g, "UserData/Topaz/TopazLog.txt", "log");
        var u = Watch(PrismModHost.Umm("Topaz", "1.5.0", dir));
        u.ImportUserFiles(); u.RetireUmmCopy();
        Check(Tree(dir) == "Info.json=" + Info("Topaz") + "|Settings.xml=ml", "import-back: a UMM build takes the ML build's files and never retires itself");
    }

    static void Retire() {
        string g = Game(); var h = Ml(g);
        Put(g, "UMMMods/Topaz/Info.json", Info("Topaz")); Put(g, "UMMMods/Topaz/Topaz.dll", "d"); Put(g, "Mods/Topaz/Info.json", Info("Topaz"));
        h.RetireUmmCopy();
        Check(Names(Path.Combine(g, "UMMMods/Topaz")) == Off + " Topaz.dll" && logs.Count == 1, "retire: only Info.json is renamed, one log line");
        Check(File.Exists(Path.Combine(g, "Mods/Topaz/Info.json")), "retire: a copy in Mods, which MelonLoader never runs, is left alone");
        h.RetireUmmCopy();
        Check(logs.Count == 1 && warnings.Count == 0, "retire: a second call does nothing");
        Put(g, "UMMMods/Topaz/Settings.xml", "s"); h.ImportUserFiles();
        Check(Read(h.Data, "Settings.xml") == "s", "retire: a retired copy is still an import source");
        Put(g, "UMMMods/Topaz/Info.json", "{\"Id\":\"Topaz\",\"Version\":\"2\"}");
        h.RetireUmmCopy();
        Check(Names(Path.Combine(g, "UMMMods/Topaz")) == Off + " Settings.xml Topaz.dll" && Read(g, "UMMMods/Topaz/" + Off).Contains("\"2\"") && warnings.Count == 0,
              "retire: a reinstalled copy is retired again");
    }

    static void RetireReadonly() {
        string g = Game(), dir = Path.Combine(g, "UMMMods", "Topaz"); var h = Ml(g);
        Put(dir, "Info.json", Info("Topaz"));
        Chmod("555", dir);
        try { h.RetireUmmCopy(); Check(warnings.Count == 1 && File.Exists(Path.Combine(dir, "Info.json")), "retire-readonly: one warning, no exception"); }
        catch (Exception e) { Check(false, "retire-readonly: threw " + e.GetType().Name); }
        Chmod("755", dir);
    }

    // The shape of a mod's settings class: public fields, a list, text that XML must escape.
    public class Settings { public int Size = 5; public string Name = "a"; public List<string> Shapes = new List<string>(); }
    public class Broken { public int A = 1; public int Bad { get { throw new Exception("no"); } set { } } }

    static void SettingsFile() {
        string g = Game(); var h = Ml(g); string file = Path.Combine(h.Data, "Settings.xml");
        Check(h.LoadSettings<Settings>().Size == 5 && !File.Exists(file) && warnings.Count == 0, "settings: no file gives the defaults, quietly");
        for (int size = 7; size < 9; size++) {   // the first save creates the file, the second replaces it
            h.SaveSettings(new Settings { Size = size, Name = "<\u00e9 & \ud55c>", Shapes = { "x", "y" } });
            var s = h.LoadSettings<Settings>();
            Check(s.Size == size && s.Name == "<\u00e9 & \ud55c>" && string.Join(",", s.Shapes.ToArray()) == "x,y", "settings: come back as saved (" + size + ")");
        }
        Check(Names(h.Data) == "Settings.xml" && warnings.Count == 0, "settings: nothing else is left behind");
        // Files written by UMM: a StreamWriter's UTF-8, and elements this version no longer has.
        Put(h.Data, "Settings.xml", "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Settings xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">\n  <Size>9</Size>\n  <Gone>1</Gone>\n</Settings>");
        Check(h.LoadSettings<Settings>().Size == 9 && warnings.Count == 0, "settings: a file saved through UMM loads");
    }

    static void SettingsUnreadable() {
        string g = Game(); var h = Ml(g);
        Put(h.Data, "Settings.xml", "<Settings><Size>7");
        Check(h.LoadSettings<Settings>().Size == 5 && warnings.Count == 1, "settings-unreadable: the defaults, and one warning");
        h.SaveSettings(new Settings());
        Check(Read(h.Data, "Settings.xml.bad") == "<Settings><Size>7", "settings-unreadable: the broken file is kept beside the new one");
    }

    static void SettingsSaveFails() {
        string g = Game(); var h = Ml(g);
        Put(h.Data, "Settings.xml", "mine");
        h.SaveSettings(new Broken());
        Check(Read(h.Data, "Settings.xml") == "mine" && warnings.Count == 1, "settings-save-fails: half-written settings never replace the file");
        Chmod("555", h.Data);
        h.SaveSettings(new Settings());
        Chmod("755", h.Data);
        Check(Read(h.Data, "Settings.xml").Contains("<Settings") && warnings.Count == 1, "settings-save-fails: a file that can't be replaced is written in place");
        Put(h.Data, "Settings.xml", "mine");
        Chmod("444", Path.Combine(h.Data, "Settings.xml")); Chmod("555", h.Data);
        h.SaveSettings(new Settings());
        Chmod("755", h.Data);
        Check(Read(h.Data, "Settings.xml") == "mine" && warnings.Count == 2, "settings-save-fails: a file that can't be written at all is a warning");
    }

    static void NothingThere() {
        string g = Game();
        var h = PrismModHost.Melon("Topaz", "1.5.0", g);   // no Log or Warning set, no Mods or UMMMods
        try { h.ImportUserFiles(); h.RetireUmmCopy(); Check(Names(h.Data) == "", "clean install: nothing to do, nothing thrown"); }
        catch (Exception e) { Check(false, "clean install: threw " + e); }
    }

    static int Main(string[] a) {
        work = a[0];
        foreach (var t in new Action[] { Folders, ImportFromUmmMods, ImportOnce, ImportKeepsExisting, ImportNewest, ImportForeign, ImportNeedsSettings,
                                         OldFolderName, ImportUnreadable, ImportBack, Retire, RetireReadonly,
                                         SettingsFile, SettingsUnreadable, SettingsSaveFails, NothingThere })
            try { t(); } catch (Exception e) { Check(false, t.Method.Name + " threw " + e.GetType().Name + ": " + e.Message); }
        return bad;
    }
}
CS
mcs -r:System.Xml.dll -out:"$W/t.exe" "$W/t.cs" "$HOST"
mkdir -p "$W/games"
set +e
mono "$W/t.exe" "$W/games"
BAD=$?
set -e

# Two MelonLoader mods, each a flat DLL in Mods/ with its own PrismLib.UI in <Mod>Files/$LIBS. The one
# with the older copy starts first.
G="$W/ml" LIBS=Runtime/versions/UserLibs
mkdir -p "$G/Mods/OldFiles/$LIBS" "$G/Mods/NewFiles/$LIBS" "$W/f/1" "$W/f/2"
for v in 1 2; do
    echo "[assembly: System.Reflection.AssemblyVersion(\"1.$v.0.0\")] namespace PrismLib.UI { public static class Probe { public static int Hits; } }" > "$W/ui.cs"
    mcs -target:library -out:"$W/f/$v/PrismLib.UI.dll" "$W/ui.cs"
done
echo '[assembly: System.Reflection.AssemblyVersion("0.2.0.0")] public static class FacetProbe { public static int Hits; }' > "$W/facet.cs"
mcs -target:library -out:"$W/f/Facet.0.2.dll" "$W/facet.cs"
cp "$W/f/1/PrismLib.UI.dll" "$W/f/Facet.0.2.dll" "$G/Mods/OldFiles/$LIBS/"
cp "$W/f/2/PrismLib.UI.dll" "$W/f/Facet.0.2.dll" "$G/Mods/NewFiles/$LIBS/"
cat > "$W/loader.cs" <<'CS'
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using PrismLib.Bootstrap;
public static class Loader {
    public static string Start(string game) {
        var host = PrismModHost.Melon(Assembly.GetExecutingAssembly().GetName().Name, "1.0.0", game);
        host.ResolvePayload(); host.ResolvePayload();
        PrismBootstrap.SyncUi();
        return Use();
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static string Use() { FacetProbe.Hits++; PrismLib.UI.Probe.Hits++; return typeof(PrismLib.UI.Probe).Assembly.GetName().Version + " " + PrismLib.UI.Probe.Hits + " " + FacetProbe.Hits; }
}
CS
for m in Old New; do
    [ $m = Old ] && v=1 || v=2   # each mod is built against the copy it ships
    mcs -target:library -r:System.dll -r:System.Xml.dll -r:"$W/f/$v/PrismLib.UI.dll" -r:"$W/f/Facet.0.2.dll" -out:"$G/Mods/$m.dll" "$W/loader.cs" "$HOST" bootstrap/PrismBootstrap.cs
done
cat > "$W/r.cs" <<'CS'
using System;
using System.IO;
using System.Linq;
using System.Reflection;
static class R {
    static int bad;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what); if (!ok) bad++; }
    static string Start(string game, string mod) {
        try { return (string)Assembly.LoadFrom(Path.Combine(game, "Mods", mod + ".dll")).GetType("Loader").GetMethod("Start").Invoke(null, new object[] { game }); }
        catch (Exception e) { return (e.InnerException ?? e).GetType().Name; }
    }
    // MelonLoader loads UserLibs before any mod, and CamDisplay's build puts a copy there. Mono reuses
    // a loaded copy without asking the resolver, so the resolver is also called directly.
    static int Preloaded(string game) {
        var first = Assembly.LoadFrom(Path.Combine(game, "UserLibs", "PrismLib.UI.dll"));
        string got = Start(game, "New");
        Check(got == "1.1.0.0 1 1", "resolve-preloaded: the mod uses the copy MelonLoader loaded, older or not (" + got + ")");
        var type = Assembly.LoadFrom(Path.Combine(game, "Mods", "New.dll")).GetType("PrismLib.Bootstrap.PrismModHost");
        var host = type.GetMethod("Melon").Invoke(null, new object[] { "New", "1.0.0", game });
        Func<string, object> ask = n => type.GetMethod("FromPayload", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(host, new object[] { null, new ResolveEventArgs(n + ", Version=1.2.0.0, Culture=neutral, PublicKeyToken=null") });
        Check(ReferenceEquals(ask("PrismLib.UI"), first), "resolve-preloaded: the resolver answers with it too");
        Check(ask("Newtonsoft.Json") == null && ask("Facet.9.9") == null, "resolve-preloaded: other names and missing files are not answered");
        return bad;
    }
    static int Main(string[] a) {
        if (a.Length > 1) return Preloaded(a[0]);
        string old = Start(a[0], "Old"), other = Start(a[0], "New");
        Check(old == "1.2.0.0 1 1", "resolve-one-copy: the mod with the older PrismLib.UI starts on the newer one (" + old + ")");
        Check(other == "1.2.0.0 2 2", "resolve-one-copy: the second mod shares the copies the first one loaded (" + other + ")");
        foreach (var n in new[] { "PrismLib.UI", "Facet.0.2" })
            Check(AppDomain.CurrentDomain.GetAssemblies().Count(x => x.GetName().Name == n) == 1, "resolve-one-copy: one " + n + " is loaded");
        foreach (var d in new[] { "OldFiles", "NewFiles" })
            Check(AssemblyName.GetAssemblyName(Path.Combine(a[0], "Mods", d, "Runtime/versions/UserLibs/PrismLib.UI.dll")).Version.ToString() == "1.2.0.0", "resolve-one-copy: " + d + " holds 1.2 on disk");
        return bad;
    }
}
CS
mcs -out:"$W/r.exe" "$W/r.cs"
set +e
mono "$W/r.exe" "$G"
BAD=$((BAD + $?))
mkdir -p "$G/UserLibs"
cp "$W/f/1/PrismLib.UI.dll" "$W/f/Facet.0.2.dll" "$G/UserLibs/"
mono "$W/r.exe" "$G" preloaded
BAD=$((BAD + $?))
set -e
[ "$BAD" -eq 0 ] && echo "modhost: ALL PASS" || { echo "modhost: $BAD FAILED"; exit 1; }
