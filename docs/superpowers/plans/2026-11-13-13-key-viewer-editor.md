# Key Viewer editor page and layout switcher for Quartz (plan 13) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Quartz's new-menu Key Viewer page gets the whole classic layout editor in a pinned right column, and a layout switcher window opens from the hub, the editor's menu bar and an unbound-by-default hotkey (spec G1 and G2, Quartz half).

**Architecture:**
- **PrismLib.UI (MIT) holds the frame once, written from behaviour:**
  - `KeyLayoutEditor<T>`: the menu bar with a "Layouts" button at its left, one tab strip with a Hands and a Feet group, the canvas host on Facet's `Canvas<T>`, the inspector container and the status line;
  - `KeyLayoutSwitcher<T>`: the switcher window.
  - Both talk to a mod's model only through `IKeyLayoutModel<T>`. Every label is a stable id with an English fallback; the model returns the string the mod's Facet host translates.
- **Quartz (GPL) implements the model** over `KvStore`/`KvDocument`/`KvElement`:
  - inspector rows for every classic row;
  - element drawing from fields;
  - import, export and presets.
  
  Every structural change is one Facet `History.Snapshot` step over the layout JSON. A restore replaces the document through `KvStore.Replace`, keeping live press counts. Steps are bound to a `KvEditEpoch` token, which changes only when something other than the editor replaces the document or changes its structure. The editor re-owns the token inside its own captures, before Facet records the step and validates it.
- **The KV page splits into columns:** the existing cards at about 36% on the left, the pinned editor at about 64% on the right. The classic editor, IL2CPP and the KeyViewer flavour are not touched.

**Tech Stack:**
- PrismLib.UI: an old-style csproj, xbuild 14 (Mono 6.14), `v4.8`, csc 3.9, written in C# 7.3 style (Global Constraints), Facet 0.2.
- Quartz: C# 12, `netstandard2.1`, `dotnet build`, Quartz.Tests on net10.0.
- In-game checks: Quartz's DEBUG `facet-selftest` and `facet-level-selftest` runs on the macOS MelonLoader + UMMBridge rig.

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read:
- G1 and G2;
- "Anti-goals" and "Constraints";
- "Calls made after review": "What is shared and what is mirrored", "Editor behaviour" and "Switcher";
- "Left to the builder".

**Plan 12 is consumed, not repeated.** Read its Interfaces blocks for every Facet name used here:
- `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/plans/2026-11-13-12-facet-key-viewer-parts.md`, Tasks 2, 5–9, 11–14.

Also read `F/CLAUDE.md`, `P/CLAUDE.md` ("Landmines", "Facet") and `Q/agents/project.md` ("The new menu", "Prism").

**Classic reference (Quartz, read-only):**
- `Q/Quartz/Features/KeyViewer/Editor/KvInspector*.cs` is the row source for Task 8.
- `KvCanvasView.cs` gives the look for Task 7.
- `Q/Quartz/Features/KeyViewer/PageKeyViewer.EditorTabs.cs` gives the tab actions for Task 9.
- `KvInspector.Toolbar.cs:140-160` shows how an element is inserted, for Task 7.

