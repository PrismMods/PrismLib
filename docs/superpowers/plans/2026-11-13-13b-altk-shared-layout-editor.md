# Alt+K opens Quartz's shortcut menu, and the shared layout editor filters by mod (plan 13b) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** With Quartz's new menu on, the menu hotkey (Alt+K by default) opens a small Quartz shortcut menu: the Quartz logo, then **Settings** (opens the new menu), **Edit layout** (opens PrismLib's shared layout editor) and **Close**. The shared layout editor gains a top toggle bar that filters by mod, `All | <each mod with layout targets>`: only the chosen mod's elements can be moved, the others are dimmed, and it starts on the mod that opened it (Quartz from the shortcut menu, CamDisplay from CamDisplay, All when the opener names no mod). Done or Escape in an editor the shortcut menu opened brings the shortcut menu back; Close, or the hotkey, closes everything. With the new menu off, or an older PrismLib that lacks the filter, the hotkey opens today's classic hub.

**Architecture:**
- **PrismLib.dll** gains two members on `Layout`: `RequestOpen(string owner)` and `RequestedOwner`. A mod that does not host the editor names itself in its request; the host reads the name in its `OpenRequested` handler. `RequestOpen()` stays and names no one.
- **PrismLib.UI's `LayoutEditor`** gains `Filter` (an owner id, null for All) and a tab bar (`layout-filter`) at the top centre, built on PrismLib.UI's `Tabs`. Frames of other owners are dimmed and ignore the pointer. The editor's own words and every rule it already has stay as they are; with `Filter` null it behaves exactly as today.
- **Hosts** (Quartz's `QuartzLayout`, CamDisplay's bridge) set `Filter` on each open: their own id for their own opener, `Layout.RequestedOwner` for a request. Every new member is reached behind a reflection probe and a NoInlining door, so an older copy of either library leaves the filter off with one log line.
- **Quartz.**
  - `QuartzShortcut` (`FacetUi`, Facet types only) is the shortcut window, on `QuartzHost`'s suited surface.
  - A pure model, `PrismRules.ShortcutTrip` (tested offline), decides each hotkey press and runs the way back from the editor to the shortcut menu.
  - `LayoutHotkey` is the thin glue between the model and the game. The classic hub, plan 13's hub "Layouts" button, the switcher's own hotkey and every hub self-test keep their meaning.

**Tech Stack:**
- PrismLib.dll and PrismLib.UI: `net48`, built with `xbuild` (Mono), C# 7.3 style. `mcs` compiles `tools/PrismLibTest.cs` with `LayoutMath.cs`, and builds LayoutProbe.
- CamDisplay: `xbuild`, the same rules.
- Quartz: SDK csproj, C# 12, `dotnet build`, CI stubs.
- Facet 0.2 at F's head, unchanged here. No Unity-editor pipeline: the window is built in code on existing Facet / PrismLib.UI suite parts.
- The rig: macOS with MelonLoader and UMMBridge.

**Spec:**
- The user's words, verbatim, with their answers to the follow-ups: section "2026-11-15 (plan 13b redesign, verbatim)" of `/Users/preluminance/Library/Application Support/Claude/side-session-notes/local_6fbd84b6-65b7-40ba-9f1b-482f42fcc5b9/kvport-user-words.md`. It replaces that file's earlier "Shared editor + Quartz bar" answer.
- It builds on `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`: read its "Constraints" (Licences; release order "PrismLib first"; NoInlining doors) and "Anti-goals".
- The earlier suite spec, `2026-11-07-prism-suite-ui-design.md`, decided in its item 3 that the hotkey keeps the old flow. This plan changes that only while the new menu is on. Quartz's existing `PRISM_NEW_MENU_TIP` ("The Settings button the menu hotkey shows opens the new menu") already describes the new flow.

**Where things stand.** Plans 12, 13, 14, 16 and 17 have executed. Every path, line number and interface below was read at these heads (Task 1 records them again; HEAD wins over any line number here):
- R `PrismLib` `main` `0256fb2` (this plan's repo), P `suite-ui` `7a8fea2`, F `ce80af5`, C `suite-ui` `adcd57c`, Q `facet-preview` `45fe462`.

**Paths:**
- **R** = `/Users/preluminance/Coding/PrismMods/PrismLib` (branch `main`; this plan only).
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (built only; never edited).
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`; Tasks 2–3).
- **C** = `/Users/preluminance/Coding/PrismMods/CamDisplay-suite` (branch `suite-ui`; Task 4).
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`; Tasks 5–9).
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`.
- **D** = `$G/UserData/Quartz`.
- **B** = `$HOME/Prism-plan13b-baseline` (Task 1 creates it).
- `QB=/Users/preluminance/Coding/PrismMods/.claude/skills/quiet-build/quiet.sh` wraps every build and test command (skill `quiet-build`); `R_=/Users/preluminance/Coding/PrismMods/.claude/skills/adofai-rig/rig.sh` reads logs and md5s (skill `adofai-rig`). Read .cs/.md files over ~100 lines by part with skill `outline`.

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep. Repo skills: P `.claude/skills/prismlib-*` and `run-prismlib`, Q `.claude/skills/run-quartz` and `quartz-*`, C `.claude/skills/run-camdisplay`. **The user's `CLAUDE.md` files and `.claude/` folders are never edited** (Calls 14).

## Calls this plan makes

Each was decided here, not by the user; all are marked (call).

1. **(call) The PrismLib.dll API is two members.** `Layout.RequestOpen(string owner)` stores `owner` in `Layout.RequestedOwner` and raises `OpenRequested`; `RequestOpen()` keeps its signature and stores null. No new type crosses the bridges, so the "compiler-made classes" landmine of the earlier draft does not apply; the new members still sit behind NoInlining doors.
2. **(call) `LayoutEditor.Filter` is a string**, null meaning All. The tabs are "All", then each owner with a target in the order the source first gives them, then `Filter` itself if it names an owner with no target (so the player sees the tab they were sent to, with the editor's existing "Nothing to arrange yet" line when it has no frame). The tab label "All" goes through the same words path as the editor's "Done"; PrismLib's `Words.cs` gets nothing.
3. **(call) The bar always shows**, at the top centre, 12 panel units below the top, even with a single owner (`All | Quartz`). It is the one new thing on screen; Done stays where it is. The bar's element carries the current filter in `userData` (a string, or null for All), so a host's or a probe's check can read it without naming a PrismLib.UI type.
4. **(call) Dimmed** means the frame and its tag at opacity 0.35, skipped by hit-testing, so a click falls through to a movable frame under it. Changing the tab drops a selection the new tab cannot move. Snapping still uses only the screen's edges and centre lines, as today.
5. **(call) Who presets what.** Every Quartz opener presets Quartz, the new menu's Edit layout included ("starts on the mod that opened it"). CamDisplay's opener presets CamDisplay. `RequestOpen()` with no owner, from any older mod, opens on All. A host built before this plan ignores the requested owner and opens on All; that is accepted and not detected.
6. **(call) The door.** The hotkey opens the shortcut menu only when all hold: `UICore.NewMenuWanted`; `PrismBridge.UiAvailable` and the layout half on; the loaded PrismLib.UI has `LayoutEditor.Filter`; and Quartz hosts the editor, nobody does (Quartz will), PrismLib.dll is absent, or the loaded PrismLib.dll has `RequestOpen(string)`. Otherwise it opens the classic hub, with one log line per run naming why.
7. **(call) The shortcut window** is Facet only (no PrismLib.UI type), on `QuartzHost.NewSurface("QuartzShortcut", Layer.Window)`, so it wears the suite look whenever the new menu does. It is a centred card, not movable or resizable, keeps no geometry, and blocks game input per `BlockInputsWhileMenuOpen` as the new menu does. The logo is `UISprite.QuartzLogo`, the sprite the new menu's title bar shows. Labels reuse the existing Lang keys `SETTINGS` ("Settings"/"설정"), `MENU_EDIT_LAYOUT` ("Edit layout"/"레이아웃 편집") and `CLOSE` ("Close"/"닫기"): no new key. Escape closes it.
8. **(call) Settings** hides the shortcut menu and opens the new menu on its last page (as a fresh open, `MenuHandOff.FromHub = false` first). Closing that menu does not return to the shortcut menu: the user named the way back for the editor only, and the shortcut menu is one press away. If the new menu fails to open, the classic menu opens, as the startup open does.
9. **(call) The way back** is the new menu's own Edit-layout rule: the shortcut menu comes back on the first frame both `UICore.IsArranging` and `LayoutEditorProbe.Shown()` are false after the editor has shown, never during the session's Grace frames (previews and the gate still see a session then). An editor that never shows within 120 frames brings it back late with one log line. Nothing comes back when a menu is showing by then (the player opened something else) or the door has shut.
10. **(call) The hotkey's route**, first match wins: over the shortcut menu, close it; over the editor the shortcut menu opened, close the editor and nothing comes back; over any other layout session, or in the frames between Edit layout and the editor showing, nothing (as today); over the new or classic menu, close it as today; otherwise open the shortcut menu (door open) or the hub (door shut). The new menu's own Edit layout session ignores the hotkey, as today.
11. **(call) Hold to reset.** A press that opens something (the shortcut menu or the hub) and is held resets the classic panel's saved size, as today. A press that closes something or is ignored does not. The route decides, not what happens to be showing.
12. **(call) The hub self-tests** run with DEBUG `LayoutHotkey.ForceHub = true`, so every existing check name keeps its meaning.
13. **(call) `LayoutEditorProbe` follows every editor document.** Each host builds its own `PrismLayoutEditor` UIDocument and a hidden one keeps its panel, so the probe keeps every such root, not the first found, and every Quartz opener (`PrismBridge.OpenLayoutEditor`, `LayoutRequested`, a `QuartzLayout.Open` that builds a new editor) calls `LayoutEditorProbe.Forget()`, so a host that builds its document after the first scan is found. This also fixes the new menu's Edit-layout wait in a run where two hosts have built editors.
14. **(call) Docs.** PrismLib's API is documented in its code comments; P's `CLAUDE.md` and `.claude/skills/prismlib-debug-layout` are the user's and are not edited. The final report hands the user a paragraph for that skill. Quartz's notes go into `Q/agents/project.md`.
15. **(call) No level guard on the way back.** The shortcut menu, like the classic menu, may open in a level, so a return there is correct; nothing else can end the session and start a level while the editor holds the input gate.
16. **(call) Topaz is postponed** (user, 2026-11-15): this plan owes plan 15 nothing (see "Topaz").

## Global Constraints

- **Repositories and branches.** Commit in P on `suite-ui`, in C on `suite-ui` and in Q on `facet-preview`. F is only built. Topaz and Sapphire are read only. R holds only this plan. **Never push, never stash, reset or switch branches.** Building an old tree from `git archive` into `$B` is fine.
- **Commits.**
  - Conventional Commits, split finely; every commit builds, the Quartz stub build included.
  - Follow each repo's `agents/commits.md`. **No `Co-Authored-By` trailer and no AI attribution of any kind.**
  - Name files in `git add`, never `-A`. Library copies under each repo's `lib/` that `dev.sh` refreshes are not committed.
  - No private ruling or ledger ids anywhere; cite the spec's sections.
- **Licences.** PrismLib is MIT. The filter is written fresh with generic words (owner, tab, filter). No Quartz code or Lang text goes into PrismLib. LayoutProbe's demo uses generic names ("Gamma").
- **Version and release order.**
  - No version stamp changes: `Prism.Version` stays as it is at P's head, and neither `Properties/AssemblyInfo.cs` changes. No `release.sh <ver>`. The user decides versions.
  - Dev builds only. The old-copy runs rely on the old and new copies carrying the same version, so the bootstrapper replaces neither.
  - The final report states the bump this API calls for (Task 9 Step 5).
  - PrismLib ships first. Quartz and CamDisplay work on an older PrismLib, with the filter off and the hotkey on the hub.
- **PrismLib.dll.** BCL only. `RequestedOwner` is written before `OpenRequested` is raised and read only inside that event.
- **PrismLib.UI.**
  - No reference to `PrismLib.dll`.
  - C# 7.3 style: braced namespaces; no file-scoped namespaces, global usings, collection expressions, target-typed `new()`, `??=`, switch expressions, or `is not` / `is {}` patterns.
  - Name Facet's types fully (`Facet.Ui`, `Facet.Host`). No public member names a UI Toolkit event type.
  - Add each new file to `PrismLib.UI.csproj`.
  - `Tick` allocates nothing new for the filter: the tab list is rebuilt in `Reload` only.
- **Doors** (spec "Constraints"; Q `agents/project.md` lines 230 ff.).
  - No PrismLib.dll type in a field of a bridge class.
  - `Layout.RequestOpen(string)` and `Layout.RequestedOwner` are named only inside NoInlining helpers reached after `Available` and the probe `typeof(PrismLib.Layout).GetMethod("RequestOpen", new[] { typeof(string) }) != null`.
  - `LayoutEditor.Filter` is named only inside NoInlining helpers reached after the probe `typeof(LayoutEditor).GetProperty("Filter") != null`.
  - Every such call sits in a try/catch. A throw logs one line and turns the filter off for the run; it never stops the mod loading, the editor opening or the targets moving.
  - In Quartz, every line naming a PrismLib or PrismLib.UI type sits under `#if !IL2CPP && !QUARTZ_KEYVIEWER`. `QuartzShortcut` names neither.
