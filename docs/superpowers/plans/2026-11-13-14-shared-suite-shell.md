# Shared suite shell (plan 14) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The suite menu lives once in PrismLib.UI as `SuiteShell`, which a mod drives through a `SuiteAdapter`. The shell covers:
- the window, the sidebar and its three modes, tabs and search;
- page frames and the shared cards;
- the hub;
- the Settings-page conventions, scroll speed and smooth scrolling;
- undo/redo in the title bar.

Quartz's new menu moves onto the shell, and every behaviour its self-tests check today survives. Topaz can plug in later with no shell change.

**Architecture:**
- **The shell owns the frame; the mod owns its pages.**
  - `SuiteShell` builds one window through Facet's `SettingsWindow.Open` (plan 12). It owns:
    - the rail: three ruled groups, icons, the three sidebar modes;
    - the tab row, search and the last-page memory;
    - the layout-editor round trip, Escape, and the look.
  - Pages, labels, icons, search rows and per-mod switches come from a `SuiteAdapter` subclass.
  - Every label is a stable id with an English fallback. `SuiteAdapter.Key(id, english)` turns it into whatever the mod's own Facet host translates.
- **One BCL rule file.** `SuiteModel.cs` holds the rules that can be tested off-game: last page, tab index, sidebar parse and format, compact rail, and the layout-return wait. `tools/PrismLibTest.cs` compiles and runs it.
- **The hub** is `SuiteHub`, a small window written fresh for a mod whose hotkey should land on a hub (Topaz's Alt+T). It holds the adapter's buttons plus Settings and Close. Quartz keeps its classic reposition screen as its hub, per the suite spec's decision 3.
- **Quartz.**
  - `QuartzShell` and `QuartzHost` stay as thin facades with every internal member they have today, so about 250 self-test references compile and mean the same.
  - `QuartzShell` holds the shell as `object` and reaches it only through NoInlining helpers whose signatures name no PrismLib.UI type.
  - `QuartzSuite` is the adapter, and the one Quartz class that derives from a PrismLib.UI type.
  - A new probe, `PrismBridge.ShellAvailable`, and a new gate, `FacetBridge.MenuAvailable()`, decide whether the new menu exists. Without a usable PrismLib.UI the classic menu alone runs.

**Tech Stack:**
- PrismLib.UI: `net48` csproj built by `xbuild` (Mono 6.14.1), written in C# 7.3 style. `mcs` compiles the BCL rule file into the offline test and builds the LayoutProbe dev mod.
- Facet: `netstandard2.1`, built with `dotnet build`.
- Quartz: SDK csproj, C# 12, `dotnet build`, CI stubs.
- The rig: macOS with MelonLoader + UMMBridge.

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read:
- G3 (the menu Topaz adopts, which is this shell);
- "Anti-goals";
- "Constraints": "Licences", "One shared menu" and the NoInlining rule;
- "Calls made after review", part "What is shared and what is mirrored".

Also read:
- the earlier suite spec, `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-07-prism-suite-ui-design.md`: "Decided" item 3 (the hotkey keeps the old flow) and "The new Quartz menu";
- plan 12, `2026-11-13-12-facet-key-viewer-parts.md` in this folder, Tasks 12–14 (`SettingsWindow`, `Nav.InsetChanged`, `Controls.Columns` returning `Columns`, `Host.RelabelSurfaces`). This plan consumes those signatures exactly as written there.

**Paths:**
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (Facet, branch `facet-0.2`; Task 2 only);
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`; Tasks 3–6, docs in 10);
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`; Tasks 7–10);
- **T** = `/Users/preluminance/Coding/PrismMods/Topaz-suite` (branch `suite-ui`; read only, never edited here);
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`;
- **D** = `$G/UserData/Quartz`;
- **B** = `$HOME/Prism-plan14-baseline` (Task 1 creates it; it holds the baseline lists and the older PrismLib.UI build).

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

## Shared files with Plan 13

Plan 13 (`2026-11-13-13-key-viewer-editor.md`: the key viewer editor page, the switcher, the hub's "Layouts" button) **executes before this plan**. It builds its page on today's `QuartzShell` and keeps its own files apart from `QuartzShell.cs`, `Shell*.cs` and `QuartzHost.cs`. Task 1 records Plan 13's commits and its hunk in each file below. Every task here re-reads a shared file at HEAD before editing it: where this plan quotes a line number or a line, HEAD wins, and Plan 13's lines are carried across unchanged.

Plan 13's touch points, and what this plan does at each:

| File | Plan 13's touch | This plan |
|---|---|---|
| `Q/Quartz/UI/FacetUi/QuartzShell.Pages.cs` | `PartlyMoved` drops `"overlay.keyviewer"`; `Moved["overlay.keyviewer"]` builds its page | Task 8 keeps `Moved`, `PartlyMoved`, `LeftClassic*` and `ClassicRows` in this file, untouched; only the rail, tab, sidebar and page-dispatch code leaves |
| `Q/Quartz/UI/FacetUi/FacetBridge.cs` | appends `TickKvEditor`, `OpenKvSwitcher`, `ToggleKvSwitcher` | Task 7 adds `MenuAvailable` and changes the gate of `OpenNewMenu` and `PrebuildNewMenu` only; Plan 13's three wrappers keep their own door (`KvEditorDoor`, after `UiAvailable`) |
| `Q/Quartz/UI/UICore.Visibility.cs` | two calls in `HandleUpdate` after `FacetBridge.TickNewMenu()` | Task 7 changes `NewMenuWanted` (:32) only |
| `Q/Quartz/UI/UICore.Reorganize.cs` | the classic hub's "Layouts" button; `HubSettings` becomes `HubOpen(string pageKey)` | not touched: Quartz keeps this classic screen as its hub |
| `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.cs` | new section calls in `Run()` | not touched; its sections are part of the Task 1 baseline |
| `P/PrismLib.UI/PrismLib.UI.csproj` | `<Compile Include>` lines | Tasks 3–6 append theirs |
| `Q/agents/project.md` | "The new menu" paragraphs; the "Prism" rule at :212 names `KvEditorDoor` | Task 7 extends that rule with the shell's door, keeping Plan 13's sentence |
| `Q/Quartz/Resource/Export/Lang/*.json` | `MENU_KVE_*` keys | none added here |
| `Q/stubs/` | regenerated | regenerated again from HEAD at each Quartz task |

What the Key Viewer page uses from `QuartzShell`, which the facade keeps with the same signatures (Task 8):
- `QuartzShell.FeatureSwitch`, `OpenClassic` and `Go`, and any other member Task 8 Step 1's grep finds;
- the page's own header and `Columns`. It does not use `ShellPage`.

Files this plan never touches:
- `Q/Quartz/UI/FacetUi/OverlayPages/KeyViewer.cs`;
- `KvEditorDoor` and every key viewer editor or switcher file in `Q/Quartz/UI/FacetUi/` or `Q/Quartz/Features/KeyViewer/`;
- `FacetSelfTestChecks.OverlayPages.KeyViewer.cs` and Plan 13's other self-test files;
- PrismLib.UI's editor frame and switcher files (`KeyLayoutEditor<T>`, `KeyLayoutSwitcher<T>` and their parts).

## Global Constraints

- **Repositories and branches.**
  - Task 2 commits in F (`facet-0.2`), plus P's Facet refresh. Tasks 3–6 and Task 10's docs commit in P (`suite-ui`). Tasks 7–10 commit in Q (`facet-preview`).
  - T, Sapphire and CamDisplay are read only.
  - Q's `lib/` copies are gitignored and refreshed without committing. P's `lib/Facet.0.2.dll` is tracked: commit each refresh in P as `chore: refresh Facet 0.2`, naming only that file.
  - **Never push. Never stash, reset or switch branches.** Building an old tree from `git archive` into `$B` is fine; checking one out is not.
- **Commits.**
  - Conventional Commits, split finely, every commit builds (the Quartz stub builds included).
  - **No `Co-Authored-By` trailer and no AI attribution of any kind.**
  - Commit only the task's own files: name them in `git add`, never `-A`.
  - Follow each repo's `agents/commits.md`.
  - No private ruling or ledger ids in code, comments, docs or commit messages. Cite the spec's sections (G3, "Constraints") and R21 by name only.
- **Licences (spec "Constraints").**
  - Facet and PrismLib are MIT. Quartz is GPL-3.0, and its key viewer code is mostly by koren and square3ang.
  - No Quartz key viewer code, strings or Lang text goes into Facet or PrismLib.
  - What moves into PrismLib.UI comes only from `Quartz/UI/FacetUi` (the user's own code, 194/194 commits) and is MIT there. Say so in that commit's body.
  - The shell's English fallbacks are written fresh, never copied from Quartz's Lang files.
  - The LayoutProbe demo uses generic names ("Demo", "Alpha", "Beta"), never key viewer terms.
- **Version and release order.**
  - No version stamp changes and no `release.sh <ver>` anywhere; the user decides versions.
  - Facet 0.2 is unreleased, so a new public member needs no bump (R21 counts from a release).
  - PrismLib ships first. Quartz's release fetches the published PrismLib, so Quartz cannot ship this before a PrismLib release carries the shell. Say so in the final report.
- **PrismLib.UI language level.**
  - Every new file in `P/PrismLib.UI/` and `P/tools/LayoutProbe/`, and all code moved from Quartz, is written in C# 7.3 style:
    - braced namespaces;
    - no file-scoped namespaces, global usings, primary constructors, collection expressions `[..]`, ranges, target-typed `new()`, `??=`, switch expressions, or `is not` / `is {}` patterns;
    - explicit types where the existing files use them.
  - `mcs` compiles `SuiteModel.cs` (offline test) and LayoutProbe, so those must also build with plain `mcs`.
  - Each new PrismLib.UI file gets an explicit `<Compile Include="Toolkit\X.cs" />` line in `PrismLib.UI.csproj`.
- **Name clashes in `PrismLib.UI.Toolkit`.** PrismLib.UI has its own `Surface`, `Window`, `Nav`, `NavItem`, `Tabs`, `Popup`, `History`, `Ui`, `Theme`, `SearchIndex`, `Hit`, `Layer`, `Anim`, `Skin`, `Tex`, `Cursors`, `Words` and `Tokens`.
  - Shell files name Facet's types fully qualified (`Facet.Window`) or through aliases at the top (`using FWindow = Facet.Window;`).
  - Public signatures say `Facet.X`.
  - In Quartz, a file that names a shell type imports it by alias (`using SuiteShell = PrismLib.UI.Toolkit.SuiteShell;`), never with `using PrismLib.UI.Toolkit;`, which would make `Window` and `Nav` ambiguous beside `using Facet;`.
- **PrismLib.UI rules kept.**
  - No reference to `PrismLib.dll`.
  - Colours go through Facet `Paint` roles.
  - Sizes come from `Theme.For(e).Sizes`, read at build time only.
  - Nothing allocates or logs per frame.
  - A shell call into adapter code from `Tick` or Escape (`LayoutEditorShowing`, `KeepEscape`, `ReturnFromLayout`, `OnReturning`) is wrapped. A throw is logged once per member through `adapter.Host.Log`, and the shell carries on: the layout wait ends with the window back, and Escape hides.
  - Store keys keep today's literal values: `menu.page`, `menu.sidebar`, `menu.compact`, and Facet's `window.<WindowId>`. A player's stored geometry, page and sidebar mode read the same after the move.
- **Quartz doors** (spec "Constraints": NoInlining doors; the "What is shared" call).
  - Without the shell, nothing may load a Quartz type that derives from a PrismLib.UI type added by this plan, or that has a field of one. Nothing may JIT a method whose signature names one.
  - `QuartzShell` holds the shell as `object`. Each facade member checks `shell != null` and then calls a `[MethodImpl(MethodImplOptions.NoInlining)]` helper whose parameters and return type are Facet or BCL types.
  - `QuartzSuite` is the only Quartz class whose signatures, base type or fields name a shell type. It is constructed only inside a NoInlining build helper reached after `FacetBridge.MenuAvailable()`.
  - **The KeyViewer flavour references Facet but not PrismLib.UI** (`Quartz.csproj:265`).
    - Every Quartz line that names a PrismLib.UI type sits under `#if !IL2CPP && !QUARTZ_KEYVIEWER`, as Plan 13's `KvEditorDoor` does.
    - Concretely: all of `QuartzSuite.cs`, the bodies of `QuartzShell`'s `…Impl` helpers (with an `#else` returning the empty value), and `PrismBridge.ShellName`.
    - Page builders (`ShellSettings`, `ShellPage`, `QuartzShell.Stub`/`Classic`, `ShellHome`) reach the shell's page helpers only through `QuartzShell` forwarders with Facet-only signatures (Task 9), so they need no `#if`.
  - `FacetUi` may now name PrismLib.UI types under these rules. Task 7 extends the rule in `agents/project.md` (beside Plan 13's `KvEditorDoor` sentence) and the `PrismBridge` class comment.
  - Outside `Quartz/UI/FacetUi/` and `Quartz/Prism/`, Facet is still reached only through `FacetBridge`, and PrismLib only through `PrismBridge`.
- **Text.**
  - The shell's labels are stable ids with English fallbacks, and the hosting mod's Facet host translates them:
    - Quartz maps them onto its existing Lang keys;
    - Topaz will add them to `Loc`;
    - PrismLib's `Words` table gets nothing, because these words are the mods'.
  - This plan adds **no Quartz Lang keys**. If a key is ever needed:
    - en-US and ko-KR are authored together, Korean in -요;
    - the other shipped languages get it where the classic keys exist;
    - duplicates are checked with `grep -o '"[A-Z_0-9]*":' file | sort | uniq -d`.
  - PrismLib's own Korean table uses -니다.
  - The id table (Task 4 defines it; Tasks 5–6 extend it) is the single list of shell words.
- **Self-test parity** ("every behaviour of today's new menu survives").
  - Task 1 records, for each marker and run, the sorted list of `PASS` check names (the text before ` - `), the `DONE` line, and the `[perf]` lines.
  - After Tasks 7, 8, 9 and 10, every run with the menu present must give **the identical sorted list** (`diff` prints nothing), `fail=0`, and the same `pass=` number.
  - New Quartz checks are added only to the menu-absent branch, which has no baseline because this plan redefines it.
  - A present-mode check is never renamed, removed or loosened. One that fails only because of a moved element gets its lookup fixed and is reported.
- **Performance** (spec "Anti-goals").
  - Quartz's new menu first open is ≤ **50 ms** after warm-up on a Quartz-only install (run C, the existing `[perf] new menu first open`).
  - Quartz's closed tick is ≤ **2 µs**.
  - The shell's own probe budgets (Task 4): first open ≤ **50 ms** after `Facet.WarmUp.Done`, and a hidden `Tick` mean ≤ **2 µs** over 10 000 calls.
- **Tests.**
  - Offline: P `./dev.sh` ends with `ALL PASS`. Q `scripts/test.sh` passes, `python3 scripts/check_conventions.py` prints every line `ok:`, and every build has zero warnings.
  - In game: LayoutProbe's autotest ends with `AUTOTEST DONE pass=N fail=0`. Quartz's markers end with `DONE pass=N fail=0`.
  - A red step whose test names a member not added yet fails at build (`build.sh` or `scripts/build.sh` names the missing member). That build failure is the expected FAIL.
- **Quartz conventions:**
  - files ≤ 500 lines;
  - no silent catch (log it, or `Diag.Ignore(e)` after a log line);
  - namespace = folder;
  - `FacetUi` stays `#if !IL2CPP`;
  - IL2CPP configs and the KeyViewer flavour still build.
  - **CI stubs:**
    - build `stubs/Stubs.proj` first, then run `tools/gen-stubs.sh`;
    - commit only the Facet, UIElements, UnityEngine and PrismLib.UI entries, and restore the known 0Harmony drift hunks from HEAD;
    - the `chore: regenerate stubs …` commit goes before the code that needs it.
- **The rig** (every in-game step).
  - One game at a time.
  - **Agents never quit any game.** The probes and self-tests quit the game themselves. A launch with no `DONE` within 5 minutes returns NEEDS_CONTEXT with the pid from `pgrep -x ADanceOfFireAndIce`.
  - `F/tools/rig-guard.sh wait` first: it refuses a locked screen and waits for the player's own game to exit.
  - Press Screen Time's "Ignore Limit"; in a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only.
  - `rig-guard.sh pre`/`post` back up and restore PrismLib's `settings.txt` and every touched settings file by md5, keeping the play stats (key counts, PlayCount, calibration timings).
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door the self-test already uses.
  - `dev.sh` always gets an explicit `REPOS`.
  - Back up Quartz's runtime store before every AutoInstall build.

**The PrismLib probe run** (Tasks 1, 4–6, 10):

```bash
cd F && tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre)
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cd P && tools/LayoutProbe/build.sh
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
touch "$G/UMMMods/LayoutProbe/autotest" && open steam://rungameid/977950
# poll every 10 s, up to 5 min, for `AUTOTEST DONE` in "$G/UMMMods/LayoutProbe/probe.log"; the probe quits the game itself
grep -E '^(PASS|FAIL|INFO|\[perf\]|AUTOTEST)' "$G/UMMMods/LayoutProbe/probe.log"
grep '^PASS ' "$G/UMMMods/LayoutProbe/probe.log" | sort > "$B/probe.pass.now"   # before post, which deletes the folder
cd F && tools/rig-guard.sh post "$GUARD"   # removes UMMMods/LayoutProbe again, since pre found none
```

**The Quartz self-test run** (Tasks 1, 7–10). `M` is one of `facet-selftest`, `prism-selftest` or `facet-level-selftest`, one marker per launch:

```bash
cd F && tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre)
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && DEV=1 tools/update-prismlib.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && scripts/build.sh Debug ML
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
# runs C–F: the move-aside or swap goes here (see "Runs")
if [ "$M" = facet-level-selftest ]; then mkdir -p "$B/save" && cp -p "$G/User/data.sav" "$G/User/data.sav.old" "$B/save/"; fi
rm -f "$D/$M.log"; touch "$D/$M"; open steam://rungameid/977950
# poll every 10 s, up to 5 min, for DONE in "$D/$M.log"; the self-test quits the game itself
grep -E '^(MODE|FAIL|INFO|DONE)' "$D/$M.log"; rm -f "$D/$M"
grep '^PASS ' "$D/$M.log" | sed 's/ - .*//' | sort > "$B/<run>-$M.pass.now"
# once `pgrep -x ADanceOfFireAndIce` finds nothing (the game saves on quit):
if [ "$M" = facet-level-selftest ]; then cp -p "$B/save/data.sav" "$B/save/data.sav.old" "$G/User/" \
  && cmp "$B/save/data.sav" "$G/User/data.sav" && cmp "$B/save/data.sav.old" "$G/User/data.sav.old"; fi
