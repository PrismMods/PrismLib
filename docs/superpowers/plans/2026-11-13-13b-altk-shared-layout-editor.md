# Alt+K opens the shared layout editor (plan 13b) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** With Quartz's new menu on, the menu hotkey (Alt+K by default) opens PrismLib's shared layout editor instead of the classic reposition hub. The editor shows a small bar of mod buttons. Quartz's are "Settings", which opens the new menu, and "Layouts", which opens plan 13's key viewer switcher. Closing what a button opened brings the player back to the editor, and the same hotkey closes a session it opened. With the new menu off, or with no usable bar, the hotkey opens the classic hub as before.

**Architecture:**
- **A per-mod action registry in `PrismLib.dll`.** `LayoutAction` holds plain delegates and is offered through `ModHandle.DescribeLayoutActions`. It follows the shape of `LayoutTarget` and `DescribeLayout`, so every mod's buttons reach the one editor whichever mod hosts it. A host that draws the bar says so with `ModHandle.ShowsLayoutActions()` (and takes it back with `ShowsLayoutActions(false)`), and other mods read that as `Layout.ActionsShown`.
- **The bar is in `PrismLib.UI`.**
  - `LayoutEditor.Actions` is a source of `EditAction`s, which copy `LayoutAction` field for field plus `Owner`, as `EditTarget` copies `LayoutTarget`. PrismLib.UI never references PrismLib.dll; each host's bridge converts.
  - The editor shows one group per mod, in that mod's accent, with labels from that mod's own word table. A click closes the editor and then runs the action.
  - The bar sits at the top centre, or above Done when that spot covers fewer of the elements being arranged.
- **Hosts.** Quartz and CamDisplay, each of which can hold the `LayoutEditor` claim, set `LayoutEditor.Actions` and mark themselves, behind NoInlining doors. A bridge built before this plan never marks, so Quartz sends the hotkey to the hub while such a host holds the claim.
- **Quartz.**
  - A pure state model, `PrismRules.EditorKey` (tested offline), decides each press: open the editor, close it, shut a trip, toggle the hub, or ignore.
  - The same model runs a bar action only after the editor's session has ended, then brings the editor back once nothing Quartz opened is still showing.
  - `LayoutHotkey` is the thin glue between the model and the game. The classic hub, plan 13's hub "Layouts" button and every hub self-test keep their meaning.

**Tech Stack:**
- PrismLib.dll and PrismLib.UI: `net48`, built with `xbuild` (Mono), C# 7.3 style. `mcs` compiles `tools/PrismLibTest.cs` with `LayoutMath.cs`, and builds LayoutProbe.
- CamDisplay: `xbuild`, the same rules.
- Quartz: SDK csproj, C# 12, `dotnet build`, CI stubs.
- Facet 0.2 at plan 12's head, unchanged here.
- The rig: macOS with MelonLoader and UMMBridge.

**Spec:**
- The user's request, verbatim in `/Users/preluminance/Library/Application Support/Claude/side-session-notes/local_6fbd84b6-65b7-40ba-9f1b-482f42fcc5b9/kvport-user-words.md` ("Alt + K should open the new layout manager, not the old one"), and their choice there: "Shared editor + Quartz bar".
- It builds on `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read its "Constraints" (Licences; release order "PrismLib first"; NoInlining doors), its "Anti-goals" and its "Switcher" call.
- The earlier suite spec, `2026-11-07-prism-suite-ui-design.md`, decided in its item 3 that the hotkey keeps the old flow. This plan changes that only while the new menu is on.

Plans 13 (`2026-11-13-13-key-viewer-editor.md`) and 14 (`2026-11-13-14-shared-suite-shell.md`) **execute before this one**. Their Interfaces are consumed exactly as written:
- from plan 13:
  - `FacetBridge.OpenKvSwitcher/KvSwitcherUsable`;
  - `KvEditorDoor.Usable`, and `KvEditorPage.Switcher` (plan 13 Task 10, "Opening": named in its text, not in a Produces block);
  - `KeyLayoutSwitcher<T>.Visible/Hide`;
  - `KvSwitcherHotkey`;
  - `UICore.HubOpen`;
  - the `MENU_KVE_LAYOUTS` Lang key ("Layouts" / "레이아웃");
- from plan 14:
  - `FacetBridge.MenuAvailable()` and `UICore.NewMenuWanted` on it;
  - the `QuartzShell` facade with its private `WaitingImpl()`;
  - `SuiteShell.WaitingForLayout`;
  - the probe and self-test run blocks.

Plan 15 (Topaz) executes after this one and may use the API it produces (see "For plan 15").

**Paths:**
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (built only; never edited).
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`; Tasks 2–3, and Task 8's docs).
- **C** = `/Users/preluminance/Coding/PrismMods/CamDisplay-suite` (branch `suite-ui`; Task 4).
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`; Tasks 5–8).
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`.
- **D** = `$G/UserData/Quartz`.
- **B** = `$HOME/Prism-plan13b-baseline` (Task 1 creates it).

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

## Shared files with plans 13 and 14

Every task re-reads a shared file at HEAD before editing it. Where this plan quotes a line number, HEAD wins, and the earlier plans' lines are carried across unchanged.

| File | Earlier plans' touch | This plan |
|---|---|---|
| `Q/Quartz/UI/UICore.Visibility.cs` | 13: `TickKvEditor` and `KvSwitcherHotkey.Tick()` after `TickNewMenu()`. 14: `NewMenuWanted` on `MenuAvailable()` | Task 6 adds `LayoutHotkey.Tick()` after plan 13's two calls, and one line in `Dismiss`. Task 7 changes `ToggleHotkeyAllowed` and the press in `HandleUpdate` |
| `Q/Quartz/UI/FacetUi/FacetBridge.cs` | 13: four switcher wrappers. 14: `MenuAvailable` | Task 6 appends `KvSwitcherVisible`, `HideKvSwitcher`, `LayoutWaiting` |
| `Q/Quartz/UI/FacetUi/KeyViewerEditor/KvEditorDoor.cs` | 13: the door | Task 6 adds `SwitcherVisible`, `HideSwitcher` |
| `Q/Quartz/UI/FacetUi/QuartzShell.cs` | 14: the facade | Task 6 adds `WaitingForLayout` |
| `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.cs` | 13 and 14: section calls in `Run` | Task 7 adds `yield return AltK(check);` right after `SwitchHandOff(check)` |
| `P/PrismLib.UI/PrismLib.UI.csproj`, `P/tools/LayoutProbe/build.sh`, `AutoTest.cs`, `P/CLAUDE.md` | 13 and 14: new files and sections | Task 3 appends its own |
| `Q/agents/project.md` "Prism" | 13: `KvEditorDoor`. 14: the shell's door | Task 8 adds the bar's door sentence, keeping theirs |
| `Q/stubs/` | regenerated | regenerated again in Task 6, once its code exists |

## Calls this plan makes

1. **The editor route needs a bar.**
   - The hotkey opens the editor only when every one of these holds:
     - `UICore.NewMenuWanted`;
     - `PrismBridge.UiAvailable`;
     - the layout half is not off;
     - the bar is not off;
     - the editor's host draws the bar: nobody holds the claim (Quartz will), or Quartz holds it, or `Layout.ActionsShown` is true.
   - Otherwise the hotkey opens the classic hub, so a player is never left in an editor with no way to Settings. An older PrismLib.dll or PrismLib.UI gives one log line and the hub.
2. **A bar action waits for the session to end.**
   - A click closes the editor, then runs the action. Quartz's actions only queue their work, which runs on the first frame both `UICore.IsArranging` and `LayoutEditorProbe.Shown()` are false, or is dropped after 120 frames.
   - This is the rule the shell's Edit-layout wait uses, for the same reason: previews refuse to lease while arranging.
3. **The way back.** Once the queued work has run, the editor reopens after two frames in which nothing Quartz opened is showing. That covers the classic and new menus (the classic panel until its slide-out ends), the switcher and the shell's Edit-layout wait.
   - Ending the trip: the hotkey over the trip; `UICore.Dismiss` (a level launched from Quartz, an overlay); switching the new menu off (`UICore.SetNewMenuSwitch(false)`); or any layout session or editor showing during the trip, whoever opened it. After any of these nothing comes back.
   - The way back never opens the editor in a level. An ordinary level start does not call `Dismiss`, so `Return` checks `GameStats.InGame` and drops the trip when it holds.
4. **"A session Quartz opened"** is one the hotkey or the way back opened.
   - The new menu's Edit layout and other mods' sessions ignore the hotkey, as today (`arrange: the hotkey is ignored during a session` keeps its meaning).
   - Closing goes to Quartz's own editor when Quartz hosts. Otherwise it goes through Facet's Escape (`FacetBridge.HandleEscape()`), exactly the Escape key's path, so with a popup open the first press closes the popup.
5. **Hold to reset.** A press that opens something (the hub or the editor) and is held resets the classic panel's saved size, as today. A press that closes the new menu or the editor, shuts a trip or is ignored does not. The press's route decides, not what happens to be showing.
6. **Bar keys.** Bar buttons take no keyboard focus, so Tab, Enter and Space never reach them. Escape closes the editor as today and runs no action.
7. **Placement.** The bar goes to the top centre, or above Done, whichever overlaps fewer frames. A tie keeps it where it is, so it never flickers.
8. **With the new menu switched off**, or when it fails to open, Quartz's "Settings" button opens the classic menu (an editor opened by CamDisplay still shows Quartz's buttons). "Layouts" is described once, at Register; if the switcher is no longer usable when it is clicked, it opens Settings instead.
9. **CamDisplay draws the bar for every mod but adds no buttons of its own.** That is a follow-up, and CamDisplay needs no new Lang text here.
10. **The hub self-tests** run with DEBUG `LayoutHotkey.ForceHub = true`, so every existing check name keeps its meaning.

## Global Constraints

- **Repositories and branches.** Commit in P on `suite-ui`, in C on `suite-ui` and in Q on `facet-preview`. F is only built. Topaz and Sapphire are read only. **Never push, never stash, reset or switch branches.** Building an old tree from `git archive` into `$B` is fine.
- **Commits.**
  - Conventional Commits, split finely; every commit builds, the Quartz stub builds included.
  - Follow each repo's `agents/commits.md`. **No `Co-Authored-By` trailer and no AI attribution of any kind.**
  - Name files in `git add`, never `-A`. Library copies under each repo's `lib/` that `dev.sh` refreshes are not committed.
  - No private ruling or ledger ids anywhere; cite the spec's sections.
- **Licences.** PrismLib is MIT. The registry and the bar are written fresh with generic words (action, button, bar, group). No Quartz code or Lang text goes into PrismLib. LayoutProbe's demo uses generic names ("Probe settings", "Gamma").
- **Version and release order.**
  - No version stamp changes: `Prism.Version` stays `0.3.12`, and neither `Properties/AssemblyInfo.cs` changes. No `release.sh <ver>` anywhere. The user decides versions.
  - Dev builds only. The old-copy runs rely on the old and new copies carrying the same version, so the bootstrapper replaces neither.
  - R21 binds Facet, which this plan does not change.
  - The final report states the bump this API calls for. `Prism.cs` says "bump the MINOR for additive API" (0.4.0); `agents/commits.md` says "steps by 0.0.1 unless the change is genuinely major" (0.3.13). The user picks.
  - PrismLib ships first. Quartz and CamDisplay work on an older PrismLib, with the bar off and the hotkey on the hub.
- **PrismLib.dll.** BCL only. The registry takes the same lock as `Layout`'s targets, and `Actions()` returns a snapshot.
- **PrismLib.UI.**
  - No reference to `PrismLib.dll`.
  - C# 7.3 style: braced namespaces; no file-scoped namespaces, global usings, collection expressions, target-typed `new()`, `??=`, switch expressions, or `is not` / `is {}` patterns.
  - Name Facet's types fully (`Facet.Ui`, `Facet.Host`).
  - No public member names a UI Toolkit event type.
  - Add each new file to `PrismLib.UI.csproj`.
  - `TickBar` allocates nothing and logs nothing per frame. A throwing source or action is logged once per key through `_reported`.
