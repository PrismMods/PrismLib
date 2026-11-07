# Quartz's Overlay pages in the new menu (plan 11) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The user's first-look fixes to the new menu land first (pill switches, sidebar icons, a larger default scale, clean edges, switches that don't re-animate). Then every Overlay page (General, Key Viewer, Progress Bar, Combo, Judgement, Song Title, Panels, Calibration) moves into the new menu as Facet cards, with a live preview pane showing the real on-screen element beside its settings.

**Architecture:**
- **Previews borrow the live element.** While a pane is visible, `OverlayPreview` takes the overlay's own `Canvas`:
  - it switches it to WorldSpace off-world, on an unused layer;
  - it forces it visible with sample values;
  - it renders it with a private camera into a `RenderTexture` shown as the pane's stage background;
  - it gives everything back on Hide.

  The approach was proven in a spike on Combo. The design and its evidence are in `2026-11-07-11-quartz-overlay-pages/preview-design.md`.
- **Pages are thin builders over the same fields.** Each page is a `QuartzShell.Moved` entry built from one skeleton: header, settings column, preview column. It uses shared row helpers (anchor, font, shadow group, reset position, toggles with hotkeys) that call the overlay's own `Apply()`/`Save()`, exactly as the classic page does.
- **Non-form parts stay classic.** These open in the classic menu through a link card:
  - the Key Viewer canvas editor;
  - Panels' panel and stat lists;
  - the calibration flow on the game's own screen.

**Tech Stack:** C# `netstandard2.1` (Quartz, `dotnet build`, `TreatWarningsAsErrors`), Facet 0.2, PrismLib.UI with the suite skin, Quartz's PrismLib bridge, Unity 6 runtime UI Toolkit with the Built-in render pipeline in Gamma space, uGUI and TextMeshPro overlays, the DEBUG in-game self-test (macOS rig: MelonLoader + UMMBridge).

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-07-prism-suite-ui-design.md`. Read: decisions 3, 5, 6 and 11; "Feature pages"; "Left to the builder" (the preview approach is decided here: borrow the live element); "Constraints"; "Testing".

**Read alongside this plan (same folder, `2026-11-07-11-quartz-overlay-pages/`):**
- `inventory.md`: every classic row of every Overlay page, with control, Lang key, field, callback, visibility and classic id, cited by file:line. **It is the row source for Tasks 6–11.** A task names the rows by their `#` in it.
- `preview-design.md`: the preview mechanics, the cost, the self-test assertions and the risks.
- `user-feedback.md`: the user's words on the new menu and the controller's findings behind Tasks 1–3.

**Earlier work this builds on:** plan 10's shell (`Quartz/UI/FacetUi/QuartzShell*.cs`, `ShellHome/ShellFeatures/ShellSettings.cs`, `FacetEffectRemover.cs` as the moved-page pattern), and its ledger in the notes folder `quartz-menu-shell-ledger.md`. Of plan 10's rulings, these still bind:
- `QuartzShell.Writes` sets `UICore.ClassicStale`.
- `UICore.Dismiss` handles programmatic closes.
- Moved pages use Lang keys as labels, which translate live.
- Row `Id` = the row's Lang key in upper case.

Paths: **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet`, **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2`, **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite`, **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`, **D** = `$G/UserData/Quartz`.

## Global Constraints

- **Repositories and branches.**
  - Quartz `facet-preview` in Q.
  - Facet `facet-0.2` in F (Task 1 only).
  - PrismLib `suite-ui` in P (Task 1 only).
  - Never touch the main checkouts, Topaz, Sapphire or CamDisplay. **Push nothing.** Never stash, reset or switch branches.
- **Commits.** Follow each repo's `agents/commits.md`: Conventional subjects, split finely, and every commit builds, the stub builds included. **No `Co-Authored-By` trailer and no AI attribution anywhere.** No private ruling or plan section numbers in code, comments, docs or commit messages.
- **Versions and releases are the user's call.** Do not touch `Quartz/Core/Info.cs`, `build.json` or any version stamp, and do not run any `release.sh` with a version. Facet 0.2 is unreleased, so new public members in it need no version bump.
- **Lang.**
  - Every new user-facing string is a Lang key with en-US and ko-KR authored together, hunk-split into its feature's commit, with no duplicates (`grep -o '"[A-Z_0-9]*":' file | sort | uniq -d` prints nothing).
  - Core keys go in `Quartz/Resource/Export/Lang/`; a feature's keys go in `Quartz/Features/<X>/Lang/`. `zh-CN.json` is untouched.
  - Tell the user which commits carry Lang keys pending i18n sync.
- **Rig.**
  - Back up the runtime store before every AutoInstall build: `cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"`.
  - One game at a time. Never quit a game you did not launch, and wait 5 s after a quit.
  - Launch even if it steals focus; the user said so.
  - Steam cloud conflict: choose LOCAL. Screen Time: Ignore Limit.
  - Play stats the user makes during a run are kept: key counts, PlayCount, calibration timings. Everything else a run changes is restored; prove it with md5 lists.
  - The user's shell prints a directory listing after every `cd`, so use absolute paths in anything whose output you keep.
  - After a Facet change, refresh the rig with `cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Always give an explicit `REPOS`.
- **The old menu is unchanged for players.** The exceptions are bug fixes named in a task. Both menus edit the same settings objects, so a change in one shows in the other. Classic toggle hotkeys keep working: `ToggleBinds` fires the classic toggle, and the Facet row re-reads it.
- **Doors.**
  - Outside `Quartz/UI/FacetUi/`, Facet is reached only through `FacetBridge`.
  - Outside `Quartz/Prism/`, PrismLib is reached only through `PrismBridge`.
  - No PrismLib or Facet type in any bridge field or lambda cache.
  - Every wrapper other code calls exists in every flavour, with gated bodies. That includes `OverlayPreview`, which names only UnityEngine and UIElements types and lives outside FacetUi.
- **Quartz conventions:**
  - files ≤ 500 lines;
  - no silent catch (log it, or `Diag.Ignore(e)` after a log line);
  - namespace = folder;
  - zero CS warnings;
  - `python3 scripts/check_conventions.py` reports all `ok:`.
- **CI stubs.** Every task that adds a Facet or UIElements use in release code ends with `tools/gen-stubs.sh` and a `chore: regenerate stubs for …` commit, placed before the code that needs it. Build `stubs/Stubs.proj` first. Commit only the Facet, UIElements and UnityEngine entries, and restore the known 0Harmony drift hunks from HEAD.
- **Flavours.** IL2CPP configs and the KeyViewer flavour still build. Everything in `FacetUi/` stays `#if !IL2CPP`; the new menu exists only where `FacetBridge.Available()`.
- **Performance.**
  - First open of the new menu: ≤ 50 ms after warm-up, on a Quartz-only install.
  - Closed tick: ≤ 2 µs.
  - A preview costs nothing while its pane is hidden: no camera, no RenderTexture, no tick.
  - While shown, one `Camera.Render()` per frame: ≤ 1 ms average.
  - A setting change shows in the preview within 150 ms.