# runs C–F: put everything back here, then compare md5s
cd F && tools/rig-guard.sh post "$GUARD"
```

The level self-test moves the game's own save (`User/data.sav`, `data.sav.old`), which `rig-guard` does not back up; the two `if` lines put it back.

**Runs:**
- **A:** the rig as it is: Quartz beside Topaz, Sapphire and CamDisplay.
- **C:** Quartz alone. Record `md5 -r` of every file first, then move into `$B/aside-<run>/` whatever of these exists:
  - `$G/Mods/CamDisplay.dll`, `$G/Mods/PrismLib/`;
  - `$G/UMMMods/{Topaz,Sapphire,LayoutProbe,Facet,PrismLib}`;
  - `$G/UserLibs/PrismLib.UI.dll`, `$G/UserLibs/Facet.0.1.dll`, `$G/UserLibs/Facet.0.2.dll`.
  
  Leave `$G/UMMMods/unused/` alone. After the run, remove the `Mods/PrismLib/` the bundle created, move everything back, and compare md5s: every line identical.
- **D:** run C, plus `$D/Runtime/versions/<current>/Facet.0.2.dll` moved aside. `<current>` is the version `$D/Runtime/state.json` names.
- **E:** run C, plus `$D/Runtime/versions/<current>/PrismLib.UI.dll` moved aside. Facet stays.
- **F:** run C, plus that `PrismLib.UI.dll` moved aside and `$B/old-ui/PrismLib.UI.dll` copied in its place. This is the older copy without the shell.

  If Quartz's loader refuses or replaces a swapped store file (its log says so), return NEEDS_CONTEXT instead of working around it.
- **Order for C–F.** `./dev.sh` and `scripts/build.sh` copy PrismLib.UI and Facet again, so:
  1. `./dev.sh` and the Quartz build, as in the block;
  2. record the md5s, then move aside (C–F) and swap (F);
  3. launch at once;
  4. once the game has exited, put every file back and compare md5s;
  5. `rig-guard post`.

## Review Focus

1. **An older PrismLib.UI loads first.** Topaz or Sapphire ships a copy built before this plan, so `UiAvailable` is true but `SuiteShell` does not exist. Expected:
   - Quartz loads and the hotkey opens the classic menu;
   - the new-menu switch row on the classic Settings page and the preview button are absent;
   - `OpenNewMenu` shows nothing;
   - exactly one "PrismLib.UI has no suite shell" line is logged, and no "Facet unavailable" line;
   - nothing throws per frame, and the classic Effect Remover page builds.

   Pinned in Task 7 (run F's absent checks, and Step 4's check-bridge with `$B/old-ui/PrismLib.UI.dll` beside Quartz).
2. **A Quartz addon registers or removes a category after the menu was built.** Expected:
   - the next open shows it in the right ruled group;
   - the open page stays open;
   - the same `Nav` instance is kept, so self-tests holding `QuartzShell.Nav` read live state;
   - search finds the new pages.

   Pinned in Task 4 (`shell: a category added after the build`).
3. **A player's stored menu state from before the move.** The window opens at the stored rect, on the stored page, in the stored sidebar mode, and the compact rail stays compact. A shell built ahead and never shown writes no rect. Pinned in Task 4 (`shell: stored state from an earlier build`).
4. **Closing while something else is in flight:**
   - Escape while a key capture owns the keyboard keeps the window;
   - Escape during Edit layout's wait does nothing to it;
   - disposing a shown window (Quartz's Shutdown, master off) raises no `Hidden`, so no classic menu or hub reopens behind a dying mod;
   - a throwing adapter member in the layout wait still brings the window back.

   Pinned in Task 4 (`shell: Escape keeps the window during a capture`, the Escape step of `shell: Edit layout steps aside and comes back`, `shell: Dispose raises no Hidden`, `shell: a throwing adapter in the wait`) and in Task 6 for the hub.
5. **The language changes while the menu is open.** The search placeholder, rail labels, tab titles and classic card relabel in the host's language. The shell's surface is made by `SettingsWindow`, not `QuartzHost.NewSurface`, so it is not in QuartzHost's own list. Pinned in Task 4 (`shell: relabels with the host`) and Task 8 (`QuartzHost.OnLanguageChanged` calls `Host.RelabelSurfaces()`, kept green by the existing language checks in the parity run).

---

## File structure

```
F/Facet/SettingsWindow.cs                         modified  SettingsWindowOptions.RailWidth                 Task 2
F/Facet.Mod/AutoTest.Api.cs  F/README.md          modified                                                  Task 2
P/lib/Facet.0.2.dll                               modified  tracked: the refresh is committed               Task 2
P/PrismLib.UI/Toolkit/SuiteModel.cs               new       BCL rules: last page, tab, sidebar, layout wait Task 3
P/PrismLib.UI/Toolkit/SuiteAdapter.cs             new       SuitePage, SuiteCategory, SuiteAdapter,
                                                            SuiteHubButton                                  Tasks 4–6
P/PrismLib.UI/Toolkit/SuiteShell.cs               new       lifecycle, look, Escape, layout round trip      Task 4
P/PrismLib.UI/Toolkit/SuiteShell.Rail.cs          new       groups, categories, tabs, Go, sidebar modes     Task 4
P/PrismLib.UI/Toolkit/SuiteShell.Pages.cs         new       page frame, classic card, Settings rows, master Task 5
P/PrismLib.UI/Toolkit/SuiteHub.cs                 new       the hub window                                  Task 6
P/PrismLib.UI/PrismLib.UI.csproj  P/dev.sh  P/release.sh  P/tools/PrismLibTest.cs   modified                Tasks 3–6
P/tools/LayoutProbe/DemoSuite.cs                  new       a generic demo adapter
P/tools/LayoutProbe/AutoTest.Shell.cs             new       shell, page and hub sections                    Tasks 4–6
P/tools/LayoutProbe/build.sh  AutoTest.cs  P/CLAUDE.md    modified                                          Tasks 4–6
Q/Quartz/Prism/PrismBridge.cs                     modified  ShellAvailable probe, debug field               Task 7
Q/Quartz/UI/FacetUi/FacetBridge.cs                modified  MenuAvailable gate                              Task 7
Q/Quartz/UI/UICore.Visibility.cs  Q/Quartz/UI/Factory/Page/PageSettings.Sections.cs
Q/Quartz/IO/ProfileManager.cs                     modified  the gate's four call sites                      Task 7
Q/Quartz/UI/FacetUi/FacetSelfTest.cs              modified  menu-absent mode by reason                      Task 7
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.Suite.cs  FacetSelfTestChecks.Pages.cs   modified (dead branches) Task 7
Q/Quartz/UI/FacetUi/QuartzSuite.cs                new       the adapter                                     Task 8
Q/Quartz/UI/FacetUi/QuartzShell.cs  QuartzShell.Pages.cs  QuartzHost.cs   modified (facade)                 Task 8
Q/Quartz/UI/FacetUi/ShellModel.cs  Q/Quartz.Tests/UI/ShellModelTests.cs  Q/Quartz.Tests/Program.cs   modified Task 8
Q/Quartz/UI/FacetUi/ShellSettings.cs  ShellPage.cs   modified (shell conventions)                           Task 9
Q/agents/project.md  Q/stubs/                     modified                                                  Tasks 7–10
```

**API index (what later plans, Topaz's included, build on):**

| Area | API | Task |
|---|---|---|
| Facet | `SettingsWindowOptions.RailWidth` | 2 |
| Rules | `SuiteModel.LastPage`, `TabIndex`, `ParseSidebar`, `FormatSidebar`, `Compact`, `StepLayout`, `LayoutWaitFrames`; `LayoutReturn` | 3 |
| Shell | `SuiteAdapter`, `SuiteCategory`, `SuitePage`, `SuiteShell` (`Prebuild`, `Open`, `Hide`, `Go`, `Changed`, `ApplyLook`, `ApplySidebar`, `SidebarMode`, `EditLayout`, `Tick`, `Dispose`, `Hidden`, `Surface`, `Window`, `Nav`, `TabRow`, `CurrentPage`, `FreshGeometry`, `Visible`, `WaitingForLayout`, the store-key constants) | 4 |
| Pages | `SuiteShell.Header`, `FeatureFrame`, `ClassicCard`, `LayoutRow`, `SettingsCard`, `SidebarRow`, `SmoothRow`, `PrismLinkRow`, `ScrollSpeedRow`, `ClassicMenuRow`; `SuiteAdapter.Master`/`MasterLabel` | 5 |
| Hub | `SuiteHub`, `SuiteHubButton`, `SuiteAdapter.HubButtons`/`HotkeyText` | 6 |
| Quartz (internal) | `PrismBridge.ShellAvailable`, `FacetBridge.MenuAvailable()`, `QuartzSuite` | 7, 8 |

---

### Task 1: Baselines before any change

**Files:**
- No repository file. It writes `$B/` only.

**Interfaces:**
- Produces:
  - `$B/heads.txt`: the HEAD of F, P, Q and T;
  - `$B/plan13-touch.txt`: Plan 13's commits and its hunks in each shared file;
  - `$B/old-ui/PrismLib.UI.dll` with its md5;
  - `$B/probe.pass` and the `AUTOTEST DONE` line;
  - `$B/A-facet-selftest.pass`, `$B/A-prism-selftest.pass`, `$B/A-facet-level-selftest.pass`, `$B/C-facet-selftest.pass`;
  - `$B/done.txt` with every `DONE` line and every `[perf]` line.

- [ ] **Step 1: Record where everything stands.**
  - `mkdir -p "$B/old-ui"`.
  - `for r in F P Q T; do echo "$r $(git -C <path> rev-parse HEAD)"; done > "$B/heads.txt"`.
  - `git -C Q log --oneline -40` and `git -C P log --oneline -40`: find Plan 13's commits. Their messages cite the key viewer editor, the switcher or the Layouts button.
  - For each file in "Shared files with Plan 13", run `git -C <repo> log -p <first Plan 13 commit>^..HEAD -- <file> >> "$B/plan13-touch.txt"`.
  - If Plan 13 has not landed (no such commits), return NEEDS_CONTEXT: this plan executes after it.
- [ ] **Step 2: Keep the older PrismLib.UI.**
  - `cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Expected: `ALL PASS`.
  - `cp PrismLib.UI/bin/Release/PrismLib.UI.dll "$B/old-ui/" && md5 -r "$B/old-ui/PrismLib.UI.dll" > "$B/old-ui/md5.txt"`.
  - `grep -c SuiteShell "$B/old-ui/PrismLib.UI.dll"` prints `0`: this is the copy without the shell.
