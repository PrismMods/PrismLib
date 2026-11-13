# Topaz on the suite menu, part A: build, key viewer runtime and migration (plan 15A) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Topaz builds as an SDK-style `netstandard2.1` project with `dotnet` and runs Quartz's key viewer runtime (model, renderer, CSS, JavaScript runtime, rain, DM Note import/export, `KvStore`), mirrored under GPL-3.0 with its authors credited, behind one shim for Quartz services. On first load every player's row presets, counts and options are converted into that model with nothing lost. The old row overlay and row editor go. The uGUI panel keeps a reduced Key Viewer page, which is also the fallback when the new menu cannot load.

This is part A of plan 15. Part B, `2026-11-13-15b-topaz-suite-menu.md` in this folder, moves Topaz's menu onto the suite shell (plan 14) with the key viewer editor and switcher (plan 13). Part A leaves Topaz shipping and fully working on the uGUI panel; Part B needs everything Part A produces.

**Architecture:**
- **Five folders under `Topaz/KeyViewer/`:**
  - `Quartz/` holds the mirror. It mirrors `Q/Quartz/` path for path (for example `Topaz/KeyViewer/Quartz/Features/KeyViewer/Layout/KvDocument.cs`). Only `tools/mirror-quartz-kv.py` writes here; nobody hand-edits it.
  - `Shim/` holds Topaz-written stand-ins for the Quartz services the mirror calls (`MainCore`, `GameStats`, `OverlaySwitch`, `PrismBridge.Exempt`, `SettingsRegistry`, …). It is the "one compatibility shim" of the spec.
  - `Extras/` holds the Topaz-only partial files of mirrored partial classes: foot counts, per-tab persist counts, the halo shadow size, "rain follows accent", and the root accessors Topaz's Positions editor drags.
  - `Legacy/` holds the frozen row model's helpers: key tokens, the counts file, the old overlay geometry and the factory presets, all free of game types apart from `UnityEngine.KeyCode`.
  - `Migration/` holds the converter and the one-time migration.
- **The host.** `Topaz/KeyViewer/TopazKv.cs` does for Topaz what Quartz's `KeyViewerModule` does: it loads the JavaScript assemblies, registers `KvStore`, and starts and disposes the overlay with Topaz's master switch.
- **The mirror script** copies each manifest file from Quartz, then applies fixed transforms:
  - a provenance header;
  - the implicit usings and nullable context Quartz's project gives the file;
  - the namespace root `Quartz` → `TopazKv`, outside string literals;
  - a short list of declared patches.
  
  `--check` reports drift against Quartz's HEAD. The rename exists because Harmony's `AccessTools.TypeByName` and other by-name lookups search every loaded assembly, and could otherwise find Topaz's copy where Quartz's was meant.
- **Migration** happens once, before the runtime starts:
  1. back up `Settings.xml` and `keycounts.txt`;
  2. convert every hand and foot preset through Topaz's own `DmNotePreset.ToJson` into one `KeyViewerLayout.json`;
  3. carry counts and Topaz-only options across;
  4. set the active presets' placement and rain timing as the globals;
  5. set the `KvMigrated` marker.
  
  The legacy preset fields stay serialized and frozen, so a downgrade still finds them, and a layout that later goes missing or corrupt is converted again from them. Quartz's own one-time migration (`KvMigration.RunOnce`) never runs in Topaz. Profiles carry sibling `<name>.KeyViewerLayout.json` and `<name>.KeyViewer.json` files. A profile without them is converted from its own presets when it loads.
- **Tests.**
  - Offline: a new `Topaz.Tests` console project links the converter, the legacy helpers, `DmNotePreset`'s JSON half and the mirrored model files, which compile without the game, as Quartz.Tests proves. It references the game's `UnityEngine.CoreModule.dll` for `KeyCode` and `Mathf` only.
  - In game: a DEBUG-only self-test harness, started by a marker file, runs named check groups, writes `PASS`/`FAIL`/`DONE` lines and quits the game itself.

**Tech Stack:**
- Topaz after Task 2: SDK csproj, `netstandard2.1`, `LangVersion latest`, `dotnet build`.
  - Game references keep the `AdofaiManaged`/`GameRoot` properties. PrismLib, PrismLib.UI and Facet come from `lib/`.
  - Jint, Acornima and System.Runtime.CompilerServices.Unsafe are embedded resources; ImageSharp 2.1.13 is a package reference that is also embedded. These are the same files and versions as Quartz.
- `Topaz.Tests`: `net10.0` console app run with `dotnet run`.
- Mirror script: Python 3, standard library only, always run with `python3 -I`.
- Type parity check: Mono's `monodis` (Mono 6.14.1 is installed for `xbuild`).
- The rig: macOS with MelonLoader + UMMBridge. Topaz installs into `UMMMods/Topaz`.

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read:
- G3;
- "Calls made after review": the Topaz part (build system, mirror, storage, profiles, migration, rain colour, halo, counts), "Switcher" (the Hands "Hidden" card, used in part B) and "Editor behaviour" (mouse-button keys);
- "Constraints" › "Licences";
- "Anti-goals".

Also read:
- plan 13, `2026-11-13-13-key-viewer-editor.md`, Task 5 (`KvEditEpoch`, `KvEditOps`, `KvDocument.StructureHash`/`KeepCountsFrom`, `FlushCounts`) and Task 6's `KvGuard`. This plan mirrors those files and copies that guard's shape.
- plan 12, `2026-11-13-12-facet-key-viewer-parts.md`, for `tools/rig-guard.sh` (`wait`, `copies`, `pre`, `post` and its keep list).
- plan 14, `2026-11-13-14-shared-suite-shell.md`, section "For the Topaz plan" (the Facet reference lands here, in Task 2).

**Paths:**
- **T** = `/Users/preluminance/Coding/PrismMods/Topaz-suite` (Topaz, branch `suite-ui`): the only repo this part edits.
- **TP** = `T/Topaz` (the project folder).
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`; read only: the mirror's source).
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`; read only here, but its `dev.sh` and `tools/check-bridge.sh` run).
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (branch `facet-0.2`; read only; `tools/rig-guard.sh` runs).
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`.
- **TD** = `$G/UMMMods/Topaz` (Topaz's installed folder and data).
- **B** = `$HOME/Prism-plan15-baseline` (Task 1 creates it).

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

**Execution order:** plans 12, 13 and 14 have landed (Task 1 checks). Part B runs after this part.

## Global Constraints

- **Licences.**
  - Facet and PrismLib are MIT; Quartz and Topaz are GPL-3.0.
  - Quartz's key viewer code is mostly by koren and square3ang. It never goes into Facet or PrismLib. Topaz mirrors it under GPL-3.0, keeping every file's header (Quartz's files have none today, so the provenance header is added and nothing is removed).
  - koren and square3ang are credited in Topaz's credits (both READMEs) and its `THIRD-PARTY-NOTICES.md` (Task 11).
  - `Q/Quartz/UI/FacetUi` is the user's own code.
- **Commits.**
  - Conventional Commits, one per task step that says "Commit", in T only. Topaz's rule is "commit by area, never hunk-split".
  - Never push. Never stash, reset (not even index-only) or switch branches. Commit only the task's files (`git add <paths>`, never `-A`).
  - **No `Co-Authored-By` line or any AI attribution in a commit.**
  - `README.md` and `README_kr.md` change together.
- **No private ids.** Cite spec sections (G1–G5, "Calls made after review"). No ledger or review code (a letter followed by a number) appears in code, comments, commits or docs.
- **Build gate.**
  - Before every commit, `dotnet build "$T/Topaz/Topaz.csproj" -c Debug` reports 0 errors.
  - From Task 3 on, `"$T/test.sh"` ends with `ALL PASS`.
  - From Task 4 on, `python3 -I "$T/tools/mirror-quartz-kv.py" --check` ends with `clean` (`upstream-changed` warning lines may precede it).
  - Topaz-written files add no warnings; Task 5 records the mirror's warning count, and it may not grow.
  - `deploy.sh` also installs into the game, so it runs only inside a run block.
- **Mirrored files are never hand-edited.** A change to one is a declared patch in `MIRROR.txt`: an exact old string that must match once, a new string, and a one-line reason. Topaz-only behaviour goes in `Extras/` partials or the `Shim/`.
- **The mirror carries no Harmony.** The script fails on `HarmonyPatch` or `Harmony.` in any mirrored file, because Topaz patches its whole assembly (`MainClass.PatchAllResilient`).
- **Naming.** Inside a `TopazKv.*` namespace (the shim, `Extras/`, patch text) a bare `TopazKv` is the mirror's namespace root, so Topaz's own types are written from `Topaz.` (`Topaz.TopazKv`, `Topaz.MainClass`). Topaz code reaches mirrored types through file-level `using TopazKv.…;` directives, never through `TopazKv.`-qualified names, which inside namespace `Topaz` resolve to the host class.
- **Text.**
  - Topaz's `Loc` table is keyed by English and its Korean follows the table's existing style (statements end -니다, instructions -세요; `Topaz/Util/Loc.cs`). Every new English string Topaz writes gets a Korean entry in the same commit.
  - Mirrored code's strings come from Quartz's Lang tables (en-US and ko-KR only), which the script mirrors, as Quartz wrote them.
  - Check for duplicate keys after every Loc edit: `grep -o '{ "[^"]*",' "$T/Topaz/Util/Loc.cs" | sort | uniq -d` prints nothing.
- **Player data.**
  - Migration backs up before it writes and never overwrites a backup.
  - Self-test groups run inside `TopazSelfTest.Guard`, which restores `KvStore.Current`, `KeyViewer.json` and Topaz's settings after each group and carries live counts. Test profiles are named `selftest-*` and are deleted by the group that made them.
- **The rig** (every in-game step).
  - One game at a time.
  - **Agents never quit any game.** The self-test quits the game itself. A launch with no `DONE` within 5 minutes returns NEEDS_CONTEXT with the pid from `pgrep -x ADanceOfFireAndIce`.
  - `F/tools/rig-guard.sh wait` first: it refuses a locked screen and waits for the player's own game to exit.
  - Press Screen Time's "Ignore Limit"; in a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only.
  - `rig-guard.sh pre`/`post` and `T/tools/rig-topaz.sh pre`/`post` back up and restore PrismLib's `settings.txt` and every touched settings file by md5. They keep the player's play stats: Quartz's `KeyViewerLayout.json` counts, `PlayCount.json`, `CalibrationTimings.json`, Topaz's `keycounts.txt`, and any Topaz `KeyViewerLayout.json` that existed before the run.
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door Quartz's self-test already uses. This part runs no Quartz self-test.
  - `dev.sh` always gets an explicit `REPOS`.
- **Performance.**
  - `TopazKv.Tick` with the key viewer hidden: mean ≤ **5 µs** over 10 000 calls.
  - The first-load migration of the factory presets: ≤ **200 ms**, logged as `[perf]`.
  - The DLL size increase is recorded; the expectation is about 4.7 MB.
- **Topaz conventions.** Topaz's own C# style (Allman braces, four spaces, short "why" comments). Self-test code is `#if DEBUG`. Release builds use `-c Release`.

## Review Focus

Five ways this part could fail while every test passes. Each is pinned by a test in the task named.

1. **The conversion loses something.** A layout, key, colour (rain, glow, halo, ghost rain) or count is lost for a preset with no rows, unparsable tokens, a key outside Quartz's name table, a duplicate or renamed name, or past the 30-tab cap; or a mouse-button key lands on the wrong button (`LMB` must reach `Mouse0`). Pinned in Task 6 (offline round trip over the factory presets plus synthetic edge presets, `TestMouseTokens`) and Task 7 (`kv-input`).
2. **Migration decides wrong.** It runs twice over an edited layout (a profile load restores an old `KvMigrated`, or a downgrade-then-upgrade finds a layout but no marker); Quartz's own `KvMigration.RunOnce` writes its stock layout so the presets are never converted; or a missing or corrupt layout after migration leaves one empty tab instead of converting the frozen presets again. Pinned in Task 8 (`kv-migrate`, `kv-migrate-again`, `kv-migrate-fail`, `kv-corrupt`, `kv-downgrade`, `kv-profiles` marker check).
3. **A hidden hand or foot viewer shows.** Topaz's `ShowFootViewer` defaults to false while every migrated player gets foot tabs, and the runtime sets its roots' active state every frame. Pinned in Task 7 (`kv-runtime`, including a fresh migration with `ShowFootViewer = false`).
4. **The mirrored runtime collides with Quartz's loaded copy.** The risks are a by-name type lookup, a shared GameObject name, a second Jint load or a Jint of another version, or a Harmony patch. Pinned in Task 4 (`--check` rejects Harmony; the rename's self-test) and Task 7 (`kv-coexist`).
5. **A run leaves the player's data changed.** The leftovers would be a migrated `Settings.xml`, a new layout file, test profiles or `.pre-kv` files. Pinned in Task 1 (`rig-topaz.sh` tested on a scratch folder) and the md5 comparison at the end of every run.