- **Doors** (spec "Constraints"; P `CLAUDE.md` landmines; Q `agents/project.md` "Prism").
  - No PrismLib.dll type in a field of a bridge class.
  - `DescribeLayoutActions`, `ShowsLayoutActions`, `Layout.Actions` and `Layout.ActionsShown` are named only inside NoInlining `…Impl` helpers reached after `Available`. `EditAction` and `LayoutEditor.Actions` are named only inside Quartz's `QuartzLayoutBar` or NoInlining helpers, all reached after the bar probe (`typeof(LayoutEditor).GetProperty("Actions") != null`).
  - Every such call sits in a try/catch. A throw logs one line and turns the bar off for the run; it never stops the mod loading, the editor opening or the targets moving.
  - **Compiler-made classes.** A partial class shares one `<>c` (lambda cache) and one `<>O` (method-group cache) across its files, and Mono lays out every field of such a class when any method that uses it compiles. So no non-capturing lambda, local function or method group whose delegate type names `LayoutAction` or `EditAction` sits in a partial class (`PrismBridge`, `PrismSelfTestChecks`, `QuartzLayout`): write loops, as `PrismSelfTestChecks.Mine()` does. Quartz's bar lives in its own non-partial `QuartzLayoutBar`. An iterator never holds such a type in a local, because its locals are fields of its state machine.
  - In Quartz, every line naming a PrismLib or PrismLib.UI type sits under `#if !IL2CPP && !QUARTZ_KEYVIEWER`.
- **Quartz code.**
  - Files ≤ 500 lines; namespace = folder.
  - No silent catch: log it, or `Diag.Ignore(e)` after a log line.
  - Zero warnings, and `python3 scripts/check_conventions.py` prints every line `ok:`.
  - `FacetUi` stays `#if !IL2CPP`. IL2CPP configs and the KeyViewer flavour still build.
  - **The Quartz build set:** the four CI lines in `.github/workflows/ci.yml` (Release ML, Release UMM, KeyViewer ML, KeyViewer UMM, each with `-p:UseStubs=true -p:GamePath= -p:GameData=` as CI writes them), plus `dotnet build Quartz/Quartz.csproj -c Release_IL2CPP -p:AutoInstall=false` (none of the CI lines is IL2CPP). Expected: `0 Warning(s)` on each. If this machine cannot build IL2CPP at all, return NEEDS_CONTEXT with the error.
  - **CI stubs:** `tools/gen-stubs.sh` derives the stub set from Release builds of Quartz's own IL, so it runs only once the code naming the new types exists (Task 6 Step 5; `tools/gen-stubs.sh --check` again after Task 7). Build `stubs/Stubs.proj` first. Keep only the entries this plan adds:
    - `PrismLib.LayoutAction`;
    - `ModHandle.DescribeLayoutActions/ShowsLayoutActions`;
    - `Layout.Actions/ActionsShown`;
    - `PrismLib.UI.Toolkit.EditAction`;
    - `LayoutEditor.Actions`.

    Restore any other drift hunk from HEAD. The `chore: regenerate stubs …` commit is made before the feature commits that need it.
- **Text.** No new Quartz Lang keys. Quartz's buttons are English `"Settings"` and `"Layouts"`, mapped in `PrismRules.EnglishToKey` onto the existing `SETTINGS` and plan 13's `MENU_KVE_LAYOUTS`. PrismLib's `Words.cs` table gets nothing.
  - The bar reads Quartz's labels with the owner pinned to `Quartz` (Task 3). The two entries are global, like the existing `"None"`, so they also answer another mod's unpinned "Settings" or "Layouts" outside rows, with the same meaning.
- **Self-test parity.** After every Quartz task, every run's sorted PASS names keep every baseline name: `comm -23 "$B/<run>-$M.pass" "$B/<run>-$M.pass.now"` prints nothing, and `DONE … fail=0`. The probe works the same way: `comm -23 "$B/probe.pass" "$B/probe.pass.now"` prints nothing. A check is never renamed, removed or loosened.
- **Player data.**
  - The rig rules below hold.
  - Self-tests put back `ExperimentalNewMenu`, the menu hotkey, the panel sizes, `MenuHandOff.ReturnTo`, `LayoutHotkey.ForceHub` and the settings file's bytes.
  - Bar checks move no element. Only LayoutProbe moves its own boxes.
- **Performance.**
  - Quartz's closed tick adds no work: `LayoutHotkey.Tick` returns before any probe while `Key.Busy` is false, and `LayoutEditorProbe` never scans every frame.
  - `[perf] new menu first open` ≤ 50 ms still holds in the final runs.
- **The rig** (every in-game step).
  - One game at a time. **Agents never quit any game.** The probe and the self-tests quit it themselves. A launch with no `DONE` after 5 minutes returns NEEDS_CONTEXT with the pid from `pgrep -x ADanceOfFireAndIce`.
  - Run `F/tools/rig-guard.sh wait` first: it refuses a locked screen and waits for the player's own game to exit.
  - Press Screen Time's "Ignore Limit". In a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only.
  - `rig-guard.sh pre`/`post` back up and restore PrismLib's `settings.txt` and every touched settings file by md5, keeping the play stats.
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door the self-tests already use.
  - `dev.sh` always gets an explicit `REPOS`, and it writes into the game folder, so run `rig-guard.sh wait` before any `dev.sh`.
  - Back up Quartz's runtime store before every AutoInstall build.

## Review Focus