- [ ] **Step 3: Probe baseline.**
  - Run the PrismLib probe run. Expected: `AUTOTEST DONE pass=N fail=0`.
  - `mv "$B/probe.pass.now" "$B/probe.pass"`.
- [ ] **Step 4: Quartz baselines.**
  - `cd Q && scripts/test.sh`. Note the count.
  - Run A with each of the three markers, then run C with `facet-selftest`. Save each list as `$B/<run>-<marker>.pass`, not `.pass.now`.
  - Append every `MODE`, `DONE` and `[perf]` line to `$B/done.txt`.
  - Expected: `fail=0` everywhere. A baseline FAIL is not this plan's to fix: return NEEDS_CONTEXT with the line.
- [ ] **Step 5: No commit.** Report the counts.

### Task 2: A settings window's rail width (Facet)

**Files:**
- Modify: `F/Facet/SettingsWindow.cs`, `F/Facet.Mod/AutoTest.Api.cs` (the `SettingsWindow` checks in `SectionRegions`), `F/README.md`.

**Interfaces:**
- Consumes: plan 12's `SettingsWindow.Open(Host, string, string, IList<NavItem>, Action<SettingsWindowOptions>)`, `Nav.Inset`, `Nav(VisualElement, IEnumerable<NavItem>, float railWidth = 200f)`.
- Produces:

```csharp
public float SettingsWindowOptions.RailWidth { get; set; } = 200f;   // the open rail's width, passed to the Nav it builds
```

- **Why here:** Quartz's rail is 160 px, and plan 12's options have no rail width. A 200 px rail would move every page's width and the 760 px column-stacking point under Quartz's self-tests.
- [ ] **Step 1: Write the checks** in `SectionRegions`, beside plan 12's `SettingsWindow` checks:
  - `SettingsWindow.Open(…, o => o.RailWidth = 160f)`, rail open and not compact: `Nav.Inset == 167f` and the rail's resolved width is 160 ±1.
  - With no `RailWidth`: `Nav.Inset == 207f`.
- [ ] **Step 2: Run** plan 12's in-game run block, verbatim (`tools/ingame.sh` refuses to launch while any rig copy of Facet is stale), in the foreground with a 400000 ms timeout:

```bash
cd F && ./test.sh && ./build.sh
cd P && FACET_ROOT=F FORCE=1 tools/update-facet.sh && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && scripts/build.sh Debug ML
cd F && tools/ingame.sh
```

  Expected: FAIL at build (`RailWidth` is not a member).
- [ ] **Step 3: Implement.** `SettingsWindow.Open` passes `options.RailWidth` to `new Nav(…)`. Run the Step 2 block again. Expected: `fail=0`, every `[perf]` line within plan 12's budgets.
- [ ] **Step 4: Document and commit.**
  - README "`SettingsWindow`": add the option.
  - Commit in F: `feat: let a settings window set its rail width`.
  - Refresh P and commit there: `cd P && FACET_ROOT=F tools/update-facet.sh && git -C P add lib/Facet.0.2.dll && git -C P commit -m "chore: refresh Facet 0.2"`.
  - Refresh Q (gitignored, not committed): `cd Q && FACET_ROOT=F tools/update-facet.sh`.

### Task 3: The shell's BCL rules (PrismLib)

**Files:**
- Create: `P/PrismLib.UI/Toolkit/SuiteModel.cs`.
- Modify:
  - `P/PrismLib.UI/PrismLib.UI.csproj` (Compile line);
  - `P/tools/PrismLibTest.cs` (a `suite shell` block);
  - `P/dev.sh:48` and `P/release.sh:50`: append `PrismLib.UI/Toolkit/SuiteModel.cs` to the `mcs` line.

**Interfaces:**
- Produces (BCL only: `System`, `System.Collections.Generic`):

```csharp
namespace PrismLib.UI.Toolkit {
    public enum LayoutReturn { Wait, Back, BackLate }
    public static class SuiteModel {
        public const int LayoutWaitFrames = 120;
        // The stored page when it is set and exists, else home.
        public static string LastPage(string stored, Func<string, bool> exists, string home);
        // The tab for the open page: by page key, then by owning feature (a stub finds its feature's tab), else -1 (Facet keeps its own).
        public static int TabIndex(IList<KeyValuePair<string, string>> pages, string currentKey, string currentFeature);
        // Sidebar modes: 0 can be folded (default), 1 always shown, 2 icons only.
        public static int ParseSidebar(string stored);        // "1" -> 1, "2" -> 2, anything else -> 0
        public static string FormatSidebar(int mode);         // 1 -> "1", 2 -> "2", else null (the key is removed)
        public static bool Compact(int mode, string storedCompact);   // mode 2, or mode 0 with "1" stored
        // One frame of Edit layout's wait. frames and seen start at 0 and false.
        public static LayoutReturn StepLayout(ref int frames, ref bool seen, bool showing);
    }
}
```