## File map

```
T/tools/rig-topaz.sh                         new  Topaz-side backup/restore around a run                    Task 1
T/Topaz/Topaz.csproj  T/Topaz.sln            SDK project, dotnet, Facet + embedded JS libs                    Tasks 2, 4
T/deploy.sh  T/release.sh  T/release-linux.sh   dotnet build; ship notices                                  Tasks 2, 11
T/Topaz/Topaz.Linux.csproj                   removed after it is proven dead                                  Task 2
T/Topaz/SelfTest/TopazSelfTest*.cs            new  DEBUG harness and its check groups                          Tasks 3, 5, 7–10
T/Topaz.Tests/  T/test.sh                     new  offline tests                                               Tasks 3, 6, 8
T/tools/mirror-quartz-kv.py                   new  mirror, transforms, --check, --self-test                    Task 4
T/Topaz/KeyViewer/Quartz/**                   new  mirrored files + MIRROR.txt + README.md                     Tasks 4, 5, 9
T/Topaz/KeyViewer/Shim/*.cs                   new  Quartz service stand-ins, KvText                            Task 5
T/Topaz/KeyViewer/Legacy/*.cs                 new  KvTokens, KvCountsFile, LegacyGeometry, KvFactoryPresets   Task 6
T/Topaz/Settings/KeyViewerLegacy.cs           new  the row model classes, moved out of Settings.cs             Task 6
T/Topaz/Util/DmNotePreset.Json.cs             new  ToJson/FromJson half, offline-linkable                      Task 6
T/Topaz/KeyViewer/Migration/*.cs              new  KvConvert, KvMigrate(.Core), KvProfiles                    Tasks 6, 8
T/Topaz/KeyViewer/TopazKv.cs                  new  the runtime host                                            Task 7
T/Topaz/KeyViewer/KeyViewer*.cs  VerticalFade.cs  (RoundedRectGraphic.cs if unused)   deleted              Task 7
T/Topaz/KeyViewer/Extras/*.cs                 new  Topaz-only partials                                         Tasks 7, 9
T/Topaz/KeyViewer/KeyLimiter.cs  T/Topaz/UI/LocationEditor.cs  T/Topaz/MainClass.cs   modified            Task 7
T/Topaz/Patches/Patches.cs  T/Topaz/UI/Pages/PageUI.cs                               modified            Task 7
T/Topaz/Settings/Settings.cs  T/Topaz/Util/Profiles.cs                                 modified            Tasks 6, 8, 9
T/Topaz/UI/Pages/PageKeyViewer.cs (rewritten)  PageKeyViewer.Rows.cs (deleted)                             Task 10
T/Topaz/UI/UICore.cs  T/Topaz/Util/PrismBridge.cs  T/Topaz/Util/Loc.cs                 modified            Tasks 7–10
T/THIRD-PARTY-NOTICES.md  T/README.md  T/README_kr.md  T/docs/*.md                     new / modified      Task 11
```

## Run block

**The Topaz self-test run.** `$R` is the run's folder under `$B`, and `$GROUPS` are the check groups, one per line (an empty marker runs all registered groups):

```bash
cd F && tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre)
mkdir -p "$R" && "$T/tools/rig-topaz.sh" pre "$R"
cd P && REPOS="../Topaz-suite" ./dev.sh
cd T && ./deploy.sh                          # Debug build, installs into $TD
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
printf '%s\n' $GROUPS > "$TD/selftest"; rm -f "$TD/selftest.log"; open steam://rungameid/977950
# poll every 10 s, up to 5 min, for ^DONE in "$TD/selftest.log"; the self-test quits the game itself
grep -E '^(MODE|FAIL|INFO|\[perf\]|DONE)' "$TD/selftest.log"; cp "$TD/selftest.log" "$R/"
grep '^PASS ' "$TD/selftest.log" | sed 's/ - .*//' | sort > "$R/pass.now"
# once `pgrep -x ADanceOfFireAndIce` finds nothing:
"$T/tools/rig-topaz.sh" post "$R"          # restores Topaz's files, removes what the run created, prints md5 status
cd F && tools/rig-guard.sh post "$GUARD"
```

Expected at the end of every run: `DONE pass=N fail=0`, `rig-topaz.sh post` printing `topaz: restored` with no `unexpected` line, and `rig-guard.sh post` printing no error.

---

### Task 1: Preflight, baselines and the Topaz rig script

**Files:**
- Create: `T/tools/rig-topaz.sh`, `T/tools/test-rig-topaz.sh`

**Interfaces:**
- Consumes: `F/tools/rig-guard.sh` (plan 12).
- Produces:

```
rig-topaz.sh pre <dir>    # md5 list of every file under $TD (recursive) except *.dll, *.cache (UMM's per-build cache),
                          # *.log, Resources/**, selftest*
                          # -> <dir>/topaz.md5, and copies of those files -> <dir>/topaz-copy/
rig-topaz.sh post <dir>   # 1. restores each listed file whose md5 changed, except keycounts.txt and KeyViewerLayout.json (play stats)
                          # 2. deletes each file now present but absent from the list when it matches a run output:
                          #    KeyViewerLayout.json, KeyViewer.json, *.pre-kv, *.corrupt-*, PrismWindows.txt,
                          #    Profiles/*.KeyViewerLayout.json, Profiles/*.KeyViewer.json, Profiles/selftest-*, DmNote/selftest-*, selftest*
                          # 3. prints "topaz: restored N, removed M" and one "unexpected <path>" line per other new file
                          #    (left in place); exit 1 if any unexpected line
TOPAZ_DIR=<path>          # overrides $TD (for the script's own test)
```

- [ ] **Step 1: Check the earlier plans landed.** Each of these prints at least one line:
  - `grep -rl "class SuiteShell" "P/PrismLib.UI"`;
  - `grep -rl "class KeyLayoutSwitcher" "P/PrismLib.UI"`;
  - `ls "Q/Quartz/Features/KeyViewer/Layout/KvEditEpoch.cs" "Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel.cs"`;
  - `ls "F/tools/rig-guard.sh"`.

  If any is missing, stop with NEEDS_CONTEXT naming it.
- [ ] **Step 2: Baselines.**
  - `mkdir -p "$B"`. Write `git -C <repo> rev-parse HEAD` for T, Q, P and F to `"$B/heads.txt"`.
  - Build today's Topaz with `cd T && xbuild Topaz.sln` (no install). Record `stat -f %z "T/Topaz/bin/Debug/Topaz.dll"` in `"$B/size-before.txt"` and copy the DLL to `"$B/Topaz-xbuild.dll"`.
  - Write `"$B/typenames.sh" <dll>`, a helper outside the repo. It prints the type names (second column of `monodis --typedef`), minus compiler-generated names (containing `<`) and the attribute types newer compilers embed (`Microsoft.CodeAnalysis.*`, `System.Runtime.CompilerServices.*`), sorted and unique. Run it on the xbuild DLL into `"$B/types-before.txt"`.
  - Run `md5 -r` over `"$TD"` recursively into `"$B/player-topaz.md5"`. This is the player's state before plan 15. Read only.
- [ ] **Step 3: Write the script's test first.** Create `T/tools/test-rig-topaz.sh`. It runs `rig-topaz.sh` on a scratch folder in `$TMPDIR` through `TOPAZ_DIR`, covering:
  - a changed `Settings.xml` is restored;
  - a changed `keycounts.txt` is kept;
  - a new `KeyViewerLayout.json` and `Settings.xml.pre-kv` are removed;
  - a new `Profiles/selftest-a.xml` is removed;
  - a new `notes.txt` is reported `unexpected` and kept, with exit 1;
  - a `KeyViewerLayout.json` that existed before is kept even though it changed.

  Run it. Expected: FAIL (`rig-topaz.sh: No such file`).
- [ ] **Step 4: Implement** `rig-topaz.sh` per the Produces block, as a POSIX `bash` script with `set -euo pipefail`. It never touches anything outside `$TOPAZ_DIR`/`$TD`.
- [ ] **Step 5: Run** `bash "T/tools/test-rig-topaz.sh"`. Expected: `rig-topaz test: PASS`.
- [ ] **Step 6: Commit** (T): `chore: add the Topaz rig backup script`. Stage `tools/rig-topaz.sh` and `tools/test-rig-topaz.sh`.

---

### Task 2: An SDK project built with dotnet

**Files:**
- Modify: `TP/Topaz.csproj` (rewritten SDK-style), `T/Topaz.sln`, `T/deploy.sh`, `T/release.sh`, `T/release-linux.sh`
- Delete: `TP/Topaz.Linux.csproj` (after Step 1 proves it dead)