1. **The bar's Settings while the editor's session is still winding down.** The new menu must not open while `UICore.IsArranging` is still true (the two Grace frames, or a host that keeps reading boxes), or its previews refuse to lease. Expected: it opens on the first frame the session is over, or the action is dropped with one log line after 120 frames. Pinned in Task 5 (`TestEditorKeyTrip`: Run only once the session is over; Dropped on the 120th frame) and Task 6 (`bar (<host>): Settings closes the editor and opens the new menu once the session has ended`, which records `IsArranging` on the menu's first visible frame).
2. **A trip that is interrupted.** Cases: a level starts (`Dismiss`); the hotkey is pressed over the menu the bar opened; the menu's own Edit layout starts a session during the trip; the new menu is switched off mid-trip. Expected: nothing reopens afterwards, and no editor appears over a level. Pinned in Task 5 (Cancel; a session or an editor during the trip ends it; Route Shut with the door shut), Task 6 (`bar: a dismiss ends the trip: nothing comes back`, `bar: switching the new menu off mid-trip ends it: nothing comes back`; the level guard is the `GameStats.InGame` test at `Return`, not pinned in game) and Task 7 (`alt+k: over the menu a bar trip opened, the hotkey shuts everything and nothing comes back`).
3. **The hotkey where it must do nothing.** Cases: while typing in a field; in another mod's session; in the frames after Escape closed the editor. Expected: nothing happens. Pinned in Task 5 (Ignore for a session it did not open and for its own Grace frames with the editor hidden) and Task 7 (`alt+k: typing in the new menu's search box keeps the hotkey from acting`, `alt+k: during a session the hotkey did not open, it does nothing`).
4. **An older PrismLib.dll or PrismLib.UI that another mod loaded, or a host built before the bar.** Expected:
   - Quartz and CamDisplay load, and the editor opens without a bar;
   - the hotkey opens the hub;
   - exactly one line per mod says why.

   Pinned in Task 6 (the old-copy branch: `bar: an older PrismLib leaves the bar off with one log line`), Task 7 (`bar: a host without the bar sends the hotkey to the hub, logged once`) and Task 8 (runs F, U and H, check-bridge with the old PrismLib.UI).
5. **Holding the hotkey.** Holding the press that opens the editor resets the classic panel's saved size, as holding the hub's press did. Holding the press that closes the editor does not. Pinned in Task 7 (`alt+k: holding it opens the editor and still resets the classic panel's saved size`, `alt+k: holding it to close the editor leaves the classic panel's saved size alone`).

## In-game runs

**The PrismLib probe run** (Tasks 1, 3, 8):

```bash
cd F && tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre)
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cd P && tools/LayoutProbe/build.sh
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
touch "$G/UMMMods/LayoutProbe/autotest" && open steam://rungameid/977950
# poll every 10 s, up to 5 min, for `AUTOTEST DONE` in "$G/UMMMods/LayoutProbe/probe.log"; the probe quits the game itself
grep -E '^(PASS|FAIL|INFO|\[perf\]|AUTOTEST)' "$G/UMMMods/LayoutProbe/probe.log"
grep '^PASS ' "$G/UMMMods/LayoutProbe/probe.log" | sort > "$B/probe.pass.now"   # before post, which deletes the folder
cd F && tools/rig-guard.sh post "$GUARD"
```

**The Quartz self-test run** (Tasks 1, 6–8). `M` is `facet-selftest` or `prism-selftest`, one marker per launch:

```bash
cd F && tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre)        # exit 4: screen locked; exit 3: NEEDS_CONTEXT, a game is running
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cd C && ./deploy.sh ML
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && PRISMLIB_ROOT=P DEV=1 tools/update-prismlib.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && scripts/build.sh Debug ML
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
# runs C, F, U, H: record md5s, then the move-aside or swap (see "Runs"); U, H: also N=$(wc -l < "$CAMLOG")
rm -f "$D/$M.log"; touch "$D/$M"; open steam://rungameid/977950
# no log after 45 s: Steam's cloud dialog (choose LOCAL) or Screen Time (Ignore Limit). No DONE after 5 min: NEEDS_CONTEXT with the pid.
grep -E '^(MODE|FAIL|INFO|DONE)' "$D/$M.log"; rm -f "$D/$M"
grep '^PASS ' "$D/$M.log" | sed 's/ - .*//' | sort > "$B/<run>-$M.pass.now"
# runs C, F, U, H: once `pgrep -x ADanceOfFireAndIce` finds nothing, put everything back and compare md5s
cd F && tools/rig-guard.sh post "$GUARD"
```

**Runs:**
- **A:** the rig as it is: Quartz beside Topaz, Sapphire and CamDisplay. CamDisplay holds the `LayoutEditor` claim here, so it hosts the editor.
- **C:** Quartz alone, so Quartz hosts the editor. Record `md5 -r` of every file first, then move into `$B/aside-<run>/` whatever of these exists:
  - `$G/Mods/CamDisplay.dll`, `$G/Mods/PrismLib/`;
  - `$G/UMMMods/{Topaz,Sapphire,LayoutProbe,Facet,PrismLib}`;
  - `$G/UserLibs/PrismLib.UI.dll`, `$G/UserLibs/Facet.0.1.dll`, `$G/UserLibs/Facet.0.2.dll`.

  Leave `$G/UMMMods/unused/` alone. After the run, remove the `Mods/PrismLib/` the bundle created, move everything back, and compare md5s: every line identical.
- **F:** run C, plus `$D/Runtime/versions/<current>/PrismLib.UI.dll` replaced by `$B/old-ui/PrismLib.UI.dll`: the copy with the suite shell but without the bar. `<current>` is the version `$D/Runtime/state.json` names.
- **U:** run A, plus every `PrismLib.UI.dll` copy replaced by `$B/old-ui/PrismLib.UI.dll`: those in `$G/UMMMods/*/` (not `unused/`), `$G/UserLibs/PrismLib.UI.dll` and `$D/Runtime/versions/<current>/PrismLib.UI.dll`. CamDisplay then hosts the editor on an older PrismLib.UI.
- **H:** run A, plus each shared `PrismLib.dll` (`$G/Mods/PrismLib/PrismLib.dll`, `$G/UMMMods/PrismLib/PrismLib.dll`, whichever exist) replaced by `$B/old-lib/PrismLib.dll`.
  - The prism-selftest's first bar line, `INFO bar: lib=<path> actions=<yes|no>`, must say `actions=no`. Otherwise the swap did not take: return NEEDS_CONTEXT.
- **Logs.** Quartz's is `$G/MelonLoader/Latest.log`, which MelonLoader rewrites at each launch. CamDisplay's, `CAMLOG="$G/UserData/CamDisplay/CamDisplayLog.txt"`, only grows, so a launch's lines are `tail -n +$((N+1)) "$CAMLOG"` with `N` taken just before the launch.
- If Quartz's loader refuses or replaces a swapped file (its log says so), return NEEDS_CONTEXT instead of working around it.
- **Order for C, F, U, H.** `./dev.sh`, `deploy.sh` and `scripts/build.sh` copy libraries again, so run the steps in this order:
  1. build;
  2. record md5s, then move aside or swap;
  3. launch at once;
  4. once the game has exited, put every file back and compare md5s;
  5. `rig-guard post`.

## File structure

```
P/PrismLib/Layout.cs                              modified  LayoutAction, the action registry, ActionsShown     Task 2
P/PrismLib/Prism.cs                               modified  ModHandle.DescribeLayoutActions/ShowsLayoutActions  Task 2
P/tools/PrismLibTest.cs                           modified  "layout actions" section; bar math lines            Tasks 2, 3
P/PrismLib.UI/Toolkit/EditAction.cs               new       LayoutAction's PrismLib.UI copy, plus Owner          Task 3
P/PrismLib.UI/Toolkit/LayoutEditor.Actions.cs     new       the bar: build, reload, placement, click            Task 3
P/PrismLib.UI/Toolkit/LayoutEditor.cs             modified  three partial hooks, the Done field                  Task 3
P/PrismLib.UI/Toolkit/LayoutMath.cs               modified  Overlaps, BarOnTop                                   Task 3
P/PrismLib.UI/PrismLib.UI.csproj                  modified  two Compile lines                                    Task 3
P/tools/LayoutProbe/AutoTest.Bar.cs               new       BarChecks()                                          Task 3
P/tools/LayoutProbe/{LayoutProbe.cs,AutoTest.cs,build.sh}  modified                                              Task 3
P/CLAUDE.md                                       modified  "The shared layout editor": the action bar           Task 3
C/CamDisplay/Util/PrismBridge.cs                  modified  mark, wire and convert the bar                       Task 4
Q/Quartz/Prism/PrismRules.cs                      modified  EditorKey, HotkeyRoute, KeyStep, bar ids, words      Task 5
Q/Quartz.Tests/Core/PrismRulesTests.cs, Q/Quartz.Tests/Program.cs   modified                                     Task 5
Q/Quartz/Prism/QuartzLayoutBar.cs                 new       not partial: Quartz's buttons, the conversions, Wire Task 6
Q/Quartz/Prism/QuartzLayout.cs                    modified  Open wires the bar; Close                            Tasks 6, 7
Q/Quartz/Prism/PrismBridge.Layout.cs              modified  the bar door; CloseLayoutEditor                      Tasks 6, 7
Q/Quartz/Prism/PrismBridge.cs                     modified  Register describes the bar; debug field              Task 6
Q/Quartz/UI/LayoutHotkey.cs                       new       the glue: trip (6), press and route (7)              Tasks 6, 7
Q/Quartz/UI/LayoutEditorProbe.cs                  modified  every editor document, not the first; Forget       Task 6
Q/Quartz/UI/UICore.Visibility.cs                  modified  Tick call, Dismiss; press, hold, sessionOk           Tasks 6, 7
Q/Quartz/UI/UICore.cs                             modified  SetNewMenuSwitch(false) ends a trip                  Task 6
Q/Quartz/UI/FacetUi/{FacetBridge.cs,QuartzShell.cs,KeyViewerEditor/KvEditorDoor.cs}   modified                   Task 6
Q/Quartz/Prism/PrismSelfTestChecks.Bar.cs, Q/Quartz/Prism/PrismSelfTest.cs   new / modified                      Tasks 6, 7
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.AltK.cs   new       the real-key checks                                  Task 7
Q/Quartz/UI/FacetUi/FacetSelfTestChecks{.cs,.HandOff.cs,.EffectRemover.cs}   modified                            Tasks 6, 7
Q/stubs/, Q/agents/project.md                     modified                                                       Tasks 6, 8
```

## For plan 15

Topaz offers its own buttons without hosting the editor:
- Its bridge calls `((PrismLib.ModHandle)handle).DescribeLayoutActions(…)` from a NoInlining `…Impl` after `Available`, inside a try/catch that logs once. Example: `new LayoutAction { Id = "settings", Label = "Settings", Run = <open Topaz's SuiteShell>, Accent = <Topaz amber as {r, g, b, a}> }`.
- It calls `Layout.Unregister("Topaz")` in Shutdown; that call also removes the buttons.
- Labels are translated by Topaz's `Loc` table alone: the bar pins the owner, reading each label through the `PrismLib/Topaz` host (Task 3).
- `Run` is called after the editor has closed.
- Topaz holds no `LayoutEditor` claim, so it needs no `ShowsLayoutActions`. A host would set `LayoutEditor.Actions` and call it, as CamDisplay does in Task 4.

---

### Task 1: Baselines before any change

**Files:**
- No repository file. It writes `$B/` only.

**Interfaces:**
- Produces:
  - `$B/heads.txt`;
  - `$B/old-ui/PrismLib.UI.dll` and `$B/old-lib/PrismLib.dll`, with `md5.txt` in each;
  - `$B/probe.pass`;
  - `$B/A-facet-selftest.pass`, `$B/A-prism-selftest.pass`, `$B/C-facet-selftest.pass`, `$B/C-prism-selftest.pass`;
  - `$B/done.txt`: every `DONE`, `MODE` and `[perf]` line;
  - the Quartz offline test count.

- [ ] **Step 1: Record where everything stands.**
  - `mkdir -p "$B/old-ui" "$B/old-lib"`.
  - `for r in F P C Q; do echo "$r $(git -C <path> rev-parse HEAD)"; done > "$B/heads.txt"`.
  - Plans 13 and 14 must have landed. `grep -rl "class KvEditorDoor" Q/Quartz` and `grep -rl "class QuartzSuite" Q/Quartz` must each print a file, and `grep -l "class SuiteShell" P/PrismLib.UI/Toolkit/*.cs` too. If any is missing, return NEEDS_CONTEXT: this plan executes after both.
- [ ] **Step 2: Keep the older libraries.**
  - `cd F && tools/rig-guard.sh wait`, then `cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Expected: `ALL PASS`.
  - `cp PrismLib.UI/bin/Release/PrismLib.UI.dll "$B/old-ui/" && cp PrismLib/bin/Release/PrismLib.dll "$B/old-lib/"`. Write `md5 -r` of each into its folder's `md5.txt`.
  - `grep -c EditAction "$B/old-ui/PrismLib.UI.dll"` and `grep -c DescribeLayoutActions "$B/old-lib/PrismLib.dll"` both print `0`.
  - `grep -c SuiteShell "$B/old-ui/PrismLib.UI.dll"` prints a non-zero count: this copy has the shell but not the bar.
- [ ] **Step 3: Probe baseline.** Run the probe run. Expected: `AUTOTEST DONE pass=N fail=0`. Then `mv "$B/probe.pass.now" "$B/probe.pass"`.
- [ ] **Step 4: Quartz baselines.**
  - `cd Q && scripts/test.sh`, and note the count.
  - Run A and then run C, each with `facet-selftest` and with `prism-selftest`. Save each list as `$B/<run>-<marker>.pass`, not `.pass.now`, and append every `MODE`, `DONE` and `[perf]` line to `$B/done.txt`.
  - Expected: `fail=0` everywhere. A baseline FAIL is not this plan's to fix: return NEEDS_CONTEXT with the line.
- [ ] **Step 5: No commit.** Report the counts and the md5s.

### Task 2: The action registry (PrismLib.dll)

**Files:**
- Modify: `P/PrismLib/Layout.cs`, `P/PrismLib/Prism.cs` (`ModHandle`, after `DescribeLayout`), `P/tools/PrismLibTest.cs` (a "layout actions" section right after the "layout" section, before "layout math").

**Interfaces:**
- Consumes: `Layout`'s lock, `Changed`, `Unregister`; `Claims.OwnerOf(StateKey.LayoutEditor)`.
- Produces:

```csharp
namespace PrismLib {
    /// A button a mod offers on the shared layout editor's bar. Plain delegates, like LayoutTarget.
    public sealed class LayoutAction {
        public string Id;              // stable within the mod: "settings"
        public string Label;           // English; the editor translates it with the owning mod's own table
        public Action Run;             // called after the editor has closed
        public Func<float[]> Accent;   // optional {r, g, b[, a]} in 0-1: the colour of this mod's group
        public override string ToString() => Id;
    }
    public static class Layout {   // added
        /// Owner id → action. Owners in the order they first described; each owner's in its own order. A snapshot.
        public static IEnumerable<KeyValuePair<string, LayoutAction>> Actions();
        /// The LayoutEditor claim holder said its editor draws the bar.
        public static bool ActionsShown { get; }
        internal static void RegisterActions(ModHandle mod, IEnumerable<LayoutAction> actions);
        internal static void MarkShowsActions(ModHandle mod, bool on);
    }
    public sealed class ModHandle {   // added
        /// Offer this mod's buttons for the shared layout editor's bar. Replaces the previous list, in its place.
        public void DescribeLayoutActions(IEnumerable<LayoutAction> actions) => Layout.RegisterActions(this, actions);
        /// This mod's editor (when it holds the LayoutEditor claim) draws every mod's buttons; false takes that back.
        public void ShowsLayoutActions(bool on = true) => Layout.MarkShowsActions(this, on);
    }
}
```

- **Rules.**
  - `RegisterActions` **replaces** the mod's actions. The new list goes where the owner's first action stood; a mod with none listed appends at the end.
  - Skipped entries: a null entry; an empty `Id` or `Label`; a null `Run`; an `Id` already seen in the same list (the first is kept).
  - It logs `PrismLib: <id> described <n> layout action(s)` through `Prism.Log` and raises `Changed` once. An empty list removes the mod's actions.
  - `Unregister(owner)` also removes the owner's actions and its mark. It raises `Changed` when it removed a target or an action.
  - `ActionsShown` is true when `Claims.OwnerOf(StateKey.LayoutEditor)` is non-null and marked. `ShowsLayoutActions(false)` removes the mod's mark.
- [ ] **Step 1: Write the failing test** in `tools/PrismLibTest.cs`, reusing the section's `a` (Sapphire) and `b` (Topaz):

```csharp
Console.WriteLine("layout actions");
Func<string, LayoutAction> Act = id => new LayoutAction { Id = id, Label = id, Run = () => { } };
Func<string> Acts = () => { var l = new List<string>(); foreach (var kv in Layout.Actions()) l.Add(kv.Key + ":" + kv.Value.Id); return string.Join(",", l); };
int acts = 0; Layout.Changed += () => acts++;
a.DescribeLayoutActions(new[] { Act("settings"), Act("layouts") });
b.DescribeLayoutActions(new[] { Act("hub") });
Check(Acts() == "Sapphire:settings,Sapphire:layouts,Topaz:hub", "owners in first-describe order, each mod's actions in its own order");
a.DescribeLayoutActions(new[] { Act("layouts"), Act("settings") });
Check(Acts() == "Sapphire:layouts,Sapphire:settings,Topaz:hub", "a second describe replaces the mod's actions in their place");
Check(acts == 3, "each describe raises Changed once");
a.DescribeLayoutActions(new[] { null, new LayoutAction { Id = "", Label = "x", Run = () => { } },
    new LayoutAction { Id = "n", Label = "", Run = () => { } }, new LayoutAction { Id = "r", Label = "r" }, Act("dup"), Act("dup") });
Check(Acts() == "Sapphire:dup,Topaz:hub", "actions missing Id, Label or Run are skipped, and a repeated Id keeps the first");
Check(!Layout.ActionsShown, "nobody holds the editor claim: no bar");
var hc = a.ClaimState(StateKey.LayoutEditor, "editor");
Check(!Layout.ActionsShown, "a holder that never marked: no bar");
a.ShowsLayoutActions();
Check(Layout.ActionsShown, "the holder marked: the bar shows");
a.ShowsLayoutActions(false);
Check(!Layout.ActionsShown, "the holder took its mark back");
a.ShowsLayoutActions();
hc.Release();
Check(!Layout.ActionsShown, "a mark without the claim shows nothing");
hc = a.ClaimState(StateKey.LayoutEditor, "editor");
Layout.Unregister("Sapphire");
Check(!Layout.ActionsShown && Acts() == "Topaz:hub", "Unregister takes the mod's actions and its mark");
hc.Release();
b.DescribeLayoutActions(new LayoutAction[0]);
Check(Acts() == "", "an empty describe removes the mod's actions");
```

- [ ] **Step 2: Run it.** `cd F && tools/rig-guard.sh wait`, then `cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Expected: FAIL: the test does not compile, because `DescribeLayoutActions` is not defined.
- [ ] **Step 3: Implement** the Interfaces above in `Layout.cs` and `Prism.cs`.
  - Keep actions in their own `List<OwnedAction>` and the marks in a `HashSet<string>` (ordinal), both under `_lock`.
  - Update `Layout`'s class comment: the registry now holds targets and buttons.
- [ ] **Step 4: Run it again.** Same command. Expected: `ALL PASS`, with the new section's lines.
- [ ] **Step 5: Commit** in P: `feat: let mods offer buttons for the shared layout editor's bar` (`PrismLib/Layout.cs`, `PrismLib/Prism.cs`, `tools/PrismLibTest.cs`).

### Task 3: The bar in the layout editor (PrismLib.UI)

**Files:**
- Create:
  - `P/PrismLib.UI/Toolkit/EditAction.cs`;
  - `P/PrismLib.UI/Toolkit/LayoutEditor.Actions.cs`;
  - `P/tools/LayoutProbe/AutoTest.Bar.cs`.
- Modify:
  - `P/PrismLib.UI/Toolkit/LayoutEditor.cs`:
    - keep Done in a `_done` field;
    - declare and call `partial void BuildBar(); partial void ReloadBar(); partial void TickBar(float k);`: `BuildBar()` after `BuildExtras()` in `Build`, `ReloadBar()` at the end of `Reload` before `Tick()`, and `TickBar(k)` after `TickExtras(k)`.
  - `P/PrismLib.UI/Toolkit/LayoutMath.cs`; `P/PrismLib.UI/PrismLib.UI.csproj`; `P/tools/PrismLibTest.cs` ("layout math");
  - `P/tools/LayoutProbe/LayoutProbe.cs`: in auto mode, `_editor.Actions = AutoTest.BarSource` right after the editor is built;
  - `P/tools/LayoutProbe/AutoTest.cs`: `yield return BarChecks();` as the last section, right before the `AUTOTEST DONE` line;
  - `P/tools/LayoutProbe/build.sh`: add `AutoTest.Bar.cs` to the `mcs` line;
  - `P/CLAUDE.md`.

**Interfaces:**
- Consumes: plan 12's `Facet.Ui.Btn(VisualElement parent, string text, Action onClick, bool own = false)` and `Facet.Ui.Muted(VisualElement parent, string text)`; `Facet.Host.Named`, `Host.Translate` and `Facet.Words.OnRelabel`; PrismLib.UI's `PrismHost.Owner(owner)`, `Theme`, `Ui.Log`.
- Produces:

```csharp
namespace PrismLib.UI.Toolkit {
    /* PrismLib.LayoutAction, copied field for field (plus Owner), because PrismLib.UI must not
       reference PrismLib.dll. A mod's bridge converts, as for EditTarget. */
    public sealed class EditAction {
        public string Owner, Id, Label;
        public Action Run;
        public Func<float[]> Accent;
        internal string Key => Owner + "/" + Id;
    }
    public sealed partial class LayoutEditor {
        /// The bar's buttons, read on every Reload. Null or empty: no bar. Setting it rebuilds the bar.
        public Func<IEnumerable<EditAction>> Actions { get; set; }
    }
    internal static class LayoutMath {   // added; BCL only
        /// A box {cx, cy, w, h} (unrotated) overlaps the rect; touching edges do not count.
        public static bool Overlaps(float[] box, float left, float bottom, float right, float top);
        /// Where the bar goes: wasTop ? hitsTop <= hitsBottom : hitsTop < hitsBottom.
        public static bool BarOnTop(int hitsTop, int hitsBottom, bool wasTop);
    }
}
```

- **Elements:** `layout-bar` (the bar), `layout-bar-<Owner>` (a group), `layout-bar-title` (the group's first child, its text the owner id) and `layout-action-<Owner>-<Id>` (a button).
- **Reload.**
  - Read `Actions()` in a try/catch. A throw logs `LayoutEditor: actions source threw <message>` once (`_reported` key `actions`) and hides the bar.
  - Skip entries with no `Owner`, `Id`, `Label` or `Run`, and a repeated `Owner/Id`.
  - Groups follow the source's first-seen owner order, and buttons follow the source's order. The bar is `display: none` when nothing is left.
  - Rebuild the groups from scratch on each `ReloadBar`.
- **Owner's words and colour.** Build each group as follows:
  1. Create the group element.
  2. If `Accent` answers with ≥ 3 values, set the owner's cached `Theme` from `Dictionary<string, Theme> _barThemes` (created with `new Theme()` on first use). Set its `Accent` to `new Color(a[0], a[1], a[2], a.Length > 3 ? a[3] : 1f)` and apply it with `Theme.Set(group, t)`. A throwing `Accent` is logged once, and the group wears the editor's theme.
  3. Attach the group to the bar.
  4. Only then build the title and the buttons with `Facet.Ui.Muted(group, owner)` and `Facet.Ui.Btn(group, label, click)`. Set each one's text with `OwnerText(owner, english)`, which is `Facet.Host.Named(PrismHost.Owner(owner)).Translate(english)`: the per-owner host settings rows use, which pins `Words.Owner`, so only that mod's table answers. On each, register `Facet.Words.OnRelabel(e, () => e.text = OwnerText(owner, english))`, so a language change reads the owner's table again. Facet's relabel leaves hand-set text alone and then runs the hook.

  A `Facet.Host.Use` scope cannot do this: `Host.For` finds the editor surface's host first, and that host asks every mod's table.
- **Guard.** `BuildBar`, `ReloadBar` and `TickBar` each run in a try/catch, because `BuildBar` runs in the editor's constructor. A throw hides the bar and logs `LayoutEditor: action bar off <message>` once (`_reported` key `bar`); the editor still opens.
- **Buttons** are `focusable = false`. The bar and its groups are `PickingMode.Ignore`. A click runs `Visible = false`, then `Run()` in a try/catch. A throw logs `LayoutEditor: action <Owner/Id> threw <message>` once.
- **Placement** (`TickBar`, no allocation):
  - Skip while the bar is hidden or `_bar.layout` / `_done.layout` is NaN.
  - The top spot is centred, 16 panel units below the top. The bottom spot is centred, 12 units above Done's top edge. Turn both into screen rects with `k`.
  - Count frames with a non-null `B` that are not `Broken` and that `LayoutMath.Overlaps` each spot.
  - `_barTop = LayoutMath.BarOnTop(top, bottom, _barTop)`, starting at true. Write the style only when it changes.
- [ ] **Step 1: Write the failing offline lines** in "layout math":

```csharp
var bx = new float[] { 100, 100, 50, 30 };   // x 75..125, y 85..115
Check(LayoutMath.Overlaps(bx, 120, 110, 200, 200), "a box reaching into a rect overlaps it");
Check(!LayoutMath.Overlaps(bx, 125, 0, 200, 200) && !LayoutMath.Overlaps(bx, 0, 115, 200, 200), "touching edges do not overlap");
Check(!LayoutMath.Overlaps(null, 0, 0, 1, 1), "no box overlaps nothing");
Check(LayoutMath.BarOnTop(0, 0, true) && !LayoutMath.BarOnTop(0, 0, false), "a tie keeps the bar where it is");
Check(!LayoutMath.BarOnTop(1, 0, true) && LayoutMath.BarOnTop(0, 1, false), "it moves to the spot covering fewer boxes");
Check(LayoutMath.BarOnTop(2, 3, true) && !LayoutMath.BarOnTop(3, 2, false), "and stays put when its own spot covers fewer");
```

- [ ] **Step 2: Write the failing probe section** `BarChecks()` in `AutoTest.Bar.cs`. Add `internal static readonly List<EditAction> BarList = new List<EditAction>(); internal static IEnumerable<EditAction> BarSource() { return BarList; }` and a helper `Vector2 ScreenOf(VisualElement e)`, which gives the centre of `e.worldBound` in screen pixels through `K()`. Clicks use the existing pointer `Click(Vector2)`. `W` and `H` below are `Screen.width` and `Screen.height`, read in `BarChecks` (AutoTest's own `W`/`H` are locals of `Start`). The section saves and restores every box's centre, empties `BarList` and leaves the editor hidden.
  - **No actions:** with `BarList` empty, open the editor. `bar: no actions, no bar` (`layout-bar` resolved `display` is `None`). This one holds before the change too: a regression guard.
  - **Setup:** `Words.AddTranslator(s => s == "Probe settings" ? "Probe-Réglages" : null)`. That lambda belongs to the LayoutProbe assembly, so it answers only for owner `LayoutProbe`. Then fill `BarList`:
    - `{LayoutProbe, probe-a, "Probe settings", Accent = () => new[] { 0.2f, 0.8f, 0.3f }}`;
    - `{LayoutProbe, probe-b, "Probe two"}`;
    - `{Gamma, g, "Probe settings"}`.

    Each `Run` records `(Editor.Visible, _closed)` at call time and counts its calls. Then `Editor.Reload()` and wait 3 frames.
  - **Checks:**
    - `bar: one group per owner, in the source's order`: the children are `layout-bar-LayoutProbe`, then `layout-bar-Gamma`.
    - `bar: buttons keep their owner's order`.
    - `bar: a label is translated by its owner's table only`: LayoutProbe's `probe-a` reads `Probe-Réglages`, and Gamma's `g` reads `Probe settings`.
    - `bar: a group wears its owner's accent`: `Theme.For(group).Accent` is within 0.01 of (0.2, 0.8, 0.3).
    - `bar: a group without an accent wears the editor's`: equal to `Theme.For(Root.Q("layout-layer")).Accent`.
    - `bar: buttons take no keyboard focus`: every `layout-action-*` has `focusable == false`.
    - `bar: a click closes the editor, then runs the action`: `Click(ScreenOf(probe-a))`, then 2 frames. The recorded pair is `(false, true)`, `probe-a` ran once and `Editor.Visible` is false.
    - `bar: Escape closes the editor and runs no action`: reopen, wait 2 frames, `Ui.HandleEscape()`, wait 2 frames. The editor is hidden and no count moved.
    - `bar: a throwing action is logged once and the editor still closes`: set `g`'s `Run` to throw, wrap `Ui.Log` to collect lines, reopen, click `g` twice (reopening in between). The editor is hidden each time, and exactly one collected line contains `LayoutEditor: action Gamma/g threw`.
  - **Placement**, with the editor open and 3 frames after each move:
    - `bar: the bar starts at the top centre`: `bar.worldBound.yMax` is less than half the layer's height.
    - `bar: a box under the top spot sends the bar above Done`: move box A to `ScreenOf(bar)`, and move B and C to `(W * 0.2, H * 0.5)`. The bar's `worldBound.yMin` is now more than half the layer's height.
    - `bar: with both spots free it stays where it is`: move A to `(W * 0.2, H * 0.4)`. The bar is still low.
    - `bar: a box above Done sends it back to the top`: move B to `ScreenOf(bar)`. The bar is high again.
