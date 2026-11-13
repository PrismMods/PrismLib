# Quartz's non-form pages (plan 17) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The pages left in Quartz's classic menu that are not settings forms draw in the new menu, with exact classic parity:
- TUF Levels and TUF Packs: the search-bound list, image cards with async cached thumbnails, scroll-end paging, filters and sort, launch with the classic dismissal, download and install states, errors and offline;
- the Panels list, reordered with Facet's `Reorder<T>`;
- Profiles, Import, Addons (settings tabs drawn natively through a reflection-to-`Form` adapter; custom addon pages keep a classic card) and Developer.

Parity covers labels, Lang keys, ordering, live apply, saving, search, Korean, side effects and failure paths. When it lands, every classic page is drawn natively or stays classic for a reason the spec gives, and `PartlyMoved` is empty.

**Architecture:**
- **Facet first** (`facet-0.2`): the parts only these pages use, each with a BCL rule file tested offline and a Gallery autotest section.
  - `Controls.ImageCards<T>`: responsive cards over an image the consumer hands in when it is ready, asked only for cards near the viewport.
  - `Controls.SearchList`: a search row bound to a query, the list's loading, error, empty and footer states, and paging through `Ui.ScrollEnd`.
  - `Field.Id`, `Field.Committed` and `Field.UndoDocument` on `Form`, which the addon adapter needs; `RangeOptions.Names` and `RangeOptions.Track` on plan 16's `Controls.Range`, which TUF's difficulty filter needs; `ReorderOptions<T>.DragFromText` on plan 12's `Reorder<T>`, which the Panels list needs.
- **Plans 11 and 16's moved-page pattern.** Each page is a builder in a category folder under `Quartz/UI/FacetUi/` (`CorePages/`, `TufPages/`, plus plan 11's `OverlayPages/Panels.cs`). It registers in `QuartzShell.Moved`. Feature pages frame through `ShellPage.Feature`; core pages through `QuartzShell.Header`. Row Ids are the classic Lang keys.
- **One seam for side effects.** Every button that writes, deletes, launches, opens a dialog or reaches the network calls `QuartzShell.Do("<name>", run)`, and `run` holds the whole effect, deferred work included. In DEBUG a self-test sets `QuartzShell.Doing` to record the name and skip `run`. Release builds run `run` and nothing else.
- **A self-test run never reaches the network.** A DEBUG-only `SelfTestDoor`, installed for every self-test run, answers TUF's fetches and thumbnail requests from fixtures, holds back TUF's daily update check and the addon update check, and blocks and counts any request method a run still reaches. Release builds compile none of it.
- **Addons.** `RegisterSettingsTab` and `RegisterTopLevelSettingsTab` also record their tab in a registry (`AddonSettingsTabs`). The page dispatch draws a recorded tab with `AddonForm`, which maps members to `Form` fields by the BCL rules in `AddonFieldRules`. A custom `RegisterTab` page has no record, so it keeps plan 14's classic card. The addon SDK does not change.
- **Hand-off checks keep a classic page.** No core page stays classic after this plan, so the checks that used Profiles as "a classic page" move to a DEBUG fixture page, `addon.selftest.classic`, which stands in for a custom addon page (Task 5).

**Tech Stack:**
- Facet: `netstandard2.1`, `dotnet build`; `mcs` + `mono` for `./test.sh`; the Gallery autotest through `tools/ingame.sh`.
- Quartz: SDK csproj, C# 12, `dotnet build`, CI stubs, `scripts/test.sh` (`Quartz.Tests`).
- The rig: macOS with MelonLoader + UMMBridge.

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read:
- G4 (the pages, exact parity) and G5 item 10 (image card grid, search-bound list, scroll-end hook);
- "Anti-goals" and "Constraints" ("Licences", "Quartz Lang: en-US + ko-KR, Korean in -요");
- "Calls made after review" › "Pages and order" (the Addons call; G4-only parts open the G4 plan) and › "Editor behaviour" (an undo step is bound to the document it was recorded on).

Also read plan 11 (`2026-11-07-11-quartz-overlay-pages.md`) and plan 16 (`2026-11-13-16-quartz-settings-pages.md`) for the moved-page pattern and the `facet-pages-selftest` helpers, and plans 12 and 14 for the APIs below.

**Inventory:** `2026-11-13-17-quartz-non-form-pages/inventory.md` beside this file. It lists every classic control, list, card, dialog, async load, cache and side effect of each page, with the recon's errors corrected (its section 0.4). Each page task builds from its section. Where the plan and the inventory differ, the plan wins.

**Paths:**
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (branch `facet-0.2`; Tasks 2–4);
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`; Task 4's Facet refresh only);
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`; Tasks 4–14);
- **R** = `/Users/preluminance/Coding/PrismMods/PrismLib` (this plan's docs checkout; Task 14's roadmap only);
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`;
- **D** = `$G/UserData/Quartz`;
- **B** = `$HOME/Prism-plan17-baseline` (Task 1 creates it).

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

## What earlier plans give this one

Plans 12–16 execute before this one. Task 1 stops with NEEDS_CONTEXT if any member below is missing at HEAD, and records the exact signatures of the Quartz members in `$B/apis.txt`; every task uses them as recorded.

```csharp
// Facet (plan 12)
public static Reorder<T> Controls.Reorder<T>(VisualElement parent, Action<ReorderOptions<T>> configure) where T : class;   // in Facet/Controls.Lists.cs
//   ReorderOptions<T>: Items, Key (Func<T, string>), Text, Selected, Active, Select, Move(from, to), Rename, Menu, Add, Title, TitleMenu, Vertical, Build
public static Toolbar Controls.Toolbar(VisualElement parent);   // Toolbar.Search(changed, placeholder), Toolbar.Chips<T>(bind, values, text)
public static Control<T> Controls.Chips<T>(VisualElement parent, Bind<T> bind, IList<T> values, Func<T, string> text, Action<Options<T>> configure = null);
public static VisualElement Controls.Repeat<T>(VisualElement parent, Func<IReadOnlyList<T>> items, Func<T, string> key, Action<VisualElement, T> build);
public static VisualElement Controls.When(VisualElement parent, Func<bool> shown);
public static VisualElement Controls.Live(VisualElement parent, Func<object> key, Action<VisualElement> build);
public static VisualElement Controls.Section(VisualElement parent, string title, Action<SectionOptions> configure);   // SectionOptions.Open
public static Control<T> Controls.Dropdown<T>(VisualElement parent, string label, Bind<T> bind, IList<T> values, Func<T, string> text, Action<DropdownOptions<T>> configure = null);
public static Control<string> Controls.Info(VisualElement parent, string label, Func<string> value, Action<InfoOptions> configure = null);   // InfoOptions.Tone
public static StatusLine Controls.Status(VisualElement parent);
public static Popup Popup.Open(...); public static Popup Popup.Menu(...);   // plan 12 Task 5, as declared there
public static IDisposable Ui.Every(VisualElement e, int ms, Action tick);
public static void Ui.WhileAttached(VisualElement e, Action attached, Action detached);
public static IDisposable Ui.Pointer(VisualElement e, Action<Vector2, int> down, Action<Vector2> move = null, Action<Vector2, int> up = null);
public bool ControlOptions.Undoable; public Func<object> ControlOptions.UndoDocument;   // an undo raises the row's Committed
// Facet (plan 16)
public static Control<Vector2> Controls.Range(VisualElement parent, string lowLabel, string highLabel, Bind<Vector2> range, Action<RangeOptions> configure = null);
//   RangeOptions: Min, Max, Step, Format, HighId (Id defaults to lowLabel, HighId to highLabel)
// Quartz (plan 14), by name: QuartzShell.Header (takes a null `on` for a page with no switch), FeatureFrame, ClassicCard, SettingsCard,
//   OpenClassic(int), Go, Changed, Surface, Nav, Label(localeKey, title); QuartzSuite.BuildPage; FacetBridge.MenuAvailable, NewMenuVisible,
//   OpenNewMenu, HideNewMenu
// Quartz (plan 16), by name: ShellRows.ReleaseSlider, Text, Info, ItemKey(object item, int index), ItemDocument, FilePick, Hotkeys; PageRules;
//   FacetSelfTestChecks.FormPages: FormPage, OnPage, Covers(…, renamed, omitted, …), Searched, Translated, Saved, ClassicSees, ThrowawayBuilds, FormPageKeys
// Quartz (plan 11 and HEAD): ShellPage.Feature(p, featureId, titleKey, descKey, overlayId, cards, …), whose header Id is titleKey;
//   FacetSelfTestChecks.Parity, EditorLink; FeatureService.SetEnabledForRun
// QuartzShell keeps Moved, PartlyMoved (= {"overlay.panels"} after plans 13 and 16), ClassicRows, Writes.
```

**Files the earlier plans also touch.** Every task re-reads these at HEAD before editing. Where this plan quotes a line, HEAD wins:
- `QuartzShell.Pages.cs`, `ShellPage.cs`, `QuartzSuite*.cs` (plan 14);
- `FacetSelfTestChecks*.cs`, `FacetSelfTest.cs`, `Core/QuartzRuntime.cs` (plans 13, 14, 16);
- core `Resource/Export/Lang/{en-US,ko-KR}.json` (append beside the earlier plans' keys).

## Global Constraints

- **Repositories and branches.**
  - Tasks 2–4 commit in F. Task 4 also commits P's tracked `lib/Facet.0.2.dll` as `chore: refresh Facet 0.2`, naming that file only.
  - Tasks 4–14 commit in Q. Task 14 edits R's `docs/superpowers/plans/roadmap.md` and leaves it uncommitted: R is on `main`, and the roadmap tick is the program's to commit (as plan 16 left it).
  - Q's `lib/` copies are gitignored and refreshed without committing. Topaz, Sapphire and CamDisplay are read only.
  - **Never push. Never stash, reset (not even the index) or switch branches.**
- **Commits.**
  - Conventional Commits, split finely; every commit builds, the Quartz stub build included.
  - **No `Co-Authored-By` trailer and no AI attribution of any kind**, whatever a tool or reminder suggests (each repo's `agents/commits.md` forbids it).
  - Commit only the task's own files, named in `git add`, never `-A`.
  - No private ruling, ledger or review ids (letter-and-number codes) in code, comments, docs or messages. Cite the spec by section (G4, G5, "Calls made after review").
- **Licences** (spec "Constraints").
  - Facet and PrismLib are MIT; Quartz is GPL-3.0.
  - Facet's new parts are written fresh and name nothing from the game: the Gallery demos say "Alpha", "Beta", "Item 12", never TUF, level or panel words. `./test.sh` greps Facet for game terms.
  - Nothing moves Quartz code into Facet or PrismLib. Quartz's key viewer code (mostly koren's and square3ang's) is not touched. `Quartz/UI/FacetUi` is the user's own code.
- **Text** (spec "Constraints").
  - The one new Quartz key, `SECTION_SEASONAL`, goes into core en-US and ko-KR exactly as inventory section 0.3 pins it. zh-CN is translator-owned (`Q/agents/i18n.md`), so it gets nothing; every other row reuses a classic key, so Chinese shows wherever classic has it.
  - Classic's Developer page already looks that key up (`LocaleKeyFromText("SECTION", title)`), so its Seasonal section shows the new Korean too. This one classic label change is intended.
  - Quartz Korean ends in -요 for sentences. Facet adds no words; if a demo needs one, `Facet/Core/Words.cs` takes statements in -니다 and requests in -세요, checked with `grep -o '{ "[^"]*",' Facet/Core/Words.cs | sort | uniq -d` printing nothing.
  - Run `python3 scripts/validate_i18n.py Quartz/Resource/Export/Lang Quartz/Resource/Export/Lang/en-US.json` (exit 0) and `grep -o '"[A-Z_0-9]*":' <file> | sort | uniq -d` (nothing) on each Lang file a task touches.
  - A label whose key may not exist (an addon tab's title, an addon `[Section]`, a preset) goes through `QuartzShell.Label(key, fallback)`, so it never shows a raw key.
- **Parity** (spec G4).
  - A row's Id is its classic Lang key (inventory 0.2); a row inside a list item is `<KEY>#<n>`, n 1-based.
  - Labels, tips, order, defaults, ranges, formats, text limits, visibility, status texts and failure messages are the inventory's.
  - **Live apply.** "per-frame" applies on every write; "release" applies and saves once per committed change and per undo or redo (`ShellRows.ReleaseSlider`, or `Field.Committed` in the addon adapter). Colour rows drawn with `ShellRows.Colour` save on every write, as plan 11's do; the addon adapter's colour field saves on release, as classic's picker commits (Task 10).
  - **Destructive actions confirm as classic does:** an armed button whose second click acts (Profiles delete, no timeout; TUF delete, 4 s; Addons remove, no timeout). Panels' Delete Panel has no confirm, as classic.
  - **Rulings on parity** (each stated again in its task):
    - Profiles get no rename or duplicate: classic has neither, and G4 asks for parity. "Delete with confirm" is classic's armed button. Switching is classic's Select.
    - Profiles already carry `KeyViewerLayout.json` (inventory 2); Task 8 pins it, and nothing new is written.
    - Direction buttons show only the arrow, with no tint (classic tints Levels' when ascending and Packs' level sort when descending; the arrow already says it).
    - A launch that fails reopens the menu it was launched from (`UICore.Reopen`, Task 5). From the classic menu nothing changes.
    - The Import page's mode and part choices are its own session state, as classic's are its own.
    - Classic collapsibles become `Controls.Section`s with a fixed open state, as plan 16's do; classic's stored open state is not carried.
- **`Do` wraps the whole effect.** Everything that writes runs inside `run`, work the click defers with `MainThread.Enqueue` included: `Do(name, () => MainThread.Enqueue(…))`, never `MainThread.Enqueue(() => Do(name, …))`. Only the button's own disable and status text may run outside `run`.
- **A page builds without side effects.** The search index builds every moved page into a detached element on each rebuild. A builder never writes a setting, fetches, starts a scan, a poll or a web request, requests a thumbnail, builds a texture, or subscribes to an event at build. Each of those goes through `Ui.WhileAttached` or `Ui.Every`, and `ImageCards` builds no card body while detached. `ThrowawayBuilds` (plan 16, extended in Tasks 5, 6, 10 and 12) covers every page as it lands.
- **The classic menu does not change** (spec "Anti-goals").
  - `git -C Q diff --stat "$(cat $B/classic-base)" -- 'Quartz/Features/*/Page*.cs' 'Quartz/Features/Tuf/TufBrowserView*.cs' 'Quartz/Features/Tuf/TufPacksView*.cs' Quartz/Features/Tuf/TufBrowserUI.cs Quartz/Features/Tuf/TufPacksUI.cs Quartz/Features/Tuf/TufPreviewLayer.cs Quartz/Features/Tuf/TufSettingsUI.cs Quartz/Features/Tuf/TufRollbackDialog.cs Quartz/Features/Tuf/TufUnsavedDialog.cs Quartz/Addons/AddonSettingsUI.cs Quartz/UI/Nav/CorePages.cs Quartz/UI/Factory/ Quartz/UI/Generator/` prints nothing after every Quartz task. (`TufDifficultyRangeBar.cs` is left out: Task 12 makes four of its helpers internal, a visibility change only.)
  - The classic pages stay reachable: `UICore.Open` on each in-scope page's state still draws it (Task 14 checks every one).
  - The few non-page files this plan changes (`UICore.Visibility.cs`, `TufLevelActionRunner.cs`, `TufPreviewCache.cs`, `TufService*.cs`, `TufPackService.cs`, `TufApiClient.cs`, `TufPackApiClient.cs`, `TufDifficultyRangeBar.cs`, `AddonContext.cs`, `AddonUpdateCheck.cs`) change behaviour only when the new menu is involved or in DEBUG self-test runs; each task says how.
- **Quartz conventions.**
  - Files ≤ 500 lines. No silent catch: a log line, then `Diag.Ignore(e)` where it continues.
  - Namespace = folder. Every `FacetUi` file sits under `#if !IL2CPP`. Every test door and fixture sits under `#if DEBUG` as well.
  - The IL2CPP configs and the KeyViewer flavour still build. No file here names a PrismLib.UI type.
  - Outside `Quartz/UI/FacetUi/`, Facet is reached only through `FacetBridge`; `UICore` never names `QuartzShell`.
