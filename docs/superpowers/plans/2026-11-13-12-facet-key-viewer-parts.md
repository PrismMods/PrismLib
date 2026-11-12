# Facet parts for the key viewer editor (plan 12) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Facet 0.2 gains every part and API change that the key viewer editor, the layout switcher and Topaz's copy of them need. Plans 13–15 then build the editor page on it without reaching around Facet.

**Architecture:**
- **`Canvas<T>` owns gestures and selection chrome; the consumer owns the items.**
  - The consumer draws its items into the canvas's `Content` layer, in canvas units. Facet scales and pans that layer.
  - Facet reads and writes geometry only through `GetRect`/`SetRect`.
  - Snapping, the grid, resize, marquee hits, z-steps, zoom and fit are plain BCL code in `Facet/Core/CanvasMath.cs`. That code is tested offline and allocates nothing per move.
  - Outlines, handles, guides, the marquee, the grid and the zoom badge are drawn by one element through `generateVisualContent`, so their cost does not grow with the selection.
- **Undo grows three shapes, all in Core:**
  - grouped steps (`History.Step`, a scope);
  - snapshot steps (`History.Snapshot`);
  - validity: a step is bound to the document it was recorded on (by reference), goes stale once that document is replaced, and comes back to life if it returns; Ctrl+Z skips stale steps to the next live one.
  
  Rows can opt out of recording (`Undoable`) or bind their steps to a document (`UndoDocument`). An undo or redo of a row's step raises that row's `Committed`.
- **One command list.** A `MenuItem` list feeds the menu bar, the context menu at the pointer, and host-polled shortcuts (`Menus.HandleKeys`).
- **Cross-version state** gains one shared undo stamp, Coord entry slot 10, and a test-only animation hold. Every other addition is per copy.
- **Consumers.** Only the last task edits PrismLib.UI and Quartz, and only where a Facet change forces a call-site change. PrismLib.UI keeps its own public signatures.

**Tech Stack:** C# `netstandard2.1`, UnityEngine.Modules 2022.3.0 reference assemblies, `dotnet build`, `mcs` + `mono` for `./test.sh`, and the Gallery autotest through `tools/ingame.sh`. The rig is macOS with MelonLoader + UMMBridge.

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read these sections:
- G1, item 3 (the canvas behaviour list this plan reproduces) and items 1–2 and 4–5;
- G2;
- G5 (the ranked list; this plan is items 1–9, 11–13 and part of 10);
- "Anti-goals";
- "Constraints";
- "Calls made after review", parts "Editor behaviour", "Switcher" and "Pages and order".

Also read `Facet/CLAUDE.md` and `Facet/README.md`. The spec's recon notes are background only; every value this plan needs is copied here.

**Paths:**
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (Facet, branch `facet-0.2`, every task);
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`);
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`);
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`;
- **D** = `$G/UserData/Quartz`.

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

## Global Constraints

- **Repositories and branches.**
  - Every task works in F on `facet-0.2`.
  - Task 14 alone also commits in P (`suite-ui`) and Q (`facet-preview`), and only call sites that a Facet API change forces. PrismLib.UI keeps every public signature of its own.
  - In-game runs refresh the gitignored `lib/` copies in P and Q without committing them.
  - Topaz, Sapphire and CamDisplay are not edited; only PrismLib.UI and Quartz reference Facet.
  - **Never push, never stash, reset or switch branches.**
- **Commits.**
  - Conventional Commits, split finely.
  - **No `Co-Authored-By` trailer and no AI attribution of any kind.**
  - Commit only the task's own files: name them in `git add`, never `-A`.
  - No private ruling or ledger ids in code, comments, docs or commit messages. Cite the spec's sections.
- **Licences (spec "Constraints").** Facet and PrismLib are MIT; Quartz is GPL-3.0, and its key viewer code is mostly by koren and square3ang.
  - No Quartz key viewer code, strings or Lang text goes into Facet or PrismLib.
  - Facet and PrismLib parts are written from behaviour.
  - Quartz's `Quartz/UI/FacetUi` code is the user's own.
  - The Gallery's demo editor uses plain coloured boxes with generic names ("Box 1"), never key viewer terms.
- **Version.** Facet 0.2 is unreleased, so new and changed public API needs no bump. Cut no tag and no release.
- **Shared state.** Follow `Shared`/`Coord`:
  - a key's value type never changes;
  - Coord entry slots are only appended (this plan adds slot 10);
  - a reader checks `Length` before reading a slot;
  - nothing allocates on per-frame or per-key paths.
- **Unchanged Facet rules.**
  - Unity 6 runtime UI Toolkit with inline C# styles; no USS and no UXML.
  - Every callback goes through `Events.On` and per-element state through `Data`; no public type derives from a Unity type.
  - Every call into consumer code goes through `Safe`, logged at most once per host and site per 10 s. Nothing logs per frame.
  - Colours go through `Paint` roles.
  - Sizes and looks come from `Theme.For(e).Sizes`/`.Looks`, read at build time and never on a drag or per-frame path.
  - Keys are host-polled; Escape and the wheel are answered once per frame; popups live on the shared Popup-layer surface.
  - Keep every landmine in `Facet/CLAUDE.md`.
- **Delegate-only surface.** Quartz's CI stubs cannot compile UI Toolkit event types, `schedule.Execute` or `ITextEdition`. So no public member added by this plan names a UI Toolkit event type, `IVisualElementScheduledItem` or `ITextEdition`. C# `event Action…` members are fine. Task 1 adds the grep guard.
- **Text.**
  - Facet's own new words are English keys with a Korean entry in `Facet/Core/Words.cs`, in that table's existing style (statements in -니다, requests in -세요). The exact Korean is pinned where a task adds a word, and a word the table already has is not added again.
  - Check for duplicates with `grep -o '{ "[^"]*",' Facet/Core/Words.cs | sort | uniq -d`, which must print nothing.
  - Consumer text (menu items, card titles, status) comes in as English or Lang keys and is translated by the consumer's host, like every label.
  - A host may also answer Facet's own words, asked as `Facet:<english>` (Task 13).
  - This plan adds no Quartz Lang keys and no PrismLib words. If a Task 14 call-site change ever needs text:
    - Quartz Lang keys get en-US + ko-KR (Korean in -요), plus the other shipped languages where the classic keys exist;
    - PrismLib's own Korean table uses -니다.
- **Performance** (`[perf]` lines in `gallery.log`, asserted unless marked "logged"):
  - Canvas pointer move with 108 items all selected, and with 1 selected among 107 snap targets, snapping on: handler mean ≤ **1 ms** and worst ≤ **3 ms** over 120 moves each (Task 6).
  - `CanvasMath.Move` over 108 targets allocates **0 bytes** in 100 000 rounds (Task 3).
  - The chrome is **one** element, whatever the selection size (Task 4).
  - Inspector rebuild through `Controls.Live`, 25 rows under `Tabs.Pages`: ≤ **16 ms** (Task 7).
  - One refresh pass of 30 `Bind.Many` rows over 108 items: ≤ **1 ms**, mean of 20 (Task 7).
  - The Gallery Editor window's first open after warm-up, before any other section opens it: ≤ **50 ms** (Task 9).
  - The existing budgets still hold:
    - first window ≤ 50 ms;
    - 100-control refresh ≤ 0.2 ms;
    - re-theme ≤ 16 ms;
    - a hidden pane does no per-frame work.
- **Tests.**
  - Offline: `./test.sh` (BCL only) must end `ALL PASS` with every grep guard passing.
  - In game: the Gallery autotest through `tools/ingame.sh` must end `AUTOTEST DONE pass=N fail=0`.
  - Each task says which of the two it uses. New in-game sections read no animated value while other mods run; they run under the motion hold from Task 1.
  - A red in-game step whose test names a member the task has not added yet fails at build (`./build.sh` reports the missing member). That build failure is the expected FAIL.
- **The rig** (every in-game step):
  - One game at a time.
  - **Agents never quit any game.** A hung launch returns NEEDS_CONTEXT with the pid.
  - Check that the screen is not locked first, and wait for the player's own game to exit.
  - Press Screen Time's "Ignore Limit". In a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only, and take no other screenshots.
  - Back up and restore PrismLib's `settings.txt` and every touched settings file by md5, keeping the player's play stats.
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door the self-test already uses.
  - `dev.sh` always gets an explicit `REPOS`.
  - Task 1 builds `tools/rig-guard.sh` and makes `tools/ingame.sh` enforce all of this.
- **The in-game run.**
  - First-loaded wins within a Facet minor, so every `Facet.0.2.dll` on the rig must be this build. `tools/ingame.sh` refuses to launch otherwise.
  - Run `tools/ingame.sh` in the foreground with a 400000 ms timeout.

```bash
cd F && ./test.sh && ./build.sh
cd P && FACET_ROOT=F FORCE=1 tools/update-facet.sh && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && scripts/build.sh Debug ML
cd F && tools/ingame.sh
```

## Review Focus

1. **Undo after the document was replaced** (a profile switch or an import). A step bound to the old document does nothing, Ctrl+Z moves on to the next live step, and the header's tooltip never names a stale step. Pinned in Task 2.
2. **Editing a multi-selection, then selecting something else within 0.9 s and editing again.** These must be two steps. Undo restores each item's own old value, so mixed values come back, and it never writes into the newer selection. Pinned in Task 7.
3. **A right-click that wobbles versus a right-drag.**
   - Under 5 px of travel, a right-click opens the context menu and selects the item under the pointer.
   - From 5 px it pans and opens no menu.
   - A middle drag always pans.
   
   Pinned in Task 6.
4. **Keys while a text field has focus or a key capture runs.**
   - Arrows, Delete, `[` `]`, menu shortcuts and Ctrl+Z do nothing to the canvas or the history.
   - Escape cancels the capture without clearing the selection or closing the window.
   
   Pinned in Task 10.
5. **The consumer replaces its items under the canvas** (an undo restore or an import builds new objects with the same keys, or an item is deleted mid-drag).
   - The selection follows the keys.
   - Vanished items are pruned with one `SelectionChanged`.
   - A drag in progress finishes as one step over the survivors.
   - Nothing throws.
   
   Pinned in Task 4.

---

## File structure (F)

```
Facet/Core/CanvasMath.cs        new   Box; snap, grid, resize, marquee, z-step, zoom, fit, clamp
Facet/Core/Shortcut.cs          new   shortcut text: parse, platform display
Facet/Core/Bind.cs              moved from Facet/Bind.cs (no Unity types); Many, Mixed, Then
Facet/Core/History.cs Motion.cs Coord.cs Palette.cs Sizes.cs Words.cs                     modified
Facet/WordsUi.cs                modified   a host may answer Facet's own words (Task 13)
Facet/Canvas.cs                 new   Canvas<T>, CanvasOptions<T>: selection, move, resize, steps
Facet/Canvas.View.cs            new   zoom, pan, wheel, right and middle buttons, keys, Escape
Facet/Canvas.Chrome.cs          new   outlines, handles, guides, marquee, grid, badge: one element
Facet/Menus.cs                  new   MenuItem, MenuBar, Menus.HandleKeys, the menu card builder
Facet/Controls.Toolbar.cs       new   Toolbar, Chips, Ui.IconButton
Facet/Controls.Lists.cs         new   Reorder<T>, Repeat<T>
Facet/Controls.CardGrid.cs      new   CardGrid<T>
Facet/Controls.Regions.cs       new   Live, When, Hook (made public), StatusLine
Facet/SettingsWindow.cs         new
Facet/Popup.cs Input.cs Cursors.cs Paint.cs Options.cs Control.cs Controls.Values.cs Controls.Structure.cs
      Controls.Layout.cs Ui.cs Window.cs Nav.cs Nav.Compact.cs Tabs.cs Host.cs Theme.cs WarmUp.cs
      Refresher.cs Facet.csproj                                                            modified
