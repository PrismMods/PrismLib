# Quartz's remaining settings pages (plan 16) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** These pages draw in Quartz's new menu with exact classic parity:
- every form page left in the classic menu: Visuals, Gameplay, Tweaks, Editor and TUF settings (22 page keys);
- the Updates and Font sections of Settings.

Parity covers labels, ranges, live apply, saving, search hits, Korean, and the right-click hotkeys on toggles and feature switches. Judgement choices are coloured tiles. Facet gains the two parts only these pages need: a mask tile grid and a dual-range slider.

**Architecture:**
- **Facet first.** On `facet-0.2`, Facet gains `Controls.MaskTiles` (a tile grid over the bits of an `int`) and `Controls.Range` (two thumbs over a `Vector2`). Each has a BCL rule file under `Facet/Core/` tested offline, plus a Gallery autotest section. The image card grid, the search-bound list and the scroll-end hook are plan 17's.
- **Plan 11's moved-page pattern.**
  - Each page is a builder in a category folder under `Quartz/UI/FacetUi/` (`VisualsPages/`, `GameplayPages/`, `TweaksPages/`, `EditorPages/`, `TufPages/`). It registers in `QuartzShell.Moved`, which plan 14 keeps in `QuartzShell.Pages.cs` behind the `QuartzShell` facade.
  - Each builder frames its page with `ShellPage.Feature`, which plan 14 routes to `QuartzShell.FeatureFrame`.
  - Rows are `ShellRows` helpers whose Ids are the classic Lang keys, so search and the self-tests find them by the same names as the classic page's.
- **Shared row helpers.** One new partial, `ShellRows.Forms.cs`, carries the rows several pages need:
  - hotkeys factored out of `Toggle`;
  - the header-switch hotkey;
  - sliders that save on release;
  - a capture button, a single key and a modifier+key chord;
  - a file pick row;
  - list item keys and undo documents.

  `JudgementTiles` maps hit kinds to the judgement colours. `PageRules` holds the BCL rules, which are tested in `Quartz.Tests`.
- **Settings.** Two partials of `ShellSettings` add the Font, Settings Window Font and Updates cards. `QuartzShell.LeftClassic` and the classic-link card go. The classic Settings page itself is untouched.
- **A new self-test marker.** `facet-pages-selftest` runs one section per category in its own launch. It checks, page by page:
  - the rows against the classic page's own search rows;
  - shown and hidden rows;
  - a value written here reaching the setting and its file;
  - the classic page seeing it;
  - hotkeys, search hits and Korean text.

  `facet-selftest` keeps its PASS list, except for the ten checks whose subject this plan moves; eight of them get a replacement under a new name (Tasks 5, 7 and 10 list them).

**Tech Stack:**
- Facet: `netstandard2.1`, `dotnet build`; `mcs` + `mono` for `./test.sh`; the Gallery autotest through `tools/ingame.sh`.
- Quartz: SDK csproj, C# 12, `dotnet build`, CI stubs, `scripts/test.sh` (`Quartz.Tests`).
- The rig: macOS with MelonLoader + UMMBridge.

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read:
- G4;
- G5 item 10 (mask tile grid, dual-range slider);
- "Anti-goals";
- "Constraints": "Licences" and "Quartz Lang: en-US + ko-KR, Korean in -요";
- "Calls made after review" › "Pages and order".

Also read:
- the earlier suite spec, `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-07-prism-suite-ui-design.md`: "Decided" items 3 (the hotkey keeps the old flow), 5 (judgement choices as coloured tiles) and 6 (a preview pane for every on-screen feature);
- plan 11 (`2026-11-07-11-quartz-overlay-pages.md`) for the moved-page pattern;
- plans 12 and 14 (`2026-11-13-12-facet-key-viewer-parts.md`, `2026-11-13-14-shared-suite-shell.md`) for the APIs consumed below.

**Inventory:** `2026-11-13-16-quartz-settings-pages/inventory.md` beside this file. It lists every classic row of every page here (Lang key, field, callback, visibility, classic id, control, range, live apply), the judgement colours, the keys this plan adds (its section 0.5), and the settings left without UI. Each page task builds from its section of the inventory. Where this plan and the inventory differ, this plan's rulings win.

**Paths:**
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (branch `facet-0.2`; Tasks 2–3);
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`; Task 3's Facet refresh only);
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`; Tasks 3–11);
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`;
- **D** = `$G/UserData/Quartz`;
- **B** = `$HOME/Prism-plan16-baseline` (Task 1 creates it).

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

## What earlier plans give this one

Plans 12–14 execute before this plan, and plan 15 may land before it too. Task 1 stops with NEEDS_CONTEXT if any member below is missing at HEAD. This plan uses these signatures exactly:

```csharp
// Facet (plan 12)
public static VisualElement Controls.Repeat<T>(VisualElement parent, Func<IReadOnlyList<T>> items, Func<T, string> key, Action<VisualElement, T> build);
public static VisualElement Controls.Live(VisualElement parent, Func<object> key, Action<VisualElement> build);
public static VisualElement Controls.When(VisualElement parent, Func<bool> shown);
public static void Controls.Hook(VisualElement e, Action<ControlOptions> configure);
public static void Controls.AfterChange(VisualElement container, Action after);
public static VisualElement Controls.Section(VisualElement parent, string title, Action<SectionOptions> configure);   // SectionOptions.Open
public static Control<T> Controls.Dropdown<T>(VisualElement parent, string label, Bind<T> bind, IList<T> values, Func<T, string> text, Action<DropdownOptions<T>> configure = null);   // DropdownOptions<T>.ItemFace
public static Control<string> Controls.Info(VisualElement parent, string label, Func<string> value, Action<InfoOptions> configure = null);   // InfoOptions.Tone
public static StatusLine Controls.Status(VisualElement parent);   // Show(Func<string>, Role), Clear()
public static Popup Popup.Confirm(VisualElement owner, string title, string body, Action<bool> done, Action<ConfirmOptions> configure = null);
public static IDisposable Ui.Every(VisualElement e, int ms, Action tick);            // only while attached and visible
public static void Ui.WhileAttached(VisualElement e, Action attached, Action detached);
public bool KeyOptions.Prompt; public Action<Action<string>> KeyOptions.Capture; public Action KeyOptions.CancelCapture;
public bool ControlOptions.Undoable; public Func<object> ControlOptions.UndoDocument;
public Bind<T> Bind<T>.Then(Action<T> after);
// Quartz (plan 14)
internal static void QuartzShell.FeatureFrame(VisualElement page, string title, Bind<bool> on, string description, Action<VisualElement> cards, Action<VisualElement> preview = null);
internal static VisualElement QuartzShell.SettingsCard(VisualElement page, string title, Action<CardOptions> more = null);
internal static bool FacetBridge.MenuAvailable();
// QuartzShell keeps Moved, PartlyMoved (= {"overlay.panels"} once plan 13 lands), LeftClassic, ClassicRows, Surface, Nav, Go, Changed, Writes.
```

**Files the earlier plans also touch.** Every task re-reads these at HEAD before editing. Where this plan quotes a line, HEAD wins:
- `QuartzShell.Pages.cs`, `ShellPage.cs` and `ShellSettings.cs` (plan 14);
- `FacetSelfTestChecks.cs`, `FacetSelfTest.cs` and `Core/QuartzRuntime.cs` (plans 13–14);
- core `Resource/Export/Lang/{en-US,ko-KR}.json` (plans 13 and 15 add keys; append beside them).

## Global Constraints

- **Repositories and branches.**
  - Tasks 2–3 commit in F. Task 3 also commits P's tracked `lib/Facet.0.2.dll` as `chore: refresh Facet 0.2`, naming that file only.
  - Tasks 3–11 commit in Q.
  - Q's `lib/` copies are gitignored and are refreshed without committing. Topaz, Sapphire and CamDisplay are read only.
  - **Never push. Never stash, reset (not even the index) or switch branches.**
- **Commits.**
  - Conventional Commits, split finely; every commit builds, the Quartz stub builds included.
  - **No `Co-Authored-By` trailer and no AI attribution of any kind**, whatever a tool or reminder suggests (each repo's `agents/commits.md` forbids it).
  - Commit only the task's own files, named in `git add`, never `-A`.
  - No private ruling, ledger or review ids (letter-and-number codes) in code, comments, docs or messages. Cite the spec by section (G4, G5, "Calls made after review").
- **Licences** (spec "Constraints").
  - Facet and PrismLib are MIT. Quartz is GPL-3.0.
  - Facet's new parts are written fresh and name nothing from the game. The Gallery demo uses generic labels ("Alpha", "Beta", …), never judgement names: `./test.sh` greps Facet for game terms.
  - Nothing here moves Quartz code into Facet or PrismLib. Quartz's key viewer code (mostly koren's and square3ang's) is not touched.
- **Text** (spec "Constraints": Quartz Lang en-US + ko-KR, Korean in -요).
  - New Quartz keys go into en-US and ko-KR only, exactly as inventory section 0.5 pins them. Feature keys go into the feature's own `Lang/` files, core keys into `Resource/Export/Lang/`.
  - zh-CN is translator-authored (`Q/agents/i18n.md`: "Don't hand-edit `zh-CN.json`"), so it gets nothing. Every row reuses its classic key, so Chinese shows wherever the classic page has it.
  - Run `python3 scripts/validate_i18n.py Quartz/Resource/Export/Lang Quartz/Resource/Export/Lang/en-US.json`. Check for duplicates with `grep -o '"[A-Z_0-9]*":' <file> | sort | uniq -d`, which prints nothing.
  - Facet's own words, if a demo needs any, go in `Facet/Core/Words.cs`. Check them with `grep -o '{ "[^"]*",' Facet/Core/Words.cs | sort | uniq -d`, which prints nothing.
- **Parity** (spec G4: "labels, ranges, live apply, search, Korean").
  - A row's Id is its classic Lang key (inventory section 0.2). The two exceptions:
    - a row inside a list item is `<KEY>#<n>`, with n its 1-based position;
    - a second row with the same key on one page is `<KEY>#2`.
  - Ranges, formats, rounding, defaults and visibility are the inventory's.
  - **Live apply.**
    - "per-frame" means the row's apply runs on every write.
    - "release" means the apply and the save run once per committed change, and per undo or redo (`ShellRows.ReleaseSlider`).
    - Colour rows save on every write, as plan 11's do (`ShellRows.Colour`).
  - Every classic toggle with an id keeps its right-click hotkey through `classicId`. Each moved feature page's header switch shares the classic Features page's `feature_<id>` hotkey (Task 4).
  - **No page here is partly moved.** `PartlyMoved` stays `{"overlay.panels"}`. Settings becomes fully moved: `LeftClassic` and its branch are deleted (Task 10).
  - **A page builds without side effects.** The search index builds moved pages into a detached element. A builder therefore never writes a setting, starts a scan or a poll, or subscribes to an event at build. Subscriptions and polls go through `Ui.WhileAttached` or `Ui.Every`.
    - A builder first calls its feature's `EnsureConf()`, as every classic page does (`PageRestriction.cs:14`). `EnsureConf` loads; it never saves.
    - `PageRestriction.cs:17`'s write on build is not copied. The classic page is still built for every search index, so Task 7 also replaces that write with a local in the classic page.
- **The classic menu does not change** (spec "Anti-goals": it must not break).
  - `git -C Q diff --stat "$(cat $B/classic-base)" -- 'Quartz/Features/*/Page*.cs' Quartz/Features/Tuf/TufSettingsUI.cs Quartz/UI/Factory/ Quartz/UI/Generator/ ':!Quartz/Features/Restriction/PageRestriction.cs'` prints nothing after every Quartz task.
  - `git -C Q diff "$(cat $B/classic-base)" -- Quartz/Features/Restriction/PageRestriction.cs` prints nothing before Task 7, and from Task 7 on only that task's fix.
  - `UpdateToast.OpenSettings` (`Q/Quartz/UI/UpdateToast.cs:313-321`) keeps opening the classic Settings page. The baseline check `SettingsFromToast` pins this.
- **Quartz conventions.**
  - Files ≤ 500 lines. No silent catch: a log line, then `Diag.Ignore(e)` where it continues.
  - Namespace = folder. Every `FacetUi` file sits under `#if !IL2CPP`.
  - The IL2CPP configs and the KeyViewer flavour still build. No file here names a PrismLib.UI type.
  - Outside `Quartz/UI/FacetUi/`, Facet is reached only through `FacetBridge`. The exception is `PracticeOverlay`'s preview registration, which uses `OverlayPreview` as Combo's does.
- **CI stubs.**
  - Build `stubs/Stubs.proj`, then run `tools/gen-stubs.sh`.
  - Commit only the Facet entries, and restore the known 0Harmony drift hunks from HEAD.
  - `chore: regenerate stubs for Facet 0.2's mask tiles and range` comes before the code that needs it.
- **Checks per Quartz task.** All must pass:
  - `scripts/test.sh`;
  - `python3 scripts/check_conventions.py` (every line `ok:`);
  - the four CI build lines (`.github/workflows/ci.yml`, each with `-p:UseStubs=true -p:GamePath= -p:GameData=`), with zero warnings;
  - the i18n validator, exit 0;
  - the classic-unchanged guard.

  Tasks 4 and 11 add `dotnet build Quartz/Quartz.csproj -c Release_IL2CPP -p:AutoInstall=false`.
- **Checks per Facet task.**
  - `./test.sh` ends `ALL PASS` with every grep guard passing. The guards cover literal colours outside Paint, the pickers and `Controls.Tiles.cs`; UI Toolkit event types in public signatures; and game terms.
  - The Gallery autotest ends `AUTOTEST DONE pass=N fail=0`.
- **Performance** (spec "Anti-goals").
  - The new menu's first open stays ≤ **50 ms** after warm-up (`[perf] new menu first open`, run C).
  - The closed tick stays ≤ **2 µs**.
  - Each moved page's first build is logged as `INFO [perf] page <key> first build: N ms`, informational only.