- **Quartz code.**
  - Files ≤ 500 lines; namespace = folder. Outside `Quartz/UI/FacetUi/`, Facet is reached only through `FacetBridge`; `UICore` never names `QuartzShell` or `QuartzShortcut`.
  - No silent catch: log it, or `Diag.Ignore(e)` after a log line.
  - Zero warnings, and `python3 scripts/check_conventions.py` prints every line `ok:`.
  - `FacetUi` stays `#if !IL2CPP`. IL2CPP configs and the KeyViewer flavour still build.
  - **The Quartz build set:** the four CI lines in `.github/workflows/ci.yml` (Release ML, Release UMM, KeyViewer ML, KeyViewer UMM, each with `-p:UseStubs=true -p:GamePath= -p:GameData=`), plus `dotnet build Quartz/Quartz.csproj -c Release_IL2CPP -p:AutoInstall=false`. Expected: `0 Warning(s)` on each. If this machine cannot build IL2CPP at all, return NEEDS_CONTEXT with the error.
  - **CI stubs:** build `stubs/Stubs.proj`, then `tools/gen-stubs.sh` (Task 6 Step 5, once Release code names the new members; `tools/gen-stubs.sh --check` again in Tasks 8 and 9). Keep only the entries this plan adds: `PrismLib.Layout.RequestOpen(string)`, `PrismLib.Layout.RequestedOwner`, `PrismLib.UI.Toolkit.LayoutEditor.Filter`. Restore any other drift hunk from HEAD. The `chore: regenerate stubs …` commit comes before the feature commit that needs it.
- **Text.** Quartz adds no Lang key (Calls 7). If a later step needs one, it goes into en-US and ko-KR only (zh-CN is translator-owned, `Q/agents/i18n.md`), Korean sentences end in -요, and `python3 scripts/validate_i18n.py Quartz/Resource/Export/Lang Quartz/Resource/Export/Lang/en-US.json` exits 0. PrismLib's `Words.cs` gets nothing.
- **Self-test parity.** After every Quartz task, every run's sorted PASS names keep every baseline name: `comm -23 "$B/<run>-$M.pass" "$B/<run>-$M.pass.now"` prints nothing, and `DONE … fail=0`. The probe and CamDisplay the same way (`$B/probe.pass`, `$B/cam.pass`). A check is never renamed, removed or loosened.
- **Player data.**
  - The rig rules below hold.
  - Self-tests put back `ExperimentalNewMenu`, the menu hotkey, the panel sizes, `MenuHandOff.ReturnTo`/`FromHub`, `LayoutHotkey.ForceHub` and the settings file's bytes.
  - Filter checks move no element. Only LayoutProbe moves its own boxes.
- **Performance.**
  - Quartz's closed tick adds no work: `LayoutHotkey.Tick` returns before any probe while `Trip.Busy` is false, and `LayoutEditorProbe` never scans every frame.
  - `[perf] new menu first open` ≤ 50 ms still holds in the final runs.
- **The rig** (every in-game step; plan 17's rules).
  - One game at a time. **Agents never quit any game.** The probe and the self-tests quit it themselves. A launch with no `DONE` within 5 minutes returns NEEDS_CONTEXT with the pid from `pgrep -x ADanceOfFireAndIce`.
  - The guard's wait runs as **its own call**: `cd F && WAIT_GAME=540 tools/rig-guard.sh wait` (Bash timeout 600000). It refuses a locked screen and waits for the player's own game to exit. The run follows in the next call with `WAIT_GAME=0`, within a 400000 ms timeout.
  - Press Screen Time's "Ignore Limit". In a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only (skill `adofai-troubleshoot` for stalls).
  - `rig-guard.sh pre`/`post` back up and restore PrismLib's `settings.txt` and every settings file by md5, keeping the play stats.
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door the self-tests already use.
  - `dev.sh` always gets an explicit `REPOS`, and it writes into the game folder, so run the guard's wait before any `dev.sh`.
  - Back up Quartz's runtime store before every AutoInstall build.

## Review Focus

1. **The way back waits for the session to end.** The shortcut menu must not show while `UICore.IsArranging` is still true (the session's Grace frames), and must show on the first frame it is false. Pinned in Task 5 (`TestShortcutTrip`: Back only once nothing shows; BackLate on the 120th frame) and Task 8 (`alt+k: Done in an editor the shortcut menu opened brings the shortcut menu back once the session has ended`, which records `IsArranging` on the shortcut menu's first visible frame).
2. **The hotkey where it must do nothing.** Cases: while typing in a field; in another mod's session or the new menu's Edit layout session; between Edit layout and the editor showing. Pinned in Task 5 (`TestShortcutRoute`: Ignore for a session it did not open, for its Grace frames and while Requested) and Task 8 (`alt+k: typing in the new menu's search box keeps the hotkey from acting`, `alt+k: during a session the shortcut menu did not open, it does nothing`).
3. **Only the chosen mod's elements move.** A press on a dimmed frame selects nothing and moves nothing; a movable frame under a dimmed one is still reachable; switching tabs drops a selection the tab cannot move; `Filter` null behaves as before. Pinned in Task 3 (the probe's `filter:` lines, and probe parity for null).
4. **An older PrismLib.dll or PrismLib.UI that another mod loaded, or a host built before the filter.** Expected: Quartz and CamDisplay load; the editor opens (on All, or without a bar); the hotkey opens the hub when the door says so; exactly one line per mod says why. Pinned in Task 6 (`filter: an older PrismLib leaves the filter off with one log line`), Task 8 (`filter: with the filter off the menu hotkey goes to the hub`) and Task 9 (runs F, U and H, check-bridge with the old copies).
5. **Holding the hotkey.** Holding the press that opens the shortcut menu resets the classic panel's saved size, as holding the hub's press did. Holding the press that closes it does not. Pinned in Task 8.

## In-game runs

**The PrismLib probe run** (Tasks 1, 3, 9). Call 1 (timeout 600000):

```bash
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" $QB ./dev.sh && $QB tools/LayoutProbe/build.sh
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
```

Call 2: the guard's wait. Call 3 (timeout 400000):

```bash
cd F && WAIT_GAME=0 tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre) && echo "$GUARD" > "$B/guard.probe"
touch "$G/UMMMods/LayoutProbe/autotest" && open steam://rungameid/977950
# poll every 10 s, up to 300 s, for `AUTOTEST DONE` in "$G/UMMMods/LayoutProbe/probe.log"; the probe quits the game itself
grep -E '^(PASS|FAIL|INFO|\[perf\]|AUTOTEST)' "$G/UMMMods/LayoutProbe/probe.log" | grep -v '^PASS'
grep '^PASS ' "$G/UMMMods/LayoutProbe/probe.log" | sort > "$B/probe.pass.now"   # before post, which deletes the folder
cd F && tools/rig-guard.sh post "$(cat "$B/guard.probe")"
```