- **`StepLayout`** (the user's own Quartz rule, kept exactly):
  - `showing` sets `seen` and returns `Wait`.
  - Not showing after `seen`: `Back`.
  - Never seen: `Wait` while `++frames < LayoutWaitFrames`, then `BackLate`. That is the 120th call, which also logs once.
- [ ] **Step 0: Confirm the compiler.** `cd P && xbuild /p:Configuration=Release /v:detailed PrismLib.UI/PrismLib.UI.csproj | grep -m1 -E 'csc|mcs'`. Note what it runs. Write C# 7.3 style regardless, because `mcs` compiles this file.
- [ ] **Step 1: Write the failing tests** in `tools/PrismLibTest.cs`, under `Console.WriteLine("suite shell")`:

```csharp
Func<string, bool> has = k => k == "things.beta";
Check(SuiteModel.LastPage("things.beta", has, "start.home") == "things.beta", "a known page reopens");
Check(SuiteModel.LastPage("gone.page", has, "start.home") == "start.home" && SuiteModel.LastPage(null, has, "start.home") == "start.home"
      && SuiteModel.LastPage("", has, "start.home") == "start.home", "gone, unset or empty: home");
var tabs = new List<KeyValuePair<string, string>> { Kv("things.alpha", "alpha"), Kv("things.off", "beta") };
Check(SuiteModel.TabIndex(tabs, "things.beta", "beta") == 1, "a stub takes its feature's tab");
Check(SuiteModel.TabIndex(tabs, "things.alpha", null) == 0 && SuiteModel.TabIndex(tabs, "x", null) == -1, "by key, else Facet's memory");
Check(SuiteModel.TabIndex(tabs, "things.off", "alpha") == 1, "a key match beats an earlier feature match");
var shared = new List<KeyValuePair<string, string>> { Kv("a.one", "kv"), Kv("a.two", "kv") };
Check(SuiteModel.TabIndex(shared, "x", "kv") == 0, "pages sharing a feature: the first");
Check(SuiteModel.ParseSidebar("1") == 1 && SuiteModel.ParseSidebar("2") == 2 && SuiteModel.ParseSidebar(null) == 0
      && SuiteModel.ParseSidebar("0") == 0 && SuiteModel.ParseSidebar("x") == 0, "sidebar modes parse, anything else is 0");
Check(SuiteModel.FormatSidebar(0) == null && SuiteModel.FormatSidebar(1) == "1" && SuiteModel.FormatSidebar(2) == "2"
      && SuiteModel.FormatSidebar(7) == null, "mode 0 and junk remove the key");
Check(SuiteModel.Compact(2, null) && SuiteModel.Compact(0, "1") && !SuiteModel.Compact(0, null) && !SuiteModel.Compact(1, "1"),
      "icons only always, foldable when stored, never when always shown");
int f = 0; bool seen = false;
Check(SuiteModel.StepLayout(ref f, ref seen, true) == LayoutReturn.Wait && seen, "the editor showing: wait");
Check(SuiteModel.StepLayout(ref f, ref seen, false) == LayoutReturn.Back, "and gone: back");
f = 0; seen = false; int waits = 0; LayoutReturn r;
while ((r = SuiteModel.StepLayout(ref f, ref seen, false)) == LayoutReturn.Wait) waits++;
Check(waits == 119 && r == LayoutReturn.BackLate, "never shown: back late on the 120th frame");
```

  `Kv` is a local helper (`new KeyValuePair<string, string>(k, v)`).
- [ ] **Step 2: Run** `./dev.sh` with the REPOS above. Expected: FAIL at the `mcs` line (`SuiteModel` does not exist).
- [ ] **Step 3: Implement** `SuiteModel.cs`, add its Compile line, and append `PrismLib.UI/Toolkit/SuiteModel.cs` to the `mcs` lines at `dev.sh:48` and `release.sh:50`.
- [ ] **Step 4: Run.** Expected: `ALL PASS`.
- [ ] **Step 5: Commit** in P: `feat: add the suite shell's page, tab, sidebar and layout-return rules`. The body says the rules come from Quartz's new-menu code, the user's own.

### Task 4: The adapter and the shell's window (PrismLib)

**Files:**
- Create:
  - `P/PrismLib.UI/Toolkit/SuiteAdapter.cs`, `SuiteShell.cs`, `SuiteShell.Rail.cs`;
  - `P/tools/LayoutProbe/DemoSuite.cs`, `P/tools/LayoutProbe/AutoTest.Shell.cs`.
- Modify:
  - `P/PrismLib.UI/PrismLib.UI.csproj`;
  - `P/tools/LayoutProbe/build.sh` (add `DemoSuite.cs AutoTest.Shell.cs` to the `mcs` line);
  - `P/tools/LayoutProbe/AutoTest.cs`: call `yield return SuiteShellChecks();` right after the last suite section, `yield return GradientSync();` (`:400` today), where no layout editor is open. Not after `SuiteChrome()` (`:96`), which runs inside the editor's session.
  - `P/CLAUDE.md` (a new section "The suite shell").

**Interfaces:**
- Consumes:
  - Task 3: `SuiteModel.*`.
  - Task 2: `SettingsWindowOptions.RailWidth`.
  - Plan 12:
    - `SettingsWindow.Open(Host, string id, string title, IList<NavItem> pages, Action<SettingsWindowOptions>)` with `Surface`, `Window`, `Nav`, `Tick()` and `Dispose()`;
    - `SettingsWindowOptions.Search` (set `false`: the shell shows search itself, for its placeholder);
    - `Window.HasStoredGeometry`, `Nav.Inset`, `event Nav.CompactChanged`;
    - `Host.RelabelSurfaces()`.
  - Facet today: `Window.ShowSearch(string, Action<string>)`, `Nav.Filter`, `Nav.Go(NavItem)`, `Nav.Rebuild()`, `Nav.AddSearchSource`, `Nav.Compact`/`CompactButton`/`Collapsible`, `NavItem.Heading`, `Tabs.Pages(parent, IList<NavItem>, int)`, `Surface.Hidden`/`EscapeHandler`/`BlocksGameInput`/`Visible`, `Host.Read`/`Write`/`Log`/`Translate`.
- Produces:

```csharp
namespace PrismLib.UI.Toolkit {
    public sealed class SuitePage {
        public string Key { get; set; }                                  // stable page key, also the PageStore value
        public string Label { get; set; }                                // what the adapter's host translates
        public string Feature { get; set; }                              // owning feature id, or null
        public Func<bool> Visible { get; set; }                          // null: always
        public Action<Facet.SearchIndex.Hit> OnHit { get; set; }         // a search hit that lands on this tab
    }
    public sealed class SuiteCategory {
        public string Key { get; set; }
        public string Label { get; set; }
        public Background Icon { get; set; }                             // default: none (as NavItem.Icon)
        public int Group { get; set; }                                   // 0, 1 or 2 is a rail group; anything else: off the rail, and Go ignores its pages
        public bool Tabs { get; set; }                                   // its pages are a tab row; false: its first page is the category
        public Func<bool> Visible { get; set; }
        public Func<IList<SuitePage>> Pages { get; set; }                // asked on each build, never cached across one
        public Action<Facet.SearchIndex.Hit> OnHit { get; set; }
    }
    public abstract class SuiteAdapter {
        public abstract Facet.Host Host { get; }
        public abstract string WindowId { get; }                         // geometry key "window." + WindowId
        public abstract string Title { get; }
        public abstract string HomePage { get; }
        public abstract IList<SuiteCategory> Categories();               // asked at build and on every Open
        public abstract void BuildPage(VisualElement panel, SuitePage page);
        public virtual Background? Logo { get { return null; } }          // the 18x18 "menu-logo" leading the title bar
        public virtual float RailWidth { get { return 160f; } }
        public virtual int Revision { get { return 0; } }                // grows when the mod's pages change; the shell adds its own Changed count
        public virtual IEnumerable<Facet.SearchIndex.Entry> SearchRows() { yield break; }
        public virtual string Key(string id, string english) { return english; }
        public virtual float Scale { get { return 1f; } }
        public virtual float Opacity { get { return 1f; } }
        public virtual bool BlockInput { get { return true; } }
        public virtual bool KeepEscape { get { return false; } }        // a key capture owns the keyboard: Escape keeps the window
        public virtual bool CanEditLayout { get { return false; } }
        public virtual void OnLeaving() { }                               // before the window hides for Edit layout
        public virtual void OpenLayoutEditor() { }                        // after it hides
        public virtual bool LayoutEditorShowing { get { return false; } }
        public virtual bool ReturnFromLayout { get { return true; } }   // read when the session ends
        public virtual void OnReturning() { }                             // just before the shell reopens after the layout wait
    }
    public sealed partial class SuiteShell : IDisposable {
        public const string PageStore = "menu.page", SidebarStore = "menu.sidebar", CompactStore = "menu.compact";
        public SuiteShell(SuiteAdapter adapter);                          // builds nothing
        public SuiteAdapter Adapter { get; }
        public Facet.Surface Surface { get; }  public Facet.Window Window { get; }  public Facet.Nav Nav { get; }
        public Facet.Tabs TabRow { get; }                                 // the open category's tab row, or null
        public string CurrentPage { get; }
        public bool FreshGeometry { get; }                                // no stored rect when built
        public bool Visible { get; }
        public bool WaitingForLayout { get; }
        public int SidebarMode { get; set; }                              // stored, applied at once
        public event Action Hidden;                                       // every hide but Dispose's
        public void Prebuild();  public void Open(string pageKey = null);  public bool Hide();
        public void Go(string pageKey);  public void Changed();  public void ApplyLook();  public void ApplySidebar();
        public void EditLayout();  public void Tick();  public void Dispose();
    }
}
```

- **Shell ids** (this task's part of the table; `Key(id, english)` is called with these):

| id | English fallback | Quartz key (Task 8) |
|---|---|---|
| `suite.search` | Search | `SEARCH` |

- **Behaviour.** Port `Prebuild`, `BuildNav`, `CategoryItem`, `BuildCategory`, `BuildPage`, `Go`, `Open`, `Hide`, `Changed`, `ApplyLook`, `SidebarMode`/`ApplySidebar`, `EditLayout`, `BackFromLayout`, `Tick` and `Shutdown` (as `Dispose`) from Q's `QuartzShell.cs` and `QuartzShell.Pages.cs` at HEAD, keeping each rule, with Quartz's calls replaced:

| Quartz today | The shell |
|---|---|
| `QuartzHost.Host` | `adapter.Host` |
| `NavRegistry.AllCategories`, `PagesIn`, `ByKey` | `Categories()`, each category's `Pages()`, a live search of both |
| `ShellModel.RailGroup`, `ShowsSubmenu`, `Label`, `CategoryIcon`, the category's `OnHit` | the category's `Group` (0–2 on the rail), `Tabs`, `Label`, `Icon`, `OnHit` |
| `FeaturePages.FeatureOf(pg)`, `pg.Visible`, `ClassicHit(pg)` | the page's `Feature`, `Visible`, `OnHit` |
| `NavRegistry.Version`; `ClassicRows`; the `Moved`/`Stub`/`Classic` dispatch | `adapter.Revision`; `adapter.SearchRows`; `adapter.BuildPage` |
| `ShellModel.LastPage`, `TabIndex`; the sidebar parse and compact rule | `SuiteModel.LastPage`, `TabIndex`; `ParseSidebar`, `FormatSidebar`, `Compact` |
| `MainCore.Conf` scale, opacity, block input; `Keybind.Capturing` | `adapter.Scale`, `Opacity`, `BlockInput`; `KeepEscape` |
| `UICore.IsArranging \|\| LayoutEditorProbe.Shown()`; `!UICore.IsOpen` | `adapter.LayoutEditorShowing`; `ReturnFromLayout` |
| `ReturnTo = None`; `PrismBridge.OpenLayoutEditor()` | `adapter.OnLeaving()`; `adapter.OpenLayoutEditor()` |
| the `MenuHandOff` lines, `Hidden`'s body, the font hooks | none: they stay in Quartz's facade (Task 8) |

  What changes:
  - **The window.** `Prebuild` calls `SettingsWindow.Open(Host, WindowId, Title, groups, o => { o.Search = false; o.RailWidth = adapter.RailWidth; })` in place of the surface, `Window`, `Nav` and inset, and hides the surface in the same frame.
    - `FreshGeometry = !Window.HasStoredGeometry`. When fresh, `host.Write("window." + WindowId, null)`, so a window built ahead stores nothing.
    - The `menu-logo` element goes in only when `Logo` has a value.
    - Search is `Window.ShowSearch(Key("suite.search", "Search"), q => Nav.Filter(q))` plus `Nav.AddSearchSource(adapter.SearchRows)`. `Nav.CompactChanged +=` replaces `OnCompactChanged`.
    - `Surface.Hidden` raises `Hidden`. `Surface.EscapeHandler` hides unless `KeepEscape`, and returns true.
  - **One `Nav` for the shell's life.** The rail is three `NavItem.Heading(null, …)` groups, built once. A category's item has `Revision = () => adapter.Revision + changes`. When `Open` finds the joined category keys changed, it keeps `CurrentPage`, refills the three groups' `Children`, increments `changes` (every item's `Revision` moves, so the search index rebuilds), calls `Nav.Rebuild()`, then `Go(kept)`.
  - **`Go`** does nothing for an unknown key or a page whose category is off the rail.
  - **`EditLayout`:** `adapter.OnLeaving()`, start the wait (`WaitingForLayout = true`), `Hide()`, then `adapter.OpenLayoutEditor()`. The wait is on before `Hidden` fires, so a hub can tell this hide apart (Task 6).
  - **`Tick`:**
    - While waiting, it steps `SuiteModel.StepLayout` with `LayoutEditorShowing`. `BackLate` logs `[Menu] the layout editor did not appear within 120 frames of Edit layout: the window comes back` once through `host.Log`.
    - On `Back` or `BackLate`, if `ReturnFromLayout`, it calls `adapter.OnReturning()` and then `Open()`. Quartz's own return ran its facade `Open`, whose `MenuHandOff` line `OnReturning` now carries (Task 8).
    - While visible it calls `SettingsWindow.Tick()`.
    - Plan 12's `SettingsWindow` centres only a window shown at its `Open`, and the shell hides it in that frame. So on the first visible tick with a laid-out panel and `FreshGeometry`, the shell sets `Window.Rect` to 80% of the panel, centred.
  - **`Dispose`** unhooks `Surface.Hidden` first, so it raises no `Hidden`. Then it disposes the window, nulls `Surface`, `Window`, `Nav`, `TabRow` and `CurrentPage`, and ends any wait.
- [ ] **Step 1: Write `DemoSuite`** (namespace `LayoutProbe`, generic words only):
  - **Constructor:** `DemoSuite(string hostName = "LayoutProbeSuite", Dictionary<string, string> store = null)`.
  - **Host:** `Facet.Host.Create(hostName, …)` over the in-memory `Dictionary<string, string> Store` (the one passed, else a new one), so no file is written.
    - `Translate`: `"ko"` maps `Search`→`찾기`, `Alpha`→`알파`; everything else is unchanged.
    - `Language`: a field `Lang`.
    - `Log`: appends to `List<string> Logged`.
  - **Window:** `WindowId` returns a field `Id` (default `"probe.menu"`), `Title = "DEMO"`, `HomePage = "start.home"`, `Logo` from a 16×16 `Texture2D`.
  - **Categories** (the label first, then each page's key and label):
    - Start: group 0, one page `start.home` "Home".
    - Things: group 1, `Tabs`, pages `things.alpha` "Alpha" (feature `alpha`), `things.beta` "Beta" (feature `beta`), `things.off` "Off" (feature `beta`).
    - Options: group 2, page `options.main` "Main".
    - Aside: group -1, page `aside.page` "Aside".
    - More: group 1, page `more.page` "More". Present only while `Extra` is true.
  - **`BuildPage`:** adds a Label with the page key, and records `Built.Add(key)`.
  - **Test fields:** `Capturing` drives `KeepEscape`. `Showing` and `ReturnOk` drive `LayoutEditorShowing` and `ReturnFromLayout`. `ThrowShowing` makes `LayoutEditorShowing` throw. `CanEditLayout` is true. `Calls` is a `List<string>`: `OnLeaving`, `OpenLayoutEditor` and `OnReturning` append `"leaving"`, `"open-editor"` and `"returning"`.
  - **`SearchRows`:** one entry, `Label = "Gizmo"`, whose `Open` records `"gizmo"`.
- [ ] **Step 2: Write `SuiteShellChecks`** in `AutoTest.Shell.cs`. Each check prefixed `shell:`:
  - **`a shell built ahead and not shown stores no window rect`:** after `Prebuild()`, `!Visible` and `Store` has no `window.probe.menu`.
  - **`opens at 80% of the panel, centred`:** after `Open()`, within 10 frames, the rect is within ±2 of (0.1, 0.1, 0.8, 0.8) of the panel, and `FreshGeometry`.
  - **`the title bar leads with the logo`:** `TitleBarLeft[0].name == "menu-logo"` with a background image.
  - **`three ruled groups at the adapter's rail width`:**
    - the rail lists Start | Things | Options, with exactly two `rule` elements;
    - Aside and More are absent;
    - `Nav.Inset == RailWidth + 7`.
  - **`the title bar keeps undo and redo`:** `TitleBarRight` holds the `↶` and `↷` glyphs.
  - **`Go opens a page on its tab`:**
    - `Go("things.beta")` gives `CurrentPage == "things.beta"`, `TabRow.Selected == 1` and `Store["menu.page"] == "things.beta"`;
    - `Go("things.off")` gives `TabRow.Selected == 2`;
    - `Go("start.home")` gives `TabRow == null`.
    
    The feature fallback of `TabIndex` is pinned offline in Task 3.
  - **`an off-rail page key does nothing`:** `Go("aside.page")` leaves `CurrentPage` unchanged.
  - **`search shows the adapter's word and finds rows`:**
    - the search placeholder (`typeof(ITextEdition).GetProperty("placeholder")` on `Window.Search.textEdition`) equals `Host.Translate("Search")`;
    - `Window.Search.value = "Gizmo"` shows a result labelled Gizmo;
    - clearing it returns to the page.
  - **`relabels with the host`:** `Lang = "ko"; Host.RelabelSurfaces();` gives a placeholder of `찾기` and an Alpha tab of `알파`. Restore `Lang`.
  - **`sidebar modes apply and store`:**
    - `SidebarMode = 1` gives no compact button, not compact, and `Store["menu.sidebar"] == "1"`;
    - `= 2` gives compact and `"2"`;
    - `= 0` removes the key and shows the button;
    - folding the rail with the button stores `menu.compact = "1"`.
  - **`a category added after the build`:** `Extra = true; Open();` gives:
    - More in group 1;
    - `CurrentPage` unchanged;
    - `ReferenceEquals(Nav, navBefore)`;
    - a search for `More` finds the More page.
    
    Then `Extra = false; Open();` removes it.
  - **`stored state from an earlier build`:**
    - Move the window to (100, 80, 900, 600), set `SidebarMode = 2` and go to `things.alpha`.
    - `Dispose()`. `Store` holds `window.probe.menu`.
    - Build `new SuiteShell(demo2)`, where `demo2 = new DemoSuite("LayoutProbeSuite2", demo.Store)`, and `Open()`. Facet's `Window` caches geometry in memory by host name and id, so only a second host name makes the rect come from `Store`.
    - Expected: the rect is within ±1, `!FreshGeometry`, `CurrentPage == "things.alpha"`, and `Nav.Compact`.
    - Then `SidebarMode = 0`, fold the rail with the compact button, `Dispose()`, `new SuiteShell(demo2)`, `Open()`. Expected: `Nav.Compact`, and the compact button shown.
    - A stored `menu.page` of `gone.page` opens `start.home`.
  - **`Escape keeps the window during a capture`:** with `Capturing = true`, `Facet.Input.HandleEscape()` leaves it visible. One frame later (Escape acts once per frame), with false, it hides and `Hidden` fired once.
  - **`Dispose raises no Hidden`:** `Dispose()` while visible leaves the `Hidden` count unchanged.
  - **`Edit layout steps aside and comes back`:**
    - `EditLayout()` gives `Calls == ["leaving", "open-editor"]` and `!Visible`;
    - one frame later, `Facet.Input.HandleEscape()` leaves `WaitingForLayout` true and the window hidden;
    - `Showing = true` for 3 `Tick()`s, then false: visible on the next tick, and `Calls == ["leaving", "open-editor", "returning"]`;
    - again with `ReturnOk = false`: it stays hidden, `!WaitingForLayout`, and no second `"returning"`.
  - **`never shown: back on the 120th tick, logged once`:** 119 ticks hidden; the 120th is visible; exactly one `Logged` line contains `120 frames`.
  - **`a throwing adapter in the wait`:** `ThrowShowing = true` gives one log line naming `LayoutEditorShowing`. The window comes back on that tick, and there is no second line over 10 more ticks.
  - **`[perf] suite shell first open`** (asserted ≤ 50 ms): a fresh `DemoSuite` with `Id = "probe.perf"`, prebuilt after `Facet.WarmUp.Done`, timed from `Open()` to the end of the next frame.
  - **`[perf] suite shell hidden tick`** (asserted mean ≤ 2 µs): 10 000 `Tick()` calls while hidden.
  - **Last:** `Dispose()` every shell the section built.
- [ ] **Step 3: Run** the PrismLib probe run. Expected: FAIL at `build.sh` (`SuiteShell` is not defined).
- [ ] **Step 4: Implement** `SuiteAdapter.cs`, `SuiteShell.cs` and `SuiteShell.Rail.cs` to the behaviour above (C# 7.3 style, Facet types aliased).
- [ ] **Step 5: Run.** Expected:
  - `AUTOTEST DONE … fail=0`;
  - `comm -23 "$B/probe.pass" "$B/probe.pass.now"` prints nothing, and every line only in the new list starts `PASS shell:`;
  - both `[perf]` lines are within budget.
- [ ] **Step 6: Document.** `P/CLAUDE.md` gets a new section, "The suite shell", covering:
  - what the shell owns and what the adapter owns;
  - that ids plus English go through the mod's host, never `Words`;
  - the store keys;
  - that `Dispose` raises no `Hidden`;
  - "a mod reaches `SuiteShell` only past a NoInlining probe of the type, and a mod class deriving from `SuiteAdapter` loads only past it: an older PrismLib.UI may be the one loaded".
- [ ] **Step 7: Commit** in P:
  - `feat: add the suite shell's adapter and window` (`SuiteAdapter.cs`, `SuiteShell*.cs`, csproj). The body says the shell is moved from Quartz's new-menu code, the user's own, and is MIT here.
  - `test: drive the suite shell from LayoutProbe` (DemoSuite, AutoTest.Shell, build.sh, AutoTest.cs).
  - `docs: the suite shell`.

### Task 5: Page frame, shared cards and the Settings conventions (PrismLib)

**Files:**
- Create: `P/PrismLib.UI/Toolkit/SuiteShell.Pages.cs`.
- Modify:
  - `P/PrismLib.UI/Toolkit/SuiteAdapter.cs` (`Master`, `MasterLabel`), `SuiteShell.cs` (the master switch in `Prebuild`), `PrismLib.UI.csproj`;
  - `P/tools/LayoutProbe/DemoSuite.cs` (the Options page uses every row), `AutoTest.Shell.cs` (`SuitePageChecks()`), `AutoTest.cs` (`yield return SuitePageChecks();` right after `SuiteShellChecks()`);
  - `P/CLAUDE.md`.

**Interfaces:**
- Consumes:
  - Task 4.
  - Plan 12 Task 14: `Facet.Columns Controls.Columns(VisualElement, Action<ColumnsOptions>)` with `Left`/`Right`.
  - Facet today: `Controls.PageHeader`, `Controls.Card`, `Controls.Action`, `Controls.Toggle`, `Controls.Slider`, `Controls.Dropdown`, `Bind<T>`, `CardOptions`, `PageHeaderOptions`.
- Produces:

```csharp
public sealed partial class SuiteShell {
    // A stub or classic page's header: Id "menu-header"; description re-read on refresh when given.
    public Facet.Control<bool> Header(VisualElement page, string title, Facet.Bind<bool> on, Func<string> description = null);
    // A feature page: header (Id = title, Description = description) and cards; with a preview, two columns
    // (Left 1.25, Right 1, StackBelow 760), header and cards left, preview(right) right.
    public void FeatureFrame(VisualElement page, string title, Facet.Bind<bool> on, string description,
                             Action<VisualElement> cards, Action<VisualElement> preview = null);
    // "This page is still in the classic menu" card: an Open row (Id "menu-classic") and, when layout, LayoutRow(card, "menu-classic-layout").
    public void ClassicCard(VisualElement page, Action open, bool layout);
    // The Edit layout row: hint and button from the ids below, Id = id, shown only while adapter.CanEditLayout; a click is EditLayout().
    public void LayoutRow(VisualElement card, string id);
    // A Settings card: Id "menu-settings-" + title.
    public VisualElement SettingsCard(VisualElement page, string title, Action<Facet.CardOptions> more = null);
    public void SidebarRow(VisualElement card);                                   // dropdown over SidebarMode, three items, tooltip
    public void SmoothRow(VisualElement card, Facet.Bind<bool> on);               // a switch, tooltip
    public void PrismLinkRow(VisualElement card, Action open, Func<bool> shown); // "Animation" row whose button opens Prism settings
    public void ScrollSpeedRow(VisualElement card, Facet.Bind<float> speed);     // Min 20, Max 300, Step 1, Format "0 px"
    public void ClassicMenuRow(VisualElement card, Action open);                  // the window's classic-menu link
}
public abstract class SuiteAdapter {   // members this task adds to Task 4's class
    public virtual Facet.Bind<bool> Master { get { return null; } }   // a pinned master switch, or none
    public virtual string MasterLabel { get { return null; } }
}
```

- **Row Ids are the adapter's keys.** Each row's `Id` is `Key(id, english)`, so Quartz's self-tests keep finding `MENU_SIDEBAR`, `SMOOTH_SCROLL`, `MENU_ANIM`, `SCROLL_SPEED` and `MENU_CLASSIC_MENU`. The literal element names `menu-header`, `menu-classic`, `menu-classic-layout` and `menu-settings-<title>` are the shell's own and never change.
- **The master switch.** When `Master` is not null, `Prebuild` builds `Controls.Toggle(Window.TitleBarRight, MasterLabel, Master, o => o.Id = "menu-master")` and moves it to `TitleBarRight` index 0, before undo and redo, sized to its content (`flexGrow` 0). Not in `TitleBarLeft`: with a compact rail that block is only 110 px wide. Quartz has none, so its title bar is unchanged.
- **Shell ids** (added to the table):

| id | English fallback | Quartz key (Task 9) |
|---|---|---|
| `suite.sidebar` | Sidebar | `MENU_SIDEBAR` |
| `suite.sidebar.tip` | How the page list beside the window shows | `MENU_SIDEBAR_TIP` |
| `suite.sidebar.toggle` | Can be folded | `MENU_SIDEBAR_TOGGLE` |
| `suite.sidebar.shown` | Always open | `MENU_SIDEBAR_SHOWN` |
| `suite.sidebar.hidden` | Icons only | `MENU_SIDEBAR_HIDDEN` |
| `suite.smooth` | Smooth scrolling | `SMOOTH_SCROLL` |
| `suite.smooth.tip` | Pages glide to where the wheel sends them | `DESC_SMOOTH_SCROLL` |
| `suite.animation` | Animation | `MENU_ANIM` |
| `suite.animation.open` | Open Prism settings | `MENU_OPEN_PRISM` |
| `suite.scroll` | Scroll speed | `SCROLL_SPEED` |
| `suite.classic.menu` | Classic menu | `MENU_CLASSIC_MENU` |
| `suite.classic.page` | This page is still in the classic menu | `MENU_CLASSIC_PAGE` |
| `suite.classic.open` | Open | `MENU_CLASSIC_OPEN` |
| `suite.layout.hint` | Move this feature's on-screen elements | `MENU_LAYOUT_HINT` |
| `suite.layout.edit` | Edit layout | `MENU_EDIT_LAYOUT` |

- [ ] **Step 1: Extend `DemoSuite`.**
  - The Options page builds, in this order:
    - `SettingsCard(p, "Look")` with `SidebarRow`;
    - `SettingsCard(p, "Motion")` with `SmoothRow(Bind.To(() => Smooth, v => Smooth = v))` and `PrismLinkRow(card, () => Calls.Add("prism"), () => PrismShown)`;
    - `SettingsCard(p, "Behaviour")` with `ScrollSpeedRow(Bind.To(() => Speed, v => Speed = v))`;
    - `SettingsCard(p, "Other")` with `ClassicMenuRow(card, () => Calls.Add("classic"))`.
  - `things.alpha` uses `FeatureFrame(p, "Alpha", on, "About alpha", c => a Label "cards", r => a Label "preview")`.
  - `things.off` uses `Header(p, "Beta", on, () => "off")` plus `ClassicCard(p, () => Calls.Add("open"), true)`.
  - `Master` binds a field.
- [ ] **Step 2: Write the checks** (prefix `pages:`):
  - **`Settings cards carry their ids`:** `menu-settings-Look`, `-Motion`, `-Behaviour` and `-Other` exist, in that order.
  - **`the sidebar row picks a mode`:** choosing item 2 through the row's bind gives `SidebarMode == 2` and `Nav.Compact`. Restore 0.
  - **`scroll speed is 20–300 px`:** typed into the row's number field (`<row Id>-number`: focus, set the value, blur), `500` gives `Speed == 300` and the field reads `300 px`; `10` gives 20; `120.4` gives 120. Only typed input clamps (the bind and `Control.Set` do not), and the slider element itself runs 0–1.
  - **`smooth switch writes its bind`.**
  - **`the Prism link shows only when it can open`:** with `PrismShown` false, the row is not displayed; with true, a click adds `"prism"`.
  - **`the classic-menu link opens`:** a click adds `"classic"`.
  - **`a feature page has its two columns`:** with the window 1400 px wide, first assert the `Columns` container's resolved width is above 760. Then the header (Id `Alpha`) and "cards" are left, "preview" right, and the left/right width ratio is 1.25 ±0.05. With the window narrowed until the container is below 760, they stack.
  - **`a classic page shows its card and layout row`:** `menu-header` shows the description "off"; `menu-classic` and `menu-classic-layout` exist. A click on Open adds `"open"`. With `CanEditLayout` false, `menu-classic-layout` is not displayed.
  - **`a scroll-speed change undoes from the title bar`:**
    - change Speed to 120 through the row, then click the title bar's `↶`: Speed is back, and the row shows it;
    - `↷` redoes.
  - **`the master switch is pinned in the title bar`:** `menu-master` is `TitleBarRight[0]`, before the `↶` glyph, and flipping it writes the field. A demo with `Master == null` has none.
- [ ] **Step 3: Run.** Expected: FAIL at build.
- [ ] **Step 4: Implement** `SuiteShell.Pages.cs` and the master switch.
- [ ] **Step 5: Run.** Expected: `fail=0`; the only new lines start `pages:`.
- [ ] **Step 6: Document** in "The suite shell": the Settings card order a mod should follow:
  - Menu: hotkey, show at startup, block input;
  - Appearance: accent, scale, opacity, Sidebar;
  - Animation: Smooth scrolling and the Prism link;
  - Behaviour: scroll speed;
  - Language;
  - Maintenance;
  - Experimental and the classic-menu link;
  - Credits.

  This order is the suite spec's "Settings page" regrouping.
- [ ] **Step 7: Commit** in P: `feat: add the suite's page frame, classic card and Settings rows`, then `test: check the suite's pages and Settings rows`.

### Task 6: The hub (PrismLib)

**Files:**
- Create: `P/PrismLib.UI/Toolkit/SuiteHub.cs`.
- Modify: `P/PrismLib.UI/Toolkit/SuiteAdapter.cs` (`SuiteHubButton`, `HubButtons`, `HotkeyText`), `PrismLib.UI.csproj`, `P/tools/LayoutProbe/DemoSuite.cs`, `AutoTest.Shell.cs` (`SuiteHubChecks()`), `AutoTest.cs` (`yield return SuiteHubChecks();` right after `SuitePageChecks()`), `P/CLAUDE.md`.

**Interfaces:**
- Consumes: Task 4 (`SuiteShell.Open`, `Hide`, `Visible`, `Hidden`, `WaitingForLayout`); Facet `Surface`, `Window`, `Ui.Btn` (plan 12's parent-first form), `Window.SetFooter`.
- Produces:

```csharp
public sealed class SuiteHubButton {
    public string Id { get; set; }                  // element name "hub-" + Id
    public string Label { get; set; }               // what the host translates
    public Background Icon { get; set; }
    public Action Click { get; set; }
    public Func<bool> Visible { get; set; }
}
public abstract class SuiteAdapter {   // members this task adds to Task 4's class
    public virtual IList<SuiteHubButton> HubButtons() { return new SuiteHubButton[0]; }
    public virtual string HotkeyText { get { return null; } }   // "Alt+T": shown in the hub's footer hint
}
public sealed class SuiteHub : IDisposable {
    public SuiteHub(SuiteShell shell);              // builds nothing
    public Facet.Surface Surface { get; }
    public bool Visible { get; }
    public void Show();  public bool Hide();
    public void Toggle();                           // the mod's hotkey
    public void Dispose();
}
```

- **Behaviour** (written fresh; Quartz's own hub is classic code and is not copied):
  - **`Show`** builds the hub on first use: a Window-layer surface under `adapter.Host`, with window id `WindowId + ".hub"`, the adapter's title and logo, and a size that fits its buttons.
    - The body is one row of buttons: each visible adapter button (`hub-<Id>`), then `hub-settings`, then `hub-close`.
    - The footer shows `string.Format(Key("suite.hub.hint", "{0} opens or closes this"), HotkeyText)` when `HotkeyText` is set.
  - **An adapter button's click** hides the hub, then runs `Click`.
  - **Settings** hides the hub and opens the shell, marked "from the hub". The shell's next `Hidden` shows the hub again, once, unless `Toggle` or `Dispose` ended the trip. A `Hidden` while `shell.WaitingForLayout` is Edit layout stepping aside: the hub ignores it and the trip stays armed.
  - **Close and Escape** hide the hub.
  - **`Toggle`:**
    - if the hub, or a shell opened from it, is visible, it hides both and ends the trip, so nothing reopens;
    - otherwise it shows the hub.
  - **`Dispose`** unhooks from the shell and disposes the surface without reopening anything.
- **Shell ids:**

| id | English fallback |
|---|---|
| `suite.hub.settings` | Settings |
| `suite.hub.close` | Close |
| `suite.hub.hint` | {0} opens or closes this |

- [ ] **Step 1: Extend `DemoSuite`.** `HubButtons()` returns one button: `Id = "ping"`, `Label = "Ping"`, `Click` adds `"ping"`. `HotkeyText` is `"Alt+X"`.
- [ ] **Step 2: Write the checks** (prefix `hub:`):
  - **`Toggle shows the hub with its buttons`:** `hub-ping`, `hub-settings` and `hub-close` appear in that order, and the footer contains `Alt+X`.
  - **`an adapter button hides the hub and runs`.**
  - **`Settings opens the menu and its close returns to the hub`:**
    - Settings: the hub is hidden and the shell visible;
    - `shell.Hide()`: the hub is visible again;
    - a second `shell.Open()` and `Hide()` without the hub: the hub stays hidden.
  - **`Edit layout from the hub keeps the hub hidden until the menu closes`:** Settings, then `shell.EditLayout()`: the hub is hidden. Run the wait to its return (`Showing` true, then false): the shell is visible and the hub hidden. `shell.Hide()`: the hub is visible.
  - **`the hotkey over the menu from the hub closes everything`:** Settings, then `Toggle()`: both hidden, and the hub does not reopen over 3 frames.
  - **`Escape and Close hide the hub`:** a frame between the Escape and the next `Show()`.
  - **`Dispose mid-trip reopens nothing`:** Settings, `hub.Dispose()`, then `shell.Hide()`: no hub surface is visible.
- [ ] **Step 3: Run.** Expected: FAIL at build.
- [ ] **Step 4: Implement** `SuiteHub.cs`. The shell's "from the hub" state is the hub's own, held through `shell.Hidden`, which it ignores while `shell.WaitingForLayout`.
- [ ] **Step 5: Run.** Expected: `fail=0`; the new lines start `hub:`; `comm -23 "$B/probe.pass" "$B/probe.pass.now"` still prints nothing.
- [ ] **Step 6: Document** in "The suite shell": the hub, and that Quartz keeps its classic reposition screen as its hub (the suite spec's decision 3).
- [ ] **Step 7: Commit** in P: `feat: add the suite hub a mod's hotkey opens`, then `test: check the suite hub`.

### Task 7: Quartz's door to the shell, and the classic fallback

**Files (Q):**
- Modify:
  - `Quartz/Prism/PrismBridge.cs`:
    - `ShellAvailable`, `ProbeShell`, `ShellName`;
    - the class comment;
    - `:322` (`SettingRows`' experimental row);
    - `:344`, the debug fields: add `new("suite shell", ShellAvailable ? "loaded" : "unavailable")`.
  - `Quartz/UI/FacetUi/FacetBridge.cs` (`MenuAvailable`; `OpenNewMenu` and `PrebuildNewMenu` gate on it).
  - `Quartz/UI/UICore.Visibility.cs:32` (`NewMenuWanted`), `Quartz/UI/Factory/Page/PageSettings.Sections.cs:192`, `Quartz/IO/ProfileManager.cs:157`.
  - `Quartz/UI/FacetUi/FacetSelfTest.cs` (MODE, the absent branch, `Level`).
  - `Quartz/UI/FacetUi/FacetSelfTestChecks.Suite.cs:13–17` and `FacetSelfTestChecks.Pages.cs:243–246`: delete. These branches ran only when the new menu existed without PrismLib.UI, which can no longer happen.
  - `agents/project.md` (:201, :204, :212), `stubs/`.

**Interfaces:**
- Consumes: Task 4's `PrismLib.UI.Toolkit.SuiteShell` (the type only, for the probe).
- Produces:

```csharp
internal static bool PrismBridge.ShellAvailable { get; }   // UiAvailable (live), and the loaded PrismLib.UI has SuiteShell (probed once)
[MethodImpl(MethodImplOptions.NoInlining)] public static bool FacetBridge.MenuAvailable();   // Available() && PrismBridge.ShellAvailable
```

- **The probe.**
  - `ShellAvailable` is `UiAvailable && shellProbed`, where only `ProbeShell()`'s result is cached: `UiAvailable` can turn false later, through `UiOff`.
  - `ProbeShell` (NoInlining) calls `ShellName()` (NoInlining: `typeof(PrismLib.UI.Toolkit.SuiteShell).Assembly.GetName().Name`) inside try. It is true when that returns `"PrismLib.UI"`. On an exception it logs once `PrismLib.UI has no suite shell (an older copy loaded first): the classic menu only - <type>` and returns false.
  - Under `IL2CPP || QUARTZ_KEYVIEWER` it returns false without logging.
  - `MenuAvailable` is not called from `FacetBridge.Probe`: `UiAvailable` itself probes Facet, and that would be a cycle.
- **Call sites that move to `MenuAvailable()`:**
  - `NewMenuWanted`, `PageSettings.Sections.cs:192`, `PrismBridge.cs:322`, `ProfileManager.cs:157`;
  - `FacetBridge.OpenNewMenu` and `PrebuildNewMenu`.
  
  These stay as they are: `HideNewMenu`, `NewMenuVisible`, `TickNewMenu` and `Shutdown` (cheap, safe with no shell), `PrismBridge.cs:200` (`ProbeUi`) and `:344`'s Facet line.
- **The self-test's modes.**
  - `Run` logs `MODE menu-present` when `FacetBridge.MenuAvailable()`.
  - Otherwise it logs `MODE menu-absent reason=<facet|prismlib-ui|shell>`, where the reason is the first of `!FacetBridge.Available()`, `!PrismBridge.UiAvailable`, `!PrismBridge.ShellAvailable`.
  - The present branch is today's `facet` branch, with its checks unchanged.
  - `Level` checks `MenuAvailable()`.
- [ ] **Step 1: Write the absent branch** in `FacetSelfTest.cs`:
  - **reason `facet`:** today's two, names unchanged: `"facet reported unavailable"` and `"exactly one 'Facet unavailable' log line"`.
  - **reason `prismlib-ui`:**
    - `check("facet available", FacetBridge.Available())`;
    - `check("PrismLib.UI reported unavailable", !PrismBridge.UiAvailable)`;
    - `check("exactly one 'PrismLib.UI unavailable' log line", count == 1)`;
    - `check("no 'Facet unavailable' logged", count == 0)`.
  - **reason `shell`:**
    - `check("facet available", …)`;
    - `check("the suite shell reported unavailable", PrismBridge.UiAvailable && !PrismBridge.ShellAvailable)`;
    - `check("exactly one 'PrismLib.UI has no suite shell' log line", count == 1)`;
    - `check("no 'Facet unavailable' logged", …)`.
  - **All three reasons then run the shared fallback**, with `ExperimentalNewMenu = true` and restored as today:
    - `"switch on without the new menu: the hotkey opens the classic menu"`;
    - `"no new-menu switch on the Settings page"`;
    - `"no preview button on the menu page"`;
    - `"OpenNewMenu shows nothing"`: `FacetBridge.OpenNewMenu(); !FacetBridge.NewMenuVisible()` after 2 frames, and `UICore.IsOpen` is unchanged by it.
  - So reason `facet` gives six checks, and no name twice. Today's other three absent checks become the first three shared ones; the hotkey one is renamed from `"switch on without Facet: …"`. No baseline covers the absent branch, so nothing diffs against the rename.
  - Today's `effectremover page builds` check (the classic Effect Remover page, which reads `UICore.NewMenuWanted`) already runs before the branch in every mode, so no check is added for it.
- [ ] **Step 2: Build** `cd Q && scripts/build.sh Debug ML`. Expected: FAIL (`MenuAvailable` and `ShellAvailable` are not defined).
- [ ] **Step 3: Implement** the probe, the gate and the call sites. Delete the two dead branches.
  - Refresh `Q/lib`: `DEV=1 tools/update-prismlib.sh`, after Task 6's `./dev.sh`.
  - Regenerate stubs. Only the `SuiteShell` type entry appears for PrismLib.UI.
  - `scripts/test.sh`, `python3 scripts/check_conventions.py`, and the four CI build lines (`.github/workflows/ci.yml:55–74`, each with `-p:UseStubs=true -p:GamePath= -p:GameData=`). Expected: pass, all `ok:`, `0 Warning(s)`.
- [ ] **Step 4: check-bridge** on the ML and UMM Release builds (`-p:AutoInstall=false`), normal and `NO_UI=1`:

```bash
M="Init Register Tick Shutdown Exempt TryPhysical ToggleDebug TogglePrismSettings OpenLayoutEditor TouchLayout get_UiAvailable TickAnim WearSuite OpenPrismSettings get_ShellAvailable"
cd P && ./tools/check-bridge.sh Q/Quartz/bin/Release/netstandard2.1/Quartz.dll Quartz.Prism.PrismBridge $M
cd P && NO_UI=1 ./tools/check-bridge.sh Q/Quartz/bin/Release/netstandard2.1/Quartz.dll Quartz.Prism.PrismBridge $M
```

  Repeat both for `Q/Quartz/bin/umm/Release/netstandard2.1/QuartzUmm.dll`. Add to `M` any ungated wrapper that `git -C Q log -p --since=2026-11-07 -- Quartz/Prism/PrismBridge*.cs` shows was added since. Expected: each ends `OK: … loads without PrismLib`.

  Then the older PrismLib.UI beside Quartz (Review Focus 1; check-bridge copies the `PrismLib.UI.dll` it finds beside the mod):

```bash
W=$(mktemp -d) && cp Q/Quartz/bin/Release/netstandard2.1/Quartz.dll "$W/" && cp "$B/old-ui/PrismLib.UI.dll" "$W/"
cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.UI.FacetUi.QuartzShell Tick Hide Changed get_Surface get_Window get_Nav get_CurrentPage Shutdown
cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.UI.FacetUi.FacetBridge MenuAvailable OpenNewMenu TickNewMenu
```

  Expected: `OK` on both. Task 8 Step 3 runs this again, once `QuartzShell` is the facade.
- [ ] **Step 5: In-game runs.**
  - **Run A**, each of the three markers. Expected: `MODE menu-present`, `fail=0`, and `diff "$B/A-<M>.pass" "$B/A-<M>.pass.now"` prints nothing.
  - **Run D** (`facet-selftest`). Expected: `MODE menu-absent reason=facet`, `fail=0`, and one `Facet unavailable` line.
  - **Run E.** Expected: `reason=prismlib-ui`, `fail=0`.
  - **Run F** (Review Focus 1). Expected: `reason=shell`, `fail=0`, and `effectremover page builds` passes.
  - D, E and F follow the order in "Runs"; the md5 restore after each: every line identical.
- [ ] **Step 6: Docs.**
  - `agents/project.md`:
    - :201: Edit layout and the Prism link show when `PrismBridge.UiAvailable`. Without a usable PrismLib.UI there is no new menu at all: the classic menu alone, as under IL2CPP.
    - :204 and :212, read at HEAD: Plan 13 already amended :212 for `KvEditorDoor`. Keep that sentence and add the shell's door beside it:
      - `PrismBridge.ShellAvailable` and `FacetBridge.MenuAvailable()` are the gate;
      - `QuartzShell` holds the shell as `object` and reaches it from NoInlining `…Impl` helpers under `#if !QUARTZ_KEYVIEWER`;
      - `QuartzSuite` is the one class built on it.
  - The `PrismBridge` class comment: the same exception, in one sentence.
- [ ] **Step 7: Commit** in Q, in this order:
  - `chore: regenerate stubs for the suite shell probe`;
  - `feat: open the new menu only where PrismLib.UI has the suite shell` (bridges, the four call sites);
  - `test: check the classic fallback without Facet, PrismLib.UI or its suite shell` (`FacetSelfTest.cs`, the two deletions);
  - `docs: the suite shell door`.

### Task 8: Quartz's new menu on the shell

**Files (Q):**
- Create: `Quartz/UI/FacetUi/QuartzSuite.cs` (the whole file under `#if !IL2CPP && !QUARTZ_KEYVIEWER`).
- Modify:
  - `Quartz/UI/FacetUi/QuartzShell.cs` (the facade);
  - `Quartz/UI/FacetUi/QuartzShell.Pages.cs`: keep `Moved`, `Label`, `FeatureSwitch`, `CategoryIcon`, `IsClassic`/`ClassicHit`, `LeftClassic`, `PartlyMoved`, `LeftClassicOn`, `Names`, `ClassicRows`, `Stub`, `OffText` and `Classic`. Remove `RailWidth`, `TabRow`'s field, `currentFeature`, `going`, `changes`, `builtCategories`, `categoryItems`, `CategoryKeys`, `BuildNav`, the `SidebarMode`/`ApplySidebar` bodies, `CategoryItem`, `BuildCategory`, `BuildPage` and `Go`'s body.
  - `Quartz/UI/FacetUi/QuartzHost.cs` (`OnLanguageChanged` relabels through `Host.RelabelSurfaces()`).
  - `Quartz/UI/FacetUi/ShellModel.cs` (delete `LastPage` and `TabIndex`), `Quartz.Tests/UI/ShellModelTests.cs` (delete `TestLastPageAndTabs`), `Quartz.Tests/Program.cs:128`.
  - `stubs/`.

**Interfaces:**
- Consumes: Task 4's `SuiteShell`, `SuiteAdapter`, `SuiteCategory`, `SuitePage`; Task 7's `FacetBridge.MenuAvailable()`.
- Produces:

```csharp
internal sealed class QuartzSuite : SuiteAdapter {
    // Host => QuartzHost.Host; WindowId => QuartzShell.WindowId; Title => "QUARTZ"; HomePage => CorePages.HomePageKey;
    // Logo => Background.FromSprite(MainCore.Spr.Get(UISprite.QuartzLogo)); RailWidth => 160f; Revision => NavRegistry.Version;
    // Categories(): every NavRegistry.AllCategories entry as SuiteCategory { Key, Label = QuartzShell.Label(c.LocaleKey, c.Title),
    //   Icon (CategoryIcon), Group = ShellModel.RailGroup(c.Key), Tabs = NavRegistry.ShowsSubmenu(c),
    //   Visible = () => c.IsVisible && NavRegistry.PagesIn(c.Key).Count > 0, Pages = () => PagesIn(c.Key) as SuitePage
    //   { Key, Label, Feature = FeaturePages.FeatureOf(pg), Visible = pg.Visible, OnHit = QuartzShell.ClassicHit(pg) },
    //   OnHit = today's single-page classic hit }
    // BuildPage: NavRegistry.ByKey(page.Key) -> Moved builder, else Stub, else Classic (today's dispatch)
    // SearchRows => QuartzShell.ClassicRows(); Key: the id table's Quartz column, else english
    // Scale => Conf.UIScale / 0.85f * QuartzShell.BaseScale; Opacity => Conf.PanelOpacity; BlockInput => Conf.BlockInputsWhileMenuOpen
    // KeepEscape => Keybind.Capturing; CanEditLayout => PrismBridge.UiAvailable; OnLeaving => MenuHandOff.ReturnTo = None;
    // OpenLayoutEditor => PrismBridge.OpenLayoutEditor(); LayoutEditorShowing => UICore.IsArranging || LayoutEditorProbe.Shown();
    // ReturnFromLayout => !UICore.IsOpen; OnReturning => if(MenuHandOff.FromHub) MenuHandOff.ReturnTo = MenuHandOff.Menu.Classic
    //   (today's line in QuartzShell.Open, which the shell's own return after the layout wait no longer runs)
}
internal static partial class QuartzShell {   // every member and type today's self-tests and Plan 13's page name, unchanged
    internal const string WindowId = "quartz.menu", PageStore = "menu.page", SidebarStore = "menu.sidebar", CompactStore = "menu.compact";
    internal static Surface Surface { get; }  Window Window { get; }  Nav Nav { get; }  Tabs TabRow { get; }
    internal static string CurrentPage { get; }  bool FreshGeometry { get; }  int SidebarMode { get; set; }
    internal static void Prebuild(); Open(string pageKey = null, bool fromClassic = false); bool Hide(); Go(string pageKey);
    internal static void Changed(); ApplyLook(); ApplySidebar(); EditLayout(); OpenClassic(int state); Tick(); Shutdown();
    internal static void LayoutRow(VisualElement card, string id);   // Task 9 moves its body onto the shell; here it forwards as today
}
```

- **Facade rules.**
  - `shell` is a `private static object`. Each member above that reads the shell is `shell == null ? <today's empty value> : XImpl()`.
    - `XImpl` is `[MethodImpl(NoInlining)]` with a Facet or BCL signature.
    - Its body casts `(SuiteShell)shell` under `#if !QUARTZ_KEYVIEWER`; the `#else` returns the empty value. The KeyViewer flavour never builds the shell, because `FacetBridge.Available()` is false there.
  - **`Prebuild`:**
    - returns when `shell != null`;
    - `BuildImpl()` constructs `new SuiteShell(new QuartzSuite())`, adds `Hidden += Hidden`, and runs `Prebuild()`;
    - on a throw it disposes, leaves `shell` null and rethrows;
    - then it hooks `FontManager.OnFontCatalogChanged += Changed` and `OnFontChanged += GlobalFontChanged`, as today.
  - **`Open(pageKey, fromClassic)`:** `Prebuild()` first, then today's `MenuHandOff` lines, then `OpenImpl(pageKey)`.
  - **`Hidden` and `OpenClassic`** keep today's Quartz bodies. `OnEscape` goes: the shell owns Escape, and its capture rule is now `QuartzSuite.KeepEscape`.
  - **`EditLayout`** calls `shell.EditLayout()`. `OnLeaving` clears `ReturnTo`, as the first line does today.
  - **`Tick`:**
    - `if(!WaitingImpl() && MenuHandOff.FromHub && !UICore.MenuShowing) MenuHandOff.FromHub = false;` when the shell exists, else today's line;
    - then `if(shell != null) TickImpl();`.

    Plan 13's own per-frame call (`FacetBridge.TickKvEditor()`) sits in `UICore.HandleUpdate`, not here, and stays.
  - **`Shutdown`:** unhook `Hidden` and the font events, clear `ReturnTo` as today, `DisposeImpl()`, then `shell = null`.
  - Plan 13's hunk in `QuartzShell.Pages.cs` (`PartlyMoved`, the `Moved` entry) stays as it is at HEAD.
- [ ] **Step 1: Re-read** `$B/plan13-touch.txt`, plus `QuartzShell.cs` and `QuartzShell.Pages.cs` at HEAD.
  - List every `QuartzShell` member that Plan 13's files call: `grep -rhoE 'QuartzShell\.[A-Za-z]+' Quartz --include='*.cs' | sort -u`.
  - Each must still exist after this task with the same signature.
- [ ] **Step 2: Write** `QuartzSuite.cs` and the facade. Remove the moved code from `QuartzShell.Pages.cs`.
  - `QuartzHost.OnLanguageChanged` calls `Host.RelabelSurfaces()` in place of its loop. `QuartzHost.Shutdown` still disposes its own list, after `QuartzShell.Shutdown`.
  - In `QuartzShell.Pages.cs`, make `ClassicHit`, `ClassicRows`, `Stub` and `Classic` internal: `QuartzSuite` calls them. `BuildPage` goes (its dispatch is `QuartzSuite.BuildPage`); `IsClassic` stays private.
  - Delete `ShellModel.LastPage` and `TabIndex` with their test, and drop "last-page and tab lookup" from `ShellModel`'s doc comment. Task 3's `SuiteModel` cases cover the same rules.
- [ ] **Step 3: Offline.**
  - Regenerate stubs.
  - `scripts/test.sh`, which now has one test fewer than the Task 1 count.
  - `python3 scripts/check_conventions.py` (`QuartzShell*.cs` ≤ 500 lines each).
  - The four CI build lines.
  - `grep -rln "SuiteShell\|SuiteAdapter\|SuitePage\|SuiteCategory" Quartz/UI/FacetUi` lists only `QuartzSuite.cs` and `QuartzShell*.cs`. In `QuartzShell*.cs` each hit is inside a NoInlining `…Impl` body under `#if !QUARTZ_KEYVIEWER`, or in a `using` alias under the same `#if`.
  - Task 7 Step 4's check-bridge runs with `$B/old-ui/PrismLib.UI.dll`, on a fresh Release build.
  - Expected: pass, all `ok:`, zero warnings, and `OK` on both check-bridge runs.
- [ ] **Step 4: Parity runs.**
  - Run A, each of the three markers, and run C with `facet-selftest`.
  - Expected for each:
    - `MODE menu-present`;
    - `fail=0`;
    - `diff "$B/<run>-<M>.pass" "$B/<run>-<M>.pass.now"` prints nothing;
    - `pass=` equals the baseline's.
  - That list includes `switch on: from the hub, after Edit layout's session, the new menu's {way} goes back to the hub` (`FacetSelfTestChecks.HandOff.cs`), which pins `QuartzSuite.OnReturning`.
  - Run C's `[perf] new menu first open` is ≤ 50 ms, and every other `[perf]` line is within its budget.
  - A FAIL here is a behaviour the move lost. Fix the shell or the adapter, never the check.
- [ ] **Step 5: Commit** in Q:
  - `chore: regenerate stubs for the suite shell`;
  - `refactor: run the new menu on PrismLib.UI's suite shell` (`QuartzSuite.cs`, `QuartzShell*.cs`, `QuartzHost.cs`);
  - `refactor: leave the last-page and tab rules to PrismLib's suite shell` (`ShellModel.cs`, `Quartz.Tests`).

### Task 9: Quartz's pages on the shell's frame and Settings rows

**Files (Q):**
- Modify:
  - `Quartz/UI/FacetUi/ShellSettings.cs`, through the `QuartzShell` forwarders below:
    - `Card` becomes `QuartzShell.SettingsCard`;
    - the Sidebar dropdown becomes `SidebarRow`;
    - `SMOOTH_SCROLL` becomes `SmoothRow(card, QuartzShell.Writes(() => PrismBridge.SmoothScroll, v => PrismBridge.SmoothScroll = v))`;
    - `MENU_ANIM` becomes `PrismLinkRow(card, PrismBridge.OpenPrismSettings, () => PrismBridge.Available && PrismBridge.UiAvailable)`;
    - `SCROLL_SPEED` becomes `ScrollSpeedRow(card, QuartzShell.Writes(() => C.ScrollSpeed, v => { C.ScrollSpeed = v; Save(); }))`;
    - `MENU_CLASSIC_MENU` becomes `ClassicMenuRow(card, () => QuartzShell.OpenClassic(-1))`.
    
    Every other row and the card order stay as they are.
  - `Quartz/UI/FacetUi/ShellPage.cs` (`Feature` calls `FeatureFrame`, with the preview `r => FacetOverlayPreview.Pane(r, overlayId, emptyKey)` when `overlayId != null`).
  - `Quartz/UI/FacetUi/QuartzShell.Pages.cs` (`Stub` and `Classic` use `Header` and `ClassicCard`). `Classic` keeps `if(p.panel == null) return;` before `ClassicCard`, so the search index's throwaway build adds no card.
  - `Quartz/UI/FacetUi/QuartzShell.cs`: the forwarders below. `LayoutRow` now forwards to the shell's. `ShellHome`'s `LayoutRow` call is unchanged.
  - `Quartz/UI/FacetUi/QuartzSuite.cs` (the full Quartz column of the id table).
  - `stubs/`.

**Interfaces:**
- Consumes: Task 5's `SuiteShell.Header`, `FeatureFrame`, `ClassicCard`, `LayoutRow`, `SettingsCard`, `SidebarRow`, `SmoothRow`, `PrismLinkRow`, `ScrollSpeedRow`, `ClassicMenuRow`.
- Produces: forwarders on `QuartzShell`, one per shell helper, each NoInlining, each with the shell helper's own parameters (all Facet or BCL types), and each body `#if !QUARTZ_KEYVIEWER`. With no shell, `Header` and `SettingsCard` return `null` and the rest do nothing; the `#else` body is that same default:

```csharp
internal static Control<bool> Header(VisualElement page, string title, Bind<bool> on, Func<string> description = null);
internal static void FeatureFrame(VisualElement page, string title, Bind<bool> on, string description, Action<VisualElement> cards, Action<VisualElement> preview = null);
internal static void ClassicCard(VisualElement page, Action open, bool layout);
internal static void LayoutRow(VisualElement card, string id);          // existing member; body now the shell's
internal static VisualElement SettingsCard(VisualElement page, string title, Action<CardOptions> more = null);
internal static void SidebarRow(VisualElement card);
internal static void SmoothRow(VisualElement card, Bind<bool> on);
internal static void PrismLinkRow(VisualElement card, Action open, Func<bool> shown);
internal static void ScrollSpeedRow(VisualElement card, Bind<float> speed);
internal static void ClassicMenuRow(VisualElement card, Action open);
```

  `QuartzSuite.Key` maps every id in Tasks 4–5's tables to its Quartz key. The hub ids have no Quartz mapping, because Quartz builds no `SuiteHub`.
- [ ] **Step 1: Check the keys exist.** Each mapped key exists in `Quartz/Resource/Export/Lang/en-US.json` and `ko-KR.json`:

```bash
for k in SEARCH MENU_SIDEBAR MENU_SIDEBAR_TIP MENU_SIDEBAR_TOGGLE MENU_SIDEBAR_SHOWN MENU_SIDEBAR_HIDDEN SMOOTH_SCROLL DESC_SMOOTH_SCROLL \
         MENU_ANIM MENU_OPEN_PRISM SCROLL_SPEED MENU_CLASSIC_MENU MENU_CLASSIC_PAGE MENU_CLASSIC_OPEN MENU_LAYOUT_HINT MENU_EDIT_LAYOUT; do
  for l in en-US ko-KR; do grep -q "\"$k\"" Quartz/Resource/Export/Lang/$l.json || echo "missing $k in $l"; done; done
```

  Expected: no output. A missing key means the mapping is wrong; this plan adds no key.
- [ ] **Step 2: Make the changes** listed above. Then:
  - regenerate stubs;
  - run `scripts/test.sh`, the conventions check and the four CI build lines. Expected: pass.
  - `grep -n '"MENU_SIDEBAR_TOGGLE"\|"SCROLL_SPEED"\|"0 px"' Quartz/UI/FacetUi/ShellSettings.cs` prints nothing, because those rows live in the shell now. (`o.Min = 20f` would also match `WINDOW_OPACITY`, which stays.)
- [ ] **Step 3: Parity runs.** Run A `facet-selftest` and run C `facet-selftest`. Expected: identical PASS lists, `fail=0`, and every `[perf]` line within budget.
- [ ] **Step 4: Commit** in Q: `chore: regenerate stubs for the suite shell's pages`, then `refactor: build Quartz's page frame, classic card and Settings rows with the suite shell`.

### Task 10: Final runs and docs

**Files:**
- Modify: `Q/agents/project.md` (the new-menu section: what the shell owns, what `QuartzSuite` maps, and the store keys unchanged), `P/CLAUDE.md` (a "For mods" paragraph in "The suite shell": the door, the probe, `Dispose`), `Q/stubs/` only if a regenerate shows drift.

**Interfaces:**
- Consumes: everything above.
- Produces: the final report.
- [ ] **Step 1: Offline, every repo.**
  - P: `./dev.sh` with REPOS gives `ALL PASS`, and `git -C P diff --stat HEAD` is empty.
  - Q:
    - `scripts/test.sh`;
    - `python3 scripts/check_conventions.py`;
    - the four CI build lines and `dotnet build stubs/Stubs.proj`;
    - `python3 scripts/validate_i18n.py Quartz/Resource/Export/Lang Quartz/Resource/Export/Lang/en-US.json`;
    - `dotnet build Quartz/Quartz.csproj -c Release_IL2CPP -p:AutoInstall=false` (not `scripts/build.sh`, which installs into the game). If this machine cannot build IL2CPP at all, return NEEDS_CONTEXT with the error.
  - Expected: pass, all `ok:`, zero warnings, validator exit 0, the IL2CPP build succeeds.
- [ ] **Step 2: check-bridge**, Task 7 Step 4 again, on fresh Release builds. Expected: 4 × `OK`, and `OK` on both runs with the older PrismLib.UI.
- [ ] **Step 3: The final in-game matrix.**
  - The PrismLib probe run: `fail=0`, `comm -23 "$B/probe.pass" "$B/probe.pass.now"` prints nothing, and the `[perf]` lines within budget.
  - Run A with all three markers, run C with `facet-selftest`: identical PASS lists to `$B`, and `fail=0`.
  - Runs D, E and F: `menu-absent` with their reasons, and `fail=0`. C–F follow the order in "Runs".
  - After each run: `rig-guard post` and the md5 restore, every line identical; after each `facet-level-selftest`, both `cmp` lines of the run block pass. Afterwards there is no `UMMMods/LayoutProbe` and no `$D/<marker>` file.
- [ ] **Step 4: Docs and commit.**
  - Q: `docs: the new menu on the suite shell`.
  - P: `docs: how a mod plugs into the suite shell`.
- [ ] **Step 5: Report to the controller:**
  - the commits per repo, with nothing pushed;
  - every `DONE` line and `[perf]` line, against `$B/done.txt`;
  - that no Lang keys were added;
  - that a Quartz release needs a PrismLib release carrying the shell first.

---

## Self-review

- **Spec coverage.**
  - **G3 "the same window"**:
    - window, sidebar with three modes, tabs and search (Task 4);
    - cards: the page frame, the classic and stub cards, the Settings cards (Task 5);
    - the hub (Task 6);
    - Settings conventions, scroll speed and smooth scrolling (Task 5);
    - undo/redo in the title bar: Facet's window header, kept and checked (Tasks 4–5).
  - **"One shared menu (call)":** the shell lives once in PrismLib.UI, Quartz plugs in through `QuartzSuite` (Task 8), and Topaz through the note below.
  - **NoInlining doors:** Task 7's probe and gate; the facade rules in Global Constraints; check-bridge in Tasks 7 and 10.
  - **"What is shared and what is mirrored":**
    - the classic fallback without a usable PrismLib.UI, as three reasons (Task 7);
    - the thin facades with today's members (Task 8);
    - the no-UI run redefined (Task 7);
    - ids with English fallbacks, translated by the mod's host, mapped onto Quartz's existing keys (Tasks 4, 5, 9).
  - **"Anti-goals", first open:** the probe and Quartz `[perf]` lines (Tasks 4, 8, 10).
  - **Every behaviour survives:** baseline PASS lists diffed in Tasks 7–10.
- **Rulings made while planning:**
  - **The spec says Quartz moves onto the shell "in the same plan that adds its editor".** The program splits that into Plan 13 (the editor, first, on today's `QuartzShell`) and this plan (the move). Ruling: follow the program's order. This plan carries Plan 13's lines across (the note at the top) and leaves its editor files alone.
  - **The hub.** The spec lists the hub as part of the shared shell, and the suite spec's decision 3 keeps Quartz's hotkey on its classic reposition screen. That screen is classic code by other authors, so it cannot move to MIT. Ruling:
    - `SuiteHub` is written fresh for Topaz's Alt+T;
    - Quartz builds none and keeps its classic hub, where Plan 13's Layouts button lives.
  - **Rail width.** Plan 12's `SettingsWindowOptions` has no rail width, and Quartz's rail is 160 px. Ruling: add `RailWidth` in Facet 0.2 (Task 2). The search placeholder needs no Facet change: the shell sets `Search = false` and calls `Window.ShowSearch` itself.
  - **"Cards".** These are the page frame, the classic and stub cards, and the Settings rows and cards. Home and Features stay Quartz pages built from Quartz data.
  - **Undo/redo.** The window header already has it, and every Facet window gets it. The shell adds no key poll: Ctrl+Z stays in each mod's host poll (Quartz's `PrismWindows`, unchanged; Topaz uses plan 12's `Input.HandleUndo`).
  - **"The numbers must match".** Present-mode runs must give identical PASS lists. New Quartz checks go only into the redefined absent branch, and the shell's own checks live in LayoutProbe.
  - **The category rebuild** keeps the `Nav` instance (fixed group headings, `Nav.Rebuild()`). Today's code built a new `Nav`; the self-tests read `QuartzShell.Nav` fresh, so either works, and keeping it is cheaper. `Nav.Rebuild()` does not drop the search index, so the rebuild also moves `changes`.
  - **The return from Edit layout** is the shell's own `Open`, so Quartz's `MenuHandOff` line for a hub trip moves to `QuartzSuite.OnReturning`.
  - **The master switch** sits at `TitleBarRight` index 0: the title block is only 110 px wide with a compact rail.
  - **Centring.** Plan 12's `SettingsWindow` centres at its own `Open`; a prebuilt shell is hidden then, so the shell centres on its first visible tick.
  - **`ShellModel.LastPage` and `TabIndex`** move to `SuiteModel`. `InitialRect`, `RailGroup`, `HasLayout` and the switch lists stay, because the self-tests and Quartz's Home use them.
- **Types.** These names are the same in every task that uses them:
  - `SuiteAdapter`, `SuiteCategory`, `SuitePage`, `SuiteShell`, `SuiteHub`, `SuiteHubButton`, `SuiteModel`, `LayoutReturn`;
  - `PageStore`, `SidebarStore`, `CompactStore`;
  - `OnReturning`, `WaitingForLayout`, `SuiteShellChecks`/`SuitePageChecks`/`SuiteHubChecks`;
  - `MenuAvailable`, `ShellAvailable`, `QuartzSuite`, and the `QuartzShell` forwarders of Task 9;
  - the ids `suite.*`.
- **Placeholders:** none. Plan 13's exact lines are read at HEAD in Task 1, by design.
- **Proportion.** Task 4 ports Quartz's shell rule for rule from source and states only the mapping and the deltas; most of the remaining length is the rig procedure and the check lists the parity rule needs.

## For the Topaz plan

What Topaz needs to plug into this shell (spec G3):
- **A Facet reference.** Topaz references only PrismLib and PrismLib.UI today. Its adapter names `Facet.Host`, `Facet.Bind<T>` and `UnityEngine.UIElements.Background`, so it moves to the SDK `netstandard2.1` csproj with `Facet.0.2` referenced and shipped beside `PrismLib.UI.dll`, as the spec's build-system call says.
- **A door.** `TopazSuite : SuiteAdapter` is constructed only past a NoInlining probe of `typeof(SuiteShell)` in Topaz's `PrismBridge`, with one log line, as Task 7 does for Quartz. Without the shell, Alt+T opens the old uGUI panel as today. A `SuiteShell` field anywhere in Topaz is held as `object`.
- **A host.** `Host.Create("Topaz", …)` with `Translate` from `Loc`, `Language` from Topaz's setting, and `Read`/`Write` into its `PrismWindows.txt`.
  - `WindowId` is `"topaz.menu"`; the store keys are `menu.page`, `menu.sidebar` and `menu.compact`.
  - On a language change it calls `Host.RelabelSurfaces()`.
- **Loc entries** for every `suite.*` id in Tasks 4–6, English and Korean, with Topaz's `Key` returning the English (its `Loc` is English-keyed).
- **Pages.** One `SuiteCategory` each for Overlay, Key Viewer, Input, Game UI, Appearance and Misc, in the uGUI panel's order (`MainClass.cs:361-399`).
  - Overlay, Game UI and Misc have two halves today (`PageOverlay` + `PageUI.BuildLocations`, `PageHideUi` + `PageGameUi`, `PageTweaks` + `PageMisc`). They become tabs (`Tabs = true`) or one page each.
  - Today the Key Viewer weight rows need `PageOverlay` built first. The shell builds pages lazily, one at a time, so that dependency must go: read the weights from settings, not from a built page.
  - A Settings page follows Task 5's card order: Sidebar, Smooth scrolling plus the Prism link, Scroll speed, and the classic-menu link to the uGUI panel.
  - Topaz's scroll speed and animation are pushed from PrismLib today, so `ScrollSpeedRow` binds the PrismLib-backed value.
- **The pinned master switch:** `Master` bound to "Mod enabled", with `MasterLabel` from `Loc`.
- **The hub on Alt+T.**
  - `new SuiteHub(shell)`, with `Toggle()` called from Topaz's per-frame poll through `MacKeys`. Its `KeyLimiter` already passes Alt chords.
  - `HubButtons()`: Layouts (the switcher), Edit layout (PrismLib's shared layout editor), and Classic menu (the uGUI panel).
  - `HotkeyText` is "Alt+T". This fixes the stale "Ctrl + T" footer text.
- **Undo:** Topaz's frame order per plan 12: `Input.HandleEscape`, `Input.HandleUndo`, then the canvas and menu polls.
- **Escape:** `KeepEscape` is true while Topaz's key capture is listening.
- **Fold `UI/Prism/PrismMenu.cs`** (436 lines, a `SettingsPanel("Topaz", …)` opened from `PrismBridge.ToggleMenu`, `Topaz/Util/PrismBridge.cs:386-407`) into the adapter's pages, then delete it.
- **Checks:**
  - `tools/check-bridge.sh` on Topaz's DLL with the new probe getter listed;
  - an in-game run with an older PrismLib.UI (Task 1's `$B/old-ui` recipe) showing the uGUI fallback and one log line.