**Paths:**
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (branch `facet-0.2`; built, never edited here);
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`);
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`);
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`;
- **D** = `$G/UserData/Quartz`.

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

## Shared files with Plan 14

Plan 14 (`2026-11-13-14-shared-suite-shell.md`, written alongside this one) moves the shell into PrismLib.UI and executes after this plan; its "Shared files with Plan 13" table says what it does at each point below. This plan keeps its own files apart from `QuartzShell*.cs`, `Shell*.cs` and `QuartzHost.cs`. It touches only these shared or shell-adjacent points, each with a small, self-contained hunk:

| File | Touch | Task |
|---|---|---|
| `Q/Quartz/UI/FacetUi/QuartzShell.Pages.cs` | `PartlyMoved` (line 127) drops `"overlay.keyviewer"` | 6 |
| `Q/Quartz/UI/FacetUi/FacetBridge.cs` | four wrappers appended: `TickKvEditor`, `OpenKvSwitcher`, `ToggleKvSwitcher`, `KvSwitcherUsable` | 6, 10 |
| `Q/Quartz/UI/UICore.Visibility.cs` | two calls in `HandleUpdate`, right after `FacetBridge.TickNewMenu()` | 6, 10 |
| `Q/Quartz/UI/UICore.Reorganize.cs` | the hub's "Layouts" button; `HubSettings` becomes `HubOpen(string pageKey)` | 10 |
| `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.cs` | new section calls in `Run()` | 6–10 |
| `P/PrismLib.UI/PrismLib.UI.csproj` | `<Compile Include>` lines appended | 2–4 |

Not touched:
- `ShellPage.cs`, `ShellRows.cs` and `ShellSettings.cs`. The KV page writes its own header (four lines, the same call as `ShellPage`'s private `Header`).
- `QuartzShell.cs` and `QuartzHost.cs`. Labels reach the host as Quartz Lang keys, so no translator change is needed.

When the shell moves, the editor moves with no change: it builds into whatever `VisualElement` the page hands it.

## Calls this plan makes

Each is stated where it applies, too.

1. **Shell order.** The spec says Quartz moves onto the shared shell "in the same plan that adds its editor". Here the editor and the switcher are shared PrismLib.UI code now, and the shell move is Plan 14, which executes right after this plan. Both land on the same unmerged branches before any merge.
2. **Import and stale steps.** The spec's "a step does nothing once that document has been replaced (… import)" meets Quartz's import, which merges into the current document in place.
   - Import is an undoable snapshot step: the layout plus the Key Viewer settings it may change.
   - Steps go stale only when something other than the editor replaces the document (a profile switch, a load, the classic editor's undo) or changes its structure (the classic editor adding or removing elements or tabs).
3. **Languages.** The spec's "en/ko/zh/ja" meets Quartz, which has no ja and whose zh-CN is translator-owned (`Q/agents/i18n.md`).
   - New keys go into en-US and ko-KR only.
   - Every reused classic key keeps its zh-CN text.
4. **No preview pane.** The page drops its overlay preview pane: the right column is the editor, and the spec calls for a static canvas copy. The self-test's key-light check takes its own `OverlayPreview` lease.
5. **No usable editor.** When PrismLib.UI is missing, too old, or the door has failed, the right column shows the existing classic-editor card (`MENU_KV_EDITOR`). This follows the spec's "falls back to the classic menu".
6. **Switcher hotkey row.** It sits on the KV page's Key Viewer card, as a key row plus a modifier row. It is not on Settings, which is a Plan 14 file.
7. **No mouse buttons.** `KvInput` reads no mouse buttons, so Quartz's key rows capture keyboard keys only (spec "Calls made after review", Topaz parity).
8. **Card previews.** Each switcher card is one painted element: element rectangles in their fill and border colours, no labels. Thirty tabs of 108 keys would otherwise be 3,000 elements.
9. **Z-order.** Arrange's "Bring to Front" and "Send to Back" move the selection to the very top or bottom. `]` and `[` keep the canvas's one-step move.
10. **Double-click.** Classic's dead double-click on an element now arms that key's capture. On other kinds it does nothing.
11. **Tab clicks are undoable.** Clicking a tab in the strip shows it on screen too, as in classic, and is an undoable step, like a switcher click. Undo walks back through tab switches before it reaches earlier edits on another tab.

## Global Constraints

- **Repositories and branches.**
  - P on `suite-ui` and Q on `facet-preview`. F is only built, at its Plan 12 head.
  - Topaz, Sapphire and CamDisplay are not edited.
  - **Never push, never stash, reset or switch branches.**
- **Commits.**
  - Conventional Commits, split finely.
  - **No `Co-Authored-By` trailer and no AI attribution of any kind.**
  - Commit only the task's own files: name them in `git add`, never `-A`.
  - No private ruling or ledger ids anywhere. Cite the spec's sections.
- **Licences (spec "Constraints").** Facet and PrismLib are MIT. Quartz is GPL-3.0, and its key viewer code is mostly by koren and square3ang.
  - No Quartz key viewer code, strings or Lang text goes into PrismLib or Facet. P's files are written from behaviour, with generic names: layout, element, box.
  - P's English fallbacks are this plan's own words (Task 2).
  - `Q/Quartz/UI/FacetUi` is the user's own code. The new model files there are Quartz GPL code.
- **The classic editor stays untouched.**
  - No edit under `Q/Quartz/Features/KeyViewer/Editor/` or `PageKeyViewer*.cs`. Reading their internal API from the self-test is fine.
  - The only edits under `Features/KeyViewer/` are:
    - `Layout/KvDocument.cs`: two members;
    - two new `Layout/` files;
    - `FlushCounts` made `internal`.
  - IL2CPP and the KeyViewer flavour build unchanged:
    - new FacetUi files are `#if !IL2CPP`;
    - any file naming a PrismLib.UI type is `#if !IL2CPP && !QUARTZ_KEYVIEWER`, because that flavour does not reference PrismLib.UI.
- **Doors** (Q `agents/project.md` "Prism"; P `CLAUDE.md` landmines).
  - Quartz starts without PrismLib.UI, and an older PrismLib.UI loaded by another mod may lack every type this plan adds.
  - So Quartz reaches `KeyLayoutEditor<T>`, `KeyLayoutSwitcher<T>`, `IKeyLayoutModel<T>` and `KeyLayoutText` only from NoInlining `…Impl` methods in `KvEditorDoor`. Each runs after `PrismBridge.UiAvailable`, inside a try/catch that logs once and sets the door's `gone` flag.
  - No PrismLib.UI type appears in a field or signature of `KvEditorDoor`, `FacetBridge` or any class loaded before the door's check. `KvEditorPage` and the model classes may hold them, because only an `Impl` method loads them.
- **PrismLib.UI code** (Plan 14's rule, so the files Plan 14 touches next match).
  - C# 7.3 style: braced namespaces; no file-scoped namespaces, global usings, primary constructors, collection expressions, ranges, target-typed `new()`, `??=`, switch expressions, or `is not` / `is {}` patterns. Value tuples are fine.
  - `PrismLib.UI.Toolkit` has its own `Surface`, `Window`, `Nav`, `NavItem`, `Tabs`, `Popup`, `History`, `Ui`, `Theme`, `SearchIndex`, `Hit`, `Layer`, `Anim`, `Skin`, `Tex`, `Cursors`, `Words` and `Tokens`. Name Facet's fully (`Facet.History.Snapshot`, `Facet.NavItem`, `Facet.Layer.Window`) or alias them at the top (`using FWindow = Facet.Window;`). Public signatures say `Facet.X`.
  - A Quartz file that names a PrismLib.UI type imports it by alias (`using KeyLayoutText = PrismLib.UI.Toolkit.KeyLayoutText;`), never with `using PrismLib.UI.Toolkit;` beside `using Facet;`.
  - No public member names a UI Toolkit event type, `IVisualElementScheduledItem` or `ITextEdition`: Quartz's stubs cannot compile them.
  - Add each new file to `P/PrismLib.UI/PrismLib.UI.csproj`.
- **Quartz code.**
  - File-scoped namespaces, namespace = folder, and every file ≤ 500 lines.
  - No silent catch: log, or `Diag.Ignore(e)` after a log line.
  - Zero warnings, and `python3 scripts/check_conventions.py` prints all `ok:`.
  - `Quartz/UI/FacetUi/KeyViewerEditor/` is a new folder, namespace `Quartz.UI.FacetUi.KeyViewerEditor`.
- **Text.**
  - Every frame label is `model.Label(id, KeyLayoutText.English(id))`, handed to Facet as the label, so Quartz's host translates it as a Lang key.
  - Every `Snapshot` and `Step` this plan records passes `translate: model.Host.Translate` (in Quartz, `QuartzHost.Host.Translate`), or the undo tooltip shows the raw key.
  - PrismLib adds no `Words.cs` entries. If a task ever needs one, it goes through `Words.Own` with a -니다 Korean entry, and `grep -o '{ "[^"]*",' P/PrismLib.UI/Toolkit/Words.cs | sort | uniq -d` prints nothing.
  - Quartz Lang keys go into `Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json`, key for key, Korean in -요 for sentences. Menu nouns stay nouns.
  - Reuse the classic `KVI_*`/`KEYVIEWER_*` keys in the Task 6 table with Quartz's own wording ("Zoom +", "100%", "Hand", "Foot", "Export .json (DM Note)"), as the spec maps ids onto existing keys. zh-CN is never hand-edited.
  - `python3 scripts/validate_i18n.py Quartz/Resource/Export/Lang Quartz/Resource/Export/Lang/en-US.json` exits 0.
- **Behaviour pinned by the spec** (G1 and "Editor behaviour"):
  - the canvas updates every frame of a drag;
  - the overlay updates on release or through `KeyViewerOverlay.RequestLayoutRebuild`'s 0.2 s debounce, never per drag frame;
  - every edit is one undo step;
  - snapshot restores never roll back live press counts, and only explicit count edits record count steps;
  - no Knob in Insert, though existing Knobs stay editable;
  - right-click opens the context menu and right-drag pans (Canvas built-in);
  - the status line names the tab by its name.
- **Canvas constants:**
  - `Size` (900, 390), the classic `KvSnap.CanvasCenterX/Y` × 2;
  - `Grid` 5, `SnapDistance` 8, `SizeSnap` 4, `MinSize` 10 and `Limit` 8000, all Plan 12 defaults that equal `KvSnap`'s;
  - hidden elements at 0.35 opacity and the companion tab's ghosts at 0.18, as in `KvCanvas.cs:23-24`.
- **Performance** (asserted in Task 11 unless marked logged):
  - a synthetic drag of all 108 elements of the 108-key preset: mean ≤ 2 ms and worst ≤ 6 ms per move over 60 moves, measured around the event dispatch;
  - zero overlay rebuild requests during that drag, one after release;
  - multi-select inspector build over 108 keys ≤ 50 ms (also logged);
  - switcher open with ≥ 10 cards, one of them 108 keys, ≤ 100 ms (also logged);
  - KV page build: logged;
  - the existing `[perf] new menu first open` ≤ 50 ms still holds in the final run.
- **Self-tests never lose the player's layout** (anti-goal).
  - Every new section runs inside `KvGuard` (Task 6 creates it; Tasks 7 and 10 add their new fields to it), which:
    - at start, flushes counts and keeps `KvStore.Current.ToJson()`, `KeyViewerOverlay.Conf.Serialize()`, the new `CoreSettings` fields, `KvSnapToGrid` and `MainCore.Conf.FacetWindows`, then calls `Facet.History.Clear()`, so a failing check's `Undo()` never reaches an earlier check's step or the player's;
    - in `finally`, puts them back through `KvStore.Replace(KvDocument.Parse(saved))` (exactly the saved JSON, counts included), `Conf.Deserialize`, the saves and `KeyViewerOverlay.Rebuild()`, then clears History again;
    - checks that `KvStore.Current.ToJson()` equals the saved JSON.
  - Import and export files go to `Path.Combine(Path.GetTempPath(), "quartz-kv-selftest")`, deleted after, and never to the presets folder. No check opens a file dialog or Finder.
- **The rig** (every in-game step):
  - One game at a time.
  - **Agents never quit any game.** A hung launch returns NEEDS_CONTEXT with the pid.
  - Check that the screen is not locked first (`F/tools/rig-guard.sh wait` does both this and the next rule), and wait for the player's own game to exit.
  - Press Screen Time's "Ignore Limit". In a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only.
  - Back up and restore PrismLib `settings.txt` and every touched settings file by md5, keeping the player's play stats (`rig-guard.sh pre`/`post`).
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door the self-test already uses (`OnPage`, `FeaturesOn`).
  - `dev.sh` always gets an explicit `REPOS`.

## Review Focus

1. **Undo after something else changed the layout.** Edit in the new editor, then change the layout elsewhere: a profile switch, the classic editor adding a key, or a foreign `KvStore.Replace`. Ctrl+Z must not write into the wrong element, and the header's undo shows no stale step. After the editor's own structural edits and their undo, every earlier step is still live. Pinned in Task 5 offline and in Task 7 in game.
2. **Live counts through undo.** Keys pressed between an edit and its undo keep their counts. A Reset Count, undone, brings the old counts back. The overlay never shows a count from a replaced element. Pinned in Task 5 offline and in Task 7 in game.
3. **Nothing written per drag frame.** A drag of 108 elements makes no overlay rebuild request and no save until release, and stays inside the move budget. Pinned in Tasks 7 and 11.
4. **An older or missing PrismLib.UI.** When another mod's older PrismLib.UI loaded first, or PrismLib.UI is absent, Quartz still starts. The KV page shows the classic-editor card, the hub has no Layouts button, and the hotkey does nothing. Pinned in Task 6 (forced-off door), Task 10 (forced-off door: hub, hotkey, `OpenKvSwitcher`) and Task 11 (`NO_UI=1` check-bridge).
5. **The switcher's hotkey while playing.** Pressed while a level plays it does nothing; paused, in a menu or in the editor it opens. A switch made mid-level applies at once without losing counts. Pinned in Task 10, in game, in a level.

## In-game runs

Every in-game step uses this block.
- `M` is `facet-selftest` unless the step says `facet-level-selftest`.
- Use one marker per launch.
- Run the launch in the foreground and poll every 10 s, up to 5 min.

```bash
cd F && tools/rig-guard.sh wait && D0=$(tools/rig-guard.sh pre)        # exit 4: screen locked; exit 3: NEEDS_CONTEXT, a game is running
cd F && ./build.sh
cd P && FACET_ROOT=F FORCE=1 tools/update-facet.sh && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && PRISMLIB_ROOT=P DEV=1 tools/update-prismlib.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && scripts/build.sh Debug ML
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
rm -f "$D/$M.log"; touch "$D/$M"; open steam://rungameid/977950
# no log after 45 s: Steam's cloud dialog (choose LOCAL) or Screen Time (Ignore Limit). No DONE after 5 min with the game alive: NEEDS_CONTEXT with its pid.
grep -E '^(FAIL|INFO|DONE)' "$D/$M.log"; rm -f "$D/$M"
cd F && tools/rig-guard.sh post "$D0"
```

- **Expected:** no `FAIL` line, and the last line is `DONE pass=<n> fail=0`. Keep every `[perf]` line.
- **A FAIL that looks like outside input** (a window that opened by itself, key counts that moved): re-run once before diagnosing.
- **`post` keeps `KeyViewerLayout.json` as a play-stat file,** so compare it with `pre`'s copy, ignoring `count` values:

```bash
python3 -c 'import json,sys
s=lambda o:{k:s(v) for k,v in o.items() if k!="count"} if isinstance(o,dict) else [s(x) for x in o] if isinstance(o,list) else o
a,b=(s(json.load(open(p))) for p in sys.argv[1:]); sys.exit(a!=b)' "$(find "$D0" -name KeyViewerLayout.json | head -1)" "$D/KeyViewerLayout.json"
```

- **Expected:** exit 0. On exit 1, copy `pre`'s file back and report it as a failure of the run.

## File structure

```
P/PrismLib.UI/Toolkit/KeyLayoutText.cs            new   ids + English fallbacks (BCL only)                       Task 2
P/PrismLib.UI/Toolkit/KeyLayoutMath.cs            new   align, spread, reading order (BCL only)                  Task 2
P/PrismLib.UI/Toolkit/KeyLayoutModel.cs           new   IKeyLayoutModel<T>, LayoutGroup, KeyLayoutBox            Task 3
P/PrismLib.UI/Toolkit/KeyLayoutEditor.cs          new   frame: build, steps, menus, Tick                         Task 3
P/PrismLib.UI/Toolkit/KeyLayoutEditor.Strip.cs    new   the Hands/Feet strip                                     Task 3
P/PrismLib.UI/Toolkit/KeyLayoutEditor.Canvas.cs   new   canvas host, boxes, inspector container, status          Task 3
P/PrismLib.UI/Toolkit/KeyLayoutSwitcher.cs        new   the switcher window                                      Task 4
P/tools/PrismLibTest.cs  P/dev.sh  P/release.sh  P/PrismLib.UI/PrismLib.UI.csproj   modified                    Tasks 2–4

Q/Quartz/Features/KeyViewer/Layout/KvDocument.cs  modified  StructureHash, KeepCountsFrom                         Task 5
Q/Quartz/Features/KeyViewer/Layout/KvEditEpoch.cs new                                                            Task 5
Q/Quartz/Features/KeyViewer/Layout/KvEditOps.cs   new   element ops over the model (BCL + model)                 Task 5
Q/Quartz/Features/KeyViewer/KeyViewerOverlay.Lifecycle.cs  modified  FlushCounts internal                        Task 5
Q/Quartz.Tests/Features/KeyViewer/KvEditTests.cs  new;  Q/Quartz.Tests/{Program.cs,Quartz.Tests.csproj} modified Task 5
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvEditorDoor.cs        new   the door                                       Task 6
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvEditorPage.cs        new   builds and holds the editor and switcher       Tasks 6, 10
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLabels.cs            new   frame id -> Lang key                           Task 6
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel.cs       new   layouts, steps glue, status                    Tasks 6, 9, 10
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel.Elements.cs  new  elements, drawing, commands                 Task 7
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvElementView.cs       new   draws one element; thumb boxes                 Task 7
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvInspectorPages*.cs   new   Element/Style/Rain/Counter rows                Task 8
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel.Files.cs new   File and tab actions, import/export            Task 9
Q/Quartz/UI/KvSwitcherHotkey.cs                            new   the hotkey poll and its gate                   Task 10
Q/Quartz/UI/FacetUi/OverlayPages/KeyViewer.cs              modified  two columns, hotkey rows, no classic row   Tasks 6, 10
Q/Quartz/IO/CoreSettings.cs                                modified  KvShowGrid, KvShowGuides, KvSwitcherKey, KvSwitcherModifier   Tasks 7, 10
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.Kv{Editor,Canvas,Inspector,Files,Switcher}.cs   new                     Tasks 6–10
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.OverlayPages.KeyViewer.cs  FacetSelfTestChecks.InLevel.cs   modified    Tasks 6, 10
Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json   Q/stubs/   Q/agents/project.md                  modified     Tasks 6–11
(+ the Plan 14 touch points listed above)
```

The self-test files are named `FacetSelfTestChecks.Kv*.cs`, so the stubs build's `Compile Remove="UI/FacetUi/FacetSelfTest*.cs"` drops them. They are `#if DEBUG && !IL2CPP && !QUARTZ_KEYVIEWER`.

---

### Task 1: Preflight and baselines

**Files:** none (no commit).

- [ ] **Step 1: Plan 12 is in.**
  - `git -C F log --oneline -40` shows Plan 12's Task 14 commits (`refactor!: return a Columns handle from Controls.Columns` among them).
  - `ls F/Facet/Canvas*.cs` lists the canvas files.
  - `grep -n "Columns cols" Q/Quartz/UI/FacetUi/ShellPage.cs` finds Plan 12's call-site change.
  - If any is missing, stop: NEEDS_CONTEXT, "plan 12 not executed".
- [ ] **Step 2: Offline baselines.**
  - P: `REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Note the PrismLibTest `ok` count.
  - Q: `scripts/test.sh`, `python3 scripts/check_conventions.py`. Note the test count.
- [ ] **Step 3: In-game baseline.** Run the in-game block with `M=facet-selftest`, then with `M=facet-level-selftest`. Note both `pass=` counts and the `[perf]` lines; later tasks state their expectations against them.

---

### Task 2: Label ids and arrange math (PrismLib, BCL only)

**Files:**
- Create: `P/PrismLib.UI/Toolkit/KeyLayoutText.cs`, `P/PrismLib.UI/Toolkit/KeyLayoutMath.cs`
- Modify: `P/PrismLib.UI/PrismLib.UI.csproj` (two `<Compile Include>`), `P/dev.sh:48` and `P/release.sh:50` (append both files to the `mcs` line), `P/tools/PrismLibTest.cs`

**Interfaces:**
- Produces (namespace `PrismLib.UI.Toolkit`, no Unity or Facet reference):

```csharp
public static class KeyLayoutText {
    public const string File = "kle.file", Edit = "kle.edit", Insert = "kle.insert", Arrange = "kle.arrange", View = "kle.view",
        Layouts = "kle.layouts", NewLayout = "kle.new-layout", Presets = "kle.presets",
        Undo = "kle.undo", Redo = "kle.redo", Cut = "kle.cut", Copy = "kle.copy", Paste = "kle.paste", Duplicate = "kle.duplicate",
        Delete = "kle.delete", CopyStyle = "kle.copy-style", PasteStyle = "kle.paste-style", SelectAll = "kle.select-all",
        Rebind = "kle.rebind", RebindInOrder = "kle.rebind-order",
        ToFront = "kle.to-front", ToBack = "kle.to-back", AlignLeft = "kle.align-left", AlignRight = "kle.align-right",
        AlignTop = "kle.align-top", AlignBottom = "kle.align-bottom", SpreadH = "kle.spread-h", SpreadV = "kle.spread-v",
        Hide = "kle.hide", Show = "kle.show",
        ZoomIn = "kle.zoom-in", ZoomOut = "kle.zoom-out", ZoomReset = "kle.zoom-reset", Fit = "kle.fit",
        Snap = "kle.snap", Grid = "kle.grid", Guides = "kle.guides",
        Hands = "kle.hands", Feet = "kle.feet", Rename = "kle.rename", HideFeet = "kle.hide-feet", MoveLayout = "kle.move-layout",
        DeleteConfirm = "kle.delete-confirm", Cancel = "kle.cancel",
        Switcher = "kle.switcher", Hidden = "kle.hidden", NewFromPreset = "kle.new-from-preset", EditLayout = "kle.edit-layout",
        ExportDm = "kle.export-dm";
    public static string English(string id);           // the fallback below; the id itself when unknown
    public static IReadOnlyList<string> Ids { get; }   // every const above, in declaration order
}
public static class KeyLayoutMath {
    public enum Edge { Left, Right, Top, Bottom }
    public static (float X, float Y, float W, float H)[] Align(IReadOnlyList<(float X, float Y, float W, float H)> boxes, Edge edge);
    public static (float X, float Y, float W, float H)[] Spread(IReadOnlyList<(float X, float Y, float W, float H)> boxes, bool horizontal);
    public static int[] ReadingOrder(IReadOnlyList<(float X, float Y, float W, float H)> boxes);
}
```

- **English fallbacks, exact.** These are this plan's own words.

| Id | English | Id | English |
|---|---|---|---|
| File | File | ToFront | Bring to Front |
| Edit | Edit | ToBack | Send to Back |
| Insert | Insert | AlignLeft | Align Left |
| Arrange | Arrange | AlignRight | Align Right |
| View | View | AlignTop | Align Top |
| Layouts | Layouts | AlignBottom | Align Bottom |
| NewLayout | New Layout Tab | SpreadH | Spread Horizontally |
| Presets | Presets | SpreadV | Spread Vertically |
| Undo | Undo | Hide | Hide |
| Redo | Redo | Show | Show |
| Cut | Cut | ZoomIn | Zoom In |
| Copy | Copy | ZoomOut | Zoom Out |
| Paste | Paste | ZoomReset | Actual Size |
| Duplicate | Duplicate | Fit | Fit |
| Delete | Delete | Snap | Snap |
| CopyStyle | Copy Style | Grid | Grid |
| PasteStyle | Paste Style | Guides | Guides |
| SelectAll | Select All | Hands | Hands |
| Rebind | Rebind Key | Feet | Feet |
| RebindInOrder | Rebind Keys in Order | Rename | Rename |
| HideFeet | Hide Foot Keys | DeleteConfirm | Delete this layout? |
| Cancel | Cancel | Switcher | Key Viewer Layouts |
| Hidden | Hidden | NewFromPreset | New from Preset |
| EditLayout | Edit | ExportDm | Export as DM Note Config |
| MoveLayout | Move Layout | | |

- **Compiler.** `mcs` compiles both files in the offline test line, so keep them to C# 7.3 (Mono's `mcs` accepts value tuples).
- **Math semantics.**
  - `Align` moves every box so its chosen edge meets the extreme edge among them: Left gives min X; Right gives max (X+W); Top gives min Y; Bottom gives max (Y+H). Sizes are kept, and fewer than 2 boxes come back unchanged.
  - `Spread` keeps the outermost two in place along the axis (by X, or Y when vertical, ties by input order) and spaces the rest so every gap between neighbours is equal. Gaps may be negative when they overlap. Fewer than 3 come back unchanged.
  - `ReadingOrder`: sort the indices by centre Y, then centre X, and walk them in that order. A box joins the current row when its centre Y is within half the smaller of its own height and the row's first box's height; otherwise it starts a new row. Sort each row by X. Stable for equal keys.

- [ ] **Step 1: Write the failing offline tests** in `PrismLibTest.cs`, under a new `KeyLayout` block:

```csharp
var ids = KeyLayoutText.Ids;
Check(ids.Count == ids.Distinct().Count(), "key layout ids are unique");
Check(ids.All(i => KeyLayoutText.English(i) != i && KeyLayoutText.English(i).All(c => c < 128)), "every id has an ASCII English fallback");
Check(KeyLayoutText.English("kle.nope") == "kle.nope", "an unknown id falls back to itself");
var b = new[] { (10f, 0f, 20f, 20f), (40f, 5f, 10f, 30f), (0f, 50f, 60f, 10f) };
Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Left).All(x => x.X == 0f), "align left meets the leftmost edge");
Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Right).All(x => x.X + x.W == 60f), "align right meets the rightmost edge");
Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Top).All(x => x.Y == 0f), "align top meets the highest edge");
Check(KeyLayoutMath.Align(b, KeyLayoutMath.Edge.Bottom).All(x => x.Y + x.H == 60f), "align bottom meets the lowest edge");
var row = new[] { (0f, 0f, 10f, 10f), (100f, 0f, 10f, 10f), (13f, 0f, 10f, 10f), (30f, 0f, 20f, 10f) };
var s = KeyLayoutMath.Spread(row, true);
Check(s[0].X == 0f && s[1].X == 100f, "spread keeps the outermost two");
Check(Math.Abs((s[2].X - 10f) - (s[3].X - (s[2].X + 10f))) < 0.001f && Math.Abs((s[3].X - s[2].X - 10f) - (100f - s[3].X - 20f)) < 0.001f, "spread makes equal gaps");
Check(KeyLayoutMath.Spread(row.Take(2).ToArray(), true)[1].X == 100f, "spread leaves two boxes alone");
var keys = new[] { (50f, 2f, 20f, 20f), (0f, 0f, 20f, 20f), (0f, 30f, 20f, 20f), (25f, -3f, 20f, 20f) };
Check(KeyLayoutMath.ReadingOrder(keys).SequenceEqual(new[] { 1, 3, 0, 2 }), "reading order goes by rows, then left to right");
```

- [ ] **Step 2: Run** `REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Expected: FAIL to compile; `KeyLayoutText` is not defined.
- [ ] **Step 3: Implement** both classes, and add them to the csproj and both `mcs` lines.
- [ ] **Step 4: Run** `dev.sh` (same REPOS). Expected: builds; the offline test ends with 0 FAIL and the Task 1 count + 11.
- [ ] **Step 5: Commit** (P):
  - `test: pin key layout label ids and arrange math`;
  - `feat: add key layout editor label ids and arrange math`.