- [ ] **Step 3: Run them.**
  - `./dev.sh`. Expected: FAIL: `LayoutMath.Overlaps` is not defined.
  - The probe run is not launched while the build is red.
- [ ] **Step 4: Implement** the Interfaces and rules above. Add the two `Compile Include` lines.
- [ ] **Step 5: Run again.**
  - `./dev.sh`. Expected: `ALL PASS`.
  - The probe run. Expected: `AUTOTEST DONE pass=N fail=0`, with every `bar:` line PASS.
  - `comm -23 "$B/probe.pass" "$B/probe.pass.now"` prints nothing.
- [ ] **Step 6: Docs.** In `P/CLAUDE.md` "The shared layout editor", add an **Action bar** bullet covering:
  - `LayoutAction` through `ModHandle.DescribeLayoutActions`, which replaces the mod's list in place, and `Layout.Unregister`, which also clears it;
  - the host sets `LayoutEditor.Actions` from `Layout.Actions()` converted to `EditAction`, and calls `ShowsLayoutActions()`, which others read as `Layout.ActionsShown`;
  - a click closes the editor before `Run`;
  - labels are English, translated by the owner's table under the `PrismLib/<owner>` host;
  - one group per owner in its `Accent`;
  - the placement rule;
  - buttons take no focus;
  - all of this is newer than 0.3.12, so reach it behind NoInlining, a catch and the `GetProperty("Actions")` probe;
  - keep lambdas and method groups typed over `LayoutAction` or `EditAction` out of a partial class: its shared `<>c`/`<>O` cache class is laid out whole, so one such field breaks every lambda of the class on an older copy.
- [ ] **Step 6b: Duplicate-key check.** `grep -o '{ "[^"]*",' PrismLib.UI/Toolkit/Words.cs | sort | uniq -d` prints nothing.
- [ ] **Step 7: Commit** in P:
  - `feat: show mods' buttons in a bar on the shared layout editor` (`EditAction.cs`, `LayoutEditor.Actions.cs`, `LayoutEditor.cs`, `LayoutMath.cs`, `PrismLib.UI.csproj`, `tools/PrismLibTest.cs`);
  - `test: check the layout editor's bar in LayoutProbe` (`tools/LayoutProbe/*`);
  - `docs: describe the layout editor's action bar` (`CLAUDE.md`).

### Task 4: CamDisplay draws the bar when it hosts the editor

**Files:**
- Modify: `C/CamDisplay/Util/PrismBridge.cs`.

**Interfaces:**
- Consumes: Task 2 (`ModHandle.ShowsLayoutActions`, `Layout.Actions`, `LayoutAction`); Task 3 (`EditAction`, `LayoutEditor.Actions`).
- Produces (all private, all NoInlining except the fields and `BarOffLog`):

```csharp
private static bool _bar;                                       // this run's editor draws every mod's buttons
private static bool _barLogged;                                 // the "layout action bar off" line was written
private static void BarOffLog(string why);                      // "layout action bar off: <why>", once per run
private static bool MarkBar(object me);                         // BarUi() ? ShowsLayoutActions(), true : false (one log line)
private static void UnmarkBar(object me);                       // ShowsLayoutActions(false)
private static bool BarUi();                                    // typeof(LayoutEditor).GetProperty("Actions") != null
private static void SetActions(LayoutEditor e);                 // e.Actions = AllActions
private static IEnumerable<EditAction> AllActions();            // Layout.Actions() converted
private static EditAction ToEditAction(string owner, PrismLib.LayoutAction a);   // field for field
```