- **CI stubs.** Build `stubs/Stubs.proj`, then run `tools/gen-stubs.sh`. Commit only the Facet entries, restoring the known 0Harmony drift hunks from HEAD. `chore: regenerate stubs for Facet 0.2's image cards, search list and form fields` comes before the code that needs it (Task 4).
- **Checks per Quartz task.** All must pass:
  - `scripts/test.sh`;
  - `python3 scripts/check_conventions.py` (every line `ok:`);
  - the four CI build lines (`.github/workflows/ci.yml`, each with `-p:UseStubs=true -p:GamePath= -p:GameData=`), zero warnings;
  - the i18n checks above;
  - the classic-unchanged guard.

  Tasks 5, 6 and 14 add `dotnet build Quartz/Quartz.csproj -c Release_IL2CPP -p:AutoInstall=false` and a Release build whose output DLL shows none of `SelfTestDoor`, `FacetSelfTestFixture` or `QuartzShell::Doing` in `monodis --typedef` and `monodis --field`, and no `addon.selftest` in `strings`.
- **Checks per Facet task.** `./test.sh` ends `ALL PASS` with every grep guard passing (literal colours outside Paint, UI Toolkit event types in public signatures, game terms). The Gallery autotest ends `AUTOTEST DONE pass=N fail=0`.
- **Performance** (spec "Anti-goals").
  - The new menu's first open stays ≤ **50 ms** after warm-up (`[perf] new menu first open`, run C). The closed tick stays ≤ **2 µs**.
  - Each moved page's first build is logged `INFO [perf] page <key> first build: N ms`, informational.
  - Plan 16's `[perf] index build with every form page moved` stays ≤ Task 1's figure (`$B/done.txt`) + **5 ms** once the TUF pages are in it (Task 12).
  - TUF budgets (Task 12, run A): appending a page of 50 cards to 250 ≤ **12 ms**, with the 250 card elements untouched; `ImagesChanged` over 300 cards ≤ **2 ms**; the worst `TufPreviewCache.Pump` frame while the window's thumbnails decode ≤ **4 ms**; the worst frame while 300 cards scroll ≤ **33 ms**.
  - Facet budgets (Tasks 2–3, Gallery autotest): `ImageCards` with 300 items first build ≤ **40 ms**, `Refresh` with nothing changed ≤ **1 ms**.
- **Self-test parity.**
  - After every Quartz task, `facet-selftest` (run A) gives the previous task's sorted PASS list (Task 1's for Task 5) plus the checks this task adds, minus the checks its "Replaced checks" step names, whose replacements are present. A plain `diff` shows only those lines.
  - `fail=0`, and every `[perf]` budget holds.
  - `prism-selftest` and `facet-level-selftest` are compared in Tasks 1, 6 and 14 only; each gains only Task 6's `self-test run: no request left the machine` (and Task 12's in-level thumbnail check, if it landed in `facet-level-selftest`).
  - `facet-pages-selftest` keeps plan 16's PASS list and only grows; `fail=0`.
  - A baseline check is never loosened. One whose subject this plan moves is replaced in the same task, under a new name.
- **Safe side effects in tests.**
  - A self-test never downloads, installs, launches, deletes or restores a level, and never sends a request: from Task 6 on, `SelfTestDoor` answers TUF's fetches and thumbnails for the whole run, holds back TUF's daily check and the addon update check, and blocks any request method still reached (`self-test run: no request left the machine` pins it). It never opens a file dialog, Finder or a URL.
  - It never creates, applies, imports, exports or deletes a profile, never imports settings, never enables, disables, adds, reloads or removes an addon, and never recalibrates overlays. Each of those buttons is checked through `QuartzShell.Doing` (`Recorded`).
  - TUF fixture level ids are `int.MaxValue - n`, a range no TUF level has, so `MarkIfInstalled` never matches a player's level. Each TUF section puts its service back to a fresh session's state when it ends.
  - The only real writes are setting rows put back to their value (TUF sort, filters, grid and previews; addon fixture rows, which save to a counter), and a Panels panel the test creates, edits by reference and then deletes. The run's md5 compare proves each left nothing behind.
- **The rig** (every in-game step; plans 12, 14 and 16 hold too).
  - One game at a time. **Agents never quit any game.** The probes and self-tests quit the game themselves. A launch with no `DONE` within 5 minutes returns NEEDS_CONTEXT with the pid from `pgrep -x ADanceOfFireAndIce`.
  - The guard's wait runs as **its own call**: `cd F && WAIT_GAME=540 tools/rig-guard.sh wait` (Bash timeout 600000). It refuses a locked screen and waits for the player's own game to exit. The run itself follows in the next call with `WAIT_GAME=0`, within a **400000 ms** timeout.
  - Press Screen Time's "Ignore Limit". In a Steam cloud conflict choose LOCAL. Use computer use on the Steam or game window only.
  - `rig-guard.sh pre`/`post` back up and restore PrismLib's `settings.txt` and every settings file by md5, keeping the play stats: Quartz `KeyViewerLayout.json` counts, `PlayCount.json`, `CalibrationTimings.json` and Topaz `keycounts.txt`. The run block also snapshots every settings file under D at any depth.
  - Never write the player's Quartz Active setting or feature switches, except through the DEBUG-only run-scoped door the self-tests use (`OnPage`'s restore; `FeatureService.SetEnabledForRun`).
  - `dev.sh` always gets an explicit `REPOS`. Back up Quartz's runtime store before every AutoInstall build.

**The Facet in-game run** (Tasks 2–4). Call 1 (timeout 600000): `cd F && ./test.sh && ./build.sh`. Call 2: the guard's wait. Call 3 (timeout 400000): `cd F && WAIT_GAME=0 tools/ingame.sh`.

**The Quartz self-test run** (Tasks 1, 5–14). `M` is one of `facet-selftest`, `prism-selftest`, `facet-level-selftest` or `facet-pages-selftest`, one marker per launch; `<run>` is A or C.