**Interfaces:**
- Consumes: `lib/PrismLib.UI.dll`, `lib/PrismLib.dll`, `lib/Facet.0.2.dll` (refreshed by `lib/update-prismlib.sh` or PrismLib's `dev.sh`).
- Produces:
  - `dotnet build TP/Topaz.csproj -c Debug|Release -p:AdofaiManaged=… -p:GameRoot=…` → `TP/bin/<Config>/Topaz.dll`. The output folder has no target-framework segment (`AppendTargetFrameworkToOutputPath=false`), so the copy steps keep their paths except `Debug` → `$CONFIG`.
  - The csproj properties `AdofaiManaged` and `GameRoot` keep today's macOS defaults.

- [ ] **Step 1: Prove `Topaz.Linux.csproj` dead.**
  - `grep -rn "Linux.csproj" T --include='*.sh' --include='*.sln' --include='*.csproj' --include='*.md'` prints nothing.
  - `git -C T log -1 --format=%ci -- Topaz/Topaz.Linux.csproj` is older than every file it fails to list. It references `UI\LogViewer.cs`, deleted, and lacks `Util/PrismBridge.cs`.
  - `release-linux.sh` builds `Topaz.sln`, which lists only `Topaz.csproj`.

  Record the three facts in the commit body. If any fails, stop with NEEDS_CONTEXT.
- [ ] **Step 2: Write the failing check.** After the rewrite, `"$B/typenames.sh" TP/bin/Debug/Topaz.dll | diff "$B/types-before.txt" -` must print nothing. Running it now fails, because the dotnet build does not exist yet.
- [ ] **Step 3: Rewrite the csproj** as `<Project Sdk="Microsoft.NET.Sdk">`:
  - `TargetFramework netstandard2.1`, `LangVersion latest`, `Nullable disable`, `ImplicitUsings disable`, `AllowUnsafeBlocks true`, `AssemblyName Topaz`, `RootNamespace Topaz`, `AppendTargetFrameworkToOutputPath false`, `OutputPath bin/$(Configuration)/`, `CopyLocalLockFileAssemblies false`, `GenerateAssemblyInfo false` (`TP/Properties/AssemblyInfo.cs` stays the source of the attributes; without this the build fails with CS0579).
  - Every `HintPath` reference of the old csproj with the same `HintPath` and `Private=False`: game assemblies, `0Harmony` from `$(GameRoot)/MelonLoader/net472/0Harmony.dll`, `UnityModManager` from `$(GameRoot)/UserLibs/UnityModManager.dll`, `../lib/PrismLib.UI.dll`, `../lib/PrismLib.dll`. Two exceptions:
    - the game's `netstandard.dll` HintPath and the GAC-only references (`System`, `System.Core`, `System.Data`, `System.Data.DataSetExtensions`, `Microsoft.CSharp`, `System.Net.Http`, `System.Xml`, `System.Xml.Linq`) are dropped, because `netstandard2.1` provides them;
    - a `System.*` facade the build reports as conflicting (`System.IO.Compression` first) follows `Q/Quartz/Quartz.csproj:199-207`: the game's copy by HintPath, with the explicit version Quartz names.
  - Add `../lib/Facet.0.2.dll` with `Private=False`.
  - Default globbing replaces the explicit `Compile` list. Check that it picks up exactly the old list: `git -C T ls-files 'Topaz/*.cs' 'Topaz/**/*.cs'` against the old `Compile` items. A tracked `.cs` the old list left out is excluded with `Compile Remove` and named in the commit body.
  - `Resources/TopazSymbols.ttf` keeps whatever build action it has today (read the old csproj).
- [ ] **Step 4: Scripts.**
  - `deploy.sh`: `dotnet build Topaz/Topaz.csproj -c Debug` replaces `xbuild Topaz.sln`, with the same props, and the copy reads `Topaz/bin/Debug/Topaz.dll`. It still copies `lib/PrismLib.UI.dll lib/Facet.0.2.dll`, `lib/PrismLib.dll` as `PrismLib.bundle`, `Info.json`, `Resources` and `LICENSE`.
  - `release.sh`: the same with `-c Release`. Its error gate greps dotnet's `0 Error(s)`. It stages `bin/Release/Topaz.dll`.
  - `release-linux.sh`: passes the same `-p:` props to `dotnet build`. Its fake game root and HarmonyX download stay. It first runs `command -v dotnet` and stops with "dotnet SDK not found; Topaz now builds with dotnet" when that fails.
  - `bash -n` each script.
  - `Topaz.sln`: point the project entry at the SDK project's type GUID, or regenerate with `dotnet new sln` + `dotnet sln add Topaz/Topaz.csproj`, keeping the file name.
- [ ] **Step 5: Build and check.**
  - `rm -rf TP/obj TP/bin` first: xbuild's `obj` confuses the SDK restore.
  - `dotnet build TP/Topaz.csproj -c Debug` reports 0 errors.
  - The Step 2 diff prints nothing.
  - `P/tools/check-bridge.sh TP/bin/Debug/Topaz.dll Topaz.PrismBridge Init` passes.
  - Record the new size in `"$B/size-sdk.txt"`.
  - There is no in-game run here: the game could only be closed by an agent, which the rig forbids. Task 3's harness run is the first launch of the dotnet build.
- [ ] **Step 6: Commit** (T): `build: move Topaz to an SDK project built with dotnet`. Stage the csproj, the sln, the three scripts and the deletion. The body records Step 1's three facts, that shipped builds move from `bin/Debug` to `-c Release` (optimised, `DEBUG` undefined, so no self-test code ships), and that a Linux release now needs the dotnet SDK.

---

### Task 3: The self-test harness and the offline test project

**Files:**
- Create: `TP/SelfTest/TopazSelfTest.cs`, `TP/SelfTest/TopazSelfTest.Core.cs` (all `#if DEBUG`), `T/Topaz.Tests/Topaz.Tests.csproj`, `T/Topaz.Tests/Program.cs`, `T/Topaz.Tests/Assert.cs`, `T/test.sh`
- Modify: `TP/MainClass.cs` (per-frame `TopazSelfTest.Tick()` in the update it already runs, `#if DEBUG`)

**Interfaces:**
- Produces:

```csharp
#if DEBUG
internal static partial class TopazSelfTest {
    internal static void Tick();                                 // reads and deletes "$TD/selftest" once, after the first level-select scene
    internal static void Check(string name, bool ok, string why = null);   // "PASS name" / "FAIL name - why"
    internal static void Info(string line);                      // "INFO line"
    internal static void Perf(string name, double value, string unit);     // "[perf] name value unit"
    internal static IEnumerator Guard(Func<IEnumerator> body);   // restores Topaz's settings (a field-by-field copy) after body, from Task 3
                                                                 // on (Task 5 uses it); Task 7 adds KvStore.Current and KeyViewer.json
    internal static readonly List<(string Name, Func<IEnumerator> Body)> Groups;   // each task appends its groups here
}
#endif
```

- The log is `"$TD/selftest.log"`. Its first line is `MODE topaz <version> groups=<list>`; the last is `DONE pass=N fail=M`. One second after `DONE` the harness calls `Application.Quit()`.
- An unknown group name is a `FAIL`. An exception in a group is a `FAIL` with its type and message, and the next group still runs.
- Coroutines run on a hidden `GameObject` with a small `MonoBehaviour`, named `TopazSelfTestRunner`.
- `Topaz.Tests`:
  - Settings: `net10.0`, `OutputType Exe`, `ImplicitUsings enable`, `Nullable warnings`, `TreatWarningsAsErrors true` (as Quartz.Tests).
  - References: `$(AdofaiManaged)/UnityEngine.CoreModule.dll` (copy local) and NuGet `Newtonsoft.Json` 13.0.3.
  - `Program.cs` holds a `List<(string Name, Action Run)>` and prints `PASS`/`FAIL` lines and `ALL PASS`, with exit code 1 on any failure. `T/test.sh` is `dotnet run --project Topaz.Tests/Topaz.Tests.csproj -c Release`.

- [ ] **Step 1: Write the first tests.**
  - Offline: `"Unity KeyCode and Mathf run without the game"` asserts `(int)KeyCode.Mouse0 == 323` and `Mathf.RoundToInt(2.5f) == 2`.
  - In game: a group `harness` whose body checks `Check("harness.runs", true)`.

  Run `T/test.sh`. Expected: FAIL (no project).
- [ ] **Step 2: Implement** the test project and the harness per the Produces block. The harness reads the marker only in DEBUG builds; a Release build has no `SelfTest` code (`#if DEBUG` around each file's body).
- [ ] **Step 3: Run** `T/test.sh`. Expected: `ALL PASS`. If the `Mathf` call throws, because `UnityEngine.CoreModule` will not run off-game, return NEEDS_CONTEXT with the exception. Task 6's design depends on it.
- [ ] **Step 4: Run** the run block with `GROUPS=harness`, `R="$B/run-task3"`. Expected: `PASS harness.runs`, `DONE pass=1 fail=0`, and the game quits by itself. This is also the first launch of the dotnet build: `"$G/Player.log"` shows Topaz's load lines with no exception.
- [ ] **Step 5: Commit** (T): `test: add the in-game self-test harness and offline tests`.

---

### Task 4: The mirror script, its manifest and the first sync

**Files:**
- Create: `T/tools/mirror-quartz-kv.py`, `TP/KeyViewer/Quartz/MIRROR.txt`, `TP/KeyViewer/Quartz/README.md`, and every file the manifest lists, under `TP/KeyViewer/Quartz/`
- Modify: `TP/Topaz.csproj` (`<Compile Remove="KeyViewer/Quartz/**" />` for this task only, removed in Task 5; the embedded resources)

**Interfaces:**
- Consumes: Q at `"$B/heads.txt"`'s commit or later.
- Produces:

```
python3 -I tools/mirror-quartz-kv.py sync     # copies + transforms every manifest entry; rewrites MIRROR.txt's "base" to Q's HEAD
python3 -I tools/mirror-quartz-kv.py --check  # transforms each manifest file at MIRROR.txt's base (git show <base>:<path>) in memory and
                                              # diffs against T: one "drift <path>" / "patch-miss <name>" per line, exit 1 if any.
                                              # Then one "upstream-changed <path> since <base>" warning per manifest file (or lib) that
                                              # differs at Q's HEAD: a sync is due; exit status unchanged. Last line "clean" when exit 0.
python3 -I tools/mirror-quartz-kv.py --check --strict   # as --check, but upstream-changed also exits 1 (release.sh, Task 11)
python3 -I tools/mirror-quartz-kv.py --self-test   # the script's own fixtures; prints "mirror self-test: PASS"
QUARTZ=<path> (default ../Quartz/Quartz-facet relative to T)
```

- `MIRROR.txt` lines:
  - `base <sha>`;
  - `file <Quartz-relative path>`, one per mirrored source, Lang JSON or library;
  - `lib <path> sha256 <hex>` for the three DLLs;
  - `patch <name> <file>` with `old:`, `new:` and `why:` lines.
- **Transforms, in order, on `.cs` files:**
  1. **Header.** `// Mirrored from Quartz (GPL-3.0), <path> at <sha>. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.` goes on line 1. Any existing header comment stays below it unchanged.
  2. **Usings and nullable.** The usings Quartz's `ImplicitUsings` gives `netstandard2.1` (`System`, `System.Collections.Generic`, `System.IO`, `System.Linq`, `System.Net.Http`, `System.Threading`, `System.Threading.Tasks`) go after any leading `#nullable` line. If the file has no `#nullable` directive of its own, `#nullable enable warnings` is added (Quartz's `Nullable warnings`).
  3. **Rename.** Every `Quartz.` that starts a namespace path in code becomes `TopazKv.`: in `namespace`, `using`, and fully qualified references. String literals, verbatim strings and comments are untouched. The manifest's resource names (`"Quartz.KeyViewer.Js."`) therefore stay, and the csproj's `LogicalName`s match them.
  4. **Patches.** Each patch in manifest order. Its `old` must occur exactly once in the transformed file, else `patch-miss`.
- **Refusals.** `sync` and `--check` fail on any `HarmonyPatch` or `Harmony.` in a mirrored file. `sync` also fails on a `lib` whose sha256 differs from Q's copy, and when Quartz's `SixLabors.ImageSharp` `PackageReference` version differs from Topaz's; `--check` reports those two as `upstream-changed`.
- `README.md` in the mirror folder says what the folder is, its licence, the authors (koren, square3ang and sbrothers7), and how to resync. It also says that Topaz-only behaviour lives in `../Extras` and `../Shim`.

- [ ] **Step 1: Write the self-test fixtures** inside the script (`--self-test`):
  - `namespace Quartz.Features.KeyViewer;` → `namespace TopazKv.Features.KeyViewer;`;
  - `using Quartz.Core;` → `using TopazKv.Core;`;
  - `Quartz.Core.MainCore.Root` → `TopazKv.Core.MainCore.Root`;
  - `"Quartz.KeyViewer.Js." + name` is unchanged, as are `@"Quartz.X"` and `// Quartz.Y`;
  - `QuartzKeyViewerCanvas` (no dot) is unchanged;
  - a file with `#nullable enable` keeps it first and gets the usings after it;
  - a patch whose old string appears twice is a `patch-miss`;
  - a file containing `[HarmonyPatch` is refused.

  Run `python3 -I T/tools/mirror-quartz-kv.py --self-test`. Expected: FAIL (no script).
- [ ] **Step 2: Implement** the script per the Produces block, standard library only. The literal and comment scanner handles `"…"`, `@"…"`, `$"…"` (rename inside `{…}` holes too), `'…'`, `//` and `/* */`.
- [ ] **Step 3: Write the manifest's first file list.**
  - **The runtime:** every `.cs` under `Q/Quartz/Features/KeyViewer/` except `Editor/**`, `PageKeyViewer*.cs`, `KeyViewerModule.cs` and `KeyViewerImport.cs`. This includes `Layout/KvEditEpoch.cs` and `Layout/KvEditOps.cs` from plan 13.
  - **The data:** `Lang/en-US.json`, `Lang/ko-KR.json`, and `libs/{Jint.dll,Acornima.dll,System.Runtime.CompilerServices.Unsafe.dll,THIRD-PARTY-NOTICES.md}`.
  - **The declared patches:**
    - `canvas-name`: `new GameObject("QuartzKeyViewerCanvas"` → `new GameObject("TopazKeyViewerCanvas"`, so `GameObject.Find` in either mod never meets the other's canvas.
    - `dm-mouse`: in `KeyViewerOverlay.DmNoteParsing.cs`, resolve `MOUSE1`…`MOUSE5` to `Mouse0`…`Mouse4` before the `Enum.TryParse` call. `KvKeyNames.ToGlobalKey` writes that mapping, but `Enum.TryParse("MOUSE1")` returns `Mouse1`, the right button. Read the function at HEAD and write the smallest replacement. The same bug in Quartz's copy is reported in the final report as a Quartz follow-up and not fixed here.
    - `topaz-no-quartz-migration`: in `KeyViewerOverlay.cs` `EnsureConf`, `Layout.KvMigration.RunOnce(Conf);` becomes a comment saying Topaz migrates through `KvMigrate`. Quartz's migration reads the fresh `KeyViewer.json`'s legacy `Mode = "simple"` and, finding an empty layout, saves its stock layout, after which Topaz's own migration would adopt that instead of converting the presets. `Mode` is read by nothing else in the runtime.

  Task 5 adds support files.
- [ ] **Step 4: Sync.**
  - Run `sync`, then `--check`. Expected: `clean`.
  - Add `<Compile Remove="KeyViewer/Quartz/**" />` to the csproj with a comment that Task 5 removes it, so this commit builds.
  - Add the embedded resources, copied from `Q/Quartz/Quartz.csproj:361-370`:
    - `KeyViewer/Quartz/Features/KeyViewer/libs/{Jint,Acornima,System.Runtime.CompilerServices.Unsafe}.dll`, each with the same `LogicalName` (`Quartz.KeyViewer.Js.<name>.dll`);
    - the `SixLabors.ImageSharp` 2.1.13 `PackageReference` (`GeneratePathProperty`, `PrivateAssets=all`), embedded as `Quartz.KeyViewer.Js.SixLabors.ImageSharp.dll`;
    - `<Reference>`s to the Jint and Acornima DLLs with `Private=False`.

  The names stay `Quartz.*` because the mirrored `KvJsAssemblies` asks for them, and resource names are per assembly. Two mods sharing one AppDomain then load whichever copy comes first (`KvJsAssemblies.AlreadyLoaded`), which is why the versions must match.

  `dotnet build` reports 0 errors.
- [ ] **Step 5: Commit** (T): `feat: mirror Quartz's key viewer runtime under KeyViewer/Quartz`. Stage the script, the mirror folder and the csproj. The commit body names the Quartz commit.

---

### Task 5: The shim: the mirrored runtime compiles in Topaz

**Files:**
- Create in `TP/KeyViewer/Shim/` (namespaces as the mirror expects, `TopazKv.<…>`):
  - `MainCore.cs` (`Log`, `Paths`, `Res`, `Spr`, `Tr`);
  - `GameState.cs` (`GameStats`, `UICore`, `State`);
  - `Input.cs` (`HookInput`, `HookKeys`, `KeyBindSync`, `KeyCaptureService`);
  - `SettingsShim.cs` (`SettingsRegistry`, `SaveGate`, plus `SettingsFile`/`ISettingsHandle` only if they are not mirrored);
  - `OverlayShim.cs` (`OverlaySwitch`, `OverlayPreview`, `ReorganizeHandle`);
  - `Services.cs` (`FeatureService`, `KeyLimiter`, `PrismBridge`, `FontManager`, `Asset`, `GenerateUI`);
  - `KvText.cs`.
- Create (via the script): support files added to `MIRROR.txt`, and `TP/KeyViewer/Quartz/Lang/core.{en-US,ko-KR}.json`.
- Create: `TP/SelfTest/TopazSelfTest.Shim.cs`
- Modify: `TP/Topaz.csproj` (drop the `Compile Remove`; embed the Lang JSON), `T/tools/mirror-quartz-kv.py` (the core-key extraction), `MIRROR.txt`

**Interfaces:**
- Consumes: the mirror (Task 4); Topaz's `TopazLog`, `MainClass.ModPath`, `MainClass.Settings`, `Loc.Current`, `PrismBridge.KeyHeld`, `KeyLimiter.RawReadExempt`, `PrismLib.UI.Toolkit.InputGate.Exempt`, `FontLoader`, and the key reads of `PageInput.KeyListener` (`TP/UI/Pages/PageInput.cs:209`).
- Produces:

```csharp
namespace TopazKv.Core {                       // or wherever the mirror's using points; the compiler decides
    internal static class KvText {             // MainCore.Tr's backing
        internal static string Get(string key, string fallback);   // mirrored KV Lang, then core subset, for Loc.Current (en-US / ko-KR)
        internal static bool Has(string key);
    }
}
// Shim stand-ins: only the members the mirror calls, each with the Quartz signature the compiler asks for.
#if DEBUG
// HookInput: internal static readonly HashSet<KeyCode> FakeHeld;   the self-test's held keys (Task 7)
#endif
```

- **Rule for each missing type.** If Quartz's file for the type compiles with the mirror and the shim alone, and is pure (no Quartz state, no game patching), add it to `MIRROR.txt` as a support file. Otherwise write a stand-in in `Shim/` with just the members called. Expected support files: `Core/Diag.cs`, `IO/AtomicFile.cs`, `IO/IOUtils.cs`, `IO/SettingsFile.cs`, `IO/Interface/ISettingsFile.cs`, `Utility/KeyCodes.cs`, `Resource/ProceduralTexture.cs`, `UI/Utility/EmptyGraphic.cs`, `Overlay/OverlayAnchor.cs`, `Core/OverlayCalibration.cs`, `Compat/Game/TextCompat.cs`, `Net/NetworkPolicy.cs`, `UI/Utility/TMPTextShadow.cs`, `Async/MainThread.cs`, `Plugins/PluginIdentityResolver.cs`, `Resource/OverlayFontScope.cs`, `Resource/FontExempt.cs`, `UI/Utility/LayoutIds.cs`, and `Compat/Game/FileDialog.cs` with `Compat/Game/Refl.cs` (pure reflection into the game's own file browser; the CSS, JS plugin and Tabub image picks, `.qkv` import and every export need it). The compiler decides.
- **Where each service goes:**