- **`Wire`.** After the claim block: `try { _bar = MarkBar(me); } catch (Exception e) { _bar = false; BarOffLog(e.Message); }`.
  - `MarkBar` calls `BarOffLog("this PrismLib.UI has no LayoutEditor.Actions")` when the probe fails.
  - `BarOffLog` writes through `Log.Info` only while `_barLogged` is false, so `Reactivate`, which runs `Wire` again, adds no second line.
  - `Wire` itself names no new member, so an older PrismLib.dll fails only `MarkBar`.
- **`OpenEditor(all)`.** After a new editor is built: `if (all && _bar) { try { SetActions(_editor); } catch (Exception e) { _bar = false; BarOffLog(e.Message); try { UnmarkBar(_me); } catch (Exception u) { BarOffLog(u.Message); } } }`. Taking the mark back stops Quartz's `LayoutBarReady` from sending Alt+K to an editor with no bar; a throw from `UnmarkBar` goes through `BarOffLog` too.
- **No CamDisplay buttons of its own** ("Calls" 9). `Unwire`'s existing `Layout.Unregister("CamDisplay")` clears the mark.
- [ ] **Step 1: Implement** the above. Update the bridge's class comment: the bar's members are newer than 0.3.12 and sit behind the probe.
- [ ] **Step 2: Build and offline.**
  - For `T` in `ML UMM`: `xbuild CamDisplay/CamDisplay.csproj /p:Configuration=Release /p:LoaderTarget=$T /p:GameRoot="$G"`. Expected: 0 errors, 0 warnings.
  - `tools/test.sh` passes.
- [ ] **Step 3: check-bridge** with P's tool on `C/CamDisplay/bin/umm/Release/CamDisplayUmm.dll`:
  - `CamDisplay.PrismBridge Init Tick TickAnim OpenLayoutEditor Shutdown CamTarget ToggleSettings RefreshSettings`, normal and with `NO_UI=1`. Expected: `OK` on both.
  - With the older PrismLib.UI beside it: `W=$(mktemp -d) && cp <dll> "$B/old-ui/PrismLib.UI.dll" "$W/"`, then `./tools/check-bridge.sh "$W/CamDisplayUmm.dll" CamDisplay.PrismBridge Init OpenLayoutEditor Shutdown`. Expected: `OK`. CamDisplay hosting on an older PrismLib.UI is run in game in Task 8 (run U).
- [ ] **Step 4: In-game proof** comes in Task 6, run A, where CamDisplay hosts: the `bar (CamDisplay): …` checks fail without this task.
- [ ] **Step 5: Commit** in C: `feat: show every mod's layout buttons when CamDisplay hosts the layout editor`.

### Task 5: The hotkey's editor rules (Quartz, offline)

**Files:**
- Modify: `Q/Quartz/Prism/PrismRules.cs`, `Q/Quartz.Tests/Core/PrismRulesTests.cs`, `Q/Quartz.Tests/Program.cs` (three rows after `TestLayoutSession`).

**Interfaces:**
- Produces (in `PrismRules`, every flavour):

```csharp
public const string BarSettings = "settings", BarLayouts = "layouts";   // Quartz's action ids in PrismLib's registry
// EnglishToKey gains ["Settings"] = "SETTINGS" and ["Layouts"] = "MENU_KVE_LAYOUTS".
public enum HotkeyRoute { Toggle, OpenEditor, CloseEditor, Shut, Ignore }
public enum KeyStep { None, Run, Dropped, Return, GaveUp }
/// <summary>The menu hotkey's layout-editor state: its own session, a bar action waiting for the session to end, and the way back.</summary>
public sealed class EditorKey {
    public const int WaitFrames = 120, QuietFrames = 2;
    public bool Requested { get; }   // the hotkey (or the way back) asked for the editor; not on screen yet
    public bool Ours { get; }        // the session on screen is one it asked for
    public bool Pending { get; }     // a bar action waits for the session to end
    public bool Away { get; }        // a bar action ran: the editor comes back once nothing of Quartz shows
    public bool Busy { get; }        // any of the four
    public HotkeyRoute Route(bool door, bool sessionOpen, bool editorShown, bool menuShowing);   // reads only
    public void Request();           // Requested, its wait from 0
    public void Queue();             // Pending, its wait from 0; Away false
    public void Cancel();            // Pending and Away false; Requested and Ours kept
    public KeyStep Step(bool sessionOpen, bool editorShown, bool showing);                     // once per frame
}
```

- **`Route`, first match wins:**
  1. `sessionOpen || editorShown`: `Ours && editorShown ? CloseEditor : Ignore`.
  2. `Requested`: `Ignore`.
  3. `Pending || Away`: `Shut`.
  4. `!door || menuShowing`: `Toggle`.
  5. Otherwise `OpenEditor`.
- **`Step`, in order:**
  1. **`Requested`:**
     - with `editorShown`, it becomes `Ours` and is no longer `Requested`;
     - otherwise, on the `WaitFrames`th frame without it, `Requested` turns off and the step returns `GaveUp`.
  2. **`Ours`** turns off when neither `sessionOpen` nor `editorShown`.
  3. **`Pending`:**
     - while `sessionOpen || editorShown`, it counts a frame and returns `None`, or `Dropped` on the `WaitFrames`th frame, with `Pending` off;
     - otherwise `Pending` turns off, `Away` turns on, the quiet count resets, and it returns `Run`.
  4. **`Away`:**
     - `sessionOpen || editorShown` ends the trip: `Away` turns off and the step returns `None`. A session or an editor that shows during the trip, whoever opened it, means nothing should come back after it;
     - `showing` resets the quiet count;
     - on the `QuietFrames`th quiet frame in a row, `Away` turns off and it returns `Return`.
  5. Otherwise `None`.
- [ ] **Step 1: Write the failing tests** and register them as `("The menu hotkey's layout editor route", PrismRulesTests.TestEditorKeyRoute)`, `("The hotkey waits for its editor, then owns its session", PrismRulesTests.TestEditorKeyStep)` and `("A bar action runs after the session, then the editor comes back", PrismRulesTests.TestEditorKeyTrip)`. With `using static Quartz.Prism.PrismRules;` for the enums:

```csharp
public static void TestEditorKeyRoute() {
    var k = new PrismRules.EditorKey();
    Assert(k.Route(true, false, false, false) == HotkeyRoute.OpenEditor, "door open, nothing showing: the editor");
    Assert(k.Route(false, false, false, false) == HotkeyRoute.Toggle, "door shut: the hub, as before");
    Assert(k.Route(true, false, false, true) == HotkeyRoute.Toggle, "a menu showing: the hotkey closes it, as before");
    Assert(k.Route(true, true, true, false) == HotkeyRoute.Ignore && k.Route(false, true, false, false) == HotkeyRoute.Ignore, "a session it did not open: ignored");
    k.Request();
    Assert(k.Route(true, false, false, false) == HotkeyRoute.Ignore, "asked, not on screen yet: ignored");
    k.Step(false, true, false);
    Assert(k.Ours && k.Route(true, true, true, false) == HotkeyRoute.CloseEditor, "its own session on screen: closed");
    Assert(k.Route(true, true, false, false) == HotkeyRoute.Ignore, "its Grace frames with the editor already hidden: ignored");
    k.Queue();
    Assert(k.Route(true, false, false, false) == HotkeyRoute.Shut, "a bar action waiting: everything shuts");
    k.Step(false, false, false);
    Assert(k.Away && k.Route(true, false, false, true) == HotkeyRoute.Shut && k.Route(false, false, false, true) == HotkeyRoute.Shut,
        "away on a bar trip, door open or not: everything shuts");
}
public static void TestEditorKeyStep() {
    var k = new PrismRules.EditorKey();
    Assert(!k.Busy && k.Step(false, false, false) == KeyStep.None, "idle: nothing");
    k.Request();
    for(int i = 1; i < PrismRules.EditorKey.WaitFrames; i++) Assert(k.Step(false, false, false) == KeyStep.None, "asked: waits");
    Assert(k.Step(false, false, false) == KeyStep.GaveUp && !k.Requested, "never shown: gives up on the 120th frame");
    k.Request(); k.Step(true, true, false);
    Assert(k.Ours && !k.Requested, "shown: the session is its own");
    k.Step(true, false, false);
    Assert(k.Ours, "editor hidden, session in its Grace frames: still its own");
    k.Step(false, false, false);
    Assert(!k.Ours && !k.Busy, "session over: idle");
}
public static void TestEditorKeyTrip() {
    var k = new PrismRules.EditorKey();
    k.Queue();
    Assert(k.Step(true, false, false) == KeyStep.None && k.Pending, "a bar action waits while the session is on");
    Assert(k.Step(false, false, false) == KeyStep.Run && k.Away && !k.Pending, "and runs on the first frame it is over");
    Assert(k.Step(false, false, true) == KeyStep.None, "what it opened shows: no way back yet");
    Assert(k.Step(false, false, false) == KeyStep.None, "one quiet frame is not enough");
    Assert(k.Step(false, false, false) == KeyStep.Return && !k.Away, "two quiet frames: back to the editor");
    k.Queue(); k.Step(false, false, false);
    Assert(k.Step(true, false, false) == KeyStep.None && !k.Away, "a layout session during the trip ends it");
    k.Queue(); k.Step(false, false, false);
    Assert(k.Step(false, true, false) == KeyStep.None && !k.Away, "an editor shown during the trip ends it too");
    Assert(k.Step(false, false, false) == KeyStep.None && k.Step(false, false, false) == KeyStep.None && !k.Busy, "and nothing comes back after it");
    k.Queue(); k.Step(false, false, false); k.Cancel();
    Assert(k.Step(false, false, false) == KeyStep.None && k.Step(false, false, false) == KeyStep.None && !k.Busy, "cancelled: nothing comes back");
    k.Queue();
    for(int i = 1; i < PrismRules.EditorKey.WaitFrames; i++) k.Step(true, false, false);
    Assert(k.Step(true, false, false) == KeyStep.Dropped && !k.Busy, "a session that never ends drops the action on the 120th frame");
}
```

- [ ] **Step 2: Run** `cd Q && scripts/test.sh`. Expected: FAIL at build: `EditorKey` is not defined.
- [ ] **Step 3: Implement** the Interfaces and rules in `PrismRules.cs`, with doc comments in its house style.
- [ ] **Step 4: Run again.**
  - `scripts/test.sh`: PASS, with the baseline count + 3. `TestPrismWordsMatchLang` now also checks `SETTINGS` and `MENU_KVE_LAYOUTS`.
  - `python3 scripts/check_conventions.py`: every line `ok:`.
- [ ] **Step 5: Commit** in Q: `feat: add the menu hotkey's layout editor rules`.

### Task 6: Quartz's buttons on the bar, and the way back