**The CamDisplay self-test run** (Tasks 1, 4, 9; run A's layout). Call 1: `cd C && $QB ./deploy.sh ML`. Call 2: the guard's wait. Call 3:

```bash
cd F && WAIT_GAME=0 tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre) && echo "$GUARD" > "$B/guard.cam"
CAMLOG="$G/UserData/CamDisplay/CamDisplayLog.txt"; N=$(wc -l < "$CAMLOG")
touch "$G/UserData/CamDisplay/selftest" && open steam://rungameid/977950
$R_ wait camdisplay 'SELFTEST DONE' 400
tail -n +$((N+1)) "$CAMLOG" | grep -E 'FAIL|SELFTEST DONE|layout filter off'
tail -n +$((N+1)) "$CAMLOG" | grep -oE 'PASS[: ]+.*' | sed 's/ - .*//' | sort > "$B/cam.pass.now"
cd F && tools/rig-guard.sh post "$(cat "$B/guard.cam")"
```

Check the PASS line shape against the log at Task 1 and adjust the `grep -o` once, the same way for baseline and later runs.

**The Quartz self-test run** (Tasks 1, 6–9). `M` is `facet-selftest` or `prism-selftest`, one marker per launch; `<run>` is A, C, F, U or H. Call 1, builds (timeout 600000):

```bash
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" $QB ./dev.sh
cd C && $QB ./deploy.sh ML
cd Q && FACET_ROOT=F FORCE=1 $QB tools/update-facet.sh && PRISMLIB_ROOT=P DEV=1 $QB tools/update-prismlib.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && $QB scripts/build.sh Debug ML
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
```

Call 2: the guard's wait. Call 3, the run (timeout 400000):

```bash
cd F && WAIT_GAME=0 tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre) && echo "$GUARD" > "$B/guard.<run>-$M"
KEEP='KeyViewerLayout.json|PlayCount.json|CalibrationTimings.json|layout.json|keycounts.txt'
snap() { (cd "$D" && find . -path ./Runtime -prune -o -type f \( -name '*.json' -o -name '*.xml' -o -name '*.txt' \) -print \
  | grep -Ev "/($KEEP)\$" | sort | while IFS= read -r f; do md5 -r "$f"; done); }
snap > "$B/<run>-$M.files.before"
cut -d' ' -f2- "$B/<run>-$M.files.before" | tar -czf "$B/<run>-$M.files.tgz" -C "$D" -T -
# runs C, F, U, H: record md5s, then the move-aside or swap (see "Runs"); U, H: also N=$(wc -l < "$CAMLOG")
rm -f "$D/$M.log"; touch "$D/$M"; open steam://rungameid/977950
# poll every 10 s, up to 300 s, for DONE in "$D/$M.log"; then wait up to 60 s for `pgrep -x ADanceOfFireAndIce` to find nothing
grep -E '^(MODE|FAIL|INFO|DONE)' "$D/$M.log"; rm -f "$D/$M"
grep '^PASS ' "$D/$M.log" | sed 's/ - .*//' | sort > "$B/<run>-$M.pass.now"
# runs C, F, U, H: put everything back and compare md5s
cd F && tools/rig-guard.sh post "$(cat "$B/guard.<run>-$M")"
snap > "$B/<run>-$M.files.after"; diff "$B/<run>-$M.files.before" "$B/<run>-$M.files.after"   # expected: nothing
```

If the `diff` prints anything, extract each changed or deleted file from the `.tgz` back into D, move each new file into `$B/created-<run>-$M/`, and report every path: the step fails. If the game is still running when call 3 ends, return NEEDS_CONTEXT with its pid and run the `post` line in the next call once it is gone.

**Runs:**
- **A:** the rig as it is: Quartz beside Topaz, Sapphire and CamDisplay. CamDisplay holds the `LayoutEditor` claim here, so it hosts the editor.
- **C:** Quartz alone, so Quartz hosts. Record `md5 -r` of every file first, then move into `$B/aside-<run>/` whatever of these exists: `$G/Mods/CamDisplay.dll`, `$G/Mods/PrismLib/`; `$G/UMMMods/{Topaz,Sapphire,LayoutProbe,Facet,PrismLib}`; `$G/UserLibs/{PrismLib.UI.dll,Facet.0.1.dll,Facet.0.2.dll}`. Leave `$G/UMMMods/unused/` alone. After the run, remove the `Mods/PrismLib/` the bundle created, move everything back, and compare md5s: every line identical.
- **F:** run C, plus `$D/Runtime/versions/<current>/PrismLib.UI.dll` replaced by `$B/old-ui/PrismLib.UI.dll` (the suite shell, no filter). `<current>` is the version `$D/Runtime/state.json` names.
- **U:** run A, plus every `PrismLib.UI.dll` copy replaced by `$B/old-ui/PrismLib.UI.dll`: those in `$G/UMMMods/*/` (not `unused/`), `$G/UserLibs/PrismLib.UI.dll` and `$D/Runtime/versions/<current>/PrismLib.UI.dll`. CamDisplay then hosts on an older PrismLib.UI.
- **H:** run A, plus each shared `PrismLib.dll` (`$G/Mods/PrismLib/PrismLib.dll`, `$G/UMMMods/PrismLib/PrismLib.dll`, whichever exist) replaced by `$B/old-lib/PrismLib.dll`. The prism-selftest's first filter line, `INFO filter: lib=<path> request=<yes|no> ui=<yes|no> host=<id>`, must say `request=no`; otherwise the swap did not take: return NEEDS_CONTEXT.
- **Logs.** Quartz's is `$G/MelonLoader/Latest.log`, rewritten at each launch. `CAMLOG="$G/UserData/CamDisplay/CamDisplayLog.txt"` only grows, so a launch's lines are `tail -n +$((N+1)) "$CAMLOG"`.
- If Quartz's loader refuses or replaces a swapped file (its log says so), return NEEDS_CONTEXT instead of working around it.
- **Order for C, F, U, H:** build (call 1); then in call 3: record md5s, move aside or swap, launch at once; once the game has exited, put every file back and compare md5s; `rig-guard post`.

## File structure

```
P/PrismLib/Layout.cs                               modified  RequestOpen(owner), RequestedOwner                  Task 2
P/tools/PrismLibTest.cs                            modified  "layout" lines (2); "layout math" lines (3)       Tasks 2, 3
P/PrismLib.UI/Toolkit/LayoutEditor.Filter.cs       new       Filter, the tab bar, Movable                       Task 3
P/PrismLib.UI/Toolkit/LayoutEditor.cs              modified  two partial hooks; StackAt and Place read Movable  Task 3
P/PrismLib.UI/Toolkit/LayoutMath.cs                modified  FilterTabs, Movable                                Task 3
P/PrismLib.UI/PrismLib.UI.csproj                   modified  one Compile line                                   Task 3
P/tools/LayoutProbe/AutoTest.Filter.cs             new       FilterChecks()                                     Task 3
P/tools/LayoutProbe/{LayoutProbe.cs,AutoTest.cs,build.sh}    modified  B's owner; the section; the mcs line     Task 3
C/CamDisplay/Util/PrismBridge.cs                   modified  presets CamDisplay; reads RequestedOwner            Task 4
C/CamDisplay/Dev/SelfTest.cs                       modified  "opens on CamDisplay's tab"                        Task 4
Q/Quartz/Prism/PrismRules.cs                       modified  ShortcutTrip, HotkeyRoute, TripStep, ShortcutKeys  Task 5
Q/Quartz.Tests/Core/PrismRulesTests.cs, Q/Quartz.Tests/Program.cs   modified                                    Task 5
Q/Quartz/Prism/PrismBridge.Layout.cs               modified  filter probes and door; presets; CloseLayoutEditor Tasks 6, 8
Q/Quartz/Prism/PrismBridge.cs                      modified  ProbeFilter in Register; debug field               Task 6
Q/Quartz/Prism/QuartzLayout.cs                     modified  Open(all, owner) sets Filter; Close                Tasks 6, 8
Q/Quartz/UI/LayoutEditorProbe.cs                   modified  every editor document; ShownRoot; Forget          Task 6
Q/Quartz/Prism/PrismSelfTestChecks.Filter.cs, Q/Quartz/Prism/PrismSelfTest.cs   new / modified                  Tasks 6, 8
Q/Quartz/UI/FacetUi/QuartzShortcut.cs              new       the shortcut window                                Tasks 7, 8
Q/Quartz/UI/FacetUi/FacetBridge.cs                 modified  OpenShortcut, HideShortcut, ShortcutVisible        Task 7
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.Shortcut.cs new      the window's checks                                Task 7
Q/Quartz/UI/LayoutHotkey.cs                        new       the hotkey's glue and the way back                 Task 8
Q/Quartz/UI/UICore.Visibility.cs                   modified  Tick call; the press; ToggleHotkeyAllowed          Task 8
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.AltK.cs    new       the real-key checks                                Task 8
Q/Quartz/UI/FacetUi/FacetSelfTestChecks{.cs,.HandOff.cs}   modified  section calls; ForceHub                   Tasks 7, 8
Q/stubs/, Q/agents/project.md                      modified                                                     Tasks 6, 9
```

## Topaz (postponed)

The user postponed Topaz's suite menu (2026-11-15), so this plan owes plan 15 nothing. When it resumes, a Topaz opener calls `Layout.RequestOpen("Topaz")` behind the same probe as Task 4 and gets its own tab; Topaz holds no `LayoutEditor` claim, so it needs nothing else.

---

### Task 1: Baselines before any change

**Files:**
- No repository file. It writes `$B/` only.

**Interfaces:**
- Produces: `$B/heads.txt`; `$B/old-ui/PrismLib.UI.dll` and `$B/old-lib/PrismLib.dll`, with `md5.txt` in each; `$B/probe.pass`; `$B/cam.pass`; `$B/A-facet-selftest.pass`, `$B/A-prism-selftest.pass`, `$B/C-facet-selftest.pass`, `$B/C-prism-selftest.pass`; `$B/done.txt` (every `DONE`, `MODE` and `[perf]` line); the Quartz offline test count.

- [ ] **Step 1: Record where everything stands.**
  - `mkdir -p "$B/old-ui" "$B/old-lib"`.
  - `for r in R F P C Q; do echo "$r $(git -C <path> rev-parse --short HEAD)"; done > "$B/heads.txt"`. Expected: the heads under "Where things stand"; a later head is fine, a missing commit is not.
  - Plans 16 and 17 have landed: `grep -l "class QuartzSuite" Q/Quartz/UI/FacetUi/QuartzSuite.cs`, `grep -l "class KvEditorDoor" Q/Quartz/UI/FacetUi/KeyViewerEditor/KvEditorDoor.cs` and `grep -l "class SuiteShell" P/PrismLib.UI/Toolkit/SuiteShell.cs` each print the file. Otherwise NEEDS_CONTEXT.
  - Nothing of this plan exists yet: `grep -c Filter P/PrismLib.UI/Toolkit/LayoutEditor*.cs` prints `0` for every file, and `grep -c "RequestedOwner" P/PrismLib/Layout.cs` prints `0`.
- [ ] **Step 2: Keep the older libraries.**
  - The guard's wait, then `cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" $QB ./dev.sh`. Expected: `ALL PASS`.
  - `cp PrismLib.UI/bin/Release/PrismLib.UI.dll "$B/old-ui/" && cp PrismLib/bin/Release/PrismLib.dll "$B/old-lib/"`. Write `md5 -r` of each into its folder's `md5.txt`.
  - `grep -c RequestedOwner "$B/old-lib/PrismLib.dll"` prints `0`; `grep -c SuiteShell "$B/old-ui/PrismLib.UI.dll"` prints a non-zero count: this copy has the shell but not the filter (Step 1 showed the source has no `Filter`).
- [ ] **Step 3: Probe baseline.** The probe run. Expected: `AUTOTEST DONE pass=N fail=0`. Then `mv "$B/probe.pass.now" "$B/probe.pass"`.
- [ ] **Step 4: CamDisplay baseline.** The CamDisplay self-test run. Expected: `SELFTEST DONE pass=N fail=0`. `mv "$B/cam.pass.now" "$B/cam.pass"`.
- [ ] **Step 5: Quartz baselines.**
  - `cd Q && $QB scripts/test.sh`, and note the count.
  - Run A and then run C, each with `facet-selftest` and with `prism-selftest`. Save each list as `$B/<run>-<marker>.pass`, not `.pass.now`, and append every `MODE`, `DONE` and `[perf]` line to `$B/done.txt`.
  - Expected: `fail=0` everywhere. A baseline FAIL is not this plan's to fix: return NEEDS_CONTEXT with the line.
- [ ] **Step 6: No commit.** Report the counts and the md5s.

### Task 2: The requested owner (PrismLib.dll)

**Files:**
- Modify: `P/PrismLib/Layout.cs` (`RequestOpen` is line 79 at P's head), `P/tools/PrismLibTest.cs` ("layout" section, right after the `RequestOpen raises OpenRequested` line, 301–302).

**Interfaces:**
- Consumes: `Layout.OpenRequested`, `Raise`.
- Produces:

```csharp
namespace PrismLib {
    public static class Layout {   // added
        /// The owner the request being raised named, or null for every mod's elements. A host reads it inside its
        /// OpenRequested handler and opens the editor on that owner's tab.
        public static string RequestedOwner { get; private set; }
        /// Asks the editor's host to open it on `owner`'s tab (null: All).
        public static void RequestOpen(string owner) { RequestedOwner = owner; Raise(OpenRequested); }
        public static void RequestOpen() => RequestOpen(null);   // signature kept: older mods call it
    }
}
```

- [ ] **Step 1: Write the failing test** after line 302:

```csharp
string seen = "unset"; Action look = () => seen = Layout.RequestedOwner; Layout.OpenRequested += look;
Layout.RequestOpen("Sapphire");
Check(seen == "Sapphire", "a request names the owner the host reads while it is raised");
Layout.RequestOpen();
Check(seen == null, "a request naming no owner reads as null (All)");
Layout.OpenRequested -= look;
```

- [ ] **Step 2: Run it.** The guard's wait, then `cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" $QB ./dev.sh`. Expected: FAIL: the test does not compile (`RequestedOwner` is not defined).
- [ ] **Step 3: Implement** the Interfaces above. Update `Layout`'s class comment: a request may name the owner whose tab the editor opens on.
- [ ] **Step 4: Run again.** Same command. Expected: `ALL PASS`, with the two new lines.
- [ ] **Step 5: Commit** in P: `feat: let a layout editor request name the mod it is for` (`PrismLib/Layout.cs`, `tools/PrismLibTest.cs`).

### Task 3: The mod filter on the shared editor (PrismLib.UI)

**Files:**
- Create: `P/PrismLib.UI/Toolkit/LayoutEditor.Filter.cs`; `P/tools/LayoutProbe/AutoTest.Filter.cs`.
- Modify:
  - `P/PrismLib.UI/Toolkit/LayoutEditor.cs`:
    - declare `partial void BuildFilter(); partial void ReloadFilter();` beside the other hooks (lines 355–361) and call `BuildFilter()` right after `BuildExtras()` in `Build` (line 154), `ReloadFilter()` in `Reload` right before `Tick()` (line 91);
    - `Reload`'s lone-target select (line 90) becomes `if (_selected == null && _all.Count == 1 && Movable(_all[0]))`;
    - `StackAt` (227–239) skips `!Movable(f)`; `Place` (197–224) sets `f.Box.style.opacity` and `f.Tag.style.opacity` to `Movable(f) ? 1f : 0.35f`.
  - `P/PrismLib.UI/Toolkit/LayoutMath.cs`; `P/PrismLib.UI/PrismLib.UI.csproj` (one `Compile Include`); `P/tools/PrismLibTest.cs` ("layout math", from line 308);
  - `P/tools/LayoutProbe/LayoutProbe.cs`: box B's `Owner` (line 120) becomes `AutoTest.BOwner ?? "LayoutProbe"`;
  - `P/tools/LayoutProbe/AutoTest.cs`: `internal static string BOwner;` beside `CThrows` (line 18), and `yield return FilterChecks();` right after `SuiteHubChecks()` (line 403), before the `AUTOTEST DONE` line;
  - `P/tools/LayoutProbe/build.sh`: `AutoTest.Filter.cs` on the `mcs` line (line 17).

**Interfaces:**
- Consumes: PrismLib.UI's `Tabs` (`Tabs(VisualElement parent, Action<int> onSelect)`, `Element`, `Rebuild(IEnumerable<string>)`, `Select(int)`, which keeps the selection by name across a rebuild), `Ui.Log`, the frame list `_all` and `_selected`.
- Produces:

```csharp
namespace PrismLib.UI.Toolkit {
    public sealed partial class LayoutEditor {
        /// The mod whose elements can be moved; null is All. The others are dimmed and ignore the pointer.
        /// Set it before showing the editor; the tab bar follows, and a player's click on a tab sets it.
        public string Filter { get; set; }
    }
    internal static class LayoutMath {   // added; BCL only
        /// The bar's owners after "All": each distinct owner in first-seen order, then filter if it is none of them.
        public static List<string> FilterTabs(IEnumerable<string> owners, string filter);
        /// A target of `owner` can be moved under `filter`.
        public static bool Movable(string owner, string filter);   // filter == null || owner == filter
    }
}
```

- **Elements:** the bar `layout-filter` (top centre, 12 panel units below the top, `PickingMode.Ignore` itself, its tab buttons pickable), its `userData` the current `Filter`.
- **Rules.**
  - `ReloadFilter` rebuilds the tab names from `_all`'s owners through `FilterTabs`, with "All" first, then selects `Filter`'s index (0 for null). After rebuilding the tabs it sets `_selected = null` and calls `SelectionChanged()` when `_selected != null && !Movable(_selected)`: `Reload` keeps the earlier selection by key, so without this a dimmed frame could stay selected, its grips and inspector still able to move it.
  - A tab click sets `Filter` (index 0: null). Setting `Filter` writes `userData`, selects the tab, and clears `_selected` (calling `SelectionChanged()`) when the selected frame is not `Movable`.
  - A `Filter` set while the editor is hidden takes effect on the next show (`Visible = true` runs `Reload`).
  - A throw inside `BuildFilter` or `ReloadFilter` hides the bar, sets `Filter` to null and logs `LayoutEditor: filter off <message>` once (`_reported` key `filter`); the editor still opens, as today.
- [ ] **Step 1: Write the failing offline lines** in "layout math":

```csharp
Check(string.Join(",", LayoutMath.FilterTabs(new[] { "Quartz", "CamDisplay", "Quartz" }, null).ToArray()) == "Quartz,CamDisplay",
      "the filter's tabs are each owner once, in first-seen order");
Check(string.Join(",", LayoutMath.FilterTabs(new[] { "CamDisplay" }, "Quartz").ToArray()) == "CamDisplay,Quartz",
      "a filter naming an owner with no target keeps its tab, last");
Check(LayoutMath.Movable("Quartz", null) && LayoutMath.Movable("Quartz", "Quartz") && !LayoutMath.Movable("CamDisplay", "Quartz"),
      "All moves everything; a tab moves only its owner's elements");
```

- [ ] **Step 2: Write the failing probe section** `FilterChecks()` in `AutoTest.Filter.cs`. It saves and restores every box's centre and `Editor.Filter`, sets `BOwner = "Gamma"` and `Editor.Reload()` at its start, puts `BOwner = null` back and `Editor.Reload()` at its end, and leaves the editor hidden. Clicks use the existing `Click(Vector2)` and `Drag(from, to)`; `Ctr(box)` gives a box's centre.
  - `filter: the editor opens on All by default` (holds before the change too: a regression guard): open the editor, wait 3 frames; `Editor.Filter == null`, and `Click(Ctr(B))` then dragging B moves B (a press on an unselected frame only selects it, as the existing checks show).
  - `filter: the bar lists All, then each owner once`: the `layout-filter` bar's tab texts are `All`, `LayoutProbe`, `Gamma`.
  - `filter: a preset filter opens on that owner's tab`: hide, `Editor.Filter = "Gamma"`, show, 3 frames: `layout-filter`'s `userData` is `"Gamma"`.
  - `filter: other owners' elements are dimmed`: A's frame resolves `opacity` 0.35 (within 0.01), B's 1.
  - `filter: a dimmed element does not move`: `Drag(Ctr(A), Ctr(A) + (80, 40))`, 3 frames: A's centre is unchanged and nothing is selected.
  - `filter: an element under a dimmed one can still be moved`: move C (owner `LayoutProbe`, dimmed under `Gamma`, drawn last so on top) onto B's centre through its delegate, then `Click(Ctr(B))` and `Drag(Ctr(B), Ctr(B) + (60, 0))`: B moved, C did not. Put C back.
  - `filter: clicking a tab switches the filter`: click the `LayoutProbe` tab: `Editor.Filter == "LayoutProbe"`, `userData` follows, and A's opacity is 1.
  - `filter: switching tabs drops a selection the tab cannot move`: select A (click), then click the `Gamma` tab: no frame is selected (the inspector panel is hidden).
  - `filter: a filter naming an owner with no element keeps its tab`: `Editor.Filter = "Nobody"`, `Reload`: the tabs end with `Nobody`, every frame is dimmed, and nothing moves on a drag.
  - `filter: a lone element of another owner is not selected`: set `OnlyA = true`, `Editor.Filter = "Gamma"`, `Reload`, 3 frames: nothing is selected (the inspector panel is hidden) and `Drag(Ctr(A), Ctr(A) + (60, 0))` leaves A where it was. Restore `OnlyA` and `Reload`.
  - `filter: All moves everything again`: click `All`: `Editor.Filter == null`, every frame's opacity is 1.
- [ ] **Step 3: Run them.** `cd P && $QB ./dev.sh` (with `REPOS`). Expected: FAIL: `LayoutMath.FilterTabs` is not defined. The probe run is not launched while the build is red.
- [ ] **Step 4: Implement** the Interfaces and rules above; add the `Compile Include` line. Extend `LayoutEditor`'s class comment with one sentence on the filter.
- [ ] **Step 5: Run again.**
  - `./dev.sh`. Expected: `ALL PASS`.
  - The probe run. Expected: `AUTOTEST DONE pass=N fail=0`, every `filter:` line PASS, and `comm -23 "$B/probe.pass" "$B/probe.pass.now"` prints nothing (with `Filter` null every earlier check behaves as before, the bar included).
- [ ] **Step 6: Commit** in P:
  - `feat: filter the shared layout editor by mod with a tab bar` (`LayoutEditor.Filter.cs`, `LayoutEditor.cs`, `LayoutMath.cs`, `PrismLib.UI.csproj`, `tools/PrismLibTest.cs`);
  - `test: check the layout editor's mod filter in LayoutProbe` (`tools/LayoutProbe/*` minus the built DLL).

### Task 4: CamDisplay opens the editor on its own tab

**Files:**
- Modify: `C/CamDisplay/Util/PrismBridge.cs` (`Wire` 44–62, `OpenLayoutEditor` 148–152, `RequestOpenShared` 154–155, `OpenEditor` 157–167); `C/CamDisplay/Dev/SelfTest.cs` (after `the layout editor opens`, line 284).

**Interfaces:**
- Consumes: Task 2 (`Layout.RequestOpen(string)`, `Layout.RequestedOwner`); Task 3 (`LayoutEditor.Filter`).
- Produces (all private; the `…Impl` and probe methods NoInlining):

```csharp
private static bool _filterLogged;                         // the "layout filter off" line was written
private static void FilterOffLog(string why);              // "layout filter off: <why>" through Log.Info, once per run
private static bool FilterUi();                            // typeof(LayoutEditor).GetProperty("Filter") != null
private static void SetFilterImpl(LayoutEditor e, string owner);   // e.Filter = owner
private static bool RequestFor();                          // typeof(PrismLib.Layout).GetMethod("RequestOpen", new[] { typeof(string) }) != null
private static void RequestOpenForImpl(string owner);      // PrismLib.Layout.RequestOpen(owner)
private static string RequestedOwnerImpl();                // PrismLib.Layout.RequestedOwner
private static string HostFocus();                         // RequestFor() ? RequestedOwnerImpl() : null, in a try; a miss or throw logs once
private static void OpenEditor(bool all, string focus);    // was OpenEditor(bool all)
```

- **Rules.**
  - `OpenLayoutEditor()`: with another host, `RequestOpenShared()`; otherwise `OpenEditor(Available, "CamDisplay")`.
  - `RequestOpenShared()`: in a try, `RequestFor()` → `RequestOpenForImpl("CamDisplay")` and return; a miss logs `this PrismLib has no Layout.RequestOpen(owner)` once; a throw logs its message once; then `PrismLib.Layout.RequestOpen()`.
  - `Wire`'s handler becomes `() => { if (_editorClaim != null && PrismLib.Claims.OwnerOf(PrismLib.StateKey.LayoutEditor) == "CamDisplay") OpenEditor(true, HostFocus()); }`, still inside the NoInlining `Wire` lambda: `_editorClaim` stays non-null after `Claims.ReleaseAll` (Quartz's self-test hands the claim to Quartz that way), and a stale handler would open a second editor beside Quartz's.
  - `OpenEditor(all, focus)`: after the editor exists and before `Visible = true`, in a try: `FilterUi()` → `SetFilterImpl(_editor, focus)`; a miss logs `this PrismLib.UI has no LayoutEditor.Filter` once; a throw logs once.
  - `_filterLogged` survives `Reactivate`, so a re-wire adds no second line.
- [ ] **Step 1: Write the failing check** in `SelfTest.cs` right after `Check(PrismBridge.EditorOpen, "the layout editor opens")`: find the displayed `UIDocument` named `PrismLayoutEditor` (`FindObjectsByType<UIDocument>`, the one whose root's resolved `display` is not `None`), then `Check(filter == "CamDisplay", "the layout editor opens on CamDisplay's tab", filter ?? "null")` where `filter` is `root.Q("layout-filter")?.userData as string`. It names no PrismLib type, so it works whichever mod hosts.
- [ ] **Step 2: Run it.** The CamDisplay self-test run (P's libraries from Task 3 are installed by its `dev.sh`; this check fails on the old opener). Expected: `FAIL … the layout editor opens on CamDisplay's tab` (filter null: CamDisplay hosts and sets no filter).
- [ ] **Step 3: Implement** the rules above. Update the bridge's class comment: the filter members are newer than the floor and sit behind the probes.
- [ ] **Step 4: Build and offline.**
  - For `T` in `ML UMM`: `$QB xbuild CamDisplay/CamDisplay.csproj /p:Configuration=Release /p:LoaderTarget=$T /p:GameRoot="$G"`. Expected: 0 errors, 0 warnings.
  - `$QB tools/test.sh` passes.
- [ ] **Step 5: check-bridge** with P's tool on `C/CamDisplay/bin/umm/Release/CamDisplayUmm.dll`:
  - `CamDisplay.PrismBridge Init Tick TickAnim OpenLayoutEditor Shutdown CamTarget ToggleSettings RefreshSettings`, normal mode only, on `bin/umm/Release` where `PrismLib.UI.dll` sits beside the mod. Expected: `OK`. No `NO_UI=1` run: CamDisplay fails it by design (its bridge holds PrismLib.UI fields; skill `prismlib-bridge`).
  - Older libraries beside it: `W=$(mktemp -d) && cp <dll> "$B/old-ui/PrismLib.UI.dll" "$W/"`, then `./tools/check-bridge.sh "$W/CamDisplayUmm.dll" CamDisplay.PrismBridge Init OpenLayoutEditor Shutdown`, normal mode. Expected: `OK`. In-game old copies are runs U and H (Task 9).
- [ ] **Step 6: Run again.** The CamDisplay self-test run. Expected: `SELFTEST DONE … fail=0`, the new check PASS, `comm -23 "$B/cam.pass" "$B/cam.pass.now"` prints nothing, and no `layout filter off` line.
- [ ] **Step 7: Commit** in C: `feat: open the shared layout editor on CamDisplay's tab` (`CamDisplay/Util/PrismBridge.cs`), then `test: check the layout editor opens on CamDisplay's tab` (`CamDisplay/Dev/SelfTest.cs`).

### Task 5: The hotkey's rules (Quartz, offline)

**Files:**
- Modify: `Q/Quartz/Prism/PrismRules.cs`, `Q/Quartz.Tests/Core/PrismRulesTests.cs`, `Q/Quartz.Tests/Program.cs` (three rows right after `TestLayoutSession`, line 222).

**Interfaces:**
- Produces (in `PrismRules`, every flavour):

```csharp
/// <summary>The shortcut menu's buttons, in order: their Lang keys.</summary>
public static readonly string[] ShortcutKeys = ["SETTINGS", "MENU_EDIT_LAYOUT", "CLOSE"];
public enum HotkeyRoute { Toggle, Shortcut, HideShortcut, CloseEditor, Ignore }
public enum TripStep { None, Back, BackLate }
/// <summary>The menu hotkey with the new menu on: what a press does, and the way back from the editor the shortcut menu opened.</summary>
public sealed class ShortcutTrip {
    public const int WaitFrames = 120;
    public bool Requested { get; }   // Edit layout asked for the editor; not on screen yet
    public bool Ours { get; }        // the session on screen is the one Edit layout opened
    public bool Busy { get; }        // Requested || Ours
    public HotkeyRoute Route(bool door, bool shortcutShown, bool sessionOpen, bool editorShown, bool menuShowing);   // reads only
    public void Request();           // Requested, its wait from 0
    public void Cancel();            // Requested and Ours off: nothing comes back
    public TripStep Step(bool showing);   // once per frame; showing = a session is open or an editor shows
}
```

- **`Route`, first match wins:**
  1. `shortcutShown`: `HideShortcut`.
  2. `sessionOpen || editorShown`: `Ours && editorShown ? CloseEditor : Ignore`.
  3. `Requested`: `Ignore`.
  4. `!door || menuShowing`: `Toggle`.
  5. Otherwise `Shortcut`.
- **`Step`:**
  1. `Requested`: with `showing`, it becomes `Ours` and is no longer `Requested` (`None`); otherwise on the `WaitFrames`th frame without it, `Requested` turns off and it returns `BackLate`; else `None`.
  2. `Ours`: without `showing`, `Ours` turns off and it returns `Back`; else `None`.
  3. Otherwise `None`.
- [ ] **Step 1: Write the failing tests**, registered as `("The menu hotkey's route with the new menu on", PrismRulesTests.TestShortcutRoute)`, `("Edit layout's way back to the shortcut menu waits for the session to end", PrismRulesTests.TestShortcutTrip)` and `("The shortcut menu's labels have Lang keys in both languages", PrismRulesTests.TestShortcutKeysInLang)`. With `using static Quartz.Prism.PrismRules;` for the enums:

```csharp
public static void TestShortcutRoute() {
    var t = new PrismRules.ShortcutTrip();
    Assert(t.Route(true, false, false, false, false) == HotkeyRoute.Shortcut, "door open, nothing showing: the shortcut menu");
    Assert(t.Route(false, false, false, false, false) == HotkeyRoute.Toggle, "door shut: the hub, as before");
    Assert(t.Route(true, false, false, false, true) == HotkeyRoute.Toggle, "a menu showing: the hotkey closes it, as before");
    Assert(t.Route(true, true, false, false, false) == HotkeyRoute.HideShortcut && t.Route(false, true, false, false, false) == HotkeyRoute.HideShortcut,
        "over the shortcut menu, door open or not: it closes");
    Assert(t.Route(true, false, true, true, false) == HotkeyRoute.Ignore && t.Route(true, false, true, false, false) == HotkeyRoute.Ignore,
        "a session the shortcut menu did not open: ignored");
    t.Request();
    Assert(t.Route(true, false, false, false, false) == HotkeyRoute.Ignore, "asked, not on screen yet: ignored");
    t.Step(true);
    Assert(t.Ours && t.Route(true, false, true, true, false) == HotkeyRoute.CloseEditor, "its own editor on screen: closed");
    Assert(t.Route(true, false, true, false, false) == HotkeyRoute.Ignore, "its Grace frames with the editor already hidden: ignored");
}
public static void TestShortcutTrip() {
    var t = new PrismRules.ShortcutTrip();
    Assert(!t.Busy && t.Step(false) == TripStep.None, "idle: nothing");
    t.Request();
    Assert(t.Step(true) == TripStep.None && t.Ours && !t.Requested, "the editor shows: the session is its own");
    Assert(t.Step(true) == TripStep.None, "still open (or in its Grace frames): no way back yet");
    Assert(t.Step(false) == TripStep.Back && !t.Busy, "on the first frame nothing shows: back to the shortcut menu");
    t.Request(); t.Step(true); t.Cancel();
    Assert(t.Step(false) == TripStep.None && !t.Busy, "cancelled (the hotkey or Close): nothing comes back");
    t.Request();
    for(int i = 1; i < PrismRules.ShortcutTrip.WaitFrames; i++) Assert(t.Step(false) == TripStep.None, "asked: waits");
    Assert(t.Step(false) == TripStep.BackLate && !t.Busy, "an editor that never shows: back late on the 120th frame");
}
public static void TestShortcutKeysInLang() {
    // the Lang folder and blocks as TestPrismWordsMatchLang reads them
    foreach(string key in PrismRules.ShortcutKeys) {
        Assert(!string.IsNullOrEmpty(enBlock.GetProperty(key).GetString()), $"{key}: in en-US");
        Assert(!string.IsNullOrEmpty(koBlock.GetProperty(key).GetString()), $"{key}: in ko-KR");
    }
}
```

- [ ] **Step 2: Run** `cd Q && $QB scripts/test.sh`. Expected: FAIL at build: `ShortcutTrip` is not defined.
- [ ] **Step 3: Implement** the Interfaces and rules in `PrismRules.cs`, with doc comments in its house style (it stays ≤ 500 lines).
- [ ] **Step 4: Run again.** `scripts/test.sh`: PASS, with the baseline count + 3. `python3 scripts/check_conventions.py`: every line `ok:`.
- [ ] **Step 5: Commit** in Q: `feat: add the menu hotkey's shortcut menu rules`.

### Task 6: Quartz opens the editor on its own tab

**Files:**
- Create: `Q/Quartz/Prism/PrismSelfTestChecks.Filter.cs` (`#if DEBUG && !IL2CPP && !QUARTZ_KEYVIEWER`).
- Modify:
  - `Q/Quartz/Prism/PrismBridge.Layout.cs`: `OpenLayoutEditor` (lines 12–27), `RequestLayoutImpl` (81–86), `LayoutRequested` (101–105), `OpenEditorImpl` (63), and the filter door below.
  - `Q/Quartz/Prism/PrismBridge.cs`: `ProbeFilter();` in `Register`'s `ui == 1` block right after `ClaimLayoutImpl()` (line 97); the debug field `new("layout filter", FilterOffReason ?? "on")` beside `suite shell` (line 376).
  - `Q/Quartz/Prism/QuartzLayout.cs`: `Open(bool all, string owner)` (was `Open(bool all)`, lines 79–87) and `SetFilterImpl`.
  - `Q/Quartz/UI/LayoutEditorProbe.cs`: every editor document (below).
  - `Q/Quartz/Prism/PrismSelfTest.cs`: `yield return PrismSelfTestChecks.Filter(check, info);` after `Layout(check, info)` (line 21), before `UiOff(check)`.
  - `Q/stubs/`.

**Interfaces:**
- Consumes: Task 2, Task 3; `PrismBridge.Id` (`"Quartz"`), `LayoutClaimed`, `layoutOff`, `UiAvailable`, `Available`; `PrismSelfTestChecks`' `LayoutHost()`, `HeldBy`, `ReleaseOwner`, `GiveBack`.
- Produces:

```csharp
// PrismBridge (PrismBridge.Layout.cs). Wrappers in every flavour; bodies under #if !IL2CPP && !QUARTZ_KEYVIEWER
internal static bool FilterReady { [NoInlining] get; }   // UiAvailable && !layoutOff && FilterUi && (!Available || HostFilters())
internal static bool FilterUi { get; }                    // the loaded PrismLib.UI has LayoutEditor.Filter (probed once)
internal static bool RequestFor { get; }                  // Available && RequestForImpl(), probed once; the self-test's info line reads it
internal static string FilterOffReason { get; }           // null, "prismlib-ui" or "prismlib": the first miss
#if DEBUG
internal static int FilterOffLogs;                        // lines FilterOff wrote: the old-copy check counts this, not the log ring
#endif
// private: void ProbeFilter() reads FilterUi and, when Available, RequestFor, so a miss is logged at startup;
//          void FilterOff(string reason, string why): once per run, "Quartz's layout filter off (<reason>): <why>";
//          [NoInlining] bool FilterUiImpl() => typeof(LayoutEditor).GetProperty("Filter") != null;
//            a miss: FilterOff("prismlib-ui", "this PrismLib.UI has no LayoutEditor.Filter; the menu hotkey opens the hub");
//          [NoInlining] bool RequestForImpl() => typeof(PrismLib.Layout).GetMethod("RequestOpen", new[] { typeof(string) }) != null;
//            a miss: FilterOff("prismlib", "this PrismLib has no Layout.RequestOpen(owner); with another host the menu hotkey opens the hub");
//          [NoInlining] void RequestOpenForImpl(string owner) => PrismLib.Layout.RequestOpen(owner);
//          [NoInlining] string RequestedOwnerImpl() => PrismLib.Layout.RequestedOwner;
//          [NoInlining] bool HostFiltersImpl(): LayoutClaimed || Claims.OwnerOf(LayoutEditor) == null || RequestFor;
//          [NoInlining] void OpenEditorImpl(bool all, string owner) => QuartzLayout.Open(all, owner).
// QuartzLayout
internal static void Open(bool all, string owner);   // as before, then: if(PrismBridge.FilterUi) try SetFilterImpl(editor, owner), before Visible = true
[NoInlining] private static void SetFilterImpl(LayoutEditor e, string owner);   // e.Filter = owner
// LayoutEditorProbe (Quartz/UI/LayoutEditorProbe.cs, #if !IL2CPP as now)
internal static bool Shown();               // any kept PrismLayoutEditor root is displayed
internal static VisualElement ShownRoot();  // that root, or null
internal static void Forget();              // the next calls rescan, until one finds a displayed root or 10 frames have passed
```

- **Openers.**
  - `OpenLayoutEditor()`: as now, but the request goes `RequestFor ? RequestOpenForImpl(Id) : PrismLib.Layout.RequestOpen()` (the latter stays in `RequestLayoutImpl`; the former in its own helper), and Quartz's own editor opens with `OpenEditorImpl(Available, Id)`.
  - `LayoutRequested()`: `OpenEditorImpl(true, Available && RequestFor ? RequestedOwnerImpl() : null)`, the read in a try that logs once and passes null.
  - `OpenLayoutEditor()`, `LayoutRequested()` and a `QuartzLayout.Open` that builds a new `LayoutEditor` each call `LayoutEditorProbe.Forget()` (inside their `#if !IL2CPP && !QUARTZ_KEYVIEWER` bodies), so a host that builds its document after the probe's first scan is found.
  - Every probe and new call sits in a try; a throw calls `FilterOff` with the reason of the library it names, and the editor still opens (on All).
- **`LayoutEditorProbe`.** It keeps a list of every `UIDocument` root named `PrismLayoutEditor`. It rescans when the list is empty, when a kept root has lost its panel, and on each call after `Forget()` until a displayed root is found or 10 frames have passed; otherwise it reads the kept roots only. `Shown()` is true when any kept root's `display` is not `None`.
- [ ] **Step 1: Re-read** `PrismBridge.Layout.cs`, `QuartzLayout.cs`, `LayoutEditorProbe.cs` and `PrismSelfTestChecks.Layout.cs` at HEAD.
- [ ] **Step 2: Write the failing checks** in `PrismSelfTestChecks.Filter.cs` as `internal static IEnumerator Filter(Action<string, bool, string> check, Action<string> info)`. PrismLib types are named only in NoInlining helpers of this file, as in `PrismSelfTestChecks.Layout.cs`; the filter is read as `LayoutEditorProbe.ShownRoot()?.Q("layout-filter")?.userData as string`.
  - **First:** `info($"filter: lib={typeof(PrismLib.Prism).Assembly.Location} request={(PrismBridge.RequestFor ? "yes" : "no")} ui={(PrismBridge.FilterUi ? "yes" : "no")} host={LayoutHost()}")` through a NoInlining helper.
  - **Old-copy branch** (`!PrismBridge.FilterReady && PrismBridge.FilterOffReason != null`). It changes no setting:
    - `filter: an older PrismLib leaves the filter off with one log line`: `PrismBridge.FilterOffLogs == 1`; report the reason with `info`.
    - `filter: the editor still opens without the filter`: `PrismBridge.OpenLayoutEditor()`, wait 5 frames: `LayoutEditorProbe.Shown()`. Close it once with `Ui.CloseTop()`, wait 5 frames.
    - Then `yield break`.
  - **Per host:** for the current holder, then for Quartz (release and restore the holder as `Layout`'s tail does, `PrismSelfTestChecks.Layout.cs` lines 239–254, "Quartz hosts the shared editor once its holder lets go": `HeldBy`, `ReleaseOwner`, wait ≤ 1.5 s for Quartz's retry, `GiveBack`; when Quartz already holds the claim, run once). `<host>` is `LayoutHost()`. Each pass reads the filter only after its opener's `Forget` and the 5-frame wait. On the Quartz pass, after each request (steps 1, 3 and 4), `filter (Quartz): one editor shows`: exactly one kept `PrismLayoutEditor` root is displayed. "Close" below means: call `Ui.CloseTop()` once per frame, up to 10 frames, until `!LayoutEditorProbe.Shown()`. Each pass:
    1. `PrismBridge.OpenLayoutEditor()`, wait 5 frames. `filter (<host>): Quartz's opener starts the editor on Quartz`: the filter reads `"Quartz"`.
    2. `filter (<host>): the bar lists All and Quartz`: the bar's `Button` texts start with `All` and include `Quartz`. Close, wait 5 frames.
    3. Register `FilterProbe` (`PrismLib.Prism.Register("FilterProbe", new Version(0, 0, 1))`) and describe one target for it whose box is `{Screen.width * 0.5f, Screen.height * 0.5f, 40, 40}` and whose `MoveTo` records nothing (NoInlining helper). Then `PrismLib.Layout.RequestOpen("FilterProbe")`, wait 5 frames. `filter (<host>): a request naming a mod starts the editor on it`: the filter reads `"FilterProbe"`. Close, wait 5 frames.
    4. `PrismLib.Layout.RequestOpen()`, wait 5 frames. `filter (<host>): a request naming no mod starts it on All`: the filter reads null. Close, wait 5 frames, then `PrismLib.Layout.Unregister("FilterProbe")` (it stays in PrismLib's mod list for the run, with nothing described).
  - **Two hosts' documents:** on the Quartz pass only, after step 1: `filter: the probe follows the host that shows the editor`: `LayoutEditorProbe.Shown() == QuartzLayout.Visible`, with the other host's hidden editor still alive (run A; in run C it holds trivially).
  - After the section, poll up to 10 frames: `filter: the editor is closed after the section` (`!LayoutEditorProbe.Shown()`).
- [ ] **Step 3: Run** the self-test run, A, `prism-selftest`. Expected: FAIL. The Quartz build fails (`PrismBridge.FilterReady` is not defined) and the game is not launched; run the `post` line anyway: every md5 identical.
- [ ] **Step 4: Implement** the Interfaces and rules above.
- [ ] **Step 5: Regenerate stubs** per Global Constraints. Expected: the three entries listed there appear; restore every other hunk from HEAD. Commit `stubs/` alone: `chore: regenerate stubs for the layout editor's mod filter`.
- [ ] **Step 6: Offline.**
  - `scripts/test.sh`, `python3 scripts/check_conventions.py` and the Quartz build set. Expected: pass, all `ok:`, `0 Warning(s)`.
  - `grep -rnE "RequestOpen\(\s*[^)]|RequestedOwner|[eE]ditor\)?\.Filter\b|GetProperty\(\"Filter\"\)" Quartz --include='*.cs'` (narrowed to the new members: a plain `\.Filter\b` already hits `QuartzShell.Nav.Filter` and the KeyViewer CSS files at HEAD): every hit is in `PrismBridge.Layout.cs`, `QuartzLayout.cs` or `PrismSelfTestChecks.Filter.cs`, and each naming a new member is inside a NoInlining helper.
  - **Older PrismLib.UI:** `W=$(mktemp -d) && cp Q/Quartz/bin/Release/netstandard2.1/Quartz.dll "$B/old-ui/PrismLib.UI.dll" "$W/"`, then `cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.Prism.QuartzLayout Open Tick Reload Shutdown`. Expected: `OK`.
- [ ] **Step 7: In game.** Run A, then run C, each with `prism-selftest` and then `facet-selftest`. Expected: `fail=0`; every `filter` check passes (host CamDisplay in A, Quartz in C); the `comm -23` parity against each baseline prints nothing; `Latest.log` has no `layout filter off` line.
- [ ] **Step 8: Commit** in Q, after Step 5's stub commit:
  - `feat: open the shared layout editor on Quartz's tab` (`PrismBridge.Layout.cs`, `PrismBridge.cs`, `QuartzLayout.cs`, `LayoutEditorProbe.cs`);
  - `test: check the layout editor's mod filter from Quartz` (`PrismSelfTestChecks.Filter.cs`, `PrismSelfTest.cs`).

### Task 7: The Quartz shortcut menu window

**Files:**
- Create:
  - `Q/Quartz/UI/FacetUi/QuartzShortcut.cs` (`#if !IL2CPP`; Facet and Unity types only);
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.Shortcut.cs` (`#if DEBUG && !IL2CPP`).
- Modify:
  - `Q/Quartz/UI/FacetUi/FacetBridge.cs`: three wrappers beside `KvSwitcherVisible` (lines 153–190), each with its `…Impl`;
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.cs`: `yield return Shortcut(check, info);` right after `SwitchHandOff(check)` (line 27).

**Interfaces:**
- Consumes: Task 5 (`PrismRules.ShortcutKeys`); Task 6 (`PrismBridge.FilterReady`, `LayoutEditorProbe.ShownRoot`); `QuartzHost.NewSurface`, `QuartzHost.Translate`; `QuartzShell.Open`, `QuartzShell.Surface`; `UICore.Open`; `MenuHandOff.FromHub`; `MainCore.Spr.Get(UISprite.QuartzLogo)`; `MainCore.Conf.BlockInputsWhileMenuOpen`.
- Produces:

```csharp
// QuartzShortcut (Quartz/UI/FacetUi/QuartzShortcut.cs)
internal static class QuartzShortcut {
    internal static bool Visible { get; }   // the surface exists and shows
    internal static void Open();            // builds once, then shows (centred)
    internal static bool Hide();            // true when it was showing
    internal static void Shutdown();        // called from QuartzHost.Shutdown before it disposes its surfaces; drops the reference
}
// FacetBridge, each NoInlining, in the file's shape (state checks, try, Fail):
public static void OpenShortcut();         // Available() → QuartzShortcut.Open()
public static bool HideShortcut();         // state == 1 → QuartzShortcut.Hide()
public static bool ShortcutVisible();      // state == 1 → QuartzShortcut.Visible; never probes, cheap per frame
```

- **The window** (Calls 7): `QuartzHost.NewSurface("QuartzShortcut", Layer.Window)`, `BlocksGameInput = MainCore.Conf.BlockInputsWhileMenuOpen` on each open. A card `quartz-shortcut`, absolutely centred, 240 panel units wide, padded by the theme's gap; inside, in order:
  - `quartz-shortcut-logo`: a `VisualElement` 56 units tall, full width, `backgroundImage = Background.FromSprite(MainCore.Spr.Get(UISprite.QuartzLogo))`, scaled to fit keeping its aspect;
  - `quartz-shortcut-settings`, `quartz-shortcut-layout`, `quartz-shortcut-close`: `Facet.Ui.Btn(card, key, click)` for each of `PrismRules.ShortcutKeys`, full width. The host translates a label as a Lang key, and relabels on a language change.
- **Clicks.**
  - Settings: `Hide()`; `MenuHandOff.FromHub = false`; `QuartzShell.Open()`; if `QuartzShell.Surface?.Visible != true`, `UICore.Open()` (Calls 8).
  - Edit layout: `Hide()`; `PrismBridge.OpenLayoutEditor()` (Task 8 routes this through `LayoutHotkey.EditLayout()`).
  - Close: `Hide()`.
  - Escape: Facet's default hides the surface.
- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.Shortcut.cs` as `private static IEnumerator Shortcut(Action<string, bool, string> check, Action<string> info)`. It opens the window through `FacetBridge.OpenShortcut()` (not the hotkey: Task 8 covers that), waits 3 frames per step, and its `finally` hides the shortcut menu and `QuartzShell`, closes an editor once (`if(LayoutEditorProbe.Shown()) FacetBridge.HandleEscape();`, never a loop; `Ui` here is `Facet.Ui`, which has no `CloseTop`, and PrismLib.UI's `CloseTop` is only Facet's `Input.HandleEscape`), and sets `MenuHandOff.ReturnTo = None`. Buttons are pressed with `Submit`.
  - `shortcut: the window opens and leads with the Quartz logo`: `FacetBridge.ShortcutVisible()`, and the card's first child is `quartz-shortcut-logo` with a non-null background sprite.
  - `shortcut: Settings, Edit layout and Close follow, in Quartz's words`: the next three children are the three named buttons, each with text `QuartzHost.Translate(key)` for its `ShortcutKeys` entry.
  - `shortcut: Settings closes it and opens the new menu`: submit Settings, poll up to 30 frames: `FacetBridge.NewMenuVisible() && !FacetBridge.ShortcutVisible()`. Then `QuartzShell.Hide()`, 3 frames, and `shortcut: closing that menu does not bring the shortcut menu back`: `!FacetBridge.ShortcutVisible()`.
  - `shortcut: Close closes it and opens nothing`: reopen, submit Close: `!FacetBridge.ShortcutVisible() && !UICore.MenuShowing && !LayoutEditorProbe.Shown()`.
  - `shortcut: Escape closes it`: reopen, `FacetBridge.HandleEscape()`: `!FacetBridge.ShortcutVisible()`.
  - When `PrismBridge.FilterReady`: `shortcut: Edit layout closes it and opens the shared layout editor on Quartz's tab`: reopen, submit Edit layout, poll up to 30 frames for `LayoutEditorProbe.Shown()`: the shortcut menu is hidden and the filter reads `"Quartz"`. Close the editor once with `FacetBridge.HandleEscape()`, wait until `!UICore.IsArranging` (≤ 30 frames). Task 8 may switch both calls to `PrismBridge.CloseLayoutEditor()`. Otherwise `info("shortcut: filter off, Edit layout not checked")`.
- [ ] **Step 2: Run** the self-test run, A, `facet-selftest`. Expected: FAIL at build (`FacetBridge.OpenShortcut` is not defined); not launched; `post` anyway.
- [ ] **Step 3: Implement** the Interfaces and rules above. `QuartzShortcut.Shutdown()` is called in `QuartzHost.Shutdown` right beside `QuartzShell.Shutdown()` (`QuartzHost.cs` line 126), before the surfaces are disposed: `FacetBridge.ShutdownImpl` (line 307) only calls `QuartzHost.Shutdown()`, and the Shell self-test calls `QuartzHost.Shutdown()` directly.
- [ ] **Step 4: Offline.** `scripts/test.sh`, `check_conventions.py`, the Quartz build set: pass, `ok:`, `0 Warning(s)`. `grep -n "PrismLib" Quartz/UI/FacetUi/QuartzShortcut.cs` prints nothing.
- [ ] **Step 5: In game.** Run A and run C with `facet-selftest`, then `prism-selftest`. Expected: `fail=0`; every `shortcut:` check passes; parity prints nothing.
- [ ] **Step 6: Commit** in Q: `feat: add Quartz's shortcut menu window` (`QuartzShortcut.cs`, `FacetBridge.cs`), then `test: check Quartz's shortcut menu window` (`FacetSelfTestChecks.Shortcut.cs`, `FacetSelfTestChecks.cs`).

### Task 8: The hotkey's route and the way back

**Files:**
- Create: `Q/Quartz/UI/LayoutHotkey.cs` (every flavour); `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.AltK.cs` (`#if DEBUG && !IL2CPP`).
- Modify:
  - `Q/Quartz/UI/UICore.Visibility.cs`: `LayoutHotkey.Tick();` in `HandleUpdate` right after `KvSwitcherHotkey.Tick();` (line 120); the press block (131–136); `ToggleHotkeyAllowed` (157–158);
  - `Q/Quartz/Prism/PrismBridge.Layout.cs`: `CloseLayoutEditor`;
  - `Q/Quartz/Prism/QuartzLayout.cs`: `Close`;
  - `Q/Quartz/UI/FacetUi/QuartzShortcut.cs`: Edit layout calls `LayoutHotkey.EditLayout()`;
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.HandOff.cs`: `ForceHub` in `SwitchHandOff` (25–57);
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.cs`: `yield return AltK(check);` right after `Shortcut(check, info)`;
  - `Q/Quartz/Prism/PrismSelfTestChecks.Filter.cs`: the old-copy hub line.

**Interfaces:**
- Consumes: Task 5 (`ShortcutTrip`, `HotkeyRoute`, `TripStep`); Task 6 (`PrismBridge.FilterReady`, `LayoutEditorProbe`); Task 7 (`FacetBridge.OpenShortcut/HideShortcut/ShortcutVisible`).
- Produces:

```csharp
// LayoutHotkey (Quartz/UI/LayoutHotkey.cs, every flavour). It names no QuartzShell, QuartzShortcut or PrismLib type.
internal static class LayoutHotkey {
    internal static readonly PrismRules.ShortcutTrip Trip = new();
#if DEBUG
    internal static bool ForceHub;   // the hub self-tests: the hotkey keeps its old meaning while they run
#endif
    internal static bool Ours => Trip.Ours;
    internal static bool Door { get; }   // UICore.NewMenuWanted && PrismBridge.FilterReady, and `&& !ForceHub` inside its own #if DEBUG
    // Door read once. !door && !Trip.Busy && !FacetBridge.ShortcutVisible(): Toggle, with no probe (the old path stays as it was);
    // otherwise Trip.Route(door, FacetBridge.ShortcutVisible(), UICore.SharedLayoutOpen, EditorShown(), UICore.MenuShowing)
    internal static PrismRules.HotkeyRoute Route();
    internal static void Press(PrismRules.HotkeyRoute r);
    internal static void EditLayout();   // Trip.Request(); PrismBridge.OpenLayoutEditor() (which calls LayoutEditorProbe.Forget itself, Task 6)
    internal static void Tick();         // returns at once unless Trip.Busy
    internal static bool EditorShown();  // PrismBridge.UiAvailable && EditorShownImpl()
    // private: [NoInlining] bool EditorShownImpl() => LayoutEditorProbe.Shown() (false under IL2CPP)
}
// UICore
internal static bool ToggleHotkeyAllowed(bool modHeld, bool down, bool sessionOk = false);
//   modHeld && down && !UIInputBlocker.IsEditing && !Keybind.Capturing && !KeyCaptureCoordinator.ReleasedThisFrame && (sessionOk || !SharedLayoutOpen)
// PrismBridge: Quartz's own editor when it shows (QuartzLayout.Close through a NoInlining Impl, reached only while UiAvailable && !layoutOff,
// in a try with LayoutOff on a throw); else FacetBridge.HandleEscape()
[NoInlining] internal static void CloseLayoutEditor();
// QuartzLayout
internal static bool Close();   // hides its editor; false when it was not showing
```

- **`Press`:** `Toggle`: `UICore.Toggle()`. `Shortcut`: `FacetBridge.OpenShortcut()`. `HideShortcut`: `Trip.Cancel(); FacetBridge.HideShortcut()`. `CloseEditor`: `Trip.Cancel(); PrismBridge.CloseLayoutEditor()`. `Ignore`: nothing.
- **`Tick`:** return while `!Trip.Busy`; otherwise `Trip.Step(UICore.IsArranging || EditorShown())` (the shell's `LayoutEditorShowing` predicate). On `Back` or `BackLate`: when `!UICore.MenuShowing && !FacetBridge.ShortcutVisible() && Door`, `FacetBridge.OpenShortcut()`. `BackLate` also logs `[Layout] the layout editor did not appear within 120 frames of Edit layout, so the shortcut menu comes back`.
- **Shortcut's Close button** also runs `Trip.Cancel()` (nothing is busy then; it keeps the rule in one place).
- **`HandleUpdate`.** The press block becomes:

  ```csharp
  if(ToggleHotkeyAllowed(modHeld, down, LayoutHotkey.Ours)) {
      var route = LayoutHotkey.Route();
      // Only a press that opens something resets the classic panel's size when held: the route decides, because
      // SharedLayoutOpen is inferred from Quartz's own box reads and misses an editor showing none of Quartz's targets.
      holdingToggle = route == PrismRules.HotkeyRoute.Shortcut
          || (route == PrismRules.HotkeyRoute.Toggle && !FacetBridge.NewMenuVisible());
      LayoutHotkey.Press(route);
      holdStartTime = Time.unscaledTime;
  }
  ```

- **Existing callers** keep `ToggleHotkeyAllowed(modHeld, down)`, so it stays false in any session: `KvSwitcherHotkey.Allowed` (line 30) and the checks `arrange: the hotkey is ignored during a session`, `menu hotkey does not toggle while typing` and `the menu hotkey does not toggle while typing in the new menu's search box`.
- [ ] **Step 1: Write the failing checks.**
  - **`SwitchHandOff`:** `LayoutHotkey.ForceHub = true;` as the first line inside its `try`, and `false` as the first line of its `finally`.
  - **`FacetSelfTestChecks.AltK.cs`:** `private static IEnumerator AltK(Action<string, bool, string> check)`, shaped like `HoldOverNewMenu` (`HandOff.cs` 262–307).
    - Setup, in this order: keep the file's bytes, the sizes and `ExperimentalNewMenu`; `UICore.SetNewMenuSwitch(true)`, then `MainCore.ConfMgr.Save()`, so its save lands while the player's hotkey is still set; only then take a free key of F13–F15, modifier `None`, as the hotkey.
    - The `finally`: `HoldKey(KeyCode.None)`, `LayoutHotkey.Trip.Cancel()`, `FacetBridge.HideShortcut()`, `QuartzShell.Hide()`, the editor closed **once** (`if(LayoutHotkey.EditorShown()) PrismBridge.CloseLayoutEditor();`; never a loop: an iterator's `finally` cannot yield and `CloseTop` acts once per frame), `MenuHandOff.ReturnTo = None`. Then put back the hotkey and the sizes first, the switch after them (through `SetNewMenuSwitch`), then `MainCore.ConfMgr.CancelPendingSave()`.
    - Every press is `PressNextFrame(key)` followed by 5 frames; holds use `HoldOverNewMenu`'s `Hold()` pattern.
    - With `!LayoutHotkey.Door`, `info("alt+k: door shut, the hub checks run")`, then check `alt+k: with the filter off the hotkey opens the hub` (`AtHub()`), close it with `UICore.Toggle()`, then `alt+k: with the filter off, holding it opens the hub and resets the classic panel's saved size` (set the known size, hold: `AtHub()` and the size reads `(0, 0, 0, 0)`; close with `UICore.Toggle()`), and skip to the restore. Otherwise:
      1. `alt+k: the hotkey opens the Quartz shortcut menu, not the hub`: `FacetBridge.ShortcutVisible() && !UICore.IsOpen && !UICore.IsReorganizing`.
      2. `alt+k: the hotkey again closes the shortcut menu`: press: `!FacetBridge.ShortcutVisible() && AllShut()`.
      3. `alt+k: Done in an editor the shortcut menu opened brings the shortcut menu back once the session has ended`: press, submit `quartz-shortcut-layout`, poll ≤ 30 frames for `LayoutHotkey.EditorShown()`, submit the shown root's `layout-done`, then poll ≤ 30 frames for `FacetBridge.ShortcutVisible()`, recording `UICore.IsArranging` on its first visible frame. Expected: it came back, `IsArranging` was false then, `!LayoutHotkey.EditorShown()`, `!LayoutHotkey.Trip.Busy`.
      4. `alt+k: Escape in that editor brings the shortcut menu back`: from the shortcut menu, Edit layout again, wait for the editor, `FacetBridge.HandleEscape()`, poll ≤ 30 frames: the shortcut menu shows.
      5. `alt+k: the hotkey in that editor closes everything and nothing comes back`: Edit layout again, wait for the editor, press, wait 10 frames: `AllShut() && !LayoutHotkey.EditorShown() && !FacetBridge.ShortcutVisible() && !LayoutHotkey.Trip.Busy`.
      6. `alt+k: Close after a round trip closes everything`: press, Edit layout, Done, wait for the shortcut menu, submit `quartz-shortcut-close`, wait 10 frames: everything shut, nothing busy.
      7. `alt+k: holding it opens the shortcut menu and still resets the classic panel's saved size`: set the known size, hold: the shortcut menu shows and the size reads `(0, 0, 0, 0)`.
      8. `alt+k: holding it to close the shortcut menu leaves the classic panel's saved size alone`: set the known size, hold: all shut, the size is still the known one.
      9. `alt+k: typing in the new menu's search box keeps the hotkey from acting`: `FacetBridge.OpenNewMenu()`, focus its search field as `FacetSelfTestChecks.Search.cs` does, press: the menu is still visible and `!FacetBridge.ShortcutVisible()`. Blur, then `QuartzShell.Hide()`.
      10. `alt+k: during a session the shortcut menu did not open, it does nothing`: `PrismBridge.OpenLayoutEditor()`, 5 frames, press: the editor still shows and the shortcut menu does not. Close with `FacetBridge.HandleEscape()` and wait until `!UICore.IsArranging`: `alt+k: and its end brings nothing back` (`!FacetBridge.ShortcutVisible()`).
      11. `alt+k: with the new menu off, the hotkey opens the classic hub`: `UICore.SetNewMenuSwitch(false)`, press: `AtHub()`. Close with `UICore.Toggle()`.
    - Checks 9, 10 and 11 already hold on today's code: regression guards, not expected red.
    - After the `finally`: poll ≤ 10 frames, then `alt+k: nothing is left open after the section` (`!LayoutHotkey.EditorShown() && !FacetBridge.ShortcutVisible()`). Then the settle loop `HoldOverNewMenu` uses, `MainCore.ConfMgr.Save()`, and `alt+k: the player's hotkey, panel size and settings file are as before the presses` (`SameBytes`).
  - **`PrismSelfTestChecks.Filter.cs`, old-copy branch:** `filter: with the filter off the menu hotkey goes to the hub`: `!LayoutHotkey.Door && LayoutHotkey.Route() == HotkeyRoute.Toggle`. It reads no switch, so the branch still changes no setting.
- [ ] **Step 2: Run** the self-test run, A, `facet-selftest`. Expected: FAIL at build (`LayoutHotkey` is not defined); not launched; `post` anyway.
- [ ] **Step 3: Implement** the Interfaces and rules above.
- [ ] **Step 4: Offline.** As Task 7 Step 4, plus `tools/gen-stubs.sh --check` (no drift; if any, regenerate as in Task 6 Step 5 and commit that first) and `grep -nE "QuartzShell|QuartzShortcut|LayoutEditorProbe|PrismLib" Quartz/UI/LayoutHotkey.cs` printing only the lines inside `EditorShownImpl`.
- [ ] **Step 5: In game.** Run A, then run C, each with `facet-selftest` and then `prism-selftest`. Expected: `fail=0`; every `alt+k`, `shortcut` and `filter` check passes; every hub check from `SwitchHandOff` (including `holding it with nothing open opens the hub and still resets the classic panel's saved size`) passes under `ForceHub`; parity prints nothing.
- [ ] **Step 6: Commit** in Q:
  - `feat: open Quartz's shortcut menu on the menu hotkey when the new menu is on` (`LayoutHotkey.cs`, `UICore.Visibility.cs`, `PrismBridge.Layout.cs`, `QuartzLayout.cs`, `QuartzShortcut.cs`);
  - `test: check the menu hotkey's shortcut menu and the way back` (the self-test files).

### Task 8b: The old menu's look, shared by every Prism mod (user request 2026-11-16)

The user, verbatim: "I want it to look like the old menu (translucent shadow wash over screen, transparent UI window background, centered text on buttons. And share this style across all prism mods". The old menu is Quartz's classic hotkey hub (UICore.Reorganize.cs: EnterReorganize / the centred hub over the reposition screen).

**Look (match the old hub; read its colours, alpha and fade from the classic code, do not guess):**
- A translucent dark wash over the whole screen behind the window, fading in and out with it.
- The window itself has no fill and no border: transparent background; the logo and buttons float on the wash.
- Button labels centred (horizontally and vertically) in full-width buttons.
- Clicks on the wash behave as they did on the old hub (check the classic code: close or swallow); keyboard/Escape unchanged from Task 8.

**Shared, not copied:** the look lives once in PrismLib.UI (Toolkit), as the hotkey-menu look every mod uses:
- `SuiteHub` (the shared hotkey window) gets it, so every mod on SuiteHub inherits it (LayoutProbe's DemoSuite shows it).
- Quartz's `QuartzShortcut` uses the same PrismLib.UI look (one shared entry point, e.g. a `Skin`/`Theme` helper or SuiteHub's own builder), with no colour, alpha or layout numbers copied into Quartz. With an older PrismLib.UI that lacks it, Quartz keeps its current card look (probe by reflection, NoInlining, one log line), never crashes.
- List which mods use SuiteHub today. Topaz is postponed by the user: no Topaz change; note in the report what Topaz/Sapphire/CamDisplay would need to adopt it (one line each).

**Rules:** zero GC on open/close after the first build; built once; the wash is a separate full-screen element on the same surface (below the window), pickingMode per the old hub's behaviour; works under the suite look and the plain Facet look; Korean labels fit.

**Checks (RED then GREEN):** LayoutProbe `hub look:` checks (wash present, full-screen, alpha equals the shared token; window background alpha 0 and no border; every button label centred) and the same three as Quartz `shortcut:` checks. In-game runs per Task 8's set (probe; Quartz A and C facet + prism); PASS lists keep every earlier check. Screenshots via Unity ScreenCapture (no OS capture, no screen takeover) of: the old classic hub, the new Quartz shortcut menu, and SuiteHub in DemoSuite; put them side by side in the report and judge the match yourself.

**Commits:** P (PrismLib.UI look + probe checks), Q (adopt + checks); refresh PrismLib.UI in every game copy and Q/lib in one build; no Facet rebuild unless the look truly needs a Facet change (then implementer-context.md "When F changes").

### Task 8c: The old hub's buttons, logo and wordmark in the shared look

Task 8b gave the hotkey menu the wash, the transparent window and centred labels, but its in-game screenshots (sdd folder, *t8b2.png) show faint suite buttons about 28 px tall with 12 px text and a 56 px logo, barely readable over the game art. The old Quartz hub (same folder, quartz-shortcut-classic-hub-*.png; code in UICore.Reorganize.cs and the classic hub's builder) has solid accent buttons about 240x56 with large centred text (Close in a dark neutral fill), a ~120 px logo and the QUARTZ wordmark under it. The user asked for it to "look like the old menu".

- Add to PrismLib.UI's HubLook (shared; no numbers copied into Quartz): a hub button look (solid accent fill, the old hub's size, radius, text size and colours, read from the classic code; a neutral fill for Close/the last button; hover/pressed/focus states visible), a hub logo size, and an optional wordmark line under the logo (text given by the mod: Quartz passes "QUARTZ"; SuiteHub passes its adapter's mod name).
- SuiteHub and QuartzShortcut both use it. Older PrismLib.UI: Quartz keeps Task 8b's fallback.
- Checks (RED then GREEN): probe `hub look:` and Quartz `shortcut:` checks for button size/fill alpha 1/text size, logo size, wordmark present; Korean labels fit; zero GC on reopen.
- In-game runs per Task 8's set (probe; Quartz A and C facet + prism); PASS lists keep every earlier check. New Unity ScreenCapture shots of the old hub, the new Quartz menu (en and ko) and DemoSuite's SuiteHub; judge the match yourself side by side and say what still differs.

### Task 9: Final runs, older copies and docs

**Files:**
- Modify: `Q/agents/project.md` (the "Edit layout" bullet, line 218, and the Prism door paragraph, line 230).

**Interfaces:**
- Consumes: everything above. Produces: the final report.

- [ ] **Step 1: check-bridge** on fresh Release builds of `Q/Quartz/bin/Release/netstandard2.1/Quartz.dll` and `Q/Quartz/bin/umm/Release/netstandard2.1/QuartzUmm.dll`, each normal and with `NO_UI=1`:

```bash
cd Q && $QB dotnet build Quartz/Quartz.csproj -c Release -p:AutoInstall=false && $QB dotnet build Quartz/Quartz.csproj -c Release -p:LoaderTarget=UMM -p:AutoInstall=false
M="Init Register Tick Shutdown Exempt TryPhysical ToggleDebug TogglePrismSettings OpenLayoutEditor TouchLayout get_UiAvailable TickAnim WearSuite get_ShellAvailable get_FilterReady get_FilterUi get_FilterOffReason CloseLayoutEditor"
cd P && ./tools/check-bridge.sh <dll> Quartz.Prism.PrismBridge $M
cd P && ./tools/check-bridge.sh <dll> Quartz.UI.LayoutHotkey Tick Press Route get_Door EditorShown EditLayout
```

  Add to `M` any ungated wrapper that `git -C Q log -p <Task 1's Q head>..HEAD -- Quartz/Prism/PrismBridge*.cs` shows. Then with the older PrismLib.UI beside Quartz:

```bash
W=$(mktemp -d) && cp Q/Quartz/bin/Release/netstandard2.1/Quartz.dll "$B/old-ui/PrismLib.UI.dll" "$W/"
cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.Prism.QuartzLayout Open Tick Reload Shutdown Close
cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.UI.LayoutHotkey Tick Press
```

  Expected: every run ends `OK`. Task 4's CamDisplay runs pass again on a fresh build.
- [ ] **Step 2: Offline and flavours.** `cd P && $QB ./dev.sh` (with `REPOS`): `ALL PASS`. `cd Q`: `scripts/test.sh`, `check_conventions.py`, the Quartz build set (KeyViewer and IL2CPP among them), `tools/gen-stubs.sh --check`, and Task 6 Step 6's grep: pass, `ok:`, `0 Warning(s)`, no drift. `cd C && $QB tools/test.sh`: pass.
- [ ] **Step 3: In game.**
  - The probe run: `AUTOTEST DONE … fail=0`, and probe parity.
  - The CamDisplay self-test run: `fail=0`, CamDisplay parity.
  - Runs A and C with `facet-selftest` and `prism-selftest`: `fail=0`, parity, and `[perf] new menu first open` ≤ 50 ms in run C.
  - Run F with `prism-selftest`, then `facet-selftest`: `fail=0` in both; the facet-selftest logs `alt+k: door shut, the hub checks run`, and both `alt+k: with the filter off …` checks PASS; the old-copy branch ran with reason `prismlib-ui`; `filter: with the filter off the menu hotkey goes to the hub` PASS; `Latest.log` has exactly one `Quartz's layout filter off` line and no `Facet unavailable` line.
  - Run U with `prism-selftest` (and `facet-selftest` if time allows, as in F): the same as F, and this launch's CamDisplay lines (`tail -n +$((N+1)) "$CAMLOG"`) hold exactly one `layout filter off` line.
  - Run H with `prism-selftest`: `INFO filter: … request=no …`; `fail=0`, the old-copy branch with reason `prismlib`; this launch's CamDisplay lines hold exactly one `layout filter off` line (the branch's open is a request CamDisplay answers).
  - After each of C, F, U and H: every md5 identical.
- [ ] **Step 4: Docs.** In `Q/agents/project.md`:
  - Beside the "Edit layout" bullet (line 218): with the new menu on, the menu hotkey opens `QuartzShortcut` (logo, Settings, Edit layout, Close; `FacetUi`, Facet types only, reached through `FacetBridge`); its Edit layout opens the shared editor on Quartz's tab and comes back when that session ends; `LayoutHotkey` (`Quartz/UI/`) holds the route, the hold rule and the way back, decided by `PrismRules.ShortcutTrip`; `LayoutHotkey.ForceHub` keeps the hub self-tests on the hub. `LayoutEditorProbe` follows every `PrismLayoutEditor` document.
  - In the door paragraph (line 230): `LayoutEditor.Filter`, `Layout.RequestOpen(owner)` and `Layout.RequestedOwner` are reached only from NoInlining helpers in `PrismBridge.Layout.cs` and `QuartzLayout.cs`, after their probes; a miss turns the filter off for the run with one line, and the hotkey then opens the hub (`PrismBridge.FilterReady`).

  Commit in Q: `docs: note the shortcut menu and the layout filter's door`.
- [ ] **Step 5: Report** (no commit):
  - the heads before and after, and every `DONE` and `[perf]` line;
  - the API this plan adds: PrismLib.dll `Layout.RequestOpen(string)`, `Layout.RequestedOwner`; PrismLib.UI `LayoutEditor.Filter`; Quartz `PrismRules.ShortcutTrip`, `LayoutHotkey`, `QuartzShortcut`, `PrismBridge.FilterReady/CloseLayoutEditor`, `ToggleHotkeyAllowed(…, sessionOk)`;
  - **versions:** additive public API in both PrismLib assemblies. `Prism.cs`'s rule ("bump the MINOR for additive API") makes the next release a minor; `agents/commits.md`'s default step makes it a patch. The user decides; nothing was stamped. A bump is **required** before any CamDisplay or Quartz release that relies on the filter: with equal assembly versions the bootstrap cannot converge the PrismLib.UI copies, so whether the filter exists would depend on which mod's copy loads first. Facet is unchanged;
  - **release order:** PrismLib first, then CamDisplay and Quartz. Both work on an older PrismLib, with the filter off and the hotkey on the hub. A released CamDisplay built before this plan, hosting, opens Quartz's request on All (Calls 5);
  - **a paragraph for the user's `prismlib-debug-layout` skill** (not written by this plan, Calls 14): `Filter` and its tab bar, `RequestOpen(owner)`/`RequestedOwner` and the host's duty to read it in `OpenRequested`, the probes, and the `layout-filter` element's `userData`;
  - **a choice for the user:** the hotkey does nothing in an editor the new menu's Edit layout opened (Calls 10). Offer making it close that editor too;
  - **follow-ups:** the shortcut window moves to the Unity-editor pipeline when that lands (user's "Build in code now"); a Korean "All" tab label if wanted; Topaz when it resumes ("Topaz").

## Self-review

| Requirement (user's words, 2026-11-15) | Where |
|---|---|
| Hotkey opens a shortcut menu: Quartz logo, Settings, Edit layout, Close | Task 7 (window), Task 8 (route) |
| Edit layout then displays the shared layout editor | Task 7 click, Task 8 `EditLayout` |
| Editor filters by mod with a top toggle bar, All + each mod | Task 3 |
| Only the chosen mod's elements movable, others dimmed | Task 3 (`Movable`, opacity, `StackAt`) |
| Starts on the mod it was opened from; All when unnamed | Tasks 2, 4 (CamDisplay), 6 (Quartz) |
| Layouts button dropped; switcher keeps its hotkey and page entry | Nothing in this plan touches `KvSwitcherHotkey` or the Key Viewer page; `ForceHub` keeps the hub checks |
| Done/Escape go back to the shortcut menu; Close or the hotkey closes everything | Task 5 model, Task 8 checks 3–6 |
| Build in code now on existing Facet / suite-shell parts | Task 7 (`QuartzHost` surface, `Facet.Ui.Btn`) |
| New menu off, or an older PrismLib without the filter: classic hub | Task 6 door, Task 8 check 11 and the old-copy line, Task 9 runs F, U, H |
| Topaz postponed | "Topaz (postponed)", Calls 16 |

- **Kept from the earlier draft:** baselines (Task 1), in-game run blocks (now in plan 17's call-split shape), older-copy runs F/U/H, NoInlining doors and probes, the hold-to-reset rule (Task 8), the way-back rules adapted to the shortcut menu (Calls 9–10), self-test parity, the docs task.
- **Dropped:** the action registry and bar (`LayoutAction`, `EditAction`, `DescribeLayoutActions`, `ShowsLayoutActions`, `Layout.Actions/ActionsShown`, bar placement), the bar trip's `Pending`/`Away` states, the `Dismiss`/switch-off trip hooks (no trip outlives the session now), and every "For plan 15" obligation.
- **Types line up across tasks.** `Layout.RequestOpen(string)`/`RequestedOwner` (Task 2) are what Tasks 4 and 6 call. `LayoutEditor.Filter` and the `layout-filter` element with its `userData` (Task 3) are what Tasks 4, 6, 7 and 8 read. `ShortcutTrip.Route/Request/Cancel/Step/Requested/Ours/Busy`, `HotkeyRoute.{Toggle, Shortcut, HideShortcut, CloseEditor, Ignore}`, `TripStep.{None, Back, BackLate}` and `ShortcutKeys` (Task 5) are the names Tasks 7–8 use. `PrismBridge.FilterReady/FilterUi/FilterOffReason/FilterOffLogs` and `LayoutEditorProbe.Shown/ShownRoot/Forget` (Task 6), `FacetBridge.OpenShortcut/HideShortcut/ShortcutVisible` (Task 7), `LayoutHotkey.Trip/Door/Route/Press/EditLayout/Tick/EditorShown/Ours/ForceHub`, `PrismBridge.CloseLayoutEditor` and `QuartzLayout.Close` (Task 8).
- **Placeholders.** None: every step names its files, interfaces, the failing check first, the commands and the expected output.
- **Review Focus.** Each of the five lines names its checks in its owning task.