| Quartz service, as the mirror calls it | Topaz stand-in |
|---|---|
| `MainCore.Log` | `TopazLog.Log` with a `[Topaz kv]` prefix |
| `MainCore.Paths` (root and user-data dirs) | `MainClass.ModPath`, so `KeyViewerLayout.json`, `KeyViewer.json` and the library folder land in Topaz's folder |
| `MainCore.Tr.Get(key, fallback)` | `KvText.Get` |
| `MainCore.Res`, `MainCore.Spr`, `Asset.Tabub`, `UISliceSprite` | the mirror's procedural sprites where they exist. For a resource only Quartz's bundle has, the feature hides with one log line, and the final report names it. |
| `GameStats.*` (`InGame`, `Progress`, map times, floor count, `RunCleared`) | the reads Topaz's own overlay uses today (`scrController`, `scrConductor`, `scrLevelMaker`; see `TP/Overlay/`), plus a DEBUG `ForceInGame` |
| `UICore.MenuShowing` / `IsArranging` / `IsReorganizing` | Topaz's uGUI panel open (later also the suite window) / `LocationEditor.IsActive` / `false` |
| `OverlaySwitch.Enabled` | `MainClass.FeaturesOn && s.ShowKeyViewer && !s.ActiveHideAllUI && !Settings.EditorSuppressed`, with `s` = `MainClass.Settings`, as `AnyViewerOn` reads them (`TP/KeyViewer/KeyViewer.cs:128-130`). Task 7 appends `&& !Topaz.TopazKv.SceneHides()`, which covers the editor, main menu and pause rules moved from `KeyViewer.cs:139-170`. |
| `PrismBridge.Exempt(action)` | sets `KeyLimiter.RawReadExempt` around `InputGate.Exempt(action)`, as Topaz's own pollers do (`T/docs/settings.md`, "RawReadExempt") |
| `HookInput.TryMacPhysicalKeyHeld` / `TryMacKeyState` / `IsMacOSRuntime` | DEBUG `FakeHeld` first. Mouse keys answer "not handled", so the overlay falls through to `Input.GetKey(MouseN)` as Topaz reads them today. Keyboard keys on macOS go through `PrismBridge.KeyHeld`; elsewhere "not handled". |
| `HookKeys.Held` / `Tracked` / `Source` | nothing tracked (the overlay polls) |
| `KeyBindSync.Raise` / `Register` | no-op |
| `KeyCaptureService.Start` / `Cancel` | a per-frame poll of the same reads `PageInput.KeyListener` makes today (keyboard and mouse buttons), inside `PrismBridge.Exempt`. Escape cancels. No Facet type: the shim must load without `Facet.0.2.dll` (part B's door rule). |
| `KeyLimiter`, `FeatureService.Find`, the mirror's `KvKeyLimiterBridge` | Topaz's `KeyLimiter` (Task 7 feeds it the shown tabs' keys) |
| `SettingsRegistry.Register`/`Unregister`, `ISettingsHandle`, `SaveGate.ShouldDefer` | a list that Topaz's profiles walk (Task 8); `SaveGate` never defers |
| `ReorganizeHandle.*` | no-op; Topaz's Positions editor drags the roots instead (Task 7) |
| `OverlayPreview.*` | no-op (`Is` false) |
| `FontManager.For`/`GetFont`/`GetAvailableFonts` | `FontLoader`, with the key viewer font and weights from Topaz's settings |
| `GenerateUI.ClearChildren` | a three-line helper |

- **Lang.** The script extends `sync` to scan every mirrored `.cs` for string literals matching `^[A-Z][A-Z0-9_]{2,}$`. It copies those keys from `Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json` into `TP/KeyViewer/Quartz/Lang/core.{en-US,ko-KR}.json`, and `--check` reports a key that went missing. `KvText` loads the embedded feature tables and the core subset once.

- [ ] **Step 1: Write the failing group** `kv-shim`:
  - `MainCore.Paths` resolves into `MainClass.ModPath`;
  - `KvText.Get("SECTION_KEY_VIEWER", "x")` is not `"x"` in English;
  - with `PanelLanguage` pinned to Korean (restored by `Guard`), it returns the ko-KR text;
  - `OverlaySwitch.Enabled` follows `ShowKeyViewer`, and is false with `HideUiEnabled` and `HideAllUI` on, and with the static `Settings.ExternalEditorSuppress` on (the settings restored by `Guard`, the static by the group);
  - `PrismBridge.Exempt` runs its action with `KeyLimiter.RawReadExempt` true and leaves it false after;
  - `FileDialog.Available` runs without throwing; its value is logged as `INFO file dialog <value>`.

  Remove the `Compile Remove` and build. Expected: FAIL at build, with missing types listed.
- [ ] **Step 2: Resolve every missing type** by the rule above: add support files to `MIRROR.txt` and `sync`, then write stand-ins, until `dotnet build` reports 0 errors. Count warnings from mirrored files into `"$B/mirror-warnings.txt"` (`dotnet build … 2>&1 | grep -c 'KeyViewer/Quartz/.*warning'`).
- [ ] **Step 3: Run** `--check` (`clean`), `T/test.sh` (`ALL PASS`), and the run block with `GROUPS=kv-shim`. Expected: `DONE fail=0`. The runtime is not started yet; Task 7 does that.
- [ ] **Step 4: Commit** (T): `feat: shim Quartz services for the mirrored key viewer`.

---

### Task 6: The converter, tested offline

**Files:**
- Create:
  - `TP/Settings/KeyViewerLegacy.cs`, holding `KvColor`, `KeyViewerCell`, `KeyViewerRow` and `KeyViewerPreset` moved verbatim from `TP/Settings/Settings.cs:9-140`. Same namespace and field names, so the XML shape is unchanged.
  - `TP/KeyViewer/Legacy/KvTokens.cs`, `KvCountsFile.cs`, `LegacyGeometry.cs`, `KvFactoryPresets.cs`. `KvTokens` takes the DM key tables and `ToDmName`/`FromDmName` from `TP/Util/DmNotePreset.cs:83-182`.
  - `TP/Util/DmNotePreset.Json.cs`, the `partial` half with the colours, `ToJson`, `FromJson`, `Position`, `ParseColor` and the helpers, moved from `TP/Util/DmNotePreset.cs:184-596`. `SelfCheck` and `Shape` (`:597-623`) read `MainClass.Settings`, so they stay in the IO half.
  - `TP/KeyViewer/Migration/KvConvert.cs`.
  - `T/Topaz.Tests/KvConvertTests.cs`, `KvCountsTests.cs`, `LegacyGeometryTests.cs`.
- Modify:
  - `TP/Settings/Settings.cs`: the factory presets at `:787-809` and `:893-974` move to `KvFactoryPresets`, called from the same places.
  - `TP/Util/DmNotePreset.cs`: `partial`. The IO half keeps `Dir`, `ListFiles`, `Export` and `Import`. Logging goes through `DmNotePreset.Log`, an `Action<string>` defaulting to no-op and set to `TopazLog.Log` at startup.
  - `TP/UI/Pages/KeyTokens.cs`, `TP/KeyViewer/KeyViewer.Keys.cs`: forward to `KvTokens` until Task 7 deletes the latter.
  - `T/Topaz.Tests/Topaz.Tests.csproj`: links the files above and the mirrored `Layout/KvElement.cs`, `KvElement.Style.cs`, `KvDocument.cs`, `KvDocument.Images.cs`, `KvExportShaping.cs`, `KvExportEmbedding.cs`, `KvKeyNames.cs`, `Core/Diag.cs`, `IO/AtomicFile.cs`, and whatever else the compiler asks for that Quartz.Tests also links. Its `Program.cs` is modified too.

**Interfaces:**
- Consumes: mirrored `KvDocument` (`Empty`, `Parse`, `EnsureTab`, `RemoveTab`, `SetFootTab`, `Add`, `Elements`, `AllElements`, `RenameTab`, `SelectedTab`, `SelectedFootTab`, `ToJson`) and `KvElement` (`X/Y/W/H`, `Count`, `GlobalKey`, `LabelEnabled`, `Raw`).
- Produces:

```csharp
namespace Topaz {
internal static class KvTokens {                       // KeyCode enum + BCL only
    internal static bool TryParse(string token, out KeyCode key);      // was KeyViewer.TryParseKey (KeyViewer.Keys.cs), unchanged
    internal static string DisplayName(KeyCode key);                    // was KeyViewer.GetDisplayName
    internal static string ToDm(KeyCode key);  internal static KeyCode FromDm(string name);   // were DmNotePreset.ToDmName/FromDmName
    internal static string TokenFromKeyCode(KeyCode key);               // was KeyTokens.TokenFromKeyCode
}
internal static class KvCountsFile {
    // keycounts.txt: "presetName\tKeyCode\tcount" per line; bad lines are logged and skipped
    internal static Dictionary<string, Dictionary<KeyCode, int>> Parse(IEnumerable<string> lines, Action<string> log);
}
internal static class LegacyGeometry {
    // The old overlay's panel rect in screen px, origin bottom-left: pivot at (X·w, Y·h) of a 1920×1080 CanvasScaler
    // (match 0.5) canvas, content size from BuildPresetPanel's slot math, × Scale. Written from KeyViewer.Build.cs:43-276.
    internal static (float X, float Y, float W, float H) PanelRect(KeyViewerPreset p, float screenW, float screenH);
}
internal static class KvFactoryPresets { internal static List<KeyViewerPreset> Hand(); internal static List<KeyViewerPreset> Foot(); }
internal sealed class LegacyKv {
    internal List<KeyViewerPreset> Hand, Foot;  internal int ActiveHand, ActiveFoot;  internal bool ShowHand, ShowFoot;
    internal bool AccentAsTheme;  internal KvColor Accent;
    internal Dictionary<string, Dictionary<KeyCode, int>> Counts;      // from KvCountsFile
}
internal sealed class KvGlobals {
    internal int Anchor;                                // DmAnchor, in OverlayAnchor's order (0 TopLeft … 8 BottomRight); hand and foot share it
    internal float HandX, HandY, HandScale;             // DmOffsetX/DmOffsetY (canvas units from Anchor), DmScale
    internal float FootX, FootY, FootScale;             // DmFootOffsetX/DmFootOffsetY (added to the hand offset), DmFootScale
                                                        // applying the globals also sets DmFootPlaced = true, or the runtime re-seeds the foot offset
    internal float RainSpeed, TrackLength, FadePx;      // DmNoteSpeed, DmTrackHeight, DmFadePx
    internal string SelectedTab, SelectedFootTab;  internal bool ShowHand, ShowFoot, RainFollowsAccent;
}
internal sealed class KvConvertResult { internal KvDocument Doc; internal KvGlobals Globals; internal List<string> Log; }
internal static class KvConvert {
    internal static KvConvertResult FromLegacy(LegacyKv legacy, float screenW = 1920f, float screenH = 1080f);
}
}
```

- **The mapping.** Each step is pinned by a test.
  1. **One tab per preset**, hands then feet, in list order. The document starts as `KvDocument.Empty()`; its seed tab (`custom-quartz`, the `SelectedTab` of `Empty()`) is removed with `RemoveTab` once the first hand tab exists, so N presets give exactly N tabs. Tab ids are deterministic: `topaz-h<i>` and `topaz-f<i>`. A tab's name is the preset's name, made unique by the converter's own set of used names (`<name> 2`, `<name> 3`, … with no upper bound, since `UniqueTabName` stops at 31) and logged when changed. Foot presets get `SetFootTab(id, true)`. Tabs are added directly, so the 30-tab cap (`KvDocument.MaxCustomTabs`) never drops one. The cap only blocks new additions, at the mirrored add sites.
  2. **The body** is `DmNotePreset.ToJson(p)`, parsed into a one-tab document, with its elements moved into the tab. A preset with no non-empty rows makes an empty tab, because `ToJson` throws "preset has no rows"; this is logged. Tokens `ToJson` skips are logged as `ToJson` already does, and the other keys are kept.
  3. **Placement.** The active hand preset's `X`, `Y` and `Scale`, and the active foot preset's, become the globals. `Anchor` is the `OverlayAnchor` nearest the active hand preset's `(X, Y)` screen fraction (thirds of the screen on each axis; the foot preset's when there is no hand preset), so a later resolution or aspect change moves the overlay the least. `HandX`/`HandY` are the offsets from that anchor that land the new overlay's root on `LegacyGeometry.PanelRect(…, screenW, screenH)` (the in-game check is Task 7's `kv-placement`); `FootX`/`FootY` do the same for the foot root, relative to the hand offset. A non-active preset's geometry is multiplied by `p.Scale / activeScaleOfItsGroup`, and its own `X`, `Y` is dropped with a log line naming the preset and the dropped values.
  4. **Rain timing.** The active hand preset's `RainSpeed`, `RainTrackLength` and `RainDistance` become `RainSpeed`, `TrackLength` and `FadePx`. A foot or non-active value that differs is logged.
  5. **Rain colour** is baked as seen: the effective colour `TP/KeyViewer/KeyViewer.Rain.cs` computes today (`ThemeRain`, `:237-246`). Read it before Task 7 deletes it, and quote the lines in the test's comment. With `AccentAsTheme` on: white on the top row, the accent below, except rows with `RainColorCustom` and ghost keys, which keep their own colour. With it off: every row's own `RainColor`. Elements whose colour came from the accent get `TopazRainAccent = true` (Task 9 stores it; here it is written into `Raw["topazRainAccent"]`). `RainFollowsAccent` = `AccentAsTheme`.
  6. **Glow, halo, radius and ghost rain**, all per element, from the preset (`KeyViewer.Rain.cs:269-283`):
     - glow: `noteGlowColor`/`noteGlowOpacity` = `RainGlowColor` (default white at 0.5) × the element's baked rain colour; `noteGlowSize` = `RainGlowSize`; `noteGlowEnabled` = `RainGlowSize > 0`;
     - halo shadow: `quartzNoteShadowColor` = `RainShadowColor` as `rgba(…)` (default black at 0.5); `quartzNoteShadow` stays false, because Quartz's offset drop shadow is a different look; the size goes to `Raw["topazShadowSize"]` (Task 9 draws the halo);
     - `noteBorderRadius` = `RainRadius`;
     - elements carrying a ghost key: `ghostNoteColor`/`ghostNoteOpacity` = `GhostRainColor`, or the yellow (1, 0.9, 0) Topaz draws when it is unset (`KeyViewer.Build.cs:174-176`).
  7. **Flags and weights.** `ShowLabel` false → `LabelEnabled = false`. `ShowCount`, `ShowBackground`, `ShowBorder` and `ShowRain` map to the fields `ToJson` sets today; the tests pin each. Label and count weights map to the nearest weight the element model holds.
  8. **Counts.** For preset name N and key K, the count goes to the element in N's tab whose `KvTokens.FromDm(GlobalKey) == K` (the inverse of the `ToDm` name `ToJson` wrote, so keys outside Quartz's `KvKeyNames` table, such as F13, still match). When two elements carry K, the first in element order gets it, logged. Every tab from a duplicated name gets them, logged. A name no preset has (a renamed preset's orphan) is logged as "kept only in keycounts.txt.pre-kv". `PersistCounts` goes to `Raw`-level `topazPersistCounts[tab]` on the document root (Task 9's accessor).
  9. **Selection.** `SelectedTab` is the active hand tab, or the first hand tab when the index is out of range. `SelectedFootTab` is the active foot tab. `ShowHand` and `ShowFoot` are copied.