Facet.Mod/GalleryEditor.cs      new   the Editor window: a demo canvas of plain boxes, menus, strip, cards
Facet.Mod/AutoTest.Editor.cs    new   sections for Tasks 2, 5, 7–10
Facet.Mod/AutoTest.Canvas.cs    new   sections for Tasks 4 and 6
Facet.Mod/AutoTest.Api.cs       new   sections for Tasks 11–14
tools/rig-guard.sh              new
tools/ingame.sh test.sh tests/FacetTest.cs Facet.Mod/AutoTest.cs README.md CLAUDE.md          modified
```

**API index for plans 13–15:**

| Area | API | Task |
|---|---|---|
| Undo | `History.Step`, `History.BoundTo`, `History.Snapshot<T>`, `History.Invalidate`; `ControlOptions.Undoable`, `ControlOptions.UndoDocument`; an undo raises `Committed` | 2 |
| Canvas | `Controls.Canvas<T>`, `Canvas<T>` (incl. `SelectionVersion`, `DeleteSelection`, `StepZ`), `CanvasOptions<T>` (incl. `Menu`, `Delete`, `ZOrder`); `Cursors.Kind.Move/ResizeVertical/ResizeCornerNESW`; `Role.Guide` | 4, 6 |
| Menus | `MenuItem`, `Controls.MenuBar`/`MenuBar`, `Popup.Menu(anchor, IList<MenuItem>)`, `Popup.Context`, `Menus.HandleKeys(owner, …)`, `ControlOptions.ContextMenuItems` | 5 |
| Toolbar | `Controls.Toolbar`/`Toolbar`, `Controls.Chips<T>`, `Ui.IconButton`, `Paint.Tint` (public) | 5 |
| Inspector | `Bind.Many` (by key), `Bind<T>.Mixed`, `ColumnsOptions.RightFill`, `Ui.Scroll`, `Controls.Live` | 7 |
| Lists and feedback | `Controls.Reorder<T>`/`Reorder<T>`, `Popup.Confirm`, `Controls.Status`/`StatusLine`, `InfoOptions.Tone` | 8 |
| Switcher and rows | `Controls.CardGrid<T>`/`CardGrid<T>` (incl. `Rename`/`BeginRename`), `Controls.Repeat<T>`, `SliderOptions.Scrub`, `KeyOptions.Chord`/`Prompt`, `Controls.BeginCapture`, `Input.ReadChord`, `Input.ChordCancel` | 9 |
| Cross-mod input | `Input.HandleUndo`, `Input.BlocksGameKeys`, capture-aware `Input.HandleEscape` | 10 |
| Hooks and writes | `Ui.Pointer`, `Ui.Every`, `Ui.WhileAttached`, `Ui.Search`, `TextOptions.Live/Placeholder`, `Bind<T>.Then`, `Controls.AfterChange`, `Controls.Dropdown<T>` (`ItemFace`), `Controls.Choice<T>`, `Controls.Enum<TEnum>` | 11 |
| Regions and windows | `Controls.When`, `Controls.Hook`, `Controls.ToggleGroup(…, out toggle, …)`, `Controls.Section(…, Action<SectionOptions>)`, `HostOptions.LabelIds`, `SettingsWindow`, `Window.HasStoredGeometry`, `Nav.Inset` | 12 |
| Conveniences | `Theme.SetAccent`, `Host.RelabelSurfaces`/`DisposeSurfaces`, BCP-47 languages, a host translating Facet's own words (`Facet:` keys), `PreviewOptions.NoteText`, `TextOptions.MaxLength` | 13 |
| Clean-up | parent-first `Ui.Text/Muted/Caps/Btn/List`; events `Window.Raised`, `Nav.InsetChanged` (replays), `Nav.CompactChanged`, `History.AfterApply`; `Ui.OpenWindows` with an internal setter; `Ui`'s copies of `Input` removed; `Controls.Columns` returns `Columns` | 14 |

---

### Task 1: Rig guard, test hold and baseline

**Files:**
- Create: `tools/rig-guard.sh`.
- Modify: `tools/ingame.sh`, `test.sh`, `Facet/Core/Motion.cs`, `Facet/Facet.csproj` (`<InternalsVisibleTo Include="Facet.Mod" />`), `Facet.Mod/AutoTest.cs` (run every section under the hold), `tests/FacetTest.cs`, `CLAUDE.md` (the rig rules).

**Interfaces:**
- **`tools/rig-guard.sh wait`.**
  - If `ioreg -n Root -d1 | grep -q '"CGSSessionScreenIsLocked"=Yes'`, it prints `screen locked` and exits 4.
  - While `pgrep -x ADanceOfFireAndIce` finds a game, it polls every 30 s for up to `WAIT_GAME` seconds (default 1800). If the game is still there, it prints `NEEDS_CONTEXT: a game is running, pid=<pid>` and exits 3. Otherwise it waits 5 s after the exit and exits 0.
- **`tools/rig-guard.sh copies <built.dll>`.** Lists every `Facet.0.2.dll` under `$G/UMMMods`, `$G/Mods`, `$G/UserLibs` and `$G/UserData/Quartz/Runtime` whose md5 differs from the built one, followed by the refresh commands from Global Constraints. Exits 2 if any differ. It skips `$G/UMMMods/unused/*`: UMM never loads that folder and no refresh reaches it (today it holds a parked `LayoutProbe` with its own copy).
- **`tools/rig-guard.sh pre`.** Copies these into `$HOME/FacetRig-backup-<timestamp>/` with an `md5.txt`, then prints the directory:
  - `$G/UMMMods/PrismLib/settings.txt`, and `$G/Mods/PrismLib/settings.txt` if present;
  - every `*.txt`, `*.xml` and `*.json` at depth ≤ 2 under `$G/UMMMods` and `$G/UserData`, excluding `*Log*`, `*.log`, `autotest`, `selftest` and `*/Runtime/*`.
  - It also records in the directory whether `$G/UMMMods/LayoutProbe` exists.
- **`tools/rig-guard.sh post <dir>`.** Each file whose md5 changed is restored and printed as `restored: <path>`. Exception: the play-stat keep list is printed as `kept (play stats): <path>` and left alone.
  - The keep list is exactly `keycounts.txt`, `layout.json`, `KeyViewerLayout.json`, `PlayCount.json` and `CalibrationTimings.json`, written literally in the script.
  - If `pre` found no `$G/UMMMods/LayoutProbe`, `post` removes it again (Task 14 installs it for one run), so the player never finds it loaded.
- **`tools/ingame.sh`.**
  - The `osascript … quit` line is deleted.
  - The order is: `wait`, then `copies Facet/bin/Release/netstandard2.1/Facet.0.2.dll`, then `pre`, then launch. `post` runs in the EXIT trap.
  - If there is no log 45 s after launch, it prints `no log yet: check Steam's cloud dialog (choose LOCAL) and Screen Time (Ignore Limit)` and keeps waiting.
  - A stall (90 s with no growth) or the 300 s cap while the game process lives prints `NEEDS_CONTEXT: launch hung, pid=<pid>` and exits 3, leaving the game running.
  - After `AUTOTEST DONE` it waits up to 60 s for the game to exit by itself, else it prints `NEEDS_CONTEXT: game did not exit, pid=<pid>` and exits 3.
- **`internal static IDisposable Motion.Hold(float speed, bool smooth)`.**
  - Shared key `"Facet.MotionHold"`, a `float[3]` holding {held, speed, smooth}.
  - While held, the getters of `Motion.Speed` and `Motion.Smooth` (and so `Anim.Speed`) return the held values.
  - The setters still write the shared store, so the bridges' per-frame writes are harmless.
  - Nested holds restore the previous hold on dispose.
- **`test.sh` gains a guard:**

```bash
if grep -nE '^\s*public [^=]*\b([A-Z]\w*Event|EventBase|IVisualElementScheduledItem|ITextEdition)\b' Facet/*.cs | grep -v 'Events.cs\|Glide.cs'; then
    echo "a public member names a UI Toolkit event type: Quartz's stubs cannot compile it"; exit 1; fi
```

- [ ] **Step 1: Offline baseline.** Run `./test.sh`. Expected: `ALL PASS`. Note the check count.
- [ ] **Step 2: Write the failing hold test.**

```csharp
Motion.Speed = 2f;
using (Motion.Hold(1f, false)) {
    Motion.Speed = 3f;   // a bridge's per-frame write
    Check(Motion.Speed == 1f && !Motion.Smooth, "a held speed ignores other writers");
    using (Motion.Hold(0.25f, true)) Check(Motion.Speed == 0.25f && Motion.Smooth, "the newest hold wins");
    Check(Motion.Speed == 1f, "disposing a nested hold restores the outer one");
}
Check(Motion.Speed == 3f, "with no hold the store's last write shows");
Motion.Speed = 1f;
```

- [ ] **Step 3: Run `./test.sh`.** Expected: FAIL, `Hold` not defined. Implement `Motion.Hold`. Expected: `ALL PASS`. Commit `test: hold the shared animation speed for the autotest`.
- [ ] **Step 4: Run the autotest under the hold.**
  - `AutoTest.Start()` wraps the whole run in `Motion.Hold(1f, false)`.
  - `AutoTest.Run(name, section)` takes a nested hold of the speed and smooth value it sets today, instead of writing `Anim.Speed` and `Anim.SmoothScroll`.
  - Add the `InternalsVisibleTo`.
  - Commit `test: run the Gallery autotest under a motion hold`.
- [ ] **Step 5: Write `tools/rig-guard.sh` and rewire `tools/ingame.sh`** as above.
  - Dry-check with no game running. `tools/rig-guard.sh wait` exits 0.
  - `pre` prints a directory, and `post` on it prints nothing.
  - `copies` against a fresh `./build.sh` lists every copy the refresh has not yet replaced, and never the one under `unused/`.
  - Commit `chore: guard in-game runs with md5 restore and a stale-copy check`.
- [ ] **Step 6: Add the delegate-only guard** to `test.sh`. Run `./test.sh`. Expected: passes. Commit `test: forbid UI Toolkit event types in Facet's public members`.
- [ ] **Step 7: In-game baseline.** Do the in-game run.
  - Expected: `fail=0`. The 18 hover and animation checks that used to fail beside Prism mods now pass.
  - Note the pass count.
  - Any other FAIL: stop and report before Task 2.
- [ ] **Step 8: Document** the rig rules and the hold in `CLAUDE.md` ("Testing"). Commit `docs: the guarded in-game run and the motion hold`.

### Task 2: History steps, snapshots and stale steps

**Files:**
- Modify: `Facet/Core/History.cs`, `Facet/Options.cs`, `Facet/Controls.Values.cs` (`Tracked`), `Facet/Control.cs`, `tests/FacetTest.cs`, `Facet.Mod/AutoTest.cs` (start the new sections after `SectionScaleClamp`), `README.md`.
- Create: `Facet.Mod/AutoTest.Editor.cs`, `Facet.Mod/GalleryEditor.cs` (the Editor window, a `Nav` with one page per part; this task adds the "Undo" page).

**Interfaces:**
- Produces:

```csharp
public static IDisposable History.Step(string label, string key = null, Func<bool> valid = null, Func<string, string> translate = null);
public static Func<bool> History.BoundTo(Func<object> document);   // reads document() now; the result is true while it returns that same reference
public static void History.Snapshot<T>(string label, string key, Func<T> capture, Action<T> restore, Action change,
                                       Func<bool> valid = null, Func<string, string> translate = null);
public static void History.Invalidate();                    // raises Changed: a consumer calls it after replacing a document
public bool ControlOptions.Undoable { get; set; } = true;   // false: the row records nothing (its host records itself)
public Func<object> ControlOptions.UndoDocument { get; set; }   // read when a step is recorded; the step is live while it returns that reference
```

- **Steps.**
  - Everything recorded inside a `Step` scope (`Record`, row writes, `Bind.Many`, `Snapshot`) becomes one entry, labelled and keyed by the scope.
  - Undo runs the parts last-first; redo runs them first-last.
  - A nested scope joins the outer one, and its `valid` is ANDed in.
  - An empty scope records nothing.
  - Scopes coalesce by key like `Record`: within `CoalesceSeconds` the first undo and the last redo are kept.
  - **A null key never coalesces**, for `Record` and `Step` alike, so two keyless scopes 0.1 s apart stay two steps.
  - A record never coalesces into a stale top entry.
  - Each part runs on its own, so a throwing part is logged and the others still run.
- **Validity.**
  - `BoundTo` reads `document()` through `Safe` when it is called, which is when the step is recorded. A throw there is logged, and the step is stale.
  - `Undo`/`Redo` skip each entry whose `valid` returns false or throws (logged once per entry) and apply the nearest live one below them. They return false when none is live.
  - Skipped entries stay where they are, so a step whose document comes back (an undone import restores the old object) is live again.
  - `CanUndo`, `CanRedo`, `NextUndo`, `NextRedo`, `NextUndoText` and `NextRedoText` skip stale entries too.
- **Snapshot.**
  1. Capture the before value.
  2. Run `change` with recording suppressed.
  3. Capture the after value.
  4. Equal captures (`EqualityComparer<T>.Default`) record nothing. Otherwise record undo = `restore(before)` and redo = `restore(after)`; `restore` runs with `Applying` true.
  
  Same-key coalescing keeps the first before and the last after.
- **No overload of `Record` is added.** Validity comes from an enclosing `Step`.
- **Rows.**
  - `Tracked` records nothing when `Undoable` is false.
  - When `UndoDocument` is set, it records inside `Step(label, key, History.BoundTo(o.UndoDocument))`, opened at each recorded write.
  - Its undo and redo closures call the row's `Control<T>.Set(value, notify: false)`, then raise `Committed` once with the restored value (`Control<T>.Commit()`). `History.Applying` is true inside that handler, and `Changed` is not raised.

- [ ] **Step 1: Write the failing offline tests** (`History.Clock` driven by a local `t`; Review Focus 1 is the "stale" block).

```csharp
History.Clear(); double t = 0; History.Clock = () => t;
int a = 0, b = 0;
using (History.Step("Pair", "pair")) { a = 1; History.Record("A", "a", () => a = 0, () => a = 1);
                                       b = 1; History.Record("B", "b", () => b = 0, () => b = 1); }
Check(History.NextUndo == "Pair", "a scope records one step under its own label");
History.Undo(); Check(a == 0 && b == 0 && !History.CanUndo, "one undo puts both back");
History.Redo(); Check(a == 1 && b == 1, "one redo does both again");
var log = new List<string>(); History.Clear();
using (History.Step("Ord")) { History.Record("1", "k1", () => log.Add("u1"), () => log.Add("r1"));
                              History.Record("2", "k2", () => log.Add("u2"), () => log.Add("r2")); }
History.Undo(); History.Redo(); Check(string.Join(",", log) == "u2,u1,r1,r2", "undo last-first, redo first-last");
History.Clear(); using (History.Step("Empty")) { } Check(!History.CanUndo, "an empty scope records nothing");
bool okA = true, okB = true; History.Clear();
using (History.Step("Outer", null, () => okA)) using (History.Step("Inner", null, () => okB)) History.Record("x", "x", () => { }, () => { });
Check(History.NextUndo == "Outer", "a nested scope joins the outer step");
okB = false; Check(!History.CanUndo, "the joined step is stale when either check fails");
// stale: a live step under a step bound to a replaced document
History.Clear(); int doc = 1, v = 0, w = 7;
History.Record("W", "w", () => w = 0, () => w = 7); t += 2;
int bound = doc; using (History.Step("Old", "old", () => doc == bound)) { v = 5; History.Record("V", "v", () => v = 0, () => v = 5); }
doc = 2;
Check(History.NextUndo == "W", "the header never names a stale step");
Check(History.Undo() && w == 0 && v == 5, "undo skips the stale step and undoes the next live one");
Check(!History.CanUndo && !History.Undo(), "nothing live is left");
History.Clear(); using (History.Step("Throws", null, () => { throw new Exception("x"); })) History.Record("y", "y", () => { }, () => { });
Check(!History.CanUndo, "a throwing validity check counts as stale");
// bound at record time, by reference: a document that comes back brings its steps back
History.Clear(); object docA = new object(), docB = new object(), cur = docA; int ea = 0, eb = 0;
using (History.Step("EA", "ea", History.BoundTo(() => cur))) { ea = 1; History.Record("a", "a", () => ea = 0, () => ea = 1); }
cur = docB; t += 2;
using (History.Step("EB", "eb", History.BoundTo(() => cur))) { eb = 1; History.Record("b", "b", () => eb = 0, () => eb = 1); }
Check(History.Undo() && eb == 0 && ea == 1 && !History.CanUndo, "only the step on the current document is live");
cur = docA; Check(History.NextUndo == "EA" && History.Undo() && ea == 0, "a step whose document comes back is live again");
// keyless steps never coalesce
History.Clear(); t = 20; int k = 0;
using (History.Step("D1")) { k = 1; History.Record("x", "x1", () => k = 0, () => k = 1); }
t += 0.1; using (History.Step("D2")) { k = 2; History.Record("x", "x2", () => k = 1, () => k = 2); }
History.Undo(); Check(k == 1 && History.CanUndo, "two keyless scopes 0.1 s apart are two steps");
// snapshot
History.Clear(); var s = new List<int> { 1, 2 }; Func<string> cap = () => string.Join(",", s);
Action<string> put = x => { s.Clear(); foreach (var p in x.Split(',')) s.Add(int.Parse(p)); };
History.Snapshot("Add", "doc", cap, put, () => { s.Add(3); History.Record("inner", "inner", () => { }, () => { }); });
Check(cap() == "1,2,3" && History.NextUndo == "Add", "a snapshot runs the change and records one step");
History.Undo(); Check(cap() == "1,2" && !History.CanUndo, "undo restores the before capture; the inner record was suppressed");
History.Redo(); Check(cap() == "1,2,3", "redo restores the after capture");
History.Clear(); History.Snapshot("None", "doc", cap, put, () => { }); Check(!History.CanUndo, "equal captures record nothing");
History.Clear(); t = 10; History.Snapshot("N", "n", cap, put, () => s.Add(4)); t += 0.3; History.Snapshot("N", "n", cap, put, () => s.Add(5));
History.Undo(); Check(cap() == "1,2,3" && !History.CanUndo, "coalesced snapshots keep the first before");
```

- [ ] **Step 2: Run `./test.sh`.** Expected: FAIL (`Step` not defined).
- [ ] **Step 3: Implement** `Step`, `BoundTo`, `Snapshot`, `Invalidate`, the null-key rule, the validity skip and the per-part guard in `Core/History.cs`. Run `./test.sh`. Expected: `ALL PASS`. Commit `feat: group history records into steps, snapshots and stale steps`.
- [ ] **Step 4: Write `SectionHistorySteps`** in `AutoTest.Editor.cs` against the Editor window's "Undo" page.
  - The page has a Toggle and a Slider over plain fields, and a third row with `Undoable = false`.
  - Moving the slider from 0.2 to 0.7 and calling `History.Undo()` restores 0.2. The slider's `Committed` fired once with 0.2, `History.Applying` was true inside it, and `Changed` did not fire.
  - Clicking the `Undoable = false` row leaves `History.CanUndo` as it was.
  - A row with `UndoDocument = () => doc`, where `doc` is a plain object:
    - after a change, `doc = new object()` and `History.Invalidate()`: `History.Undo()` does not change the row, and the window header's undo button is disabled;
    - a second change on the new `doc` is undone by `History.Undo()`.
- [ ] **Step 5: In-game run.** Expected: FAIL on the new checks. Implement the row side (`Options.cs`, `Tracked`, `Control.cs`). Run again. Expected: `fail=0`.
- [ ] **Step 6: README.** In "History", document `Step`, `BoundTo`, `Snapshot`, `Invalidate`, validity, `Undoable`, `UndoDocument` and "an undo raises `Committed`". Commit `feat: let rows skip history, bind steps to a document, commit on undo`.

### Task 3: Canvas geometry in Core

**Files:**
- Create: `Facet/Core/CanvasMath.cs`.
- Modify: `tests/FacetTest.cs`.

In game: none (pure Core).

**Interfaces:**
- Produces (internal, BCL only, floats in canvas units with y down):

```csharp
internal struct Box { public float X, Y, W, H; public Box(float x, float y, float w, float h);
                      public float Right { get; } public float Bottom { get; } public float CX { get; } public float CY { get; } }
internal struct MoveSnap { public Box[] Targets; public int Count; public float CentreX, CentreY, Distance; public int Step; public bool On; }
internal struct SizeSnap { public float[] Widths, Heights; public int Count; public float Distance, Min; public int Step; public bool On, KeepAspect; }
internal static class CanvasMath {
    internal static int GridStep(float grid, float zoom);          // max(1, round-half-away-from-zero(grid / zoom)); grid <= 0 gives 1
    internal static float GridPitch(float grid, float zoom);       // the drawn grid: grid doubled until grid * zoom >= 5
    internal static int LatchAxis(float rawDx, float rawDy);       // 1 = keep x (|dx| >= |dy|), 2 = keep y; absolute values
    internal static void Move(Box primary, float rawDx, float rawDy, ref MoveSnap s, out float dx, out float dy, out float guideX, out float guideY);
    internal static Box Resize(Box start, int handle, float dx, float dy, ref SizeSnap s);
    internal static bool Hits(Box band, Box item);                  // strict overlap
    internal static bool StepZ(int[] order, bool[] selected, bool forward);
    internal static float ClampZoom(float z);                       // 0.3 .. 4
    internal static void ZoomAt(float zoom, float panX, float panY, float newZoom, float px, float py, out float outPanX, out float outPanY);
    internal static void Fit(Box content, float stageW, float stageH, float padding, out float zoom, out float panX, out float panY);
    internal static float Clamp(float v, float limit);
}
```

- **Move.**
  - With `s.On` false (snap off, or Alt held) the result is `dx = round(rawDx)`, `dy = round(rawDy)`, with guides `NaN`.
  - Otherwise each axis compares the moved primary's three lines (left, centre, right; or top, centre, bottom) with the target lines: the canvas centre first, then each target's three lines.
  - The nearest line within `Distance` wins, ties going to the earliest. It shifts the delta and becomes that axis's guide.
  - An axis with no match rounds the primary's new left or top to a multiple of `Step`.
  - It allocates nothing.
- **Resize.**
  - Handles are numbered in reading order: 0 TL, 1 T, 2 TR, 3 L, 4 R, 5 BL, 6 B, 7 BR. The opposite edges stay fixed.
  - With `On`, width and height round to `Step`, then snap to any of `Widths`/`Heights` within `Distance`.
  - `KeepAspect` on a corner lets the larger relative change drive and derives the other dimension from the start aspect. On an edge, the other dimension follows, centred on the start's centre line.
  - `Min` applies last, keeping the aspect when `KeepAspect` is set.
- **StepZ.** `order` holds item indices in draw order (last is topmost), and `selected[i]` says whether item `i` is selected. Forward walks from the top: each selected item swaps with the unselected neighbour above it. Backward mirrors this. Returns whether anything moved.
- **ZoomAt** keeps the canvas point under stage point (px, py) fixed: `c = (p - pan) / zoom`, `newPan = p - c * ClampZoom(newZoom)`.
- **Fit.** `zoom = ClampZoom(min((W - 2·pad) / content.W, (H - 2·pad) / content.H))`, centred. A content box with zero width or height gives zoom 1 and centres the box's position. Never NaN.

- [ ] **Step 1: Write the failing offline tests.**

```csharp
Check(CanvasMath.GridStep(5, 1) == 5 && CanvasMath.GridStep(5, 2) == 3 && CanvasMath.GridStep(5, 0.5f) == 10
   && CanvasMath.GridStep(5, 4) == 1 && CanvasMath.GridStep(5, 0.3f) == 17 && CanvasMath.GridStep(0, 1) == 1, "grid step by zoom");
Check(CanvasMath.GridPitch(5, 1) == 5 && CanvasMath.GridPitch(5, 0.5f) == 10 && CanvasMath.GridPitch(5, 0.3f) == 20, "drawn grid pitch");
Check(CanvasMath.LatchAxis(-10, 3) == 1 && CanvasMath.LatchAxis(2, -9) == 2, "the axis lock compares magnitudes");
var tg = new Box[108]; tg[0] = new Box(200, 50, 60, 60);
var ms = new MoveSnap { Targets = tg, Count = 1, CentreX = 450, CentreY = 195, Distance = 8, Step = 5, On = true };
CanvasMath.Move(new Box(100, 300, 60, 60), 94, 0, ref ms, out var dx, out var dy, out var gx, out var gy);
Check(dx == 100 && gx == 200 && float.IsNaN(gy), "left snaps to a target's left within 8, with a guide");
CanvasMath.Move(new Box(100, 300, 60, 60), 316, 0, ref ms, out dx, out _, out gx, out _);
Check(dx == 320 && gx == 450, "the centre line snaps to the canvas centre");
CanvasMath.Move(new Box(100, 300, 60, 60), 13, 0, ref ms, out dx, out _, out gx, out _);
Check(dx == 15 && float.IsNaN(gx), "no line in range: the left rounds to the grid step");
ms.On = false; CanvasMath.Move(new Box(100, 300, 60, 60), 94.4f, 0, ref ms, out dx, out _, out gx, out _);
Check(dx == 94 && float.IsNaN(gx), "snap off or Alt: one-unit steps, no guide");
var ss = new SizeSnap { Widths = new float[] { 83 }, Heights = new float[] { 0 }, Count = 1, Distance = 4, Min = 10, Step = 5, On = true };
var r = CanvasMath.Resize(new Box(0, 0, 60, 40), 7, 22, 3, ref ss);
Check(r.X == 0 && r.Y == 0 && r.W == 83 && r.H == 45, "bottom-right: size rounds to 5, then snaps to a sibling width within 4");
ss.KeepAspect = true; ss.Count = 0; r = CanvasMath.Resize(new Box(0, 0, 60, 40), 7, 30, 2, ref ss);
Check(r.W == 90 && r.H == 60, "Shift keeps the aspect, the larger change driving");
ss.KeepAspect = false; r = CanvasMath.Resize(new Box(0, 0, 60, 40), 0, 80, 80, ref ss);
Check(r.W == 10 && r.H == 10 && r.Right == 60 && r.Bottom == 40, "top-left past the far edge stops at the minimum, far edges fixed");
Check(!CanvasMath.Hits(new Box(0, 0, 10, 10), new Box(10, 0, 5, 5)) && CanvasMath.Hits(new Box(0, 0, 10, 10), new Box(9, 9, 5, 5)), "marquee overlap is strict");
var ord = new[] { 0, 1, 2, 3 }; Check(CanvasMath.StepZ(ord, new[] { false, true, false, false }, true) && string.Join("", ord) == "0213", "forward one step");
ord = new[] { 0, 1, 2, 3 }; Check(!CanvasMath.StepZ(ord, new[] { false, false, true, true }, true), "blocked by a selected top: no change");
ord = new[] { 0, 1, 2, 3 }; CanvasMath.StepZ(ord, new[] { true, false, true, false }, true); Check(string.Join("", ord) == "1032", "each selected one steps past its neighbour");
Check(CanvasMath.ClampZoom(0.1f) == 0.3f && CanvasMath.ClampZoom(9) == 4, "zoom clamps 0.3..4");
CanvasMath.ZoomAt(1, 0, 0, 2, 100, 50, out var px, out var py); Check(px == -100 && py == -50, "zooming keeps the point under the pointer");
CanvasMath.Fit(new Box(0, 0, 900, 390), 1000, 500, 40, out var z, out px, out py);
Check(Math.Abs(z - 920f / 900f) < 1e-4 && Math.Abs(px - 40) < 0.01 && Math.Abs(py - (500 - 390 * z) / 2) < 0.01, "fit frames with 40 px padding");
CanvasMath.Fit(new Box(0, 0, 0, 0), 1000, 500, 40, out z, out px, out py); Check(z == 1 && !float.IsNaN(px + py), "fitting nothing is finite");
Check(CanvasMath.Clamp(9000, 8000) == 8000 && CanvasMath.Clamp(-9000, 8000) == -8000, "positions clamp at the limit");
```

  Add `CanvasMath.Move` with 108 targets to the 100 000-round allocation check. Expected: 0 bytes.
- [ ] **Step 2: Run `./test.sh`.** Expected: FAIL.
- [ ] **Step 3: Implement `CanvasMath`.** Run `./test.sh`. Expected: `ALL PASS`.
- [ ] **Step 4: Commit** `feat: add canvas geometry for snapping, resize, z-order, zoom and fit`.

### Task 4: `Canvas<T>`: selection, move, resize and one step per gesture

**Files:**
- Create: `Facet/Canvas.cs`, `Facet/Canvas.Chrome.cs`, `Facet.Mod/AutoTest.Canvas.cs`.
- Modify:
  - `Facet/Cursors.cs` (append the kinds and draw them);
  - `Facet/Core/Palette.cs` (append `Role.Guide`, a magenta that reads on dark and light, about (1, 0.35, 0.6), and give it that colour in `FromAccent`), `Facet/Theme.cs` (the same colour in `Theme.Dark`'s explicit list), `tests/FacetTest.cs`;
  - `Facet/Input.cs` (`internal static Action Gesture`: the cancel of the drag in progress, null when none);
  - `Facet/Core/Sizes.cs` (`CanvasHandle = 10`, `CanvasEdgeLong = 18`, `CanvasEdgeShort = 8`, `CanvasHit = 18`, `CanvasOutline = 3`);
  - `Facet/Core/Words.cs` ("Move" 이동, "Resize" 크기 조절);
  - `Facet/Controls.Layout.cs` (`PreviewOptions.MinHeight`, `MaxHeight`);
  - `Facet.Mod/GalleryEditor.cs` (the "Canvas" page);
  - `README.md`, `CLAUDE.md`.

**Interfaces:**
- Consumes `History.Step` (Task 2) and `CanvasMath` (Task 3).
- Produces:

```csharp
public sealed class CanvasOptions<T> : ControlOptions where T : class {
    public Func<IReadOnlyList<T>> Items { get; set; }             // draw order, last = topmost
    public Func<T, string> Key { get; set; }                      // identity across Items() rebuilds; null = by reference
    public Func<T, Rect> GetRect { get; set; }                    // canvas units, y down
    public Action<T, Rect> SetRect { get; set; }
    public Vector2 Size { get; set; } = new Vector2(800, 450);    // the logical canvas; its centre lines are snap targets
    public Func<T, bool> Selectable { get; set; }                 // null = true; likewise Movable, Resizable
    public Func<T, bool> Movable { get; set; }
    public Func<T, bool> Resizable { get; set; }
    public Func<IReadOnlyList<Rect>> Ghosts { get; set; }         // snap targets only: never hit, selected or moved
    public float Grid { get; set; } = 5f;  public float SnapDistance { get; set; } = 8f;  public float SizeSnap { get; set; } = 4f;
    public float MinSize { get; set; } = 10f;  public float Limit { get; set; } = 8000f;
    public bool Snap { get; set; } = true;  public bool ShowGrid { get; set; } = true;  public bool ShowGuides { get; set; } = true;
    public Action<PreviewOptions> Pane { get; set; }              // the pane: Note, Link, Show, Hide, MinHeight; Aspect defaults to Size.x / Size.y
}
public sealed class Canvas<T> where T : class {
    public VisualElement Root { get; }  public VisualElement Stage { get; }  public VisualElement Content { get; }
    public IReadOnlyList<T> Selection { get; }  public T Primary { get; }
    public int SelectionVersion { get; }                          // +1 on every SelectionChanged
    public void Select(IEnumerable<T> items, bool additive = false);  public void SelectAll();  public void Clear();
    public bool Snap { get; set; }  public bool ShowGrid { get; set; }  public bool ShowGuides { get; set; }
    public void Refresh();                                        // re-read Items and rects, prune the selection, redraw the chrome
    public event Action SelectionChanged;  public event Action Changed;  public event Action Committed;
    // for the autotest (InternalsVisibleTo): what the chrome last drew
    internal IReadOnlyList<Rect> HandleRects { get; }  internal Vector2 Guides { get; }   // NaN = no guide on that axis
    internal Rect? Marquee { get; }  internal string BadgeText { get; }
}
public static Canvas<T> Controls.Canvas<T>(VisualElement parent, string label, Action<CanvasOptions<T>> configure) where T : class;
// Cursors.Kind gains Move, ResizeVertical, ResizeCornerNESW (appended).  PreviewOptions gains float MinHeight = 0, MaxHeight = 0 (0 = none).
```

`CanvasOptions<T>` inherits `ControlOptions.UndoDocument`: every canvas step is bound through `History.BoundTo(o.UndoDocument)` when it is set.

- **Pane and layers.**
  - The pane is a `Controls.Preview` with `Aspect = Size.x / Size.y` and `MinHeight = 200`, then `Pane` is applied.
  - `Content` is the consumer's layer: `transformOrigin` at the top-left, scaled by the zoom and translated by the pan (both are Task 6's; zoom 1 and pan 0 here).
  - The chrome is one child of `Stage` above `Content`, with `pickingMode = Ignore`, drawn through `generateVisualContent`:
    - outlines `CanvasOutline` outside each selected rect, in `Role.Accent`;
    - eight handles when exactly one item is selected and resizable: corners `CanvasHandle` square, edges `CanvasEdgeLong`×`CanvasEdgeShort`, filled `Role.Panel` with an Accent border, and a `CanvasHit` hit box;
    - guides in `Role.Guide`, 1 px, across the stage;
    - the marquee with an Accent border over Accent at 15% alpha;
    - the grid in `Role.Line` at `GridPitch`;
    - the zoom badge, a bottom-left pill reading `round(zoom × 100) + "%"`.
- **Pointer (left button).**
  - Press on an unselected selectable item: it is selected at once (replacing the selection, or toggled in with Ctrl/Cmd/Shift), so an immediate drag moves it.
  - Press on a selected item, released without a drag: with no modifier the selection collapses to it; with a modifier it toggles out.
  - Press on empty stage: a drag of 5 stage px or more draws a marquee that selects every item it `Hits`. With a modifier held at press it adds to the selection held at press. A release without a drag clears the selection unless a modifier is held.
  - The stage captures the pointer from press to release.
  - **Losing the gesture.** `PointerCaptureOutEvent`, or the canvas's surface hiding, ends a gesture exactly as a release does: one step and one `Committed`.
  - While a gesture runs, `Input.Gesture` holds its cancel (puts the start rects back, records nothing), and it is cleared when the gesture ends.
- **Move** starts after 3 stage px of travel.
  - It moves every movable selected item by the primary's snapped delta (`CanvasMath.Move`).
  - The targets are every unselected item's rect plus `Ghosts()`, gathered once at gesture start into a reused array.
  - Snapping is on unless `Snap` is off or Alt is held (from the pointer event's modifiers). Shift latches an axis on the first move.
  - Positions clamp to ±`Limit`.
  - `SetRect` runs for each item on every move, followed by `Changed` once per move.
- **Resize** drags a handle through `CanvasMath.Resize` against the other items' sizes. Shift keeps the aspect, and Alt skips the size snap. It has the same `Changed` cadence.
- **One step per gesture.**
  - Release records one step, `History.Step("Move" | "Resize", "canvas/" + (Id ?? label) + "#" + n, bound, s => Words.Own(s, host))`, where `n` counts gestures so two gestures never coalesce and `bound` is `History.BoundTo(o.UndoDocument)` when it is set.
  - Each part holds an item's key and its before and after rect. Undo and redo re-find the item by `Key` in `Items()` (by reference when `Key` is null), skip a vanished one, call `SetRect`, then raise `Changed` once and `Committed` once, then redraw the chrome.
  - `Committed` also fires at the release of a gesture that changed something.
  - A gesture with no net change records nothing and does not commit.
- **Items changing (Review Focus 5).**
  - `Refresh()` keeps the selection by key, maps it to the new objects, and prunes vanished keys. `SelectionChanged` fires once if the selection changed.
  - A gesture in progress drops vanished items and finishes as one step over the survivors.
  - Every consumer delegate runs through `Safe`; a throwing `GetRect` skips that item.
- **Cursors** (through the host's cursor hook): `ResizeCorner` on TL and BR, `ResizeCornerNESW` on TR and BL, `ResizeHorizontal` on L and R, `ResizeVertical` on T and B, and `Move` over a movable item. They are cleared on leave and on detach.

- [ ] **Step 1: Build the Gallery "Canvas" page.**
  - A `Canvas<GalleryBox>` of 12 plain boxes named "Box 1"…"Box 12", each drawn as an absolutely placed `VisualElement` in `Content`. The page's `Changed` handler re-positions every box from its rect. (`GalleryBox`, not `Box`: Core's internal `Box` struct is visible to Facet.Mod.)
  - `Size` is (900, 390), with two ghost rects.
  - A "Replace" button rebuilds the list as new objects with the same keys.
  - The page takes `UndoDocument = () => doc`, `doc` a plain object the test can replace, and a `Limit` the test can set before a rebuild.
- [ ] **Step 2: Write `SectionCanvasEdit`** (stage points come from item rects).
  - **Selection.**
    - Clicking box 3 gives `[3]` and one `SelectionChanged`.
    - Ctrl-clicking box 5 gives `[3, 5]`; Shift-clicking 3 gives `[5]`.
    - Clicking empty stage gives `[]`.
  - **Marquee.**
    - A 4 px drag on empty stage leaves the selection alone.
    - A drag over boxes 1 and 2 gives `[1, 2]`.
    - The same with Ctrl held adds to `[5]`.
    - A ghost under the band is never selected.
  - **Move.**
    - Dragging unselected box 7 by (30, 0) moves only box 7, with one step "Move".
    - Box A's left ends within 8 of box B's left: it lands exactly on it, and `Guides.x` equals B's left while dragging.
    - With Alt held it does not snap. With Shift and a drag of (−30, +4), the y is unchanged.
    - With `Snap = false` it moves in 1-unit steps.
    - The page rebuilt with `Limit = 50`: box 1 dragged +100 ends at x 50.
  - **Resize.**
    - With one selection `HandleRects.Count` is 8. Dragging bottom-right by (37, 23) gives a size that is a multiple of 5; with Shift the aspect is kept; it snaps to another box's width within 4; it stops at 10.
    - With two selected `HandleRects.Count` is 0.
  - **Steps and events.**
    - A 40-move drag of 3 boxes is undone by one `History.Undo()`, which restores all 3. `Redo` re-applies.
    - `Changed` fired at least 40 times and `Committed` once. A drag back to the start records nothing.
    - After the undo, each drawn box's `style.left` equals its restored rect's x (undo raised `Changed`).
    - A drag ended by `ReleasePointer` (no release event) records one step and one `Committed`, and `Input.Gesture` is null after it.
  - **Review Focus 5.**
    - After "Replace", the same keys are selected, now as the new objects, and an undo moves the new objects.
    - Removing box 2 prunes it with one `SelectionChanged`, and `SelectionVersion` grew by 1.
    - Removing a box mid-drag still records one step over the rest. No `[Facet]` error line is logged.
    - After a move, `doc = new object()` and `History.Invalidate()`: undo leaves the boxes alone. A move on the new `doc` is undone.
  - **Cursors and chrome.**
    - The host cursor hook records `ResizeCornerNESW` over the top-right handle, `Move` over a box, and `Default` after leaving.
    - The stage's child count is the same with 1 and with 12 selected.
    - A marquee drag sets `Marquee` while it runs and null after; `BadgeText` reads "100%".
    - `Theme.Dark`'s `Role.Guide` colour has alpha > 0.
- [ ] **Step 3: Add the offline colour check** to `tests/FacetTest.cs`: every `Role` has alpha > 0 in `Palette.FromAccent(0.9f, 0.2f, 0.2f, 1f)` ("every role has a colour in FromAccent"). Run `./test.sh`. Expected: FAIL (no `Role.Guide`). In-game run. Expected: FAIL.
- [ ] **Step 4: Implement.** `./test.sh`: `ALL PASS`. In-game run. Expected: `fail=0`.
- [ ] **Step 5: Document.**
  - README gets "Canvas": what Facet draws versus what the consumer draws, the units, the events, that the consumer redraws on `Changed` and saves on `Committed`, and that an undo raises both.
  - CLAUDE.md gets: the chrome is one painted element (never one element per item); gestures read `Sizes` captured at build; history parts re-find items by key; a lost pointer capture ends a gesture like a release.
- [ ] **Step 6: Commit**, one per part:
  - `feat: add a guide colour role and the canvas cursors`;
  - `feat: add a selectable canvas with snapping moves and resize handles`.

### Task 5: Menus, the menu bar, the context menu and the toolbar

**Files:**
- Create: `Facet/Core/Shortcut.cs`, `Facet/Menus.cs`, `Facet/Controls.Toolbar.cs`.
- Modify:
  - `Facet/Popup.cs` (`Menu` overload, `Context`);
  - `Facet/Options.cs` (`ContextMenuItems`);
  - `Facet/Control.cs` (open it at the pointer);
  - `Facet/Paint.cs` (`Tint` public);
  - `Facet/Window.cs` (its private undo and redo glyphs move into `Toolbar.UndoRedo`, which the header reuses);
  - `tests/FacetTest.cs`, `Facet.Mod/GalleryEditor.cs` (a menu bar over the Canvas page), `Facet.Mod/AutoTest.Editor.cs`, `README.md`.

**Interfaces:**
- Produces:

```csharp
public sealed class MenuItem {
    public string Text { get; set; }  public Func<string> TextOf { get; set; }   // TextOf wins and is shown as returned
    public string Shortcut { get; set; }                                         // "Ctrl+Shift+C", "Delete", "[", "Ctrl+0"; Cmd = Ctrl; parsed once, when set
    public Func<bool> Enabled { get; set; }  public Func<bool> Checked { get; set; }
    public Action Run { get; set; }  public IList<MenuItem> Items { get; set; }   // Items = a submenu
    public bool Danger { get; set; }  public string Id { get; set; }  public bool IsSeparator { get; set; }
    public static MenuItem Separator { get; }                                    // a new separator each read
}
public sealed class MenuBar { public VisualElement Root { get; } public VisualElement Left { get; } public Toolbar Tools { get; }
                              public bool IsOpen { get; } public void Open(int menu); public void Close(); }
public static MenuBar Controls.MenuBar(VisualElement parent, IList<MenuItem> menus);       // each top item: Text + Items
public static Popup Popup.Menu(VisualElement anchor, IList<MenuItem> items);
public static Popup Popup.Context(VisualElement owner, Vector2 local, IList<MenuItem> items);
public static class Menus { public static bool HandleKeys(VisualElement owner, IList<MenuItem> items, Func<KeyCode, bool> down, bool ctrlOrCmd, bool shift, bool alt); }
public Func<IList<MenuItem>> ControlOptions.ContextMenuItems { get; set; }   // read at right-click, opened at the pointer; wins over ContextMenu
public sealed class Toolbar {
    public VisualElement Root { get; }
    public TextField Search(Action<string> changed, string placeholder = null);
    public Control<T> Chips<T>(Bind<T> bind, IList<T> values, Func<T, string> text);
    public Button Icon(Background icon, string tooltip, Action click, Action<ControlOptions> configure = null);
    public Button Glyph(string glyph, string tooltip, Action click, Action<ControlOptions> configure = null);
    public Button Button(string text, Action click, Action<ControlOptions> configure = null);
    public Button Toggle(string text, Bind<bool> on, string tooltip = null);   // selected look while on
    public Label Label(Func<string> text);                                       // re-read on refresh
    public void UndoRedo();                                                      // the window header's ↶ ↷, same tooltips and enablement
    public void Spacer();
}
public static Toolbar Controls.Toolbar(VisualElement parent);
public static Control<T> Controls.Chips<T>(VisualElement parent, Bind<T> bind, IList<T> values, Func<T, string> text, Action<Options<T>> configure = null);
public static Button Ui.IconButton(VisualElement parent, Background icon, string tooltip, Action click);
public static void Paint.Tint(VisualElement e, Role r);
internal static class Shortcut { internal static bool TryParse(string s, out bool ctrl, out bool shift, out bool alt, out string key);
                                 internal static string Display(string s, bool mac); }
```

- **Menu card.** One builder serves the bar, `Popup.Menu` and `Popup.Context`.
  - Each row has a check column (only when some item has `Checked`), the text, and the shortcut right-aligned in `Shortcut.Display` form.
  - Disabled rows fade through `Paint.Enable(false)` and do not run.
  - A separator is a `Role.Line` rule; a `Danger` row takes the Danger text role.
  - A submenu row shows "›" and opens beside it on hover or click.
  - Picking a row closes every open menu, then runs `Run` through `Safe`.
  - Escape closes the newest menu, answered once per frame.
- **Menu bar.**
  - Clicking a title opens its menu under it. While a menu is open, hovering another title switches to its menu.
  - `Left` holds leading controls; `Tools` is a right-aligned `Toolbar`.
- **Context menu.** Its card's top-left is at the point, moved inside the panel when it would overflow.
- **`Menus.HandleKeys`** runs the first enabled item, submenus included, whose `Shortcut` matches a key that went down this frame together with the held modifiers.
  - It acts only when `owner`'s surface is the topmost visible Window-layer surface, so with two editors open only the front one answers (clicking a window raises it).
  - It does nothing while `Input.TextFocused`, a key capture runs, or `Input.Gesture` is set (a drag in progress).
  - It never runs Ctrl+Z, Ctrl+Shift+Z or Ctrl+Y; `Input.HandleUndo` owns those (Task 10).
  - It allocates nothing: each item's shortcut is parsed when `Shortcut` is set and kept on the item as a `KeyCode` and modifier flags.
- **Shortcut keys.** Key names map to `KeyCode` names: letters and `F1`–`F12` as they are; `0`–`9` to `Alpha0`–`Alpha9`; `[` `]` to `LeftBracket`/`RightBracket`; `+`/`=` to `Equals`; `-` to `Minus`; `Del`/`Delete` to `Delete`; `Backspace`; `Up`/`Down`/`Left`/`Right` to the arrow names.
  - `Display(…, mac: true)` uses ⌘ ⇧ ⌥ with no separators.
  - Otherwise it uses `Ctrl+Shift+Alt+Key`.
- **Toolbar edges** match a card's inner padding (`Sizes`), so a toolbar lines up with the cards around it.

- [ ] **Step 1: Write the failing offline tests.**

```csharp
Check(Shortcut.TryParse("Ctrl+Shift+C", out var c, out var s, out var a, out var k) && c && s && !a && k == "C", "a chord parses");
Check(Shortcut.TryParse("Cmd+Z", out c, out _, out _, out k) && c && k == "Z", "Cmd counts as Ctrl");
Check(Shortcut.TryParse("]", out c, out _, out _, out k) && !c && k == "RightBracket", "brackets map to key names");
Check(Shortcut.TryParse("Ctrl++", out c, out _, out _, out k) && c && k == "Equals", "plus is the equals key");
Check(!Shortcut.TryParse("", out _, out _, out _, out _) && !Shortcut.TryParse("Ctrl+", out _, out _, out _, out _), "empty or dangling fails");
Check(Shortcut.Display("Ctrl+Shift+C", true) == "⌘⇧C" && Shortcut.Display("Ctrl+Shift+C", false) == "Ctrl+Shift+C", "platform display");
```

- [ ] **Step 2: Run `./test.sh`.** Expected: FAIL. Implement `Shortcut`. Expected: `ALL PASS`. Commit `feat: parse and display menu shortcuts`.
- [ ] **Step 3: Write `SectionMenus`.** The menu bar has File (New, Separator, Recent ›, Danger "Remove") and Edit (Undo with `TextOf` = "Undo " + `History.NextUndoText`, Copy Ctrl+C, Copy Style Ctrl+Shift+C, a disabled Paste, and a checked Snap).
  - Clicking "Edit" opens one popup. The disabled row does not run on click.
  - The checked row shows its mark. The Copy row's shortcut label equals `Shortcut.Display("Ctrl+C", Application.platform == RuntimePlatform.OSXPlayer)`.
  - Hovering "File" while Edit is open swaps the popup.
  - Hovering "Recent ›" opens a submenu; picking its item runs it once and closes both menus.
  - Escape closes the menu and the window stays open.
  - A throwing `Run` logs one line and the menu closes.
  - The Undo row's text changes after a History step.
  - `HandleKeys(window root, …)` with C down, Ctrl and Shift runs Copy Style and not Copy. With a text field focused it runs nothing. With Z down and Ctrl it runs nothing.
  - With a second Gallery window raised above it, `HandleKeys` for the first window's root runs nothing.
  - 10 000 `HandleKeys` rounds with no key down allocate 0 bytes (`GC.GetAllocatedBytesForCurrentThread`).
  - **Context menu.** A Toggle row with `ContextMenuItems` opens on right-click with its top-left within 1 px of the click point. Its items come from the Func at click time.
  - **Toolbar.**
    - The left padding equals a Card's inner padding ±0.5.
    - `Toggle` shows selected while its bind is true and flips it on click.
    - `UndoRedo`'s undo button is enabled exactly when `History.CanUndo`.
    - `Chips` selects the clicked value.
    - `Label` re-reads its text on `Surface.Refresh()`.
- [ ] **Step 4: In-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`.
- [ ] **Step 5: README** ("Menus" and "Toolbar"). Commit, one per part:
  - `feat: add a menu bar and menus built from MenuItem lists`;
  - `feat: open a context menu at the pointer from a row`;
  - `feat: run menu shortcuts from the host's key poll`;
  - `feat: add a toolbar with icon buttons, chips and undo/redo`.

### Task 6: `Canvas<T>`: view, keys, context menu and the 108-item budget

**Files:**
- Create: `Facet/Canvas.View.cs`.
- Modify:
  - `Facet/Canvas.cs`;
  - `Facet/Input.cs` (a running `Gesture` takes the frame's Escape first and is cancelled; a focused canvas with a selection takes Escape before its surface's `EscapeHandler`; on a frame the pointer is over a canvas, the polled wheel feeds that canvas instead of `Skin.Wheel`, and `Glide` skips its surface);
  - `Facet/Core/Words.cs` ("Nudge" 미세 이동, "Delete" 삭제, "Bring forward" 앞으로 가져오기, "Send backward" 뒤로 보내기);
  - `Facet.Mod/AutoTest.cs` (`Drag` gains `int button = 0`), `Facet.Mod/AutoTest.Canvas.cs`, `Facet.Mod/GalleryEditor.cs` (a 108-box variant), `README.md`.

**Interfaces:**
- Consumes `MenuItem` and `Popup.Context` (Task 5), and the Task 4 canvas.
- Produces, on `CanvasOptions<T>`:

```csharp
public Func<T, IList<MenuItem>> Menu { get; set; }            // right-click; T is the hit item or null on empty stage
public Action<IReadOnlyList<T>> Delete { get; set; }          // Delete / Backspace
public Action<IReadOnlyList<T>> ZOrder { get; set; }          // ] [ : the whole list in its new draw order
```

  and on `Canvas<T>`:

```csharp
public float Zoom { get; set; }  public Vector2 Pan { get; set; }    // Pan = stage position of canvas (0,0)
public void ZoomBy(float delta);  public void Fit();  public void Centre();  public void ResetView();
public Vector2 StageToCanvas(Vector2 stage);  public Vector2 CanvasToStage(Vector2 canvas);  public Vector2 ViewCentre { get; }
public T HitTest(Vector2 stage);  public void Nudge(float dx, float dy);
public void DeleteSelection();  public void StepZ(bool forward);     // what Delete and ] [ run, for menu items
public bool Focused { get; }  public bool Hovered { get; }
public bool PollKeys(Func<KeyCode, bool> down, Func<KeyCode, bool> held);   // the host calls it every frame
public event Action ViewChanged;  public event Action<T> Activated;
```

- **View.**
  - `Zoom` clamps to 0.3–4 and keeps the view centre.
  - The wheel over the stage pans 20 stage px per notch: vertically, or horizontally with Shift. Ctrl/Cmd+wheel zooms at the pointer by `±0.1 × min(|delta|, 1)`.
  - **Wheel sources.** Both wheel paths feed one handler, which takes at most one of them per frame (the native event wins; the polled feed skips a frame the event fed, as `Skin`'s scrollers do):
    - the native `WheelEvent` on the stage: delta divided by 3 (InputForUI sends 3 per notch), modifiers from the event;
    - the polled path (`Input.TickWheel`, Coord slot 9): delta as given, modifiers read from `UnityEngine.Input` (Ctrl, Cmd, Shift).
  - A middle-button drag pans at once.
  - `Fit` frames the union of all item rects with 40 px padding; with no items it equals `ResetView`.
  - `Centre` centres that union at the current zoom.
  - `ResetView` sets zoom 1 and centres.
  - The first time the stage has a size, the canvas runs `ResetView`.
  - `ViewChanged` fires once per change. The zoom badge redraws.
- **Right button (Review Focus 3).**
  - Under 5 stage px of travel, the release opens `Menu(hit)` through `Popup.Context` at the press point. A hit that was not selected is selected first, replacing the selection. A null list opens nothing.
  - From 5 px on, it pans with the pointer and opens no menu.
- **Focus.** One static slot holds the focused canvas, so at most one canvas in this Facet copy is `Focused`.
  - A press on a stage takes the slot and calls the stage's `Focus()` (the stage is focusable), which blurs a text field elsewhere.
  - A press on any other element of any Facet surface, or the canvas's surface hiding, empties the slot.
  - `Hovered` follows pointer enter and leave.
- **`PollKeys`.**
  - It does nothing and returns false while `Input.TextFocused`, `KeyCapture.Owner != null` or `Input.Gesture` is set.
  - These need `Focused`:
    - arrows nudge 1 canvas unit (regardless of snap), repeating after 0.4 s every 0.05 s while held;
    - `Delete`/`Backspace` run `DeleteSelection()`: `Delete(selection)` inside `History.Step("Delete", "canvas/" + (Id ?? label) + "/delete#" + n, bound)`;
    - `]`/`[` run `StepZ(forward)`: `CanvasMath.StepZ`, then `ZOrder` inside a "Bring forward"/"Send backward" step keyed `"canvas/" + (Id ?? label) + "/z#" + n` when something moved.
    - `n` counts calls, so two deletes or two z-steps never coalesce; `bound` is as in Task 4.
  - These need `Focused` or `Hovered`:
    - `+`, `=` and keypad + call `ZoomBy(0.1)`;
    - `-` and keypad − call `ZoomBy(-0.1)`;
    - `0` and keypad 0 call `ResetView`.
  - It returns true when it acted.
  - **Host order.** The host calls `PollKeys` first, and `Menus.HandleKeys` only when `PollKeys` returned false, so a key that is both a canvas key and a menu shortcut (Edit › Delete) runs once.
- **Nudge steps** are keyed `"canvas/" + (Id ?? label) + "/nudge/" + SelectionVersion`, so a held arrow coalesces into one step and a nudge on a new selection never merges into the old one. Each nudge raises `Changed`; `Committed` comes when the key is released.
- **Escape.**
  - A running gesture takes this frame's Escape first: its `Input.Gesture` cancel puts the start rects back and records nothing.
  - Otherwise a focused canvas with a selection takes it: it clears the selection, and `Input.HandleEscape()` returns true with the window still open.
- **Double-click.** A second press on the same item within 0.3 s raises `Activated(item)` once.
- **Budget.**
  - A pointer move does the snap with reused arrays, one `SetRect` per moved item, one `Changed`, and one `MarkDirtyRepaint` of the chrome.
  - Warm-up builds one throwaway canvas (Task 9 measures it).

- [ ] **Step 1: Write `SectionCanvasView`.**
  - **Wheel.**
    - One notch over the stage changes `Pan.y` by 20, while the page's scroll offset is unchanged. This holds for a native `WheelEvent` of delta 3 and, on another frame, for `Input.TickWheel` with delta 1; both in one frame move it once.
    - With Shift it changes `Pan.x`.
    - Ctrl+wheel keeps the canvas point under the pointer within 0.5 px, and zoom reads 0.3 and 4 at the ends.
  - **Middle drag** of (40, 10) pans by exactly that.
  - **Review Focus 3.**
    - A right-press on box 4, moved 4 px and released, opens one popup whose rows come from `Menu(box 4)`, and box 4 is selected.
    - A right-drag of 20 px pans by 20 and no popup opens.
    - A `Menu` returning null opens nothing.
  - **View.**
    - `Fit` with the Task 3 numbers gives the zoom of the offline test.
    - `Fit` with no items gives zoom 1 and a finite pan.
    - `StageToCanvas(CanvasToStage(p))` equals p within 1e-3.
    - `ViewChanged` fired once per call.
  - **Keys** (the test passes delegates over a set of "down" and "held" keys).
    - With the canvas focused, Right nudges by 1 with one step "Nudge".
    - Held for 0.5 s, it repeats 3 ± 1 more times.
    - A release and re-press within 0.9 s stays one step. The same on a new selection makes a second step.
    - Delete calls `Delete` with the selection. Two Deletes 0.1 s apart leave two undo steps.
    - `]` calls `ZOrder` with the `StepZ` order.
    - Only hovered: `+` zooms and arrows do nothing. Neither focused nor hovered: nothing.
    - With an Edit › Delete item (`Shortcut = "Delete"`, `Run = canvas.DeleteSelection`) and the canvas focused, one Delete press run in the host order calls `Delete` once and records one step.
    - Mid-drag, `PollKeys` with Delete down and `Menus.HandleKeys` with Ctrl+C do nothing.
  - **Escape.**
    - Focused with a selection, `Input.HandleEscape()` clears it and the window stays open. The next frame's Escape hides the window.
    - Escape mid-drag restores the rects with no step, and the selection stays.
  - **Double-click.** Two clicks 0.2 s apart raise `Activated` once; 0.4 s apart, none.
- [ ] **Step 2: Write `SectionCanvasPerf`.**
  - The 108-box page (a 12 × 9 grid of 60 × 60 boxes) with all selected and snap on.
  - Do 120 one-pixel moves, one per frame.
  - Time each dispatched move with a `Stopwatch`, the page's `Changed` redraw of 108 boxes included.
  - Assert mean ≤ 1 ms and worst ≤ 3 ms, and log `[perf] canvas drag 108: mean X ms, worst Y ms`.
  - Repeat with 1 box selected among the other 107 as snap targets: the same budget, `[perf] canvas drag 1 of 108: …`.
  - Log (not assert) the frame times during the drag against 60 idle frames, and the bytes allocated per move.
- [ ] **Step 3: In-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`, with both `[perf]` lines.
- [ ] **Step 4: README** (view, keys, the host's per-frame order, and "draw on `Changed`, save on `Committed`"). Commit, one per part:
  - `feat: zoom and pan the canvas with the wheel and the middle button`;
  - `feat: open the canvas context menu on a right-click, pan on a right-drag`;
  - `feat: nudge, delete and step z-order from the canvas keys`;
  - `feat: let the canvas take Escape for its selection and drag`.

### Task 7: The selection inspector: `Bind.Many`, "Mixed", a pinned right column, `Live`

**Files:**
- Move: `Facet/Bind.cs` to `Facet/Core/Bind.cs` (it names no Unity type).
- Create: `Facet/Controls.Regions.cs` (`Live`).
- Modify:
  - `Facet/Controls.Values.cs` (`Tracked` records through the bind, plus every row's Mixed look);
  - `Facet/Controls.Layout.cs` (`RightFill`), `Facet/Ui.cs` (`Scroll`), `Facet/Tabs.cs` (memory inside `Live`), `Facet/Refresher.cs`;
  - `Facet/Core/Words.cs` ("Mixed" 혼합);
  - `tests/FacetTest.cs`, `Facet.Mod/GalleryEditor.cs` (the Canvas page gets an inspector), `Facet.Mod/AutoTest.Editor.cs`, `README.md`, `CLAUDE.md`.

**Interfaces:**
- Consumes `History.Step` (Task 2) and `Canvas<T>.SelectionChanged` (Task 4).
- Produces:

```csharp
public static Bind<T> Bind.Many<TItem, T>(Func<IReadOnlyList<TItem>> items, Func<TItem, T> get, Action<TItem, T> set,
                                          Func<TItem, string> key = null, Func<IReadOnlyList<TItem>> all = null);
public bool Bind<T>.Mixed { get; }                         // false for every bind but Many
internal void Bind<T>.SetRecorded(T v, string label, string key, Func<string, string> translate, Action<T> applied = null);
public bool ColumnsOptions.RightFill { get; set; }         // right column = viewport height, pinned; put a Ui.Scroll in it
public static ScrollView Ui.Scroll(VisualElement parent);  // skinned, flexGrow 1, minHeight 0
public static VisualElement Controls.Live(VisualElement parent, Func<object> key, Action<VisualElement> build);
```

- **`Bind.Many`.**
  - `Get` returns the first item's value, or `default` with no items.
  - `Mixed` is true when any item's value differs from the first (`EqualityComparer<T>.Default`).
  - `Set(v)` writes every item, captured at that moment. With no items it does nothing.
  - A Many bind records its own step under the row's label and key. That step's undo restores each captured item's own old value, and its redo writes `v` to the same captured items.
  - **By key.** With `key` set, the step stores `(key, old)` pairs, not the objects. Undo and redo re-find each key in `all ?? items` and skip a key that has vanished, so a consumer that rebuilt its items (an undone snapshot, an import, the Gallery's "Replace") still gets its values back. With `key` null the step holds the objects, as above.
  - **Coalescing.** A Many step coalesces with the previous one only when both captured the same key set (the same objects when `key` is null), whenever `Live` rebuilds. Edits to two selections are two steps even within one refresh tick (Review Focus 2).
  - **`SetRecorded`.** A plain bind reads `prev` and records. A Many bind records the per-item step. Either way `applied(value)` runs after each undo and each redo, with `History.Applying` true; a Many bind passes `Get()` after the restore.
  - `Tracked` calls `SetRecorded` with `applied = x => { row.Set(x, notify: false); row.Commit(); }`, keeping Task 2's "an undo raises `Committed`, not `Changed`". The wrapper it returns reports the inner bind's `Mixed`.
- **Mixed look**, re-applied on each refresh pass when `Mixed` flips:

| row | look while Mixed | write |
|---|---|---|
| `Slider`, `IntSlider` | value text "Mixed", thumb at the first value | a drag writes every item |
| `Number` | value text "Mixed" | a drag writes every item |
| `Colour` | a `Role.Off` swatch and "Mixed" | a pick writes every item |
| `Text` | empty | writes only when typed in; a blur without typing writes nothing |
| `Choice`, `Dropdown` | nothing selected; the dropdown reads "Mixed" | a pick writes every item |
| `Toggle` | an indeterminate track: `Role.Off`, knob centred | a click sets true for all |
| `Key` | "Mixed" | a capture writes every item |

- **`RightFill`.**
  - The right column is as tall as the scroll viewport, minus its top inset.
  - It stays pinned while the left column scrolls, whatever its content height.
  - Its children stack, and a `Ui.Scroll` in it takes the remaining height.
  - When stacked (narrow, below `StackBelow`), it is ignored.
- **`Live`.**
  - Builds once. On every refresh pass and every `Surface.Refresh()` it compares `key()` with the last key (`object.Equals`) and rebuilds its box when they differ.
  - Inside a `Live` region, rows' History keys gain the region's rebuild count, so rows over a single object never coalesce across rebuilds either. (Many rows are already kept apart by their key-set rule.)
  - A `Tabs.Pages` built inside keeps its chosen tab under a key without the rebuild count, so the tab survives a rebuild when the new tab set still has that name. Otherwise it falls back to the first tab.

- [ ] **Step 1: Write the failing offline tests.**

```csharp
var items = new List<int[]> { new[] { 1 }, new[] { 1 }, new[] { 3 } };
var sel = new List<int[]>(items); var m = Bind.Many<int[], int>(() => sel, x => x[0], (x, v) => x[0] = v);
Check(m.Get() == 1 && m.Mixed, "Many reads the first item and knows the selection is mixed");
History.Clear(); m.Set(7); Check(items.TrueForAll(x => x[0] == 7) && !m.Mixed && !History.CanUndo, "Set writes every item and records nothing");
items[0][0] = 1; items[1][0] = 1; items[2][0] = 3;
int applied = 0; bool applying = true;
m.SetRecorded(7, "V", "k", null, _ => { applied++; applying &= History.Applying; }); sel.RemoveAt(2);   // the selection changes before the undo
History.Undo(); Check(items[0][0] == 1 && items[1][0] == 1 && items[2][0] == 3, "undo restores each captured item's own value");
History.Redo(); Check(items.TrueForAll(x => x[0] == 7), "redo writes the captured items again");
Check(applied == 2 && applying, "applied runs once per undo and redo, while Applying");
int pv = 0, pa = 0; var p = Bind.To(() => pv, x => pv = x); History.Clear();
p.SetRecorded(4, "P", "p", null, _ => pa++); History.Undo(); History.Redo(); Check(pv == 4 && pa == 2, "a plain bind runs applied too");
Check(!Bind.To(() => 0, _ => { }).Mixed, "a plain bind is never mixed");
// by key: the consumer rebuilt its items under the same keys before the undo
var objs = new List<int[]> { new[] { 1, 0 }, new[] { 2, 1 } };   // [value, key]
var keyed = Bind.Many<int[], int>(() => objs, x => x[0], (x, v) => x[0] = v, x => x[1].ToString());
History.Clear(); keyed.SetRecorded(9, "K", "keyed", null); var old = objs;
objs = new List<int[]> { new[] { 9, 0 }, new[] { 9, 1 } };
History.Undo(); Check(objs[0][0] == 1 && objs[1][0] == 2 && old[0][0] == 9, "a keyed step restores the clones and leaves the dropped originals");
// two selections in one tick are two steps
var sa = new List<int[]> { items[0] }; var sb = new List<int[]> { items[1] }; var cs = sa;
var two = Bind.Many<int[], int>(() => cs, x => x[0], (x, v) => x[0] = v);
History.Clear(); two.SetRecorded(5, "T", "two", null); cs = sb; two.SetRecorded(6, "T", "two", null);
History.Undo(); Check(History.CanUndo && items[0][0] == 5, "a new selection under the same row key is a new step");
```
- [ ] **Step 2: Run `./test.sh`.** Expected: FAIL. Move `Bind.cs` into Core and implement `Many`/`Mixed` and `SetRecorded`. Expected: `ALL PASS`. Commit `feat: bind a row to many items with a mixed state and per-item undo`.
- [ ] **Step 3: Build the Gallery inspector.**
  - The Canvas page uses `Columns` with `Left = 36`, `Right = 64` and `RightFill`.
  - The right column holds the menu bar, the canvas and a `Ui.Scroll`.
  - The scroll holds a `Live(() => canvas.SelectionVersion)` that builds `Tabs.Pages` "Box" / "Style" / "Extra" ("Extra" only when every selected box is even-numbered).
  - Its 25 rows over `Bind.Many(() => canvas.Selection, …, key: b => b.Key, all: () => boxes)`: a Slider, Number, Colour, Text, Choice, Dropdown, Toggle and Key, plus repeats.
- [ ] **Step 4: Write `SectionInspector`.**
  - **Mixed.** Selecting boxes with different hues shows "Mixed" in the slider's value text and the Colour row. The Text field is empty, Choice has no segment selected, and the Toggle is indeterminate. Equal values show the value.
  - **Writes.**
    - Dragging the slider writes every selected box. One undo restores each box's own old hue, so Mixed comes back, and the slider's `Committed` fired once with `Changed` silent.
    - Typing nothing and blurring the Text field writes nothing.
    - Edit the hue of boxes 1–3, press "Replace", then undo: the new objects get their old hues back.
  - **Review Focus 2.** Select boxes 1–3 and change the hue, then within 0.9 s select boxes 4–5 and change it again. Two undos are needed; the first restores only 4–5 and the second only 1–3.
  - **Tabs.**
    - Choose "Style" and select another box: still "Style".
    - Select a set without "Extra" while on "Extra": the first tab.
  - **`RightFill`.** With the left column scrolled 500 px:
    - the right column's top equals the viewport top ±1;
    - its height equals the viewport height ±1;
    - a wheel over the inspector scroll moves it and not the page.
    - With the window narrowed below `StackBelow`, the columns stack and the right column's height is its content's (no pinning).
  - **Perf.**
    - Rebuilding the `Live` region with 25 rows takes ≤ 16 ms: `[perf] inspector rebuild X ms`.
    - A refresh pass over 30 Many rows with 108 boxes selected averages ≤ 1 ms over 20 passes: `[perf] many refresh X ms`.
- [ ] **Step 5: In-game run.** Expected: FAIL. Implement the Mixed looks, `RightFill`, `Ui.Scroll`, `Live` and the tab memory. Run. Expected: `fail=0`.
- [ ] **Step 6: Document.** README: "Inspector". CLAUDE.md: Many binds capture items (or their keys) at Set time and coalesce only over the same set; Live's history-key rule. Commit, one per part:
  - `feat: show a mixed value in every row bound to many items`;
  - `feat: pin a right column to the viewport with RightFill and Ui.Scroll`;
  - `feat: rebuild a region when its key changes with Controls.Live`.

### Task 8: Tab strip and reorderable list, confirm dialog, status line, tone on Info

**Files:**
- Create: `Facet/Controls.Lists.cs` (`Reorder<T>`).
- Modify:
  - `Facet/Popup.cs` (`Confirm`), `Facet/Controls.Regions.cs` (`StatusLine`), `Facet/Controls.Values.cs` (`Info` takes `InfoOptions`);
  - `Facet/Core/Words.cs` ("OK" 확인, "Cancel" 취소, when missing);
  - `Facet.Mod/GalleryEditor.cs` (a two-group strip over the canvas; a "Lists" page with a vertical list), `Facet.Mod/AutoTest.Editor.cs`, `README.md`.

**Interfaces:**
- Consumes `MenuItem`/`Popup.Menu` (Task 5).
- Produces:

```csharp
public sealed class ReorderOptions<T> : ControlOptions where T : class {
    public Func<IReadOnlyList<T>> Items { get; set; }  public Func<T, string> Key { get; set; }  public Func<T, string> Text { get; set; }
    public Func<T, bool> Selected { get; set; }  public Func<T, bool> Active { get; set; }       // selected look; a ● mark
    public Action<T> Select { get; set; }  public Action<int, int> Move { get; set; }             // Move(from, to); null = no drag
    public Action<T, string> Rename { get; set; }                                                // null = no rename
    public Func<T, IList<MenuItem>> Menu { get; set; }  public Func<IList<MenuItem>> Add { get; set; }  // a trailing ＋ opening this menu
    public string Title { get; set; }  public Func<IList<MenuItem>> TitleMenu { get; set; }      // a caption that opens a menu
    public bool Vertical { get; set; }  public Action<VisualElement, T> Build { get; set; }      // extra content per item
}
public sealed class Reorder<T> where T : class { public VisualElement Root { get; } public void Refresh(); public void BeginRename(T item); }
public static Reorder<T> Controls.Reorder<T>(VisualElement parent, Action<ReorderOptions<T>> configure) where T : class;
public sealed class ConfirmOptions { public string Ok { get; set; } = "OK"; public string Cancel { get; set; } = "Cancel"; public bool Danger { get; set; } }
public static Popup Popup.Confirm(VisualElement owner, string title, string body, Action<bool> done, Action<ConfirmOptions> configure = null);
public sealed class StatusLine { public VisualElement Root { get; } public void Show(string key, Role role = Role.TextMuted, float seconds = 0f);
                                  public void Show(Func<string> text, Role role = Role.TextMuted); public void Clear(); }
public static StatusLine Controls.Status(VisualElement parent);
public sealed class InfoOptions : ControlOptions { public Func<Role> Tone { get; set; } }
public static Control<string> Controls.Info(VisualElement parent, string label, Func<string> value, Action<InfoOptions> configure = null);  // was Action<ControlOptions>
```

- **Reorder.**
  - A strip wraps onto a new line when full; `Vertical` stacks rows instead.
  - Items rebuild when the key list changes. Text, selection and the active mark are re-read on each refresh pass.
  - A click calls `Select`.
  - A drag past 5 px (with at least 2 items) shows a drop marker at the slot. Release calls `Move(from, to)` once if the slot differs. `to` is the item's index in the new order (remove at `from`, then insert at `to`).
  - The drag sets `Input.Gesture` (Task 4), so Escape cancels it with no `Move` and the window stays open; a lost pointer capture cancels it too.
  - A double-click, or `BeginRename`, swaps the label for a text field. Enter commits through `Rename`; Escape, blur with no change, or an empty name cancels.
  - A right-click opens `Menu(item)` at the pointer. The title opens `TitleMenu` under it, and ＋ opens `Add()` under it.
  - One `Reorder` is one group: Hands and Feet are two, side by side.
- **Confirm.**
  - A Modal-layer card over the owner's window, behind a click catcher.
  - The OK button is focused, and a submit runs it.
  - Escape, Cancel and an outside click mean no.
  - `done` runs exactly once, through `Safe`. `Danger` paints OK with the Danger look.
  - `owner` null centres it on the screen.
- **Status.**
  - `Show(key)` translates through the host. `Show(Func)` re-reads on refresh.
  - `seconds > 0` fades it after that long.
  - `Clear` empties it.
- **Info tone.** The value text takes the role from `Tone()` on each refresh. Existing callers pass lambdas, so they compile unchanged. Check P and Q with `grep -rn 'Controls.Info(' P/PrismLib.UI Q/Quartz --include='*.cs'`.

- [ ] **Step 1: Write `SectionStrip`.**
  - Two strips, "Hands" with 4 items and "Feet" with 2 plus a `TitleMenu`.
  - Clicking item 2 calls `Select(2)`.
  - Dragging item 0 past item 2 calls `Move(0, 2)` once (order 1, 2, 0, 3), and the strip shows the new order after `Refresh`. Dragging item 3 before item 1 calls `Move(3, 1)`. A 4 px drag moves nothing.
  - Escape mid-drag calls no `Move` and the window stays open.
  - Double-clicking item 1, typing "Renamed" and pressing Enter calls `Rename` once. Escape calls nothing.
  - Right-click opens the item's menu, and ＋ opens `Add()`.
  - After 30 items it wraps without overflowing the column.
  - The vertical list on "Lists" reorders the same way.
- [ ] **Step 2: Write `SectionDialogStatus`.**
  - `Confirm` then Submit gives `done(true)` once. Escape gives `done(false)` once, with the window under it still open. An outside click gives `done(false)`.
  - `Status.Show("Saved", Role.Accent, 0.2f)` is visible, then empty after 0.4 s.
  - `Show(() => count + " boxes")` follows `count` on refresh.
  - An `Info` with `Tone = () => Role.Danger` paints its value in Danger.
- [ ] **Step 3: In-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`.
- [ ] **Step 4: README.** Commit, one per part:
  - `feat: add a reorderable tab strip and list`;
  - `feat: add a confirm dialog`;
  - `feat: add a status line and tones on Info rows`.

### Task 9: Card grid, `Repeat<T>`, scrub number, chord capture, warm-up

**Files:**
- Create: `Facet/Controls.CardGrid.cs`.
- Modify:
  - `Facet/Controls.Lists.cs` (`Repeat`), `Facet/Controls.Values.cs` (Scrub, Chord, Prompt, `BeginCapture`, the cancel value), `Facet/Input.cs` (`ReadChord`, `ChordCancel`), `Facet/WarmUp.cs` (a canvas, menu bar, strip and card grid in the throwaway window), `Facet.Mod/AutoTest.cs` (the `SectionEditorPerf` slot);
  - `Facet/Core/Words.cs` ("Press a key" 키를 누르세요, "Press a key or chord" 키 또는 조합 키를 누르세요);
  - `Facet.Mod/GalleryEditor.cs` (a "Cards" page), `Facet.Mod/AutoTest.Editor.cs`, `README.md`.

**Interfaces:**
- Consumes `MenuItem` (Task 5).
- Produces:

```csharp
public sealed class CardGridOptions<T> : ControlOptions where T : class {
    public Func<IReadOnlyList<T>> Items { get; set; }  public Func<T, string> Key { get; set; }
    public Func<T, string> Title { get; set; }  public Func<T, string> Note { get; set; }  public Func<T, bool> Active { get; set; }
    public Action<VisualElement, T> Thumb { get; set; }  public float ThumbAspect { get; set; } = 16f / 9f;
    public Action<T> Click { get; set; }  public Action<T> DoubleClick { get; set; }  public Func<T, IList<MenuItem>> Menu { get; set; }
    public string AddLabel { get; set; }  public Func<IList<MenuItem>> Add { get; set; }          // a trailing "+ <AddLabel>" card
    public Action<T, string> Rename { get; set; }                                                // null = no rename
}
public sealed class CardGrid<T> where T : class { public VisualElement Root { get; } public void Refresh(); public void Redraw(T item);
                                                  public void BeginRename(T item); }
public static CardGrid<T> Controls.CardGrid<T>(VisualElement parent, Action<CardGridOptions<T>> configure) where T : class;
public static VisualElement Controls.Repeat<T>(VisualElement parent, Func<IReadOnlyList<T>> items, Func<T, string> key, Action<VisualElement, T> build);
public bool SliderOptions.Scrub { get; set; }               // Number only: drag the label to change the value
public bool KeyOptions.Chord { get; set; }  public bool KeyOptions.Prompt { get; set; }
public static bool Controls.BeginCapture(this Control<string> keyRow);   // starts a Key row's capture from code; false if not a Key row or no Capture
public static string Input.ReadChord(Func<KeyCode, bool> down, Func<KeyCode, bool> held, bool chord, bool mouse = false);
public const string Input.ChordCancel = "\u001b";           // what ReadChord returns for Escape; a Key row's capture cancels on it
```

- **Card grid.**
  - The cards wrap, with the width from `Sizes`.
  - Each card shows a thumbnail box (`ThumbAspect`) the consumer draws into through `Thumb`, on build and on `Redraw(item)`.
  - It also shows the title, the note, and a ● in `Role.Accent` when `Active`.
  - A click calls `Click` at once. A second click on the same card within 0.3 s also calls `DoubleClick`.
  - A right-click opens `Menu(item)` at the pointer. The add card opens `Add()` under it.
  - Cards rebuild when the key list changes. Titles, notes and marks are re-read on each refresh pass.
  - A throwing `Thumb` leaves an empty box and logs once.
  - `BeginRename` (for a card menu's "Rename") swaps the title for a text field, as `Reorder<T>.BeginRename` does: Enter commits through `Rename`; Escape, blur with no change, or an empty name cancels.
- **Repeat.**
  - One box per item. On each refresh pass it adds and removes boxes for changed keys and reorders the existing ones without rebuilding them.
  - `build` runs once per new key.
- **Scrub.**
  - Dragging the row label sets value += (pixels / 4) × unit, where unit is `Step`, or `(Max − Min) / 200` when `Step` is 0.
  - Shift multiplies by 10 and Alt by 0.1. The result clamps and snaps to `Step`.
  - The label shows `ResizeHorizontal` on hover. Each drag is one step.
- **`ReadChord`.**
  - It returns null until a non-modifier key goes down this frame.
  - Escape returns `ChordCancel`, never "Escape".
  - Mouse buttons are ignored unless `mouse` is set (Topaz binds mouse keys). Then `Mouse0`–`Mouse6` count as keys, except `Mouse0` while the pointer is over a Facet window (`Input.PointerOverWindow`), so clicking the prompt's Cancel cancels.
  - Then it returns its `KeyCode` name, prefixed by the held modifiers when `chord` is set, as `Ctrl+Shift+Alt+Key`. Command counts as Ctrl.
  - With `chord`, a modifier pressed and released alone returns its own name on release.
- **Key row.** A capture callback given `ChordCancel` ends the capture as a cancel: no write, `CancelCapture` runs.
- **`BeginCapture`** does what clicking the row does (claim, "press a key…", `Capture`, `Prompt`), for "Rebind key", Insert › Key and "Rebind keys in order".
- **`Chord`** shows the value through `Shortcut.Display`.
- **`Prompt`** shows a popup under the row while the capture runs ("Press a key", or "Press a key or chord" with `Chord`) with a Cancel button. It closes when the capture ends; Cancel calls `CancelCapture`.

- [ ] **Step 1: Write `SectionCardGrid`.**
  - Two grids, "Group A" (3 items plus the add card) and "Group B" (2 items, one of them a "Hidden" item).
  - A click calls `Click` once, immediately. Two clicks 0.2 s apart call `Click` twice and `DoubleClick` once.
  - A right-click opens the item's menu, and the add card opens `Add()`.
  - `Redraw(item)` calls `Thumb` once for that item only.
  - The ● shows only on the active item, and follows `Active` after a refresh.
  - A throwing `Thumb` logs one line.
  - `BeginRename`, typing "Renamed" and Enter calls `Rename` once; Escape calls nothing.
- [ ] **Step 2: Write `SectionRows`.**
  - **Repeat.** Insert an item in the middle: the old boxes are the same objects (`ReferenceEquals`) and `build` ran 4 times in all. Removing one drops its box; reordering moves boxes without new builds.
  - **Scrub.** With `Step = 1`, a +40 px label drag adds 10. With Shift it adds 100, clamped to `Max`. With Alt it adds 1. Each drag is one undo.
  - **ReadChord.**
    - With delegates reporting K down and LeftShift and LeftControl held, it returns "Ctrl+Shift+K" with `chord` and "K" without.
    - With `chord`, LeftShift held and then released with no other key returns "LeftShift" on the release frame.
    - Escape down returns `Input.ChordCancel`.
    - `Mouse3` down returns "Mouse3" with `mouse` and null without.
  - **Prompt.** A `Key` row with `Prompt = true` opens one popup when its capture starts. Cancel calls `CancelCapture`, and the popup closes when a key is captured.
  - **BeginCapture.** `BeginCapture()` on a Key row shows "press a key…" and starts `Capture`; the callback given "K" writes the row; given `ChordCancel` it writes nothing and runs `CancelCapture`.
- [ ] **Step 3: Write `SectionEditorPerf`,** and run it in `AutoTest.Start()` right after `SectionPartsPerf`, before any Editor section opens the Editor window.
  - The Editor window's first open takes ≤ 50 ms: `[perf] editor first X ms, second Y ms`.
  - Extend `WarmUp.Run`'s throwaway window with a canvas, a menu bar, a strip and a card grid until this holds.
- [ ] **Step 4: In-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`.
- [ ] **Step 5: README.** Commit, one per part:
  - `feat: add a card grid with live thumbnails and rename`;
  - `feat: add keyed repeats with Controls.Repeat`;
  - `feat: scrub a number row by dragging its label`;
  - `feat: capture chords and start a key capture from code`;
  - `perf: warm the editor parts so the first editor opens fast`.

### Task 10: Cross-mod input: one undo chord, capture-aware Escape, one block flag

**Files:**
- Modify: `Facet/Core/Coord.cs` (slot 10, `Coord.Undo`), `Facet/Input.cs`, `tests/FacetTest.cs`, `Facet.Mod/GalleryEditor.cs` (a second Editor window for the two-editor check), `Facet.Mod/AutoTest.Editor.cs`, `README.md`, `CLAUDE.md`.

**Interfaces:**
- Produces:

```csharp
public static bool Input.HandleUndo(bool ctrlOrCmd, bool shift, bool z, bool y);   // once per frame across mods and copies
public static bool Input.BlocksGameKeys { get; }                                    // BlocksGameInput || HeldThisFrame || TextFocused
internal static bool Coord.Undo(List<object[]> entries, int[] stamp, int frame, bool redo, Action<string> log);
```

- **Slot 10.** Coord entry slot **[10]** is a `Func<bool, bool>`: undo (false) or redo (true) for this version's topmost visible surface. It runs `History.Undo()`/`Redo()` and returns whether a step applied. While this copy's `Input.Gesture` is set it applies nothing and returns true, so no other undo runs on that press. Update the slot list in Coord's comment.
- **`Coord.Undo`.**
  - The stamp is `{frame, result}` (`int[2]`; a float loses frames past 2^24, as the wheel stamp found).
  - `stamp[0] == frame` returns the stamped result (`stamp[1] != 0`) without calling any slot, so a second mod's bridge polling the same chord is told it was handled.
  - Otherwise it stamps the frame. The entry with the highest slot-0 top (≥ 0) takes the undo: its slot 10 runs, and its result is stamped and returned.
  - A top entry too short for slot 10 (an older copy) returns false; its own polls drive it.
  - A throw is logged once and returns false. It allocates nothing.
- **`HandleUndo`.**
  - It returns false without touching the stamp unless `ctrlOrCmd && (z || y)`.
  - It also returns false while `Input.TextFocused` or `KeyCapture.Owner != null`.
  - `redo = y || shift`.
  - The stamp is `Shared.Get<object>("Facet.UndoStamp", () => new[] { -1, 0 }) as int[]`, opened like the wheel stamp: a value that is not an `int[]` of length ≥ 2 falls back to a private stamp and is logged once.
- **`HandleEscape`.** While `KeyCapture.Owner != null` it takes no window action and returns true: the capture's own runner cancels on the same press. It spends the frame's stamp.
- **Canvas.** `PollKeys`, `Menus.HandleKeys` and the canvas's Escape claim already stand down under focus and capture (Tasks 5–6); this task pins them across copies.

- [ ] **Step 1: Write the failing offline test** (mirrors the wheel test).
  - It uses `mk11(key, open, top, undo)`: the existing `mk` entry resized to 11 slots, with `[10] = undo`.
  - Two entries; the higher one takes `Coord.Undo` and the lower one is not called.
  - A second call in the same frame calls no slot and returns the first call's result (true after an undo applied, false when nothing did); the next frame works again.
  - A 10-slot entry on top takes it by returning false.
  - A throwing slot logs once.
  - Add it to the allocation check. Expected: 0 bytes.
- [ ] **Step 2: Run `./test.sh`.** Expected: FAIL. Implement slot 10 and `Coord.Undo`. Expected: `ALL PASS`. Commit `feat: answer the undo chord once per frame across Facet copies`.
- [ ] **Step 3: Write `SectionCrossInput`.**
  - `HandleUndo(true, false, true, false)` called twice in one frame returns true both times and undoes one step. With `shift`, it redoes.
  - With a text field focused, it returns false and `CanUndo` is unchanged.
  - Mid-drag on the canvas, `HandleUndo` undoes nothing and the dragged rects are untouched; the release records the drag as one step.
  - **Review Focus 4.** With a selection on the focused canvas and a capture claimed through `KeyCapture.Claim`:
    - `PollKeys` with Right and Delete down changes nothing;
    - `Menus.HandleKeys` with Ctrl+C runs nothing;
    - `HandleUndo` returns false;
    - `HandleEscape()` returns true, the selection stays, and the window stays open.
    
    After `KeyCapture.Release`, the next frame's Escape clears the selection.
  - **Review Focus 4, text focus.** With the inspector's Text row focused: Delete, the arrows and `]` through `PollKeys`, Ctrl+C through `Menus.HandleKeys`, and Ctrl+Z through `HandleUndo` leave the selection, every rect and `History` unchanged.
  - **Two editors.** Two Gallery Editor windows, each with a canvas and a selection. Press in B's canvas, then Delete through each window's `PollKeys` and `HandleKeys`: only B deletes, and A's canvas is not `Focused`.
  - `BlocksGameKeys` is true while a text field is focused and false with no window open.
- [ ] **Step 4: In-game run.** Expected: FAIL. Implement `HandleUndo`, the Escape rule and `BlocksGameKeys`. Run. Expected: `fail=0`.
- [ ] **Step 5: Document.**
  - README "Input": a host's per-frame order is `HandleEscape`, `HandleUndo`, `Canvas<T>.PollKeys`, then `Menus.HandleKeys` only when `PollKeys` returned false, then its own keys.
  - CLAUDE.md: the undo stamp (`int[2]`) and slot 10 join the shared-store list.
  - Commit, one per part:
    - `feat: route the host's Ctrl+Z through Input.HandleUndo`;
    - `feat: stand Escape down while a key capture runs`;
    - `feat: add one block-game-keys flag for hosts`.

### Task 11: Delegate hooks, write-side composition, typed choices

**Files:**
- Modify:
  - `Facet/Ui.cs` (`Pointer`, `Every`, `WhileAttached`, `Search`), `Facet/Core/Bind.cs` (`Then`), `Facet/Controls.Regions.cs` (`AfterChange`);
  - `Facet/Controls.Values.cs` (`TextOptions.Live`/`Placeholder`, typed `Dropdown`/`Choice`/`Enum`, a refresh straight after a write);
  - `Facet/Refresher.cs`, `tests/FacetTest.cs`;
  - `Facet.Mod/AutoTest.Api.cs` (create), `Facet.Mod/GalleryEditor.cs` (an "API" page), `README.md`.

**Interfaces:**
- Produces:

```csharp
public static IDisposable Ui.Pointer(VisualElement e, Action<Vector2, int> down, Action<Vector2> move = null, Action<Vector2, int> up = null);
public static IDisposable Ui.Every(VisualElement e, int ms, Action tick);
public static void Ui.WhileAttached(VisualElement e, Action attached, Action detached);
public static TextField Ui.Search(VisualElement parent, Action<string> changed, string placeholder = null);
public Action<string> TextOptions.Live { get; set; }  public string TextOptions.Placeholder { get; set; }
public Bind<T> Bind<T>.Then(Action<T> after);
public static void Controls.AfterChange(VisualElement container, Action after);
public sealed class DropdownOptions<T> : Options<T> { public Func<T, FontAsset> ItemFace { get; set; } }   // any face; a Font converts through FontAsset.CreateFontAsset
public sealed class ChoiceOptions<T> : Options<T> { }
public static Control<T> Controls.Dropdown<T>(VisualElement parent, string label, Bind<T> bind, IList<T> values, Func<T, string> text, Action<DropdownOptions<T>> configure = null);
public static Control<T> Controls.Choice<T>(VisualElement parent, string label, Bind<T> bind, IList<T> values, Func<T, string> text, Action<ChoiceOptions<T>> configure = null);
public static Control<TEnum> Controls.Enum<TEnum>(VisualElement parent, string label, Bind<TEnum> bind, Action<DropdownOptions<TEnum>> configure = null) where TEnum : struct, System.Enum;
```

- **`Pointer`.** Positions are local to `e`. Buttons are 0, 1 and 2. The pointer is captured from down to up. Disposing unregisters.
- **`Every`.** `ms` 0 means every frame. It runs only while `e` is attached and its surface is visible. Three throws in a row stop it until `e` is attached again.
- **`WhileAttached`** runs `attached` at once if `e` is already attached.
- **`Search` / `TextOptions.Live`** fire on every keystroke. `Commit` still means Enter or blur. The placeholder is an English key.
- **`Then`.** The returned bind runs the original `Set`, then `after(v)` through `Safe.Run("Facet", "Bind.Then", …, History.Log)` (Core has no `Host`). It keeps `Mixed` and the per-item recording of a Many bind.
- **`AfterChange`.** Every control under the container runs `after` once per `Committed`: once per click, typed commit or finished drag (not per drag frame), and once per undo or redo of its step.
- **Immediate refresh.** After any control write or `Action` click, its surface refreshes in the same frame, at most once per frame. A dependent row's `VisibleWhen` then shows at once instead of on the next 100 ms tick.
- **Typed choices.**
  - These map values by `EqualityComparer<T>.Default`. A value not in the list shows nothing selected and does not throw.
  - `Enum` lists `System.Enum.GetValues` with `ToString()` names as English keys. Inside `Controls`, `Enum` names this method, so write `System.Enum` there.
  - `ItemFace` draws each item in its face (`FontDefinition.FromSDFFont`); a throwing or null face draws the default.
  - The int-based overloads stay, with their `Func<int, Font>`.

- [ ] **Step 1: Write the failing offline test.**
  - `Bind.Value(1).Then(v => seen = v)` sets `seen`.
  - A throwing `after` still leaves the value set and logs once through `History.Log`.
  - `Bind.Many(...).Then(...)` reports `Mixed` and undoes per item.
  - Run: FAIL. Implement. Run: `ALL PASS`. Commit `feat: compose a write with a follow-up through Bind.Then`.
- [ ] **Step 2: Write `SectionHooks`.**
  - **`Pointer`.** Down, move and up arrive with local positions. A move outside `e` after down still arrives. After dispose nothing arrives.
  - **`Every(e, 50, …)`.** Ticks while shown, 0 times over 20 frames once hidden, and again once shown.
  - **`WhileAttached`.** Called on attach and on detach.
  - **`Search` and `Live`.** Typing "abc" calls `changed` 3 times.
  - **Typed choices.**
    - `Dropdown<string>` over {"a", "b"} writes "b" on pick.
    - `Choice<int>` over {10, 20} selects 20 for a bind of 20, and nothing for 30.
    - `Enum<Layer>` lists every `Layer`.
    - `Dropdown<string>` with `ItemFace` returning the mono face draws the "b" item in it.
  - **`AfterChange`.** On a card it runs once per click, once for a 10-frame slider drag, and once for an undo of that drag.
  - **Immediate refresh.** A row with `VisibleWhen = () => flag` shows in the same frame its toggle writes `flag`.
- [ ] **Step 3: In-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`.
- [ ] **Step 4: README.** Commit, one per part:
  - `feat: add delegate-only pointer, timer and lifetime hooks`;
  - `feat: add live text and a search field`;
  - `feat: run a container's follow-up after each committed change`;
  - `feat: refresh a surface in the frame a control writes`;
  - `feat: add typed dropdown, choice and enum rows`.

### Task 12: Regions, label ids and the one-call settings window

**Files:**
- Create: `Facet/SettingsWindow.cs`.
- Modify:
  - `Facet/Controls.Regions.cs` (`When`, `Hook` made public), `Facet/Controls.Structure.cs` (`ToggleGroup` overload, `Section` overload);
  - `Facet/Host.cs` (`LabelIds`), `Facet/Controls.Values.cs` (ids from labels), `Facet/Window.cs` (`HasStoredGeometry`), `Facet/Nav.Compact.cs` (`Inset` public: this task's test reads it, and Facet.Mod is another assembly), `Facet/Core/History.cs` (`TopKey`);
  - `Facet.Mod/AutoTest.Api.cs`, `Facet.Mod/GalleryEditor.cs`, `README.md`.

**Interfaces:**
- Produces:

```csharp
public static VisualElement Controls.When(VisualElement parent, Func<bool> shown);
public static void Controls.Hook(VisualElement e, Action<ControlOptions> configure);     // Tooltip, EnabledWhen, VisibleWhen, ContextMenu(Items) on any element
public static VisualElement Controls.ToggleGroup(VisualElement parent, string label, Bind<bool> bind, out Control<bool> toggle, Action<Options<bool>> configure = null);
public sealed class SectionOptions : ControlOptions { public bool Open { get; set; } = true; }
public static VisualElement Controls.Section(VisualElement parent, string title, Action<SectionOptions> configure);
public bool HostOptions.LabelIds;                                                          // a field, like its neighbours
public sealed class SettingsWindowOptions { public Rect? Initial { get; set; } public Vector2 InitialFraction { get; set; } = new Vector2(0.8f, 0.8f);
                                            public bool Search { get; set; } = true; public bool CompactRail { get; set; } public Background? Icon { get; set; } }
public sealed class SettingsWindow : IDisposable { public Surface Surface { get; } public Window Window { get; } public Nav Nav { get; }
    public static SettingsWindow Open(Host host, string id, string title, IList<NavItem> pages, Action<SettingsWindowOptions> configure = null);
    public void Tick(); public void Dispose(); }
public bool Window.HasStoredGeometry { get; }
public float Nav.Inset { get; }                            // was private
internal static string History.TopKey { get; }             // the newest entry's key, for the autotest
```

- **`When`** is a box whose rows show only while `shown()`, re-read on refresh.
- **`Section`.** The existing bool overload stays, since Quartz calls it. `Id` names the fold, and `VisibleWhen` hides the whole section.
- **`LabelIds`.** A row whose `Id` is null takes its label. The second row with the same label on a page takes `label#2`. Off by default.
- **`SettingsWindow.Open`.** Builds and wires:
  - the Window-layer surface;
  - the window;
  - raise on press;
  - the Nav, with the inset applied, with no `+ 7f` at the call site;
  - search into `Nav.Filter` when `Search` is set;
  - the title-bar icon.
  
  The first open with no stored geometry centres `InitialFraction` of the panel once layout exists. `Tick` runs `Nav.Tick`. `Dispose` disposes the surface.

- [ ] **Step 1: Write `SectionRegions`.**
  - **`When`.** Its rows hide and show with a flag on refresh.
  - **`ToggleGroup`.** The overload's `toggle` is the switch, and its body hides when off.
  - **`Section`.** `Open = false` starts folded, and `VisibleWhen` false hides the header too.
  - **`Hook`.** A Tooltip on a plain Label shows.
  - **`LabelIds`.** Under a host with `LabelIds = true`, a change to each of two "Speed" rows on a page leaves `History.TopKey` ending `/Speed#Speed`, then `/Speed#Speed#2`. Under a host without it, the keys are unchanged from today.
  - **`SettingsWindow`.**
    - `SettingsWindow.Open` with 3 pages shows a window at 80% of the panel, centred ±2 px.
    - A press raises it.
    - Typing in its search filters the rail.
    - The content inset equals `Nav.Inset`.
    - A reopen restores the stored rect, and `HasStoredGeometry` is true.
- [ ] **Step 2: In-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`.
- [ ] **Step 3: README.** Commit, one per part:
  - `feat: add value-following regions and handles on groups and sections`;
  - `feat: take a row's id from its label when a host opts in`;
  - `feat: open a whole settings window in one call`.

### Task 13: Small conveniences

**Files:**
- Modify:
  - `Facet/Theme.cs` (`SetAccent`), `Facet/Core/Palette.cs` (`Contrast`), `Facet/Host.cs` (`RelabelSurfaces`, `DisposeSurfaces`, language normalising);
  - `Facet/Core/Words.cs` (`Primary`), `Facet/Controls.Layout.cs` (`PreviewOptions.NoteText`), `Facet/Controls.Values.cs` (`TextOptions.MaxLength`);
  - `Facet/WordsUi.cs` (a host may answer Facet's own words), `Facet/Window.cs` (the header's words through the host);
  - `tests/FacetTest.cs`, `Facet.Mod/AutoTest.Api.cs`, `README.md`, `CLAUDE.md`.

**Interfaces:**
- Produces:

```csharp
public void Theme.SetAccent(Color c);                 // Accent = Focus = c; AccentText = Palette.Contrast(c); other roles, Sizes, Looks kept; Notify()
public void Host.RelabelSurfaces();  public void Host.DisposeSurfaces();   // every surface created under this host
public Func<string> PreviewOptions.NoteText { get; set; }                 // live note, re-read on refresh; wins over Note
public int TextOptions.MaxLength { get; set; }                            // 0 = none; longer input is cut before the bind sees it
internal static float[] Palette.Contrast(float r, float g, float b);      // the AccentText FromAccent derives
internal static string Words.Primary(string tag);                         // BCP-47 primary subtag, lower-case
```

- The host's language read goes through `Words.Primary` before Facet's font fallback and own table look it up.
- **The hosting mod may translate Facet's own words** (spec "Calls made after review": the hosting mod's host translates; Quartz's zh and ja players keep a translated "Mixed", "Move" or "Press a key").
  - `Words.Own(english, Host host)`, and the `OwnScope` translator, first ask `host.Translate("Facet:" + english)`.
  - A null or empty answer, or one equal to the asked key, falls back to Facet's own table. A throw is caught and falls back too.
  - The `Facet:` prefix keeps the rule that a string is translated only by its writer's table: a host answers only keys it chose to define.
  - Every Facet call to `Own(english, language)` that has a host at hand switches to the host form, the window header's Undo and Redo included.

- [ ] **Step 1: Write the failing offline test.**

```csharp
Check(Words.Primary("ko-KR") == "ko" && Words.Primary("KO_kr") == "ko" && Words.Primary("zh-Hans-CN") == "zh"
   && Words.Primary("en") == "en" && Words.Primary(null) == null && Words.Primary("") == "", "BCP-47 tags reduce to the language");
var acc = Palette.FromAccent(0.9f, 0.2f, 0.2f, 1f)[(int)Role.AccentText];
Check(string.Join(",", Palette.Contrast(0.9f, 0.2f, 0.2f)) == string.Join(",", acc), "SetAccent derives the same accent text");
```

- [ ] **Step 2: Run `./test.sh`.** Expected: FAIL. Implement. Expected: `ALL PASS`. Commit `feat: reduce BCP-47 tags and share the accent text derivation`.
- [ ] **Step 3: Write `SectionConveniences`.**
  - **`SetAccent`.** On a theme with a custom `Sizes.Radius` and a custom `Role.Panel`, it changes Accent, Focus and AccentText, keeps Panel and the radius, and re-paints an open window.
  - **`RelabelSurfaces`.** After a language change, it relabels two surfaces of one host.
  - **`DisposeSurfaces`.** Disposes both, and `Host.Named` still returns the host.
  - **Language.** A host whose language is "ko-KR" shows a Hangul label in its CJK face.
  - **`NoteText`.** Follows its Func on refresh.
  - **`MaxLength`.** With `MaxLength = 5`, typing "abcdefg" writes "abcde".
  - **Facet's words.** A host whose `Translate` maps `Facet:Mixed` to "X" and `Facet:Undo` to "Y" shows "X" in a mixed Many slider and "Y" in its window header's undo tooltip. A host whose translator returns the key it was given shows Facet's own "Mixed".
- [ ] **Step 4: In-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`.
- [ ] **Step 5: Document.** README: each part, and the `Facet:` keys a host can answer. CLAUDE.md "State and text": replace "never through a host's table" with the `Facet:` rule. Commit, one per part:
  - `feat: recolour a theme's accent in place with SetAccent`;
  - `feat: relabel and dispose every surface of a host`;
  - `feat: let a host translate Facet's own words under Facet: keys`;
  - `feat: add live preview notes and a text length limit`.

### Task 14: Consistency clean-up, consumer call sites and the final runs

**Files:**
- Modify (F):
  - `Facet/Ui.cs`, `Facet/Window.cs`, `Facet/Nav.cs`, `Facet/Nav.Compact.cs`, `Facet/Core/History.cs`, `Facet/Controls.Layout.cs`;
  - every Facet and Facet.Mod call site of the changed members (`grep -rnE '\bUi\.(Text|Muted|Caps|Btn|List)\(' Facet Facet.Mod` finds 67 today);
  - `Facet.Mod/AutoTest.cs` (:550–556: the save, `=` and restore of `History.AfterApply` become `+=` and `-=`, since an event cannot be read or assigned from outside), `Facet.Mod/AutoTest.Api.cs`, `README.md`, `CLAUDE.md`.
- Modify (P): `PrismLib.UI/Toolkit/Ui.cs` (:65, :72, :78, :95 forwarders), `Window.cs` (:54), `Nav.cs` (:81), `History.cs` (:18–21 comment only).
- Modify (Q), all in `Quartz/UI/FacetUi/`:
  - `ShellFeatures.cs` (:93, :107), `ShellRows.cs` (:80), `FacetOverlayPreview.cs` (:55), `OverlayPages/Calibration.cs` (:101);
  - `ShellPage.cs` (:19), `QuartzShell.Pages.cs` (:76, :79, and delete :77, the hand-made `Window.SetContentInset(RailWidth + 7f)`);
  - and `stubs/`.

**Interfaces:**
- Produces (each a change in place, with no duplicate overload left behind):

```csharp
public static Label Ui.Text(VisualElement parent, string text, float? size = null, Role role = Role.Text, bool own = false);
public static Label Ui.Muted(VisualElement parent, string text, bool own = false);
public static Label Ui.Caps(VisualElement parent, string text, bool own = false);
public static Button Ui.Btn(VisualElement parent, string text, Action onClick, bool own = false);
public static ListView Ui.List(VisualElement parent, Func<IList> source, Action<VisualElement, int> bind);
public event Action Window.Raised;                         // was Action OnRaise
public event Action<float> Nav.InsetChanged;               // was OnInsetChanged; every handler gets the current Inset when it is added
public event Action<bool> Nav.CompactChanged;              // was OnCompactChanged
public static event Action History.AfterApply;             // was a field; still runs after Facet's own refresh
public static int Ui.OpenWindows { get; internal set; }    // was a writable field; Surface.cs writes it (:124, :217, :317)
public sealed class Columns { public VisualElement Root { get; } public VisualElement Left { get; } public VisualElement Right { get; } }
public static Columns Controls.Columns(VisualElement parent, Action<ColumnsOptions> configure = null);   // was (parent, out right, configure) -> left
// removed: Ui.AnyWindowOpen, BlocksGameInput, PointerOverWindow, TextFocused, TickWheel, HandleEscape, ConsumeEscape (Input is their one home)
```

- **Kept as they are, with reasons for the reviewer:**
  - `Surface.EscapeHandler` stays a `Func<bool>`, because it returns a value.
  - `Controls.Card` keeps returning its body.
  - `Action`/`Danger`/`DangerButton` keep returning the `Button`: it can already be enabled and found by `Id`, so a handle would add nothing.
  - `PrismLib.UI`'s own `Window.OnRaise`, `Nav.OnInsetChanged`, `History.AfterApply` and `Ui.*` keep their signatures and now forward through `+=`.
- **The argument-order flip** is compile-checked: a string cannot convert to `VisualElement`, so every missed call site fails to build.
- **`InsetChanged` replays.** Adding a handler calls it at once with the current `Inset`, which is known from construction, so a subscriber added before the first layout (as Quartz's is) needs no hand-made first call. Later it is raised only when the inset changes, so a layout that produces the same value raises nothing.

- [ ] **Step 1: Baselines before the change.**
  - In P: `./dev.sh` with the REPOS above, then the LayoutProbe autotest as in P's CLAUDE.md "The shared layout editor". LayoutProbe is parked in `UMMMods/unused/`, so install a live copy for the run, inside the guard:

```bash
cd F && tools/rig-guard.sh wait && D0=$(tools/rig-guard.sh pre)
cd P && tools/LayoutProbe/build.sh && touch "$G/UMMMods/LayoutProbe/autotest" && open steam://rungameid/977950
# wait (as ingame.sh does) for `AUTOTEST DONE pass=N fail=0` in $G/UMMMods/LayoutProbe/probe.log; the probe quits the game itself
cd F && tools/rig-guard.sh post "$D0"   # removes UMMMods/LayoutProbe again, since pre found none
```

  - In Q: `scripts/test.sh`, then the `facet-selftest` run as plan 11 describes, under the same guard, with the runtime backup first.
  - Note both pass counts.
- [ ] **Step 2: Write `SectionCleanup`.**
  - A `Window.Raised` handler runs on a press.
  - A `Nav.InsetChanged` handler added right after `new Nav(…)`, before any layout, is called once at once with `Nav.Inset`, and not again when the first layout produces the same value. One added after layout is also called once at once.
  - `CompactChanged` reports a flip.
  - A throwing `AfterApply` subscriber is logged once, and an undo still shows the old value in the same frame.
  - `Controls.Columns(...).Right` holds the preview.
  - Expected: does not compile until Step 3.
- [ ] **Step 3: Make the Facet changes and fix every Facet and Facet.Mod call site.**
  - Run `./test.sh && ./build.sh`. Expected: both pass.
  - `grep -rnE 'Ui\.(AnyWindowOpen|BlocksGameInput|PointerOverWindow|TextFocused|TickWheel|HandleEscape|ConsumeEscape)' Facet Facet.Mod` prints nothing.
  - Commit, one per change, each with a `BREAKING CHANGE:` footer naming its members:
    - `refactor!: take the parent first in Ui's text and list helpers`;
    - `refactor!: turn Window, Nav and History hooks into events`;
    - `refactor!: make Ui.OpenWindows read-only and drop Ui's Input copies`;
    - `refactor!: return a Columns handle from Controls.Columns`.
- [ ] **Step 4: P call sites.**
  - Run `FACET_ROOT=F tools/update-facet.sh` (the Facet tree is committed now).
  - Update the forwarders listed above and the History comment.
  - `./dev.sh` with the REPOS above. Expected: builds, and the offline test passes.
  - Check `git diff` shows no public signature of PrismLib.UI changed.
  - Commit in P: `refactor: follow Facet's parent-first text helpers and hook events`.
- [ ] **Step 5: Q call sites.**
  - Run `FACET_ROOT=F tools/update-facet.sh`.
  - Update the eight lines listed above and delete `QuartzShell.Pages.cs:77`:
    - `ShellPage` takes `Columns cols = Controls.Columns(...)`;
    - `QuartzShell.Pages` uses `Nav.InsetChanged += Window.SetContentInset;` and `Nav.CompactChanged += …`; the hand-made first call at :77 and its comment go, since the replay covers it.
  - Run `tools/gen-stubs.sh` after building `stubs/Stubs.proj`. Keep only the Facet, UIElements and UnityEngine entries, and restore the known 0Harmony drift hunks from HEAD.
  - Run `scripts/test.sh`, `dotnet build stubs/Stubs.proj` and `python3 scripts/check_conventions.py`. Expected: pass, all `ok:`, zero warnings.
  - Commit the stubs and the call sites together, so every commit builds: `refactor: follow Facet's text helpers, Columns handle and Nav events`.
  - `FacetUi` is `#if !IL2CPP`, so the IL2CPP and KeyViewer flavours are untouched.
- [ ] **Step 6: Final runs.**
  - The in-game run (Global Constraints). Expected: `fail=0`, every `[perf]` line within budget.
  - The LayoutProbe autotest (the Step 1 block again) and Quartz's `facet-selftest`, each under `rig-guard`. Expected: the Step 1 pass counts and 0 failures, and no `UMMMods/LayoutProbe` left afterwards.
  - A check that fails only because a page moved gets its selector fixed, never its assertion.
- [ ] **Step 7: Docs.**
  - README: the API index of this plan as "New in 0.2 for editors".
  - CLAUDE.md: "parent first everywhere"; "notifications are events, Escape is a Func"; "`Input` is the one home of the input queries".
  - Commit in F: `docs: the editor parts and the 0.2 API conventions`.
  - Report to the controller the P and Q commits made.

---

## Self-review

- **Spec coverage.**
  - **G1 item 3**, every canvas behaviour:
    - click and additive select, marquee past 5 px, Esc clears (Tasks 4, 6);
    - snapping to items, the centre and the grid, with guides; Alt; Shift (Tasks 3, 4);
    - 8 handles, aspect and size snap (Tasks 3, 4);
    - nudge with repeat, Delete, `[` `]`, zoom 0.3–4, wheel and middle-drag pan, fit, centre (Task 6);
    - ghosts (Task 4); one step per gesture (Task 4).
  - **"Calls made after review", Editor behaviour:**
    - right-click versus right-drag (Task 6);
    - the document-bound undo, bound at record time by reference, and import or switcher actions as undoable steps (Task 2, `Snapshot`, `BoundTo`, `UndoDocument`);
    - "Rebind key", Insert › Key arming capture and "Rebind keys in order" (Task 9, `BeginCapture`);
    - Topaz's mouse-button keys (Task 9, `ReadChord(…, mouse: true)`);
    - the hosting mod translating every label, Facet's own words included (Task 13).
  - **G1 items 1, 2, 4 and 5:**
    - the menu bar, its right-end tools and the Layouts slot in `MenuBar.Left` (Task 5);
    - the strip with groups, add, rename, delete-with-confirm and reorder (Task 8);
    - the inspector with Mixed and capture (Tasks 7, 9);
    - the status line (Task 8).
  - **G2:** the card grid, its active mark, click, double-click, menu, rename and add card (Task 9).
  - **G5:**
    - #1 (Tasks 3, 4, 6); #2 (Task 7); #3 (Task 2); #4–#6 (Task 11); #7 (Tasks 7, 12); #8 and #9 (Task 12);
    - #10 in scope (Tasks 5, 8, 9);
    - #11 (Task 10); #12 (Task 13); #13 (Task 14).
  - **Anti-goals:** the 108-item budget (Task 6); first open (Task 9).
  - **Not here, per the spec's "Pages and order":** image card grid, search-bound list, dual range, scroll-end hook and mask tiles.
- **Rulings made while planning** (the spec leaves exact API shapes to the builder):
  - The argument order flips in place, with no duplicate overloads.
  - A stale step is skipped, not dropped, and undo moves on to the next live step; a step whose document returns is live again.
  - A document binding is a `Func<bool>` from `History.BoundTo`, not a second `Step` overload, so `Step(label, key, null)` stays unambiguous.
  - A null history key never coalesces.
  - The host polls the canvas keys before the menu shortcuts and skips the shortcuts when the canvas acted.
  - There is no `Inspector<T>` class: `Controls.Live` plus `Tabs.Pages` cover it.
  - Toggles show Mixed as indeterminate.
  - Only `Columns` gets a handle.
  - `ingame.sh` no longer quits any game.
  - The canvas keeps the grid step that grows finer as you zoom in (`round(5 / zoom)`). Shift's axis latch compares magnitudes.
- **Types.** These names are the same in every task that uses them: `UndoDocument`, `History.BoundTo`, `Undoable`, `Input.Gesture`, `MenuItem`, `Menus.HandleKeys(owner, …)`, `CanvasOptions<T>.Menu`/`Delete`/`ZOrder`, `Canvas<T>.SelectionVersion`/`DeleteSelection`/`StepZ`, `Bind<T>.Mixed`, `Bind<T>.SetRecorded(…, applied)`, `Columns`, `StatusLine`, `Reorder<T>`, `CardGrid<T>`, `Input.ChordCancel`, `GalleryBox`.