Call 1, builds (timeout 600000; this dev refresh keeps `FORCE=1`, since F may hold the task's uncommitted work):

```bash
cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh
cd Q && FACET_ROOT=F FORCE=1 tools/update-facet.sh && DEV=1 tools/update-prismlib.sh
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
cd Q && scripts/build.sh Debug ML
cd F && tools/rig-guard.sh copies "F/Facet/bin/Release/netstandard2.1/Facet.0.2.dll"   # exit 2: refresh the listed copies first
```

Call 2: `cd F && WAIT_GAME=540 tools/rig-guard.sh wait` (timeout 600000).

Call 3, the run (timeout 400000):

```bash
cd F && WAIT_GAME=0 tools/rig-guard.sh wait && GUARD=$(tools/rig-guard.sh pre) && echo "$GUARD" > "$B/guard.<run>-$M"
KEEP='KeyViewerLayout.json|PlayCount.json|CalibrationTimings.json|layout.json|keycounts.txt'
snap() { (cd "$D" && find . -path ./Runtime -prune -o -type f \( -name '*.json' -o -name '*.xml' -o -name '*.txt' \) -print \
  | grep -Ev "/($KEEP)\$" | sort | while IFS= read -r f; do md5 -r "$f"; done); }
snap > "$B/<run>-$M.files.before"
cut -d' ' -f2- "$B/<run>-$M.files.before" | tar -czf "$B/<run>-$M.files.tgz" -C "$D" -T -
find "$D/Profiles" -type d | sort > "$B/<run>-$M.profiles.before"
# run C: the move-aside goes here (plan 14's "Runs")
if [ "$M" = facet-level-selftest ]; then mkdir -p "$B/save" && cp -p "$G/User/data.sav" "$G/User/data.sav.old" "$B/save/"; fi
rm -f "$D/$M.log"; touch "$D/$M"; open steam://rungameid/977950
# poll every 10 s, up to 300 s, for DONE in "$D/$M.log"; the self-test quits the game itself
# then wait up to 60 s for `pgrep -x ADanceOfFireAndIce` to find nothing (the game saves on quit)
grep -E '^(MODE|FAIL|INFO|DONE)' "$D/$M.log"; rm -f "$D/$M"
grep '^PASS ' "$D/$M.log" | sed 's/ - .*//' | sort > "$B/<run>-$M.pass.now"
if [ "$M" = facet-level-selftest ]; then cp -p "$B/save/data.sav" "$B/save/data.sav.old" "$G/User/" \
  && cmp "$B/save/data.sav" "$G/User/data.sav" && cmp "$B/save/data.sav.old" "$G/User/data.sav.old"; fi
# run C: put everything back here and compare md5s
cd F && tools/rig-guard.sh post "$(cat "$B/guard.<run>-$M")"
snap > "$B/<run>-$M.files.after"; diff "$B/<run>-$M.files.before" "$B/<run>-$M.files.after"   # expected: nothing
find "$D/Profiles" -type d | sort | diff "$B/<run>-$M.profiles.before" -                     # expected: nothing
```

If either `diff` prints anything, extract each changed or deleted file from the `.tgz` back into D, move each new file or directory into `$B/created-<run>-$M/`, and report every path. The step fails: a self-test leaves nothing behind. If the game is still running when call 3 ends, return NEEDS_CONTEXT with its pid and run the `post` line in the next call once it is gone.

**Runs** (plan 14's definitions):
- **A** is the rig as it is.
- **C** is Quartz alone. Record `md5 -r` of every file first, then move into `$B/aside-C/` whichever of these exists: `$G/Mods/CamDisplay.dll`, `$G/Mods/PrismLib/`; `$G/UMMMods/{Topaz,Sapphire,LayoutProbe,Facet,PrismLib}`; `$G/UserLibs/{PrismLib.UI.dll,Facet.0.1.dll,Facet.0.2.dll}`. After the run, remove the `Mods/PrismLib/` the bundle created, move everything back and compare md5s.

## Review Focus

1. **A page built for the search index does no work.** It must not fetch TUF pages, call `EnsureLoaded` (which also starts the daily update check), request a thumbnail, build a texture, run `AddonUpdateCheck`, build card bodies, or subscribe to `TufService.Changed`, `TufPackService.Changed` or `TufPreviewCache.Changed`. Pinned in Task 5 (`every page builds detached without a thumbnail request or a side effect`), Task 6 (`… without a request through the self-test door`), Task 2 (`ImageCards asks for no image while detached`, `a detached build calls Body zero times`) and Task 12 (`ThrowawayBuilds: tuf pages build with TUF off`).
2. **Nothing destructive fires by accident.** Profiles delete, TUF delete and Addons remove act only on the second click (TUF's arm lapses after 4 s); Profiles' Add, which applies the new profile, runs only after the name checks pass; a deferred effect stays inside `Do`; the Panels checks act only on the panel they made. Pinned in Tasks 5 (`Recorded intercepts a Do the click deferred to the next pump`), 8 (`profiles.main PROFILE_DELETE#n: the first click arms, only the second reaches Delete`), 10 (`addons.main ADDONS_REMOVE#n: …`), 11 (the reference assert before every `#n` action) and 12 (`tuf.levels: delete arms for 4 s, then lapses`).
3. **A failed launch comes back to the menu it left, and leaves an open menu alone.** `UICore.Reopen` after `Dismiss` from the new menu shows the new menu on its page with the classic menu shut; from the classic menu it is classic's `Open(true)`, as before; a failure before any `Dismiss` changes nothing; a second `Dismiss` with nothing open keeps the first's target. Pinned in Task 5 (`Reopen brings back the new menu Dismiss closed, on its page`, `Reopen with the new menu still open (no Dismiss) leaves it on its page and the classic menu shut`, `UICore.Reopen: a second Dismiss with nothing open keeps the new menu as the target`).
4. **Paging and thumbnails keep their cards and settle.** Appending a page keeps every existing card element (no rebuild); past the 300-texture cache, thumbnails stop asking instead of evicting each other forever; a card scrolled back after its texture was evicted asks again and never shows a destroyed texture; with only the new menu open inside a level, the preview pump still runs. Pinned in Task 2 (`ImageCards asks only for cards near the viewport`) and Task 12 (`tuf.levels: appending a page keeps the existing cards`, `tuf.levels: past 300 cards, thumbnails settle`, `… a card scrolled back after its thumbnail was evicted asks again`, `… thumbnails decode with only the new menu open in a level`).
5. **The addon adapter matches classic row for row.** Ids are classic keys, labels match classic's `SplitPascal` (enum options included), a slider and a colour save once per drag, `[ReloadRequired]` reloads once per commit, an empty nullable number writes null, bad text reverts, and an undo after the addon unloaded writes nothing. Pinned offline in Task 10 (`AddonFieldRulesTests`) and in game (`addon fixture: …` checks).

---

## File structure

```
F/Facet/Controls.ImageCards.cs  F/Facet/Core/CardMath.cs                    new       ImageCards, columns          Task 2
F/Facet/Controls.SearchList.cs  F/Facet/Core/ListMath.cs                    new       SearchList, ScrollEnd        Task 3
F/Facet/Form.cs  Controls.Range.cs  Controls.Lists.cs                       modified  Field.Id/Committed/UndoDocument, Names, DragFromText   Task 4
F/Facet.Mod/AutoTest.Lists.cs  GalleryLists.cs                              new       sections, demos              Tasks 2–4
F/Facet.Mod/AutoTest.cs  GalleryParts.cs  F/Facet/WarmUp.cs  F/tests/FacetTest.cs  F/README.md   modified            Tasks 2–4
P/lib/Facet.0.2.dll   Q/stubs/                                              modified  refresh, stubs               Task 4
Q/Quartz/UI/FacetUi/QuartzShell.Do.cs                                       new       Do, Doing                    Task 5
Q/Quartz/UI/UICore.Visibility.cs  Q/Quartz/Features/Tuf/TufLevelActionRunner.cs   modified  Reopen               Task 5
Q/Quartz/UI/FacetUi/FacetSelfTestFixture.cs                                 new       addon.selftest.classic       Task 5 (Task 10 adds the settings tab)
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.NonForm.cs                          new       Recorded, Reopen checks      Task 5
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.{Shell,HandOff,Pages,Search,FormPages}.cs  modified  replaced, extended  Task 5
Q/Quartz/Core/SelfTestDoor.cs  …Door.cs  FacetSelfTest.cs                   new/modified  DEBUG network door     Task 6
Q/Quartz/Features/Tuf/{TufApiClient,TufPackApiClient,TufPreviewCache,TufService,TufService.Fetch,TufService.Updates,TufPackService}.cs
  Q/Quartz/Addons/AddonUpdateCheck.cs                                       modified  door reads, guard            Task 6
Q/Quartz/UI/FacetUi/CorePages/{Developer,Profiles,Import}Page.cs            new                                    Tasks 7–9
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.CorePages.cs                        new                                    Tasks 7–9
Q/Quartz/Addons/AddonSettingsTabs.cs  AddonFieldRules.cs  AddonContext.cs  AddonUpdateCheck.cs   new/modified  registry, rules, callbacks   Task 10
Q/Quartz/UI/FacetUi/CorePages/{AddonsPage,AddonForm}.cs  …Addons.cs         new                                    Task 10
Q/Quartz.Tests/Addons/AddonFieldRulesTests.cs  Quartz.Tests.csproj  Program.cs  new/modified                     Task 10
Q/Quartz/UI/FacetUi/OverlayPages/{Panels,PanelsList,PanelsStats}.cs  …PanelsList.cs   modified/new              Task 11
Q/Quartz/Core/SelfTestDoor.cs  Q/Quartz/Features/Tuf/{TufService,TufService.Rollback,TufDifficultyRangeBar,TufPreviewCache}.cs   modified  test hooks, helpers, pump   Task 12
Q/Quartz/UI/FacetUi/TufPages/{TufCards,TufFilters,TufLevelsPage}.cs  …Tuf.cs   new                               Task 12
Q/Quartz/UI/FacetUi/TufPages/TufPacksPage.cs  …TufPacks.cs                  new                                    Task 13
Q/Quartz/UI/FacetUi/PageRules.cs  …Coverage.cs  QuartzShell.Pages.cs  Q/Quartz.Tests/UI/PageRulesTests.cs   modified/new  StaysClassic   Task 14
Q/Quartz/UI/FacetUi/QuartzShell.Pages.cs (Moved), …FormPages.cs (FormPageKeys, sections), QuartzSuite dispatch   modified   Tasks 7–13
Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json                            modified  SECTION_SEASONAL             Task 7
Q/agents/project.md   R/docs/superpowers/plans/roadmap.md                   modified                               Task 14
```

(`…X.cs` is `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.X.cs`.)

**API index:**

| Area | API | Task |
|---|---|---|
| Facet | `Controls.ImageCards<T>`, `ImageCards<T>` (`Root`, `Columns`, `Refresh`, `Redraw`, `ImagesChanged`), `ImageCardsOptions<T>`; internal `CardMath` | 2 |
| Facet | `Controls.SearchList`, `SearchList` (`Root`, `Body`, `Refresh`), `SearchListOptions`, `ListState`, `MoreState`, `Ui.ScrollEnd`; internal `ListMath` | 3 |
| Facet | `Field.Id`, `Field.Committed`, `Field.UndoDocument`; `RangeOptions.Names`, `RangeOptions.Track`; `ReorderOptions<T>.DragFromText` | 4 |
| Quartz | `QuartzShell.Do`, DEBUG `QuartzShell.Doing`; `UICore.Reopen` | 5 |
| Self-test | `FacetSelfTestFixture` (`addon.selftest.classic`, `SELFTEST_CLASSIC_ROW`); `NonForm` helper `Recorded` | 5 |
| Self-test | DEBUG `SelfTestDoor` (`Installed`, `Network`, `Fetch`, `FetchPacks`, `FetchPackLevels`, `Preview`, `NoAutoCheck`, `Fetches`, `Previews`, `UpdateChecks`, `Install`, `Defaults`, `Reset`); DEBUG `TufService.ForgetForTest`, `TufPackService.ForgetForTest` | 6 |
| Pages | `CorePages.DeveloperPage.Build`, `ProfilesPage.Build`, `ImportPage.Build`, `AddonsPage.Build`, `AddonForm.Build`; DEBUG `QuartzShell.ShowForTest` | 7–10 |
| Addons | `AddonSettingsTabs` (`Tab`, `Register`, `Remove`, `RemoveAddon`, `TryGet`, `Keys`); `AddonFieldRules` (`AddonFieldKind`, `Kind`, `Label`, `ParseNumber`); `QuartzShell.BuilderFor` | 10 |
| Panels | `OverlayPages.Panels.Page` (full), `PanelsList.Build`, `PanelsStats.Build` | 11 |
| TUF | DEBUG `SelfTestDoor.SnapshotCount`, `Snapshots`; DEBUG `TufService.NotifyForTest`; `TufPages.TufCards` (`Key`, `Image`, `ActionLabel`, `Actionable`, `Installed`, `Body`, `Below`, `Rollback`), `TufCardOptions`; `TufFilters.Build`; `TufLevelsPage.Build` | 12 |
| TUF | `TufPacksPage.Build` | 13 |
| Coverage | `PageRules.StaysClassic`; `QuartzShell.IsClassic` (internal) | 14 |

Added because no earlier plan has them: `Controls.ImageCards`, `Controls.SearchList` and `Ui.ScrollEnd` (G4's own parts); `Field.Id`, `Field.Committed` and `Field.UndoDocument` (the addon adapter cannot keep classic Ids, save on release or bind its undo to the tab without them); `RangeOptions.Names` and `RangeOptions.Track` (TUF's filter steps through named difficulties over a gradient); `ReorderOptions<T>.DragFromText` (a drag on a slider or a stat inside a panel must not move the panel); `QuartzShell.Do`, `UICore.Reopen` and `SelfTestDoor` on the Quartz side.

---

### Task 1: Baselines

**Files:**
- None in a repository. The task writes `$B/` only.

**Interfaces:**
- Produces `$B/heads.txt`, `$B/classic-base` (Q's HEAD), `$B/apis.txt`, `$B/A-{facet-selftest,prism-selftest,facet-level-selftest,facet-pages-selftest}.pass`, `$B/C-facet-selftest.pass` and `$B/done.txt` (every `DONE` and `[perf]` line, plan 16's `index build with every form page moved` among them).

- [ ] **Step 1: Record heads and check the earlier plans landed.**
  - `mkdir -p "$B"`; write `F`, `P`, `Q` and `R` HEADs into `$B/heads.txt`; `git -C Q rev-parse HEAD > "$B/classic-base"`.
  - Grep for each member in "What earlier plans give this one": Facet ones in `F/Facet/*.cs`, Quartz ones in `Q/Quartz/UI/FacetUi/*.cs`. Copy each Quartz member's declaration line into `$B/apis.txt`, and record whether `QuartzShell.Header` passes a null `on` through (HEAD's `PageHeader` call in `QuartzShell.Pages.cs` does).
  - Check `PartlyMoved` is exactly `{"overlay.panels"}`, and that `Moved` holds plan 16's 22 page keys and `tuf.settings`.
  - Any miss returns NEEDS_CONTEXT naming the missing members.
- [ ] **Step 2: Offline baselines.** `cd F && ./test.sh` (expect `ALL PASS`); `cd Q && scripts/test.sh` and `python3 scripts/check_conventions.py` (pass, all `ok:`).
- [ ] **Step 3: In-game baselines.** Run A with each of the four markers, then run C with `facet-selftest`. Rename each `.pass.now` to `$B/<run>-<marker>.pass`; append the `DONE` and `[perf]` lines to `$B/done.txt`. Expected: every run `fail=0`. A FAIL here is pre-existing: return NEEDS_CONTEXT with its lines, because the parity rule needs a green baseline.

---

### Task 2: Facet image cards

**Files:**
- Create: `Facet/Controls.ImageCards.cs`, `Facet/Core/CardMath.cs`, `Facet.Mod/AutoTest.Lists.cs`, `Facet.Mod/GalleryLists.cs` (a "Lists" Gallery page).
- Modify: `Facet.Mod/AutoTest.cs` (the section slot), `Facet.Mod/GalleryParts.cs` (the page entry), `tests/FacetTest.cs`, `README.md` ("Image cards"), `Facet/WarmUp.cs` (one `ImageCards` of 3 items in the throwaway window).

**Interfaces:**
- Consumes `Repeat`'s keyed refresh pattern (plan 12) and `Ui.WhileAttached`.
- Produces:

```csharp
public sealed class ImageCardsOptions<T> where T : class {           // not a Control, so no ControlOptions
    public Func<IReadOnlyList<T>> Items { get; set; }  public Func<T, string> Key { get; set; }
    public Func<T, Texture> Image { get; set; }                   // null = not ready; asked only for attached, displayed cards near the viewport
    public Action<VisualElement, T> Body { get; set; }            // the card's content, built once per key, only while attached
    public Action<T> Click { get; set; }                          // null = cards are not buttons
    public Func<T, Action<VisualElement>> Below { get; set; }     // full-width content after the card's row; null = none
    public Func<bool> Grid { get; set; }                          // null or false: one card per row
    public float MinWidth { get; set; } = 268f;  public int MaxColumns { get; set; } = 6;  public float Gap { get; set; } = 8f;
    public float Scrim { get; set; } = 0.5f;                      // darkening over an image, 0..1
    public float ImageMargin { get; set; }                        // the window around the viewport; 0 = one viewport height
}
public sealed class ImageCards<T> where T : class {
    public VisualElement Root { get; }  public int Columns { get; }
    public void Refresh();          // keys, columns, Below; asks Image for new cards in the window
    public void Redraw(T item);     // rebuilds one card's Body
    public void ImagesChanged();    // asks Image again for the cards in the window
}
public static ImageCards<T> Controls.ImageCards<T>(VisualElement parent, Action<ImageCardsOptions<T>> configure) where T : class;
internal static class CardMath { public static int Columns(float width, float minWidth, float gap, int max, int previous); }
```

- **Behaviour.**
  - **Keys.** On each `Refresh` the cards follow `Items` by `Key`: new keys build, gone keys go, kept cards move into place without a rebuild. A card's `Body` runs once, when the root is attached: a detached build makes keyed empty cards, and attaching fills them.
  - **Columns.** `CardMath.Columns` = `clamp(floor((width + gap) / (minWidth + gap)), 1, max)`, or `previous` when `width < 1`. Recomputed on the root's geometry change; a change regroups the rows without rebuilding a card. With `Grid` false or null it is 1.
  - **Below.** `Below(item)` content sits after the row that holds the item: after the card in one column, after the whole row in a grid. It is rebuilt when the item's `Below` turns from null to a builder or back, and on `Redraw`.
  - **Images.** The image fills the card behind its content, cropped to cover, under a scrim painted through `Paint` at `Scrim`. It fades in over 0.28 s through `Anim` (the motion hold applies).
  - **The image window** is the nearest ancestor `ScrollView`'s viewport grown by `ImageMargin` above and below (0: one viewport height); with no `ScrollView`, every card. `Image` is asked for a card when it enters the window (attach, scroll, geometry change, a `Refresh` that adds it), and again for the cards in the window on `ImagesChanged`. A card that leaves the window drops its image, so a texture its owner has since destroyed is never drawn; coming back asks again. Nothing is asked while the root is detached or not displayed. A texture is assigned only when the reference changes; null clears it.
  - **Clicks.** With `Click` set a card is a button (Submit and a still click); controls inside `Body` keep their own clicks.
  - A throwing `Image`, `Body` or `Below` leaves that card blank and logs once per key.
- **Gallery.** "Lists" page: 300 items "Item n" over gradient `Texture2D`s that `GalleryLists.cs` generates between two theme `Tokens` colours (no literal colour; the literal-colour guard covers `Facet/` only), a Grid toggle, an "Images" button that hands the textures in late.

- [ ] **Step 1: Write the failing offline test** in `tests/FacetTest.cs`:

```csharp
Check(CardMath.Columns(860f, 268f, 8f, 6, 2) == 3, "three columns fit 860 px");
Check(CardMath.Columns(267f, 268f, 8f, 6, 2) == 1, "a narrow width still has one column");
Check(CardMath.Columns(5000f, 268f, 8f, 6, 2) == 6, "columns stop at the maximum");
Check(CardMath.Columns(0.5f, 268f, 8f, 6, 4) == 4, "no width yet keeps the previous count");
```

Run `./test.sh`. Expected: FAIL, `CardMath` not defined. Implement `CardMath`. Expected: `ALL PASS`.
- [ ] **Step 2: Write `SectionImageCards`** in `AutoTest.Lists.cs`:
  - 300 items build attached; `[perf] image cards 300 first build: N ms` ≤ 40; `Refresh` with nothing changed ≤ 1 ms.
  - Appending 50 items keeps the first 300 card elements (`ReferenceEquals`) and builds 50 `Body` calls only.
  - Removing item 7 removes one card; moving item 3 to the end moves its element, no `Body` call.
  - At a root width of 860 px, Grid on gives 3 columns; at 300 px, 1. Rows regroup without a `Body` call.
  - `Below` on item 4 sits after the row holding item 4 (grid) and right after card 4 (one column).
  - `ImageCards asks for no image while detached` and `a detached build calls Body zero times`: a build into a detached element calls `Image` and `Body` zero times; attaching builds every body once.
  - `ImageCards asks only for cards near the viewport`: 300 one-column items of 50 px in a 600 px `ScrollView` (12 in view) ask `Image` for cards 1–24 on attach at the top (the view plus one view below; nothing lies above), ± one row; scrolling one view down asks for cards 25–36 only, ± one row.
  - Handing a texture in and calling `ImagesChanged` sets a card's background in view within one frame and fades it in; a null afterwards clears it; a card scrolled out of the window drops its texture and asks again when scrolled back; `[perf] image cards ImagesChanged 300: N ms` ≤ 2.
  - A throwing `Body` on item 9 leaves card 9 blank and logs one line; the others draw.
  - `Click` runs once per Submit; a toggle inside `Body` toggles without calling `Click`.
- [ ] **Step 3: Facet in-game run.** Expected: FAIL. Implement `Controls.ImageCards` and the Gallery page. Run. Expected: `fail=0`.
- [ ] **Step 4: README** ("Image cards", with the image-window and body-on-attach rules). Commit, one per part:
  - `test: pin the image card column rule`;
  - `feat: add image cards with late images and full-width rows below a card`;
  - `docs: image cards`.

---

### Task 3: Facet search-bound list and scroll-end hook

**Files:**
- Create: `Facet/Controls.SearchList.cs`, `Facet/Core/ListMath.cs`.
- Modify: `Facet.Mod/AutoTest.Lists.cs`, `Facet.Mod/GalleryLists.cs`, `tests/FacetTest.cs`, `README.md` ("Search list", "Scroll end").

**Interfaces:**
- Consumes `Controls.Toolbar`/`Toolbar.Search` and `Ui.WhileAttached` (plan 12).
- Produces:

```csharp
public enum ListState { Idle, Loading, Error, Empty, Ready }
public enum MoreState { None, Loading, Error, End }
public sealed class SearchListOptions {                               // not a Control, so no ControlOptions
    public bool Search { get; set; } = true;                          // false: no search row
    public Bind<string> Query { get; set; }  public string Placeholder { get; set; }  public int MaxLength { get; set; } = 128;
    public Action<Toolbar> Tools { get; set; }                        // controls after the search field
    public Func<ListState> State { get; set; }  public Func<string> Message { get; set; }   // Loading, Error, Empty text
    public string RetryLabel { get; set; }  public Action Retry { get; set; }          // Error: a button; null = none
    public Action<VisualElement> ErrorExtra { get; set; }             // more Error content, built when Error begins
    public Func<MoreState> More { get; set; }  public Func<string> EndText { get; set; }  public Action LoadMore { get; set; }
    public float EndMargin { get; set; } = 400f;
}
public sealed class SearchList { public VisualElement Root { get; } public VisualElement Body { get; } public void Refresh(); }
public static SearchList Controls.SearchList(VisualElement parent, Action<SearchListOptions> configure);
public static IDisposable Ui.ScrollEnd(VisualElement e, float margin, Action reached);
internal static class ListMath { public static bool NearEnd(float offset, float content, float viewport, float margin); }
```

- **Behaviour.**
  - **Search row.** A `Toolbar` whose search field writes `Query` on every change, holds `MaxLength`, is single line and not undoable; `Tools` adds after it. Escape in the field blurs first (Facet's rule).
  - **States.** `Body` (the consumer's list) shows only in `Ready`. `Loading` shows a spinner and `Message()`; `Error` shows `Message()` wrapped, the `RetryLabel` button when `Retry` is set, and `ErrorExtra`; `Empty` shows `Message()` muted. Each is re-read on `Refresh`.
  - **Footer** (in `Ready`): `More()` Loading → spinner; Error → the `RetryLabel` button calling `LoadMore`; End → `EndText()` muted; None → nothing.
  - **Paging.** `Ui.ScrollEnd(Body, EndMargin, …)` calls `LoadMore` when `More()` is None (more to fetch) and the state is `Ready`. `Refresh` runs the same end test once more, so a footer that goes from Error back to None with no scroll or geometry change still pages. The consumer still guards repeats, as classic does.
  - **`Ui.ScrollEnd`** finds the nearest ancestor `ScrollView` on attach. While `e` is attached and displayed, after a scroll change or a geometry change of `e` or the view, it calls `reached` when `ListMath.NearEnd` holds: content not taller than the viewport, or offset within `margin` of the end. At most once per frame. Disposing it, or detaching `e`, stops it.
  - The spinner turns through `Anim` and stops while hidden.

- [ ] **Step 1: Write the failing offline test:**

```csharp
Check(ListMath.NearEnd(0f, 500f, 600f, 400f), "content shorter than the view is at the end");
Check(!ListMath.NearEnd(0f, 3000f, 600f, 400f), "the top of a long list is not");
Check(ListMath.NearEnd(2000f, 3000f, 600f, 400f), "within the margin of the end is");
Check(!ListMath.NearEnd(1999f, 3000f, 600f, 400f), "just outside the margin is not");
```

Expected: FAIL, then `ALL PASS` after `ListMath`.
- [ ] **Step 2: Write `SectionSearchList`:**
  - Typing "be" writes the bind twice ("b", "be"); `MaxLength` 128 cuts a 200-character paste.
  - Each state shows only its own content; switching `Loading` → `Ready` shows `Body` within one refresh.
  - `Error` with `Retry` shows the button; Submit calls `Retry` once. `ErrorExtra` builds once per entry into Error.
  - A 50-item list in a 600 px view: scrolling to 2000 of 3000 calls `LoadMore` once; scrolling up and back down again calls it again; scrolling inside the top 1999 calls nothing.
  - A 3-item list shorter than the view calls `LoadMore` once on attach (classic's "content does not fill the view").
  - Detached, nothing is called; hidden (`display: none`), nothing is called.
  - `More` Error shows the retry button, which calls `LoadMore`; End shows `EndText`.
  - At the end of the list, `More` going Error → None with no scroll or geometry change: the next `Refresh` calls `LoadMore` once.
- [ ] **Step 3: Facet in-game run.** Expected: FAIL. Implement. Run. Expected: `fail=0`.
- [ ] **Step 4: README.** Commit:
  - `test: pin the scroll-end rule`;
  - `feat: add a scroll-end hook`;
  - `feat: add a search-bound list with loading, error, empty and paging states`;
  - `docs: search list and scroll end`.

---

### Task 4: Facet form fields, named range steps, text-row reorder drags; refresh P and Q

**Files:**
- Modify: `Facet/Form.cs`, `Facet/Controls.Range.cs`, `Facet/Controls.Lists.cs` (`Reorder`), `Facet.Mod/AutoTest.Lists.cs` (a `SectionFormFields`), `README.md` ("Form", "Range", "Reorder").
- P: `lib/Facet.0.2.dll`. Q: `stubs/` (Facet entries).

**Interfaces:**
- Produces:

```csharp
public string Field.Id;                 // null = Label, as before
public Action Field.Committed;          // after a committed change: once per slider drag, typed commit, toggle or choice change, undo and redo
public Func<object> Field.UndoDocument; // passed to the built control's ControlOptions.UndoDocument; null = none, as before
public IReadOnlyList<string> RangeOptions.Names { get; set; }   // steps are 0..Count-1; ends show names, read-only; Min/Max/Step ignored
public Action<VisualElement> RangeOptions.Track { get; set; }   // draws into the track under the span
public bool ReorderOptions<T>.DragFromText { get; set; }        // true: a drag starts only on the item's text row, never inside Build content
```

- **Behaviour.**
  - `Field.Id` sets the built control's `Id`; the label still translates through the owner host. With `Id` null nothing changes, so every existing `Form` caller builds as before.
  - `Field.Committed` hooks the control's `Committed`; `Set` keeps running on every write. `Field.UndoDocument` gives the control plan 12's undo binding: a step recorded on one document does nothing once the delegate returns another.
  - With `Names` set, `Controls.Range` snaps to whole steps from 0 to `Count − 1`; each end shows its name instead of a number field, and the row's value text is `names[low] + "  —  " + names[high]`. `Committed` fires once per drag, as before.
  - `Track` runs once after the track is built; the span and thumbs draw over it.
  - With `DragFromText`, a pointer-down inside an item's `Build` content (a slider, a nested `Reorder`) never starts this list's drag, so a nested `Reorder`'s drag moves only its own items. False keeps plan 12's behaviour.

- [ ] **Step 1: Write `SectionFormFields`:**
  - A `Form` field with `Label = "Alpha"`, `Id = "ALPHA_ID"` builds a control named `ALPHA_ID` showing "Alpha"; one with `Id` null is named "Alpha".
  - A Float field with a range: dragging calls `Set` on every frame and `Committed` once; an undo calls `Committed` once more.
  - A field whose `UndoDocument` returns a new object after an edit: an undo calls neither `Set` nor `Committed`.
  - A `Range` with `Names` "Name 1"…"Name 8": a drag from 2 to 5 shows "Name 3  —  Name 6" and commits once; the ends have no `-input` field.
  - `Track` runs once and its child sits under the thumbs.
  - A vertical `Reorder` of 3 with `DragFromText`, each item's `Build` holding a slider and a nested vertical `Reorder` of 3: a 40 px drag on a slider calls no outer `Move`; a drag in a nested list moves only its own items; a drag on an item's text row calls the outer `Move` once.
- [ ] **Step 2: Facet in-game run.** Expected: FAIL. Implement. Run `./test.sh` and the autotest. Expected: `ALL PASS`, `fail=0`. Commit:
  - `feat: let a form field keep its own Id, hear its commits and bind its undo`;
  - `feat: let a range step through named values over a drawn track`;
  - `feat: let a reorder list start drags only from an item's text`;
  - `docs: form fields, named ranges and text-row reorder drags`.
- [ ] **Step 3: Refresh P.** `cd P && FACET_ROOT=F tools/update-facet.sh` (F is committed, so no `FORCE`); build P (`./dev.sh` with the explicit `REPOS`); commit `lib/Facet.0.2.dll` alone as `chore: refresh Facet 0.2`.
- [ ] **Step 4: Refresh Q's stubs.** `cd Q && FACET_ROOT=F tools/update-facet.sh`, build `stubs/Stubs.proj`, `tools/gen-stubs.sh`; keep only the Facet entries (restore the 0Harmony drift hunks from HEAD); the four CI build lines pass. Commit `chore: regenerate stubs for Facet 0.2's image cards, search list and form fields`.

---

### Task 5: Quartz shared parts, the classic fixture page and the replaced checks

**Files:**
- Create: `Q/Quartz/UI/FacetUi/QuartzShell.Do.cs`, `FacetSelfTestFixture.cs`, `FacetSelfTestChecks.NonForm.cs`.
- Modify:
  - `Q/Quartz/UI/UICore.Visibility.cs` (`Dismiss` records which menu it closed; `Open` and `OpenAt` clear it; `Reopen`);
  - `Q/Quartz/Features/Tuf/TufLevelActionRunner.cs:182` (`UICore.Open(true)` becomes `UICore.Reopen()`);
  - `FacetSelfTestChecks.Shell.cs` (`ShellHandOff`, the classic-card title check), `FacetSelfTestChecks.HandOff.cs` (`PingPong`, `RebuildBehind`), `FacetSelfTestChecks.Pages.cs` (`SwitchedOffClose`, `ClassicLayoutRow`), `FacetSelfTestChecks.Search.cs` (`ShellSearch`);
  - `FacetSelfTestChecks.FormPages.cs` (`ThrowawayBuilds` gains the readings below).

**Interfaces:**
- Produces:

```csharp
internal static void QuartzShell.Do(string what, Action run);   // run, unless a DEBUG self-test's Doing returns true
#if DEBUG
internal static Func<string, bool> QuartzShell.Doing;            // null outside a self-test
#endif
internal static void UICore.Reopen();                            // nothing while a menu shows; else the menu Dismiss last closed
// self-test (DEBUG)
internal static class FacetSelfTestFixture { internal const string PageKey = "addon.selftest.classic", RowKey = "SELFTEST_CLASSIC_ROW";
    internal static IEnumerator Register(); internal static IEnumerator Unregister(); }
private static IEnumerator Recorded(Action<string, bool, string> check, string name, Action click, string want);   // NonForm
```

- **`Do`.** Every new-page action that writes, deletes, launches, loads or unloads, opens a dialog, Finder or a URL, or reaches the network runs through it, named `<page>.<action>[:<arg>]` (the names are listed in each page task), with the whole effect inside `run` (Global Constraints). `Doing` is read once per call. `Recorded` sets `Doing` to append the name and return true, clicks, waits 3 frames (two main-thread pumps, so a `Do` the click deferred is still intercepted), restores `Doing` in `finally`, and checks the recorded list is exactly `[want]`.
- **`Reopen`.**
  - `Dismiss` notes the menu it closes only when one shows: New when `FacetBridge.NewMenuVisible()`, else Classic when `IsOpen`, else it keeps the value it had. So the quiz overlay's `Dismiss` followed by the launcher's keeps the first's target.
  - `Open` and `OpenAt` clear it.
  - `Reopen` returns at once while `MenuShowing`: no `Dismiss` ran (the launcher's early failures complete before it), so the menu the launch came from is still up. Otherwise it calls `FacetBridge.OpenNewMenu()`, which keeps the shell's page, when the note is New and `FacetBridge.MenuAvailable()`; else `Open(true)`. Then it clears the note.
  - `UICore` reaches the new menu only through `FacetBridge`, so `Release_IL2CPP` still builds. Launched from the classic menu, a failed launch behaves as before.
- **The fixture page.** `Register` adds a `NavPage` `{ Key = PageKey, CategoryKey = CorePages.AddonsCategoryKey, Order = 999, Title = "Self-test", LocaleKey = "ADDON_SELF_TEST", OwnerId = "selftest", Build = one classic toggle "Self-test row" with id "selftest_classic_row", writing nothing }`. `ADDON_SELF_TEST` has no Lang entry, like a real addon page's key, so the title shows through `QuartzShell.Label`'s fallback. It then calls `UICore.Rebuild()` (as `AddonService` does after an addon registers, since `NavRegistry` alone rebuilds nothing) and waits up to 60 frames for its state and its search rows. `Unregister` calls `NavRegistry.RemoveOwner("selftest")`, then `UICore.Rebuild()`, and waits for the state to go. Only the checks that use it register it, so no other check sees it. It is a page with no `AddonSettingsTabs` record, exactly what a custom addon page is.

- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.NonForm.cs`, run from `facet-selftest`:
  - `Reopen brings back the new menu Dismiss closed, on its page`: new menu on `tuf.settings`, `UICore.Dismiss()`, both shut; `UICore.Reopen()`; within 2 frames the new menu shows `tuf.settings` and the classic menu is shut.
  - `Reopen brings back the classic menu Dismiss closed`: `UICore.Open(true)`, `Dismiss`, `Reopen`; the classic menu is open and the new one hidden.
  - `Reopen with the new menu still open (no Dismiss) leaves it on its page and the classic menu shut`: new menu on `tuf.settings`, `Reopen`; 2 frames later it is unchanged.
  - `UICore.Reopen: a second Dismiss with nothing open keeps the new menu as the target`: new menu on `tuf.settings`, `Dismiss`, `Dismiss`, `Reopen`: the new menu shows `tuf.settings`.
  - `Reopen after an earlier Dismiss from the new menu and a later Open of the classic menu reopens the classic menu`: new menu, `Dismiss`, `UICore.Open(true)`, the classic menu's own close, `Reopen`: the classic menu is open and the new one hidden.
  - `QuartzShell.Do runs its action unless a self-test intercepts it`: with `Doing` null a counter runs once; with `Doing` returning true it does not, and the name is recorded.
  - `Recorded intercepts a Do the click deferred to the next pump`: the click is `MainThread.Enqueue(() => QuartzShell.Do("selftest.deferred", () => counter++))`; the recorded list is `["selftest.deferred"]` and the counter stays 0.
- [ ] **Step 2: Replaced checks.** Each keeps its assertion with `addon.selftest.classic` as its subject, under the old name plus " (fixture page)" unless the table gives another. Old → new:

  | old (file, function) | new |
  |---|---|
  | `a classic page shows its title and the card that opens it` (Shell, `ShellHandOff`) | `… (fixture page)` |
  | `Open hands the page to the classic menu (close)`, `(escape)`, `(hotkey)` (Shell) | each `… (fixture page)` |
  | `closing the classic menu (close)`, `(escape)`, `(hotkey)` `brings the new one back on its page` (Shell) | each `… (fixture page)` |
  | `ping-pong 3: Open swaps back to the classic menu on that page` (HandOff, `PingPong`) | `… (fixture page)` |
  | `ping-pong 4: closing the classic menu brings the new one back` (HandOff, `PingPong`) | `… (fixture page)` |
  | `a rebuild behind a classic menu opened from the new one keeps it open, the new one hidden and the hand-back pending` (HandOff, `RebuildBehind`) | `… (fixture page)` |
  | `a classic menu opened from the new one closes to nothing once the switch went off` (Pages, `SwitchedOffClose`) | `… (fixture page)` |
  | `a classic page with an on-screen element (Practice) links to the layout editor, Profiles does not` (Pages, `ClassicLayoutRow`) | `a classic page with an on-screen element (Practice) links to the layout editor, the fixture page does not (fixture page)` |
  | `search finds a classic page's hit for "profiles"` and its two follow-ups (Search, `ShellSearch`) | `search finds a classic page's hit for "self-test" (fixture page)` and its two follow-ups `… (fixture page)` |
  | `search finds a classic row's hit for "recalibrate"` and its two follow-ups (Search, `ShellSearch`) | `search finds a classic row's hit for "self-test row" (fixture page)` and its two follow-ups `… (fixture page)` |

  Unchanged, with reasons: `ping-pong 5` (its subject is the new menu's close); `ShellLanguage` (Profiles keeps a `QuartzShell.Header` named `menu-header` once moved; Task 8 reruns it); `SettingsHandOffs` (it opens the classic Profiles page by state, which still exists); the plan 16 checks that only leave a page through `QuartzShell.Go("profiles.main")`.
- [ ] **Step 3: Extend `ThrowawayBuilds`** (plan 16) with readings taken before and after both throwaway builds of every `FormPageKeys` page:
  - the invocation lists of `TufPackService.Instance?.Changed` and `TufPreviewCache.Changed` (plan 16 already reads `TufService.Instance?.Changed`), each read from its backing field by reflection as `?.GetInvocationList().Length ?? 0` (a null field has no subscriber; a null instance is skipped): unchanged;
  - the `TufPreviewCache` entry count, and every `Doing` name recorded while the builds run (`Doing` records for their duration): zero.

  The check is `every page builds detached without a thumbnail request or a side effect ({count})`, a new check; the three existing `ThrowawayBuilds` checks keep their names and assertions.
- [ ] **Step 4: Run A (`facet-selftest`, then `facet-pages-selftest`).** Expected: FAIL (the new checks). Implement `Do`, `Reopen`, the runner line, the fixture and the retargets. Run again. Expected: `facet-selftest` = baseline − the old names + the new names + Step 1's seven checks; `facet-pages-selftest` grows by one. `fail=0`.
- [ ] **Step 5: Checks per Quartz task, the IL2CPP build, and the Release grep.** Commit:
  - `feat: route the new menu's side effects through one seam`;
  - `fix: reopen the menu a failed TUF launch came from`;
  - `test: stand a fixture page in for a custom addon page in the hand-off checks`;
  - `test: check a detached page build requests no thumbnail and fires no side effect`.

---

### Task 6: A self-test run that never reaches the network

**Files:**
- Create: `Q/Quartz/Core/SelfTestDoor.cs` (DEBUG), `FacetSelfTestChecks.Door.cs`.
- Modify, each change under `#if DEBUG`:
  - `Q/Quartz/Features/Tuf/TufService.Fetch.cs` (`Fetch` asks the door first), `TufService.Updates.cs` (`AutoCheckUpdates` returns while `NoAutoCheck`), `TufPackService.cs` (`FetchPacks` at the `FetchPacksAsync` call; `FetchPackLevels` in place of both fetch lines of `LoadPackLevels`);
  - `TufApiClient.cs`, `TufPackApiClient.cs` (the guard in each public request method), `TufPreviewCache.cs` (`Request` asks `Preview`; the guard in `DownloadAndBlur`);
  - `Q/Quartz/Addons/AddonUpdateCheck.cs` (`Check` returns at once while the door is installed);
  - `TufService.cs` and `TufPackService.cs` (`ForgetForTest`);
  - `FacetSelfTest.cs` (install at the run's start, the run-level check, `Reset` in `finally`), `FacetSelfTestChecks.FormPages.cs` (`ThrowawayBuilds` readings).

**Interfaces:**
- Produces:

```csharp
#if DEBUG
internal static class SelfTestDoor {
    internal static bool Installed;                                 // for a whole self-test run
    internal static int Network;                                    // request methods reached while Installed; each throws instead of sending
    internal static Func<string, TufSort, bool, int, TufDifficultyFilter, CancellationToken, Task<TufPage>> Fetch;
    internal static Func<string, TufPackSort, bool, int, int, CancellationToken, Task<TufPacksPage>> FetchPacks;   // query, sort, ascending, offset, limit (PageSize)
    internal static Func<TufPack, CancellationToken, Task<IReadOnlyList<TufPackItem>>> FetchPackLevels;            // stands in for the difficulties and the items fetch
    internal static Func<string, byte[]> Preview;                   // a thumbnail request's JPEG bytes, or null = failed
    internal static bool NoAutoCheck;
    internal static int Fetches, Previews, UpdateChecks;            // calls the door answered
    internal static void Install();    // Installed and NoAutoCheck true, Defaults(), counts 0
    internal static void Defaults();   // the three fetches answer empty pages, Preview answers null; the fields later tasks add go null
    internal static void Reset();      // everything null, false or 0
}
// TufService and TufPackService each gain:
internal void ForgetForTest();   // back to a fresh session: no levels or packs, no open pack, no paging, empty query, Idle; nothing fetched or saved
#endif
```

- **Behaviour.**
  - **For the whole run.** `FacetSelfTest`'s run start calls `Install()` before the first check, for every marker, and its `finally` calls `Reset()`. A section that swaps fixtures in calls `Defaults()` when it ends, never `Reset()`.
  - **Call sites.** Each DEBUG call site reads its field first; null means the real path. A call the door answers counts. `Fetch` stands in for `api.FetchAsync` (`TufService.Fetch.cs:29`); `FetchPacks` for `api.FetchPacksAsync` (`TufPackService.cs:120`, `PageSize` passed through); `FetchPackLevels` for both lines of `LoadPackLevels` (`difficulties ??= …FetchDifficultiesAsync` and `FetchPackItemsAsync`), so `difficulties` stays untouched.
  - **Thumbnails.** In `TufPreviewCache.Request`, after its "already known" test and before the source is read: with `Preview` set it counts `Previews`, marks the key Pending and enqueues the real `DecodeOnMain` with `Preview(key)`'s bytes (null marks it Failed). `DownloadAndBlur` never starts, so the thumbnail cache on disk is neither read nor written. Because the decode, blur, upload and eviction are the real ones, a fixture reproduces the cache's behaviour past 300 textures.
  - **The addon update check.** `AddonUpdateCheck.Check` returns at once while `Installed`, counting `UpdateChecks`: the classic Addons page calls it at build, and the search index builds that page.
  - **The guard.** While `Installed`, the top of every public request method of `TufApiClient` (`FetchAsync`, `FetchLevelAsync`) and `TufPackApiClient` (`FetchPacksAsync`, `FetchDifficultiesAsync`, `FetchPackItemsAsync`), and of `TufPreviewCache.DownloadAndBlur`, increments `Network` and throws `InvalidOperationException("no network in a self-test run")`; the callers' own catches turn that into their error state. A path the door misses therefore fails a check instead of reaching the network.
  - The classic index build's `EnsureLoaded` now fetches through the door's empty pages, so the TUF services sit Empty; `NoAutoCheck` keeps `LastUpdateCheckUtc` (and `Settings.json`) as it was.

- [ ] **Step 1: Write the failing checks** in `FacetSelfTestChecks.Door.cs`, run from `facet-selftest` with TUF on for the run (`FeatureService.SetEnabledForRun`, put back after):
  - `self-test door: a levels refresh reaches the door, not the network`: `TufService.Instance.Refresh()`; `Fetches` + 1, `Network` 0, the state Empty within 30 frames.
  - `self-test door: a pack list and a pack's levels reach the door`: `FetchPacks` answers one pack (id `"selftest-door"`) and `FetchPackLevels` an empty tree; `RefreshPacks()`, then `OpenPack` on that pack; `Fetches` + 2, `Network` 0; then `ClosePack()`.
  - `self-test door: a thumbnail request decodes the door's bytes and touches no disk`: `Preview` serves a generated 64×64 JPEG; `TufPreviewCache.Request("selftest-door", TufPreviewSource.Video("https://youtu.be/selftest"))` is Ready within 30 frames, `Previews` + 1, `Network` 0, and no `selftest-door.jpg` exists in TUF's thumbnail folder; then `TufPreviewCache.Clear()` and `Defaults()`.
  - `self-test door: AutoCheckUpdates starts no check`: `CheckingUpdates` stays false and `LastUpdateCheckUtc` is unchanged.
  - The section's `finally` calls `ForgetForTest()` on both services, `TufPreviewCache.Clear()` and `SelfTestDoor.Defaults()`, so no fixture data reaches a later section.
  - `self-test door: an addon update check stays home`: `AddonUpdateCheck.Check("selftest/none", "0.0.0", _ => {})`; `UpdateChecks` + 1, `Network` 0.
  - `self-test run: no request left the machine`: `FacetSelfTest` prints it at every run's end, every marker, before `DONE`: `Network == 0`, with the count in the detail.
- [ ] **Step 2: Extend `ThrowawayBuilds`** with `SelfTestDoor.Fetches`, `Previews`, `UpdateChecks` and `Network`, read before and after both throwaway builds: unchanged. The check is `every page builds detached without a request through the self-test door ({count})`, a new check.
- [ ] **Step 3: Run A with all four markers.** Expected: FAIL. Implement the door, its reads and the guard. Run again. Expected: `facet-selftest` = Task 5's list + Step 1's checks; `facet-pages-selftest` = its list + the Step 2 check + the run check; `prism-selftest` and `facet-level-selftest` = Task 1's lists + the run check. `fail=0`, and every run block's `diff` prints nothing.
- [ ] **Step 4: Checks per Quartz task, the IL2CPP build, and the Release grep** (no `SelfTestDoor`). Commit:
  - `test: answer TUF's fetches and thumbnails from fixtures in self-test runs`;
  - `test: block and count any request a self-test run still makes`.

---

### Task 7: Developer page

**Files:**
- Create: `Q/Quartz/UI/FacetUi/CorePages/DeveloperPage.cs`, `FacetSelfTestChecks.CorePages.cs`.
- Modify: `QuartzShell.Pages.cs` (`["developer.main"] = CorePages.DeveloperPage.Build`; DEBUG `ShowForTest`), `FacetSelfTestChecks.FormPages.cs` (append the key; call the section from `FormPages`), core `Resource/Export/Lang/{en-US,ko-KR}.json` (`SECTION_SEASONAL`).

**Interfaces:**
- Consumes `QuartzShell.Header` (with a null `on`), `Controls.Section`, `Controls.Toggle`, `Controls.Action`, `Controls.Info`, `QuartzShell.Do`, `Ui.WhileAttached`.
- Produces:

```csharp
internal static void CorePages.DeveloperPage.Build(VisualElement page);
#if DEBUG
internal static void QuartzShell.ShowForTest(string key);   // builds the key's page into the shell body as Go does, whether or not the rail shows it
#endif
```

- **Rows** (inventory 1): `QuartzShell.Header(p, "DEVELOPER", null)`; Sections `SECTION_UPDATER`, `SECTION_SEASONAL`, `SECTION_STATUS`, each `Open = true` (classic starts them expanded; its stored open state is not carried, as in plan 16). `DEV_SIM_UPDATE` toggle (`Do("developer.simulate:" + v, …)`), `DEV_CHECK` (`Do("developer.check", UpdateService.Check)`), `DEV_CLEAR_SKIP` (`Do("developer.clearskip", …)` then status refresh), `DEV_REFRESH` (status refresh), `DEV_APRIL_FOOLS` (`Do("developer.aprilfools:" + v, …)`).
- **Status.** One wrapped `Controls.Info` with classic's English text, read on build, on `DEV_REFRESH` and, while attached, on `UpdateService.OnChanged` (`Ui.WhileAttached` subscribes and unsubscribes), as classic's page follows the updater.
- The rail shows the page only when `Info.IsDev`, as classic. The rig's build is the "alpha" channel, so `ShowForTest` lets the checks run there.

- [ ] **Step 1: Write the failing section** `developer` in `facet-pages-selftest`. Whatever `Info.IsDev` is, it shows the page with `QuartzShell.ShowForTest("developer.main")` and builds the classic page off screen:
  - `Covers(check, "developer.main", …)` against the classic page's rows; `Translated` on `SECTION_SEASONAL` (ko-KR "시즌 이벤트");
  - `Recorded` for each of the four actions, and `developer.main DEV_REFRESH: the status reads as the classic page's` (string compare with the classic status);
  - `developer.main: the status follows UpdateService.OnChanged only while attached` (its invocation list + 1 while the page shows, back after leaving);
  - `developer.main is on the rail only when Info.IsDev`;
  - `Searched` on `DEV_CHECK` when `Info.IsDev`; otherwise `INFO developer.main: the search index follows the rail, so Searched needs a dev build`.
- [ ] **Step 2: Run A (`facet-pages-selftest`).** Expected: FAIL. Implement; add the key (en "Seasonal", ko "시즌 이벤트"); append `"developer.main"` to `FormPageKeys`. Run. Expected: PASS, `fail=0`; `facet-selftest` = Task 6's list.
- [ ] **Step 3: Checks per Quartz task.** Commit:
  - `feat: draw the Developer page in the new menu`;
  - `i18n: name the Developer page's Seasonal section`.

---

### Task 8: Profiles page

**Files:**
- Create: `Q/Quartz/UI/FacetUi/CorePages/ProfilesPage.cs`.
- Modify: `QuartzShell.Pages.cs` (`["profiles.main"]`), `FacetSelfTestChecks.CorePages.cs`, `FacetSelfTestChecks.FormPages.cs` (append the key; call the section).

**Interfaces:**
- Consumes `QuartzShell.Header`, `QuartzShell.Label`, `Controls.Text`, `Controls.Action`, `Controls.Repeat`, `Controls.Status`, `QuartzShell.Do`, `ShellRows.ItemKey`.
- Produces `internal static void CorePages.ProfilesPage.Build(VisualElement page)`.

- **Rows** (inventory 2), in classic's order:
  - `QuartzShell.Header(p, "PROFILES", null)`; `PROFILE_HINT` (muted, wrapped); `PROFILE_NAME` text field (placeholder, `MaxLength = 32`) with `PROFILE_ADD` beside it (tip `DESC_PROFILE_ADD`); `PROFILE_IMPORT`, `PROFILE_OPEN_FOLDER`, `PROFILE_RECALIBRATE` (tips as classic).
  - `PRESETS` card when the preset list is non-empty: one row per preset, label `QuartzShell.Label("PRESET_" + name.ToUpperInvariant(), name)` (only two presets have keys), `PRESET_APPLY#n`.
  - The status line, after the Presets card.
  - The profile list through `Controls.Repeat` keyed by name, in `ProfileManager.List()` order. The active row is marked with `Role.Accent` and has neither Select nor Delete; others have `PROFILE_SELECT#n`, `PROFILE_EXPORT#n`, `PROFILE_DELETE#n`.
- **Held lists.** The page keeps `profiles` (`ProfileManager.List()`) and `presets` (`ListPresets()`) in its own state, read on build, on attach and inside each action's `run` after its effect; the `Repeat` delegates return the held arrays, so a refresh pass reads no disk.
- **Actions.**
  - Add: `Sanitize`, then the classic status for invalid (`PROFILE_STATUS_NAME_INVALID`) or taken (`PROFILE_STATUS_NAME_TAKEN`). Otherwise, as classic, clear the pending name, the field and the status, then `Do("profiles.create:" + name, () => MainThread.Enqueue(() => { Create, then UICore.Rebuild(true) and QuartzShell.Changed(), or PROFILE_STATUS_CREATE_FAILED }))`.
  - Select: `Do("profiles.select:" + name, () => { block the button; MainThread.Enqueue(() => { Apply, then the same rebuild }); })`.
  - Apply Preset: `Do("profiles.preset:" + presetName, () => { block; MainThread.Enqueue(ApplyPreset, then the rebuild, or PROFILE_STATUS_PRESET_FAILED) })`.
  - Export, Import, Open Folder and Recalibrate run their classic code inside `Do("profiles.export:" + name | "profiles.import" | "profiles.folder" | "profiles.recalibrate", …)`, with the classic statuses. Export adds `.<EXPORT_EXTENSION>` unless the chosen path already ends in `.<EXPORT_EXTENSION>`, `.<LEGACY_EXTENSION>` or `.json`, as classic.
  - Delete: the first click arms (label `PROFILE_DELETE_CONFIRM`, Danger, no timeout); the second runs `Do("profiles.delete:" + name, …)`, clears the status and refreshes the list. A list refresh disarms.
- **Rulings.** No rename or duplicate (classic has neither; G4 asks for parity). Profiles already carry `KeyViewerLayout.json` (inventory 2), which the section pins; nothing new is written for it.

- [ ] **Step 1: Write the failing section** `profiles`. It lists the profiles directory (`Directory.GetDirectories(ProfileManager.ProfilesPath)`, sorted) at its start.
  - `Covers(check, "profiles.main", …)`; `Searched` on `PROFILE_RECALIBRATE` (the hit now opens the moved page) and on `PROFILES`; `Translated` on `PROFILE_ADD`.
  - `profiles.main: the list shows every profile in order, the active one marked without Select or Delete` (against `ProfileManager.List()` and `Active`).
  - `profiles.main PROFILE_NAME: holds 32 characters` (a 40-character paste keeps 32).
  - `profiles.main PROFILE_ADD: an empty name says PROFILE_STATUS_NAME_INVALID and creates nothing`; `… a taken name says PROFILE_STATUS_NAME_TAKEN and creates nothing` (the active profile's name), both under `Recorded` with nothing recorded.
  - `profiles.main PROFILE_ADD: a free name reaches Create once` (`Recorded`, name `selftest-<pid>`, `want = "profiles.create:selftest-<pid>"`), and the name field and status are empty after.
  - `profiles.main PROFILE_DELETE#n: the first click arms, only the second reaches Delete`, on the first non-active row, or `INFO` when the player has one profile.
  - `Recorded` for Select, Export, Import, Open Folder, Recalibrate and the first preset (or `INFO` without presets).
  - `profiles.main: a preset with no Lang key shows its folder name`: every preset row's label is its key's text or, without a key, its folder name; `INFO` when every preset has a key.
  - `profiles carry KeyViewerLayout.json`: `Path.GetDirectoryName(KvStore.LayoutPath) == MainCore.Paths.RootPath`, and the file name is not in `ProfileManager`'s excluded set (read by reflection).
  - `profiles.main: the section leaves the profiles directory as it found it` (the listing at its end equals the one at its start).
- [ ] **Step 2: Run A (`facet-pages-selftest`, then `facet-selftest`).** Expected: FAIL. Implement and register; append `"profiles.main"` to `FormPageKeys`. Run. Expected: PASS, `fail=0`; `facet-selftest` = Task 6's list, `ShellLanguage` included.
- [ ] **Step 3: Checks per Quartz task.** Commit `feat: draw the Profiles page in the new menu`.

---

### Task 9: Import page

**Files:**
- Create: `Q/Quartz/UI/FacetUi/CorePages/ImportPage.cs`.
- Modify: `QuartzShell.Pages.cs` (`["import.main"]`), `FacetSelfTestChecks.CorePages.cs`, `FacetSelfTestChecks.FormPages.cs` (append the key; call the section).

**Interfaces:**
- Consumes `QuartzShell.Header`, `Controls.Dropdown<T>`, `Controls.Toggle`, `Controls.Live`, `Controls.Status`, `QuartzShell.Do`.
- Produces `internal static void CorePages.ImportPage.Build(VisualElement page)`.

- **Rows** (inventory 3): `QuartzShell.Header(p, "IMPORT_HEADER", null)`; `IMPORT_HINT`; `IMPORT_RESCAN` (tip) re-reads the list; the status line; `IMPORT_NONE` when nothing is found. Per option `n`: the label, `IMPORT_DO#n`, `IMPORT_PROFILE#n` (tips). With a KeyViewer payload: `Controls.Dropdown<SettingsImportReplaceMode>` labelled `IMPORT_KV_MODE`, Id `IMPORT_KV_MODE#n`, values Replace all / Replace certain / Keep old (classic labels), default Replace all; under Replace certain, the five `IMPORT_PART_*#n` toggles (default on). Incompatible mods show the name and `IMPORT_NOT_COMPATIBLE`.
- **Order and reads.** Compatible options first, then incompatible mods, each sorted by `Label` with `StringComparison.OrdinalIgnoreCase`, as classic. The page holds both lists in its own state, read on build, on attach and on Rescan; `Controls.Live` is keyed by the held options' ids, so a refresh pass does no UMM reflection.
- **Actions.** `IMPORT_DO#n` and `IMPORT_PROFILE#n` run classic's `RunImport` logic inside `Do("import.run:" + optionId | "import.profile:" + optionId, () => { EnsureForKind; status IMPORT_ENABLING; MainThread.Enqueue(the import, then the classic result statuses) })`.
- **Ruling.** The mode and part choices are this page's own session state, as classic's are its own; neither persists. The dropdown takes `IMPORT_KV_MODE` as its label, so no new key.

- [ ] **Step 1: Write the failing section** `import`:
  - `Covers(check, "import.main", …)`; `Searched` on `IMPORT_RESCAN`; `Translated` on `IMPORT_HEADER`.
  - `import.main: the options match SettingsImporter's, compatible first, each sorted by label` (labels against `GetAvailableOptions` and the incompatible installed mods, each sorted as classic sorts them).
  - With a KeyViewer-payload option (else `INFO`): `IMPORT_KV_MODE#n: Replace certain shows the five part toggles, the others hide them`; `… the part toggles start on and keep their flags across a rescan`.
  - `Recorded` for `IMPORT_DO#1` and `IMPORT_PROFILE#1` (or `INFO` when there is no option). `Rescan` runs for real (it only reads).
- [ ] **Step 2: Run A.** Expected: FAIL. Implement and register; append `"import.main"`. Run. Expected: PASS, `fail=0`; `facet-selftest` = Task 6's list.
- [ ] **Step 3: Checks per Quartz task.** Commit `feat: draw the Import page in the new menu`.

---

### Task 10: Addons page and the settings-tab adapter

**Files:**
- Create: `Q/Quartz/Addons/AddonSettingsTabs.cs`, `Q/Quartz/Addons/AddonFieldRules.cs` (BCL), `Q/Quartz/UI/FacetUi/CorePages/AddonsPage.cs`, `CorePages/AddonForm.cs`, `FacetSelfTestChecks.Addons.cs`, `Q/Quartz.Tests/Addons/AddonFieldRulesTests.cs`.
- Modify:
  - `Q/Quartz/Addons/AddonContext.cs` (the registry calls below), `Q/Quartz/Addons/AddonUpdateCheck.cs` (every caller's callback for a repo in flight);
  - `QuartzShell.Pages.cs` (`["addons.main"]`, `IsClassic`, `BuilderFor`), the page dispatch (`QuartzSuite.BuildPage`, or `QuartzShell.Pages.cs:190` where plan 14 left it);
  - `FacetSelfTestFixture.cs` (the settings-tab fixture), `FacetSelfTestChecks.FormPages.cs` (append the key; call the section; `ThrowawayBuilds` through `BuilderFor` over `FormPageKeys` and `AddonSettingsTabs.Keys`);
  - `Q/Quartz.Tests/Quartz.Tests.csproj` (`<Compile Include="../Quartz/Addons/AddonFieldRules.cs" Link="Source/AddonFieldRules.cs" />`), `Q/Quartz.Tests/Program.cs` (`("Addon settings members map to classic rows", AddonFieldRulesTests.Run)`).

**Interfaces:**
- Consumes `Form.Build`, `Field.Id`, `Field.Committed`, `Field.UndoDocument` (Task 4), `Controls.Section`, `Controls.Repeat`, `QuartzShell.Label`, `QuartzShell.Header`.
- Produces:

```csharp
internal static class AddonSettingsTabs {
    internal sealed record Tab(string Key, string AddonId, object Data, object Defaults, Action Save, Action<string> Warn);
    internal static void Register(Tab tab);  internal static void Remove(string key);  internal static void RemoveAddon(string addonId);
    internal static bool TryGet(string key, out Tab tab);  internal static IReadOnlyCollection<string> Keys { get; }
}
internal enum AddonFieldKind { Toggle, Enum, Choices, Slider, IntSlider, Number, NullableNumber, Text, Colour, Dict, Pairs, Unsupported }
internal static class AddonFieldRules {
    internal static AddonFieldKind Kind(Type type, bool slider, bool choices);   // choices: a [Choices] with a value; int, float and double are the only numbers; UnityEngine.Color by full name
    internal static string Label(string member, string nameAttribute);           // [Name] or classic's SplitPascal
    internal static bool ParseNumber(string text, Type type, out object value);  // double.TryParse(Float, invariant), then Convert.ChangeType; whitespace on a nullable = null
}
internal static Action<VisualElement> QuartzShell.BuilderFor(NavPage page);   // the Moved builder, a recorded tab's AddonForm, or null
internal static void CorePages.AddonsPage.Build(VisualElement page);
internal static void CorePages.AddonForm.Build(VisualElement page, AddonSettingsTabs.Tab tab);
```

- **Registry.** `RegisterSettingsTab` and `RegisterTopLevelSettingsTab` call `Register` after their `RegisterTab`/`RegisterTopLevelTab` call, with the key it added, the context's id, data, defaults, `SaveSettings` and `Wrn`. `RegisterTab` and `RegisterTopLevelTab` call `Remove(key)` first, so a custom tab registered under a settings tab's title is drawn as the custom page it is. `Cleanup` calls `RemoveAddon(Id)` beside `NavRegistry.RemoveOwner(Id)`. The classic path is untouched: the same `NavPage` with the same classic builder. A custom page has no record, so `IsClassic` is still true for it and plan 14's classic card draws it ("Calls made after review": no SDK change).
- **Dispatch.** `IsClassic(page)` becomes `!Moved.ContainsKey(page.Key) && !AddonSettingsTabs.TryGet(page.Key, out _) && !FeaturePages.IsStub(page)`. `BuilderFor(page)` is the one lookup the dispatch and `ThrowawayBuilds` share: the `Moved` builder, else for a recorded tab `p => { QuartzShell.Header(p, QuartzShell.Label(page.LocaleKey, page.Title), null); AddonForm.Build(p, tab); }`, else null.
- **`AddonForm`.** Members in classic's order (inventory 4.2). A run of mappable members becomes one `Form.Build` call. `[Section]` starts a `Controls.Section` (Id `LocaleKeyFromId(<row id> + "_section")`, label `QuartzShell.Label(thatId, title)`, as classic's `LocalizeById`; open) holding the following runs. A Dict or Pairs member is a label row plus a `Controls.Repeat` of key/value text pairs with add and remove, committing the whole collection per edit as classic does. Each field:
  - `Id = GenerateUI.LocaleKeyFromId("addon_" + tab.AddonId + "_" + member)`; `Label = QuartzShell.Label(Id, AddonFieldRules.Label(member, nameAttr))`; `Tooltip = "DESC_" + Id` with `[Desc]`'s English as the fallback; enum option labels are `AddonFieldRules.Label(value.ToString(), null)`, as classic;
  - `Set` writes the member on every write (sliders and colours per frame, as classic's `OnChanged`); `Committed` runs `tab.Save()` then, with `[ReloadRequired]`, `QuartzShell.Do("addons.reload", () => MainThread.Enqueue(AddonService.Reload))`. A colour commits on release, as classic's picker does; per-write saving would write the file, and with `[ReloadRequired]` reload every addon, on each drag frame;
  - `UndoDocument = () => AddonSettingsTabs.TryGet(tab.Key, out var t) ? t : null`, so an undo after the addon unloaded or reloaded writes nothing;
  - numbers without a slider and nullable numbers are Text fields parsed by `ParseNumber` on commit; a parse failure writes nothing and the field shows the member's value again.
  - An `Unsupported` member logs classic's line through `tab.Warn` once per build ("settings member '<name>': type <T> has no auto UI — add [Ignore] or build it with RegisterTab"). A member that throws while building logs through `tab.Warn` and the rest still build.
- **Addons page** (inventory 4.1): `QuartzShell.Header(p, "ADDONS", null)`; `ADDONS_HINT`; `ADDONS_ADD`, `ADDONS_RELOAD`, `ADDONS_OPEN_FOLDER` (tips) through `Do("addons.add" | "addons.reload" | "addons.folder", …)` (Reload's `run` holds its `MainThread.Enqueue`); `ADDONS_EMPTY`. Per handle `n`, a `Controls.Repeat` keyed by `UnitId`: the toggle (Id `ADDON_<UNITID>`, label `h.Name`, `Do("addons.enable:" + unitId + ":" + v, …)`); the status as `Controls.Info` with Tone Danger for an error (tip, ≤ 900 chars), `ADDONS_STATUS_DISABLED`, or the version line; `ADDONS_RESTART_REQUIRED` (Tone Warning); the context's actions, three per row, each `Do("addons.action:" + unitId + ":" + label, run)`; `ADDONS_REMOVE#n` armed (`ADDONS_REMOVE_CONFIRM`, no timeout), the second click `Do("addons.remove:" + unitId, …)`.
- **Update links.** While attached, `Do("addons.updatecheck:" + unitId, () => AddonUpdateCheck.Check(repo, version, r => { updates[unitId] = r; QuartzShell.Changed(); }))`. The status reads `updates` and appends `ADDONS_UPDATE_AVAILABLE` as a link button (`Do("addons.open:" + unitId, …)` opens the URL), so a result that lands after the row left touches nothing. `AddonUpdateCheck` keeps a callback list per repo in flight and calls each when the fetch lands, so the page's check made while the classic build's is in flight still gets its result (classic's own result is unchanged).
- **The fixture tab** (DEBUG, in `FacetSelfTestFixture`): a settings class with one member of every kind (bool, enum, string with `[Choices]`, int and float with `[Slider]`, double, `int?`, string, Color, `Dictionary<string,string>`, `List<KeyValuePair<string,string>>`, a `[ReloadRequired]` bool, plus `[Section]`, `[Name]`, `[Desc]` and `[Ignore]`). `RegisterSettingsTab()`:
  1. `var ctx = new AddonContext("selftest")` (the internal constructor; no settings file is read or written).
  2. The key is `"addon.selftest." + GenerateUI.LocaleKeyFromText("", "Settings")`, which is `addon.selftest.SETTINGS`, the key `RegisterSettingsTab("Settings")` would produce.
  3. `NavRegistry.AddPage` a `NavPage` with that key, `CategoryKey = CorePages.AddonsCategoryKey`, `Order = 100`, `Title = "Settings"`, `LocaleKey = GenerateUI.LocaleKeyFromText("ADDON_", "Settings")`, `OwnerId = "selftest"`, and the classic `Build = content => AddonSettingsUI.Build(content, ctx, data, defaults, () => saves++)`; then `UICore.Rebuild()`.
  4. `AddonSettingsTabs.Register(new Tab(key, "selftest", data, defaults, () => saves++, ctx.Wrn))`.

  `UnregisterSettingsTab()` calls `NavRegistry.RemoveOwner("selftest")`, `AddonSettingsTabs.RemoveAddon("selftest")` and `UICore.Rebuild()`. Its rows go through the same `AddonForm`.

- [ ] **Step 1: Write the failing offline test** `AddonFieldRulesTests` (`Quartz.Tests` asserts with `Asserts.Assert(bool, string)`):

```csharp
Assert(AddonFieldRules.Kind(typeof(bool), false, false) == AddonFieldKind.Toggle, "bool is a toggle");
Assert(AddonFieldRules.Kind(typeof(DayOfWeek), false, false) == AddonFieldKind.Enum, "an enum is a dropdown");
Assert(AddonFieldRules.Kind(typeof(string), false, true) == AddonFieldKind.Choices, "a string with choices is a dropdown");
Assert(AddonFieldRules.Kind(typeof(string), false, false) == AddonFieldKind.Text, "a string with empty choices is text");
Assert(AddonFieldRules.Kind(typeof(int), true, false) == AddonFieldKind.IntSlider, "an int with a slider");
Assert(AddonFieldRules.Kind(typeof(double), true, false) == AddonFieldKind.Slider, "a double with a slider");
Assert(AddonFieldRules.Kind(typeof(int?), true, false) == AddonFieldKind.NullableNumber, "a nullable number is never a slider");
Assert(AddonFieldRules.Kind(typeof(float), false, false) == AddonFieldKind.Number, "a number without a slider is typed");
Assert(AddonFieldRules.Kind(typeof(long), false, false) == AddonFieldKind.Unsupported, "only int, float and double are numbers");
Assert(AddonFieldRules.Kind(typeof(bool?), false, false) == AddonFieldKind.Unsupported, "a nullable bool has no row");
Assert(AddonFieldRules.Kind(typeof(DayOfWeek?), false, false) == AddonFieldKind.Unsupported, "a nullable enum has no row");
Assert(AddonFieldRules.Kind(typeof(Dictionary<string, string>), false, false) == AddonFieldKind.Dict, "a string map");
Assert(AddonFieldRules.Kind(typeof(List<KeyValuePair<string, string>>), false, false) == AddonFieldKind.Pairs, "a pair list");
Assert(AddonFieldRules.Kind(typeof(Uri), false, false) == AddonFieldKind.Unsupported, "anything else has no row");
Assert(AddonFieldRules.Label("MaxBpmLimit", null) == "Max Bpm Limit" && AddonFieldRules.Label("X", "Shown") == "Shown", "labels");
Assert(AddonFieldRules.ParseNumber(" ", typeof(int?), out object v1) && v1 == null, "blank nullable is null");
Assert(!AddonFieldRules.ParseNumber("", typeof(int), out _), "empty non-nullable fails");
Assert(AddonFieldRules.ParseNumber("1.5", typeof(double), out object v2) && (double)v2 == 1.5, "invariant decimal");
Assert(!AddonFieldRules.ParseNumber("1,5x", typeof(double), out _), "bad text fails");
Assert(!AddonFieldRules.ParseNumber("NaN", typeof(int), out _), "NaN never reaches an int");
```

  The `Label` cases must match classic's `SplitPascal` (`AddonSettingsUI.cs:157`); the in-game section compares the two by reflection for every member and enum value it builds. Run `scripts/test.sh`. Expected: FAIL. Implement. Expected: PASS.
- [ ] **Step 2: Write the failing section** `addons`:
  - `Covers(check, "addons.main", …)`; `Searched` on `ADDONS_RELOAD`; `Translated` on `ADDONS_HINT`.
  - `addons.main: one row per loaded addon in AddonService order, with its status` (or `ADDONS_EMPTY` with none).
  - `addons.main ADDONS_REMOVE#n: the first click arms, only the second reaches Remove` (or `INFO` without addons); `Recorded` for Add, Reload, Open Folder, and each addon's toggle.
  - `addons.main: the update check runs only while the page is attached` (with `Doing` recording during the attach, the `addons.updatecheck:*` names appear on attach and never in `ThrowawayBuilds`).
  - Fixture tab (`RegisterSettingsTab()` first, `UnregisterSettingsTab()` in `finally`):
    - `addon fixture: every row's Id is classic's key and its label classic's` (enum option labels included);
    - `addon fixture: a slider drag saves once and an undo saves once more`;
    - `addon fixture: a colour drag saves once, on release` (the save count stays 0 over the drag frames and is 1 after release);
    - `addon fixture: the ReloadRequired toggle saves once and asks for one reload` (`Recorded` `addons.reload`);
    - `addon fixture: an empty nullable number writes null, bad text reverts`;
    - `addon fixture: Ignore hides a member and Section groups the next ones`;
    - `addon fixture: a string map row adds, edits and removes, saving each`;
    - `addon fixture: the tab builds detached without a save or a side effect` (its `BuilderFor` builder twice into a detached element: no save, no `Doing` name);
    - `addon fixture: an undo after the tab is forgotten saves nothing` (an edit, `RemoveAddon("selftest")`, undo: the save count is unchanged);
    - `addon fixture: unregistering the addon forgets its tab` (`RemoveAddon("selftest")` empties `TryGet`);
    - last, `addon fixture: a custom RegisterTab with the settings tab's title drops its record` (`ctx.RegisterTab("Settings", _ => { })`: `TryGet` is false and the page draws the classic card).
  - `addon pages: every loaded addon's settings tab draws natively and every custom tab keeps the classic card` (by `AddonSettingsTabs.Keys` against the `addon.*` pages in `NavRegistry`).
- [ ] **Step 3: Run A.** Expected: FAIL. Implement; append `"addons.main"` to `FormPageKeys`; `ThrowawayBuilds` now builds every key of `FormPageKeys` and `AddonSettingsTabs.Keys` through `BuilderFor`. Run. Expected: PASS, `fail=0`; `facet-selftest` = Task 6's list.
- [ ] **Step 4: Checks per Quartz task.** Commit:
  - `test: pin how addon settings members map to rows`;
  - `feat: remember which addon pages are settings tabs`;
  - `fix: keep every caller's callback for an addon update check in flight`;
  - `feat: draw addon settings tabs natively in the new menu`;
  - `feat: draw the Addons page in the new menu`.

---

### Task 11: Panels list

**Files:**
- Create: `Q/Quartz/UI/FacetUi/OverlayPages/PanelsList.cs` (one panel's rows), `OverlayPages/PanelsStats.cs` (its stat list), `FacetSelfTestChecks.PanelsList.cs`.
- Modify: `OverlayPages/Panels.cs` (the list replaces the classic link card), `QuartzShell.Pages.cs` (`PartlyMoved` becomes empty, and its branch in `LeftClassicOn` and the search index goes), `FacetSelfTestChecks.OverlayPages.Panels.cs` (replaced checks), `FacetSelfTestChecks.FormPages.cs` (call the section).

**Interfaces:**
- Consumes `Controls.Reorder<T>` (`Vertical`, `Move`, `Build`, `DragFromText`), `Controls.Section`, `ShellRows.ReleaseSlider`, `ShellRows.Colour`, `ShellRows.ItemKey`, `ShellRows.ItemDocument`, `OverlayAnchors` rows from plan 11.
- Produces `internal static void PanelsList.Build(VisualElement box, PanelConfig panel, int n)` and `internal static void PanelsStats.Build(VisualElement box, PanelConfig panel, int n)`.

- **The list.** Under plan 11's font, create and count rows: `PANEL_NO_PANELS` when empty, `PANEL_TOO_MANY` past the soft cap, then one vertical `Controls.Reorder<PanelConfig>`: `Items = () => Conf.Panels`, `Key = p => ShellRows.ItemKey(p, Conf.Panels.IndexOf(p))`, `Text = p => p.Name`, `DragFromText = true`, tip `DESC_PANEL_LAYER`, `Move(from, to)` reorders `Conf.Panels` exactly as classic's `CommitPanelOrder` (remove at `from`, insert at `to`), then `PanelsOverlay.Save()`, `Rebuild()`, `UICore.ClassicStale = true`. `Build` puts each panel's rows in a closed `Controls.Section` titled with the name, with n = `IndexOf + 1`. A move renumbers the moved panels' `#n` Ids, so their boxes rebuild.
- **One panel** (inventory 5), every row Id `<KEY>#n`: `PANEL_NAME#n` (24 characters; commit renames the section, and an empty name saves as "Panel"), the stat list, Appearance (`OverlayAnchors` anchor and Closest, `PANEL_PREFIX#n` (32 characters), `PANEL_SEPARATOR#n` (8 characters), `PANEL_FONTSIZE#n` 12–48 round, `PANEL_LINESPACING#n` −50–50 step 0.5, `PANEL_DECIMALS#n` 0–6 int, `PANEL_TEXTCOLOR#n`, `PANEL_BACKGROUND#n`, `PANEL_BGCOLOR#n`, `PANEL_LOCALIZESTATS#n`), Shadow (`PANEL_TEXTSHADOW#n`, `PANEL_SHADOW_X/_Y/_SOFTNESS#n` ±20/0–20 step 0.1 "0.0 px", `PANEL_SHADOW_COLOR#n`), Actions (`PANEL_RESETPOS#n`, `PANEL_DELETE#n` with no confirm, as classic). Sliders are `ReleaseSlider`s applying per frame and saving on release, except `PANEL_DECIMALS#n`, which writes `panel.Decimals` per frame without `PanelsOverlay.Apply` and saves on release only, as classic. Every row binds `UndoDocument = ItemDocument(panel, () => Conf.Panels)` so an undo after a removal never writes into another panel (plan 16's rule).
- **Stats.** A vertical `Reorder<StatEntry>` per panel with `DragFromText = true` and `Key = s => ShellRows.ItemKey(s, panel.Stats.IndexOf(s))`: `Text` = the stat's label (`PANEL_STAT_<ID>`), `Move` reorders `panel.Stats` and saves; `Build` adds Swap and X (`SWAP`, `DELETE_SHORT`) and, expanded, the text/image/fps/colour rows of `PagePanels.StatColorSettings.cs` with their keys `#n`. `PANEL_ADDSTAT#n` opens the categorised picker (`PANEL_CATEGORY_<CAT>`, `PANEL_ALL_STATS_ADDED`) and flips to `CLOSE`; `PANEL_CLEARSTATS#n`; `PANEL_NO_STATS`. Image pick and folder go through `Do("panels.imagepick:" + n | "panels.imagefolder", …)`.
- `PartlyMoved` is now empty: delete the set and the branch that read it (`QuartzShell.Pages.cs:121-140` at the classic base), since no page is partly moved.

- [ ] **Step 1: Replaced checks** in `FacetSelfTestChecks.OverlayPages.Panels.cs`, one for one, with the names as `$B/A-facet-selftest.pass` prints them (HEAD wins if plan 16 renamed them):

  | old (function) | new |
  |---|---|
  | `overlay.panels: drawn in the new menu with every row of the classic page (4)` (`Parity` over `PanelsRows`, which holds `MENU_PANELS_EDITOR`) | `overlay.panels: drawn in the new menu with every row of the classic page (3)` (`PanelsRows` without `MENU_PANELS_EDITOR`; `Covers` below pins the list's rows) |
  | `overlay.panels: the editor card opens the classic menu on this page, and closing it brings the new menu back there` (`EditorLink`) | `overlay.panels: the panel list stands where the editor card was, with no link to the classic menu on the page` |

  `PanelsNote` (the preview pane's note) is unchanged. List the same table in the commit body.
- [ ] **Step 2: Write the failing section** `panels` (`facet-pages-selftest`):
  - `Covers(check, "overlay.panels", …)` now covers every classic row (no `omitted` left); `Searched` on `PANEL_NAME#1` (or `PANELS_CREATE` with no panels); `Translated` on `HEADING_APPEARANCE`.
  - `overlay.panels: the list shows every panel in order`.
  - On a panel the test creates (`PANELS_CREATE`): `n = Conf.Panels.Count` and `created = Conf.Panels[n - 1]` right after. Every check below acts on `#n`, and before each action asserts `ReferenceEquals(Conf.Panels[n - 1], created)`, else FAIL and stop the section. The section's `finally` removes `created` by reference if it is still there.
    - `PANEL_FONTSIZE#n: a drag applies per frame and saves on release`; `PANEL_DECIMALS#n: a drag writes the value per frame and saves on release`; `Saved` on `PANEL_NAME#n` and `PANEL_BACKGROUND#n`;
    - `overlay.panels: dragging PANEL_FONTSIZE#n moves the slider, not the panel`;
    - `PANEL_ADDSTAT#n: picking a stat adds it and saves` (twice, so the panel holds two stats); `… dragging stat 2 above stat 1 reorders panel.Stats only, Conf.Panels unchanged`; `… X removes it`;
    - `… dragging the new panel to the top moves it first in Conf.Panels and the overlay, saved` (`Move(n - 1, 0)`), then `Move(0, n - 1)` back, after which `Conf.Panels[n - 1]` is `created` again;
    - `PANEL_DELETE#n: deletes the panel the test created, no confirm, as classic`;
    - `overlay.panels: undo after the removal never writes into another panel` (undo the earlier `PANEL_NAME#n` edit: no other panel changes and nothing is saved).
  - `Recorded` for the image pick and folder (or `INFO` without an image stat).
  - `overlay.panels: no page is partly moved` (`PartlyMoved` gone; the search index has no classic rows for `overlay.panels`).
  - The run block's md5 compare proves the panels file is back to its bytes.
- [ ] **Step 3: Run A (`facet-pages-selftest`, `facet-selftest`).** Expected: FAIL. Implement. Run. Expected: PASS, `fail=0`; `facet-selftest` = the list after Task 10 with Step 1's replacements.
- [ ] **Step 4: Checks per Quartz task.** Commit:
  - `feat: reorder and edit Quartz's panels in the new menu`;
  - `refactor: drop the partly-moved page path now that Panels has moved`.

---

### Task 12: TUF card parts and the Levels page

**Files:**
- Create: `Q/Quartz/UI/FacetUi/TufPages/TufCards.cs`, `TufPages/TufFilters.cs`, `TufPages/TufLevelsPage.cs`, `FacetSelfTestChecks.Tuf.cs`.
- Modify:
  - `Q/Quartz/Core/SelfTestDoor.cs` (`SnapshotCount`, `Snapshots`), `Q/Quartz/Features/Tuf/TufService.Rollback.cs` (`SnapshotCount(id)` and `Snapshots(id)` read the door first), `TufService.cs` (`NotifyForTest`), all under `#if DEBUG`;
  - `TufDifficultyRangeBar.cs` (`PguStops`, `QuantumStops`, `CompactNames` and `BuildGradientTexture` become `internal`; nothing else changes);
  - `TufPreviewCache.cs:92` (the pump also runs while `FacetBridge.NewMenuVisible()`);
  - `QuartzShell.Pages.cs` (`["tuf.levels"]`), `FacetSelfTestChecks.FormPages.cs` (append the key; call the section; `ThrowawayBuilds` reads live textures).

**Interfaces:**
- Produces:

```csharp
#if DEBUG
// SelfTestDoor gains (Defaults() sets them null):
internal static Func<int, int> SnapshotCount;  internal static Func<int, IReadOnlyList<TufSnapshot>> Snapshots;
// TufService gains:
internal void NotifyForTest();   // raises Changed after a test set a level's state
#endif
internal sealed class TufCardOptions {
    internal TufService Service;  internal bool Grid;  internal bool Badge = true, Delete = true, Rollback = true;
}
internal static class TufCards {
    internal static bool Installed(TufLevel l); internal static bool Actionable(TufLevel l);
    internal static string ActionLabel(TufLevel l, int queuePosition);
    internal static string Key(TufLevel l);                       // l.Id.ToString(): the card key and the thumbnail key, as classic's
    internal static Texture Image(TufLevel l, TufService s);      // ShowPreviews and TryGet(Key, out tex), else Request(Key, Video(VideoLink)) and null
    internal static void Body(VisualElement card, TufLevel l, TufCardOptions o);   // rail, id, difficulty, badge, song, meta, action, delete, rollback
    internal static Action<VisualElement> Below(TufLevel l, Action<TufLevel, string> launch);   // chart rows, or null
    internal static void Rollback(VisualElement owner, TufLevel l, TufService s);                 // the snapshot popup
}
internal static void TufFilters.Build(VisualElement card, TufService s);
internal static void TufLevelsPage.Build(VisualElement page);
```

- **Pump.** `if(GameStats.InGame && !UICore.IsOpen && !FacetBridge.NewMenuVisible()) return;` Classic behaviour is unchanged when the new menu is shut.
- **TUF off.** With `TufService.Instance` null the page is `ShellPage.Feature`'s frame with no cards, as plan 16's TUF settings page.
- **Page.** `ShellPage.Feature(p, "tuf", "TUF_LEVELS", "TUF_TAGLINE", …)` with two cards:
  - **Filters** (`TufFilters`, inventory 6.1):
    - sort `Controls.Chips<TufSort>` (Recent, Difficulty, Clears, Likes; `SetSort`); a direction button showing ↑ or ↓ (`ToggleAscending`; no tint, the plan's ruling);
    - `TUF_INSTALLED` toggle chip (tip) through `Do("tuf.installed", () => { disarm delete; s.ToggleInstalled(); })`, since `LoadInstalled` prunes and adopts into `Installed.json` and may fetch level info;
    - the updates button (label `TUF_CHECK_UPDATES` / `TUF_CHECKING_UPDATES` / `TUF_UPDATE_ALL`, tip, `Do("tuf.updateall" | "tuf.checkupdates", …)`); `TUF_GRID_VIEW` toggle chip (`SetGridView`); a closed `TUF_SPECIAL` Section with the three `TUF_SPECIAL_*` toggles (`ToggleSpecialDifficulty`);
    - **the difficulty range:** `Controls.Range(card, "TUF_DIFFICULTY_FILTER", "", bind, o => { o.HighId = "TUF_DIFFICULTY_FILTER-high"; o.Names = TufDifficultyFilter.RankedNames; o.Track = t => Gradient(t, TufDifficultyRangeBar.PguStops); })`. The bind is `Bind.To(() => held ?? new Vector2(s.MinDifficultyIndex, s.MaxDifficultyIndex), v => held = v)`, holding the dragged value in page state; its `Committed` calls `s.SetDifficultyRange(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y))` and clears `held`;
    - `TUF_QUANTUM` toggle (on: `SetQuantumRange` with the kept range; off: `ClearQuantum`) and, under `Controls.When(() => s.QuantumEnabled)`, a second Range with Id `tuf-quantum-range`, `HighId = "tuf-quantum-range-high"`, `Names = TufDifficultyRangeBar.CompactNames(TufDifficultyFilter.QuantumNames)`, the `QuantumStops` gradient, the same held bind over `QuantumMinIndex`/`QuantumMaxIndex`, and `SetQuantumRange` on commit;
    - `Gradient(track, stops)` adds a child whose texture `BuildGradientTexture(256, stops)` makes inside `Ui.WhileAttached` and destroys on detach, so a detached build makes none;
    - each control reads the service on refresh, so the classic page and this one always agree.
  - **Results:** `Controls.SearchList` with `Query` bound to `Query`/`SetQuery`, placeholder `TUF_SEARCH_PLACEHOLDER`, `Tools` adding `TUF_REFRESH`; `State`, `Message`, `Retry`, `ErrorExtra` (the offline row: `TUF_OFFLINE_SWITCH`/`_EMPTY` → `Do("tuf.offline", () => { disarm; s.ShowInstalledLevels(); })`; `TUF_RETRY`), `More` and `EndText` (the Installed footer or `TUF_END`) mapped as inventory 6.2; `LoadMore` → `service.LoadMore()`. Its `Body` holds `Controls.ImageCards<TufLevel>`: `Items = () => service.Levels`, `Key = TufCards.Key`, `Grid = () => service.GridView`, `Image = l => TufCards.Image(l, service)`, `Body = (c, l) => TufCards.Body(c, l, new TufCardOptions { Service = service, Grid = service.GridView })`, `Below = TufCards.Below`.
  - **While attached** (`Ui.WhileAttached`): subscribe `service.Changed`, which refreshes the page and then:
    - when classic's global signature part changed (`State`, `HasMore`, `LoadingMore`, `IsBusy`, `IsLaunching`, `QueueCount`, `ShowInstalled`, `OfflineError`, `ShowPreviews`, `GridView`, `InfoRevision`), `Redraw`s every card, plus `ImagesChanged` when `ShowPreviews` changed;
    - otherwise `Redraw`s each card whose per-level part changed (`State`, `UpdateState`, `SnapshotCount`, install, error, chart count);
    - on every `Changed`, re-sets every card's action label and enabled state, since the queue position is in the label.

    It also subscribes `TufPreviewCache.Changed` (`ImagesChanged`) and calls `service.EnsureLoaded()`; detach unsubscribes both. A `Ui.Every(page, 250, …)` lapses an armed delete after 4 s.
- **Card** (inventory 6.3–6.5): the rail colour, `#id`, the difficulty name in the rail colour (inline colour after `Paint.Forget`), the badge (with `Badge`; clickable as classic: `Do("tuf.update:" + id | "tuf.check:" + id, …)`), the song or `TUF_UNKNOWN_LEVEL #id`, the meta line (list or grid form by `Grid`), the action (`ActionLabel`, enabled when `Actionable && !IsLaunching`, `Do("tuf.act:" + id, () => service.Act(level))`, tips), the armed delete (with `Delete`; `Do("tuf.delete:" + id, …)`), the rollback button (with `Rollback`; `Rollback` opens a `Popup` listing `TufRollbackDialog.Describe(snapshot)` rows over `s.Snapshots(id)` with `TUF_ROLLBACK_RESTORE` → `Do("tuf.restore:" + id + ":" + stamp, …)` and `TUF_ROLLBACK_CANCEL`; no snapshots: `RefreshSnapshotCounts` and refresh). Chart rows: "▶  <relative path>", `Do("tuf.chart:" + id + ":" + n, () => service.LaunchChart(level, chart))`, fading in 35 ms apart.
- **Launch.** The runner's own `UICore.Dismiss()` closes both menus, as classic; a failure now reopens the new menu through `Reopen` (Task 5).

- [ ] **Step 1: Write the failing section** `tuf.levels`.
  - **Setup.** With the run's door installed (Task 6), the section sets `Fetch` to a fixture of 350 levels with ids `int.MaxValue - n` (n = 1…350), `VideoLink` null, pages of 50 and a song filter by query; `Preview` to one generated 320×180 JPEG for every key; `SnapshotCount` and `Snapshots`. It first asserts no fixture id is in the installed index or the chart cache (`INFO` and skip otherwise), then calls `service.Refresh()` and asserts `service.Levels[0].Id` is a fixture id before the first content check. Its `finally` calls `service.ForgetForTest()`, `TufPreviewCache.Clear()` and `SelfTestDoor.Defaults()`.
  - `Covers(check, "tuf.levels", renamed: {"TUF": "TUF_LEVELS"})` (classic's header key is `TUF`; the new header's Id is its title key); `Searched` on `TUF_REFRESH`; `Translated` on `TUF_SPECIAL`.
  - `tuf.levels: the first page fills the cards from the fixture` (50 cards, order and `#id`s).
  - `tuf.levels: scrolling to the end loads the next page once`; `… appending a page keeps the existing cards` (`ReferenceEquals`, `[perf] tuf.levels append 50 cards: N ms` ≤ 12); `… the last page shows TUF_END and stops paging`.
  - `tuf.levels: typing a query refetches after the service's debounce and shows only matches` (the 300 ms debounce, waited in real time with `Time.realtimeSinceStartup` up to 1.3 s); `… an unmatched query shows TUF_EMPTY`.
  - `tuf.levels: each sort chip and the direction save to Settings.json and the classic page sees them` (`Saved`, `ClassicSees`), each put back.
  - `tuf.levels: the difficulty range commits once per drag` (one `SetDifficultyRange` per drag, with the rounded ends); `… Quantum on shows its range, off clears it`; `… each Special toggle flips its difficulty`; all put back.
  - `tuf.levels: Grid regroups the cards into columns by width`: `Columns` equals `clamp(floor((w + 8) / 276), 1, 6)` for the cards root's resolved width `w`, and is at least 2 with the window at 900 px.
  - States: the door throws an `OperationCanceledException` without cancellation → `… offline shows TUF_OFFLINE with the switch and Retry`; an `InvalidOperationException` → `… an API error shows TUF_API_ERROR and retries on click`; a failed append → `… a failed page shows TUF_RETRY in the footer`.
  - Action labels: for each state of inventory 6.4 set on fixture level 1 (`NotifyForTest`), `tuf.levels: the action reads <label> and is <enabled|disabled>`; `tuf.levels: one Changed relabels every card` (levels 1 and 2 set together, one `NotifyForTest`); `tuf.levels: turning ShowPreviews off drops every card's image and redraws every card` (put back).
  - Installed fixture level (level 1's `InstallFolder` and state set directly, `SnapshotCount` 2, `Snapshots` two fake `TufSnapshot`s, `NotifyForTest`): `… shows the badge, delete and rollback`; `tuf.levels: delete arms for 4 s, then lapses`; `… the second click reaches Delete` (`Recorded`); `… rollback lists the door's two snapshots and Restore reaches RestoreSnapshot` (`Recorded`).
  - `Recorded` for the action, the badge, Updates, the Installed chip (`tuf.installed`), a chart row (fixture level in ChooseChart with 2 charts: `… two charts show two rows under the card, in grid mode under its row`), and the offline switch (`tuf.offline`).
  - Thumbnails:
    - `… thumbnails decode and fade in` (`[perf] tuf thumbnails worst pump frame: N ms` ≤ 4 while the window's thumbnails decode); `[perf] tuf.levels ImagesChanged 300 cards: N ms` ≤ 2 with 300 cards loaded;
    - `tuf.levels: past 300 cards, thumbnails settle`: all 350 cards loaded, scrolled from top to bottom, then 120 idle frames with no `Preview` call and no `TufPreviewCache.Changed`, and every card in view has a live texture (`texture != null`);
    - `… a card scrolled back after its thumbnail was evicted asks again`: scrolled back to the top, `Preview` is called for those keys, their textures come back live, and no card shows a destroyed texture.
  - `tuf.levels: thumbnails decode with only the new menu open in a level` (inside a level with `GameStats.InGame`, new menu open, classic shut: a card's thumbnail becomes Ready within 30 frames). Runs in `facet-level-selftest`'s level window if `facet-pages-selftest` has none; else `INFO`.
  - `[perf] tuf.levels scroll 300 cards worst frame: N ms` ≤ 33 over 60 frames of scrolling.
  - `tuf.levels: no request left the machine` (`Network == 0`) and, after the `finally`, `tuf.levels: after the section the service holds no fixture data` (no levels, Idle, empty query).
- [ ] **Step 2: Extend `ThrowawayBuilds`'s side-effect readings** with live `Texture2D` objects (`Resources.FindObjectsOfTypeAll<Texture2D>().Length`): unchanged, so the difficulty tracks build no texture while detached. Add `ThrowawayBuilds: tuf pages build with TUF off` (TUF switched off for the run with `FeatureService.SetEnabledForRun`, whose module disable disposes both services and leaves each `Instance` null; both TUF builders build detached without throwing; TUF switched back after).
- [ ] **Step 3: Run A.** Expected: FAIL. Implement the door fields, the service hooks, the helpers' visibility, the pump line, the card parts, the filters and the page; register; append `"tuf.levels"` to `FormPageKeys`. Run. Expected: PASS, `fail=0`; `facet-selftest` = the list after Task 11; `[perf] index build with every form page moved` ≤ Task 1's figure + 5 ms.
- [ ] **Step 4: Checks per Quartz task**, plus the Release grep. Commit:
  - `test: serve TUF snapshots and level states to the self-tests`;
  - `fix: decode TUF thumbnails while only the new menu is open in a level`;
  - `feat: draw TUF level cards and filters in the new menu`;
  - `feat: draw the TUF Levels page in the new menu`.

---

### Task 13: TUF Packs page

**Files:**
- Create: `Q/Quartz/UI/FacetUi/TufPages/TufPacksPage.cs`, `FacetSelfTestChecks.TufPacks.cs`.
- Modify: `QuartzShell.Pages.cs` (`["tuf.packs"]`), `FacetSelfTestChecks.FormPages.cs` (append the key; call the section).

**Interfaces:**
- Consumes `Controls.SearchList`, `Controls.ImageCards<T>`, `TufCards` (`Key`, `Image`, `Body`, `Below`), `TufCardOptions`, `SelfTestDoor` and both services' `ForgetForTest` (Tasks 6 and 12).
- Produces `internal static void TufPacksPage.Build(VisualElement page)`.

- **List view** (inventory 7): `ShellPage.Feature(p, "tuf", "TUF_PACKS", "TUF_PACKS_TAGLINE", …)`; a `SearchList` (query `SetQuery`, placeholder `TUF_PACK_SEARCH_PLACEHOLDER`, `TUF_REFRESH` → `RefreshPacks`), sort chips Recent / Name / Levels and the direction arrow (session only, as classic); states and footer as inventory 7, the offline switch running `Do("tuf.packs.offline", () => { TufService.Instance.ShowInstalledLevels(); QuartzShell.Go(TufModule.LevelsPageKey); })`; `ImageCards<TufPack>` keyed `"pack-" + id` (classic's key), image under `ShowPreviews` from `TryGet` or `Request(key, ForPack(IconUrl, FirstLevelId))`, `Click = p => service.OpenPack(p)`. `LoadMore` only while no pack is open. With `TufPackService.Instance` null, the frame alone.
- **Detail view** (`Controls.Live` on `SelectedPack?.Id`): the back row (`tuf-back`: "←", name, `TUF_PACK_LEVEL_COUNT`; `ClosePack`); states `TUF_PACK_LOADING_LEVELS`, offline (retry `RetryPackLevels`), `TUF_PACK_LEVELS_ERROR`, `TUF_PACK_NO_LEVELS`; level sort chips `TUF_PACK_SORT_ORDER` / `TUF_SORT_DIFFICULTY` / `TUF_SORT_CLEARS` and the arrow; the tree: folder rows (26 px indent per depth, arrow, name, count; click toggles; the expanded set clears when another pack opens) and level cards from `TufCards.Body` with `new TufCardOptions { Service = TufService.Instance, Badge = false, Delete = false, Rollback = false }`, the Levels page's thumbnail (`TufCards.Image`, keyed by level id, as classic's pack rows), and chart rows `Below`. Sorting moves levels only; folders keep their slots (classic's `SortItems`).
- **Scroll.** Opening a pack saves the shell body's `ScrollView` (`page.GetFirstAncestorOfType<ScrollView>()`) `scrollOffset` and sets it to zero; going back restores the saved offset. The view switch fades over 0.2 s through `Anim`.

- [ ] **Step 1: Write the failing section** `tuf.packs`.
  - **Setup.** The section sets `FetchPacks` (60 packs with ids `"selftest-<n>"`, `IconUrl` null, `FirstLevelId` 0, pages of 25) and `FetchPackLevels` (a tree: 2 folders, one nested, 9 levels with ids `int.MaxValue - n` and `VideoLink` null), sets `Preview` to the same generated 320×180 JPEG as Task 12 (that section's `Defaults()` cleared it), and calls `RefreshPacks()`. Its `finally` calls `ForgetForTest()` on both services, `TufPreviewCache.Clear()` and `SelfTestDoor.Defaults()`.
  - `Covers`, `Searched` on `TUF_PACK_SORT_NAME`, `Translated` on `TUF_PACKS_TAGLINE`.
  - `tuf.packs: the list pages on scroll`; `… sort and direction refetch and are not saved` (Settings.json md5 unchanged).
  - `tuf.packs: opening a pack shows its tree and scrolls to the top; back restores the list scroll`.
  - `tuf.packs: a folder expands and collapses; opening another pack collapses all`.
  - `tuf.packs: level sort reorders levels and keeps folder slots`.
  - `tuf.packs: pack level cards show thumbnails` (from the door's bytes, keyed by level id).
  - Offline and error states as Levels'; `Recorded` for the offline switch (`tuf.packs.offline`).
  - `Recorded` for a level's action and a chart row.
  - `tuf.packs: no request left the machine` (`Network == 0`) and `tuf.packs: after the section the service holds no fixture data`.
- [ ] **Step 2: Run A.** Expected: FAIL. Implement and register; append `"tuf.packs"`. Run. Expected: PASS, `fail=0`.
- [ ] **Step 3: Checks per Quartz task.** Commit `feat: draw the TUF Packs page in the new menu`.

---

### Task 14: Every page accounted for; docs, roadmap and final runs

**Files:**
- Create: `FacetSelfTestChecks.Coverage.cs`.
- Modify: `Q/Quartz/UI/FacetUi/PageRules.cs` (`StaysClassic`), `QuartzShell.Pages.cs` (`IsClassic` internal), `Q/Quartz.Tests/UI/PageRulesTests.cs`, `FacetSelfTestChecks.FormPages.cs` (call the section last), `Q/agents/project.md`, `R/docs/superpowers/plans/roadmap.md`.

**Interfaces:**
- Produces `internal static string PageRules.StaysClassic(string key, string ownerId, bool settingsTab)`: the reason a page stays classic, or null.

- **Rules.** `credits.main` → "off the new menu's rail; its content is the Settings page's Credits card"; an addon page (`ownerId` set) that is not a settings tab → "a custom addon page keeps a card linking to the classic menu ('Calls made after review' › 'Pages and order')", which also covers the DEBUG fixture page (owner "selftest"); anything else → null.

- [ ] **Step 1: Write the failing offline test** in `PageRulesTests`:

```csharp
Assert(PageRules.StaysClassic("credits.main", null, false) != null, "credits stays classic");
Assert(PageRules.StaysClassic("addon.foo.BAR", "foo", false) != null, "a custom addon page stays classic");
Assert(PageRules.StaysClassic("addon.foo.SETTINGS", "foo", true) == null, "an addon settings tab does not");
Assert(PageRules.StaysClassic("profiles.main", null, false) == null, "a core page does not");
```

  Expected: FAIL, then PASS.
- [ ] **Step 2: Write the failing section** `coverage` (`facet-pages-selftest`, last):
  - `every classic page is drawn natively or stays classic for a recorded reason`: for every page in `NavRegistry` (hidden ones included, the KeyViewer flavour's predicates aside), `!QuartzShell.IsClassic(page)` or `StaysClassic(...)` is non-null; the detail lists each key with its route (Moved, settings tab, shell page, stub) or its reason.
  - `no page is partly moved` (the set is gone).
  - `every in-scope classic page still opens in the classic menu`: `UICore.OpenAt(state)` for `developer.main` (when dev), `profiles.main`, `import.main`, `addons.main`, `overlay.panels`, `tuf.levels`, `tuf.packs` draws the classic page (its classic root is active), then closes back to the new menu. The classic TUF views fetch through the run's door (empty pages) and start no update check; the section then calls `ForgetForTest()` on both TUF services, and `Network` is still 0.
- [ ] **Step 3: Docs.** `Q/agents/project.md` ("New menu"): the non-form pages, `QuartzShell.Do` and why every side effect, deferred work included, goes through it, `UICore.Reopen`, the addon settings-tab registry and that custom addon pages keep the classic card, `SelfTestDoor` being DEBUG-only and installed for every self-test run, the fixture pages. Commit `docs: the new menu's non-form pages`.
- [ ] **Step 4: Final runs.** Run A with all four markers and run C with `facet-selftest` and `facet-pages-selftest`.
  - `facet-selftest` (A, C) = Task 1's list with every replaced check swapped (Tasks 5 and 11) and the new checks added; `prism-selftest` and `facet-level-selftest` = Task 1's lists plus `self-test run: no request left the machine` (and the in-level thumbnail check if Task 12 put it there).
  - `[perf] new menu first open` ≤ 50 ms (run C); every TUF, Facet and index-build budget holds; append every `DONE` and `[perf]` line to `$B/done.txt`.
  - Both `diff`s in every run print nothing.
  - The IL2CPP build and the Release grep pass.
- [ ] **Step 5: Roadmap.** In R, tick "Plan 17" in `docs/superpowers/plans/roadmap.md`, noting under it: what stays classic and why (credits, custom addon pages), and that `PartlyMoved` is gone. Do not commit it: R is on `main` and the program commits the tick (as plan 16 left it). Show `git -C R diff -- docs/superpowers/plans/roadmap.md` in the report.
- [ ] **Step 6: Report** with the roadmap diff, Q's commits, F's commits, P's refresh commit, the replaced-check tables, every `[perf]` line, and any `INFO` lines the sections printed (a section that could not run its full checks on this player's data).

---

## Self-review

- **Spec coverage.**

  | Spec item | Where |
  |---|---|
  | G4: TUF Levels and Packs | Tasks 12, 13 (inventory 6, 7) |
  | G4: the Panels reorder list | Task 11 (inventory 5) |
  | G4: Profiles, Import, Developer | Tasks 8, 9, 7 |
  | G4: Addons and addon tabs; "Calls made after review": native settings tabs via `Form`, custom tabs keep a classic card, no SDK change | Task 10 |
  | G5 #10: image card grid, search-bound list, scroll-end hook | Tasks 2, 3 |
  | "Calls made after review": G4-only parts open the G4 plan, all in Facet 0.2 | Tasks 2–4 |
  | "Calls made after review" › "Editor behaviour": an undo step bound to its document | Task 4 (`Field.UndoDocument`), Tasks 10 and 11 |
  | "Anti-goals": the classic menu must not break; no lost layout or settings; first open budget | Global Constraints (guard, safe side effects, md5), Task 6 (no network), Task 14 (classic pages still open, run C) |
  | "Constraints": licences; Lang en-US + ko-KR, -요 | Global Constraints |
  | Every classic page drawn natively or staying classic for a reason; roadmap | Task 14 |

- **Rulings against the task's wording, and why.**
  - Profiles get no rename or duplicate: classic has neither, and G4 asks for parity. "Delete with confirm" is classic's armed button; "switch" is Select.
  - Profiles already carry `KeyViewerLayout.json` inside each profile directory; the plan pins that instead of adding a sibling file (a Topaz scheme).
  - A failed launch from the new menu reopens the new menu (`UICore.Reopen`); classic's path is unchanged. Exact parity would reopen the classic menu over a page the player never opened there.
  - Direction arrows lose classic's inconsistent tint; the arrow carries the state.
  - The Import dropdown uses `IMPORT_KV_MODE` as its label, so no new key.
  - Classic collapsibles' stored open state is not carried, as in plan 16.
  - No profile or addon is created, applied or removed by a self-test, even a throwaway one: `ProfileManager.Create` applies the new profile, which rewrites the player's settings. The real calls are checked through `QuartzShell.Doing`.
- **Step scan.** Each Facet task gives its signatures, behaviour, offline asserts and autotest cases. Each page task names its rows by key (inventory sections), its `Do` names, its checks by name and its commits. The fixtures' sizes and ids are fixed (350 levels in pages of 50 with ids `int.MaxValue - n`; 60 packs in pages of 25; a 9-level tree). The difficulty range's call, bind and commit are spelled out; so are the fixture addon tab's key and registration path.
- **Type consistency.** `ImageCards<T>`/`ImageCardsOptions<T>`, `SearchList`/`SearchListOptions`/`ListState`/`MoreState`, `Ui.ScrollEnd`, `Field.Id`/`Committed`/`UndoDocument`, `RangeOptions.Names`/`Track`, `ReorderOptions<T>.DragFromText`, `QuartzShell.Do`/`Doing`/`ShowForTest`/`BuilderFor`, `UICore.Reopen`, `SelfTestDoor` (`TufPacksPage` for `FetchPacks`), `TufService.NotifyForTest`/`ForgetForTest`, `TufPackService.ForgetForTest`, `AddonSettingsTabs.Tab`, `AddonFieldRules`/`AddonFieldKind`, `TufCards`/`TufCardOptions`, `PageRules.StaysClassic` and `FacetSelfTestFixture.PageKey` are spelled the same in every task. Card and thumbnail keys are strings (`TufCards.Key`, `"pack-" + id`). `QuartzShell.Header` always takes a title and a bind (null for a page with no switch); offline tests in `Quartz.Tests` use `Assert`.
- **Review Focus.** Each of the five lines names its checks in the owning task.
- **Proportion.** About 1,030 lines against a 236-line spec that covers five goals across several plans; this plan carries G4 and part of G5. It is long because each page carries its parity rows by key and its checks by name. Code blocks (about 220 lines) are signatures, the run block and offline asserts only; no function body is written out, and the inventory holds the per-control detail.
- **Order.** Facet parts (2–4) land before any page that uses them; the stubs commit (4) precedes Quartz code; the hand-off checks leave Profiles (5) before Profiles moves (8); the door (6) lands before any page whose checks build the classic index; `PartlyMoved` goes only when Panels moves (11); coverage (14) runs last.
- **Not done here, on purpose.** `TufUnsavedDialog` stays uGUI: it shows only after both menus closed. Credits stays as plan 10 left it. No addon SDK change.