- [ ] **Step 1: Write the failing tests** in `Topaz.Tests`, one `Program.cs` line each:
  - `TestFactoryRoundTrip`: for each `KvFactoryPresets` preset, the tab has one key element per key cell with the right `GlobalKey`. Each key's rect equals `ToJson`'s slot rect × the scale ratio. Its idle and held background, text, border and count colours equal the preset's at 1/255. Its `displayText` equals `cell.Label` when that is set and is absent otherwise, so a later rebind renames the key (no baked key name). Stat cells became stat elements.
  - `TestNoRows`: an empty tab and one log line.
  - `TestUnparsableTokens`: `"Tab Nope 1"` keeps Tab and 1 and logs `Nope`.
  - `TestThirtyFivePresets`: 35 hand presets all named "A" give exactly 35 tabs with 35 distinct names, and no `custom-quartz` tab.
  - `TestRenamedPresetCounts`: counts under the current name land; an orphan name is logged; nothing throws.
  - `TestCountsOutsideTable`: F13 and F15 counts land on their elements; a preset with two cells bound to the same key puts its count on exactly one element, with one log line.
  - `TestDuplicateNames`: two tabs, unique names, both carry the counts, one log line.
  - `TestMouseTokens`: `LMB`/`RMB` become `MOUSE1`/`MOUSE2` global keys, and `KvTokens.FromDm("MOUSE1") == KeyCode.Mouse0`.
  - `TestRainColourBake`: with `AccentAsTheme` on, white top row, accent lower row, a `RainColorCustom` row and a ghost key keep their own colours, and `topazRainAccent` is set only on the accent rows; with it off, every row's own `RainColor` and no `topazRainAccent`.
  - `TestGlowAndShadow`: a preset with `RainGlowSize` 8, a red `RainGlowColor`, `RainShadowSize` 6, a blue `RainShadowColor`, `RainRadius` 4 and a green `GhostRainColor` gives `noteGlowSize` 8 with `noteGlowEnabled`, glow = red × the rain colour, `quartzNoteShadowColor` blue with `quartzNoteShadow` false, `topazShadowSize` 6, `noteBorderRadius` 4, and green `ghostNoteColor` on the element carrying the ghost key; `RainGlowSize` 0 gives `noteGlowEnabled` false, and an unset `GhostRainColor` gives yellow.
  - `TestScaleBakeAndOffsetLog`: a non-active preset at Scale 1.5 against active 1.0 → rects ×1.5, plus the log line.
  - `TestActiveGlobals` (placement and timing).
  - `TestPlacementAnchors`: an active hand preset at (0.01, 0.01), (0.99, 0.01), (0.01, 0.99), (0.99, 0.99) and (0.5, 0.5) gets `Anchor` BottomLeft, BottomRight, TopLeft, TopRight and MiddleCenter.
  - `TestGhostKeys`: ghost keys survive as `ToJson` writes them.
  - `TestPersistCountsFlag`.
  - `TestDeterministic`: converting twice gives the same JSON text.

  In `KvCountsTests`: tabs and spaces, a bad count, an unknown `KeyCode`, a missing file, and an empty file. In `LegacyGeometryTests`: factory 12K at 1920×1080 and at 2560×1440 against hand-computed numbers written in the test.

  Run `T/test.sh`. Expected: FAIL (build: `KvConvert` missing).
- [ ] **Step 2: Move** the legacy classes, `KvTokens`, `KvFactoryPresets` and `DmNotePreset.Json.cs` with no behaviour change. Build the game DLL.
- [ ] **Step 3: Implement** `KvCountsFile`, `LegacyGeometry` and `KvConvert` per the mapping.
- [ ] **Step 4: Run** `T/test.sh`. Expected: `ALL PASS`. Also `dotnet build` with 0 errors, and `--check` `clean`.
- [ ] **Step 5: Commit** (T): `feat: convert row presets to the key viewer layout model`.

---

### Task 7: The runtime replaces the row overlay