**Files:**
- Create:
  - `Q/Quartz/Prism/QuartzLayoutBar.cs` (whole file under `#if !IL2CPP && !QUARTZ_KEYVIEWER`): a static class of its own, **not** a partial of `QuartzLayout` (Global Constraints, "Compiler-made classes": `QuartzLayout.Open` already caches two method groups in `QuartzLayout`'s `<>O`, so a bar method group there would stop the editor opening on an older PrismLib.UI);
  - `Q/Quartz/UI/LayoutHotkey.cs` (every flavour);
  - `Q/Quartz/Prism/PrismSelfTestChecks.Bar.cs` (`#if DEBUG && !IL2CPP && !QUARTZ_KEYVIEWER`).
- Modify:
  - `Q/Quartz/Prism/QuartzLayout.cs` (stays non-partial): in `Open`, right after a new editor is built: `if(PrismBridge.BarUiReady) try { QuartzLayoutBar.Wire(editor, all); } catch(Exception e) { PrismBridge.BarOff("prismlib-ui", e); }`.
  - `Q/Quartz/UI/LayoutEditorProbe.cs`: every editor document (below).
  - `Q/Quartz/UI/UICore.cs`: `if(!on) LayoutHotkey.Cancel();` in `SetNewMenuSwitch`, so switching the new menu off ends a trip.
  - `Q/Quartz/Prism/PrismBridge.Layout.cs`: the door below.
  - `Q/Quartz/Prism/PrismBridge.cs`:
    - in `Register`'s `if(Available && ui == 1)` block, after `ClaimLayoutImpl`, call `WireBar()`;
    - add the debug field `new("layout bar", BarOffReason ?? "on")` beside plan 14's `suite shell` field.
  - `Q/Quartz/UI/FacetUi/FacetBridge.cs`, `KeyViewerEditor/KvEditorDoor.cs`, `QuartzShell.cs`: the wrappers below.
  - `Q/Quartz/UI/UICore.Visibility.cs`:
    - `LayoutHotkey.Tick();` in `HandleUpdate` after plan 13's two calls;
    - `LayoutHotkey.Cancel();` as `Dismiss`'s first line.
  - `Q/Quartz/Prism/PrismSelfTest.cs`: `yield return PrismSelfTestChecks.Bar(check, info);` after `Layout(check, info)` and before `UiOff(check)`.
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.EffectRemover.cs`: `Submit(Button)` and `SameBytes(string, byte[])` become `internal`.
  - `Q/stubs/`.

**Interfaces:**
- Consumes:
  - Task 2 (`LayoutAction`, `DescribeLayoutActions`, `ShowsLayoutActions`, `Layout.Actions`, `Layout.ActionsShown`) and Task 3 (`EditAction`, `LayoutEditor.Actions`);
  - Task 5 (`EditorKey`, `KeyStep`, `BarSettings`, `BarLayouts`);
  - plan 13 (`FacetBridge.OpenKvSwitcher`, `KvSwitcherUsable`, `KvEditorPage.Switcher`) and plan 14 (`QuartzShell`'s `WaitingImpl()`, `UICore.NewMenuWanted`).
- Produces:

```csharp
// PrismBridge (PrismBridge.Layout.cs). Wrappers in every flavour; bodies under #if !IL2CPP && !QUARTZ_KEYVIEWER
internal static bool LayoutBarReady { [NoInlining] get; }   // UiAvailable && !layoutOff && !barOff && BarUi && (!Available || HostShowsBar())
internal static bool BarUiReady { get; }                    // UiAvailable && !barOff && BarUi: Quartz's own editor may wire the bar
internal static string BarOffReason { get; }                // null, or "prismlib", "prismlib-ui", "no-editor"
internal static void BarOff(string reason, Exception e);    // once per run; logs "Quartz's layout bar off (<reason>): <e?.Message ?? reason sentence>"
#if DEBUG
internal static int BarOffLogs;                             // lines BarOff wrote: the old-copy check counts this, not the 1000-line log ring
#endif
// private: int barUi (0 unprobed, 1 yes, 2 no); BarUi probes once with [NoInlining] bool BarUiImpl() => typeof(LayoutEditor).GetProperty("Actions") != null,
//            and a miss calls BarOff("prismlib-ui", null) itself, so an older PrismLib.UI is logged with or without PrismLib.dll;
//          [NoInlining] void DescribeBarImpl(): DescribeLayoutActions(QuartzLayoutBar.LayoutActions()), then ShowsLayoutActions();
//          [NoInlining] bool HostShowsBarImpl(): owner == null || owner == Id || Layout.ActionsShown, where owner = Claims.OwnerOf(LayoutEditor);
//            false logs "[Layout] <owner> hosts the layout editor without the action bar: the menu hotkey opens the hub" once per owner;
//          void WireBar(): BarUi false -> nothing more (the probe logged it); else try DescribeBarImpl() catch -> BarOff("prismlib", e).
// QuartzLayoutBar (QuartzLayoutBar.cs): a static class, not partial
internal static IEnumerable<EditAction> OwnActions();       // Settings; Layouts only when FacetBridge.KvSwitcherUsable() at describe time
[NoInlining] internal static List<PrismLib.LayoutAction> LayoutActions();   // OwnActions as LayoutActions, field for field
[NoInlining] private static IEnumerable<EditAction> AllActions();           // Layout.Actions() through ToEditAction
[NoInlining] private static EditAction ToEditAction(string owner, PrismLib.LayoutAction a);
[NoInlining] internal static void Wire(LayoutEditor e, bool all);           // e.Actions = all ? AllActions : OwnActions
internal static float[] Accent();                           // MainCore.Conf.GetAccentColor() as {r, g, b, a}
internal static void Settings();   // MenuHandOff.FromHub = false; then, as HubSettings does: with UICore.NewMenuWanted, FacetBridge.OpenNewMenu()
                                   // and done if FacetBridge.NewMenuVisible(); otherwise UICore.Open()
internal static void Layouts();    // FacetBridge.KvSwitcherUsable() ? FacetBridge.OpenKvSwitcher() : Settings()
// LayoutHotkey (Quartz/UI/LayoutHotkey.cs, every flavour). It names no QuartzShell and no LayoutEditorProbe.
internal static class LayoutHotkey {
    internal static readonly PrismRules.EditorKey Key = new();
    internal static void Queue(Action run);   // a bar button: Key.Queue(); run once the session has ended
    internal static void Cancel();            // Key.Cancel(); drops a queued run
    internal static void Tick();              // per frame from HandleUpdate; returns at once unless Key.Busy
    internal static bool EditorShown();       // PrismBridge.UiAvailable && EditorShownImpl()
    // private: [NoInlining] bool EditorShownImpl() => LayoutEditorProbe.Shown() (false under IL2CPP);
    //          [NoInlining] void ForgetProbe() => LayoutEditorProbe.Forget() (nothing under IL2CPP);
    //          void OpenEditor(): Key.Request(); PrismBridge.OpenLayoutEditor(); if(PrismBridge.UiAvailable) ForgetProbe();
}
// LayoutEditorProbe (Quartz/UI/LayoutEditorProbe.cs, #if !IL2CPP as now)
internal static bool Shown();    // true when any kept PrismLayoutEditor root is displayed
internal static void Forget();   // the next calls rescan, until one finds a displayed root or 10 frames have passed
// FacetBridge: [NoInlining] public static bool KvSwitcherVisible(); [NoInlining] public static void HideKvSwitcher(); [NoInlining] public static bool LayoutWaiting();
//   each `state == 1` and a try whose catch calls Fail(e), as NewMenuVisible; LayoutWaiting's Impl reads QuartzShell.WaitingForLayout
// KvEditorDoor: [NoInlining] internal static bool SwitcherVisible(); [NoInlining] internal static void HideSwitcher();
//   each behind `Usable` and a try, as the door's other entries; KvEditorPage.Switcher is named only in their Impls
// QuartzShell: internal static bool WaitingForLayout => shell != null && WaitingImpl();
```

- **Quartz's actions.** `Owner = PrismBridge.Id`, `Accent = Accent`.
  - Settings: `Id = PrismRules.BarSettings`, `Label = "Settings"`, `Run = () => LayoutHotkey.Queue(Settings)`.
  - Layouts: `Id = PrismRules.BarLayouts`, `Label = "Layouts"`, `Run = () => LayoutHotkey.Queue(Layouts)`.
- **`LayoutEditorProbe`.** Every host builds its own `UIDocument` named `PrismLayoutEditor`, and a hidden one keeps its panel, so the probe keeps a list of every such root instead of the first.
  - It rescans when the list is empty, when a kept root has lost its panel, and on each call after `Forget()` until a displayed root is found or 10 frames have passed. Otherwise it reads the kept roots only.
  - `Shown()` is true when any kept root's `display` is not `None`.
- **`LayoutHotkey.Tick`.**
  - Return while `!Key.Busy`.
  - Otherwise `Key.Step(UICore.SharedLayoutOpen, EditorShown(), showing)`, where `showing` is `UICore.MenuShowing || (UICore.CanvasObj != null && UICore.CanvasObj.activeSelf) || FacetBridge.KvSwitcherVisible() || FacetBridge.LayoutWaiting()`. The canvas term holds the way back until the classic panel's slide-out has ended.
  - The KeyViewer flavour compiles `FacetUi` but ships no Facet, and `QuartzShell` has Facet-typed members, so a method naming it would throw on every frame there. Hence the two doors above.
  - On its result:
    - **`Run`:** run the queued `Action` in a try/catch that logs `[Layout] a layout bar action failed: {e}`.
    - **`Dropped`:** forget it, and log `[Layout] a layout bar action was dropped: the editor's session did not end within 120 frames`.
    - **`Return`:** in a level (`GameStats.InGame`), `Key.Cancel()` and nothing more; otherwise `OpenEditor()`.
    - **`GaveUp`:** `PrismBridge.BarOff("no-editor", null)`. With the probe following every document, this means the host's editor never showed; the next press goes to the hub.
- [ ] **Step 1: Re-read** `QuartzShell.cs`, `FacetBridge.cs`, `KvEditorDoor.cs`, `UICore.cs`, `UICore.Visibility.cs` and `LayoutEditorProbe.cs` at HEAD.
- [ ] **Step 2: Write the failing checks** in `PrismSelfTestChecks.Bar.cs` as `internal static IEnumerator Bar(Action<string, bool, string> check, Action<string> info)`.
  - PrismLib types are named only in NoInlining helpers in this file, as in `PrismSelfTestChecks.Layout.cs`. `LayoutAction` and `EditAction` also follow Global Constraints, "Compiler-made classes": loops, no lambdas over them, never an iterator local, because `PrismSelfTestChecks` is partial and `Bar` is an iterator.
  - The editor's root is the displayed `UIDocument` named `PrismLayoutEditor`. In run A two exist (CamDisplay's and Quartz's), so pick the one whose root is not `display: none`, never the first found. Buttons are pressed with `FacetSelfTestChecks.Submit`.
  - **First:** `info($"bar: lib={typeof(PrismLib.Prism).Assembly.Location} actions={(typeof(PrismLib.Layout).GetMethod("Actions") != null ? "yes" : "no")}")` through a NoInlining helper.
  - **Old-copy branch** (`PrismBridge.BarOffReason != null` at the start). It changes no setting, so it runs before the keep below:
    - `bar: an older PrismLib leaves the bar off with one log line`: `PrismBridge.BarOffLogs == 1`. A counter, because the startup line can have left the 1000-line `QuartzLogger.Recent()` ring by now. Report the reason with `info`.
    - `bar: the editor still opens without the bar`: `PrismBridge.OpenLayoutEditor()`, wait 5 frames: `LayoutHotkey.EditorShown()`. Close it once with `Ui.CloseTop()`.
    - Then `yield break`.
  - **The keep.** Everything below runs as `HoldOverNewMenu` does (`FacetSelfTestChecks.HandOff.cs`): `MainCore.ConfMgr.Save()`, keep the settings file's bytes and `ExperimentalNewMenu`, then a `try`/`finally`. The switch is set and restored through `UICore.SetNewMenuSwitch`, which saves. The `finally`:
    - sets `MenuHandOff.ReturnTo = None`;
    - runs `LayoutHotkey.Cancel()`, `QuartzShell.Hide()` and `FacetBridge.HideKvSwitcher()`;
    - closes the editor **once**: `if(LayoutHotkey.EditorShown()) Ui.CloseTop();`. Never a loop: an iterator's `finally` cannot yield, and `CloseTop` acts once per frame, so a loop would hang the game;
    - restores the switch, then `MainCore.ConfMgr.CancelPendingSave()`.

    After the `finally`: poll up to 10 frames, then `bar: the editor is closed after the section` (`!LayoutHotkey.EditorShown()`). Settle 1 s as `HoldOverNewMenu` does, `MainCore.ConfMgr.Save()`, then `bar: the player's settings file is as before the section` (`FacetSelfTestChecks.SameBytes`).
  - **Registry:**
    - `bar: Quartz describes its buttons`: Quartz's entries in `Layout.Actions()`, as `id=label`, equal `["settings=Settings", "layouts=Layouts"]`, or `["settings=Settings"]` when `!FacetBridge.KvSwitcherUsable()`.
    - `bar: the editor's host shows the bar`: `PrismBridge.LayoutBarReady && Layout.ActionsShown`. Report `info("bar: host=" + LayoutHost())`.
  - **Per host:** run this for the current holder, then for Quartz. Release and restore the holder as `BothWays` does (`HeldBy`, `ReleaseOwner`, wait ≤ 1.5 s for Quartz's retry, `GiveBack`). When Quartz already holds the claim, run it once. `<host>` is `LayoutHost()`. With the new menu switched on, each pass:
    1. `PrismBridge.OpenLayoutEditor()`, wait 5 frames. On the Quartz pass only: `bar: the probe follows the host that shows the editor`: `LayoutHotkey.EditorShown() == QuartzLayout.Visible`, with the other host's hidden editor still alive (run A; in run C it holds trivially).
    2. `bar (<host>): Quartz's group shows its buttons in Quartz's words`: `layout-bar-Quartz` holds `layout-action-Quartz-settings` with text `MainCore.Tr.Get("SETTINGS", "Settings")`, and, when usable, `layout-action-Quartz-layouts` with `MainCore.Tr.Get("MENU_KVE_LAYOUTS", "Layouts")`.
    3. `bar (<host>): Quartz's group wears Quartz's accent`: `Theme.For(group).Accent` is within 0.01 of `MainCore.Conf.GetAccentColor()` on r, g and b.
    4. Submit Settings. Poll up to 30 frames for `FacetBridge.NewMenuVisible()`, recording `UICore.IsArranging` on its first visible frame. `bar (<host>): Settings closes the editor and opens the new menu once the session has ended`: it became visible, `IsArranging` was false then, and `!LayoutHotkey.EditorShown()`.
    5. `QuartzShell.Hide()`, then poll up to 30 frames for `LayoutHotkey.EditorShown()`. `bar (<host>): closing the menu brings the editor back`: shown, and `LayoutHotkey.Key.Ours` once `Key.Requested` has cleared.
    6. When usable, submit Layouts and poll as in step 4. `bar (<host>): Layouts opens the switcher once the session has ended`: `FacetBridge.KvSwitcherVisible()`, with `IsArranging` false on its first visible frame. Then `FacetBridge.HideKvSwitcher()` and poll. `bar (<host>): closing the switcher brings the editor back`.
    7. `Ui.CloseTop()`, wait 5 frames: `bar (<host>): Escape on the way back closes it for good`: `!EditorShown() && !UICore.SharedLayoutOpen && !LayoutHotkey.Key.Busy`.
  - **Dismiss:** open the editor, submit Settings, and wait until the menu is visible. Run `UICore.Dismiss()`, then wait 10 frames. `bar: a dismiss ends the trip: nothing comes back`: `!FacetBridge.NewMenuVisible() && !LayoutHotkey.EditorShown() && !LayoutHotkey.Key.Busy`.
  - **Switch off mid-trip:** open the editor, submit Settings, and wait until the menu is visible. `UICore.SetNewMenuSwitch(false)`, `QuartzShell.Hide()`, wait 10 frames, then `UICore.SetNewMenuSwitch(true)`. `bar: switching the new menu off mid-trip ends it: nothing comes back`: `!LayoutHotkey.EditorShown() && !LayoutHotkey.Key.Busy`.
- [ ] **Step 3: Run** the self-test run, A, with `prism-selftest`. Expected: FAIL. The Quartz build fails (`LayoutHotkey` is not defined), and the game is not launched. Then `cd F && tools/rig-guard.sh post "$GUARD"` anyway: every md5 identical.
- [ ] **Step 4: Implement** the Interfaces and rules above. Before it, run Step 6's grep once: every hit is in `PrismSelfTestChecks.Bar.cs`.
- [ ] **Step 5: Regenerate stubs** per Global Constraints, now that Release code names the new types. Expected: the five entries listed there appear; restore every other hunk from HEAD. Commit `stubs/` alone: `chore: regenerate stubs for the layout action bar`.
- [ ] **Step 6: Offline.**
  - `scripts/test.sh`, `python3 scripts/check_conventions.py`, and the Quartz build set (Global Constraints). Expected: pass, all `ok:`, `0 Warning(s)`.
  - `grep -rnE "EditAction|LayoutAction|Layout\.Actions\b|LayoutEditor[A-Za-z_.]*\.Actions\b|ShowsLayoutActions|ActionsShown|DescribeLayoutActions" Quartz --include='*.cs'`: every hit is in `QuartzLayoutBar.cs`, `PrismBridge.Layout.cs` or `PrismSelfTestChecks.Bar.cs`, and outside `QuartzLayoutBar` each one is inside a NoInlining helper.
  - `grep -n "QuartzShell\|LayoutEditorProbe" Quartz/UI/LayoutHotkey.cs` prints only the line inside `EditorShownImpl` and the one inside `ForgetProbe`.
  - **Compiler-made fields.** `cd Q && dotnet build Quartz/Quartz.csproj -c Release -p:AutoInstall=false`. Then, for `<dll>` = `Quartz/bin/Release/netstandard2.1/Quartz.dll`: `W=$(mktemp -d) && cp <dll> P/PrismLib/bin/Release/PrismLib.dll P/PrismLib.UI/bin/Release/PrismLib.UI.dll F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll "$W/"`, and `monodis --fields "$W/Quartz.dll" | grep -E 'EditAction|LayoutAction' | grep -vE '__(AllActions|OwnActions):'` prints nothing. The libraries sit beside it so monodis can print field types; the two allowed fields are `QuartzLayoutBar`'s own method-group caches.
  - **Older PrismLib.UI:** `W=$(mktemp -d) && cp Q/Quartz/bin/Release/netstandard2.1/Quartz.dll "$B/old-ui/PrismLib.UI.dll" "$W/"`, then `cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.Prism.QuartzLayout Open Tick Reload Shutdown`. Expected: `OK`.
- [ ] **Step 7: In game.**
  - Run A, then run C, each with `prism-selftest` and then `facet-selftest`.
  - Before the first launch, run the compiler-made-field check on the Debug build the run block made (`Quartz/bin/Debug ML/netstandard2.1/Quartz.dll`, which holds the self-test code). A hit: no launch, `rig-guard post`, fix, start again.
  - Expected: `fail=0`. Every `bar` check passes; in A the host is CamDisplay, and in C it is Quartz.
  - The `comm -23` parity against each baseline prints nothing.
- [ ] **Step 8: Commit** in Q:
  - `feat: offer Quartz's Settings and Layouts on the shared layout editor's bar` (`QuartzLayout.cs`, `QuartzLayoutBar.cs`, `PrismBridge*.cs`, `LayoutHotkey.cs`, `LayoutEditorProbe.cs`, `FacetBridge.cs`, `KvEditorDoor.cs`, `QuartzShell.cs`, `UICore.cs`, `UICore.Visibility.cs`), after Step 5's stub commit;
  - `test: check Quartz's buttons on the shared layout editor` (`PrismSelfTestChecks.Bar.cs`, `PrismSelfTest.cs`, `FacetSelfTestChecks.EffectRemover.cs`).

### Task 7: The menu hotkey's route

**Files:**
- Modify:
  - `Q/Quartz/UI/LayoutHotkey.cs`;
  - `Q/Quartz/UI/UICore.Visibility.cs` (`ToggleHotkeyAllowed`, and the press in `HandleUpdate`);
  - `Q/Quartz/Prism/PrismBridge.Layout.cs` (`CloseLayoutEditor`);
  - `Q/Quartz/Prism/QuartzLayout.cs` (`Close`);
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.HandOff.cs` (`ForceHub` in `SwitchHandOff`);
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.cs` (`yield return AltK(check);` after `SwitchHandOff(check)`);
  - `Q/Quartz/Prism/PrismSelfTestChecks.Bar.cs`.
- Create: `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.AltK.cs` (`#if DEBUG && !IL2CPP`).

**Interfaces:**
- Consumes: Task 5 (`Route`, `Request`, `HotkeyRoute`); Task 6 (`LayoutHotkey.Key`, `Cancel`, `EditorShown`, `OpenEditor`, `PrismBridge.LayoutBarReady`, `FacetBridge.HideKvSwitcher`).
- Produces:

```csharp
internal static class LayoutHotkey {   // added to Task 6's class
#if DEBUG
    internal static bool ForceHub;     // the hub self-tests: the hotkey keeps its old meaning while they run
#endif
    internal static bool Ours => Key.Ours;
    // UICore.NewMenuWanted && PrismBridge.LayoutBarReady, and `&& !ForceHub` inside its own #if DEBUG (ForceHub exists only there)
    internal static bool Door { get; }
    // Door read once. !door && !Key.Busy: Toggle, with no probe (the old path stays as it was);
    // otherwise Key.Route(door, UICore.SharedLayoutOpen, EditorShown(), UICore.MenuShowing)
    internal static PrismRules.HotkeyRoute Route();
    internal static void Press(PrismRules.HotkeyRoute r);   // acts on the route HandleUpdate computed
}
// UICore
internal static bool ToggleHotkeyAllowed(bool modHeld, bool down, bool sessionOk = false);
//   modHeld && down && !UIInputBlocker.IsEditing && !Keybind.Capturing && !KeyCaptureCoordinator.ReleasedThisFrame && (sessionOk || !SharedLayoutOpen)
// PrismBridge
// Quartz's own editor when it shows: CloseEditorImpl, reached only while UiAvailable && !layoutOff, in a try with LayoutOff on a throw;
// else FacetBridge.HandleEscape()
[NoInlining] internal static void CloseLayoutEditor();
// QuartzLayout
internal static bool Close();                            // hides its editor; false when it was not showing
```

- **`Press`:**
  - `Toggle`: `UICore.Toggle()`.
  - `OpenEditor`: `OpenEditor()` (Task 6: request, open, and let the probe rescan).
  - `CloseEditor`: `PrismBridge.CloseLayoutEditor()`.
  - `Shut`: `Cancel(); MenuHandOff.ReturnTo = MenuHandOff.Menu.None; FacetBridge.HideKvSwitcher(); UICore.Dismiss();`.
  - `Ignore`: nothing.
- **`HandleUpdate`.** The press block becomes:

  ```csharp
  if(ToggleHotkeyAllowed(modHeld, down, LayoutHotkey.Ours)) {
      var route = LayoutHotkey.Route();
      holdingToggle = route == PrismRules.HotkeyRoute.OpenEditor
          || (route == PrismRules.HotkeyRoute.Toggle && !FacetBridge.NewMenuVisible());
      LayoutHotkey.Press(route);
      holdStartTime = Time.unscaledTime;
  }
  ```

  Extend the comment above it: only a press that opens something resets the classic panel's size when held. One that hides the new menu, closes the editor, shuts a trip or is ignored does not. The route decides, because `SharedLayoutOpen` is inferred from Quartz's own box reads and misses an editor showing none of Quartz's targets.
- **Existing callers** keep `ToggleHotkeyAllowed(modHeld, down)`, so it stays false in any session. That covers `KvSwitcherHotkey.Allowed` and the checks `arrange: the hotkey is ignored during a session`, `menu hotkey does not toggle while typing` and `the menu hotkey does not toggle while typing in the new menu's search box`.
- [ ] **Step 1: Write the failing checks.**
  - **`SwitchHandOff`:** `LayoutHotkey.ForceHub = true;` as the first line inside its `try`, and `false` in its `finally`.
  - **`FacetSelfTestChecks.AltK.cs`:** `private static IEnumerator AltK(Action<string, bool, string> check)`, shaped like `HoldOverNewMenu`.
    - Setup, in this order: keep the file's bytes, the sizes and `ExperimentalNewMenu`; `UICore.SetNewMenuSwitch(true)`, then `MainCore.ConfMgr.Save()`, so its save lands while the player's hotkey is still set; only then take a free key of F13–F15, with modifier `None`, as the hotkey.
    - The `finally`: `HoldKey(KeyCode.None)`, `LayoutHotkey.Cancel()`, `QuartzShell.Hide()`, and the editor closed **once** (`if(LayoutHotkey.EditorShown()) PrismBridge.CloseLayoutEditor();`, never a loop, as in Task 6). Then put back the hotkey and the sizes first, the switch after them (through `SetNewMenuSwitch`), then `MainCore.ConfMgr.CancelPendingSave()`.
    - Every press is `PressNextFrame(key)` followed by 5 frames; holds use the `Hold()` pattern from `HoldOverNewMenu`.
    - With `!PrismBridge.LayoutBarReady`, check only `alt+k: with the bar off the hotkey opens the hub` (`AtHub()`), close it with `UICore.Toggle()`, and skip to the restore. Otherwise:
      1. `alt+k: the hotkey opens the shared layout editor, not the hub`: `LayoutHotkey.EditorShown() && UICore.SharedLayoutOpen && !UICore.IsReorganizing && LayoutHotkey.Ours`.
      2. `alt+k: the hotkey again closes the session it opened`: press, then `AllShut() && !LayoutHotkey.EditorShown()`. Here the editor's surface holds the input gate, so this also proves the press reached Quartz.
      3. `alt+k: holding it opens the editor and still resets the classic panel's saved size`: set the known size, hold. The editor shows and the size reads `(0, 0, 0, 0)`.
      4. `alt+k: holding it to close the editor leaves the classic panel's saved size alone`: set the known size, hold. All shut, and the size is still the known one.
      5. `alt+k: typing in the new menu's search box keeps the hotkey from acting`: `FacetBridge.OpenNewMenu()`, focus its search field as `FacetSelfTestChecks.Search.cs` does, press. The menu is still visible and `!LayoutHotkey.EditorShown()`. Blur, then `QuartzShell.Hide()`.
      6. `alt+k: during a session the hotkey did not open, it does nothing`: `PrismBridge.OpenLayoutEditor()`, 5 frames, press. The editor still shows. Close it with `FacetBridge.HandleEscape()`.
      7. `alt+k: over the menu a bar trip opened, the hotkey shuts everything and nothing comes back`: press to open, submit `layout-action-Quartz-settings`, poll until the menu is visible, press, wait 10 frames. `AllShut() && !LayoutHotkey.EditorShown() && !LayoutHotkey.Key.Busy`.
      8. `alt+k: with the new menu off, the hotkey opens the classic hub`: `UICore.SetNewMenuSwitch(false)`, press: `AtHub()`. Close with `UICore.Toggle()`.
    - Checks 5, 6 and 8 already hold on today's code: they are regression guards, not expected red.
    - After the `finally`: poll up to 10 frames, then `alt+k: the editor is closed after the section` (`!LayoutHotkey.EditorShown()`). Then the settle loop `HoldOverNewMenu` uses, `MainCore.ConfMgr.Save()`, and `alt+k: the player's hotkey, panel size and settings file are as before the presses` (`SameBytes`).
  - **`PrismSelfTestChecks.Bar.cs`, old-copy branch:** `bar: with the bar off the menu hotkey goes to the hub`: `!LayoutHotkey.Door && LayoutHotkey.Route() == HotkeyRoute.Toggle`. It reads no switch, so the branch still changes no setting.
  - **`PrismSelfTestChecks.Bar.cs`:** a final step inside the keep, `bar: a host without the bar sends the hotkey to the hub, logged once`.
    - Let go of the claim without touching the holder's other claims:
      - when Quartz holds it (run C), `PrismBridge.ReleaseLayoutClaimImpl()` only. Never `ReleaseOwner`, which also takes Quartz's debug-window claim, and after which `GiveBack` re-claims through a fresh handle and leaves Quartz's own `layoutClaim` null for the rest of the run;
      - when another mod holds it (run A), `HeldBy` and `ReleaseOwner`, as Task 6 does.
    - In the same frame, register `PrismLib.Prism.Register("BarlessHost", new Version(0, 0, 1))` and take the `LayoutEditor` claim for it (NoInlining helper).
    - Read `PrismBridge.LayoutBarReady` twice. Expected: false both times, `LayoutHotkey.Route() == HotkeyRoute.Toggle` with the switch on, and exactly one `QuartzLogger.Recent()` line containing `BarlessHost hosts the layout editor without the action bar` (written during this step, so the ring still holds it).
    - Then `PrismLib.Claims.ReleaseAll("BarlessHost")`.
      - Run C: wait at most 1.5 s for Quartz's own retry to claim again, then `bar: Quartz hosts the editor again after a barless host`: `LayoutHost() == PrismBridge.Id && PrismBridge.LayoutClaimed`.
      - Run A: `GiveBack` the holder, as Task 6 does.
    - `BarlessHost` stays in PrismLib's mod list for the rest of the run; it described nothing.
- [ ] **Step 2: Run** the self-test run, A, `facet-selftest`. Expected: FAIL. The build fails (`LayoutHotkey.ForceHub` is not defined), and the game is not launched. Then `cd F && tools/rig-guard.sh post "$GUARD"` anyway: every md5 identical.
- [ ] **Step 3: Implement** the Interfaces and rules above.
- [ ] **Step 4: Offline** as in Task 6, Step 6, plus `tools/gen-stubs.sh --check`. Expected: no drift. If it reports any, regenerate as in Task 6 Step 5 and commit that before Step 6's commits.
- [ ] **Step 5: In game.**
  - Run A, then run C, each with `facet-selftest` and then `prism-selftest`.
  - Expected: `fail=0`. Every `alt+k` and `bar` check passes. Every hub check from `SwitchHandOff` (including `holding it with nothing open opens the hub and still resets the classic panel's saved size`) passes under `ForceHub`.
  - Parity prints nothing.
- [ ] **Step 6: Commit** in Q:
  - `feat: open the shared layout editor on the menu hotkey when the new menu is on` (`LayoutHotkey.cs`, `UICore.Visibility.cs`, `PrismBridge.Layout.cs`, `QuartzLayout.cs`);
  - `test: check the menu hotkey's route to the shared layout editor` (the self-test files).

### Task 8: Final runs, older copies and docs

**Files:**
- Modify: `Q/agents/project.md` ("Prism").

**Interfaces:**
- Consumes: everything above.
- Produces: the final report.

- [ ] **Step 1: check-bridge** on fresh Release builds of `Q/Quartz/bin/Release/netstandard2.1/Quartz.dll` and `Q/Quartz/bin/umm/Release/netstandard2.1/QuartzUmm.dll`, each normal and with `NO_UI=1`:

```bash
cd Q && dotnet build Quartz/Quartz.csproj -c Release -p:AutoInstall=false && dotnet build Quartz/Quartz.csproj -c Release -p:LoaderTarget=UMM -p:AutoInstall=false
M="Init Register Tick Shutdown Exempt TryPhysical ToggleDebug TogglePrismSettings OpenLayoutEditor TouchLayout get_UiAvailable TickAnim WearSuite OpenPrismSettings get_ShellAvailable get_LayoutBarReady get_BarUiReady get_BarOffReason BarOff CloseLayoutEditor"
cd P && ./tools/check-bridge.sh <dll> Quartz.Prism.PrismBridge $M
cd P && ./tools/check-bridge.sh <dll> Quartz.UI.LayoutHotkey Tick Press Cancel Queue Route get_Door EditorShown
```

  Add to `M` any ungated wrapper that `git -C Q log -p <Task 1's Q head>..HEAD -- Quartz/Prism/PrismBridge*.cs` shows. Then do the same with the older PrismLib.UI beside Quartz:

```bash
W=$(mktemp -d) && cp Q/Quartz/bin/Release/netstandard2.1/Quartz.dll "$B/old-ui/PrismLib.UI.dll" "$W/"
cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.Prism.QuartzLayout Open Tick Reload Shutdown Close
cd P && ./tools/check-bridge.sh "$W/Quartz.dll" Quartz.UI.LayoutHotkey Tick Press
```

  Expected: every run ends `OK`. Task 4's CamDisplay runs also pass again on a fresh build.
- [ ] **Step 2: Offline and flavours.**
  - `cd P && ./dev.sh`: `ALL PASS`.
  - `cd Q && scripts/test.sh`, `python3 scripts/check_conventions.py`, the Quartz build set (Global Constraints: the KeyViewer flavour and IL2CPP among them), and Task 6 Step 6's grep and compiler-made-field checks: pass, all `ok:`, `0 Warning(s)`, nothing printed.
  - `cd C && tools/test.sh`: pass.
- [ ] **Step 3: In game.**
  - The probe run: `AUTOTEST DONE … fail=0`, and probe parity.
  - Runs A and C with `facet-selftest` and `prism-selftest`: `fail=0`, parity, and `[perf] new menu first open` ≤ 50 ms in run C.
  - Run F with `prism-selftest`:
    - `fail=0`;
    - the old-copy branch ran, with reason `prismlib-ui`;
    - Quartz's log (`$G/MelonLoader/Latest.log`) has exactly one `Quartz's layout bar off` line and no `Facet unavailable` line.
  - Run U with `prism-selftest`:
    - `fail=0`, with the old-copy branch and reason `prismlib-ui`, and `bar: with the bar off the menu hotkey goes to the hub` PASS;
    - `Latest.log` has exactly one `Quartz's layout bar off` line;
    - this launch's CamDisplay lines (`tail -n +$((N+1)) "$CAMLOG"`) hold exactly one `layout action bar off` line.
  - Run H with `prism-selftest`:
    - `INFO bar: lib=… actions=no`;
    - `fail=0`, with the old-copy branch and reason `prismlib`;
    - this launch's CamDisplay lines hold exactly one `layout action bar off` line.
  - After each of C, F, U and H: every md5 identical.
- [ ] **Step 4: Docs.** In `Q/agents/project.md` "Prism", beside plans 13's and 14's sentences, add:
  - The layout editor's action bar (`LayoutAction`, `EditAction`, `LayoutEditor.Actions`, `Layout.ActionsShown`) is reached only from NoInlining helpers in `PrismBridge.Layout.cs` and from the non-partial `QuartzLayoutBar`, after the bar probe. No lambda or method group typed over those types sits in a partial class, whose shared `<>c`/`<>O` would then fail to load on an older copy.
  - A failure turns the bar off for the run with one line, and the menu hotkey then opens the hub.
  - `LayoutHotkey` holds the hotkey's route and the way back.

  Commit in Q: `docs: note the layout editor bar's door`.
- [ ] **Step 5: Report** (no commit):
  - the heads before and after, and every `DONE` and `[perf]` line;
  - the API this plan adds:
    - PrismLib.dll: `LayoutAction`, `ModHandle.DescribeLayoutActions/ShowsLayoutActions`, `Layout.Actions/ActionsShown`;
    - PrismLib.UI: `EditAction`, `LayoutEditor.Actions`;
    - Quartz: `PrismRules.EditorKey`, `LayoutHotkey`, `PrismBridge.LayoutBarReady/CloseLayoutEditor`, `ToggleHotkeyAllowed(…, sessionOk)`;
  - **versions:** this is additive public API in both PrismLib assemblies. `Prism.cs`'s rule makes the next PrismLib release a minor (0.4.0), and `agents/commits.md`'s default step makes it 0.3.13. The user decides the number; nothing was stamped. A bump is **required**, not merely advised, before any CamDisplay or Quartz release that relies on the bar: with equal assembly versions the bootstrap cannot converge the PrismLib.UI copies, so whether the bar exists would depend on which mod's copy loads first. Facet is unchanged, so R21 does not apply.
  - **release order:** PrismLib first, then CamDisplay and Quartz. Both work on an older PrismLib, with the bar off and the hotkey on the hub. While a released CamDisplay built before the bar holds the claim, Alt+K still opens the hub.
  - **a choice for the user:** Alt+K does nothing in an editor that the new menu's Edit layout opened ("Calls" 4). Offer `LayoutHotkey.Key.Request()` in `QuartzShell.EditLayout` as an option, so Alt+K closes that editor too.
  - **follow-ups:** CamDisplay's own buttons ("Calls" 9), and Topaz's buttons in plan 15 ("For plan 15").

## Self-review

- **The user's request and the ruling.**
  - Alt+K opens the editor when the new menu is wanted, `UiAvailable` holds and the layout half is on: Task 7 `Door` (with `LayoutBarReady`, Task 6).
  - The per-mod registry is in PrismLib.dll and the bridges convert: Tasks 2–4 and 6.
  - Alt+K again closes the session it opened, and Escape works as today: Tasks 5 and 7, and Task 3's Escape check.
  - The classic hub remains when the new menu is off or the door is shut, and plan 13's hub Layouts button is untouched: Task 7 check 8, and the `ForceHub` hand-off checks.
  - The bar is placed off the HUD (Task 3 placement), grouped by mod with each mod's theme and words (Task 3), and takes no keys (Task 3).
  - Older copies give the hub with one log line: Tasks 6–8, runs F, U and H. A host built before the bar: Task 7's barless step.
  - The hand-off back to where the player came from, and every way a trip ends (hotkey, dismiss, switch off, another session, a level): Tasks 5 and 6.
  - Two hosts' editor documents in one run: Task 6's probe and its `bar: the probe follows the host that shows the editor`.
  - Hold to reset and the typing and capture guards: Task 7; capture is unchanged in `ToggleHotkeyAllowed`.
  - Versions: Global Constraints, Task 8's report.
  - In-game checks with player data kept: Tasks 3, 6, 7 and 8 under the rig rules.
- **Plans 13 and 14 consumed exactly.**
  - `FacetBridge.OpenKvSwitcher/KvSwitcherUsable`, `KvEditorPage.Switcher` (plan 13 Task 10 "Opening") with `Visible`/`Hide`, `MENU_KVE_LAYOUTS` and `UICore.HubOpen`, which is left alone.
  - `UICore.NewMenuWanted` on `MenuAvailable()`, and `QuartzShell`'s `WaitingImpl()`, reached through `FacetBridge.LayoutWaiting()`.
  - `KvSwitcherHotkey.Allowed` keeps calling the two-argument `ToggleHotkeyAllowed`.
- **Types line up across tasks.**
  - `ModHandle.ShowsLayoutActions(bool on = true)` and `Layout.MarkShowsActions(mod, on)` (Task 2) are what Task 4's `MarkBar`/`UnmarkBar` and Task 6's `DescribeBarImpl` call.
  - `EditorKey.Route/Request/Queue/Cancel/Step/Busy/Ours/Requested/Pending/Away` (Task 5) are the names Tasks 6–7 use.
  - `LayoutHotkey.Key/Queue/Cancel/Tick/EditorShown/OpenEditor` (Task 6) and `Press(route)/Route/Door/Ours/ForceHub` (Task 7); `LayoutEditorProbe.Shown/Forget` (Task 6).
  - `PrismBridge.LayoutBarReady/BarUiReady/BarOffReason/BarOff/BarOffLogs` (Task 6) and `CloseLayoutEditor` (Task 7).
  - `QuartzLayoutBar.Wire/OwnActions/LayoutActions/Settings/Layouts/Accent` (Task 6) and `QuartzLayout.Close` (Task 7).
  - `FacetBridge.KvSwitcherVisible/HideKvSwitcher/LayoutWaiting` and `FacetSelfTestChecks.Submit/SameBytes` (Task 6) are what Task 7 uses.
  - The element names `layout-bar-<Owner>` and `layout-action-<Owner>-<Id>` are the same in Tasks 3, 6 and 7.
- **Placeholders.** None: every step names its files, commands and expected output.
- **Review Focus.** Each of the five lines names its checks in its owning task.