- **Self-test rule.** If a plan 6, 9 or 10 check fails only because a page moved, fix its selector, never its assertion.

## Review Focus

1. **A borrowed element must come back.**
   - Any exit must restore the canvas render mode, layer, transform and visibility within one frame: switching tab or page, closing the menu, Escape, the hand-off to classic, starting the layout editor, switching the feature off with its page open, a scene change, or Quartz being disabled.
   - Leaving a page while in a level puts the element back on screen.
   - Pinned in Task 4: lease release on every path, plus checks.
2. **A setting changed in the new menu behaves exactly like the classic row.**
   - The same field, the same `Apply`, the same save.
   - The live classic control shows the new value when the classic menu opens.
   - A hotkey bound from either menu fires.
   - Pinned per page by the parity and classic-sees checks (Tasks 5–11).
3. **Overlay Core switched off.** Its dependants show the stub with "needs Overlay Core", in Korean too, after a language change. Switching a feature off or on with its page open swaps stub and page within 3 frames. Pinned in Tasks 3 and 5.
4. **The preview shows something sensible in level select,** where the menu is usually opened: sample values for elements that only show in a level, and the real element for the Key Viewer. It never shows a blank stage without a note saying why. Pinned per page in Tasks 6–11.
5. **Fonts and languages change while a page is open.** A newly found font appears in the font dropdown, the labels relabel, and Korean initials find the moved rows. Pinned in Tasks 5 and 6.

---

## File structure

```
F/Facet/Controls.Values.cs (Switch)  Nav.cs (NavItem.Icon, rail)   Theme sizes (Icon)          modified   Task 1
P/PrismLib.UI/Toolkit/Suite.cs (pill switch)  P/tools/LayoutProbe/AutoTest.Suite.cs        modified   Task 1
Q/Quartz/UI/FacetUi/QuartzShell.cs QuartzShell.Pages.cs ShellFeatures.cs                     modified   Task 2
Q/Quartz/Features/FeatureContext.cs (feature names kept)  Combo Lang (missing tooltips)      modified   Task 3
Q/Quartz/Overlay/OverlayPreview.cs                                                         new        Task 4
Q/Quartz/UI/FacetUi/FacetOverlayPreview.cs  ShellPage.cs  ShellRows.cs                     new        Tasks 4–5
Q/Quartz/UI/FacetUi/OverlayPages/{General,Combo,SongTitle,Judgement,ProgressBar,KeyViewer,Panels,Calibration}.cs   new   Tasks 5–11
Q/Quartz/UI/FacetUi/FacetSelfTestChecks.{Polish,Previews,OverlayPages}.cs                  new        self-test sections
Q/Quartz/Features/*/<Overlay>.cs: ShouldShow, sample, Register (one block each)             modified   Tasks 4, 6–11
Q/Quartz/Features/*/Lang/{en-US,ko-KR}.json   Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json   modified
```

`OverlayPages/` is a new folder, so its namespace is `Quartz.UI.FacetUi.OverlayPages`.

## In-game self-test run (all tasks)

`M` is `facet-selftest` unless a step says `prism-selftest`. Use one marker per launch.

```bash
pgrep -f ADanceOfFireAndIce >/dev/null && { echo "game running: wait, do not quit it"; exit 1; }
cp -R "$D/Runtime" "$HOME/QuartzRuntime-backup-$(date +%Y%m%d-%H%M%S)"
scripts/build.sh Debug ML
rm -f "$D/$M.log"; touch "$D/$M"
open steam://rungameid/977950
# poll every 10 s, up to 5 min, until the log holds DONE; the game quits itself
grep -E '^(FAIL|INFO|DONE)' "$D/$M.log"; rm -f "$D/$M"
```

Expected: no `FAIL` line, and the last line is `DONE pass=<n> fail=0`. Re-run once before diagnosing a FAIL that looks like outside input, such as a window that opened by itself or key counts that moved.

---

### Task 1: Pill switches, switches that don't slide in, and icons in the rail (Facet and PrismLib)

**Files:**
- Modify: `F/Facet/Controls.Values.cs` (`Switch`), `F/Facet/Nav.cs` (`NavItem`, the rail row builder), Facet's `Sizes` (wherever `SwitchRadius` lives), `F/tests/FacetTest.cs`, and Facet's AutoTest if it checks the rail or switches.
- Modify: `P/PrismLib.UI/Toolkit/Suite.cs:35`, `P/tools/LayoutProbe/AutoTest.Suite.cs:198`.
- Refresh: `Q/lib/Facet.0.2.dll` and `P/lib/Facet.0.2.dll`, using each repo's `tools/update-facet.sh` with `FACET_ROOT=F`.

**Interfaces:**
- **A switch's first paint snaps.** `Switch`'s `show(v)`:
  - The first call, and any call while `knob.panel == null` or before the knob has a layout, sets `knob.style.left` to the target directly.
  - Later calls animate with `Anim.Move` as today.
  - Today `Anim.Move` starts from `resolvedStyle.left`, which reads 0 on a never-laid-out element. That is why every switch on a rebuilt page slid in from off; the comment at ~:407 assumes NaN.
- **`public Background Icon` on `NavItem`** (the default empty `Background` means none).
  - The rail draws it left of the title, inside the same row: a square of `Sizes.Icon` (new field, default 16), a gap of `Sizes.Gap`, and the label after it.
  - Tint: `TextMuted` when the item is not active, `Text` when active, through `style.unityBackgroundImageTintColor` driven by the theme's roles. No literal colours.
  - Items without an icon keep their current left edge. The rail also keeps it for items with an icon, and the label shifts right.