**Files:**
- Create: `TP/KeyViewer/TopazKv.cs`, `TP/KeyViewer/Extras/KeyViewerOverlay.Topaz.cs`, `TP/SelfTest/TopazSelfTest.Kv.cs`
- Delete: `TP/KeyViewer/KeyViewer.cs`, `KeyViewer.Build.cs`, `KeyViewer.Keys.cs`, `KeyViewer.Rain.cs`, `KeyViewer.Sprites.cs`, `VerticalFade.cs`, and `RoundedRectGraphic.cs` if `grep -rn RoundedRectGraphic TP` then finds no other user
- Modify:
  - `TP/MainClass.cs`: the `keyViewer` sites at `:24`, `:69`, `:280-282`, `:302`, `:331-335`, `:366`, `:370`, `:422`, `:502` and `:529` become `TopazKv` calls.
  - `TP/KeyViewer/KeyLimiter.cs:341-343`: keys come from the shown tabs. `:365-372`: the keys withheld from the game come from `TopazKv.GhostKeys()`, not the frozen `settings.Hand.GhostKeys`.
  - `TP/UI/LocationEditor.cs:141-148`: drags the runtime's hand and foot roots.
  - `TP/UI/Pages/PageUI.cs:56-57`: "Reset all positions" calls `TopazKv.ResetPlacement()` instead of writing the legacy `Hand`/`Foot` `X`/`Y`.
  - `TP/Patches/Patches.cs:231`, `:337`, `:347`: `KeyViewer.PauseMenuOpen` becomes `TopazKv.PauseMenuOpen` (the flag moves with `SceneHides`).
  - `TP/UI/Pages/PageInput.cs:29`: label "Use Key Viewer keys (shown layouts)", with Loc.
  - `TP/KeyViewer/Shim/OverlayShim.cs`: `OverlaySwitch.Enabled` appends `&& !Topaz.TopazKv.SceneHides()`.
  - `TP/Util/Loc.cs`.
  - `MIRROR.txt`:
    - patch `topaz-root-visibility` in `KeyViewerOverlay.Update.cs`, where the runtime sets the roots' active state every frame: `root` shows on `show && TopazHandShown()`, `footRoot` on `show && footBuilt && TopazFootShown()`. (`EndPreview` needs no patch: the shim's `OverlayPreview` never ends a preview.)
    - patch `topaz-jint-version` in `Js/KvJsAssemblies.cs`: when `AlreadyLoaded(name)` finds a copy, `EnsureLoaded` fails as it does for a missing resource unless `Topaz.TopazKv.JsVersionMatches(name)`, so a Quartz carrying another Jint turns Topaz's JavaScript plugins off (CSS and rain stay) instead of binding to the wrong version.

**Interfaces:**
- Consumes: mirrored `KvJsAssemblies.EnsureLoaded`, `KvJsRuntime.Reload`, `KeyViewerOverlay.EnsureConf`/`Conf`/`Initialize`/`Rebuild`/`RequestLayoutRebuild`/`Dispose`/`FlushCounts`, `KvStore.RegisterHandle`/`UnregisterHandle`/`Current`/`RequestSave`, the same sequence as `Q/Quartz/Features/KeyViewer/KeyViewerModule.cs:8-68`; the shim.
- Produces:

```csharp
namespace Topaz {
internal static class TopazKv {                   // every member is a no-op (or empty) until Init ran
    internal static void Init();          // EnableFeatures: JS assemblies, conf, KvStore handle, overlay on a Topaz root object
    internal static void Dispose();       // DisableFeatures / StopMod: flush counts, save, dispose
    internal static void Tick();          // per frame from MainClass's update; cheap when hidden
    internal static void ApplySettings(); // Topaz switches -> Conf (ShowOutsideGame true, SyncToKeyLimiter = KeyLimiterUseKvKeys) + RequestLayoutRebuild
    internal static void Rebuild();
    internal static void ResetPlacement();// "Reset all positions": KeyViewerOverlay.ResetPosition() (Quartz's default placement) + RequestLayoutRebuild
    internal static bool SceneHides();    // editor / main menu / paused rules, moved from KeyViewer.cs:139-170
    internal static bool PauseMenuOpen;   // moved from KeyViewer; written by Patches.cs
    internal static IEnumerable<KeyCode> ShownKeys();   // key elements of SelectedTab (if hands shown) and SelectedFootTab (if feet shown)
    internal static IEnumerable<KeyCode> GhostKeys();   // ghost keys of SelectedTab's elements while hands are shown (KeyLimiter withholds them)
    internal static bool JsVersionMatches(string assemblyName);   // the loaded copy's version equals the one Topaz references
#if DEBUG
    internal static bool ForceInGame;  internal static string FakeScene;   // self-test seams for GameStats.InGame and SceneHides
#endif
}
}
namespace TopazKv.Features.KeyViewer {            // Extras: partial of the mirrored KeyViewerOverlay
    public static partial class KeyViewerOverlay {
        internal static RectTransform TopazHandRoot { get; }  internal static RectTransform TopazFootRoot { get; }
        static bool TopazHandShown();      // Topaz.MainClass.Settings.ShowHandViewer
        static bool TopazFootShown();      // Topaz.MainClass.Settings.ShowFootViewer
    }
}
```

- **Positions editor.** `LocationEditor`'s hand and foot entries read `TopazHandRoot` and `TopazFootRoot`. On release they write `Conf.DmOffsetX`/`DmOffsetY` (the foot: `DmFootOffsetX`/`DmFootOffsetY`, relative to the hand offset, and `DmFootPlaced = true`), measured from `Conf.DmAnchor` through the inverse of Task 6's placement, then `KeyViewerOverlay.Save()` and `RequestLayoutRebuild()`. This is the spec's "Positions drag writes the new placement". The legacy preset `X`/`Y` are no longer written.
- **Input.** `TopazKv.Tick` runs the overlay's own update path inside `PrismBridge.Exempt` (the shim), as the old `PollKeys` ran inside `RawReadExempt`.

