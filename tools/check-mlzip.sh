#!/bin/bash
# A mod's MelonLoader zip, loaded the way MelonLoader 0.7.2+ does it, outside the game:
#   tools/check-mlzip.sh <ML-Mod.zip> <Mod>
# MelonLoader's IPA layer calls GetTypes() on every mod before the mod's own code runs. A type that
# derives from one in PrismLib.UI must resolve right then: Mono remembers a failed reference for good.
set -e
ZIP=$1 MOD=$2
[ -f "$ZIP" ] && [ -n "$MOD" ] || { echo "Usage: check-mlzip.sh <ML-Mod.zip> <Mod>" >&2; exit 1; }
G="${ADOFAI_ROOT:-$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice}"
MAN="$G/ADanceOfFireAndIce.app/Contents/Resources/Data/Managed"; [ -d "$MAN" ] || MAN="$G/ADanceOfFireAndIce_Data/Managed"
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT
mkdir "$W/game"; unzip -q "$ZIP" -d "$W/game"
cat > "$W/t.cs" <<'CS'
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection;
static class T {
    static readonly List<string> libs = new List<string>(), mods = new List<string>();
    // MelonFolderHandler.FindSubFolders and AddFolder, v0.7.3
    static void Sub(string dir, bool lib, bool needManifest) {
        foreach (var d in Directory.GetDirectories(dir)) {
            string n = Path.GetFileName(d);
            if (n[0] == '~' || n[0] == '.' || n == "Broken" || n == "Retired" || n == "Disabled") continue;
            if (needManifest && !File.Exists(Path.Combine(d, "manifest.json"))) continue;
            bool l = lib || n == "UserLibs";
            (l ? libs : mods).Add(d);
            Sub(d, l, false);
        }
    }
    static int Main(string[] a) {
        string game = a[0], mod = a[1], managed = a[2];
        var search = new List<string> { Path.Combine(game, "Mods") };
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            string dll = new AssemblyName(e.Name).Name + ".dll";
            foreach (var d in search) { string p = Path.Combine(d, dll); if (File.Exists(p)) return Assembly.LoadFrom(p); }
            return null;
        };
        Sub(search[0], false, true);
        foreach (var f in libs.SelectMany(d => Directory.GetFiles(d, "*.dll"))) Assembly.LoadFrom(f);
        search.AddRange(libs); search.AddRange(mods); search.Add(managed);
        var early = AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetName().Name).ToList();
        var bad = new List<string>();
        foreach (var n in new[] { "PrismLib.UI", "Facet.0.2" }) if (!early.Contains(n)) bad.Add(n + " is not in a UserLibs folder MelonLoader reads, so the newest copy does not win");
        try { Assembly.LoadFrom(Path.Combine(search[0], mod + ".dll")).GetTypes(); }
        catch (ReflectionTypeLoadException e) {
            // The loader and PrismLib.dll are not here; nothing may derive from their types in a way that matters this early.
            foreach (var x in e.LoaderExceptions.Select(x => x.Message).Distinct()) if (x.Contains("PrismLib.UI") || x.Contains("Facet")) bad.Add(x);
        }
        foreach (var b in bad.Distinct()) Console.WriteLine("  FAIL " + b);
        Console.WriteLine(bad.Count == 0 ? "ok: " + mod + "'s types resolve before its code runs" : "mlzip: FAILED");
        return bad.Count == 0 ? 0 : 1;
    }
}
CS
mcs -nologo -out:"$W/t.exe" "$W/t.cs"
mono "$W/t.exe" "$W/game" "$MOD" "$MAN"