- **Every value control in a row ends on the same right edge.** That covers the switch, the slider's number field, the text field, the dropdown box, the colour swatch, the key field and the action button. Today `Ui.Btn` and the field builders leave a trailing `marginRight = Sizes.Gap`, so dropdowns and text fields end about 12 px left of switches (user, second look). Zero the trailing margin of controls placed in a row's control column. Keep inter-control gaps as left margins.
- **The dropdown's ▾ sits `Sizes.ControlPad` inside the box's right border.** Today it is pinned from the cell's edge and lands on the border.
- **Pill switches (user's choice).** `Suite.Wear` sets `s.SwitchRadius = s.SwitchHeight / 2f` and `s.KnobRadius = (s.SwitchHeight - 4f) / 2f`. Every other radius stays `Tokens.Radius` (2).

- [ ] **Step 1: Failing tests.**
  - In Facet's offline or AutoTest (whichever can see layout), a switch built with `true` and attached has `knob.style.left` already at the on position on its first frame, with no running animation. Assert the knob's `resolvedStyle.left` equals `on` after one layout pass.
  - A `NavItem` with an `Icon` draws an element named `<title>-icon` of width `Sizes.Icon`, left of its label.
  - In Facet's autotest, a card holds one Toggle, Slider, Text, Dropdown, Colour, Key and Action row. Every control's `worldBound.xMax` is equal (± 1 px), and the dropdown's `-arrow` right edge is ≥ `Sizes.ControlPad − 1` inside the box's `worldBound.xMax`.
  - In LayoutProbe, change the radius assertion at `AutoTest.Suite.cs:198` to `sz.SwitchRadius == sz.SwitchHeight / 2f && sz.KnobRadius == (sz.SwitchHeight - 4f) / 2f`.
- [ ] **Step 2: Run** Facet's `test.sh` and its autotest. Expected: FAIL on the snap and icon checks.
- [ ] **Step 3: Implement** the three changes.
- [ ] **Step 4: Run** Facet's `test.sh` (ALL PASS) and its autotest. Expected: no new FAIL names; the 18 environmental FAILs that occur beside Prism mods are known.
  - Refresh both lib copies and check their md5s are equal.
  - Run `./dev.sh` with explicit REPOS, then LayoutProbe in game: the suite checks PASS.
- [ ] **Step 5: Commit.**
  - Facet: `fix: paint a new switch in place instead of sliding it in`, then `feat: draw an optional icon beside a sidebar entry`, then `fix: end every row control on the same right edge and inset the dropdown arrow`.
  - PrismLib: `chore: refresh Facet 0.2`, then `feat: give the suite round switches`.

### Task 2: The new menu's first-look fixes (Quartz)

**Files:**
- Modify: `Q/Quartz/UI/FacetUi/QuartzShell.cs` (`ApplyLook`), `QuartzShell.Pages.cs` (rail items), `ShellFeatures.cs` (toolbar), `FacetSelfTestChecks.Settings.cs:167,176`.
- Create: `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.Polish.cs`.

**Interfaces:**
- **`internal const float QuartzShell.BaseScale = 1.2f`.** `ApplyLook` sets `Window.Scale = Conf.UIScale / 0.85f * BaseScale`, so the classic default of 0.85 shows the new menu at 1.2×. The classic menu is unchanged.
- **Rail icons.** Each category's `NavItem.Icon = Background.FromSprite(MainCore.Spr.Get(c.Icon))` when `c.Icon` is set (`UI/Nav/NavCategory.cs:7`). `IconScale` is ignored, since the rail draws a fixed square.
- **Edge alignment.**
  - Every direct child of a moved page's content shares the cards' outer left and right edges: the page header, cards and toolbars.
  - The Features filter becomes ONE toolbar row, on the cards' edges: the text field takes the remaining width, and the All/On/Off chips sit at its right end.
  - Fix any other moved page (Home, Settings, Effect Remover) the check finds.

- [ ] **Step 1: Write `FacetSelfTestChecks.Polish`.**
  - **Scale:** with `Conf.UIScale` 0.85, `Window.Scale ≈ 1.2` (± 0.001). Update the two Settings asserts to `/ 0.85f * 1.2f`.
  - **Icons:** every rail item whose category has an icon has a visible `-icon` child.
  - **Control edges:** on `settings.main`, every row's control in the first card ends at the same `worldBound.xMax` (± 1 px). That is the user's second-look screenshot: hotkey field, modifier dropdown, two switches.
  - **Edges:** on `home.overview`, `features.main`, `settings.main` and `visuals.effectremover`, after 2 frames, every direct child of the page content with `display != None` has `worldBound.xMin` and `xMax` equal to the first card's, ± 1 px.
  - **No slide-in:** toggle a feature from its Features tile, wait for the page rebuild (3 frames), then check that every switch's knob `resolvedStyle.left` already sits at its state's position on the first frame after the rebuild.
- [ ] **Step 2: Run** the self-test. Expected: FAIL on scale, icons and edges. The slide-in check already passes once Task 1 is in the rig.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`.
- [ ] **Step 5: Commit** `feat: show the menu larger and with category icons`, then `fix: line the new menu's toolbars up with its cards`, then `test: check the new menu's scale, icons and edges`.

### Task 3: A feature's name survives switching it off

**Files:**
- Modify: `Q/Quartz/Features/FeatureContext.cs` (`RegisterTranslations` ~:118-134, `Cleanup` ~:188).
- Modify: `Q/Quartz/Features/Combo/Lang/{en-US,ko-KR}.json` (the missing tooltips).
- Modify: `FacetSelfTestChecks.Pages.cs`.

**Interfaces:**
- **Keep each feature's name.** `RegisterTranslations` also merges, per language, a one-key JSON `{ "<Info.NameKey>": "<that language's value>" }` under the source `"feature-names"`. `Cleanup` never forgets that source, so `Translator.Load`'s `ReapplyMerged` keeps every feature's name after a language change while the feature is off.
  - Build the JSON with the same serializer the translator reads, escaping quotes and backslashes.
  - Skip a language whose file lacks the key.
- **Add the Combo tooltips that are missing in every language:** `DESC_COMBO_AUTO`, `DESC_COMBO_XPERFECT`, `DESC_COMBO_SOLIDCOLOR` and `DESC_COMBO_PERFECTCOLOR_ENABLED`.
  - The en-US text is the English fallback in `PageCombo.cs` (inventory §4).
  - ko-KR:
    - "자동 판정(홀드, 반복 등)도 콤보에 셉니다"
    - "X 판정만 콤보로 셉니다"
    - "콤보 수에 따라 바꾸지 않고 한 가지 색만 씁니다"
    - "최대 콤보에 이르면 완벽 색으로 바꿉니다"

- [ ] **Step 1: Write the check.**
  1. Switch Combo off.
  2. Set `Tr.Language = "ko-KR"` and reload, the same path a language change takes.
  3. Within 3 frames, the Overlay tab row's Combo tab and the Combo stub's header read `Tr.Get("SECTION_COMBO")` in Korean, not "Combo".
  4. Restore the feature, the language and `Features.json`.
- [ ] **Step 2: Run.** Expected: FAIL (the tab reads "Combo").
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`, and `scripts/test.sh` passes.
- [ ] **Step 5: Commit** `fix: keep a switched-off feature's name in the player's language`, then `fix: translate Combo's tooltips`, with the Lang hunks.

### Task 4: The preview host

**Files:**
- Create: `Q/Quartz/Overlay/OverlayPreview.cs`, `Q/Quartz/UI/FacetUi/FacetOverlayPreview.cs`, `Q/Quartz/UI/FacetUi/FacetSelfTestChecks.Previews.cs`.
- Modify: `Q/Quartz/Features/Combo/ComboOverlay.cs`: `ShouldShow`, the sample, `Register`/`Unregister`.
- Lang (core): `PREVIEW`, `MENU_PREVIEW_IN_LEVEL`.

**Interfaces** (follow `preview-design.md` "The design" closely; it carries the exact Unity calls):
- **`OverlayPreview`** lives in `internal static class OverlayPreview` (namespace `Quartz.Overlay`). It names only UnityEngine and UIElements types, and is `#if !IL2CPP` with no-op bodies elsewhere.
  - `internal static string Target { get; }` and `internal static bool Is(string id)`.
  - `internal static void Register(string id, Func<Canvas> canvas, Func<IEnumerable<RectTransform>> frame)` and `internal static void Unregister(string id)`.
  - `internal static Lease Take(string id)` returns null when the id is not registered, its canvas is null, `UICore.IsArranging` holds, or another lease is out.
  - **`Lease`:**
    - `Render(VisualElement stage)` (re)creates the RT at `stage.worldBound × stage.panel.scaledPixelsPerPoint`, rounded to multiples of 32 px. It frames the union of the `frame` rects at true size, shrinking only to fit (×1.15 margin). The clear colour is opaque, taken from the theme's `Stage` role after layout. It then calls `cam.Render()`.
    - `Release()` is idempotent and null-safe. It restores render mode, layer (recursively), `localScale`, rotation, `sizeDelta` and position. It destroys the camera GameObject, releases and destroys the RT, and clears `Target`.
  - **Layer:** prefer 31, else the highest of 22–31 that no camera in `Camera.allCameras` culls. Re-pick it on every `Take`.
  - **Parking:** the canvas parks at (0, −20000, 0). The camera is "QuartzPreviewCamera", under `MainCore.Root`, with `enabled = false`.
  - **Safety nets:** every lease is released on `SceneManager.activeSceneChanged`, on `UICore.IsArranging` turning true (checked in `Render`), on the overlay's `Unregister`, and on Quartz shutdown.
- **`internal static VisualElement FacetOverlayPreview.Pane(VisualElement right, string overlayId)`** = `Controls.Preview(right, "PREVIEW", o => …)` with:
  - `Aspect` = 16:9 and `EveryMs` = 0;
  - `Show` = `Take`, `Tick` = `lease?.Render(stage)`, `Hide` = `Release`;
  - `Note` = `MENU_PREVIEW_IN_LEVEL` while `Take` returned null;
  - `Link` = `MENU_EDIT_LAYOUT` and `OnLink` = `QuartzShell.EditLayout`, shown only when `ShellModel.HasLayout(overlayId)` and `PrismBridge.UiAvailable`. Every Overlay feature's overlay id equals its feature id.

  Its `Id` is `<overlayId>-preview`.
- **Per overlay, the same three edits.** Here they are for Combo; Tasks 6–11 repeat them:
  1. `ShouldShow()` gains `|| OverlayPreview.Is(Id)`.
  2. The sample: `count = (arranging || OverlayPreview.Is(Id)) && Combo.Count <= 0 ? 42 : Combo.Count`.
  3. `OverlayPreview.Register(Id, () => canvas, () => new[] { root })` in `Initialize`, and `Unregister` in `Dispose`.
- **Lang (core):**

  | Key | en-US | ko-KR |
  |---|---|---|
  | `PREVIEW` | Preview | 미리보기 |
  | `MENU_PREVIEW_IN_LEVEL` | Shows here once the element is loaded | 요소가 로드되면 여기에 표시됩니다 |

- [ ] **Step 1: Write `FacetSelfTestChecks.Previews`** with a reusable `PreviewChecks(string pageKey, string overlayId, Func<bool> applySetting, Func<bool> elementChanged)`. Use it here on a scratch page: a Facet window holding only `FacetOverlayPreview.Pane(…, "combo")`. Tasks 6–11 use it on the real pages.
  - **Show** (within 10 frames):
    - `OverlayPreview.Target == id`;
    - the canvas `renderMode == WorldSpace`;
    - the overlay root is `activeInHierarchy`;
    - the RT size is within 32 px of `worldBound × ppp`.
  - **Drawn:** `ReadPixels` the RT. More than 50 pixels differ from the clear colour.
  - **Update:** `applySetting()` (through a Facet control's `Set` where one exists). `elementChanged()` turns true within 150 ms, polled per frame on `Time.realtimeSinceStartup`. Read element properties such as `fontSize` or `color`, never TMP `.text`; see preview-design.md.
  - **Hide:** close the window. Within 1 frame `renderMode == ScreenSpaceOverlay`, the layer is restored, the camera and RT are gone and `Target == null`. Within 3 frames, outside a level, the root is inactive again.
  - **Arranging:** `UICore.SetSharedLayout(true)` with a pane shown releases the lease in the same frame. Restore with `false`.
  - **Cost:** `[perf] preview render mean` over 120 frames ≤ 1 ms. `info` the RT size.
- [ ] **Step 2: Run.** Expected: build errors (`OverlayPreview` is not defined).
- [ ] **Step 3: Implement.** Regenerate the stubs first if the new UnityEngine members (`Background.FromRenderTexture`, `RenderTexture`, `Camera.Render`) are missing from them.
- [ ] **Step 4: Run.** Expected: `fail=0` with the `[perf]` line. Also run the `prism-selftest` marker: plan 9's layout-target checks still pass, so Combo's real element is untouched outside a preview.
- [ ] **Step 5: Commit** `chore: regenerate stubs for overlay previews` (if needed), `feat: preview an overlay by drawing its real canvas into the menu`, `feat: let Combo be previewed`, `test: check overlay previews in game`.

### Task 5: The page skeleton, shared rows, and Overlay ▸ General

**Files:**
- Create: `Q/Quartz/UI/FacetUi/ShellPage.cs`, `ShellRows.cs`, `OverlayPages/General.cs`, `FacetSelfTestChecks.OverlayPages.cs`.
- Modify: `QuartzShell.Pages.cs` (the `Moved["overlay.general"]` entry).
- Lang (core): `MENU_SET_HOTKEY`, `MENU_CLEAR_HOTKEY`, `MENU_HOTKEY_PRESS`. Lang (Overlay): `OVERLAY_GENERAL_DESC`.

**Interfaces:**
- **`ShellPage.Feature(VisualElement p, string featureId, string titleKey, string descKey, string overlayId, Action<VisualElement> cards)`:**
  - Builds `Controls.PageHeader(p, titleKey, QuartzShell.FeatureSwitch(featureId), o => { o.Id = titleKey; o.Description = descKey; })`.
  - When `overlayId` is set, adds `Controls.Columns(p, out right, o => { o.Left = 1.25f; o.Right = 1f; o.StackBelow = 760f; })`: `cards(left)` fills the left column, and `FacetOverlayPreview.Pane(right, overlayId)` the right.
  - Otherwise `cards(p)`.
  - The edge rule from Task 2 holds for both layouts.
- **`ShellRows`.** Every helper writes through `QuartzShell.Writes`, then runs the overlay's `apply` and `save` (save = `RequestSave`, which is debounced, so saving per change is fine). `Id` = the label key.
  - `Toggle(VisualElement card, string key, string classicId, Bind<bool> bind, Action apply, Action save, Action<Options<bool>> configure = null)`: a `Controls.Toggle` whose `ContextMenu` offers `MENU_SET_HOTKEY` and, when bound, `MENU_CLEAR_HOTKEY`.
    - Setting a hotkey captures with `KeyCaptureService` (the modifier is read with `Keybind`'s held state) and writes `ToggleBinds.Set(classicId, mod, key)`. Clearing calls `ToggleBinds.Clear(classicId)`.
    - The row's `TooltipText` shows the bound key (`Keybind.Format`) when there is one.
    - The classic id is the lowercase classic `id` from inventory.md, so binds are shared with the classic menu.
  - `Slider(card, key, Bind<float> bind, float min, float max, float step, string format, Action apply, Action save, Action<SliderOptions> configure = null)`.
  - `Colour(card, key, Func<Color> get, Action<Color> set, Action apply, Action save, bool alpha = true)`.
  - `Anchor(card, labelKey, Func<int> anchor, Func<bool> closest, Action<int> setAnchor, Action<bool> setClosest)`.
    - A `Controls.Dropdown`: index 0 = `ANCHOR_CLOSEST`, 1..9 = the nine anchors (`OverlayAnchors` names); it reads `closest ? 0 : anchor + 1`.
    - Choosing Closest calls `setClosest(true)` and `Reorganizer.SnapAllAnchors()`. Choosing an anchor calls `setClosest(false)` and `setAnchor(a)`, which is the overlay's `SetAnchor` and resets its position as classic does (inventory §0.4).
  - `Font(card, string overlayKey)`.
    - A `Controls.Dropdown` over `[FontManager.FollowGlobal, .. FontManager.GetAvailableFonts()]`, displayed as `FONT_OVERLAY_GLOBAL` and `FONT_DEFAULT_OF`, the way `OverlayFontPicker` names them. Its value goes through `FontManager.SetOverlayFont`.
    - `ItemFont` is null (plain text): Facet wants a UnityEngine `Font`, and these are TMP assets.
    - On `FontManager.OnFontCatalogChanged`, call `QuartzShell.Changed()` so the page rebuilds with the new list. Unhook it on the shell's shutdown.
  - `ResetPosition(card, key, Action reset)` = `Controls.Action(card, "", key, reset)`.
  - `Shadow(card, string prefix, Bind<bool> on, Bind<float> x, Bind<float> y, Bind<float> soft, Func<Color> get, Action<Color> set, float xyRange, Action apply, Action save)`.
    - The toggle uses key `<prefix>`. The X, Y, Softness and Colour rows use the keys inventory.md gives for that page.
    - Those four rows sit in `Controls.Advanced(card)` and are `VisibleWhen = () => on.Get()`.
- **Overlay ▸ General** (inventory §1, rows 1–6):
  - `ShellPage.Feature(p, "overlay", "MODULE_OVERLAY_CORE", "OVERLAY_GENERAL_DESC", null, …)`; no preview, since `OverlayMotion` draws nothing.
  - Card `OVERLAY_GENERAL` holds row 1.
  - Card `SECTION_POP_IN_ANIMATION` holds row 2 as a `Controls.ToggleGroup`, then rows 3–6 inside it. Row 4's items are the `Easing` names, as classic shows them untranslated.
  - `PopSeconds`: classic passes 0.5 as the slider default and the class default is 1. Use the class default as `o.Default` and leave the field alone.
- **Lang:**

  | Key | Where | en-US | ko-KR |
  |---|---|---|---|
  | `MENU_SET_HOTKEY` | core | Set hotkey | 단축키 설정 |
  | `MENU_CLEAR_HOTKEY` | core | Clear hotkey | 단축키 지우기 |
  | `MENU_HOTKEY_PRESS` | core | Press a key… | 키를 누르세요… |
  | `OVERLAY_GENERAL_DESC` | Overlay | Turns every overlay on or off, and sets how they slide in | 모든 오버레이를 켜고 끄며, 나타나는 방식을 정합니다 |

- [ ] **Step 1: Write the reusable checks in `FacetSelfTestChecks.OverlayPages`.**
  - **`Parity(pageKey, string[] keys)`:** each key's `<KEY>` (or `<KEY>-input`) element exists on the moved page once its `VisibleWhen` holds.
  - **`ClassicSees(pageKey, string toggleKey, Func<bool> field)`:**
    1. Flip the Facet toggle.
    2. `QuartzShell.OpenClassic(state)`.
    3. Check the live classic `UIToggle.Value == field()` (plan 10's `LiveToggle` helper).
    4. Restore.
  - **`Hotkey(pageKey, toggleKey, classicId)`:**
    1. Bind through the context menu path.
    2. Check `ToggleBinds.TryGet(classicId)` names the key.
    3. Fire the bound key with the self-test's key-probe prefix (plan 9's F15 pattern).
    4. Check the field flips and the Facet row shows it within 150 ms.
    5. Clear the bind.
  - **For General:** `Parity("overlay.general", [rows 1–6 keys])`; `ClassicSees` on row 1; `Hotkey` on row 6 (`overlay_pop_exit`).
  - **Overlay Core off:** with Overlay Core off, `overlay.combo`'s tab shows the stub, whose description contains `Tr.Get("MODULE_OVERLAY_CORE")`. Restore every feature and `Features.json`.
  - **Korean initials:** `Nav.Filter(Hangul.Initials(Tr.Get("OVERLAY_POP_EXIT")))` under ko-KR finds `OVERLAY_POP_EXIT` on `overlay.general`. Restore.
- [ ] **Step 2: Run.** Expected: FAIL (General is a classic card).
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`. Run `scripts/test.sh` and the four flavour builds too.
- [ ] **Step 5: Commit:**
  - `feat: add the page skeleton and shared rows for overlay pages` (`ShellPage`, `ShellRows`, the core Lang hunk);
  - `feat: move Overlay General into the new menu` (with the Overlay Lang hunk);
  - `test: check overlay pages' parity, hotkeys and classic view in game`.

### Task 6: Overlay ▸ Combo

**Files:** create `OverlayPages/Combo.cs`; modify `QuartzShell.Pages.cs` (`Moved["overlay.combo"]`), the Combo Lang (`COMBO_DESC`), and `FacetSelfTestChecks.OverlayPages.cs`.

**Interfaces:**
- `ShellPage.Feature(p, "combo", "SECTION_COMBO", "COMBO_DESC", "combo", …)`. Cards, with rows from inventory §4:

  | Card | Rows | Notes |
  |---|---|---|
  | `SECTION_COMBO` | 1, 2, 5, 6, 4 (font) | 2 only when `XPerfectBridge.Installed` |
  | `HEADING_LABEL` | 7, 8, 9, 10, then `Shadow("COMBO_CAPTION_SHADOW_ENABLED", …)` over 11–15 | 8–10 are `VisibleWhen` row 7 is on; 8 is `Controls.Text` with Width 200 and the classic 24-character limit |
  | `HEADING_COUNT` | 16, then `Shadow("COMBO_COUNT_SHADOW_ENABLED", …)` over 17–21 | |
  | `HEADING_ANIMATION` | 22; 23–25 in `Advanced` | 23–25 are `VisibleWhen` row 22 is off |
  | `HEADING_COLOR` | 27, 28, 29, 30, 31, 26 | 30 is `VisibleWhen` row 27 is off; 31 is `VisibleWhen` row 28 is on; 26 (the int) is an `IntSlider` |
  | `MENU_LAYOUT` | 3 (anchor), 32 (reset position) | |

- Callbacks follow the classic table: `Apply` vs `ApplyCaptionShadow` vs `ApplyCountShadow` vs none (rows 23–25 and 29–31 only save; the overlay reads them per frame).
- Lang (Combo): `COMBO_DESC` = "Shows your current combo" / "현재 콤보를 보여줍니다".

- [ ] **Step 1: Checks.**
  - `Parity("overlay.combo", <the keys of rows 1–32>)`.
  - `ClassicSees` on row 7.
  - `Hotkey` on row 22 (`combo_nopop`).
  - `PreviewChecks("overlay.combo", "combo", set row 5 FontSize +10 through its control, valueText.fontSize changed)`. Restore the size.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`.
- [ ] **Step 5: Commit** `feat: move Combo into the new menu with a live preview`, then `test: check the Combo page in game`.

### Task 7: Overlay ▸ Song Title and Overlay ▸ Judgement

**Files:**
- Create `OverlayPages/SongTitle.cs` and `OverlayPages/Judgement.cs`.
- Modify `SongTitleOverlay.cs` and `JudgementOverlay.cs`: the three preview edits from Task 4.
- Modify `QuartzShell.Pages.cs` and the Lang of both features.

**Interfaces:**
- **Song Title** (inventory §6): `ShellPage.Feature(p, "songtitle", "SECTION_SONG_TITLE", "SONGTITLE_DESC", "songtitle", …)`.

  | Card | Rows | Notes |
  |---|---|---|
  | `SECTION_SONG_TITLE` | 1, 2 | 1 is `Controls.Text`, Width 260, with the classic 80-character limit |
  | `HEADING_TEXT` | 4 (font), 5, 6, 7, then `Shadow("SONGTITLE_SHADOW", …)` over 8–12 | `HEADING_TEXT` is a new core key, unless an equivalent exists |
  | `MENU_LAYOUT` | 3, 13 | |

  - **Preview sample:** `BuildBody(arranging || OverlayPreview.Is(Id))` shows the placeholder through `Conf.Format` outside a level.
  - **Frame:** `{ root }`.
- **Judgement** (inventory §5): `ShellPage.Feature(p, "judgement", "SECTION_JUDGEMENT", "JUDGEMENT_DESC", "judgement", …)`.

  | Card | Rows | Notes |
  |---|---|---|
  | `SECTION_JUDGEMENT` | 1, 3 (font), 4, 5, then `Shadow("JUDGEMENT_SHADOW_ENABLED", …)` over 6–10 | 1 only when `XPerfectBridge.Installed` |
  | `SECTION_JUDGEMENT_POPUP_FONT` | 12 as a `ToggleGroup`, 13 inside | These write `MainCore.Conf` through `MainCore.ConfMgr.RequestSave()` and call `InGameOverlayFont.Refresh` and `RefreshSizeOnly`, as classic does |
  | `MENU_LAYOUT` | 2, 11 | |

  - **Preview sample:** outside a level, a fixed 9-slot row `{ 0, 2, 5, 31, 412, 27, 4, 1, 0 }` in `UpdateMultiLabel`/`UpdateCompact`, and the real counts in a level.
  - The game's judgement colours are NOT this page's business. The overlay keeps `Judgement.SlotColors`. The spec's coloured judgement tiles belong to pages with judgement choices: Judgement Restriction (Gameplay) and Hide Judgements (Visuals), in a later plan.
- **Lang:**

  | Key | Where | en-US | ko-KR |
  |---|---|---|---|
  | `SONGTITLE_DESC` | SongTitle | Shows the level's artist and title | 레벨의 아티스트와 제목을 보여줍니다 |
  | `JUDGEMENT_DESC` | Judgement | Counts each judgement as you play | 플레이 중 판정별 횟수를 셉니다 |
  | `HEADING_TEXT` | core | Text | 텍스트 |

- [ ] **Step 1: Checks.**
  - Song Title: `Parity` (rows 1–13); `ClassicSees` on row 2; `Hotkey` on row 8 (`songtitle_shadow`); `PreviewChecks` with row 7's Text Color set to red, reading `text.color`.
  - Judgement: `Parity` (rows 1–13); `ClassicSees` on row 6; `PreviewChecks` with row 4 at Size 1.5, reading `labels[0].fontSize`, or the compact label's.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`.
- [ ] **Step 5: Commit** `feat: move Song Title into the new menu with a live preview`, `feat: move Judgement into the new menu with a live preview`, `test: check the Song Title and Judgement pages in game`.

### Task 8: Overlay ▸ Progress Bar

**Files:** create `OverlayPages/ProgressBar.cs`. Modify `ProgressBar.cs` (the preview edits), `QuartzShell.Pages.cs`, and the ProgressBar Lang.

**Interfaces** (inventory §3):
- `ShellPage.Feature(p, "progressbar", "SECTION_PROGRESS_BAR", "PROGRESSBAR_DESC", "progressbar", …)`.

  | Card | Rows |
  |---|---|
  | `SECTION_PROGRESS_BAR` | 3 (style), 1, 2 |
  | `HEADING_SIZE` | Line: 4, 5. Modern: 6, 7, 9; 8 and 10 in `Advanced` |
  | `HEADING_COLOR` | 11, 12a, the gradient stop rows, 13, 14 |
  | `MENU_LAYOUT` | 15, 16 (Modern only) |

- **Style** swaps rows with `VisibleWhen`, not a rebuild: `Line` rows show when `Conf.Style == Line`, Modern rows otherwise. Changing Style still calls `UICore.Rebuild()` (the classic page rebuilds as today), then `QuartzShell.Changed()`.
- **Gradient stops.**
  - A container rebuilt by a `Follow()` whenever the stop count, order or `FillGradient.Enabled` changes, the way `FacetEffectRemover` follows its mode.
  - Per stop: `Colour` (12b), `Slider` 0–100 (12c; it sorts on `Committed`, then follows), and a `Controls.Action` remove (12d, when Count > 1).
  - After the stops comes an Add action (12e, when Count < 8).
  - Ids carry the stop index, as the classic ids do.
- **Preview.**
  - Sample: `GetProgressValues` gives `start = 0, now = 0.42f` while previewing outside a level.
  - Frame: Modern frames `{ border }`. Line frames a centred 600-canvas-unit slice of the line at true size, as preview-design.md describes.
- Lang (ProgressBar): `PROGRESSBAR_DESC` = "Shows how far into the level you are" / "레벨 진행도를 보여줍니다".

- [ ] **Step 1: Checks.**
  - `Parity` for each style:
    1. Set Line and check its rows.
    2. Set Modern and check its rows.
    3. Restore.
  - Gradient: enable it. Add a stop: the count is +1 and three rows appear within 3 frames. Remove it. Restore.
  - `ClassicSees` on row 1.
  - `PreviewChecks` with row 13's Background Color set to red, reading `back.color`, in both styles.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`.
- [ ] **Step 5: Commit** `feat: move Progress Bar into the new menu with a live preview`, then `test: check the Progress Bar page in game`.

### Task 9: Overlay ▸ Key Viewer

**Files:** create `OverlayPages/KeyViewer.cs`. Modify the `KeyViewerOverlay` partials (the preview edits in `Update.cs` and `Lifecycle.cs`), `QuartzShell.Pages.cs`, and the core Lang (`KEYVIEWER_DESC`, `MENU_KV_EDITOR`).

**Interfaces** (inventory §2; the canvas editor stays classic):
- `ShellPage.Feature(p, "keyviewer", "SECTION_KEY_VIEWER", "KEYVIEWER_DESC", "keyviewer", …)`.

  | Card | Rows |
  |---|---|
  | `SECTION_KEY_VIEWER` | 2, 9 (when `KvKeyLimiterBridge.Available`), 0 (font) |
  | `MENU_KV_EDITOR` | One `Controls.Action(card, "MENU_KV_EDITOR", "MENU_CLASSIC_OPEN", () => QuartzShell.OpenClassic(state))`, with `state` from `NavRegistry.StateFor("overlay.keyviewer")` |
  | `KEYVIEWER_DM_NOTE` | 18, 19, 20, 21, 22, 23, 24, 25, 26; 27, 28, 29 and 30 in `Advanced` |
  | `KEYVIEWER_GHOSTRAINDOTTED` | 31, with 32 and 33 `VisibleWhen` 31 is on |
  | `KEYVIEWER_TABUB` | 3; when 3 is on: 4, 5, the image Info row, 6, 7, 8 |
  | `KEYVIEWER_DM_CSS_ENABLED` | the CSS Info row, 10, 11, 12 |
  | `KEYVIEWER_JS_TITLE` | the status Info row, 13, one `ShellRows.Toggle` per `conf.JsPlugins` entry (label = the plugin Name, no Lang), 15, 16, 17. After import or clear, call `QuartzShell.Changed()` so the plugin rows rebuild |
  | `MENU_LAYOUT` | 34, 35, 36 |

- **Row 9** (Sync Keys to Key Limiter) writes through `KeyViewerOverlay.SetSyncToKeyLimiter(v)`, not the field.
- **Row 24** (Track Height) calls `KeyViewerOverlay.Rebuild()` on `Committed` only, not on every drag tick.
- **Rows 6, 11 and 15** open the OS file dialog, as classic does. Their status Info rows read live: `Func<string>`.
- **Row 1** (per-tab name) and the editor, inspector, tab strips and file strip stay classic.
- **Preview.**
  - `show = … || OverlayPreview.Is(Id)`.
  - Keys light from real input.
  - Frame the union of `root` and `footRoot` (the rect `RefreshDragBounds` already computes).
  - The Key Viewer is the one element usually visible in level select, so while its page shows it leaves the screen, by design.
- **Lang:**

  | Key | Where | en-US | ko-KR |
  |---|---|---|---|
  | `KEYVIEWER_DESC` | core | Shows the keys you press, with note rain and counts | 누르는 키를 노트 레인과 횟수와 함께 보여줍니다 |
  | `MENU_KV_EDITOR` | core | Key layout, styles and tabs are edited in the classic menu | 키 배치, 스타일, 탭은 기존 메뉴에서 편집합니다 |

- [ ] **Step 1: Checks.**
  - `Parity` (the rows above).
  - `ClassicSees` on row 18 (`keyviewer_dm_note`).
  - `Hotkey` on row 19.
  - The editor link opens classic on `overlay.keyviewer`, and `UICore.Close()` brings the shell back.
  - `PreviewChecks` with row 21 (Scale) at +0.5 through its control, reading the hand root's `localScale` or a key fill `Image`'s rect size.
  - The `[perf]` preview render mean for the Key Viewer is logged as INFO, with no budget beyond the global 1 ms average. If it exceeds that, report the number; do not change `EveryMs` without a ruling.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`.
- [ ] **Step 5: Commit** `feat: move Key Viewer's settings into the new menu with a live preview`, then `test: check the Key Viewer page in game`.

### Task 10: Overlay ▸ Panels

**Files:** create `OverlayPages/Panels.cs`. Modify the `PanelsOverlay` partials (the preview edits), `QuartzShell.Pages.cs`, and the Panels Lang (`PANELS_DESC`, `MENU_PANELS_EDITOR`).

**Interfaces** (inventory §7; the panel and stat lists stay classic):
- `ShellPage.Feature(p, "panels", "SECTION_PANELS", "PANELS_DESC", "panels", …)`.

  | Card | Rows |
  |---|---|
  | `SECTION_PANELS` | font; `Controls.Action(card, "PANELS_CREATE", "PANELS_CREATE", create)` with the classic create body; an Info row "N panels" (`PANEL_COUNT`, new); when N > `PANEL_SOFT_CAP`, `PANEL_TOO_MANY` |
  | `MENU_PANELS_EDITOR` | One `Controls.Action` that opens classic on `overlay.panels` |

- **Preview.**
  - Live `GameStats` values: zeros outside a level, as while arranging.
  - Frame the union of the visible `LivePanel` rects. It usually spans most of the screen, so the pane scales down.
  - With no panels, `Take` returns null and the note shows `PANEL_NO_PANELS`.
- **Lang (Panels):**

  | Key | en-US | ko-KR |
  |---|---|---|
  | `PANELS_DESC` | Text panels with live stats such as accuracy and BPM | 정확도와 BPM 같은 실시간 통계를 담은 텍스트 패널 |
  | `MENU_PANELS_EDITOR` | Panels, their stats and order are edited in the classic menu | 패널과 통계, 순서는 기존 메뉴에서 편집합니다 |
  | `PANEL_COUNT` | {0} panels | 패널 {0}개 |

- [ ] **Step 1: Checks.**
  - `Parity` (font, create, editor link).
  - Create adds a panel; the count Info row and the preview's frame both grow within 3 frames. Remove it the classic way (`Conf.Panels.Remove`, `Save`, `Rebuild`) and restore `Panels.json`'s md5.
  - The editor link opens classic.
  - `PreviewChecks` with the first panel's text colour set to red, reading `LivePanel` text `color`. If there are no panels, create a temporary one and remove it after.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`.
- [ ] **Step 5: Commit** `feat: move the Panels page into the new menu with a live preview`, then `test: check the Panels page in game`.

### Task 11: Overlay ▸ Calibration

**Files:** create `OverlayPages/Calibration.cs`. Modify `CalibrationPopupUI.cs` (`BeginPreview`/`EndPreview` and `Register`), `QuartzShell.Pages.cs`, and the Calibration Lang (`CALIBRATION_DESC`).

**Interfaces** (inventory §8):
- `ShellPage.Feature(p, "calibration", "SECTION_CALIBRATION", "CALIBRATION_DESC", "calibration", …)`.

  | Card | Rows |
  |---|---|
  | `SECTION_CALIBRATION` | 1, 3, 4 |
  | `HEADING_CALIBRATION_SONG` | 5, 6 (an `IntSlider`), 7, 8 |
  | `SECTION_CALIBRATION_TIMING_HISTORY` | Two captions; for each timing, `Controls.Action(card, <"12.3ms">, "CALIBRATION_TIMING_APPLY", () => Calibration.SetOffsetMs(v))`; when there are none, `CALIBRATION_TIMING_NONE` |
  | `MENU_LAYOUT` | 2 |

- **Row 8** is `VisibleWhen` row 7 is on. Classic decided this at build only; the new page follows live.
- **Row 7 off** sets `SongMinimum = 0`, as classic does.
- **The timing history** is built per page visit, the same snapshot rule as classic.
- **Preview.**
  - `CalibrationPopupUI.BeginPreview()` builds the popup with a sample suggestion ("Change input offset from 0ms to 12ms?"), without `EnsureEventSystem` and without the drag object. `EndPreview()` hides it again.
  - `Register` is called with the popup canvas, which is built on demand. Its frame is the popup root.
  - The popup's own sorting order (32760) doesn't matter in WorldSpace.
- Lang (Calibration): `CALIBRATION_DESC` = "Suggests a new input offset after a run" / "플레이 후 새 입력 오프셋을 제안합니다".

- [ ] **Step 1: Checks.**
  - `Parity` (rows 1, 3–8, 2).
  - Row 7 off hides row 8 within 3 frames and sets `SongMinimum == 0`. Restore.
  - `PreviewChecks` with `ShowPopupOnDeath` flipped, reading `root.activeInHierarchy` while previewing. Then a second update check: `DetailedDisplay` flipped, reading the popup's detail text component's `enabled` state, or whatever `BeginPreview` exposes as the visible change.
  - After the preview hides, no `EventSystem` was created by it: the count of `EventSystem` objects is unchanged.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: `fail=0`.
- [ ] **Step 5: Commit** `feat: move Calibration into the new menu with a live preview`, then `test: check the Calibration page in game`.

### Task 12: CI, the runs, the tour and the docs

**Files:** modify `Q/stubs/` (verify only), `Q/agents/project.md`, and `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-07-prism-suite-ui-design.md` (the Switch row of the components table).

- [ ] **Step 1: CI.**
  - Run `tools/gen-stubs.sh`. Commit only a real Facet, UIElements or UnityEngine diff.
  - Build `stubs/Stubs.proj` Release, then the three stub builds (ML, UMM, KeyViewer).
  - Run `scripts/test.sh`, `python3 scripts/check_conventions.py` and `python3 scripts/validate_i18n.py Quartz/Resource/Export/Lang Quartz/Resource/Export/Lang/en-US.json`.
  - Expected: zero errors, all `ok:`, and the validator exits 0.
- [ ] **Step 2: check-bridge,** on the ML and UMM Release builds, in both normal and `NO_UI=1` mode (`P/tools/check-bridge.sh`), with plan 10's method list plus any new ungated wrapper. Expected: 0 FAIL.
- [ ] **Step 3: Run A.** MelonLoader beside Topaz, Sapphire and CamDisplay, with both markers. Expected: `fail=0` twice; keep every `[perf]` line.
- [ ] **Step 4: Run C.** Quartz alone, using the move-aside recipe from the plan 10 Task 11 report (archived in the notes folder as `quartz-menu-shell-final-fix-report.md` and the plan 10 ledger). Run the facet marker. Expected: `fail=0`, and `[perf] new menu first open` ≤ 50 ms.
- [ ] **Step 5: In a level.** Use any level, for example 1-1. Open the new menu on Overlay ▸ Combo:
  - the preview shows live values;
  - Combo has left the screen;
  - after switching to General, Combo is back on screen within 1 frame.

  Do this with the self-test (a `prism-selftest`-style step that enters a level), or report how it was driven. Also log every active camera's culling mask in the level, so the preview layer is confirmed unused there too.
- [ ] **Step 6: The tour.**
  - Reuse the adapted tour from plan 10, uncommitted. Re-shoot every Overlay page into `…/scratchpad/quartz-tour-new/`, plus Home and Features (to show icons and pill switches).
  - Revert the tour and rebuild Debug ML.
  - `git status --short` must be clean in Q, F and P.
- [ ] **Step 7: Docs.**
  - `agents/project.md` "The new menu": previews (`OverlayPreview`, its lease, safety nets), `ShellPage`/`ShellRows`, the moved Overlay pages, which parts stay classic, feature names kept after switch-off, `BaseScale`, rail icons.
  - Spec: the Switch row becomes "A rounded switch (pill track, round knob) — the user's choice, 2026-11-07; everything else keeps 2px corners."
  - Commit Q `docs: describe overlay previews and the moved Overlay pages`, and PrismLib main `docs: record the round-switch decision in the suite spec`. This is a docs-only commit on PrismLib main; commit only that file.
- [ ] **Step 8: Hand back.**
  - Leave all branches unpushed.
  - Report the DONE lines, every `[perf]` line, the tour folder, and the Lang commits pending i18n sync.
  - The roadmap tick is the controller's.