- [ ] **Step 1: Write the failing groups** in `TopazSelfTest.Kv.cs`. Each runs in `Guard`; `Guard` gains the key viewer now, after plan 13's `KvGuard` (document text kept and restored with `KeepCountsFrom`, plus `KeyViewer.json`), beside Task 3's settings restore.
  - **`kv-runtime`:**
    - with `ForceInGame`, the canvas `TopazKeyViewerCanvas` exists and is active;
    - `FakeScene = "editor"` with `HideKeyViewerInEditor` hides it, and `"menu"` with `HideKeyViewerInMainMenu` hides it;
    - `ShowHandViewer = false` hides the hand root within one frame, and `ShowFootViewer` toggles the foot root within one frame (the spec's "hand/foot toggles not rebuilding" fix);
    - with `ShowFootViewer = false` (Topaz's default) and a foot tab selected, as after a fresh migration, the foot root is inactive after the first frame;
    - `PauseMenuOpen = true` hides the canvas;
    - master off (`MainClass.SetMasterEnabled(false)`, restored) removes the canvas.
  - **`kv-input`:** with a guarded document holding a key element `KeyA` and a key element `MOUSE1` on the selected tab, `FakeHeld = { A }` for one frame lights A's box and adds 1 to its count; `FakeHeld = { Mouse0 }` does the same for the MOUSE1 element.
  - **`kv-limiter`:** `KeyLimiter`'s allowed set equals `ShownKeys()` while `KeyLimiterUseKvKeys`. A ghost key `G` added to a selected-tab element through the runtime is in its withheld set, and a token only the frozen `Hand.GhostKeys` holds (`H`, set in memory) is not.
  - **`kv-placement`:** with the converted factory presets and their globals applied, the hand root's screen rect equals `LegacyGeometry.PanelRect(activeHand, Screen.width, Screen.height)` within 2 px.
  - **`kv-positions`:**
    - a programmatic drag of the hand entry by +50 px in `LocationEditor` writes `Conf.DmOffsetX` so that the root moves 50 ± 1 px after release. No rebuild happens during the drag frames (count `Rebuild` calls through a DEBUG counter in Extras);
    - the Overlay page's "Reset all positions" sets `Conf.DmOffsetX`/`DmOffsetY` to what `KeyViewerOverlay.ResetPosition` gives and moves the hand root there.
  - **`kv-coexist`:** when an assembly named `Quartz` or `QuartzUmm` (Quartz's UMM build) is loaded, both `QuartzKeyViewerCanvas` and `TopazKeyViewerCanvas` exist after `ForceInGame`, and `AppDomain.CurrentDomain.GetAssemblies()` holds exactly one `Jint`. It logs `INFO jint loaded <version> referenced <version>`, and `JsVersionMatches("Jint")` agrees with those two. Otherwise it writes `INFO quartz absent`.
  - **`kv-perf`:** `[perf] topaz kv hidden tick mean <µs>` over 10 000 calls with the key viewer hidden. `FAIL` above 5 µs.

  Build. Expected: FAIL at build (`TopazKv` missing).
- [ ] **Step 2: Implement** `TopazKv` and the Extras partial, rewire `MainClass`, `KeyLimiter`, `LocationEditor`, `PageUI` and `Patches`, delete the old overlay files, and add the two patches (`sync`, `--check` clean). Until Task 8 runs migration, `Init` starts on `KvStore`'s empty document if no `KeyViewerLayout.json` exists (Task 4's `topaz-no-quartz-migration` keeps Quartz's stock layout out). Task 8 replaces that with the real migration before any release. Then the legacy-writer gate: `grep -rn '\.Hand\.\(X\|Y\)\|\.Foot\.\(X\|Y\)\|KvHandPresets\|KvFootPresets' TP --include='*.cs'` hits only `Settings/Settings.cs`, `Settings/KeyViewerLegacy.cs`, `KeyViewer/Legacy/*`, `KeyViewer/Migration/*`, `UI/Pages/PageKeyViewer*.cs` (Task 10 rewrites them) and `SelfTest/*`.
- [ ] **Step 3: Run** `T/test.sh` and the run block with `GROUPS="kv-shim kv-runtime kv-input kv-limiter kv-placement kv-positions kv-coexist kv-perf"`. Expected: `DONE fail=0`, and `rig-topaz.sh post` removes the run's `KeyViewerLayout.json`.
- [ ] **Step 4: Commit** (T): `feat: run the key viewer on the mirrored runtime`.

---

### Task 8: Migration on load, and profiles that carry the layout

**Files:**
- Create: `TP/KeyViewer/Migration/KvMigrate.Core.cs` (BCL + `System.IO`; linked offline), `TP/KeyViewer/Migration/KvMigrate.cs`, `TP/KeyViewer/Migration/KvProfiles.cs`, `T/Topaz.Tests/KvMigrateTests.cs`, `TP/SelfTest/TopazSelfTest.Migrate.cs`
- Modify:
  - `TP/Settings/Settings.cs`: add `public int KvMigrated = 0;` and `public bool KvRainFollowsAccent = false;` beside `:384-394`. Every path that converts or adopts a layout sets `KvRainFollowsAccent` from `AccentAsTheme`, so the field default never decides it.
  - `TP/Util/Profiles.cs`: `SaveCurrent` `:58`, `Delete` `:82` and `Load` `:94` call `KvProfiles` with the name after `SanitizeName`.
  - `TP/MainClass.cs`: migration runs before `TopazKv.Init`. A `KvMigrate.Run` that throws is caught and logged there, and `TopazKv.Init` is skipped for this session.
  - `TP/Util/Loc.cs`.

**Interfaces:**
- Consumes: `KvConvert.FromLegacy`, `KvCountsFile.Parse` (Task 6); mirrored `KvStore.Load`/`Replace`/`Save`/`LayoutPath`, `KeyViewerOverlay.Conf`/`Save`; the shim's `SettingsRegistry` list.
- Produces:

```csharp
namespace Topaz {
internal static class KvMigrate {                                  // KvMigrate.Core.cs: no game types
    internal const int Version = 1;
    internal enum Plan { Nothing, Convert, AdoptExisting }
    internal static Plan Decide(int markerVersion, bool layoutUsable);   // usable layout: marker >= Version -> Nothing, else AdoptExisting;
                                                                        // no usable layout (missing or corrupt) -> Convert, whatever the marker
    internal static bool Backup(string modDir, Action<string> log);     // copies (File.Copy, never overwriting) Settings.xml -> Settings.xml.pre-kv and
                                                                        // keycounts.txt -> keycounts.txt.pre-kv; the originals stay; false only on an IO error
}
internal static partial class KvMigrate {                          // KvMigrate.cs: in game
    internal static Plan Run(Settings s, string modDir);
    // 1. KvStore.Load() before any Conf access; layoutUsable = the layout file existed and still exists afterwards
    //    (that load moves a corrupt file to KeyViewerLayout.corrupt-N.json);
    // 2. Decide; a marker >= Version with no usable layout logs "key viewer: layout missing or corrupt; converting again from
    //    the presets kept in Settings.xml";
    // 3. Convert: Backup; LegacyKv from s + keycounts.txt; KvConvert.FromLegacy(…, Screen.width, Screen.height);
    //    KvStore.Replace + Save; Conf <- KvGlobals; s.ShowHandViewer/ShowFootViewer kept; s.KvMigrated = Version;
    //    one log line with counts and [perf];
    //    AdoptExisting: s.KvMigrated = Version, one log line saying row edits made while downgraded stay in Settings.xml;
    // 4. Convert and AdoptExisting set s.KvRainFollowsAccent = s.AccentAsTheme, then Settings.Save.
    // A conversion exception leaves the marker unchanged, writes no layout, logs, and rethrows (MainClass then skips TopazKv.Init).
#if DEBUG
    internal static bool ForceFail;                                // the next conversion throws
#endif
}
internal static class KvProfiles {                 // every name here is already through Profiles.SanitizeName
    internal static void Saved(string name);     // after Profiles.SaveCurrent: KvStore.Save + copy KeyViewerLayout.json / KeyViewer.json
                                                 // to Profiles/<name>.KeyViewerLayout.json / <name>.KeyViewer.json (atomic)
    internal static void Loaded(string name, int markerBefore);   // after Profiles.Load: s.KvMigrated = markerBefore; siblings present ->
                                                 // KvStore.Replace(parse) + Conf load; absent (old profile, "Default", "Azure") ->
                                                 // KvConvert over that profile's own presets (built-ins: KvFactoryPresets), counts carried
                                                 // from the current document by tab name, Conf <- that conversion's KvGlobals,
                                                 // s.KvRainFollowsAccent = s.AccentAsTheme, then Save; then TopazKv.Rebuild
    internal static void Deleted(string name);   // removes the siblings
}
}
```

- **Frozen legacy fields.** After migration nothing writes `KvHandPresets`, `KvFootPresets`, `KvActiveHand` or `KvActiveFoot` except a profile load, which restores that profile's own presets (`Profiles.Load` copies every field). Task 7 removes the overlay's writers and `PageUI`'s reset; Task 10 removes the last one, the row editor. They stay serialized, so an older Topaz still finds the player's presets, and a missing or corrupt layout is converted again from them.
- **Downgrade, then upgrade.** An older Topaz drops the unknown `KvMigrated` when it saves. The next upgrade sees no marker but an existing `KeyViewerLayout.json`, and adopts it untouched with a log line. Row edits made while downgraded are not converted; the log line says so, and they stay in `Settings.xml`.

- [ ] **Step 1: Write the failing tests.**
  - Offline `KvMigrateTests`:
    - `TestDecideTable`, all four rows: (0, no layout) → Convert, (0, layout) → AdoptExisting, (1, no layout) → Convert, (1, layout) → Nothing;
    - `TestBackupOnce`: after the first `Backup`, `Settings.xml` and `keycounts.txt` still exist byte-identical to before; a second `Backup` after `Settings.xml` changed leaves the first `.pre-kv` byte-identical;
    - `TestBackupWithoutCounts`: no `keycounts.txt` means no counts backup, no error, and still `true`.

    These use temp dirs.
  - In-game `TopazSelfTest.Migrate.cs` groups:
    - **`kv-migrate`:** the load already ran. `KvMigrated == 1`; `Settings.xml.pre-kv` exists; `KvStore.Current` has one tab per legacy preset; the active hand tab is `SelectedTab`; the active preset's counts (from `keycounts.txt.pre-kv`) are on its elements; the log holds exactly one `key viewer: converted` line and no `[KeyViewer] Migrated the` line (Quartz's own migration never ran).
    - **`kv-migrate-again`:** `KvMigrate.Run` returns `Nothing`, and the md5s of the layout and both backups are unchanged.
    - **`kv-migrate-fail`:** with `KvMigrated` 0 in memory, the layout file moved aside into `$TD/selftest-aside/` and `ForceFail` set, `Run` throws; afterwards no `KeyViewerLayout.json` exists, `KvMigrated == 0`, and `Decide(0, false) == Convert`. The group moves the file back; `Guard` restores the rest.
    - **`kv-corrupt`:** with the marker at 1, writing `{not json` to the layout file and calling `Run` returns `Convert`; a `KeyViewerLayout.corrupt-N.json` exists; `KvStore.Current` has one tab per legacy preset; the log has the "converting again" line. The same with the layout file deleted. The group deletes the quarantine file it made.
    - **`kv-downgrade`:** with `KvMigrated` set to 0 in memory, `Run` returns `AdoptExisting` and the layout's md5 is unchanged. Marker restored by `Guard`.
    - **`kv-profiles`:**
      - saving `selftest-p1` writes the XML and both siblings;
      - saving `selftest-p/3` writes `selftest-p3.xml` and siblings named `selftest-p3.*`, and loading it applies its placement globals to `Conf`;
      - a document change then `Load("selftest-p1")` restores the saved tabs, keeps live counts by tab name, and keeps `KvMigrated == 1`;
      - a `selftest-p2.xml` written without siblings (copy p1's XML, delete its siblings) converts on load with that profile's own globals applied to `Conf`, and then has siblings;
      - `Load("Default")` and `Load("Azure")` produce the factory tabs;
      - the group deletes `selftest-p1`/`p2`/`p3` and their siblings, and the player's current profile state is restored by `Guard`.
    - **`kv-legacy-frozen`:** after a guarded edit through the runtime, the Overlay page's "Reset all positions" and a `Settings.Save`, the `<KvHandPresets>` element of `Settings.xml` equals the one in `Settings.xml.pre-kv` byte for byte.

  Run `T/test.sh`. Expected: FAIL (`KvMigrate` missing).
- [ ] **Step 2: Implement** per the Produces block. `KvMigrate.Run` reads the counts from `keycounts.txt` itself (`KvCountsFile.Parse`), never from the old overlay. A conversion exception leaves the marker unchanged, writes no layout and rethrows; `MainClass` logs it and leaves the key viewer off for this session, so nothing saves a layout and the next launch converts again.
- [ ] **Step 3: Run** `T/test.sh` (`ALL PASS`) and the run block with `GROUPS="kv-migrate kv-migrate-again kv-migrate-fail kv-corrupt kv-downgrade kv-profiles kv-legacy-frozen kv-runtime"`. Expected: `DONE fail=0`. Then check against the pre-run copy:
  - `md5 -q "$R/topaz-copy/Settings.xml"` equals the md5 of the run's `Settings.xml.pre-kv`;
  - `rig-topaz.sh post` removes `Settings.xml.pre-kv`, `KeyViewerLayout.json`, `KeyViewer.json` and the `selftest-*` profile files, and restores `Settings.xml`.

  Copy `.pre-kv` aside into `$R` before `post` for this comparison.
- [ ] **Step 4: Commit** (T): `feat: migrate row presets on first load and carry layouts in profiles`.

---

### Task 9: Topaz-only partials: counts, halo and rain colour

**Files:**
- Create: `TP/KeyViewer/Extras/KvDocument.Topaz.cs`, `TP/KeyViewer/Extras/KvElement.Topaz.cs`, `TP/KeyViewer/Extras/RainRenderer.Topaz.cs`, `TP/SelfTest/TopazSelfTest.Extras.cs`
- Modify: `TP/KeyViewer/Extras/KeyViewerOverlay.Topaz.cs`, `MIRROR.txt` (hook patches, one call each), `TP/KeyViewer/TopazKv.cs`, `TP/Util/Loc.cs`

**Interfaces:**
- Consumes: mirrored `KvDocument.Root`, `KvElement.Raw`, `KeyViewerOverlay`'s rain, counts and save paths (read them at HEAD to place each hook); `KeyViewerOverlay.SpawnDmRain` (`KeyViewerOverlay.Rain.cs`, which fills a pooled `RawRain` from the box's `DmNoteSpec` and `Box.Source`, the element) and `RainGraphic.AddDrop` (`RainRenderer.cs`, which draws a drop's shadow, body, border and glow into one mesh).
- Produces:

```csharp
namespace TopazKv.Features.KeyViewer.Layout {
    internal sealed partial class KvDocument {
        internal bool PersistCounts(string tab);  internal void SetPersistCounts(string tab, bool on);   // Root["topazPersistCounts"][tab], default true
        internal void ResetCounts(string tab);    // that tab's elements only
    }
    internal sealed partial class KvElement {
        internal float TopazShadowSize { get; set; }   // Raw["topazShadowSize"], 0 = none
        internal bool TopazRainAccent { get; set; }    // Raw["topazRainAccent"]
    }
}
namespace TopazKv.Features.KeyViewer {
    public static partial class KeyViewerOverlay {
        static Color TopazRainColour(KvElement e, Color baked);   // accent when Settings.KvRainFollowsAccent && e.TopazRainAccent
        static void TopazAfterLoad(KvDocument d);                  // zero counts of tabs with PersistCounts false
        static bool TopazSkipCountSave(string tab);                // true for those tabs
        static void TopazRainHalo(RawRain raw, Box box);   // from SpawnDmRain: TopazShadowSize = box.Source.TopazShadowSize,
                                                            // TopazShadowColor = box.Dm.RainShadowColor; always writes both, since drops are pooled
    }
    internal sealed partial class RawRain { internal float TopazShadowSize; internal Color TopazShadowColor; }
    internal sealed partial class RainGraphic {
        void TopazHalo(VertexHelper vh, RawRain raw, float dNear, float dFar, float xMin, float yMin, float xMax, float yMax);
            // from AddDrop, before the body: a soft band TopazShadowSize px wide around the drop in TopazShadowColor, fading
            // outwards like Topaz's old RainShadow halo (KeyViewer.Rain.cs:280-281), with the drop's corner radius; nothing at size 0
#if DEBUG
        internal static int TopazHaloQuads;   // quads TopazHalo emitted in the last mesh build (kv-halo reads it)
#endif
    }
}
```

- **Patches.** Each hook is one declared patch in `MIRROR.txt`: a call to the Extras method at the place the mirror computes rain colour, loads the document, saves counts, fills a rain drop (`SpawnDmRain`) and draws one (`AddDrop`), plus the `partial` keyword on `RawRain` and `RainGraphic`. Glow, radius and ghost rain colour need no hook: Task 6 wrote them into the element fields the mirror already draws. Foot counts follow whatever the mirror does for foot elements. If foot presses do not count or do not save there, one more patch routes them like hand presses, and its `why:` says so.

- [ ] **Step 1: Write the failing groups** in `TopazSelfTest.Extras.cs`, each in `Guard`:
  - **`kv-persist`:** a tab with `PersistCounts` false has zero counts after `KvStore.Save`, `KvStore.Load` and `TopazKv.Rebuild`, and its counts are absent from the saved JSON. A true tab keeps its counts.
  - **`kv-reset-one`:** `ResetCounts(tabA)` zeroes tab A and leaves tab B (the spec's "preset count reset hitting every preset" fix).
  - **`kv-rename-counts`:** `RenameTab` then save and reload keeps every count (the "renamed presets orphaning counts" fix).
  - **`kv-foot-counts`:** `FakeHeld = { KeyCode.F1 }` on a shown foot tab adds 1, and the count survives save and reload.
  - **`kv-rain-accent`:** with the switch on, changing `UiAccentCustom` and the accent then rebuilding recolours `TopazRainAccent` elements' rain to the new accent. A custom one keeps its colour. With the switch off, the baked colour is used.
  - **`kv-halo`:** a fake press on an element with `TopazShadowSize = 6` and a blue `quartzNoteShadowColor` spawns a drop whose `RawRain` carries 6 and blue, and the next mesh build has `TopazHaloQuads > 0`; with 0 it carries 0 and `TopazHaloQuads == 0`. A converted element's `noteGlowSize`, `noteBorderRadius` and `ghostNoteColor` reach its `DmNoteSpec` (`RainGlowSize`, `NoteRadius`, `GhostRain`).

  Build. Expected: FAIL (members missing).
- [ ] **Step 2: Implement** the partials and patches (`sync`, `--check` clean).
- [ ] **Step 3: Run** `T/test.sh` and the run block with `GROUPS="kv-persist kv-reset-one kv-rename-counts kv-foot-counts kv-rain-accent kv-halo kv-input"`. Expected: `DONE fail=0`.
- [ ] **Step 4: Commit** (T): `feat: keep Topaz's count, halo and rain-colour options on the new model`.

---

### Task 10: The reduced Key Viewer page (the uGUI fallback)

**Files:**
- Rewrite: `TP/UI/Pages/PageKeyViewer.cs`
- Delete: `TP/UI/Pages/PageKeyViewer.Rows.cs`
- Modify:
  - `TP/UI/Pages/PageOverlay.cs`: the weight rows' shared state at `:74-75` and `:461-478`, so the Key Viewer page reads weights from settings and does not need `PageOverlay` built first.
  - `TP/MainClass.cs:370`, `:373-376`: the build-order comment and `OnKeyViewerRebuild`.
  - `TP/UI/UICore.cs:103`, `:563`: "Alt + T".
  - `TP/Util/PrismBridge.cs:402`: "Alt + T to open or close".
  - `TP/Util/Loc.cs`.
- Create: `TP/SelfTest/TopazSelfTest.Fallback.cs`

**Interfaces:**
- Consumes: `UIBuilder` rows as today; mirrored `KvDocument` tab members, `KvStore.Import`/`Export` (or `ImportFromPath`/`ExportToPath`), `KvDocument.SplitFootTabs`; `TopazKv.Rebuild`.
- Produces: `PageKeyViewer.Build(PageStack)` with these rows, in order. Every label is English through `UIBuilder`, and every new one is in Loc.
  1. **Section "Key Viewer".**
     - Toggles: "Enable" (`ShowKeyViewer`), "Hide in level editor", "Hide in main menu".
     - Section "Hand" › "Enabled" (`ShowHandViewer`); section "Foot" › "Enabled" (`ShowFootViewer`).
     - The font picker and the label and count weight rows, as `PageKeyViewer.cs:49-65` builds them today.
     - New: "Rain follows accent" (`KvRainFollowsAccent`).
     
     Each toggle calls `TopazKv.ApplySettings()` once.
  2. **Section "Layouts".** One row per hand tab, then per foot tab, of `KvStore.Current`. Each row has the tab name (a `TextInput` that renames on submit) and these buttons:
     - "Use": sets `SelectedTab` or `SelectedFootTab`, shows that group, and rebuilds;
     - "Duplicate";
     - "Delete": a `DangerButton`, two clicks; disabled on the last hand layout;
     - "Export to DM Note": writes `DmNote/<name>.json` through the mirrored export.
  3. **"DM Note presets" navigation row**, as today (`PageKeyViewer.cs:80-122`), listing `DmNote/*.json`. "Import" adds the file as new tabs with foot keys split into a foot tab. The "Rescan folder" and "Open DM Note folder" buttons stay.
  4. **A row reading "Layouts are edited in the new menu"** with an "Open" button. In this part it is disabled, with the reason "Needs the new menu (PrismLib.UI)". Part B enables it through its door, and it shows PrismLib.UI's `RestartPrompt` when a newer PrismLib.UI is waiting.

  The page never writes `KvHandPresets`, `KvFootPresets`, `KvActiveHand` or `KvActiveFoot`.

- [ ] **Step 1: Write the failing group** `kv-fallback`, in `Guard`:
  - building the Key Viewer tab finds every label above;
  - "Use" on another hand tab changes `SelectedTab` and the overlay's root contents;
  - renaming keeps counts;
  - "Duplicate" adds a tab;
  - "Delete" needs two clicks and is disabled on the last hand tab;
  - exporting `selftest-x` writes `DmNote/selftest-x.json`, deleted by the group;
  - importing a fixture DM Note JSON (written by the group into `DmNote/selftest-in.json`, with two foot keys) adds a hand tab and a foot tab;
  - the legacy fields in `Settings.xml` are unchanged (as in `kv-legacy-frozen`);
  - `UICore`'s hint text contains "Alt + T" and not "Ctrl".

  Build. Expected: FAIL.
- [ ] **Step 2: Implement** per the Produces block. Delete the row editor, and fix the weight-row dependency so the KV page builds alone (`grep -n "RefreshFontWeightRows" TP` shows no cross-page reset left).
- [ ] **Step 3: Run** the run block with `GROUPS="kv-fallback kv-runtime"`. Expected: `DONE fail=0`. Through computer use, open the panel with Alt+T, open the Key Viewer tab, and take a screenshot into `$R`. The self-test quits on its own; take the screenshot before `DONE` by putting `kv-fallback` last and waiting 10 s inside the group with the tab open.
- [ ] **Step 4: Commit** (T): `feat: reduce the classic key viewer page to switches and a layout list`.

---

### Task 11: Credits, notices, docs, and the part A acceptance run

**Files:**
- Create: `T/THIRD-PARTY-NOTICES.md`
- Modify:
  - `T/README.md` and `T/README_kr.md`: a Credits section, both files together.
  - `T/deploy.sh`, `T/release.sh`: ship `THIRD-PARTY-NOTICES.md` beside `LICENSE`. `release.sh` also runs `python3 -I tools/mirror-quartz-kv.py --check --strict` before building and stops on a failure, so a release never ships a mirror behind Quartz.
  - `T/docs/keyviewer.md`: rewritten for the model, files, backups, profiles and the mirror.
  - `T/docs/settings.md`: `:188` and `:192` Alt+T, plus the new files `KeyViewerLayout.json`, `KeyViewer.json` and `*.pre-kv`, the `KvMigrated` and `KvRainFollowsAccent` fields, and that the mirror's pollers run through the shim's `PrismBridge.Exempt`.
  - `T/docs/ui-shell.md:54`, `:68`: Alt + T.
  - `T/docs/project-layout.md`: the new folders.
  - `T/REFERENCE.md`, if it lists files.

**Interfaces:**
- Consumes: `Q/Quartz/Features/KeyViewer/libs/THIRD-PARTY-NOTICES.md:5,215,245,277` and `Q/THIRD-PARTY-NOTICES.md:23-37` (the notice texts); Quartz's README for its repository URL.
- Produces:
  - `THIRD-PARTY-NOTICES.md` with sections:
    - **"Quartz key viewer runtime"**: GPL-3.0, authors koren and square3ang, with sbrothers7. It names the folder `Topaz/KeyViewer/Quartz/` and the Quartz repository URL.
    - Jint 4.16.0 (BSD-2-Clause), Acornima 1.7.0 (BSD-3-Clause), System.Runtime.CompilerServices.Unsafe 6.0.0 (MIT) and SixLabors.ImageSharp 2.1.13 (Apache-2.0), each with the licence text copied from Quartz's notices.
  - The READMEs' Credits section names the same people and libraries. The Korean README is in the README's existing register.

- [ ] **Step 1: Write the failing check.** `grep -c "koren" T/THIRD-PARTY-NOTICES.md T/README.md T/README_kr.md` reports at least 1 in each, and `grep -n "Ctrl + T\|Ctrl+T" -r T/Topaz T/docs` prints nothing. Expected: FAIL.
- [ ] **Step 2: Write** the notices, credits and docs.
- [ ] **Step 3: Loc audit.** Every English literal passed to `UIBuilder` in `TP/UI/Pages/*.cs` that this part added or changed has a Korean entry. List the literals (`grep -ohE 'UIBuilder\.[A-Za-z]+\([^,]+, "[^"]+"' …`) and compare with `Loc.cs`'s keys. Missing entries are added; this is the spec's "missing Korean labels" fix for the classic pages this part touched.
- [ ] **Step 4: The acceptance runs.**
  - **Beside Quartz.** The run block with an empty marker, which runs every registered group. Expected: `DONE fail=0`, and `rig-topaz.sh post` prints no `unexpected` line.
  - **Topaz alone.** Before launch, record `md5 -r` of and move aside into `$R/aside/` whatever of these exists: `$G/Mods/` and `$G/UMMMods/` entries whose name contains `Quartz`, plus `$G/UMMMods/{Sapphire,LayoutProbe}`. Run with an empty marker. Expected: `DONE fail=0` with `INFO quartz absent`, and the JavaScript runtime loaded from Topaz's own resources (`kv-coexist` passes, one Jint). Move everything back and compare md5s; every line must be identical.
  - **Sizes.** Record the size of `TP/bin/Debug/Topaz.dll` against `"$B/size-before.txt"` in the report.
  - **Packaging.** `release.sh` is not run, because it bumps versions. Check its staging list by reading it: `grep -n "THIRD-PARTY\|Facet.0.2\|PrismLib.UI\|PrismLib.bundle\|--strict" T/release.sh` shows each once.
  - **Report.** Its first line: "A dev Topaz with the key viewer migration is installed in UMMMods/Topaz; the next launch of ADOFAI migrates your key viewer (backups: Settings.xml.pre-kv, keycounts.txt.pre-kv)." Then the sizes and the declared patches.
- [ ] **Step 5: Commit** (T): `docs: credit Quartz's key viewer authors and document the new key viewer`.

---

## Self-review

- **Spec coverage.**
  - G3 "key viewer moves from rows to Quartz's model": Tasks 4, 5, 7 and 9.
  - "Migration … through its own `DmNotePreset.ToJson` … keeps the active ones active, carries counts, keeps Topaz-only options … keeps a backup": Tasks 6 and 8.
  - "uGUI stays only as fallback … classic menu link": Task 10 (the reduced page; part B adds the link).
  - The G3 bug list:
    - hand/foot toggles: Task 7 `kv-runtime`;
    - count reset: Task 9 `kv-reset-one`;
    - renamed presets: Task 9 `kv-rename-counts` and Task 6 `TestRenamedPresetCounts`;
    - sliders rebuilding per drag frame: the row editor and its sliders are deleted in Task 10, and the new editor commits on release (part B, plan 13);
    - Ctrl+T text: Tasks 10 and 11;
    - stale docs: Task 11;
    - key names differing between editor and overlay: one model and one name function, checked in part B;
    - missing Korean labels: Task 11 for the classic pages, part B for the new ones.
  - "Calls made after review" › Topaz:
    - SDK and dotnet: Task 2;
    - the mirror under `Topaz/KeyViewer/Quartz/` behind one shim, with the same Jint and Acornima: Tasks 4–5;
    - storage and quarantine: the mirrored `KvStore` (Task 5), and a missing or corrupt layout converted again (Task 8 `kv-corrupt`);
    - profiles: Task 8;
    - backups, marker and frozen fields, and the 30-tab cap: Tasks 6, 7 (the `PageUI` reset and the legacy-writer gate) and 8;
    - placement and timing to the globals, scale baked: Task 6;
    - rain colour, "rain follows accent", glow (colour × tint, per element) and the halo on the rain drop: Tasks 6 and 9;
    - hide in editor / main menu / while paused, and hide-all-UI: Tasks 5 and 7;
    - foot and per-tab persist counts: Task 9;
    - mouse buttons: Tasks 5, 6 and 7.
  - Part B covers the switcher and editor behaviour.
- **Placeholder scan.** Every step names files, commands and expected output. Where the mirror's internals decide a detail (where a hook goes, which Quartz type is pure), the step says how to decide and how the check proves it.
- **Type consistency.**
  - `KvConvert.FromLegacy(LegacyKv, float, float) → KvConvertResult { Doc, Globals, Log }` is used the same way in Tasks 6 and 8; Task 8 passes `Screen.width`/`height`.
  - `KvGlobals` names Quartz's live placement fields (`DmAnchor`, `DmOffsetX/Y`, `DmScale`, `DmFootOffsetX/Y` relative to the hand, `DmFootScale`, `DmFootPlaced`), and Task 7's Positions editor, `kv-positions` and part B's `kv-placement-drag` write the same ones. The legacy simple-mode `OffsetX/Y` and `FootOffsetX/Y` are not used.
  - `KvMigrate.Decide(int, bool layoutUsable)`/`Backup`/`Run` and `KvProfiles.Saved`/`Loaded`/`Deleted` match between Task 8 and its tests.
  - The `TopazKv` members match Tasks 5 and 7–10; mirrored and shim code call them as `Topaz.TopazKv` (Global Constraints › Naming).
  - The Extras member names are the same in the converter (as `Raw` keys: `topazShadowSize`, `topazRainAccent`, `topazPersistCounts`) and in Task 9; `TopazHandShown`/`TopazFootShown` match Task 7's patch.
- **Review Focus.** Each of the five has a named test, in Tasks 6/7, 8, 7, 4/7 and 1.
- **Proportion.** Eleven tasks. The biggest is Task 5 (the shim). It is bounded by the compiler's missing-type list and one rule for each entry.