- **Self-test parity.**
  - After every Quartz task, `facet-selftest` (run A) gives Task 1's sorted PASS list exactly, with two exceptions: the checks the task's own "Replaced checks" step names are gone, and their replacements are present. A plain `diff` shows only those lines.
  - `fail=0`, and every `[perf]` budget holds.
  - `prism-selftest` and `facet-level-selftest` are compared in Tasks 1 and 11 only.
  - `facet-pages-selftest` is new: `fail=0`, and its PASS count only grows from task to task.
  - A baseline check is never loosened. One whose subject this plan moves is replaced in the same task, under a new name.
- **The rig** (every in-game step; plans 12 and 14 hold too).
  - One game at a time.
  - **Agents never quit any game.** The probes and self-tests quit the game themselves. A launch with no `DONE` within 5 minutes returns NEEDS_CONTEXT with the pid from `pgrep -x ADanceOfFireAndIce`.
  - Start with `F/tools/rig-guard.sh wait`, which refuses a locked screen and waits for the player's own game to exit.
  - Press Screen Time's "Ignore Limit". In a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only.
  - `rig-guard.sh pre`/`post` back up and restore PrismLib's `settings.txt` and every settings file at depth ≤ 2 by md5, keeping the play stats: Quartz `KeyViewerLayout.json` counts, `PlayCount.json`, `CalibrationTimings.json` and Topaz `keycounts.txt`.
  - The run block below also snapshots every settings file under D at any depth.
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door the self-tests use (`OnPage`'s restore; `FeatureService.SetEnabledForRun`).
  - A self-test never presses Check for updates, never changes the update channel (`$D/Runtime/update.json` is outside every backup), and never imports, renames or deletes a font. It never picks, opens or resets a folder or file.
  - `dev.sh` always gets an explicit `REPOS`.
  - Back up Quartz's runtime store before every AutoInstall build.

**The Facet in-game run** (Tasks 2–3), foreground, 400000 ms timeout:

```bash
cd F && ./test.sh && ./build.sh
cd P && FACET_ROOT=F FORCE=1 tools/update-facet.sh && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && scripts/build.sh Debug ML
cd F && tools/ingame.sh
```

**The Quartz self-test run** (Tasks 1, 4–11). `M` is one of `facet-selftest`, `prism-selftest`, `facet-level-selftest` or `facet-pages-selftest`, one marker per launch. `<run>` is A or C.

```bash
cd F && tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre)
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && DEV=1 tools/update-prismlib.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && scripts/build.sh Debug ML
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
# Every settings file under D at any depth, play stats excepted: the guard's own copy stops at depth 2.
KEEP='KeyViewerLayout.json|PlayCount.json|CalibrationTimings.json|layout.json|keycounts.txt'
snap() { (cd "$D" && find . -path ./Runtime -prune -o -type f \( -name '*.json' -o -name '*.xml' -o -name '*.txt' \) -print \
  | grep -Ev "/($KEEP)\$" | sort | while IFS= read -r f; do md5 -r "$f"; done); }
snap > "$B/<run>-$M.files.before"
cut -d' ' -f2- "$B/<run>-$M.files.before" | tar -czf "$B/<run>-$M.files.tgz" -C "$D" -T -
# run C: the move-aside goes here (plan 14's "Runs")
if [ "$M" = facet-level-selftest ]; then mkdir -p "$B/save" && cp -p "$G/User/data.sav" "$G/User/data.sav.old" "$B/save/"; fi
rm -f "$D/$M.log"; touch "$D/$M"; open steam://rungameid/977950
# poll every 10 s, up to 5 min, for DONE in "$D/$M.log"; the self-test quits the game itself
grep -E '^(MODE|FAIL|INFO|DONE)' "$D/$M.log"; rm -f "$D/$M"
grep '^PASS ' "$D/$M.log" | sed 's/ - .*//' | sort > "$B/<run>-$M.pass.now"
# once `pgrep -x ADanceOfFireAndIce` finds nothing (the game saves on quit):
if [ "$M" = facet-level-selftest ]; then cp -p "$B/save/data.sav" "$B/save/data.sav.old" "$G/User/" \
  && cmp "$B/save/data.sav" "$G/User/data.sav" && cmp "$B/save/data.sav.old" "$G/User/data.sav.old"; fi
# run C: put everything back here and compare md5s
cd F && tools/rig-guard.sh post "$GUARD"
snap > "$B/<run>-$M.files.after"; diff "$B/<run>-$M.files.before" "$B/<run>-$M.files.after"   # expected: nothing
```

If the last `diff` prints anything:
- extract each changed or deleted file from the `.tgz` back into D;
- move each new file into `$B/created-<run>-$M/`;
- report every path. The step fails, because a self-test must leave no file behind.

**Runs** (plan 14's definitions):
- **A** is the rig as it is.
- **C** is Quartz alone. Record `md5 -r` of every file first, then move into `$B/aside-C/` whichever of these exists:
  - `$G/Mods/CamDisplay.dll`, `$G/Mods/PrismLib/`;
  - `$G/UMMMods/{Topaz,Sapphire,LayoutProbe,Facet,PrismLib}`;
  - `$G/UserLibs/{PrismLib.UI.dll,Facet.0.1.dll,Facet.0.2.dll}`.

  After the run, remove the `Mods/PrismLib/` the bundle created, move everything back and compare md5s.

## Review Focus

1. **A page built for the search index does no work.**
   - The index builds every moved page into a detached element on each rebuild.
   - Restriction holding mode 2 without XPerfect must stay 2 on disk.
   - TUF settings must not measure the library.
   - AutoDeafen must not start its 0.25 s poll.
   - No page may subscribe to `KeyLimiter.Changed`, `UpdateService.OnChanged` or `service.Changed`.

   Pinned in Task 4: `ThrowawayBuilds` covers every page as it lands, with the checks `every form page builds detached without changing a setting in memory or on disk ({count})`, `… without subscribing to an event` and `… without measuring the TUF library`. AutoDeafen's poll is a `Ui.Every`, which plan 12 pins as running only while attached and visible. Task 7 adds the stored-mode-2 case (`gameplay.judgement: a stored X-Perfect-only mode without XPerfect …`).
2. **Undo after a list item went away.**
   - Change a Restriction section's range or a Practice binding's pitch, then remove that item, or remove an earlier one so it moves up, then press Ctrl+Z.
   - The step must never write into the item now at that position. A step on a removed item is skipped.
   - The titles renumber ("Section 1" again).

   Pinned in Task 7 (`… undo after a removal never writes into another item`).
3. **XPerfect present or absent.** Absent, Hide Judgements shows 12 tiles, and bit 12 keeps its stored value through All and None. Present, Perfect gives way to X/+/− Perfect, and bit 3 is kept. All, then None, then Ctrl+Z gives back the All state, not the original. Pinned in Task 2 (offline `WithAll`, and `MaskTiles: All then None undo one at a time`) and Task 5 (the bits outside the shown tiles survive All and None in game).
4. **The practice readout after its preview.** Leaving the Practice page, or closing the menu, puts the on-screen readout back to `ShouldShow()`: hidden in the menu while "Only While Playing" is on. Nothing stays on the preview layer. Pinned in Task 7 (`gameplay.practice: leaving the page puts the readout back to its own rule`).
5. **A key capture running when the player leaves.** The page might be KeyLimiter's Add/Remove, a Practice key or AutoDeafen's key. Closing the menu, switching page or pressing Escape ends the capture; `KeyLimiter.IsCapturing` and `KeyCaptureService.IsCapturing` are both false. A later key press changes no setting. Hiding the menu detaches nothing (`Surface.Visible = false` only sets `display`), so the capture rows also end on `Surface.Hidden` (Task 4). Pinned in Task 7 (`gameplay.keylimiter: leaving the page during a capture ends it`, `… Escape during a capture ends it`, `gameplay.practice PRACTICE_KEY#n: closing the menu during a capture ends it …`) and Task 6 (the same as the first for `AD_KEY`).

---

## File structure

```
F/Facet/Core/MaskMath.cs  F/Facet/Core/RangeMath.cs                         new       BCL rules               Tasks 2, 3
F/Facet/Controls.Tiles.cs                                                    modified  MaskTiles               Task 2
F/Facet/Controls.Range.cs                                                    new       Range                   Task 3
F/Facet.Mod/AutoTest.Forms.cs  GalleryForms.cs                               new       sections, demos         Tasks 2, 3
F/Facet.Mod/AutoTest.cs  GalleryParts.cs  F/tests/FacetTest.cs  F/README.md  modified                          Tasks 2, 3
P/lib/Facet.0.2.dll   Q/stubs/                                               modified  refresh, stubs          Task 3
Q/Quartz/UI/FacetUi/ShellRows.cs                                             modified  partial, Text, Info     Task 4
Q/Quartz/UI/FacetUi/ShellRows.Forms.cs                                       new       shared form rows        Task 4
Q/Quartz/UI/FacetUi/JudgementTiles.cs  PageRules.cs                          new                               Task 4
Q/Quartz.Tests/UI/PageRulesTests.cs  Quartz.Tests.csproj  Program.cs        new/modified                      Task 4
Q/Quartz/UI/FacetUi/ShellPage.cs                                             modified  header hotkey           Task 4
Q/Quartz/Features/Judgement/JudgementOverlay.cs                              modified  XColor internal         Task 4
Q/Quartz/UI/FacetUi/FacetSelfTest.cs  Q/Quartz/Core/QuartzRuntime.cs        modified  new marker              Task 4
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.FormPages.cs                         new       helpers, entry          Task 4
Q/Quartz/UI/FacetUi/VisualsPages/*Page.cs (6)  FacetSelfTestChecks.VisualsPages.cs                             Task 5
Q/Quartz/UI/FacetUi/GameplayPages/{Chatter,Countdown,DeathLimit,AutoDeafen}Page.cs  …GameplayForms.cs        Task 6
Q/Quartz/UI/FacetUi/GameplayPages/{KeyLimiter,Restriction,Practice}Page.cs  …GameplayLists.cs                 Task 7
Q/Quartz/Features/Practice/PracticeOverlay.cs                                modified  preview, ShouldShow     Task 7
Q/Quartz/Features/Restriction/PageRestriction.cs                             modified  no write on build       Task 7
Q/Quartz/UI/FacetUi/TweaksPages/*Page.cs (4)  EditorPages/EditorPage.cs  …TweaksEditor.cs                     Task 8
Q/Quartz/UI/FacetUi/TufPages/TufSettingsPage.cs  …TufSettings.cs                                               Task 9
Q/Quartz/UI/FacetUi/ShellSettings.Font.cs  ShellSettings.Updates.cs  …SettingsUpdatesFont.cs   new              Task 10
Q/Quartz/UI/FacetUi/ShellSettings.cs  QuartzShell.Pages.cs                   modified                          Tasks 5–10
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.{Shell,Search,Pages,Settings}.cs     modified  replaced checks         Tasks 5, 7, 10
Q/Quartz/Features/*/Lang/{en-US,ko-KR}.json  Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json   modified        Tasks 4–10
Q/agents/project.md                                                          modified                          Task 11
```

(`…X.cs` is `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.X.cs`.)

**API index:**

| Area | API | Task |
|---|---|---|
| Facet | `Controls.MaskTiles`, `MaskTiles` (`Root`, `Tiles`, `SetAll`), `MaskTile`, `MaskTilesOptions`; internal `MaskMath` | 2 |
| Facet | `Controls.Range`, `RangeOptions`; internal `RangeMath` | 3 |
| Quartz rows | `ShellRows.Hotkeys`, `HeaderHotkey`, `ReleaseSlider`, `CaptureButton`, `Key`, `Chord`, `FilePick`, `ItemKey`, `ItemDocument`; `Text` (limit ≤ 0 = none), `Info` (+ tone) | 4 |
| Quartz | `JudgementTiles.Row`, `Colour`, `Grid`; `PageRules.RestrictModes`, `ShownMode`, `DeafenModes`, `SplitChord`; `JudgementOverlay.XColor` (internal) | 4 |
| Self-test | marker `facet-pages-selftest`, `FacetSelfTest.Pages`, `FacetSelfTestChecks.FormPages` and its helpers | 4 |
| Pages | `VisualsPages.*Page.Build`, `GameplayPages.*Page.Build`, `TweaksPages.*Page.Build`, `EditorPages.EditorPage.{TileReadout,Bga,FlipRotate,DecoPreview}`, `TufPages.TufSettingsPage.Build` | 5–9 |
| Settings | `ShellSettings.FontCards`, `ShellSettings.UpdatesCard` | 10 |

Two of these were added because no earlier plan has them: `Controls.MaskTiles` and `Controls.Range`, which are G4's own parts, plus `TooltipText` support on `Controls.Hook` (Task 2) if plan 12's `Hook` lacks it.

---

### Task 1: Baselines

**Files:**
- None in a repository. The task writes `$B/` only.

**Interfaces:**
- Produces:
  - `$B/heads.txt`;
  - `$B/classic-base`, Q's HEAD, which the classic-unchanged guard diffs against;
  - `$B/A-facet-selftest.pass`, `$B/A-prism-selftest.pass`, `$B/A-facet-level-selftest.pass` and `$B/C-facet-selftest.pass`;
  - `$B/done.txt`, with every `DONE` line and every `[perf]` line.

- [ ] **Step 1: Record heads and check the earlier plans landed.**
  - `mkdir -p "$B"`. Then write `echo "F $(git -C F rev-parse HEAD)" …` for F, P and Q into `$B/heads.txt`, and `git -C Q rev-parse HEAD > "$B/classic-base"`.
  - Grep for each member in "What earlier plans give this one": the Facet ones in `F/Facet/*.cs`, the Quartz ones in `Q/Quartz/UI/FacetUi/*.cs`.
  - Check that `PartlyMoved` no longer holds `"overlay.keyviewer"`.
  - Any miss returns NEEDS_CONTEXT naming the missing members.
- [ ] **Step 2: Offline baselines.** Run `cd F && ./test.sh` (expect `ALL PASS`), then `cd Q && scripts/test.sh` and `python3 scripts/check_conventions.py` (expect pass and all `ok:`).
- [ ] **Step 3: In-game baselines.**
  - Run A with each of `facet-selftest`, `prism-selftest` and `facet-level-selftest`, then run C with `facet-selftest`.
  - Rename each `.pass.now` to `$B/<run>-<marker>.pass`.
  - Append the `DONE` and `[perf]` lines to `$B/done.txt`.
  - Expected: every run ends `fail=0`. A FAIL here is a pre-existing failure: return NEEDS_CONTEXT with its lines, because the parity rule needs a green baseline.

---

### Task 2: Facet mask tile grid

**Files:**
- Create:
  - `F/Facet/Core/MaskMath.cs`;
  - `F/Facet.Mod/AutoTest.Forms.cs`, a partial of the autotest class (`AutoTest.Parts.cs` is past 1300 lines);
  - `F/Facet.Mod/GalleryForms.cs`, the "Forms" Gallery page.
- Modify:
  - `F/Facet/Controls.Tiles.cs`;
  - `F/Facet.Mod/AutoTest.cs` (register `SectionMaskTiles` right after `SectionTiles`);
  - `F/Facet.Mod/GalleryParts.cs` (add the Forms page to the Gallery's nav);
  - `F/tests/FacetTest.cs`;
  - `F/README.md`;
  - Facet's `Controls.Hook` file, only if Step 6 finds `TooltipText` unhandled.

**Interfaces:**
- Produces:

```csharp
// Facet/Core/MaskMath.cs (BCL)
internal static class MaskMath {
    internal static int With(int mask, int bit, bool on);
    internal static int WithAll(int mask, IList<int> bits, bool on);   // only the listed bits change
    internal static bool AllOn(int mask, IList<int> bits);
}
// Facet/Controls.Tiles.cs
public sealed class MaskTile {
    public MaskTile(string label, int bit, Action<TileOptions> configure = null);
    public string Label { get; } public int Bit { get; } public Action<TileOptions> Configure { get; }
}
public sealed class MaskTilesOptions : ControlOptions { public int Columns { get; set; } = 4; }
public sealed class MaskTiles {
    public VisualElement Root { get; }                    // the Tiles grid
    public IReadOnlyList<Control<bool>> Tiles { get; }    // in the order given
    public void SetAll(bool on);                          // one write, one History step; nothing when nothing changes
}
public static MaskTiles Controls.MaskTiles(VisualElement parent, Bind<int> mask, IList<MaskTile> tiles, Action<MaskTilesOptions> configure = null);
```

- **Behaviour.**
  - The grid is `Controls.Tiles` with `Columns`. Each entry is `Controls.Tile(grid, label, bit bind, configure)`, where the bit bind reads `(mask.Get() >> bit & 1) != 0` and writes `MaskMath.With(mask.Get(), bit, v)`. The Tile default `Switch = true` is kept, so each tile has its track `<Id>-input` and Quartz's hotkey and value checks read it as they read any switch.
  - A click flips one bit as one History step, through the Tile's own `Tracked`.
  - `SetAll` writes `MaskMath.WithAll` once and records `History.Record(label, key, undo, redo)`. The label is the grid's Id, or "Tiles" without one. The key is `<Id>#all#<counter>`, so two quick calls stay two steps. It records nothing when the mask is unchanged.
  - Bits not listed never change.
  - The grid's `ControlOptions` (Id, VisibleWhen, EnabledWhen, Tooltip, ContextMenu) act on the whole grid, as `TilesOptions`' do.

- [ ] **Step 1: Write the failing offline test** in `tests/FacetTest.cs`:

```csharp
Check(MaskMath.With(0b1010, 0, true) == 0b1011, "MaskMath.With sets a bit");
Check(MaskMath.With(0b1010, 1, false) == 0b1000, "MaskMath.With clears a bit");
Check(MaskMath.With(1 << 12, 3, true) == (1 << 12 | 1 << 3), "MaskMath.With leaves the other bits");
Check(MaskMath.WithAll(1 << 12 | 1 << 20, new[] { 0, 1, 2 }, true) == (1 << 12 | 1 << 20 | 7), "WithAll on sets the listed bits only");
Check(MaskMath.WithAll(-1, new[] { 0, 31 }, false) == (-1 & ~1 & ~(1 << 31)), "WithAll off clears the listed bits only, bit 31 too");
Check(MaskMath.WithAll(5, new int[0], true) == 5, "WithAll over no bits changes nothing");
Check(MaskMath.AllOn(7, new[] { 0, 1, 2 }) && !MaskMath.AllOn(5, new[] { 0, 1, 2 }), "AllOn");
```

- [ ] **Step 2: Run it.** `cd F && ./test.sh`. Expected: FAIL, `mcs` reports `MaskMath` does not exist.
- [ ] **Step 3: Implement `MaskMath`** in C# 7.3 style. `mcs` compiles `Facet/Core/*.cs`.
- [ ] **Step 4: Run `./test.sh`.** Expected: `ALL PASS`, every guard passing.
- [ ] **Step 5: Write the failing in-game section** `SectionMaskTiles` in `AutoTest.Forms.cs`.
  - It builds a grid of 5 tiles with bits 0, 1, 2, 5 and 9. Bit 2 has no colour; the others have a `TileOptions.Colour`.
  - The mask is seeded with `1 << 20 | 1 << 5`.
  - Checks, by these names:
    - `MaskTiles: one tile per entry, named by its Id, a coloured edge where a colour is given`
    - `MaskTiles: a click flips its bit alone and records one undo step`
    - `MaskTiles: undo puts the mask back, redo again`
    - `MaskTiles: SetAll(true) sets the listed bits only, bit 20 kept, as one step`
    - `MaskTiles: SetAll on a grid already all on records nothing`
    - `MaskTiles: All then None undo one at a time` (two `SetAll` calls 0.1 s apart, then two undos: the All state, then the seed)
    - `MaskTiles: every tile's label is found by search`
    - `MaskTiles: a mask changed outside shows on every tile after Surface.Refresh()`
- [ ] **Step 6: Check `Controls.Hook`.**
  - Add `Controls.Hook: TooltipText and ContextMenu work on a bare element` to the same section. It hooks a plain `Ui.Box`, hovers it, reads `tooltip`, and right-clicks it for the menu.
  - Build and run. If it fails because plan 12's `Hook` ignores `TooltipText`, add `TooltipText` to `Hook` with the same `Safe.Get` read `Control.cs:81-84` uses, as its own commit `fix: let Controls.Hook take TooltipText`.
- [ ] **Step 7: Build to see the section fail.** Run `cd F && ./build.sh`. Expected: a build error naming `MaskTiles` (the expected FAIL).
- [ ] **Step 8: Implement `Controls.MaskTiles`** in `Controls.Tiles.cs`. Its only literal colours are the consumer's `TileOptions.Colour`, which `Tile` already applies.
- [ ] **Step 9: Add the Gallery demo** in `GalleryForms.cs`: a card titled "Mask tiles" whose `CardOptions.Actions` are "All" and "None" (`SetAll`). Use generic tile labels "Alpha" to "Echo".
- [ ] **Step 10: Run the Facet in-game run.** Expected: `AUTOTEST DONE pass=N fail=0`, with N = the baseline plus the new checks.
- [ ] **Step 11: README.** Under the parts list, describe `MaskTiles` in two sentences: what it binds, and that SetAll is one step.
- [ ] **Step 12: Commit (F).**
  - `feat: add mask tile grids with Controls.MaskTiles` (MaskMath, Tiles, tests, AutoTest.Forms, Gallery);
  - `docs: describe mask tile grids`.

---

### Task 3: Facet dual-range slider; refresh P and Q

**Files:**
- Create: `F/Facet/Core/RangeMath.cs`, `F/Facet/Controls.Range.cs`.
- Modify:
  - `F/Facet.Mod/AutoTest.Forms.cs` and `AutoTest.cs` (`SectionRange` after `SectionMaskTiles`);
  - `F/Facet.Mod/GalleryForms.cs`;
  - `F/tests/FacetTest.cs`;
  - `F/README.md`;
  - `P/lib/Facet.0.2.dll`;
  - `Q/stubs/`.

**Interfaces:**
- Produces:

```csharp
// Facet/Core/RangeMath.cs (BCL)
internal static class RangeMath {
    internal static float Snap(float v, float min, float max, float step);   // clamp to [min, max]; step > 0 rounds to min + k·step
    internal static void Move(ref float lo, ref float hi, bool high, float v, float min, float max, float step);   // one end to Snap(v); passing the other pushes it along
    internal static void Shown(float x, float y, out float lo, out float hi);  // a stored x > y shows swapped
}
// Facet/Controls.Range.cs
public sealed class RangeOptions : Options<Vector2> {
    public float Min { get; set; } = 0f; public float Max { get; set; } = 1f; public float Step { get; set; }
    public string Format { get; set; } = "0.##"; public string HighId { get; set; }   // HighId defaults to highLabel; Id to lowLabel
}
public static Control<Vector2> Controls.Range(VisualElement parent, string lowLabel, string highLabel, Bind<Vector2> range, Action<RangeOptions> configure = null);
```

- **Behaviour.**
  - **Layout.** One row with the low label, a number field named `<Id>-input`, a track, a number field named `<HighId>-input`, and the high label.
    - The track has two thumbs and an `Accent` span between them, painted by role.
    - Thumbs and drags go through `Ui.Pointer`, so no event type is public.
    - The row's root is named `<Id>`, so `page.Q(name: k) ?? page.Q(name: k + "-input")` finds both labels' keys.
  - **Values.**
    - x ≤ y always. A thumb or a typed value passing the other end pushes it to the same value.
    - Values snap to `Step` from `Min` and clamp.
    - A bind whose x > y shows swapped and writes nothing until the user changes it.
  - **History and search.** One History step per drag and per typed commit. Both labels are noted for search. `Default` resets as `Slider`'s default does.
- **Consumers:**
  - Countdown's tempo pair (Task 6). Its classic cross-clamp on release becomes the live push.
  - Restriction's section start and end (Task 7).

- [ ] **Step 1: Write the failing offline test:**

```csharp
Check(Math.Abs(RangeMath.Snap(37.26f, 0f, 100f, 0.1f) - 37.3f) < 1e-4, "Snap rounds to the step");
Check(RangeMath.Snap(-5f, 0f, 100f, 1f) == 0f && RangeMath.Snap(105f, 0f, 100f, 1f) == 100f, "Snap clamps");
Check(RangeMath.Snap(100.4f, 100f, 1000f, 1f) == 100f && RangeMath.Snap(150.6f, 100f, 1000f, 1f) == 151f, "Snap counts steps from Min");
Check(Math.Abs(RangeMath.Snap(0.333f, 0f, 1f, 0f) - 0.333f) < 1e-6, "Snap without a step only clamps");
float lo = 10f, hi = 20f; RangeMath.Move(ref lo, ref hi, false, 25f, 0f, 100f, 1f);
Check(lo == 25f && hi == 25f, "a low end moved past the high one pushes it");
lo = 10f; hi = 20f; RangeMath.Move(ref lo, ref hi, true, 5f, 0f, 100f, 1f);
Check(lo == 5f && hi == 5f, "a high end moved below the low one pushes it");
lo = 10f; hi = 20f; RangeMath.Move(ref lo, ref hi, false, 12.4f, 0f, 100f, 1f);
Check(lo == 12f && hi == 20f, "a move inside the range leaves the other end");
float a, b; RangeMath.Shown(80f, 20f, out a, out b);
Check(a == 20f && b == 80f, "a stored x > y shows swapped");
RangeMath.Shown(20f, 80f, out a, out b);
Check(a == 20f && b == 80f, "an ordered pair shows as stored");
```

- [ ] **Step 2: Run `./test.sh`.** Expected: FAIL, `RangeMath` does not exist.
- [ ] **Step 3: Implement `RangeMath`.**
- [ ] **Step 4: Run `./test.sh`.** Expected: `ALL PASS`.
- [ ] **Step 5: Write the failing in-game section** `SectionRange`, over Min 100, Max 1000, Step 1 and a seed of (400, 600). Checks:
  - `Range: two number fields named Id-input and HighId-input, and a track`
  - `Range: typing a low value above the high pushes the high to it, as one undo step`
  - `Range: a drag of the high thumb below the low pushes the low, one step per drag`
  - `Range: a stored (80, 20) shows 20 and 80 and writes nothing`
  - `Range: typed values snap to Step from Min and clamp`
  - `Range: both labels are found by search`
- [ ] **Step 6: Build.** Expected: a build error naming `Range` (the expected FAIL).
- [ ] **Step 7: Implement `Controls.Range`.**
- [ ] **Step 8: Add the Gallery demo.** A "Range" card goes on the Forms page.
- [ ] **Step 9: Run the Facet in-game run.** Expected: `AUTOTEST DONE pass=N fail=0`.
- [ ] **Step 10: README and commits (F).**
  - `feat: add dual-range sliders with Controls.Range`;
  - `docs: describe dual-range sliders`.
- [ ] **Step 11: Refresh P.**
  - `cd P && FACET_ROOT=F tools/update-facet.sh` (no `FORCE`: F is committed now).
  - `git -C P add lib/Facet.0.2.dll && git -C P commit -m "chore: refresh Facet 0.2"`.
- [ ] **Step 12: Regenerate Q's stubs.**
  - `cd Q && FACET_ROOT=F tools/update-facet.sh`, `dotnet build stubs/Stubs.proj`, then `tools/gen-stubs.sh`.
  - Stage only the Facet entries, and restore the 0Harmony drift from HEAD.
  - Run the four CI build lines. Expected: zero warnings.
  - Commit `chore: regenerate stubs for Facet 0.2's mask tiles and range`.

---

### Task 4: Quartz shared parts and the pages self-test

**Files:**
- Modify:
  - `Q/Quartz/UI/FacetUi/ShellRows.cs`: becomes `partial`; `Toggle` calls `Hotkeys`; `Text` treats a limit ≤ 0 as none; `Info` gains `tone`;
  - `Q/Quartz/UI/FacetUi/ShellPage.cs`;
  - `Q/Quartz/Features/Judgement/JudgementOverlay.cs`: `XColor` becomes `internal`;
  - `Q/Quartz.Tests/Quartz.Tests.csproj`: a `<Compile Include="../Quartz/UI/FacetUi/PageRules.cs" Link="Source/PageRules.cs" />` line;
  - `Q/Quartz.Tests/Program.cs`;
  - `Q/Quartz/UI/FacetUi/FacetSelfTest.cs` and `Q/Quartz/Core/QuartzRuntime.cs`;
  - core `Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json`: `MENU_ALL` and `MENU_NONE`, as inventory section 0.5 has them.
- Create:
  - `Q/Quartz/UI/FacetUi/ShellRows.Forms.cs`;
  - `Q/Quartz/UI/FacetUi/JudgementTiles.cs`;
  - `Q/Quartz/UI/FacetUi/PageRules.cs`;
  - `Q/Quartz.Tests/UI/PageRulesTests.cs`;
  - `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.FormPages.cs`.

**Interfaces:**
- Consumes: Task 2's `Controls.MaskTiles`, `MaskTile`; plan 12's members listed at the top.
- Produces:

```csharp
// ShellRows.Forms.cs (internal static partial class ShellRows)
internal static void Hotkeys(ControlOptions o, string classicId, Func<VisualElement> row);   // Toggle's tooltip + Set/Clear menu, factored out
internal static void HeaderHotkey(VisualElement page, string headerId, string classicId);    // Controls.Hook on the header row
internal static Control<float> ReleaseSlider(VisualElement card, string key, Bind<float> bind, float min, float max, float step,
    string format, Action live, Action released, Action<SliderOptions> configure = null);   // live per write; released via AfterChange
internal static Button CaptureButton(VisualElement card, string key, Func<bool> capturing, Action<Action> start, Action cancel,
    Action<ControlOptions> configure = null);   // button-only row; reads PRESS_A_KEY while capturing; a click then cancels
internal static Control<string> Key(VisualElement card, string key, Func<KeyCode> get, Action<KeyCode> set, Action save,
    Func<KeyCode, string> name = null, Func<KeyCode, bool> accept = null, Action<KeyOptions> configure = null);
internal static Control<string> Chord(VisualElement card, string key, Func<(Keybind.KeyModifier mod, KeyCode key)> get,
    Action<Keybind.KeyModifier, KeyCode> set, Action save, Action<KeyOptions> configure = null);
internal static void FilePick(VisualElement card, string pickKey, string clearKey, Func<string> status, Action pick, Action clear,
    string descKey = null);   // Info "<pickKey>_STATUS", then two button-only rows
internal static string ItemKey(object item, int index);                       // "<identity>:<index>" for Controls.Repeat
internal static Func<object> ItemDocument(object item, Func<System.Collections.IList> list);   // UndoDocument: item while listed, else null
// ShellRows.cs
internal static Control<string> Info<T>(VisualElement card, string id, Func<T> input, Func<T, string> text, Func<bool> visible = null,
    Func<Role> tone = null);
// JudgementTiles.cs
internal static class JudgementTiles {
    internal readonly record struct Row(string Key, string ClassicId, int Bit);
    internal static Color? Colour(int bit);   // inventory 0.4: slot colour, X colour for 12, null for 7 and 11
    internal static MaskTiles Grid(VisualElement page, string titleKey, Bind<int> mask, int defaultMask, IReadOnlyList<Row> rows,
        Action save, Action<CardOptions> more = null);   // builds its own titled card: Facet drops Actions from an untitled one
}
// PageRules.cs (BCL; compiled into Quartz.Tests)
internal static class PageRules {
    internal static int[] RestrictModes(bool xperfect);           // xperfect ? [0,1,2,3,4] : [0,1,3,4]
    internal static int ShownMode(int stored, bool xperfect);     // 2 without XPerfect shows 1; else stored
    internal static string[] DeafenModes(bool shortcut, bool voice);
    internal static bool SplitChord(string text, out string modifier, out string key);   // first " + " splits
}
// FacetSelfTest.cs
internal static IEnumerator Pages(Action<string, bool, string> check, Action<string> info);
```

- **Rules for the helpers.**
  - **`Hotkeys`** is `Toggle`'s current block, moved:
    - `o.TooltipText` offers the menu afresh and returns `Tip`;
    - `o.ContextMenu` holds `MENU_SET_HOTKEY`, plus `MENU_CLEAR_HOTKEY` while bound;
    - the capture popup is `menu-hotkey-press`.

    `Toggle` calls it, and its behaviour is unchanged (the facet-selftest hotkey checks pin this).
  - **`HeaderHotkey`** hooks `page.Q(name: headerId)` with `Hotkeys`. `ShellPage.Feature` wraps the switch it passes to `FeatureFrame` in `.Then(v => ToggleBinds.Show("feature_" + featureId, v))` and then calls `HeaderHotkey(p, titleKey, "feature_" + featureId)`.
    - This applies to every moved feature page, plan 11's included.
    - If `FeatureFrame` names the header other than `titleKey` at HEAD, use its name. The existing `HeaderSwitchEdge` check passes it.
  - **`ReleaseSlider`** is `Slider` with a write running `live`, and with `Controls.AfterChange(row, released)` on the row. `released` therefore runs once per committed drag or typed value, and per undo or redo.
  - **Ending a capture when the player leaves.** Hiding the menu only sets `display`, so detaching alone misses it. `CaptureButton`, `Key` and `Chord` each run `Ui.WhileAttached(row, () => QuartzShell.Surface.Hidden += end, () => { QuartzShell.Surface.Hidden -= end; end(); })`, where `end` cancels the row's own capture while it runs. `Key` and `Chord` know theirs by a flag set in `Capture` and cleared when it ends, then call `KeyCaptureService.Cancel()`.
  - **`CaptureButton`'s** face is `capturing() ? PRESS_A_KEY : key`, re-read on each refresh. Its `start(done)` begins the feature's own capture, and `done` calls `QuartzShell.Surface?.Refresh()`. Its `end` is `if(capturing()) cancel();`.
  - **`Key`.**
    - The value is `name(get())`; the default name is `Keybind.KeyName`.
    - `KeyOptions.Prompt = true`. `KeyOptions.Capture` runs `KeyCaptureService.Start`, ignoring codes `accept` refuses (it keeps listening). The default accepts anything but `None` and `Escape`. `KeyCaptureService` already spends Escape (`FacetBridge.ConsumeEscape`) and ends with `KeyCode.None`, which calls `done(Input.ChordCancel)`. `CancelCapture = KeyCaptureService.Cancel`.
    - The written string maps back to a `KeyCode` through a reverse table of `name` over `Enum.GetValues(typeof(KeyCode))`, built once per row; the first code per name wins (`KeyCode` has aliases of one value, e.g. `LeftCommand`/`LeftApple`, so `ToDictionary` would throw). An unknown string writes nothing.
  - **`Chord`.** Facet's `KeyOptions.Chord` speaks Facet's `"Ctrl+F8"` format, not Quartz's `"Ctrl + F8"`, so it is not set.
    - The value is `Keybind.Format(mod, key)`. `KeyOptions.Prompt = true`, `CancelCapture = KeyCaptureService.Cancel`.
    - `Capture = done => KeyCaptureService.Start(…)` with `ShellRows.Capture`'s modifier logic: a modifier pressed first keeps listening; a key gives `done(Keybind.Format(Keybind.HeldModifier(), k))`; `None` (Escape) gives `done(Input.ChordCancel)`.
    - A written string splits with `PageRules.SplitChord`. The left part counts as a modifier only when it equals some `Keybind.ModifierName(m)`; otherwise the whole string is the key name.
    - It writes both fields in one write, so undo restores both.
  - **`FilePick`.** `status` is an `Info` with Id `<pickKey>_STATUS`. `pick` and `clear` are button-only rows (`Controls.Action(card, "", key, act, o => o.Id = key)`, as `ResetPosition` is), with `descKey` as the pick row's tooltip.
  - **`ItemKey`** names an object by a `ConditionalWeakTable` serial plus its index. A list item's box therefore rebuilds when it moves (titles and `#n` Ids renumber), but not when a later one goes.
  - **`ItemDocument`** returns `item` while `list()` holds it (`ReferenceEquals`), else `null`. A row in an item sets `o.UndoDocument = ShellRows.ItemDocument(item, list)`, so its steps go stale with the item.
  - **`JudgementTiles.Grid`.**
    - It builds `Controls.Card(page, titleKey, o => { o.Id = titleKey; o.Actions = [new("MENU_ALL", () => grid.SetAll(true)), new("MENU_NONE", () => grid.SetAll(false))]; more?.Invoke(o); })`, with `MaskTiles grid = null;` declared first so the actions close over the returned grid. A card's `Actions` are read once, at build, and dropped without a title.
    - In it, `Controls.MaskTiles(card, mask, …, o => o.Columns = 4)`. The mask bind is wrapped by `QuartzShell.Writes` and runs `save` after each write.
    - For each tile `o.Id = row.Key`, `o.Colour = Colour(row.Bit)`, `o.Default = (defaultMask >> row.Bit & 1) != 0` (from a fresh settings object, so a middle-click reset matches classic) and `Hotkeys(o, row.ClassicId, …)`. A write calls `ToggleBinds.Show(row.ClassicId, bit set)` for every row.
  - **Names the checks look up.** A card titled by a key takes `o.Id = key` (Settings cards keep `menu-settings-<key>`). A `Controls.Header` row takes `.name = key`, and a `Controls.Section` takes `o.Id = key`. A second one with the same key on a page is `<key>#2`, then `#3`.
  - **`ShellRows.Text`** with a limit ≤ 0 sets no `maxLength` and cuts nothing, because the classic inputs have no limit.

- [ ] **Step 1: Write the failing offline tests** in `Q/Quartz.Tests/UI/PageRulesTests.cs`, and list them in `Program.cs`:

```csharp
Assert(PageRules.RestrictModes(true).SequenceEqual(new[] { 0, 1, 2, 3, 4 }) && PageRules.RestrictModes(false).SequenceEqual(new[] { 0, 1, 3, 4 }));
Assert(PageRules.ShownMode(2, false) == 1 && PageRules.ShownMode(2, true) == 2 && PageRules.ShownMode(3, false) == 3);
Assert(PageRules.DeafenModes(true, true).SequenceEqual(new[] { "shortcut", "bot", "discord" }));
Assert(PageRules.DeafenModes(false, false).SequenceEqual(new[] { "bot" }) && PageRules.DeafenModes(false, true).SequenceEqual(new[] { "bot", "discord" }));
Assert(PageRules.SplitChord("Ctrl + F8", out var m, out var k) && m == "Ctrl" && k == "F8");
Assert(PageRules.SplitChord("F8", out m, out k) && m == "" && k == "F8");
Assert(PageRules.SplitChord("Ctrl + Keypad +", out m, out k) && m == "Ctrl" && k == "Keypad +");
Assert(!PageRules.SplitChord("", out _, out _) && !PageRules.SplitChord(null, out _, out _));
```

  Use these names in `Program.cs`: "Judgement restriction offers X-Perfect only with XPerfect, and shows mode 2 as 1 without it"; "Auto deafen offers shortcut and Discord modes only where they work"; "A hotkey chord splits at its first plus".
- [ ] **Step 2: Run `scripts/test.sh`.** Expected: FAIL, a build error naming `PageRules`.
- [ ] **Step 3: Implement `PageRules`.** `AutoDeafenSettings.ModeShortcut`/`ModeBot`/`ModeDiscord` hold the same strings. `PageRules` repeats them as literals because it is BCL, and the test pins them.
- [ ] **Step 4: Run `scripts/test.sh`.** Expected: pass.
- [ ] **Step 5: Implement the rows.**
  - Write `ShellRows.Forms.cs`, `JudgementTiles.cs` and the `ShellRows.cs` changes.
  - Change `ShellPage.Feature` to add the header hotkey.
  - Make `JudgementOverlay.XColor` internal.
  - Add `MENU_ALL` and `MENU_NONE`.
- [ ] **Step 6: Add the marker.**
  - Add `"facet-pages-selftest"` to `FacetSelfTest.Markers`.
  - Give `FacetSelfTest`'s primary constructor a third parameter, `bool featuresOn = false`. When it is true, `Tick` pushes `Powered(FeaturesOn(body(Check, Info)))`, so the pages run gets the same "every feature switch back, Features.json's bytes kept" check.
  - Add `internal static IEnumerator Pages(check, info)`. It yields `FacetSelfTestChecks.FormPages(check, info)` when `FacetBridge.MenuAvailable()`, else it fails `the new menu is available`.
  - In `QuartzRuntime.cs`, inside the existing `#if !QUARTZ_KEYVIEWER`, add `ticks.Add(new Quartz.UI.FacetUi.FacetSelfTest("facet-pages-selftest", Quartz.UI.FacetUi.FacetSelfTest.Pages, featuresOn: true));`.
- [ ] **Step 7: Write the self-test helpers** in `FacetSelfTestChecks.FormPages.cs` (`#if DEBUG && !IL2CPP`):

```csharp
internal static IEnumerator FormPages(Action<string, bool, string> check, Action<string> info);   // ThrowawayBuilds, the Task 4 header check, then one section per category (Tasks 5–10 add them)
private static readonly List<string> FormPageKeys = [];   // each page task appends its keys
private static IEnumerator FormPage(string featureId, string pageKey, Action show, Action restore, Func<IEnumerator> checks);
private static void Covers(Action<string, bool, string> check, string pageKey, IReadOnlyDictionary<string, string> renamed = null, IReadOnlyCollection<string> omitted = null,
    IReadOnlyCollection<string> only = null);
private static void Searched(Action<string, bool, string> check, string pageKey, IEnumerable<string> keys);
private static void Translated(Action<string, bool, string> check, string pageKey, IEnumerable<string> keys);
private static IEnumerator Saved(Action<string, bool, string> check, string pageKey, string rowId, Func<bool> write, Func<bool> wrote, string file);
private static IEnumerator MaskFlip(Action<string, bool, string> check, string pageKey, string tileId, Func<int> mask, int bit, int[] shownBits);
private static IEnumerator HeaderHotkeyCheck(Action<string, bool, string> check, string pageKey, string headerId, string featureId);
private static IEnumerator ThrowawayBuilds(Action<string, bool, string> check, Action<string> info);
```

  - **`FormPage`.**
    - If the page's category (`NavRegistry.ByKey(pageKey).CategoryKey`) is off, it turns it on for the run as an in-memory `FeatureService.State.Categories` entry, then calls `QuartzShell.Changed()`.
    - It runs `OnPage(featureId, pageKey, show, restore, checks)` and logs `INFO [perf] page <key> first build: N ms`.
    - It then puts the category entry back exactly and saves, as `RestoreFeature` does. `OnPage`'s own restore saves `Features.json` before that, so the last save must be this one.
  - **`Covers`.**
    - The classic page's rows are `SettingsSearch.Rows()` filtered to the page's state, without the page's own title key and without a null `Key` (a dynamic title; `Q(name: null)` would match the root). With `only`, just those keys.
    - The classic index holds headings, card and section titles too, so these need the names Task 4's naming rule gives.
    - Each must name an element of the open page. A row's name is its key, its `-input`, or its key followed by `#n`; `renamed` maps a classic key to the new Id. A key the classic index lists k times needs k elements: the key, then `#2` … `#k`.
    - Keys in `omitted` are skipped. Each needs a one-line comment saying why.
    - Check name: `"{pageKey}: has a row for every row the classic page indexes"`.
  - **`Searched`.**
    - Its keys are the page's `Parity` keys less its headers and `Info` rows (statuses, hints, notes): Facet's index notes value rows and buttons, while cards and sections only give context.
    - Each key's English text (`MainCore.Tr.GetForLanguage(key, "en-US", key)`) is put through one `Find` (as `Search.cs` does), and must give a hit with `PageRef != null` on this page whose `Key` with `#n` removed equals the key.
    - Check name: `"{pageKey}: search finds each of its rows on this page"`.
  - **`Translated`.** Every key has ko-KR text, through `MainCore.Tr.HasKeyForLanguage(key, "ko-KR")`. Check name: `"{pageKey}: every row has Korean text"`.
  - **`Saved`.**
    - `write` acts as a user would: a click on the track, a value set on the slider or number input, a pick in the dropdown, or a `Control.Set` for a key row.
    - It then waits up to 2 s of real time (`Time.realtimeSinceStartup`) for `wrote()` and for the file's bytes to differ from before. `RequestSave` waits 500 ms, longer than 60 frames at 240 fps.
    - Check name: `"{pageKey} {rowId}: a write here reaches the setting and its file"`.
    - The page's `restore` puts the value back and saves through the feature's `ConfMgr.Save()`, which is synchronous and drops a pending save, so the next check's "before" bytes are settled.
  - **`MaskFlip`.**
    - A click on `<tileId>-input` must flip `bit` alone. `History.Undo()` puts it back.
    - The card's All and then None links must change only `shownBits`, each as one undo step. The stray bits seeded by `show` must be kept.
    - Check names: `"{pageKey} {tileId}: a click flips its bit alone, and undo puts it back"` and `"{pageKey}: All and None set the shown tiles' bits only, one undo step each"`.
  - **`HeaderHotkeyCheck`.**
    1. Right-click the header switch and pick Set hotkey.
    2. End the capture with the first free key of F13–F15, as `Hotkey` does.
    3. Press it: the feature turns off and the page is its off page.
    4. Press it again: the moved page is back.
    5. Right-click the header and pick Clear.

    The player's bind and the feature are put back in `finally`. Check name: `"{pageKey}: the header switch's hotkey is feature_{featureId}'s, set and cleared from its right-click menu"`.
  - **`ThrowawayBuilds`.** It builds each `FormPageKeys` page's `Moved` builder twice into a detached `VisualElement`, with these readings before and after:
    - **Settings.** For each `SettingsRegistry.Snapshot()` handle, keyed by `Path`: its in-memory JSON (`((ISettingsFile)handle.Data).Serialize().ToString()`, `Data` read by reflection) and its file's bytes. The bytes are read again after 1.5 s of real time, past the save debounce. A handle that first appears during the builds (a first `EnsureConf`) is compared on disk only.
    - **Subscriptions.** The invocation-list length of `KeyLimiter.Changed`, `KeyBindSync.Changed`, `UpdateService.OnChanged`, `FontManager.OnFontCatalogChanged` and `TufService.Instance?.Changed`, each read from its backing field by reflection, as `FacetSelfTestChecks.OverlayPages.Combo.cs:113` reads `OnFontCatalogChanged`.
    - **The library.** A counting Harmony prefix on the private `TufService.ScanSizes`, patched as `PressNextFrame` patches `GetKeyDown`.

    Check names: `"every form page builds detached without changing a setting in memory or on disk ({count})"`, `"every form page builds detached without subscribing to an event ({count})"` and `"every form page builds detached without measuring the TUF library ({count})"`. It then logs `INFO [perf] index build with every form page moved: N ms`, timing `QuartzShell.Changed()` and one `Find`.
- [ ] **Step 8: Pin the header hotkey** on a page that already moved. `FormPages` runs `FormPage("combo", "overlay.combo", …, () => HeaderHotkeyCheck(check, "overlay.combo", "SECTION_COMBO", "combo"))`.
- [ ] **Step 9: Run the checks.** Run "Checks per Quartz task" plus the IL2CPP build line. Expected: all pass.
- [ ] **Step 10: Run in game (run A).**
  - With `facet-selftest`, the PASS list equals `$B/A-facet-selftest.pass`, and `fail=0`.
  - With `facet-pages-selftest`, it ends `DONE pass=N fail=0` and includes the check `the run puts every feature switch back and leaves Features.json's bytes alone`.
- [ ] **Step 11: Commit (Q).**
  - `feat: add page rules for the form pages, tested offline`;
  - `refactor: share the toggle hotkey menu through ShellRows.Hotkeys`;
  - `feat: add form rows for release sliders, keys, chords and file picks`;
  - `feat: draw judgement choices as coloured mask tiles`;
  - `feat: give moved pages' feature switches their classic hotkey`;
  - `test: add the facet-pages-selftest marker and its helpers`.

---

### Task 5: Visuals pages

**Files:**
- Create: `Q/Quartz/UI/FacetUi/VisualsPages/{HideJudgements,TileArc,VisualTweaks,PlanetColors,OttoIcon,UiHider}Page.cs` and `FacetSelfTestChecks.VisualsPages.cs`.
- Modify:
  - `QuartzShell.Pages.cs` (`Moved` gains `"visuals.hidejudgements"`, `"visuals.tilearc"`, `"visuals.visualtweaks"`, `"visuals.planetcolors"`, `"visuals.ottoicon"`, `"visuals.uihiding"`);
  - `FacetSelfTestChecks.FormPages.cs` (keys and section);
  - `FacetSelfTestChecks.Shell.cs` and `FacetSelfTestChecks.Search.cs` (replaced checks);
  - the six features' `Lang/{en-US,ko-KR}.json` (the `*_DESC` keys of inventory 0.5, and HideJudgements' `HIDEJUDGEMENTS_TILES`).

**Interfaces:**
- Consumes: Task 4's rows and `JudgementTiles`.
- Produces: `VisualsPages.{HideJudgements,TileArc,VisualTweaks,PlanetColors,OttoIcon,UiHider}Page.Build(VisualElement p)`. Each calls `ShellPage.Feature(p, <feature id>, <title key>, <TITLE>_DESC, null, cards)` with the ids and keys of inventory 0.1.

Each page is built from inventory section 1.x, with these rulings:
- **Hide Judgements (1.1).**
  - `JudgementTiles.Grid(p, "HIDEJUDGEMENTS_TILES", …)` over `JudgementPopupHider.Conf.HiddenMask`, default `new JudgementPopupHiderSettings().HiddenMask`; save is `JudgementPopupHider.Save`.
  - The rows are the inventory's, chosen by `XPerfectBridge.Installed` as the classic builder chooses them.
- **Tile Arc (1.2).** `ReleaseSlider` over `Intensity × 100`, 0–100, step 1, `"0"`, with live `null` and released `TileArc.Refresh(); TileArc.Save()`.
- **Visual Tweaks (1.3).** Five `Toggle`s and two typed `Controls.Dropdown<int>` with Ids `TW_SBPM_SHOW_LABEL` and `TW_SBPM_POS_LABEL`. Both dropdowns are always shown, as in the classic page.
- **Planet Colors (1.4).**
  - Cards:
    1. the two switches;
    2. untitled (no Lang key says "Planets"), with `Controls.Header` rows `HEADING_PLANET_1..3` over each slot's rows;
    3. `HEADING_RING`;
    4. `HEADING_PLANET_OVERLAY`, with a header per planet (`HEADING_PLANET_n#2`, the classic index lists each twice) and one `FilePick` per planet.
  - Opacity rows are `ReleaseSlider` with live `PlanetColors.Refresh` and released `PlanetColors.Save`. Overlay size has range 0.001–5, step 0, and format `"0.000'x'"`.
  - The overlay pick is this page's own copy of the classic `PickOverlayImage`: `FileDialog.PickFile("", "Image", ["png","jpg","jpeg"], "Select planet overlay image")` in a try/catch that logs. The classic method is private, and the classic file stays untouched.
- **Otto Icon (1.5).** A `FilePick` (`OTTO_IMAGE`, `OTTO_IMAGE_CLEAR`, status as in the classic page), switches, two alpha colours (the second visible on `UseHighBpmColor`), and the offsets as `ReleaseSlider` −100..100, live `OttoIcon.Refresh`, released `OttoIcon.Save`.
- **UI Hiding (1.6).**
  - `UIH_RECMODE` and `UIH_USESHORTCUT` toggles, then `Chord("UIH_SHORTCUT", …)` over `ShortcutModifier` and `ShortcutKey`.
  - Two `Controls.Section`s, `SECTION_PLAYING_PROFILE` and `SECTION_RECORDING_PROFILE`, both shut (`Open = false`), with 12 toggles each.
  - Each `_shortcut` toggle also calls `UiHider.RefreshShortcutHints()` and takes the existing tooltip key `DESC_UIH_PLAY_SHORTCUT` or `DESC_UIH_REC_SHORTCUT`.

- [ ] **Step 1: Write the failing self-test section** `VisualsPages(check, info)` and add it to `FormPages`. For each of the six pages it runs `FormPage` with:
  - **`show`**, which turns on what hides rows: `SeparateTailColor`, `SeparateRingColor`, `EnableOverlay`, `UseHighBpmColor`. For Hide Judgements it seeds stray bits outside the shown tiles: bit 12 without XPerfect, bit 3 with it.
  - **`restore`**, which puts every value back and saves.
  - **`Parity`**, over every inventory row key shown in that state. Hidden by that state: `PCOL_RINGCOL` and `PCOL_RINGOP` while `SeparateRingColor`.
  - **`Covers`, `Searched` and `Translated`.**
  - **`Saved`**, on `TILEARC_INTENSITY`, `TW_GLOW`, `PCOL_BALLOP1`, `OTTO_OFFSET_X` and `UIH_USESHORTCUT`.
  - The extra checks:
    - `MaskFlip(check, "visuals.hidejudgements", "JPOP_TOOEARLY", …, 0, shownBits)`;
    - `Hotkey(check, "visuals.hidejudgements", "JPOP_MISS", "jpop_miss", null, <bit-8 bind>)`;
    - `Hotkey(check, "visuals.uihiding", "UIH_USESHORTCUT", "uih_useshortcut", null, …)`;
    - `ClassicSees(check, "visuals.visualtweaks", "TW_GLOW", …)`;
    - `HeaderHotkeyCheck(check, "visuals.tilearc", "SECTION_TILE_ARC", "tilearc")`;
    - `SearchKorean(check, "TW_GLOW", "SECTION_VISUAL_TWEAKS", "Korean initials find a Visuals row")`;
    - `"visuals.uihiding UIH_SHORTCUT: a chord set here lands in both fields, and undo puts both back"`: write `"Shift + F9"` through the row's control, read `ShortcutModifier` and `ShortcutKey`, then `History.Undo()`.
    - `"visuals.uihiding UIH_SHORTCUT: a capture ends in both fields"`: `Controls.BeginCapture` on the row, then end the capture with `KeyCaptureService.End(F9)` by reflection, as `Hotkey` does; read `ShortcutKey == F9` and `ShortcutModifier == None`.
  - `Translated` also covers `HIDEJUDGEMENTS_TILES`.
- [ ] **Step 2: Build and run** `facet-pages-selftest` (run A). Expected: FAIL. The six pages show `menu-classic`, so `Parity` and `Covers` fail.
- [ ] **Step 3: Write the six builders and their Lang keys, and register them in `Moved`.** Append the six page keys to `FormPageKeys`.
- [ ] **Step 4: Replaced checks.** Otto Icon was these baseline checks' classic page.

  | Baseline check (removed) | Replacement |
  |---|---|
  | `switching it back on brings its classic card back on the same tab` (`Shell.cs`, `ShellFeatureFlip`) | `switching it back on brings its moved page back on the same tab`: `QuartzShell.CurrentPage == key`, `Body.Q(name: "SECTION_OTTO_ICON") != null`, no `menu-classic`, nothing failed |
  | `search finds a classic tab's hit for "otto icon"` | `search finds a moved tab's hit for "otto icon"` (`h.PageRef != null && h.Tab == tab && h.Key == tab`) |
  | `a classic tab's hit: within 3 frames the classic menu opens on its page, the new one hidden` | `a moved tab's hit opens its page in the new menu within 3 frames` (`QuartzShell.CurrentPage == page.Key`, the classic menu shut) |
  | `a classic tab's hit: closing the classic menu brings the new one back` | none: nothing classic opens |
  | `search follows a feature switched off: its classic rows give way to its off page's header` | `search follows a feature switched off: its moved rows give way to its off page's header` (`Source` reads `h.PageRef != null && h.Tab == tab && h.Key != tab`) |

  In `SearchFresh`, replace the `SearchClassic` call with the two moved-page checks above. Keep everything else.
- [ ] **Step 5: Run the checks and both markers in run A.**
  - `facet-pages-selftest`: `fail=0`.
  - `facet-selftest`: `diff "$B/A-facet-selftest.pass" "$B/A-facet-selftest.pass.now"` shows exactly the table's lines. Its "every page on the rail opens in the new menu without a failed card" passes with the six pages moved.
  - The classic guard prints nothing.
- [ ] **Step 6: Commit (Q).** One `feat:` commit per page, then `test:` commits:
  - `feat: move Hide Judgements to the new menu` (and Tile Arc, Visual Tweaks, Planet Colors, Otto Icon, UI Hiding);
  - `test: check the Visuals pages against the classic menu`;
  - `test: point the feature-flip and search checks at Otto Icon's moved page`.

---

### Task 6: Gameplay form pages

**Files:**
- Create: `Q/Quartz/UI/FacetUi/GameplayPages/{Chatter,Countdown,DeathLimit,AutoDeafen}Page.cs` and `FacetSelfTestChecks.GameplayForms.cs`.
- Modify:
  - `QuartzShell.Pages.cs` (`"gameplay.chatter"`, `"gameplay.countdown"`, `"gameplay.death"`, `"gameplay.autodeafen"`);
  - `FacetSelfTestChecks.FormPages.cs`;
  - the Lang files for `CHATTER_DESC` (KeyLimiter), `COUNTDOWN_DESC`, `DEATHLIMIT_DESC`, `AUTODEAFEN_DESC`, and the core `CHATTERBLOCKER_ENABLE` (en and ko only).

**Interfaces:**
- Consumes: Task 3's `Controls.Range`; Task 4's rows and `PageRules.DeafenModes`.
- Produces: `GameplayPages.{Chatter,Countdown,DeathLimit,AutoDeafen}Page.Build`.

Rulings (inventory sections 2.2, 2.4, 2.5, 2.6):
- **Chatter.**
  - The header switch is feature `keylimiter` (its module owns both pages), and the description is `CHATTER_DESC`.
  - The rows are `Toggle("CHATTERBLOCKER_ENABLE", "chatterblocker_enable", …)` and a `ReleaseSlider` `KCB_MS` with range 0–100, step 1, format `"0 ms"`, released `ChatterBlocker.Save`.
- **Countdown.**
  - One `Controls.Range(card, "COUNTDOWN_MINBPM", "COUNTDOWN_MAXBPM", …)` with Min 100, Max 1000, Step 1, Format `"0 BPM"`.
  - The bind reads `(MinBpm, MaxBpm)` and writes both. `Controls.AfterChange(card, Countdown.Save)`.
  - The classic page pushes the other end on release; the Range pushes it live. The stored pair is the same either way, and one undo now restores both ends.
- **Death Limit.** Three toggle-and-slider pairs. Each slider is a `ReleaseSlider` over the int field (rounded), format `"0"`, shown while its toggle is on. Then `Text("DL_MESSAGE", …, limit: 0, …)` with tooltip `DESC_DL_MESSAGE`.
- **Auto Deafen.**
  - `Controls.Dropdown<string>` `AD_MODE_LABEL` over `PageRules.DeafenModes(AutoDeafen.ShortcutSupported, VoiceDeafen.Registered)`.
    - It shows `AutoDeafen.EffectiveMode`.
    - A write sets `conf.Mode` and saves, with no rebuild.
    - Three `Controls.When` regions (shortcut, discord, bot) hold the mode rows. Bot is "neither of the others", read from `EffectiveMode`.
  - `AD_KEY` is `Key(…, accept: k => k != KeyCode.None && (int)k < (int)KeyCode.Mouse0 && !Keybind.IsModifier(k))`, the classic rule (`PageAutoDeafen.cs:218`: no mouse or joystick button, no modifier).
  - Bot's four buttons are button-only rows.
  - The status is `Info("AD_STATUS", …)` with text `STATUS_PREFIX + AutoDeafen.Status`, refreshed by `Ui.Every(statusRow, 250, () => QuartzShell.Surface?.Refresh())`.

- [ ] **Step 1: Write the failing section** `GameplayForms`. For each page it runs `FormPage` with `Parity`, `Covers`, `Searched`, `Translated` and `Saved` on `KCB_MS`, `DL_MISSES_ON` and `AD_PCT`, plus these checks:
  - `"gameplay.countdown: a low tempo typed above the high pushes it, and undo puts both back"`: type 700 into `COUNTDOWN_MINBPM-input` with a stored 400 and 600, read 700 and 700, then `History.Undo()` gives 400 and 600. The player's pair is restored in `restore`.
  - Death Limit: `Parity` with `DL_MISSES_ON` off lists `DL_MISSES_MAX` as hidden. With it on, the row is shown.
  - Auto Deafen with the mode set to bot in `show`: the bot rows are shown, and the shortcut rows are hidden. `AD_SHORTCUT_WINDOWS_ONLY` shows exactly when `!AutoDeafen.ShortcutSupported`.
  - `"gameplay.autodeafen: the status row follows AutoDeafen.Status within 0.5 s"`.
  - `"gameplay.autodeafen AD_KEY: leaving the page during a capture ends it"`, run only when `ShortcutSupported`, else `INFO`: start the capture with `Controls.BeginCapture`, `QuartzShell.Go("profiles.main")`, then `KeyCaptureService.IsCapturing == false`.
  - `Hotkey(check, "gameplay.death", "DL_MISSES_ON", "dl_misses_on", null, …)`;
  - `HeaderHotkeyCheck(check, "gameplay.countdown", "SECTION_COUNTDOWN", "countdown")`.
- [ ] **Step 2: Run it.** Expected: FAIL, the pages are still classic.
- [ ] **Step 3: Write the four builders and the Lang keys, register them, and append to `FormPageKeys`.**
- [ ] **Step 4: Run the checks and both markers in run A.** Expected: `facet-pages-selftest` `fail=0`, the `facet-selftest` PASS list unchanged from Task 5's, and the guard empty.
- [ ] **Step 5: Commit (Q).** One `feat: move <page> to the new menu` per page, and `test: check the Gameplay form pages against the classic menu`.

---

### Task 7: Gameplay list pages and the Practice preview

**Files:**
- Create: `Q/Quartz/UI/FacetUi/GameplayPages/{KeyLimiter,Restriction,Practice}Page.cs` and `FacetSelfTestChecks.GameplayLists.cs`.
- Modify:
  - `Q/Quartz/Features/Practice/PracticeOverlay.cs` (preview registration; `ShouldShow` becomes `internal`);
  - `Q/Quartz/Features/Restriction/PageRestriction.cs` (line 17's write becomes a local; Step 5);
  - `QuartzShell.Pages.cs` (`"gameplay.keylimiter"`, `"gameplay.judgement"`, `"gameplay.practice"`);
  - `FacetSelfTestChecks.FormPages.cs`;
  - `FacetSelfTestChecks.Pages.cs` (replaced check);
  - the Lang files for `KEYLIMITER_DESC`, `RESTRICTION_DESC`, `JR_MODE_LABEL`, `PRACTICE_DESC` and `PRACTICE_DIFFICULTY_LABEL`.

**Interfaces:**
- Consumes: Task 2's grid through `JudgementTiles`; Task 3's `Range`; Task 4's `CaptureButton`, `Key`, `ItemKey`, `ItemDocument`, `PageRules.RestrictModes`/`ShownMode`.
- Produces: `GameplayPages.{KeyLimiter,Restriction,Practice}Page.Build`. Practice's preview is registered under `PracticeOverlay.FontKey` ("practice").

Rulings (inventory sections 2.1, 2.3, 2.7):
- **Key Limiter.**
  - **Sync.** `Toggle("KEYVIEWER_SYNCLIMITER", "keyviewer_synclimiter", …)` over `KeyBindSync.IsSyncing`/`SetSyncing`, tooltip `DESC_KEYVIEWER_SYNCLIMITER`, first on the page.
  - **Profile rows** (`KL_PROFILE_LABEL`, `KL_PROFILE_NAME`, `KL_ADD_PROFILE`, `KL_REMOVE_PROFILE`) set `o.Undoable = false`. A profile change is structural, the classic page has no undo, and an undo would otherwise rename or switch whichever profile is active by then.
    - The dropdown sits in `Controls.Live(card, () => KeyLimiter.Profiles.Count, …)`, so added and removed profiles appear.
    - `KL_REMOVE_PROFILE` is enabled while `Profiles.Count > 1`.
  - **Capture rows.** `CaptureButton("KL_CAPTURE", () => KeyLimiter.IsCapturing, done => KeyLimiter.StartCapture(k => KeyLimiter.ToggleAllowedKey(k), done), KeyLimiter.CancelCapture, o => { o.Tooltip = "DESC_KL_CAPTURE"; o.EnabledWhen = () => !KeyBindSync.IsSyncing; })`. `KL_CLEAR` is enabled likewise, and `KL_SYNC_LOCKED` shows while syncing.
  - **The allowed keys.** A `Controls.Header` `KL_ALLOWED_KEYS`, then `Controls.Repeat` over the allowed keys, keyed by `Keybind.KeyName(KeyCodes.Normalize(k))`. Each row shows the name, with small `SET` and `REMOVE` buttons hidden while syncing. `KL_NO_ALLOWED_KEYS` shows when the list is empty.
  - **Refresh.** `Ui.WhileAttached` subscribes `KeyLimiter.Changed` and `KeyBindSync.Changed` to `QuartzShell.Surface?.Refresh()`. The `KeyBindSync.Changed` handler first runs `if(KeyBindSync.IsSyncing && KeyLimiter.IsCapturing) KeyLimiter.CancelCapture();`, as the classic `ApplySyncLock` does (`PageKeyLimiter.Builders.cs:141-143`).
  - **Chart card.** Titled `KL_CHART_SECTION`, holding the `CHARTKEYLIMITER_ENABLE` toggle and the `KL_CHART_NOTE` info.
- **Judgement Restriction.**
  - **Mode.** `Controls.Dropdown<int>` with Id `JR_MODE_LABEL`, over `PageRules.RestrictModes(XPerfectBridge.Installed)`. It shows `PageRules.ShownMode(conf.JRestrictMode, XPerfectBridge.Installed)` and writes only on a pick.
  - **Mode rows.** `JR_ACC` is a `ReleaseSlider` (0–100, step 0, `"0.0"`) shown in mode 0. The allow tiles are their own card under the mode card: `JudgementTiles.Grid(p, "JR_MODE_CUSTOM", …, more: o => o.VisibleWhen = () => conf.JRestrictMode == 3)` over `JRestrictAllowedMask` (default `new RestrictionSettings().JRestrictAllowedMask`) with the inventory's 11 rows. `JR_MODE_CUSTOM` ("Custom Judgements") already exists in en, ko and zh.
  - **Sections.**
    - A `Controls.When` region holds a `Controls.Repeat` keyed by `ItemKey(s, list.IndexOf(s))`.
    - The region sits under a `Controls.Header` `JR_SECTIONS`, as the classic heading.
    - Each item is `Controls.Section(box, string.Format(Tr("JR_SECTION"), n), o => { o.Open = false; o.Id = "JR_SECTION#" + n; })`. It holds `Controls.Range(…, "JRSEC_START", "JRSEC_END", …, o => { o.Id = "JRSEC_START#" + n; o.HighId = "JRSEC_END#" + n; o.Min = 0; o.Max = 100; o.Step = 0.1f; o.Format = "0.0' %'"; o.UndoDocument = ItemDocument(s, () => conf.JRestrictSections); })` and a button-only `JRSEC_REMOVE#n`.
    - `Controls.AfterChange(region, Restriction.Save)`.
    - `JR_SECTIONS_ADD` is enabled while `Count < 16`.
- **Practice.**
  - `ShellPage.Feature(p, "practice", "SECTION_PRACTICE_DIFFICULTY", "PRACTICE_DESC", PracticeOverlay.FontKey, cards)` gives two columns and the preview pane, whose Edit layout link comes with `ShellModel.HasLayout("practice")`.
  - **Bindings.** A `Controls.Repeat` like Restriction's. Each item is a shut `Section` titled `string.Format(Tr("PRACTICE_BINDING"), n)`, holding:
    - `Key("PRACTICE_KEY#n", …, name: k => k == KeyCode.None ? Tr("PRACTICE_UNBOUND") : k.ToString(), accept: k => k != KeyCode.None)`;
    - `Dropdown<int>` `PRACTICE_DIFFICULTY_LABEL#n` over [0, 1, 2];
    - `ReleaseSlider` `PRACTICE_SPEED#n` (`MinPitch`–`MaxPitch`, step 1, `"0 %"`, through `ClampPitch`);
    - two toggles with classic ids `practice{i}_setsdiff` and `practice{i}_setsspeed`;
    - a button-only `PRACTICE_REMOVE#n`.

    Every row sets `UndoDocument = ItemDocument(b, () => conf.Bindings)`.
  - **`PracticeOverlay`.** Register its preview exactly as `ComboOverlay` does:
    - `OverlayPreview.Register(FontKey, canvas, frame: () => [root], end: () => { if(root) root.gameObject.SetActive(ShouldShow()); }, shown: () => root ? root.gameObject : null)`;
    - `ShouldShow()` gains `|| OverlayPreview.Is(FontKey)` and becomes `internal`, so the self-test can read it; the self-test reads the root through `OverlayPreview.ShownOf("practice")`;
    - `Dispose` calls `OverlayPreview.Unregister(FontKey)` first.

    This is a feature file, not a page builder, so the classic guard is unaffected.

- [ ] **Step 1: Write the failing section** `GameplayLists`. Each page runs `FormPage` with `Parity`, `Covers`, `Searched` and `Translated` (Restriction's also covers `JR_MODE_CUSTOM`). No dropdown is in the classic index (`GenerateUI.DropDown` puts no `TextLocalization` on its label), so `JR_MODE_LABEL` and `PRACTICE_DIFFICULTY_LABEL` are pinned by `Parity` alone and `Covers` needs no `renamed`. `show` adds one Restriction section and one Practice binding; `restore` removes what it added and saves. The page checks:
  - `MaskFlip(check, "gameplay.judgement", "JR_ALLOW_MISS", …, 8, shownBits)` in mode 3;
  - `"gameplay.judgement: a stored X-Perfect-only mode without XPerfect shows Pure Perfect and stays 2 on disk"`, run only without XPerfect, else `INFO`. `restore` puts the player's mode back.
    1. In `show`, write 2 and call `Restriction.ConfMgr.Save()`.
    2. Run `QuartzShell.Changed()` and one `Find("restriction")`, which builds the classic index and with it the classic page.
    3. Open the page; `JR_MODE_LABEL` shows mode 1.
    4. Change section 1's start through `JRSEC_START#1-input`.
    5. Wait up to 2 s of real time.
    6. `Restriction.Conf.JRestrictMode == 2`, and `JToken.Parse(File.ReadAllText(Restriction.ConfMgr.Path))["JRestrictMode"]` is 2.
  - `"gameplay.judgement: undo after a removal never writes into another item, and the titles renumber"`:
    1. add three sections;
    2. change the second's start;
    3. remove the first, then the second;
    4. press `History.Undo()`: the remaining section's values are unchanged;
    5. the box Id is `JR_SECTION#1`.
  - `"gameplay.practice: undo after a removal never writes into another item"`, the same over `PRACTICE_SPEED`;
  - `"gameplay.keylimiter: leaving the page during a capture ends it"`: `KL_CAPTURE`, then `QuartzShell.Go("profiles.main")`, then `KeyLimiter.IsCapturing == false`;
  - `"gameplay.keylimiter: Escape during a capture ends it and adds no key"`: `KL_CAPTURE`, `PressNextFrame(Escape)`, wait two frames, then `KeyLimiter.IsCapturing == false` and the allowed keys unchanged. Reopen the page with `FacetBridge.OpenNewMenu("gameplay.keylimiter")` if the menu hid;
  - `"gameplay.keylimiter: sync turning on ends a running capture"`: `KL_CAPTURE`, then swap `KeyBindSync`'s private `isSyncing` source for `() => true` by reflection and call `KeyBindSync.Raise()`, then `KeyLimiter.IsCapturing == false`. The source is put back in `finally`. `SetSyncing` is not called: it goes to the key viewer, which may rewrite the player's keys;
  - `"gameplay.keylimiter: profile rows record no undo step"`: rename, then `History.CanUndo` is unchanged;
  - `"gameplay.practice PRACTICE_KEY#n: closing the menu during a capture ends it, and a later F13 press changes no binding"`, on the binding `show` added: `Controls.BeginCapture` on its key row, `QuartzShell.Hide()`, `KeyCaptureService.IsCapturing == false`, `PressNextFrame(F13)`, wait two frames, its `Key` unchanged; then `FacetBridge.OpenNewMenu("gameplay.practice")`;
  - `PreviewChecks(check, info, "gameplay.practice", PracticeOverlay.FontKey, <set PRACTICE_FONTSIZE to 60 through its slider>, <the readout's TMP font size is 60>)`;
  - `"gameplay.practice: leaving the page puts the readout back to its own rule"`: after `QuartzShell.Go("profiles.main")`, `OverlayPreview.ShownOf("practice").activeSelf == PracticeOverlay.ShouldShow()` and `!OverlayPreview.Is("practice")`;
  - `Hotkey(check, "gameplay.practice", "PRACTICE_SHOWSPEED", "practice_showspeed", "DESC_PRACTICE_SHOWSPEED", …)`;
  - `HeaderHotkeyCheck(check, "gameplay.judgement", "SECTION_JUDGEMENT_RESTRICTION", "restriction")`.

  Turning Practice on for the first time leaves `Practice.json` behind. Remove it as `ClassicLayoutRow` does (`ForgetPractice`), and check `the practice checks leave no Practice file they made`.
- [ ] **Step 2: Run it.** Expected: FAIL, the pages are still classic.
- [ ] **Step 3: Write the three builders, the `PracticeOverlay` registration and the Lang keys. Register the pages and append their keys.**
- [ ] **Step 4: Run `facet-pages-selftest` (run A).** Expected: FAIL on the stored-mode-2 check alone (without XPerfect), at its step 6: the classic page's build in step 2 left 1 in memory, and the section edit saved it.
- [ ] **Step 5: Fix the classic page.** In `PageRestriction.cs`, replace line 17 with `int shown = conf.JRestrictMode == 2 && !XPerfectBridge.Installed ? 1 : conf.JRestrictMode;` and pass `shown` as the dropdown's value. It does not call `PageRules`: `FacetUi` files are `#if !IL2CPP`, and the classic page builds under IL2CPP too. Run the IL2CPP build line and `facet-pages-selftest` again. Expected: build clean, `fail=0`.
- [ ] **Step 6: Replaced check.** Practice was the last classic page with an on-screen element:

  | Baseline check (removed) | Replacement |
  |---|---|
  | `a classic page with an on-screen element (Practice) links to the layout editor, Profiles does not` (`Pages.cs`, `ClassicLayoutRow`) | `Practice's moved page links to the layout editor from its preview, Profiles does not`: on `gameplay.practice`, a button reading `MENU_EDIT_LAYOUT` sits in the `practice-preview` pane, shown exactly when `PrismBridge.UiAvailable`; on `profiles.main`, no `menu-classic-layout` |

  The `ForgetPractice` follow-up check keeps its name.
- [ ] **Step 7: Run the checks and both markers in run A.** Expected:
  - `facet-pages-selftest`: `fail=0`;
  - `facet-selftest`: the diff against `$B/A-facet-selftest.pass` shows Task 5's lines plus this table's;
  - the classic guard prints nothing, and its `PageRestriction.cs` diff shows only Step 5's lines.
- [ ] **Step 8: Commit (Q).**
  - `fix: stop the classic judgement restriction page rewriting mode 2 on build` (`PageRestriction.cs` only);
  - `feat: show the practice readout in the new menu's preview`;
  - `feat: move Key Limiter to the new menu`;
  - `feat: move Judgement Restriction to the new menu`;
  - `feat: move Practice Difficulty to the new menu`;
  - `test: check the Gameplay list pages against the classic menu`;
  - `test: check the layout link on Practice's moved page`.

---

### Task 8: Tweaks and Editor pages

**Files:**
- Create: `Q/Quartz/UI/FacetUi/TweaksPages/{Tweaks,SpecialDays,Optimizer,MainMenu}Page.cs`, `Q/Quartz/UI/FacetUi/EditorPages/EditorPage.cs` and `FacetSelfTestChecks.TweaksEditor.cs`.
- Modify: `QuartzShell.Pages.cs` (8 keys), `FacetSelfTestChecks.FormPages.cs`, and the Lang files for `TWEAKS_DESC`, `SPECIALDAYS_DESC`, `OPTIMIZER_DESC`, `MAINMENU_DESC` and the four `EDITOR_*_DESC`.

**Interfaces:**
- Produces: `TweaksPages.{Tweaks,SpecialDays,Optimizer,MainMenu}Page.Build`, and `EditorPages.EditorPage.{TileReadout,Bga,FlipRotate,DecoPreview}(VisualElement p)`. All four Editor pages use feature `editor`.

Rulings (inventory sections 3 and 4):
- Special Days uses `Controls.Dropdown<SpecialDayMode>` over [Auto, On, Off].
- Optimizer's `OPT_LOSSYTEXTURE` only saves; the other 11 apply then save.
- Main Menu's two BPM sliders are `ReleaseSlider` (30–600, step 1, `"0"`), always shown.
- Flip & Rotate:
  - `EDITOR_CUSTOM_ANGLE_VALUE` is a `ReleaseSlider` with range 1–359, step 0.001 and format `"0.###°"`.
  - The `HEADING_SHORTCUTS` card holds five `Info` rows with Ids equal to their keys.
- Deco Preview's credit line is an `Info` with Id `EDITOR_DECO_PREVIEW_CREDIT`.

- [ ] **Step 1: Write the failing section** `TweaksEditor`. Each of the 8 pages runs `FormPage` with `Parity`, `Covers`, `Searched` and `Translated`, then:
  - `Saved` on `TW_NOPAUSE`, `SPECIALDAY_HALLOWEEN_LABEL`, `OPT_FASTBLOOM`, `TW_MENUSLOWBPM` and `EDITOR_FLIP_ADJUST`;
  - `ClassicSees` on `OPT_SKIPIDLEPARTICLES` and `EDITOR_BGA_MOD`;
  - `Hotkey` on `TW_NOPAUSE` (`tw_nopause`) and `EDITOR_FLIP_ADJUST` (`editor_flip_adjust`);
  - `HeaderHotkeyCheck` on `tweaks.mainmenu` (feature `mainmenu`) and `editor.bga` (feature `editor`);
  - `SearchKorean` once per category.

  `FormPage` turns the Editor category on for the run when the player has it off.
- [ ] **Step 2: Run it.** Expected: FAIL.
- [ ] **Step 3: Write the builders and Lang keys, register them, and append their keys.**
- [ ] **Step 4: Run the checks and both markers in run A.** Expected: `fail=0`, the `facet-selftest` diff unchanged from Task 7's, and the guard empty.
- [ ] **Step 5: Commit (Q).** `feat: move the Tweaks pages to the new menu`, `feat: move the Editor pages to the new menu`, and `test: check the Tweaks and Editor pages against the classic menu`.

---

### Task 9: TUF settings page

**Files:**
- Create: `Q/Quartz/UI/FacetUi/TufPages/TufSettingsPage.cs` and `FacetSelfTestChecks.TufSettings.cs`.
- Modify: `QuartzShell.Pages.cs` (`"tuf.settings"`), `FacetSelfTestChecks.FormPages.cs`, and `Features/Tuf/Lang/{en-US,ko-KR}.json` (`TUF_SETTINGS_DESC`).

**Interfaces:**
- Consumes: `ShellRows.Info(…, tone)`.
- Produces: `TufPages.TufSettingsPage.Build`.

Rulings (inventory section 5):
- **No service.** With `TufService.Instance == null` the page is the header alone, as the classic page is the heading alone.
- **Card one.** `TUF_LINK_HELPER` (shown when `TufHelperLiteLink.Installed`), `TUF_PREVIEWS` and `TUF_GRID_VIEW`. They are bound through the service's getters and setters, which save.
- **The `TUF_LIBRARY` card.**
  - Info rows `TUF_LIBRARY_SUMMARY` and `TUF_LIBRARY_PATH`.
  - Button-only rows `TUF_OPEN_FOLDER`, `TUF_PICK_FOLDER` and `TUF_RESET_FOLDER`, with their `DESC_` tooltips.
  - `TUF_LIBRARY_LINK_OVERRIDE` with tone `Danger`, under the classic page's condition.
  - A status `Info` `TUF_STATUS`, shown while its text is not empty.
  - The notice is a page-static string, cleared by the next pick or reset.
- **Tones.** Facet has no warning or success role, so the classic amber is `Role.Danger` (a notice, a failed move) and the classic green is `Role.Accent` (done). Moving is `Role.TextMuted`.
- **Attached work.** `service.EnsureLibraryMeasured()` and the `service.Changed` subscription run only in `Ui.WhileAttached`'s attached callback. A detached build therefore never measures the library.

- [ ] **Step 1: Write the failing section.** `FormPage("tuf", "tuf.settings", …)` turns the Others category on for the run when the player has it off. It runs `Parity`, `Covers`, `Searched`, `Translated` and `Saved` on `TUF_GRID_VIEW`. Then:
  - `"tuf.settings: the summary reads as the classic page's"` (`string.Format` over `InstalledCount` and `TufDiskSpace.Describe`);
  - `"tuf.settings: the status and link-override rows hide while there is nothing to say"`, when `MoveState` is idle and no notice is set (else `INFO`);
  - `HeaderHotkeyCheck(check, "tuf.settings", "TUF_SETTINGS", "tuf")`.

  It never presses Open, Change or Reset. With no service, the section logs `INFO` and checks only that the page builds.
- [ ] **Step 2: Run it.** Expected: FAIL.
- [ ] **Step 3: Write the builder and its key, register it, and append its key.**
- [ ] **Step 4: Run the checks and both markers in run A.** Expected: `fail=0`, the `facet-selftest` diff unchanged, and the guard empty.
- [ ] **Step 5: Commit (Q).** `feat: move TUF settings to the new menu` and `test: check TUF settings against the classic menu`.

---

### Task 10: Settings › Font and Updates

**Files:**
- Create: `Q/Quartz/UI/FacetUi/ShellSettings.Font.cs`, `Q/Quartz/UI/FacetUi/ShellSettings.Updates.cs` and `FacetSelfTestChecks.SettingsUpdatesFont.cs`.
- Modify:
  - `ShellSettings.cs`: becomes `partial`; the new cards are placed; the `menu-settings-classic` card is deleted (`MENU_SETTINGS_CLASSIC` stays in the Lang files, which zh shares);
  - `QuartzShell.Pages.cs`: delete `LeftClassic`, and the first line of `LeftClassicOn` (the Settings branch);
  - `FacetSelfTestChecks.Settings.cs` (`SettingsCardKeys`, replaced check), `FacetSelfTestChecks.Search.cs` (replaced check), `FacetSelfTestChecks.FormPages.cs`;
  - core Lang en/ko (`UPDATE_CHANNEL_LABEL`).

**Interfaces:**
- Consumes: `QuartzShell.SettingsCard`, `Controls.Dropdown<T>` with `ItemFace`, `Controls.Status`, `Popup.Confirm`.
- Produces: `ShellSettings.FontCards(VisualElement p)` and `ShellSettings.UpdatesCard(VisualElement p)`.
  - The card order becomes: Menu, Appearance, **Font**, **Settings Window Font**, Animation, Behaviour, Language, Maintenance, **Updates**, Experimental, Credits.
  - The card Ids are `menu-settings-FONT`, `menu-settings-SETTINGS_FONT` and `menu-settings-UPDATES`.

Rulings (inventory section 6):
- **Font card** (`FONT`).
  - The font list is `Controls.Dropdown<string>(card, "", …, o => { o.Id = "FONT_DROPDOWN"; o.ItemFace = Face; })` over `FontManager.GetAvailableFonts()`, with text `FONT_DEFAULT_OF` for the default.
  - **Add font.** `FontManager.AddSentinel` is not an item. "Add custom font…" is a button-only row `FONT_ADD` under the list, which runs the classic picker and import and selects the result. A Facet dropdown item cannot start a file dialog, and search now finds the row by its text.
  - `FONT_SCALE` and `FONT_LINE_SPACING` are `ReleaseSlider` with range 0.5–2, step 0.01 and format `"0.00 x"`. The live write is `SetAdjust`, and the release is `ConfMgr.RequestSave()`.
  - **Rename and delete**, shown for `IsCustomFont(Current)`: a `Text` `FONT_NAME` holding the pending name (limit 40, `Undoable = false`); a button-only `FONT_RENAME`; and `Controls.Danger(card, "", "FONT_DELETE", …, o => o.Id = "FONT_DELETE")`. `Danger` is already the classic two-click "Sure?" (Facet's own word, Korean "정말요?"), so no popup follows it.
  - Messages go to a `Controls.Status` line: `TextMuted` for added, renamed and deleted; `Danger` for the errors.
  - **`Face`** caches a `FontAsset` per name, made with `FontAsset.CreateFontAsset(sourceFontFile)` from the classic `ItemFont`'s TMP font: `FontManager.UiFont` for `UiDefault`, else `FontManager.GetFont(name)` (`PageSettings.Font.cs:41,106`). It is `null` (the default face) only when that font has no source file.
  - The open page already rebuilds on `OnFontCatalogChanged`.
- **Settings Window Font card** (`SETTINGS_FONT`).
  - `SETTINGS_FONT_DROPDOWN` over [UiDefault, SameAsOverlay, fonts…], with tooltip `DESC_SETTINGS_FONT` and the same `Face`.
  - The two adjust sliders have Ids `FONT_SCALE#2` and `FONT_LINE_SPACING#2`. They are shown while `SettingsAdjustTarget()` is not null.
- **Updates card** (`UPDATES`).
  - `Controls.Dropdown<UpdateChannel>` `UPDATE_CHANNEL_LABEL`, with tooltip `DESC_UPDATE_CHANNEL` and the classic write (`Conf.UpdateChannel`, `RequestSave`, `UpdateLaunchPrefs.Write()`).
  - A button-only `CHECK_FOR_UPDATES`, disabled while checking or installing.
  - **Info rows.**
    - `UPDATE_STATUS` gives the status table's text with tone `Danger` for Failed, `Accent` for Available and Installed, and `TextMuted` otherwise.
    - `UPDATE_PROGRESS` reads `"{round(p·100)}%"` while installing with p ≥ 0. Facet has no meter part, so the classic bar becomes this percentage.
    - `UPDATE_VERSION` gives the version line while an update is available.
  - **Buttons.** `UPDATE_NOTES`, `UPDATE_SKIP` and `UPDATE_INSTALL` show while an update is available; `UPDATE_UNDO` while skipped. `UPDATE_RESTART` shows while installed and `GameRestarter.Available`. It asks through `Popup.Confirm(owner, "UPDATE_RESTART", "UPDATE_RESTART_CONFIRM", …)`, keys and not `Tr(…)` results, because Facet translates through the host; a failed restart shows `UPDATE_RESTART_FAILED` in the status.
  - `UpdateService.OnChanged` refreshes the surface while the card is attached.
- **The toast.** `UpdateToast.OpenSettings` is unchanged and still opens the classic page.

- [ ] **Step 1: Write the failing section** `SettingsUpdatesFont`. It opens `FacetBridge.OpenNewMenu(CorePages.SettingsPageKey)`, then runs:
  - `Parity` over `UPDATE_CHANNEL_LABEL`, `CHECK_FOR_UPDATES`, `FONT_DROPDOWN`, `FONT_ADD`, `FONT_SCALE`, `FONT_LINE_SPACING` and `SETTINGS_FONT_DROPDOWN`. The update-state buttons are hidden while the status is neither Available, Skipped nor Installed (else `INFO`).
  - `Covers` for `settings.main`, scoped by `only` to the 13 keys of `LeftClassic` at HEAD: `UPDATES`, `CHECK_FOR_UPDATES`, `UPDATE_NOTES`, `UPDATE_SKIP`, `UPDATE_INSTALL`, `UPDATE_UNDO`, `UPDATE_RESTART`, `FONT`, `FONT_SCALE`, `FONT_LINE_SPACING`, `FONT_RENAME`, `FONT_DELETE`, `SETTINGS_FONT`. Its `renamed` maps `FONT`, `UPDATES` and `SETTINGS_FONT` to `menu-settings-<key>`. `FONT_SCALE` and `FONT_LINE_SPACING` are each listed twice and find `#2`. (`FONT_RENAME_BTN` is never indexed: `PageSettings.Font.cs:86` relabels it `FONT_RENAME`.)
  - `Searched` and `Translated`.
  - `"settings.main: the font rename and delete rows show exactly for a custom font"`.
  - `"settings.main FONT_SCALE: a write here moves the font adjust and saves"`. It writes through the slider input and restores in `finally`.

  It never changes the font or the channel, and never presses Check for updates.
- [ ] **Step 2: Run it.** Expected: FAIL, no Updates or Font cards.
- [ ] **Step 3: Implement both partials and the Lang key.** Delete the classic-link card and `LeftClassic`. Add `"FONT"` and `"SETTINGS_FONT"` after `"MENU_GROUP_APPEARANCE"` in `SettingsCardKeys`, and `"UPDATES"` after `"MENU_GROUP_MAINTENANCE"`.
- [ ] **Step 4: Replaced checks.**

  | Baseline check (removed) | Replacement |
  |---|---|
  | `search finds a row the moved Settings page leaves to the classic menu for "check for updates"` | `search finds the Updates card's row for "check for updates" on Settings` (`h.PageRef != null && h.Key == "CHECK_FOR_UPDATES"`) |
  | `a row the moved Settings page leaves to the classic menu: within 3 frames the classic menu opens on its page, the new one hidden` | `its result opens Settings with Check for updates in view` (the `SearchMovedRow` pattern) |
  | `a row the moved Settings page leaves to the classic menu: closing the classic menu brings the new one back` | none |
  | `the updates-and-fonts row opens the classic menu on Settings` (`Settings.cs`) | `no row on Settings opens the classic Settings page` (no `menu-settings-classic`, no `MENU_SETTINGS_CLASSIC-input`) |

- [ ] **Step 5: Run the checks and both markers in run A.** Expected:
  - `facet-pages-selftest`: `fail=0`;
  - `facet-selftest`: the diff shows Tasks 5 and 7's lines plus this table's. `Settings shows its cards in order` passes with the new keys, and `SettingsFromToast` passes unchanged;
  - the guard is empty.
- [ ] **Step 6: Commit (Q).**
  - `feat: move Settings' font cards to the new menu`;
  - `feat: move Settings' updates card to the new menu`;
  - `refactor: drop the classic link for Settings' updates and fonts`;
  - `test: check Settings' updates and font cards`.

---

### Task 11: Final runs, docs and report

**Files:**
- Modify: `Q/agents/project.md`.

- [ ] **Step 1: Offline checks.**
  - Run "Checks per Quartz task" and the IL2CPP build in Q.
  - Run `./test.sh` in F.
  - Run the classic guard.
  - Expected: all pass, and the guard prints nothing.
- [ ] **Step 2: Run A, all four markers.** Expected:
  - `prism-selftest` and `facet-level-selftest` equal their Task 1 lists exactly;
  - `facet-selftest` differs from Task 1's only by the lines of the tables in Tasks 5, 7 and 10;
  - `facet-pages-selftest` passes with `fail=0`;
  - every snapshot `diff` prints nothing.
- [ ] **Step 3: Run C** with `facet-selftest` and `facet-pages-selftest`. Expected:
  - `fail=0`;
  - `[perf] new menu first open` ≤ 50 ms and the closed tick ≤ 2 µs;
  - md5s identical after the move-back.
- [ ] **Step 4: Docs.** In `Q/agents/project.md`'s new-menu paragraphs (around :205):
  - name the marker `facet-pages-selftest`, what it checks, and that it is one of the "one marker per launch" set;
  - list the moved categories, and add `LeftClassic`'s removal;
  - add the rule "a moved page's builder writes nothing and subscribes only while attached";
  - add the `feature_<id>` header hotkey.

  Commit `docs: describe the form pages and their self-test`.
- [ ] **Step 5: Report.** Give:
  - the commits per repo;
  - the PASS counts and `[perf]` numbers, `index build with every form page moved` among them;
  - the replaced checks (old name, then new);
  - any `Covers` `omitted` entries and their reasons;
  - any file a snapshot diff found.

  Also note:
  - Quartz cannot ship this until a PrismLib release carries Facet 0.2 with these parts;
  - the roadmap tick is the program's to make, not this plan's.

---

## Self-review

- **Spec coverage.**

  | Spec item | Where |
  |---|---|
  | G4's 22 page keys in roadmap order | Tasks 5 (Visuals), 6–7 (Gameplay), 8 (Tweaks, Editor), 9 (TUF settings) |
  | "Pages and order": Settings › Updates and Font | Task 10 |
  | G5 item 10: mask tile grid and dual range | Tasks 2–3 |
  | G5 item 10: image card grid, search-bound list, scroll-end hook | plan 17 |
  | Parity: labels and Korean | `Covers`, `Parity`, `Translated`, with keys kept |
  | Parity: ranges and live apply | the inventory, `ReleaseSlider`, `Saved` |
  | Parity: search | `Searched`, `SearchKorean` |
  | Hotkeys | `Hotkeys`, `HeaderHotkey`, the `Hotkey`/`HeaderHotkeyCheck` checks |
  | PartlyMoved | none here; Settings leaves `LeftClassic` |
  | "Anti-goals": the classic menu | the guard, `ClassicSees` |
  | "Anti-goals": first open | Task 11 run C |
  | Suite decision 5: judgement colour tiles | `JudgementTiles` |
  | Suite decision 6: a preview for every on-screen feature | Practice's registration |
  | Suite decision 3: the hotkey keeps the old flow | untouched |
- **Rulings made here.**
  - zh-CN gets no new keys: it is translator-owned, and the spec says en-US + ko-KR.
  - Countdown uses one `Range`, which turns the classic push on release into a live push and gives one undo for both ends.
  - Practice gets a preview registration.
  - The update toast stays classic.
  - "Add custom font…" is a row, not a dropdown item.
  - Font delete keeps its two clicks through `Controls.Danger`; Restart's two clicks become `Popup.Confirm`.
  - Classic search also found headings and hint text. The new index finds a heading's rows through the card or section context, and hint text is not searchable.
  - The classic Restriction page stops writing mode 1 over a stored 2 on build: the search index builds it, and the new page's next save would put the 1 on disk. The change is one local in that file.
  - A judgement tile grid has its own titled card, because Facet keeps a card's All and None only under a title. Hide Judgements' is the new `HIDEJUDGEMENTS_TILES`, Restriction's the existing `JR_MODE_CUSTOM`. Planet Colors' slot card has no title, since no key says "Planets".
  - Restriction sections store Start and End apart, so a stored Start > End is possible. `Controls.Range` shows it swapped and writes min/max on the next edit; the runtime `Contains` already reads min/max.
  - Restriction and Practice item titles are formatted once (`string.Format(Tr(…), n)`): plan 12's `Section` takes a string, so a language switch relabels them only when the page rebuilds.
  - A capture row ends its capture on `Surface.Hidden` as well as on detach, because hiding the menu detaches nothing.
  - Amber and green map to Danger and Accent.
  - The update progress bar becomes a percentage.
  - Key Limiter's profile rows record no undo.
  - List items carry an undo document.
  - Ten baseline checks whose subject moves are removed; eight get replacements under new names, and the two "closing the classic menu brings the new one back" checks go with nothing classic left to open.
  - The pages get their own marker, so `facet-selftest` keeps its list.
- **Types.** `ReleaseSlider`, `Key`, `Chord`, `CaptureButton`, `FilePick`, `ItemKey`, `ItemDocument`, `JudgementTiles.Row`/`Grid(page, titleKey, mask, defaultMask, rows, save, more)`, `MaskTiles`/`SetAll`, `Covers(…, only)` and `Controls.Range`/`RangeOptions.HighId` are spelled the same in every task that uses them.