---

### Task 3: The editor frame (PrismLib.UI)

**Files:**
- Create: `P/PrismLib.UI/Toolkit/KeyLayoutModel.cs`, `KeyLayoutEditor.cs`, `KeyLayoutEditor.Strip.cs`, `KeyLayoutEditor.Canvas.cs`
- Modify: `P/PrismLib.UI/PrismLib.UI.csproj`

**Interfaces:**
- Consumes (Plan 12):
  - `Controls.Canvas<T>`/`CanvasOptions<T>`/`Canvas<T>` (`Menu`, `Delete`, `ZOrder`, `Ghosts`, `UndoDocument`, `PollKeys`, `Activated`, `ViewChanged`, `SelectionVersion`, `StepZ`, `ViewCentre`, `ZoomBy`, `Fit`, `ResetView`);
  - `Controls.MenuBar`, `MenuItem`, `Menus.HandleKeys`, `Toolbar` (`UndoRedo`, `Toggle`, `Glyph`, `Label`, `Spacer`);
  - `Controls.Reorder<T>`, `Popup.Confirm`, `Controls.Status`/`StatusLine`, `Controls.Live`, `Facet.Tabs.Pages`, `Controls.Repeat<T>`, `Controls.AfterChange`;
  - `Facet.History.Snapshot`/`BoundTo`/`AfterApply`, `Ui.Every`, `Ui.WhileAttached`.
- Produces (namespace `PrismLib.UI.Toolkit`):

```csharp
public enum LayoutGroup { Hands, Feet }
public struct KeyLayoutBox { public Rect Rect; public Color Fill; public Color Border; public bool Dim; }

/// A mod's key viewer layouts and the elements of the one being edited. Every method is called on the main thread,
/// through Facet's Safe guard. Mutating methods change the model only: the editor wraps each in one undo step.
public interface IKeyLayoutModel<T> where T : class {
    Facet.Host Host { get; }                                         // owns the switcher window and translates every label
    string Label(string id, string english);                         // what Facet is handed for this id (a host key)
    object UndoDocument();                                           // a step stays live while this returns the reference it had when recorded
    string Capture();                                                // the whole model; Snapshot calls it before and after each change, before recording,
                                                                     // so a model whose UndoDocument tracks structure re-owns it here
    void Restore(string snapshot);                                   // replaces the model with a capture; live press counts are kept
    void Committed();                                                // after every change, undo or redo: save, ask the overlay to rebuild
    bool Pref(string id);  void SetPref(string id, bool on);         // KeyLayoutText.Snap / Grid / Guides
    // layouts
    IReadOnlyList<string> Layouts(LayoutGroup group);
    string Name(string layout);
    string Editing { get; }                                          // on the canvas
    string Shown(LayoutGroup group);                                 // on screen; null = the group shows nothing
    void Show(LayoutGroup group, string layout);                     // null hides the group (Feet); also makes it Editing when not null
    string LimitText();                                              // null while one more layout fits, else the status to show
    IList<MenuItem> NewItems(LayoutGroup group, Action<string> created);   // presets (Hands) or foot counts (Feet)
    string Duplicate(string layout);  void Delete(string layout);  void Rename(string layout, string name);
    void Move(string layout, int indexInGroup);
    void Export(string layout);                                      // the switcher's "Export as DM Note Config"
    void Thumb(string layout, List<KeyLayoutBox> into);              // a card's preview, canvas units
    // the edited layout
    Vector2 CanvasSize { get; }
    IReadOnlyList<T> Elements();  IReadOnlyList<T> Ghosts();         // draw order; ghosts are the companion layout, never hit
    string Key(T e);  Rect GetRect(T e);  void SetRect(T e, Rect r);  bool Hidden(T e);
    void Draw(VisualElement box, T e);                               // fills a box the editor sizes and places
    IList<MenuItem> FileItems(KeyLayoutEditor<T> editor);            // after New Layout Tab and Presets
    IList<MenuItem> InsertItems(KeyLayoutEditor<T> editor);
    IReadOnlyList<T> Duplicate(IReadOnlyList<T> items);  void Delete(IReadOnlyList<T> items);
    string Copy(IReadOnlyList<T> items);  IReadOnlyList<T> Paste(string clip);
    bool CopyStyle(T item);  bool CanPasteStyle { get; }  void PasteStyle(IReadOnlyList<T> items);
    void SetOrder(IReadOnlyList<T> drawOrder);  void SetHidden(IReadOnlyList<T> items, bool hidden);
    bool CanRebind(T e);  void Rebind(KeyLayoutEditor<T> editor, IReadOnlyList<T> inOrder);   // captures one key per item; Escape stops
    string StatusText();  string InspectorTitle(IReadOnlyList<T> selection);
    IList<Facet.NavItem> Inspector(IReadOnlyList<T> selection);      // its tabs for this selection; empty selection included
}

public sealed class KeyLayoutEditor<T> where T : class {
    public static KeyLayoutEditor<T> Build(VisualElement parent, IKeyLayoutModel<T> model, Action openSwitcher);
    public VisualElement Root { get; }  public Canvas<T> Canvas { get; }  public MenuBar Menu { get; }  public StatusLine Status { get; }
    public IReadOnlyList<MenuItem> Menus { get; }                    // the bar's five top items, for checks
    public void Do(string labelId, Action change);                   // one step: Step(model, …), then Committed and Refresh
    public static void Step(IKeyLayoutModel<T> model, string labelId, Action change);   // the switcher's steps too
    public void Say(string text, Role role = Role.TextMuted);        // a 4 s status; text is already translated
    public void Select(IEnumerable<T> items);
    public void Refresh();                                           // strip, items, boxes, ghosts, inspector and status
    public void Changed();                                           // after an inspector edit: redraw the selection's boxes, Committed
    public bool Tick(Func<KeyCode, bool> down, Func<KeyCode, bool> held, bool ctrlOrCmd, bool shift, bool alt);   // every frame
}
```

- **Layout.** `Root` stacks, in a column, each child named so checks find it:
  - the menu bar, `kle-menubar`;
  - the strip, `kle-strip`;
  - the canvas pane (flex-grow 1, min height 200);
  - the inspector container, `kle-inspector`, inside a `Ui.Scroll` capped at 45% of `Root`'s height;
  - the status line, `kle-status`.
- **Menu bar.**
  - `Menu.Left` holds one button labelled `Layouts`, named `kle-layouts`, which calls `openSwitcher`.
  - `Menu.Tools` holds, in order: `UndoRedo()`; `Toggle(Snap)` bound to `Canvas.Snap` and `SetPref`; then `Glyph("−")`, `Label(() => round(Zoom × 100) + "%")` and `Glyph("+")`, the label refreshed on `ViewChanged`.
- **Menus, in order.** `Separator` is a `MenuItem.Separator`.
  - **File:**
    - `NewLayout` makes an empty Hands layout. Its `Run` is `Do(NewLayout, item.Run)` for the item of `model.NewItems(Hands, _ => { })` whose `Id` is `"empty"`. That item is hidden from Presets.
    - `Presets ▸` holds `NewItems(Hands, …)` without `"empty"`, each copied with `Run = () => Do(NewFromPreset, item.Run)`. A `NewItems` item is never run bare: unwrapped, it is no step, no save and no rebuild, and its new tab would renew the token under every earlier step.
    - Separator, then `FileItems(this)`.
  - **Edit:**
    - Undo (`Ctrl+Z`) and Redo (`Ctrl+Shift+Z`) run `Facet.History.Undo/Redo` and are enabled by `CanUndo/CanRedo`.
    - Separator; Cut `Ctrl+X`; Copy `Ctrl+C`; Paste `Ctrl+V`; Duplicate `Ctrl+D`; Delete `Delete`.
    - Separator; Copy Style `Ctrl+Shift+C`; Paste Style `Ctrl+Shift+V`.
    - Separator; Select All `Ctrl+A`.
    - Separator; Rebind Key (enabled when exactly one is selected and `CanRebind`); Rebind Keys in Order (enabled when ≥ 1 selected item can be rebound; they are passed in `KeyLayoutMath.ReadingOrder`).
  - **Insert:** `InsertItems(this)`.
  - **Arrange:**
    - To Front `Ctrl+]`; To Back `Ctrl+[`.
    - Separator; the four aligns (≥ 2 selected); Spread H and Spread V (≥ 3).
    - Separator; Hide; Show.
  - **View:**
    - Zoom In `+`; Zoom Out `-`; Actual Size `0`; Fit `F`.
    - Separator; Snap, Grid and Guides, each `Checked` by its pref.
  - Each item's `Id` is its `KeyLayoutText` id.
- **Context menu** (`CanvasOptions.Menu`):
  - on an item: Rebind Key (when it can be rebound), then Edit's Cut … Paste Style, then Arrange's items;
  - on empty stage: Paste and Select All.
- **Steps.**
  - `Step` is `Facet.History.Snapshot<string>(Label(id, English(id)), null, model.Capture, model.Restore, change, Facet.History.BoundTo(model.UndoDocument), model.Host.Translate)`.
  - `Do` runs `Step`, then `model.Committed()`, then `Refresh()`.
  - Every menu command that mutates goes through `Do`: Cut is Copy plus `Do(Cut, Delete)`; Delete is `CanvasOptions.Delete`; To Front/Back and `]`/`[` go through `CanvasOptions.ZOrder` to `SetOrder`; Align and Spread are `SetRect` per item; Hide/Show; Paste/Duplicate (the result is selected); Paste Style.
  - **Clipboard.** `Copy`'s string is kept in a private static field of `KeyLayoutEditor<T>`, never the system clipboard, so Paste still works after the page or menu is rebuilt within the session. Paste is enabled while it is non-null.
- **After an undo.** While `Root` is attached, `Facet.History.AfterApply` runs `Refresh()` and `model.Committed()`, once per undo or redo. The canvas's `Committed` handler and `Changed()` call `model.Committed()` only while `!Facet.History.Applying`, because an undo of a canvas or row step raises them inside the apply; otherwise one undo commits twice.
- **Canvas wiring.**
  - The `CanvasOptions` take: `Items = model.Elements`, `Key`, `GetRect`, `SetRect`, `Size = model.CanvasSize`, `Ghosts` (the ghost elements' rects), `UndoDocument = model.UndoDocument`, and `Snap`/`ShowGrid`/`ShowGuides` from `Pref`.
  - `Activated(e)` runs `model.Rebind(this, new[] { e })` when `CanRebind(e)`.
  - `Content` holds a ghost layer, then one box per item through `Controls.Repeat<T>` keyed by `model.Key`.
  - A box is absolutely placed at `GetRect` (canvas units, y down). Its opacity is 0.35 when `Hidden`, and `model.Draw(box, e)` fills it.
  - Ghost boxes sit at 0.18 opacity with `pickingMode = Ignore`.
  - `Canvas.Changed` re-places the selection's boxes only, with no `Draw` call. `Refresh()` re-places and redraws every box.
- **Strip.**
  - A wrapping row holds two `Controls.Reorder<string>`: Hands, then Feet. Each takes:
    - `Title` = `Label(Hands|Feet)`; Feet's `TitleMenu` is `[HideFeet]` → `Do(HideFeet, () => Show(Feet, null))`;
    - `Items = Layouts(group)`, `Text = Name`, `Selected = id == Editing`, `Active = id == Shown(group)`;
    - `Select = id => Do(EditLayout, () => Show(group, id))`;
    - `Move = (from, to) => Do(MoveLayout, () => Move(Layouts(group)[from], to))`;
    - `Rename = (id, n) => Do(Rename, () => Rename(id, n))`;
    - `Add = NewItems(group, _ => { })`, each item copied with `Run = () => Do(NewFromPreset, item.Run)`, guarded by `LimitText()`: when it is non-null, `Say` it, with `Role.Danger`, and add nothing;
    - `Menu = id => [Rename (BeginRename), Duplicate (limit-guarded), Delete]`. Delete is `Enabled = !(group == Hands && Layouts(Hands).Count == 1)`, because the model refuses to remove the last hand layout.
  - Delete opens `Popup.Confirm(strip, Label(DeleteConfirm), Name(id), ok => …, o => { o.Danger = true; o.Ok = Label(Delete); o.Cancel = Label(Cancel); })`.
- **Inspector.** `Controls.Live(container, () => Canvas.SelectionVersion, body => { Ui.Text(body, model.InspectorTitle(sel)); Facet.Tabs.Pages(body, model.Inspector(sel)); })`, then `Controls.AfterChange(container, Changed)`.
- **Status.** `Status.Show(() => model.StatusText())` is the resting line. `Say` shows `Show(text, role, 4f)` over it.
- **Tick** runs only while `Root` is displayed. Without Ctrl/Cmd it returns `Canvas.PollKeys(down, held) || Menus.HandleKeys(Root, keyMenus, down, ctrlOrCmd, shift, alt)`. With Ctrl/Cmd held it calls `Menus.HandleKeys` first, then `PollKeys`: Plan 12's `PollKeys` runs `]`/`[` with no modifier check, so Ctrl+] would otherwise step once and never reach Bring to Front. `keyMenus` is the menus without Undo and Redo: the host already polls Ctrl+Z once per frame across mods.

- [ ] **Step 1: Write the interface and the frame**, per the above.
- [ ] **Step 2: Build.** `REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Expected: builds with no new warning, and the offline test count is unchanged.
- [ ] **Step 3: Self-check the surface.** Run `grep -nE '^\s*public [^=]*\b([A-Z]\w*Event|EventBase|IVisualElementScheduledItem|ITextEdition)\b' P/PrismLib.UI/Toolkit/KeyLayout*.cs`. Expected: no output.
  - Behaviour is checked in game through Quartz (Tasks 6–9). PrismLib has no key viewer model of its own to drive it.
- [ ] **Step 4: Commit** (P), one each:
  - `feat: add the key layout model contract`;
  - `feat: add the key layout editor frame with its menu bar and canvas`;
  - `feat: add the key layout editor's hands and feet tab strip`.

---

### Task 4: The switcher window (PrismLib.UI)

**Files:**
- Create: `P/PrismLib.UI/Toolkit/KeyLayoutSwitcher.cs`
- Modify: `P/PrismLib.UI/PrismLib.UI.csproj`

**Interfaces:**
- Consumes: `IKeyLayoutModel<T>`, `KeyLayoutEditor<T>.Step` (Task 3); `Controls.CardGrid<T>` (Plan 12); `new Facet.Surface(host, name, Facet.Layer.Window)`; `new Facet.Window(parent, id, title, initial)`.
- Produces:

```csharp
public sealed class KeyLayoutSwitcher<T> : IDisposable where T : class {
    public static KeyLayoutSwitcher<T> Open(IKeyLayoutModel<T> model, Action<string> edit);   // shows it; edit opens the editor on a layout
    public bool Visible { get; }
    public void Show();  public void Hide();  public void Toggle();
    public void Refresh();                       // re-read layouts, marks and previews
    public void Dispose();
}
```

- **Window.**
  - The surface is named `"KeyLayoutSwitcher." + model.Host.Name` on `Facet.Layer.Window`.
  - The window id is `kle.switcher` and its title `Label(Switcher)`. Its first rect is 640 × 520, centred; later opens use stored geometry.
  - Escape and the close button hide it, never dispose it.
  - Its body is a `Ui.Scroll` with two sections, `Label(Hands)` and `Label(Feet)`, each a `Controls.CardGrid<Card>`. `Card` is an internal class `{ string Layout; LayoutGroup Group; }`, and `Layout == null` is Feet's Hidden card.
- **Each grid's options:**
  - `Items`: the group's layouts, plus for Feet a trailing Hidden card;
  - `Key = group + "/" + (Layout ?? "")`;
  - `Title = Name(Layout)`, or `Label(Hidden)`;
  - `Active = Layout == Shown(group)`;
  - `Thumb` paints `model.Thumb` with one `generateVisualContent` element, scaled to fit the boxes' bounds, with `Dim` boxes at 0.35 alpha. The Hidden card's thumb is empty;
  - `Click = c => KeyLayoutEditor<T>.Step(model, EditLayout, () => model.Show(c.Group, c.Layout))`, then `model.Committed()` and `Refresh()`;
  - `DoubleClick = c => { if (c.Layout != null) { Hide(); edit(c.Layout); } }`;
  - `Menu`: for a layout card, Edit, Rename (`BeginRename`), Duplicate, Delete (`Popup.Confirm` and the last-hand-layout `Enabled` rule, as in the strip), Export as DM Note Config (`model.Export`). The Hidden card has none;
  - `Rename` goes through `Step`, as do Duplicate and Delete, each followed by `model.Committed()` and `Refresh()` like `Click`;
  - `AddLabel = Label(NewFromPreset)`, `Add = NewItems(group, _ => { })`, each item copied with `Run = () => { KeyLayoutEditor<T>.Step(model, NewFromPreset, item.Run); model.Committed(); Refresh(); }`, guarded by `LimitText()`, which is shown as an `Info` line at the top of the body for 4 s.
- `Refresh()` runs on show, after each step, and from `Facet.History.AfterApply` while visible. It calls `CardGrid.Refresh()` and `Redraw` for the edited layout's card.

- [ ] **Step 1: Write** `KeyLayoutSwitcher<T>` per the above.
- [ ] **Step 2: Build.** Run `dev.sh` (same REPOS) and the Task 3 grep. Expected: builds; the grep prints nothing.
- [ ] **Step 3: Commit** (P): `feat: add the key layout switcher window`.

---

### Task 5: The model side of undo, counts and element operations (Quartz, offline)

**Files:**
- Modify:
  - `Q/Quartz/Features/KeyViewer/Layout/KvDocument.cs` (two members);
  - `Q/Quartz/Features/KeyViewer/KeyViewerOverlay.Lifecycle.cs:331` (`private static bool FlushCounts(bool immediate = false)` → `internal static bool …`, keeping the return type and the default argument);
  - `Q/Quartz.Tests/Quartz.Tests.csproj` (link the two new files);
  - `Q/Quartz.Tests/Program.cs` (register the tests).
- Create: `Q/Quartz/Features/KeyViewer/Layout/KvEditEpoch.cs`, `KvEditOps.cs`, `Q/Quartz.Tests/Features/KeyViewer/KvEditTests.cs`

**Interfaces:**
- Produces:

```csharp
// KvDocument
internal int StructureHash();                         // per tab in order: tab id, foot flag, and per kind the ordered RuntimeHelpers.GetHashCode of each element
internal void KeepCountsFrom(KvDocument live);        // per tab, the n-th key with GlobalKey g takes live's n-th g's Count; others keep theirs
// KvEditEpoch (namespace Quartz.Features.KeyViewer.Layout)
internal sealed class KvEditEpoch {
    internal object Token(KvDocument current);        // the same object while current is the document last owned and its StructureHash is unchanged; else a new one, now owned
    internal void Own(KvDocument current);            // called from Capture only: re-records the owned document's hash under the same token; a no-op when current is not the owned document
    internal void Adopt(KvDocument next);             // called from Restore only: next becomes the owned document under the same token
}
// KvEditOps (static; Math, never Mathf)
internal static string Key(KvDocument doc, string tab, KvElement e);            // tab + "/" + (int)Kind + ":" + index in its bucket
internal static KvElement Find(KvDocument doc, string tab, string key);         // null when gone
internal static List<KvElement> Duplicate(KvDocument doc, string tab, IReadOnlyList<KvElement> items);   // clones offset by KvSnap.PasteOffset, Z above the top, ReindexZOrder
internal static void Delete(KvDocument doc, string tab, IReadOnlyList<KvElement> items);
internal static string Copy(IReadOnlyList<KvElement> items);                    // a JSON array of { kind, name, raw }
internal static List<KvElement> Paste(KvDocument doc, string tab, string clip); // as Duplicate's placement; null for text that is not a copy
internal static void SetOrder(KvDocument doc, string tab, IReadOnlyList<KvElement> drawOrder);   // Z = index, ReindexZOrder
internal static void SetHidden(IReadOnlyList<KvElement> items, bool hidden);
```

- **Why replace, not restore in place.** The classic page rebinds when `KvStore.Current` is a new reference (`PageKeyViewer.Editor.cs` `RebindIfStale`), and overlay boxes hold their `KvElement`. A restore therefore always builds a new document and hands it to `KvStore.Replace`, as the classic editor's own undo does. The epoch keeps the editor's steps live across its own replaces.
- **Why identity, not counts, in `StructureHash`.** `KvEditOps.Key` is an index within a kind, so a foreign delete plus add with equal counts would leave steps live that now hit the wrong element. Element identity changes on any add, delete or reparse, and never on a field edit.
- **Why `Own` lives in `Capture`.** Facet records the step, raises `History.Changed`, and the window header reads `CanUndo`, which validates through `Token`, all before `Do` gets control back. A changed structure not yet owned at that moment renews the token and kills the step just recorded. `Snapshot` runs the after-change capture before it records, so owning there is in time.

- [ ] **Step 1: Write the failing tests** in `KvEditTests.cs` (style of `KvDocumentTests`), each registered in `Program.cs`:
  - `TestEpochKeepsOwnChanges`:
    - `t0 = epoch.Token(doc)`;
    - `KvEditOps.Duplicate(...)`, then `epoch.Own(doc)`: `Token(doc) == t0`;
    - a restore, `next = Parse(before)` with `epoch.Adopt(next)`: `Token(next) == t0`.
  - `TestEpochStaleBeforeOwn` (the order Facet really uses, and why `Own` is in `Capture`): `t0 = Token(doc)`, `KvEditOps.Duplicate(...)`, then `Token(doc)` before any `Own`: `!= t0`.
  - `TestEpochRenewsOnForeignChange`:
    - `doc.Add(tab, clone)` with no `Own`: `Token(doc) != t0`;
    - a fresh `Parse(doc.ToJson())` with no `Own`: a new token;
    - `t1 = Token(doc)`, then `Own(other)` for another parsed document: `Token(other) != t1` (`Own` never adopts);
    - a foreign field edit (`el.X = 5`) keeps the token.
  - `TestKeepCountsByOccurrence`:
    - tab keys `[Z, X, Z]` with counts `[1, 2, 3]` in `live`; a restored doc whose keys are `[X, Z, Z, Y]` with counts all 0;
    - after `KeepCountsFrom(live)` the counts are `[2, 1, 3, 0]`;
    - another tab's counts are untouched.
  - `TestStructureHashTracksIdentity`: a field edit (X, a colour) keeps the hash; adding a stat changes it; `Remove(tab, k)` then `Add(tab, k.Clone())`, with every count equal, changes it.
  - `TestKeysFindElementsAfterReplace`: `Find(Parse(doc.ToJson()), tab, Key(doc, tab, e))` has `e`'s X, Y and GlobalKey.
  - `TestDuplicateAndPastePlacement`: copies sit at +`KvSnap.PasteOffset` on X and Y, have a Z above every other, and `Paste("not json")` is null.
  - `TestSetOrderAndHidden`: `SetOrder` reversed makes `AllElements(tab)` reversed, and `SetHidden` flips `Hidden` on the given items only.
- [ ] **Step 2: Run** `scripts/test.sh`. Expected: FAIL to compile (`KvEditEpoch` not defined).
- [ ] **Step 3: Implement** the members and classes. Link `KvEditEpoch.cs` and `KvEditOps.cs` in the test csproj, as `KvDocument.cs` is linked (`Quartz.Tests.csproj:100`).
- [ ] **Step 4: Run** `scripts/test.sh` and `python3 scripts/check_conventions.py`. Expected: all pass (the baseline + 8), all `ok:`. Then build without installing (`scripts/build.sh` always installs into the live game, which belongs inside the rig guard): `cd Q && dotnet build Quartz/Quartz.csproj -c Debug -p:AutoInstall=false -p:LoaderTarget=ML`. Expected: zero warnings.
- [ ] **Step 5: Commit** (Q):
  - `test: pin the key viewer editor's epoch, count keeping and element ops`;
  - `feat: keep live counts and track structure across key viewer layout replaces`;
  - `refactor: let the key viewer editor flush counts before a restore`.

---

### Task 6: The door, the labels and the two-column page (Quartz)

**Files:**
- Create in `Q/Quartz/UI/FacetUi/KeyViewerEditor/`:
  - `KvEditorDoor.cs` (`#if !IL2CPP`; its Impl bodies `#if !QUARTZ_KEYVIEWER`);
  - `KvEditorPage.cs`, `KvLayoutModel.cs`, `KvLabels.cs` (`#if !IL2CPP && !QUARTZ_KEYVIEWER`; `KvLabels`' map is keyed by `KeyLayoutText` constants).
- Create: `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.KvEditor.cs`
- Modify:
  - `Q/Quartz/UI/FacetUi/OverlayPages/KeyViewer.cs`;
  - `Q/Quartz/UI/FacetUi/QuartzShell.Pages.cs:127`;
  - `Q/Quartz/UI/FacetUi/FacetBridge.cs`;
  - `Q/Quartz/UI/UICore.Visibility.cs:118`;
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.cs`;
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.OverlayPages.KeyViewer.cs`;
  - `Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json`;
  - `Q/stubs/`.

**Interfaces:**
- Consumes:
  - `KeyLayoutEditor<T>.Build`, `IKeyLayoutModel<T>`, `KeyLayoutText` (Tasks 2–3);
  - `KvEditEpoch`, `KvEditOps`, `FlushCounts` (Task 5);
  - `Controls.Columns(parent, o => …)` returning `Columns`, and `ColumnsOptions.RightFill` (Plan 12).
- Produces:

```csharp
// KvEditorDoor (internal static; no PrismLib.UI type in any field or signature)
[NoInlining] internal static bool Build(VisualElement right);   // false: PrismLib.UI unusable or gone; the caller draws the fallback card
[NoInlining] internal static void Tick();                       // per frame via FacetBridge.TickKvEditor; nothing unless an editor is live
[NoInlining] internal static void OpenSwitcher();  [NoInlining] internal static void ToggleSwitcher();   // Task 10 fills the bodies
internal static bool Live { get; }                              // an editor is built and attached
internal static bool Usable { get; }                            // what Build, OpenSwitcher, ToggleSwitcher and the hub read; false under QUARTZ_KEYVIEWER
#if DEBUG
internal static bool ForceGone;                                 // the self-test's way to see the fallback
#endif
// FacetSelfTestChecks.KvEditor.cs (DEBUG self-test)
internal static IEnumerator KvGuard(Func<IEnumerator> body);   // the Global Constraints guard, shaped like OnPage
// KvEditorPage (Impl side)
internal static KeyLayoutEditor<KvElement> Editor { get; }
internal static KvLayoutModel Model { get; }
// KvLayoutModel : IKeyLayoutModel<KvElement>   (this task: Host, Label, UndoDocument, Capture, Restore, Committed, Pref/SetPref,
//                                                 the layout queries, StatusText; Tasks 7–9 fill the rest)
// KvLabels
internal static string KeyFor(string id);                       // the Lang key for a KeyLayoutText id; null when unmapped
internal static IReadOnlyDictionary<string, string> Map { get; }
// FacetBridge
[NoInlining] public static void TickKvEditor();                 // state == 1 only, never probes
```

- **The door.** `Usable` is `!ForceGone && PrismBridge.UiAvailable && !gone`, and its first true read also calls a NoInlining `ProbeImpl` that touches `KeyLayoutText.Ids`, so an older PrismLib.UI sets `gone` before the hub or the hotkey ever asks. `Build` returns false unless `Usable`; otherwise it calls `BuildImpl`. Every `…Impl` call sits in a try/catch: a throw logs `Key viewer editor unavailable: {e}` once and sets `gone`.
  - `TickImpl` calls `Editor.Tick(k => Input.GetKeyDown(k), k => Input.GetKey(k), ctrlOrCmd, shift, alt)`. Ctrl/Cmd, Shift and Alt are read as `UICore.HandleShortcuts` reads them. It skips the call while `Keybind.Capturing || KeyCaptureService.IsCapturing || FacetBridge.TextFocused()`.
- **The model's glue (this task).**
  - `Host` is `QuartzHost.Host`. `Label(id, en)` is `KvLabels.KeyFor(id) ?? en`.
  - `UndoDocument()` is `epoch.Token(KvStore.Current)`.
  - `Capture()` runs `KeyViewerOverlay.FlushCounts()`, then `epoch.Own(KvStore.Current)`, then returns `KvStore.Current.ToJson()`. Every editor change mutates `KvStore.Current` in place; only `Restore` replaces it.
  - `Restore(s)`:
    1. `FlushCounts()`;
    2. `next = KvDocument.Parse(s)`, then `next.KeepCountsFrom(KvStore.Current)`;
    3. `KvStore.Replace(next)`, then `epoch.Adopt(next)`;
    4. `KeyViewerOverlay.Rebuild()` now, since the boxes held the old elements.
  - `Committed()` runs `KvStore.RequestSave()` and `KeyViewerOverlay.RequestLayoutRebuild()`, nothing more: it also runs from `AfterApply` after any undo anywhere, where owning would adopt a foreign document and revive stale steps. In DEBUG it also does `OverlayRebuildRequests++`, a static int the checks read.
  - `Editing`: the model holds `editing`, initially `SelectedTab`. `Show(g, id)` sets `SelectedTab`, or `SelectedFootTab` for Feet, and sets `editing = id` when `id != null`. The `Editing` getter returns `editing` only while `KvStore.Current.HasTab(editing)`; otherwise it sets `editing = Current.SelectedTab` and returns that. Every model member reads `Editing`, never the field: `AllElements` on a missing tab creates it (`KvDocument.Bucket`), and the next save would write that phantom tab.
  - `StatusText()` is `string.Format(Tr("KEYVIEWER_EDITOR_STATUS"), AllElements(Editing).Count, TabName(Editing))`, so the tab is named, not its id.
  - `Pref`: Snap is `MainCore.Conf.KvSnapToGrid` (shared with classic). Grid and Guides are new `CoreSettings` fields `KvShowGrid = true` and `KvShowGuides = true`, serialised beside `KvSnapToGrid`. `SetPref` saves through `MainCore.ConfMgr.RequestSave()`.
- **The page.** `KeyViewer.Page(p)`:
  - `Columns cols = Controls.Columns(p, o => { o.Left = 36; o.Right = 64; o.StackBelow = 760f; o.RightFill = true; })`;
  - the header on `cols.Left`: `Controls.PageHeader(cols.Left, "SECTION_KEY_VIEWER", QuartzShell.FeatureSwitch("keyviewer"), o => { o.Id = "SECTION_KEY_VIEWER"; o.Description = "KEYVIEWER_DESC"; })`;
  - `Cards(cols.Left)`, minus the `MENU_KV_EDITOR` row (deleted from `Cards`);
  - `if (!KvEditorDoor.Build(cols.Right)) Controls.Action(Controls.Card(cols.Right, null), "MENU_KV_EDITOR", "MENU_CLASSIC_OPEN", () => QuartzShell.OpenClassic(state), o => o.Id = "MENU_KV_EDITOR");`.
  - Update the class summary to say the editor is on the page.
- **Wiring.**
  - `UICore.HandleUpdate` calls `FacetBridge.TickKvEditor()` right after `FacetBridge.TickNewMenu()`.
  - `PartlyMoved` becomes `["overlay.panels"]`.
  - Until Tasks 7–10 fill the model, the editor shows the strip, an empty canvas and the status line.
  - The not-yet-filled members return empty lists or null, never throw.
- **Lang (this task).** The label map, with reused keys first:

| Id | Lang key | Id | Lang key |
|---|---|---|---|
| Undo | KVI_UNDO | Redo | KVI_REDO |
| Duplicate | KVI_DUPLICATE | Delete | KVI_DELETE |
| CopyStyle | KVI_COPY_STYLE | PasteStyle | KVI_PASTE_STYLE |
| AlignLeft | KVI_SNAP_LEFT | AlignRight | KVI_SNAP_RIGHT |
| AlignTop | KVI_SNAP_TOP | AlignBottom | KVI_SNAP_BOTTOM |
| Arrange | KVI_SEC_ARRANGE | Fit | KVI_ZOOM_FIT |
| ZoomIn | KVI_ZOOM_IN | ZoomOut | KVI_ZOOM_OUT |
| ZoomReset | KVI_ZOOM_RESET | Snap | KVI_SNAP |
| Hands | KEYVIEWER_EDITOR_HAND_TABS | Feet | KEYVIEWER_EDITOR_FOOT_TABS |
| HideFeet | KEYVIEWER_EDITOR_FOOT_HIDE | DeleteConfirm | KEYVIEWER_EDITOR_TAB_DELETE_CONFIRM |
| ExportDm | KEYVIEWER_EDITOR_EXPORT_JSON | | |

  Every other id maps to a new `MENU_KVE_*` key. Add each to en-US and ko-KR:

| Key | en-US | ko-KR |
|---|---|---|
| MENU_KVE_FILE | File | 파일 |
| MENU_KVE_EDIT | Edit | 편집 |
| MENU_KVE_INSERT | Insert | 삽입 |
| MENU_KVE_VIEW | View | 보기 |
| MENU_KVE_LAYOUTS | Layouts | 레이아웃 |
| MENU_KVE_NEW_TAB | New Layout Tab | 새 레이아웃 탭 |
| MENU_KVE_PRESETS | Presets | 프리셋 |
| MENU_KVE_CUT | Cut | 잘라내기 |
| MENU_KVE_COPY | Copy | 복사 |
| MENU_KVE_PASTE | Paste | 붙여넣기 |
| MENU_KVE_SELECT_ALL | Select All | 모두 선택 |
| MENU_KVE_REBIND | Rebind Key | 키 다시 지정 |
| MENU_KVE_REBIND_ORDER | Rebind Keys in Order | 순서대로 키 다시 지정 |
| MENU_KVE_TO_FRONT | Bring to Front | 맨 앞으로 가져오기 |
| MENU_KVE_TO_BACK | Send to Back | 맨 뒤로 보내기 |
| MENU_KVE_SPREAD_H | Spread Horizontally | 가로로 고르게 배치 |
| MENU_KVE_SPREAD_V | Spread Vertically | 세로로 고르게 배치 |
| MENU_KVE_HIDE | Hide | 숨기기 |
| MENU_KVE_SHOW | Show | 표시 |
| MENU_KVE_GRID | Grid | 격자 |
| MENU_KVE_GUIDES | Guides | 안내선 |
| MENU_KVE_RENAME | Rename | 이름 바꾸기 |
| MENU_KVE_CANCEL | Cancel | 취소 |
| MENU_KVE_SWITCHER | Key Viewer Layouts | 키 뷰어 레이아웃 |
| MENU_KVE_HIDDEN | Hidden | 숨김 |
| MENU_KVE_NEW_FROM_PRESET | New from Preset | 프리셋으로 새로 만들기 |
| MENU_KVE_EDIT_LAYOUT | Edit | 편집 |
| MENU_KVE_MOVE_LAYOUT | Move Layout | 레이아웃 이동 |

- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.KvEditor.cs`, starting with `KvGuard` (Global Constraints; this task's field list is `KvSnapToGrid` and `FacetWindows`). `KvEditorPageChecks` runs inside `OnPage("keyviewer", "overlay.keyviewer", …)` and `KvGuard`:
  - **Columns.** The page has `kle-menubar` under the right column. The left column's width over the two columns' sum is 0.36 ± 0.02 at the default window. Scrolling the left column 300 px leaves the editor's `worldBound.y` unchanged (±1, pinned). Narrowed below 760, the editor stacks under the cards.
  - **No classic row.** No element named `MENU_KV_EDITOR` or `MENU_KV_EDITOR-input` is on the page.
  - **Menus.** `KvEditorPage.Editor.Menus` texts are, in order, the translations of MENU_KVE_FILE, MENU_KVE_EDIT, MENU_KVE_INSERT, KVI_SEC_ARRANGE and MENU_KVE_VIEW. The bar's left holds `kle-layouts`. The tools hold undo, redo, Snap and a zoom label reading `100%` after `ResetView()`.
  - **Labels.** Every `KeyLayoutText.Ids` entry maps (`KvLabels.KeyFor`) to a key present in both en-US and ko-KR (`MainCore.Tr.GetForLanguage(key, lang, null) != null`). `Label` returns that key.
  - **Status.** It reads `KEYVIEWER_EDITOR_STATUS` formatted with the editing tab's name, not its id. Pick a tab whose name differs from its id, or rename one inside `KvGuard`.
  - **Fallback.** With `KvEditorDoor.ForceGone = true` and the page rebuilt (`QuartzShell.Go` away and back), `EditorLink(check, KeyViewerPage, "MENU_KV_EDITOR")` passes. With it false again, the editor is back. Reset `ForceGone` in a `finally`.
  - **Phantom tab** (a stale `editing` id). With the editor showing a scratch tab S (`EnsureTab`, then `Model.Show(Hands, S)`), a foreign `KvStore.Replace` with a document lacking S, then `Editor.Refresh()` and `Model.StatusText()`: `KvStore.Current.Tabs` has no S, and `Model.Editing == KvStore.Current.SelectedTab`.
  - **Search.** In `FacetSelfTestChecks.OverlayPages.KeyViewer.cs`, `KeyViewerSearch` now asserts:
    - `Find("Snap")` holds no classic hit (`PageRef == null`) for this page's state;
    - the moved row KEYVIEWER_DM_NOTE and the feature switch are found on this page only.
  - **Old checks updated** in `KeyViewerChecks`:
    - delete `EditorLink(check, KeyViewerPage, "MENU_KV_EDITOR")`; the fallback check above replaces it;
    - replace `ColumnEdges(...)` with the Columns check above;
    - delete `PreviewChecks(...)`, since the page has no pane;
    - `KeyViewerLights` takes `using var lease = OverlayPreview.Take(KeyViewerOverlay.FontKey)` for its run, and its message drops "in the pane".
  - Call `KvEditorPageChecks` from `Run()` right after `OverlayKeyViewer`.
- [ ] **Step 2: Run the in-game block** (`facet-selftest`). Expected: its Quartz build fails (`KvEditorDoor` not defined); that is the expected FAIL, and the game is not launched.
- [ ] **Step 3: Implement** the door, the page, the model glue, the labels, the Lang keys, the `FacetBridge` wrapper and the `HandleUpdate` call.
  - Regenerate stubs first: build `stubs/Stubs.proj`, run `tools/gen-stubs.sh`, keep only the Facet, UIElements, UnityEngine and PrismLib.UI entries, and restore the known 0Harmony drift hunks from HEAD.
- [ ] **Step 4: Run** the in-game block. Expected: `fail=0`, with the baseline count adjusted by the checks added and removed (state both numbers). Also run `scripts/test.sh`, `check_conventions.py` and `validate_i18n.py`. Expected: all pass.
- [ ] **Step 5: Commit** (Q), in this order:
  - `chore: regenerate stubs for the key viewer editor`;
  - `chore: add key viewer editor menu strings`;
  - `feat: put the key viewer editor beside the Key Viewer page's settings`;
  - `test: check the key viewer editor page in game`.

---

### Task 7: Canvas, drawing and the Edit/Arrange/Insert commands (Quartz)

**Files:**
- Create: `Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel.Elements.cs`, `KvElementView.cs`, `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.KvCanvas.cs`
- Modify: `Q/Quartz/IO/CoreSettings.cs` (`KvShowGrid`, `KvShowGuides`: fields, `Serialize`, `Deserialize`), `FacetSelfTestChecks.KvEditor.cs` (`KvGuard` also keeps and restores `KvShowGrid` and `KvShowGuides`), Lang, `FacetSelfTestChecks.cs`

**Interfaces:**
- Consumes: `KvEditOps` (Task 5); `KeyLayoutEditor<T>.Do/Say/Select` (Task 3); `KvPresets.NewPosition`, `KvPresets.NewElementStyle`, `KvElement.Wrap` (the classic insert in `KvInspector.Toolbar.cs:140-160`, ported, not called); `KvKeyNames`.
- Produces (`KvLayoutModel`): `CanvasSize = (KvSnap.CanvasCenterX * 2, KvSnap.CanvasCenterY * 2)`, plus:
  - `Elements()`, which is `AllElements(Editing)`;
  - `Ghosts()`, which is `AllElements(companion)`. The companion is `SelectedFootTab` when editing a hand tab and `SelectedTab` when editing a foot tab, as `KvCanvas.CompanionTab` does;
  - `Key` and `Find` through `KvEditOps`;
  - `GetRect = (X, Y, W, H)`, and `SetRect` through `MoveTo` + `Resize`;
  - `Hidden`, `Draw`, `Duplicate`, `Delete`, `Copy`, `Paste`, `CopyStyle`/`CanPasteStyle`/`PasteStyle` (`KvElement.CopyStyle`/`PasteStyle`), `SetOrder`, `SetHidden`, `CanRebind` (Kind is Key), `Rebind`, `InsertItems`.
- `KvElementView.Draw(VisualElement box, KvElement e)` ports the classic `KvCanvasView.BuildVisual` look:
  - fill and border from the element's inactive style fields;
  - the label from `DisplayText`, else `KvKeyNames` of `GlobalKey`;
  - stats show their type word (`KVI_STAT_*`), graphs a "graph" mark, a Knob a ring.
  - `KvElementView.Thumb(KvDocument doc, string tab, List<KeyLayoutBox> into)` lives in `KvLayoutModel.Elements.cs`, because it names a PrismLib.UI type.
- `InsertItems`:
  - Key (`KVI_ADD_KEY`): inserts, selects it, then calls `Rebind(editor, [inserted])`, the same capture path as double-click and Rebind Key (spec: Insert › Key arms capture);
  - Stat ▸ (`KVI_ADD_STAT`) KPS, Avg, Max, Total (`KVI_STAT_KPS`/`KPSAVG`/`KPSMAX`/`TOTAL`, `StatType` = `kps`/`kpsAvg`/`kpsMax`/`total`);
  - Graph (`KVI_ADD_GRAPH`);
  - no Knob.
  - Each runs through `editor.Do(Insert, …)` with the classic sizes and `NewElementStyle(kind != Key)`, centred on `Canvas.ViewCentre` with X and Y rounded, as classic `NewElement` does.
- `Rebind(editor, inOrder)`:
  - It walks the items with `KeyCaptureService.Start`.
  - Each captured key runs `editor.Do(Rebind, () => e.BindKey(k))`.
  - `KeyCode.None` (Escape) ends the walk.
  - While it walks, `editor.Say(Tr("KVI_LISTENING") + $" ({i}/{n})")`.

- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.KvCanvas.cs`, inside `KvGuard`, on scratch tabs made as classic `Create` and `AddFoot` make them (Task 9's presets do not exist yet): a hand tab of 8 keys (`EnsureTab(NewTabId(), …)`, `KvMigration.GenerateStockTab(doc, tab, 4)`) shown with `Model.Show(Hands, tab)`, and a foot tab of 4 (`EnsureTab`, `SetFootTab(foot, true)`, `GenerateStockFootTab(doc, foot, tab, 4)`) shown with `Model.Show(Feet, foot)`, so a player without a foot tab still gets ghosts:
  - **Draw.** The canvas has one box per element of the tab, and ghost boxes for the companion foot tab (pickingMode Ignore, opacity 0.18). A hidden element's box has opacity 0.35.
  - **Drag.**
    - A synthetic left drag of the first key by (+37, +12) stage px at zoom 1 moves it by the snapped delta: its X and Y are multiples of 5 or snapped to a neighbour edge, and they agree with `GetRect`.
    - `OverlayRebuildRequests` did not change during the moves and rose by exactly 1 at release.
    - `History.NextUndoText` names Move; `Undo()` puts X and Y back, and the overlay rebuild count rises by exactly 1.
  - **Steps stay live while recorded** (the header validates them as they are recorded). With the new menu open, so the header subscribes, each of Insert ▸ Stat ▸ KPS and Duplicate leaves `History.CanUndo` true, `NextUndoText` equal to the translated label (`Tr("MENU_KVE_INSERT")`, `Tr("KVI_DUPLICATE")`: a translation, never a key), and the window header's undo button enabled.
  - **Commands, each one undo step that undo reverses exactly** (`KvStore.Current.ToJson()` equal to before):
    - Duplicate (2 selected gives 2 new, selected, offset by 20);
    - Cut then Paste;
    - Delete;
    - To Front and To Back (the selection is last or first in `AllElements`);
    - Align Left over 3, and Spread H over 3 (equal gaps ±0.01);
    - Hide then Show;
    - Copy Style from A then Paste Style onto B (B's style fields equal A's; place and binding unchanged).
  - **Select All** selects every element and records no step (`History.NextUndoText` unchanged).
  - **Ctrl+]** with 3 elements and the first selected: `Editor.Tick` with `]` down and Ctrl held makes it last in `AllElements`, not second.
  - **Insert.**
    - Insert ▸ Stat ▸ Max adds one Stat with `StatType == "kpsMax"` whose centre (X + W/2, Y + H/2) equals `Canvas.ViewCentre` ±1.
    - Insert ▸ Key adds a Key whose capture is armed (`KeyCaptureService.IsCapturing`); `KeyCaptureService.Cancel()` after.
    - The Insert menu has no Knob item.
  - **Context menu.** A synthetic right-click on a key opens a popup whose rows include Rebind Key, Cut and Bring to Front. A right-drag of 20 px pans by 20 and opens none.
  - **Double-click.** A double-click on a key arms capture (cancel after). On a stat it does not.
  - **Epoch** (Review Focus 1).
    - After a Move, `KvStore.Current.Add(tab, clone)` (what the classic editor does): `History.Undo()` changes nothing in the document, and the header's undo button is disabled for that step.
    - After a Move, a foreign `KvStore.Replace(KvDocument.Parse(KvStore.Current.ToJson()))` has the same effect.
    - After a Move, `KvStore.Current.Remove(tab, k)` then `Add(tab, k.Clone())` (a foreign delete plus add, equal counts) has the same effect.
    - After a Move and a foreign `Replace`, record and undo an unrelated step (`Facet.History.Record("x", "x", () => { }, () => { })`, then `Undo()`, which runs `AfterApply` and `Committed`): the Move step is still stale, and `History.Undo()` leaves the document unchanged.
    - After Duplicate, then Delete, then two undos, every step is applied and nothing went stale.
  - **Counts** (Review Focus 2). Set `Count = 41` and `Count = 7` on two keys directly (as presses do), then Insert a key and Undo: both counts are still 41 and 7. The overlay box of the first key shows 41 after the rebuild. (Reset Count is Task 8's.)
  - **Prefs.** Toggling View ▸ Grid writes `KvShowGrid` and the canvas's `ShowGrid`. Both are put back by `KvGuard`.
- [ ] **Step 2: Run** the in-game block. Expected: FAIL.
- [ ] **Step 3: Implement.** Regenerate stubs first if a new Facet or UIElements member is used.
- [ ] **Step 4: Run.** Expected: `fail=0`, and `scripts/test.sh` passes.
- [ ] **Step 5: Commit** (Q), in this order:
  - `chore: regenerate stubs for the key viewer canvas` (if needed);
  - `feat: draw key viewer elements on the editor canvas from their fields`;
  - `feat: edit, arrange and insert key viewer elements from the menu bar`;
  - `test: check the key viewer canvas, its commands, undo and counts in game`.

---

### Task 8: The inspector rows, Mixed, key capture, and parity with classic (Quartz)

**Files:**
- Create in `Q/Quartz/UI/FacetUi/KeyViewerEditor/` (`#if !IL2CPP`; they name Facet and KV types only):
  - `KvInspectorPages.cs`: tabs per kind, title, shared row helpers;
  - `KvInspectorPages.Element.cs`, `.Style.cs`, `.Rain.cs`, `.Counter.cs`.
- Create: `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.KvInspector.cs`
- Modify: `KvLayoutModel.Elements.cs` (`Inspector`, `InspectorTitle`), `FacetSelfTestChecks.cs`

**Interfaces:**
- Consumes:
  - `Bind.Many<KvElement, T>(items, get, set, key, all)`, `Bind<T>.Mixed`, `ControlOptions.UndoDocument`, `Controls.Key` + `KeyOptions` + `Controls.BeginCapture`, `Controls.Live` (Plan 12);
  - `KvLayoutModel.UndoDocument`, `KvEditOps.Key/Find` (Tasks 5–6).
- Produces:

```csharp
internal static class KvInspectorPages {
    internal static IList<Facet.NavItem> For(IReadOnlyList<KvElement> selection, KvInspectorContext ctx);
    internal static string Title(IReadOnlyList<KvElement> selection);            // KVI_TITLE with the kind / KVI_MULTI_TITLE with the count
    internal static IReadOnlyList<string> RowIds(KvElementKind kind, bool multi, string tab);   // every row Id the tab can show; for checks
}
internal sealed class KvInspectorContext {                // what rows need from the model, without naming PrismLib.UI
    internal Func<IReadOnlyList<KvElement>> Selection;  internal Func<IReadOnlyList<KvElement>> All;  internal Func<KvElement, string> Key;
    internal Func<object> UndoDocument;  internal Action Changed;  internal string Tab;          // Tab: the edited layout, for count steps
}
```

- **Tabs.**
  - Key: Element `KVI_TAB_ELEMENT`, Style `KVI_TAB_STYLE`, Rain `KVI_TAB_NOTE`, Counter `KVI_TAB_COUNTER`.
  - Stat: Element, Style, Counter.
  - Graph and Knob: Element, Style.
  - Mixed kinds: the tabs every selected kind has.
  - Empty selection: one page with an `Info` row of `KVI_EMPTY`.
  - Classic's Settings tab is not repeated (spec G1 item 4).
- **Rows.** Port every row of `Editor/KvInspector.Element.cs`, `.Style.cs`, `.Note.cs`, `.Counter.cs`, `.Multi.cs` (except `BuildArrange`: Arrange ▸ Align/Spread replace it) and `.Toolbar.cs` (`BuildHiddenFlag`). Keep the same order, the same conditions (single vs batch, kind tests, `anyLabel`-style gates through `VisibleWhen`), and the same range, step, default and format. Each row gets:
  - **Id and label** = `GenerateUI.LocaleKeyFromId(classicId)`. Where the classic label calls `Init`/`Localize` with another key, use that key as the label. Headers become `Controls.Section` with the classic header key.
  - **Tooltip** = the classic `AddToolTip` key.
  - **Bind** = `Bind.Many<KvElement, T>(ctx.Selection, get, set, ctx.Key, ctx.All)` with the classic getter and setter. A setter that classic marked `rebuild: true` also calls `KeyViewerOverlay.RequestLayoutRebuild()` (debounced).
  - **`o.UndoDocument = ctx.UndoDocument`** on every row.
  - Count steps hold no `KvElement`: an editor restore orphans every reference, and a foreign replace leaves them writing into the old document.
    - The Presses row (single key) is `Bind.Many(ctx.Selection, get, set, ctx.Key, ctx.All)` like every other row.
    - Reset Count is one `Facet.History.Step(<its classic label key>, null, Facet.History.BoundTo(ctx.UndoDocument), QuartzHost.Host.Translate)` recording `(ctx.Tab, KvEditOps.Key(e), oldCount)` per selected element. Undo and redo re-find each with `KvEditOps.Find(KvStore.Current, tab, key)` and skip a missing one.
    - These are the only count steps.
  - The Key and Ghost Key rows (single key) are `Controls.Key` rows:
    - `Capture = done => KeyCaptureService.Start(k => done(k == KeyCode.None ? null : k.ToString()), null)`, `CancelCapture = KeyCaptureService.Cancel`;
    - the setter calls `BindKey`/`BindGhostKey`;
    - Ghost Key also has a clear button keyed `KEYVIEWER_GHOST_UNSET`.
  - Colours use Facet's colour row with the classic alpha flag. Segment rows (stat type, graph type, counter alignment) use `Controls.Choice<T>`.
- **After changes.** `Controls.AfterChange(container, ctx.Changed)` is already wired by the frame (Task 3). `Changed` redraws the selection's boxes and calls `Committed`.

- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.KvInspector.cs`.
  - **Parity with classic (in game).**
    - Build a scratch document with `KvDocument.Parse(json)`: one tab with 3 keys, 2 stats (kps, total), 1 graph. Never touch `KvStore.Current`.
    - For each case, build both sides:
      - the classic side: a throwaway `KvCanvas.Create(t)` + `KvInspector.Attach(canvas)` + `BindHost(...)` under a hidden `RectTransform` on Quartz's classic canvas; `canvas.Bind(scratch, tab)`; the case's selection through the canvas's internal selection setter; each classic tab chosen through `KvInspector`'s private tab selector (reflection); read the private `tracked` list's `UIObject.Id`s; destroy all after;
      - the new side: `KvInspectorPages.For(selection, ctx)` built into a throwaway container on the open new menu's surface, one tab at a time, reading every row's `name` with the `-input` suffix trimmed.
    - The cases are a single key, a single stat, a single graph, three keys, and key + stat.
    - Expected, per case and tab: `{ LocaleKeyFromId(id) }` from classic equals the new side's set. Excluded: classic's Settings tab, and the classic toolbar buttons that the menu bar now holds (`KVI_UNDO`, `KVI_REDO`, `KVI_DUPLICATE`, `KVI_DELETE`, `KVI_COPY_STYLE`, `KVI_PASTE_STYLE`, `KVI_Z_*`, `KVI_SNAP_*`, `KVI_ADD_*`, `KVI_ZOOM_*`, `KVI_SNAP`), and classic's multi-select Arrange rows, which Arrange ▸ Align/Spread replace (`KVI_SNAP_LEFT/RIGHT/TOP/BOTTOM`, already under `KVI_SNAP_*`, and `KVI_SPREAD_H/V`).
    - On a mismatch, the check's detail lists the missing and extra ids.
  - **Mixed.** Select two keys whose label sizes differ: that slider's `Bind.Mixed` is true and it shows Facet's mixed text. Setting it writes both, and one undo puts both back.
  - **Keys after replace.** Edit a row, then run `Restore(Capture())` (a replace). Undoing the row's step still reaches the element: found by key, not by reference.
  - **Reset Count after a replace** (Review Focus 2), inside `KvGuard` on a scratch 8-key tab (as in Task 7): set `Count = 41` and `Count = 7` on two keys, Reset Count on both, Insert a key, undo the Insert, then undo the Reset. Both read 41 and 7 again, from `KvStore.Current`'s elements and from the overlay boxes.
  - **Capture.** The Key row's `BeginCapture` starts `KeyCaptureService`. Its `Cancel()` leaves the binding unchanged. A captured `KeyCode.F7`, delivered through the service's `captured` callback, binds F7, is one undo step, and the undo restores the old key.
  - **Rebind in order.** Select three keys in a 3-wide row placed out of order; Rebind Keys in Order. The listening status shows `(1/3)`. Delivering F1, F2 and F3 binds them left to right. Escape partway leaves the rest unchanged.
  - **Performance.** Select all 108 keys of a 108-key tab (`KvMigration.GenerateStockTab(doc, tab, KvPresets.Style108)` inside `KvGuard`). Log `[perf] key viewer inspector 108 keys` and assert it ≤ 50 ms.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement** the pages. Keep each file ≤ 500 lines.
- [ ] **Step 4: Run** the in-game block, `scripts/test.sh`, `check_conventions.py` and `validate_i18n.py`. Expected: `fail=0`, all pass. The parity check prints the per-case row counts as INFO.
- [ ] **Step 5: Commit** (Q):
  - `feat: edit key viewer elements in the new inspector with every classic row`;
  - `test: check the key viewer inspector against the classic editor's rows`.

---

### Task 9: Tabs and the File menu: presets, import, export (Quartz)

**Files:**
- Create: `Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel.Files.cs`, `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.KvFiles.cs`
- Modify: `KvLayoutModel.cs` (layout members), Lang, `FacetSelfTestChecks.cs`

**Interfaces:**
- Consumes:
  - `KvStore.ImportFromPath`, `ExportToPath`, `DmNoteGaps`, `RevealLibrary`, `LibraryDir`;
  - `KeyViewerOverlay.ImportDmNoteCss(out string)`, `KeyViewerSettings.Serialize/Deserialize`;
  - `KvMigration.GenerateStockTab/GenerateStockFootTab`, `KvPresets.Styles`, `KeyViewerSettings.MaxFootStyle`;
  - `FileDialog.PickFile/SaveFile`.
- Produces (`KvLayoutModel`):
  - `Layouts(g)`: `doc.Tabs` filtered by `IsFootTab`.
  - `Name` is `TabName`.
  - `LimitText`: null while `KvStore.Current.CustomTabCount < KvDocument.MaxCustomTabs` (classic `AtTabLimit`), else `KEYVIEWER_EDITOR_TAB_MAX` formatted with that count.
  - `NewItems(Hands, created)`:
    - `{ Id = "empty", Text = MENU_KVE_NEW_TAB }`, which makes `EnsureTab(NewTabId(), UniqueTabName(Tr("MENU_KVE_NEW_TAB_NAME")))`;
    - then one item per `KvPresets.Styles` entry, with `KEYVIEWER_STYLE_*` text. Copy the classic `StyleName` mapping from `PageKeyViewer*.cs`.
  - `NewItems(Feet, created)`: 2–16 keys (`KEYVIEWER_FOOT_COUNT`), as classic `AddFoot`.
  - Each `NewItems` item creates the tab, `Show`s it and calls `created(id)`. It never wraps itself: the editor and the switcher wrap each item's `Run` in a step (Tasks 3 and 4).
  - `Duplicate`, `Delete`, `Rename` and `Move` are `DuplicateTab`, `RemoveTab`, `RenameTab` and `MoveTabTo`. A deleted `editing` falls back through the `Editing` getter (Task 6).
  - `Export(layout)` shows the layout's group for the export, runs `KvStore.Export(KvExportFormat.DmNote, …)`, and puts the selection back.
  - `FileItems`, in order:
    - Import DM Note Config (.json); Import Quartz Layout (.qkv); Import DM Note CSS (`KEYVIEWER_DM_CSS_IMPORT`);
    - separator; Export as DM Note Config (`KEYVIEWER_EDITOR_EXPORT_JSON`); Export Quartz Layout (`KEYVIEWER_EDITOR_EXPORT_QKV`);
    - separator; Open Presets Folder (`KEYVIEWER_EDITOR_OPEN_FOLDER`, `KvStore.RevealLibrary`).
  - `internal bool ImportPath(string path, out string message)` is what the pickers call, and what the checks call directly. It runs `KvStore.ImportFromPath` inside `ImportStep`.
  - `internal bool ExportPath(string path, KvExportFormat f, out string message)`.
- **Import is one undo step** (spec "Calls made after review", Editor behaviour), for all three imports:
  - `internal void ImportStep(string labelKey, Func<bool> import)` runs `import` inside `Facet.History.Snapshot<string>` whose capture is `{"layout": Capture(), "settings": KeyViewerOverlay.Conf.Serialize()}` (so it re-owns the token like every capture), bound and translated like every step (Task 3), then `Committed()`.
  - Its restore is `Restore(layout)` plus `Conf.Deserialize(settings)`, `KeyViewerOverlay.Apply()` and `Save()`.
  - The .json and .qkv pickers open in `KvStore.LibraryDir` with one extension each, `["json"]` and `["qkv"]`, and call `ImportPath`. Import DM Note CSS is `ImportStep(…, () => KeyViewerOverlay.ImportDmNoteCss(out err))`, which opens its own `["css"]` picker; a cancelled picker changes nothing, so the equal captures record no step.
  - Messages:
    - .qkv with settings: `KEYVIEWER_EDITOR_IMPORTED_QKV` with the count;
    - else `MENU_KVE_IMPORTED` with the new tab's name;
    - an error is the store's own error text, `Say`'d with `Role.Danger`.
- **Export messages:**
  - .json with gaps: `KEYVIEWER_EDITOR_EXPORTED_JSON_GAPS`, with the `DmNoteGaps()` list joined;
  - .json without: `KEYVIEWER_EDITOR_EXPORTED_JSON`;
  - .qkv: `KEYVIEWER_EDITOR_EXPORTED_QKV`.
- **New Lang:**

| Key | en-US | ko-KR |
|---|---|---|
| MENU_KVE_NEW_TAB_NAME | Layout | 레이아웃 |
| MENU_KVE_IMPORT_JSON | Import DM Note Config (.json) | DM Note 설정 가져오기 (.json) |
| MENU_KVE_IMPORT_QKV | Import Quartz Layout (.qkv) | Quartz 레이아웃 가져오기 (.qkv) |
| MENU_KVE_IMPORTED | Imported "{0}". | "{0}"을(를) 가져왔어요. |

- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.KvFiles.cs`, inside `KvGuard`:
  - **Presets.**
    - File ▸ Presets lists `KvPresets.Styles.Length` items in classic order.
    - 8 Keys adds one hand tab of 8 keys, shown and edited; it is one undo step, and the undo removes it. With the new menu open, right after it `History.CanUndo` is true, `NextUndoText` is `Tr("MENU_KVE_NEW_FROM_PRESET")`, and the header's undo button is enabled.
    - File ▸ New Layout Tab and the strip's ＋ items are steps the same way.
    - Feet + ▸ 4 Keys adds a foot tab of 4.
    - Feet's title menu Hide Foot Keys sets `SelectedFootTab` null, and undo restores it.
  - **Strip.**
    - Rename by `BeginRename`, then Enter, sets `TabName`.
    - Reordering hand tab 0 to 1 is `MoveTabTo` within Hands.
    - Duplicate adds a copy right after it.
    - Delete through the confirm's OK removes it; Cancel keeps it.
    - With `MaxCustomTabs` reached (fill scratch tabs to 30 inside the guard), Add shows the `KEYVIEWER_EDITOR_TAB_MAX` text in `kle-status` and adds nothing.
    - Clicking a hand tab shows it on screen, and an undo puts the previous one back.
  - **Import.**
    - Export the scratch tab with `ExportPath(tmp/a.json, DmNote)`, change the scratch tab, then `ImportPath(tmp/a.json)`: a new tab equal to the exported one (by `AllElements` geometry and keys) is shown.
    - One undo puts the document and `Conf.Serialize()` back exactly.
    - `ImportPath` on a file whose content is `x` returns false, with the status in `Role.Danger`, and records no step.
    - `ImportStep` around a settings-only change (`() => { Conf.DmCssEnabled = !Conf.DmCssEnabled; return true; }`, the shape of the CSS import without its picker) is one step, and one undo puts `Conf.Serialize()` back exactly.
  - **.qkv** carries a changed Key Viewer setting: `ExportPath(tmp/b.qkv, Quartz)` with `DmScale = 1.7`; set it to 1.0; import. `DmScale` is 1.7 again, and one undo gives 1.0.
  - **Gaps.** A scratch key with a ghost key, exported as DM Note: the status contains the translated `KEYVIEWER_DMGAP_GHOST`.
  - **Menu shape.** File's items have the ids or texts listed above, in order. Open Presets Folder is enabled. Do not run it.
  - **Counts.** An import's undo keeps live counts set before the import (as in Task 7).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the in-game block and `validate_i18n.py`. Expected: `fail=0`; exit 0.
- [ ] **Step 5: Commit** (Q):
  - `chore: add key viewer editor file strings`;
  - `feat: manage key viewer layout tabs from the editor's strip`;
  - `feat: import and export key viewer layouts from the editor's File menu`;
  - `test: check key viewer tabs, presets, import and export in game`.

---

### Task 10: The switcher in Quartz: hub button, menu bar, hotkey (Quartz)

**Files:**
- Create: `Q/Quartz/UI/KvSwitcherHotkey.cs`, `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.KvSwitcher.cs`
- Modify:
  - `KvEditorPage.cs`, `KvEditorDoor.cs` (switcher bodies), `KvLayoutModel.Elements.cs` (`Thumb`), `KvLayoutModel.cs` (`Committed`);
  - `FacetBridge.cs` (`OpenKvSwitcher`, `ToggleKvSwitcher`, `KvSwitcherUsable`);
  - `FacetSelfTestChecks.KvEditor.cs` (`KvGuard` also keeps and restores `KvSwitcherKey` and `KvSwitcherModifier`);
  - `UICore.Visibility.cs` (`KvSwitcherHotkey.Tick()` after `TickKvEditor`);
  - `UICore.Reorganize.cs`;
  - `CoreSettings.cs` (`KvSwitcherKey = 0`, `KvSwitcherModifier = (int)Keybind.KeyModifier.None`: fields, `Serialize`, `Deserialize`);
  - `OverlayPages/KeyViewer.cs` (hotkey rows), `FacetSelfTestChecks.InLevel.cs`, `FacetSelfTestChecks.cs`, Lang.

**Interfaces:**
- Consumes: `KeyLayoutSwitcher<T>.Open/Toggle/Show/Hide/Visible` (Task 4); `GameStats.InGame`; `UICore.ToggleHotkeyAllowed`; `PrismRules.HotkeyRefused`.
- Produces:

```csharp
internal static class KvSwitcherHotkey {                       // Quartz/UI, every flavour
    internal static void Tick();                                // Keybind.KeyDown / ModifierHeld readers
    internal static void Tick(Func<KeyCode, bool> down, Func<Keybind.KeyModifier, bool> modHeld, bool playing);
    internal static bool Allowed(bool modHeld, bool down, bool playing);   // !playing && UICore.ToggleHotkeyAllowed(modHeld, down)
    internal static bool TrySet(int modifier, int key);         // key 0 clears; refuses HotkeyRefused and the menu hotkey's own chord
}
// FacetBridge
[NoInlining] public static void OpenKvSwitcher();  [NoInlining] public static void ToggleKvSwitcher();   // state == 1 / Available, as their neighbours; nothing unless KvEditorDoor.Usable
[NoInlining] public static bool KvSwitcherUsable();             // KvEditorDoor.Usable; false under IL2CPP, so the every-flavour hub can ask
// UICore (UICore.Reorganize.cs)
internal static void HubOpen(string pageKey);                   // was HubSettings(); null = the page left open
```

- **Tick.** Nothing happens when `KvSwitcherKey == 0`. Otherwise, when `Allowed(modHeld(KvSwitcherModifier), down(KvSwitcherKey), GameStats.InGame)` holds, it calls `FacetBridge.ToggleKvSwitcher()`. `GameStats.InGame` is false while paused (spec "Switcher": works paused, in menus and the editor).
- **Opening.** `KvEditorPage.Switcher` is created on first open with `KeyLayoutSwitcher<KvElement>.Open(Model, edit)`. The model is the same `KvLayoutModel`, created without an editor when the page was never built. Its `edit(layout)`:
  - `Model.Show(group, layout)` as a step;
  - then `FacetBridge.NewMenuVisible() ? QuartzShell.Go("overlay.keyviewer") : UICore.IsReorganizing ? UICore.HubOpen("overlay.keyviewer") : FacetBridge.OpenNewMenu("overlay.keyviewer")`.
- The menu bar's `kle-layouts` button opens it (`openSwitcher` in `Build`).
- **Live previews.** `KvLayoutModel.Committed()` also calls `KvEditorPage.Switcher?.Refresh()` while it is `Visible`, so cards follow editor edits made with the switcher open (spec G2: a live mini preview).
- **Hub.**
  - `CreateReorganizeHub` adds `GenerateUI.Button(rect, () => FacetBridge.OpenKvSwitcher(), "Layouts", "menu_kve_layouts")`, so its label key is `MENU_KVE_LAYOUTS`.
  - It sits at `anchoredPosition (0, 128)`, 240 × 56, and the hub grows to 260 × 364. It is added only when `FacetBridge.KvSwitcherUsable()`, read at hub creation, so a failed or forced-off door adds no dead button; otherwise the hub is unchanged.
  - The Settings button calls `HubOpen(null)`.
- **Hotkey rows** on the Key Viewer card, after the font row, inside `#if !QUARTZ_KEYVIEWER` (that flavour has no switcher), each with `o.VisibleWhen = () => KvEditorDoor.Usable`:
  - `Controls.Key(kv, "MENU_KVE_SWITCHER_KEY", Bind.To(() => C.KvSwitcherKey == 0 ? null : ((KeyCode)C.KvSwitcherKey).ToString(), s => Set(s)), o => { o.Id = …; o.Tooltip = "DESC_MENU_KVE_SWITCHER_KEY"; o.Capture = …KeyCaptureService…; o.CancelCapture = KeyCaptureService.Cancel; })`, where `C` is `MainCore.Conf`;
  - a Dropdown `MENU_KVE_SWITCHER_MODIFIER` over `["PRISM_MODIFIER_NONE", Ctrl, Alt, Shift, Cmd]` (as `ShellSettings.Menu` builds its modifier row);
  - a refused set shows `MENU_KVE_SWITCHER_KEY_TAKEN` through `QuartzShell`'s toast or an `Info` row under the key row (`VisibleWhen` the last set was refused).
- **New Lang:**

| Key | en-US | ko-KR |
|---|---|---|
| MENU_KVE_SWITCHER_KEY | Layout Switcher Hotkey | 레이아웃 전환 단축키 |
| DESC_MENU_KVE_SWITCHER_KEY | Opens the key viewer layout switcher. Unbound until you set one, and ignored while a level is playing. | 키 뷰어 레이아웃 전환 창을 열어요. 직접 지정하기 전에는 비어 있고, 레벨을 플레이하는 동안에는 반응하지 않아요. |
| MENU_KVE_SWITCHER_MODIFIER | Layout Switcher Modifier | 레이아웃 전환 보조 키 |
| MENU_KVE_SWITCHER_KEY_TAKEN | That key is already used by the menu or a Prism window. | 메뉴나 Prism 창이 이미 쓰는 키예요. |

- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.KvSwitcher.cs`, inside `KvGuard`, with two scratch hand tabs and one foot tab:
  - **Cards.**
    - Opened from the menu bar's `kle-layouts`: the window shows two grids whose card counts are Hands' tab count, and Feet's + 1 (Hidden).
    - The cards shown on screen carry the active mark.
    - Each non-Hidden card's thumb is one element with a painted mesh.
  - **Click** a hand card that is not shown:
    - `SelectedTab` is it at once;
    - within 0.5 s `KeyViewerOverlay` has rebuilt with that tab (its box count equals the tab's element count);
    - one `History.Undo()` restores the previous tab.
  - **Hidden.** Clicking it sets `SelectedFootTab` null; undo restores it.
  - **Double-click** a card: the switcher hides, the new menu shows `overlay.keyviewer`, and `Model.Editing` is that tab.
  - **Context menu** rows are Edit, Rename, Duplicate, Delete and Export as DM Note Config.
    - Delete through the confirm removes the tab, and undo brings it back with its elements.
    - Rename through `BeginRename` renames.
  - **+ New from Preset** on Hands ▸ 8 Keys adds a card. `History.NextUndoText` is `Tr("MENU_KVE_NEW_FROM_PRESET")`, `OverlayRebuildRequests` rose by 1 (it was committed), and one `History.Undo()` removes the tab and its card.
  - **Hub.** With reorganize mode entered (`UICore.OpenToHub()`), the hub's `Layouts` button exists, and its click opens the switcher. Hiding the switcher leaves the hub. Restore the menu state as found.
  - **Forced-off door** (Review Focus 4), with `KvEditorDoor.ForceGone = true`, reset in a `finally`:
    - `KvSwitcherHotkey.Tick(k => k == KeyCode.F9, _ => true, false)` leaves `KvEditorPage.Switcher` null or hidden;
    - `FacetBridge.OpenKvSwitcher()` opens nothing;
    - a hub built by `UICore.OpenToHub()` has no `Layouts` button and is 260 × 300;
    - the hotkey rows are hidden.
  - **Hotkey.**
    - `KvSwitcherHotkey.TrySet((int)Alt, (int)KeyCode.P)` is refused (Prism chord).
    - Setting the menu's own chord is refused.
    - `TrySet(0, (int)KeyCode.F9)` is accepted and saved.
    - `Tick(k => k == KeyCode.F9, _ => true, playing: false)` toggles the switcher open, then closed.
    - With `playing: true` it does nothing.
    - With the key row capturing (`KeyCaptureService.IsCapturing`) it does nothing.
  - **Row.** The page shows `MENU_KVE_SWITCHER_KEY` and `MENU_KVE_SWITCHER_MODIFIER` rows on the Key Viewer card. With nothing bound, the key row reads empty.
  - **Performance.** With ≥ 10 cards including a 108-key tab, log `[perf] key viewer switcher open` and assert it ≤ 100 ms (first open in the run).
  - **In a level** (`FacetSelfTestChecks.InLevel.cs`, after `EnterLevel`, under the same `KvGuard`):
    - while playing (`GameStats.InGame`), `KvSwitcherHotkey.Tick(k => k == KeyCode.F9, _ => true, GameStats.InGame)` opens nothing;
    - with `scrController.instance.paused = true` it opens the switcher;
    - a card click switches the overlay's tab while paused, with every count of the tab it switches back to unchanged after the undo;
    - unpause and close as found.
- [ ] **Step 2: Run** `facet-selftest`, then `facet-level-selftest`. Expected: FAIL.
- [ ] **Step 3: Implement.** Regenerate stubs first if needed.
- [ ] **Step 4: Run both markers.** Expected: `fail=0` twice.
- [ ] **Step 5: Commit** (Q):
  - `chore: add key viewer switcher strings`;
  - `feat: open the key viewer layout switcher from the hub, the editor and a hotkey`;
  - `test: check the key viewer switcher, its hotkey and a switch mid-level`.

---

### Task 11: Performance, CI, flavours, the no-UI door and docs

**Files:**
- Modify: `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.KvCanvas.cs` (the drag budget), `Q/stubs/` (verify only), `Q/agents/project.md`

**Interfaces:**
- Consumes: everything above.
- Produces: no new API.

- [ ] **Step 1: Drag budget** (Review Focus 3).
  - In `KvCanvas` checks, on a 108-key tab (`KvMigration.GenerateStockTab(doc, tab, KvPresets.Style108)`) made inside `KvGuard`: select all, then dispatch 60 synthetic pointer moves of 2 px.
  - Time each dispatch with a `Stopwatch`. Log `[perf] key viewer drag 108 mean/worst`, and assert mean ≤ 2 ms and worst ≤ 6 ms.
  - Assert `OverlayRebuildRequests` is unchanged until release and +1 after.
  - Log `[perf] Key Viewer page build` with the 108-key tab shown.
- [ ] **Step 2: CI.**
  - Run `tools/gen-stubs.sh --check` after building `stubs/Stubs.proj`. Commit only a real Facet, UIElements, UnityEngine or PrismLib.UI diff.
  - Run the four CI builds from `.github/workflows/ci.yml`: ML, UMM, KeyViewer ML and KeyViewer UMM, each with `-p:UseStubs=true -p:GamePath= -p:GameData=`.
  - Run `scripts/test.sh`, `check_conventions.py` and `validate_i18n.py`.
  - Expected: zero errors and warnings, all `ok:`, exit 0.
- [ ] **Step 3: Flavours.**
  - Run `dotnet build Quartz/Quartz.csproj -c Release_IL2CPP -p:AutoInstall=false` and `tools/build-keyviewer.sh Release both`. Expected: both build.
  - `git diff --stat <Task 1 HEAD> -- Quartz/Features/KeyViewer/Editor Quartz/Features/KeyViewer/PageKeyViewer*.cs` is empty.
  - If this machine cannot build IL2CPP at all, report NEEDS_CONTEXT with the error. Do not skip it.
- [ ] **Step 4: No-UI door** (Review Focus 4).
  - Build without installing (this step runs outside the rig guard, and `scripts/build.sh` always installs into the live game): `cd Q && dotnet build Quartz/Quartz.csproj -c Release -p:AutoInstall=false -p:LoaderTarget=ML`, then the same with `-p:LoaderTarget=UMM`.
  - Run, for each DLL (`Q/Quartz/bin/Release/netstandard2.1/Quartz.dll` and `Q/Quartz/bin/umm/Release/netstandard2.1/QuartzUmm.dll`): `NO_UI=1 P/tools/check-bridge.sh "<dll>" Quartz.UI.FacetUi.KeyViewerEditor.KvEditorDoor Build Tick OpenSwitcher ToggleSwitcher`, then `NO_UI=1 P/tools/check-bridge.sh "<dll>" Quartz.UI.FacetUi.FacetBridge KvSwitcherUsable OpenKvSwitcher ToggleKvSwitcher TickKvEditor`.
  - Run plan 10's PrismBridge method list too, in normal and `NO_UI=1` mode. Expected: 0 FAIL.
- [ ] **Step 5: Final runs.**
  - Run the in-game block with both markers (MelonLoader beside Topaz, Sapphire and CamDisplay). Expected: `fail=0` twice, every `[perf]` line kept, and `[perf] new menu first open` ≤ 50 ms.
  - The `KeyViewerLayout.json` comparison exits 0.
  - `git status --short` is clean in P and Q, apart from gitignored `lib/`.
- [ ] **Step 6: Docs.** In `Q/agents/project.md`:
  - Under "The new menu", describe:
    - the Key Viewer page's two columns;
    - `KvEditorDoor` and the fallback card;
    - `KvLayoutModel` and the steps (snapshot, replace, epoch, counts);
    - the switcher's three ways in;
    - `KvSwitcherHotkey`.
  - Amend the "Prism" rule at line 212: FacetUi files that name PrismLib.UI types are `#if !IL2CPP && !QUARTZ_KEYVIEWER` and are reached only through `KvEditorDoor`'s NoInlining `…Impl` methods after `PrismBridge.UiAvailable`.
  - Commit Q: `docs: describe the key viewer editor page and the layout switcher`.
- [ ] **Step 7: Hand back.**
  - Leave all branches unpushed.
  - Report the DONE lines, every `[perf]` line, the check counts per task, and the Lang keys pending i18n sync (all `MENU_KVE_*`).

---

## Self-review

- **Spec coverage.**
  - G1 left column, and the classic row removed: Task 6.
  - Menu bar with the exact File/Edit/Insert/Arrange/View contents, undo/redo, Snap, zoom: Tasks 3, 7, 9.
  - Tabs (select, add from preset, add foot 2–16, duplicate, delete with confirm, hide foot, reorder, rename, 30-tab limit): Tasks 3, 9.
  - Every canvas behaviour: Plan 12's `Canvas<T>`, wired and checked in Task 7.
  - Inspector (four tabs, every classic row, Mixed, key and ghost capture, no Settings tab): Task 8.
  - Status by name, import/export results, limits: Tasks 6, 9.
  - Live overlay and one undo step per edit: Tasks 3, 7.
  - Classic kept for IL2CPP and the KeyViewer flavour: Task 11.
  - G2:
    - cards grouped, active marked, Feet Hidden, click/double-click/right-click, "+ New from Preset": Tasks 4, 10;
    - hub, menu bar and unbound hotkey: Task 10.
  - "Calls made after review":
    - the static canvas: Task 7;
    - undo bound to the document, counts kept, and import, switch and delete undoable: Tasks 5, 7, 9, 10;
    - cut, select all, stat by type, grid/guide toggles, hide/show, right-click and right-drag, no Knob: Task 7;
    - one strip with groups, Hide Foot Keys in the Feet menu, rename by double-click or menu: Tasks 3, 9;
    - Topaz parity features for Quartz (Rebind key, Rebind keys in order, Insert › Key arms capture): Tasks 7, 8;
    - the switcher's hotkey gate and switch at once: Task 10.
  - Anti-goals: no lost layout (`KvGuard` plus the JSON comparison), classic unbroken (Task 11 diff guard), no MIT contamination (P files written from behaviour, no Lang text), no stutter (Task 11 budget), first open (Task 11).
- **Facet APIs.** Every Facet name used is in Plan 12's Interfaces. No Facet task is needed.
- **Types.** These names are the same in every task:
  - `IKeyLayoutModel<T>`, `KeyLayoutEditor<T>.Do/Step/Say/Changed/Tick`, `KeyLayoutSwitcher<T>.Open`;
  - `KeyLayoutText.*`, `LayoutGroup`, `KeyLayoutBox`;
  - `KvEditEpoch.Token/Own/Adopt` (`Own` from `Capture` only, `Adopt` from `Restore` only), `KvDocument.StructureHash/KeepCountsFrom`, `KvEditOps.Key/Find`;
  - `KvEditorDoor.Build/Tick/OpenSwitcher/ToggleSwitcher/Usable/ForceGone`, `FacetBridge.KvSwitcherUsable`;
  - `KvLayoutModel.Editing/ImportStep/ImportPath/ExportPath/OverlayRebuildRequests`, `KvInspectorContext.Tab`;
  - `KvSwitcherHotkey.Tick/Allowed/TrySet`;
  - `KvGuard(Func<IEnumerator>)`, created in Task 6 and extended in Tasks 7 and 10.
- **Task order.** No task's checks use a later task's code: Tasks 7 and 8 make their scratch tabs with `KvMigration` directly, Reset Count is checked in Task 8, and Insert ▸ Key arms capture through Task 7's own `Rebind`.
- **Proportion.** Bodies are left to the implementer, except the label table, the Lang text and the check assertions, which the plan has to fix.
