# Plan 19: user UI feedback on Quartz's Facet pages and the shared Prism windows

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (light run, see Pipeline). Steps use `- [ ]`.

**Goal:** fix every item of the user's 2026-11-16 feedback (shots in
`Quartz/Quartz-facet/.superpowers/sdd/2026-11-16-19-ui-feedback/shots/1.png`..`12.png`).

**Repos:** Quartz-facet (Q, `facet-preview`, base da38ddf), PrismLib-suite (P, `suite-ui`, base 6fa2aec). Topaz untouched
(no file, no `REPOS` entry). Facet is frozen: no Facet edit or rebuild; every fix below that would belong in Facet is a
PrismLib.UI/Quartz workaround, marked "(Facet workaround)". Never edit `.claude/` or any CLAUDE.md.

**Pipeline (user's order, light run):** implement the tasks back to back. Per task: offline only — Q `scripts/test.sh`, Q Debug
ML build, Q CI stub build when a task touches what stubs cover (`tools/gen-stubs.sh --check`), P `xbuild` of both
assemblies, LayoutProbe `build.sh`. No per-task in-game run, no per-task review. Each task still WRITES its self-test checks
(RED-before is shown once, in Task 16, by running the base build's self-tests first). Task 15 installs for the user's hand
test; Task 16 is the single in-game run after the user's feedback.

**Global rules:** every commit builds (Q and P, incl. Q CI stubs; regenerate stubs in the commit that needs them); no check
renamed or lost; Q's PrismLib.UI calls only through `PrismBridge` NoInlining wrappers with a catch (an older PrismLib.UI may
be loaded) and listed in check-bridge's ungated list; new Lang keys in `Quartz/Resource/Export/Lang/en-US.json` and
`ko-KR.json` only (Korean labels plain, sentences in -요 style); P strings through `Words.Own` (Korean in its table);
commit format per `agents/commits.md`, no AI attribution. Read skills `quartz-guide`, `run-quartz`, `prismlib-ui`,
`outline` first.

**Refreshing Q's PrismLib.UI:** after Tasks 2-4 (and again after Task 14's P half), `REPOS="../Quartz/Quartz-facet ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`
from P (check `dev.sh` copies into a Quartz `lib/`; if not, copy `PrismLib.UI/bin/.../PrismLib.UI.dll` into
`Quartz-facet/lib/` by hand). Q tasks that need the new P API (Tasks 4 and 14) come after that refresh.

## Decisions on the open points

- **Pack search (shot 5):** root cause found against the live API (2026-11-16): pack `qvfYqAyj` has `"packOwner": null`.
  `token["packOwner"]` is then a `JValue` (not C# null), and `owner?.Value<string>("nickname")` throws "Cannot access child
  value on Newtonsoft.Json.Linq.JValue". The pack is on page 1 of the default list and of most searches, so every list that
  includes it fails. `referencedLevel: null` and `pack: null` take the same path.
- **"keyviewer-like menu":** the Key Viewer editor's inspector puts its groups on `Facet.Tabs.Pages` tabs (Style / Element /
  Counter / Rain) so one group shows at a time. Combo gets that: one card, six tabs. Stat panels get the editor's list +
  inspector shape: one tab per panel, each stat one line in the reorder list, and the selected stat's rows in an inspector
  card with tabs under the list. (`ShellPage.Feature` already gives these pages a preview column, so a second column of
  cards is not available.)
- **Judgement bar (Hide Judgements, Restriction):** one row early to late, equal-width segments butted into one bar, each
  segment filled with the game's own colour for it (`RDC.hitMarginColoursBySettings`, a `ColourSchemeHitMargin`; its colours
  are asset data, not IL literals, so read live, falling back to `JudgementTiles.Colour`). The toggle sits on its segment,
  label above it. Order: Too Early, Very Early, Early Perfect, [Perfect | early ±, X, late ±], Late Perfect, Very Late, Too
  Late; the early sign is − when `XPerfectBridge.Native`, else + (as `EarlyCount`). Multipress, Miss, Overload (No Fail),
  Auto, Overload (Fail) are not timings: a second, ordinary tile row under the bar.
- **Purple death colour:** `ColourSchemeHitMargin.colourFail` of the live scheme (fallback `Judgement.SlotColors[0]`,
  (0.78, 0.35, 1)).
- **Competitive mode:** the game's `Persistence.enableCompetitiveMode` (generalPrefs `"enableCompetitiveMode"`, default
  false; `hitMarginPerfectText`/`Tick` read 0 while it is off). New `XPerfectBridge.Shown => ModEnabled || GameHasX &&
  competitive`. Both bars and the Hide Judgements rows use `Shown` instead of `Installed`; the restriction mode dropdown and
  Combo's X toggle keep `Installed` (not asked).
- **Shared fixes:** section-title inset, dropdown-body inset and inline buttons are Facet styles → Quartz helpers in
  `ShellRows` (Facet workaround; the only callers are Quartz's pages). Undo/All words, the tab-rail padding, hub bold and the
  focus ring are PrismLib.UI's.
- **Shot 6 "dropdown text":** rows in a `Controls.Section` body start at the card's row inset while the section's title sits
  18 px further right (after its arrow), so the rows look out of step. The empty row is the section's unlabeled "Toggle All"
  button (Task 6 handles unlabeled buttons).
- **Undo / "전체" (shots 9, 10):** the layout editor builds its labels through `PrismHost.Instance`, whose translate is
  `Words.T` with `Words.Owner` null, so every mod's translator answers. Quartz's table maps "Undo" (`UPDATE_UNDO`) and "All"
  (`MENU_ALL`) into Quartz's language; nobody maps "Redo". Root fix: the editor builds and relabels as owner `PrismLib`.
- **Focus ring (shot 12):** Facet paints the ring on `FocusInEvent` (Facet workaround): a surface-wide pointer-up handler
  blurs a pointer-focused button, so only keyboard focus keeps a ring.
- **Game default font:** the game's UI font is per language, `RDString.fontData.fontTMP` (`RDString.GetFontDataForLanguage`:
  Korean → `koreanFontTMPro`, Japanese, Chinese → their own, else `latinFontTMPro`). Quartz already lists `godoMaum
  (ADOFAI)`, which is always the Korean face; the new item follows the game's language. It goes into every overlay font menu
  (they share `ShellRows.Font`), not just Key Viewer and Panels.
- **KV cursors:** the KV canvas asks Facet's `Cursors.Follow`, which reaches `QuartzHost.OsCursor`; that maps only
  Horizontal, Corner, Text and Default, so Move, ResizeVertical and ResizeCornerNESW fall back to Facet's drawn cursors.
  `NativeCursor` already has the Vertical and NESW shapes.

## Review Focus

1. A TUF pack whose owner, item or level is null/missing still lists (and the rest of the page with it).
2. A search hit for a button moved inline (Task 6) or a row on an unselected tab (Tasks 8-9) still opens and shows it.
3. Text fields keep their focus (and caret) after a pointer click; only buttons/tabs lose it (Task 4).
4. Turning competitive mode on/off while a judgement page is open: the bar follows on the next page rebuild; stored X/±
   bits are kept, not cleared.
5. A language switch relabels the layout editor in PrismLib's table, not Quartz's (Task 2 checks after a flip).

---

### Task 1 (Q): TUF pack lists survive null owners and levels

**Files:** `Quartz/Features/Tuf/TufPackApiClient.cs` (`ParsePacks` L82-117, `ParsePackItems` L130-138);
`Quartz.Tests/Features/Tuf/TufPackParseTests.cs`; `Quartz.Tests/Program.cs`.

- [ ] Test `TufPackParseTests.TestNullOwnerAndLevel`, registered as "TUF pack list survives null owners, items and levels":
  `ParsePacks` of `{"packs":[{"id":"qvfYqAyj","name":"A","packOwner":null,"packItems":[{"referencedLevel":null},null,
  {"referencedLevel":{"id":5,"song":"S"}}]},{"id":"Bb","name":"B","packOwner":{"username":"u"}}],"total":2}` → 2 results,
  `[0].Owner == "Unknown"`, `[0].Preview` = `["S"]`, `[0].FirstLevelId == 5`, `[1].Owner == "u"`; and `ParsePackItems` of
  `{"pack":null}` and of `[]` → empty, no throw.
- [ ] `scripts/test.sh`: FAIL with "Cannot access child value".
- [ ] Fix: read every nested object with `as JObject` (`token as JObject` → skip non-objects; `owner`, `referenced`,
  `root["pack"]`), never `?.Value<>` on a `JToken` that may be a `JValue`.
- [ ] `scripts/test.sh` PASS. Commit `fix: list TUF packs whose owner or levels are null`.

### Task 2 (P): the layout editor speaks PrismLib's words; its tab rail loses the extra padding

**Files:** `PrismLib.UI/Toolkit/Words.cs`, `SettingsPanel.cs` (`As` L333-338), `Surface.cs` (ctor L60-66), `PrismHost.cs`,
`LayoutEditor.cs` (ctor L47-57), `LayoutEditor.Filter.cs` (`BuildFilter`, `ApplyFilter`), `LayoutEditor.Inspector.cs`
L94-95; `tools/LayoutProbe/AutoTest.Filter.cs`.

**Interfaces:** Produces `internal static void Words.As(string owner, Action build)` (moved from `SettingsPanel.As`);
`internal Surface(string name, Layer layer, FontAsset font, Facet.Host host)`.

- [ ] Checks in `AutoTest.Filter.cs` (run at the end): register a translator (LayoutProbe's assembly) answering "Undo",
  "Redo", "All" with "WRONG" only while a static flag is on; with `Words.Language = () => "en"`, open the editor and Reload:
  "layout editor: Undo, Redo and All stay in PrismLib's words" — `layout-undo`/`layout-redo` texts are "Undo"/"Redo" and
  the first filter tab is "All"; flip to "ko", Reload: "실행 취소"/"다시 실행"/PrismLib's Korean for "All" (add `{ "All",
  "전체" }` to the Korean table if missing). And "layout editor: no gap under the filter tabs": `|(bar.layout.yMax -
  tabs.layout.yMax) - (tabs.layout.yMin - bar.layout.yMin)| <= 1` (bottom gap equals top gap).
- [ ] Build the editor as owner PrismLib: the editor's `Surface` on host `Facet.Host.Named(PrismHost.Owner(Words.Self))`
  (relabels), and `Build()`, `ApplyFilter`'s rebuild and `BuildInspector` inside `Words.As(Words.Self, …)` (build-time
  labels go through `PrismHost.Use()`). Drop the now-redundant `Words.Own` in Inspector L94-95.
- [ ] Padding: `_filterTabs.Element.style.marginBottom = 0` in `BuildFilter` (Facet.Tabs sets `TabGap` for a page below;
  here the card's padding already closes it) (Facet workaround).
- [ ] P `xbuild` both + LayoutProbe `build.sh`. Commit `fix: build the layout editor in PrismLib's own words and close the gap under its tabs`.

### Task 3 (P): the hub's wordmark and buttons are bold

**Files:** `PrismLib.UI/Toolkit/HubLook.cs` (`Dress` L88-136, `Logo` L140-164); `tools/LayoutProbe/AutoTest.HubLook.cs`.

- [ ] Check "hub look: the wordmark and every button label are bold, in a real bold face": each hub `TextElement` and the
  `WordmarkName` label have `resolvedStyle.unityFontStyleAndWeight == FontStyle.Bold`, and `Facet.Fonts.BoldFace(<the
  surface's regular face>) != null` (so UI Toolkit uses weight 700, not faux bold).
- [ ] Set `style.unityFontStyleAndWeight = FontStyle.Bold` on the button's text elements in `Dress` and on the wordmark in
  `Logo`, as Facet's headers do. (The old uGUI hub used "Gmarket Sans Medium", not bold; the user asked for bold.)
- [ ] Build. Commit `feat: draw the hub's wordmark and button labels bold`.

### Task 4 (P + Q): a pointer click leaves no focus ring

**Files:** P create `PrismLib.UI/Toolkit/FocusRing.cs`; P `Surface.cs`; Q `Quartz/Prism/PrismBridge.Menu.cs`,
`Quartz/UI/FacetUi/QuartzHost.cs` (`NewSurface` L62-66), Q `stubs/` (regenerate); checks P `tools/LayoutProbe/AutoTest.cs`,
Q `FacetSelfTestChecks.Shell.cs`.

**Interfaces:** Produces `public static void FocusRing.PointerBlurs(VisualElement root)` (P);
`internal static void PrismBridge.PointerBlurs(object root)` (Q, NoInlining + catch, a no-op without PrismLib.UI).

- [ ] `PointerBlurs`: one `PointerUpEvent` callback on `root`, `TrickleDown`; schedule (next tick) a blur of
  `root.focusController.focusedElement` unless it is, or sits inside, a text input (`TextInputBaseField<>` / `TextField`).
  Idempotent per root (mark it in `userData`-free way, e.g. a static `HashSet<VisualElement>` cleared on detach).
- [ ] Call it in P `Surface` ctor (every Prism window) and in Q `NewSurface` via the bridge; add `PointerBlurs` to
  check-bridge's ungated list in `run-quartz`'s command line used in Task 16 (the skill file itself is not edited; note the
  extra name in the report).
- [ ] Checks: P "focus: a clicked button keeps no focus ring; a clicked text field keeps focus" (synthetic down/up on a
  settings window button and on a text field, then `focusedElement`); Q "shell: a clicked page tab holds no focus after
  the click" (Pointer helper on the "Judgement" tab, then `focusController.focusedElement` not it).
- [ ] Build P, refresh Q's lib, build Q (ML + CI stubs, `gen-stubs.sh --check`). Commits: P `fix: let a pointer click leave no
  focus ring`, Q `fix: blur a clicked button or tab in the new menu`.

### Task 5 (Q): card headers and section bodies line up with their rows

**Files:** `Quartz/UI/FacetUi/ShellRows.cs`; callers of `Controls.Header` (RestrictionPage L59, KeyLimiterPage L62,
PlanetColorsPage L38/L78, Calibration L99 — drop its private `Inset`) and of `Controls.Section` (19 calls in AddonForm,
DeveloperPage, TufFilters, PanelsStats, PanelsList, FacetEffectRemover, UiHiderPage, PracticePage, KvInspectorPages,
RestrictionPage); check `FacetSelfTestChecks.Polish.cs`.

**Interfaces:** Produces `internal static Label ShellRows.Header(VisualElement card, string key)` (Facet `Controls.Header`
+ paddingLeft/Right `sz.Pad`); `internal static VisualElement ShellRows.Section(VisualElement parent, string key,
Action<SectionOptions> configure)` (+ the bool overload) whose body has `paddingLeft = 18` (the section arrow's width, Facet
`ArrowSlot`) (Facet workaround).

- [ ] Checks: "polish: a card header starts where its rows' labels start" (Restriction's `JR_SECTIONS` header text x vs the
  `JR_SECTIONS_ON` row label x, within 1 px); "polish: a section's rows start under its title" (Effect Remover's
  `SECTION_PLANET_EVENTS` title label x vs `FXRM_PLANET_ORBIT` label x, within 1 px).
- [ ] Replace every call above. Build. Commit `fix: line up card headers and section rows with their titles`.

### Task 6 (Q): unlabeled buttons share one row

**Files:** `Quartz/UI/FacetUi/ShellRows.cs`; the cards with two or more consecutive unlabeled `Controls.Action`/`Danger`
rows: TufSettingsPage (Level Library: Open/Change/Default folder), ShellSettings.Updates, ShellSettings.Font,
ShellRows.Forms, ProfilesPage, AddonsPage, ImportPage, DeveloperPage, PanelsList, ProgressBar, PracticePage,
KeyLimiterPage, RestrictionPage, KvInspectorPages.Element (PanelsStats is redone in Task 9); check
`FacetSelfTestChecks.TufSettings.cs` + existing checks that click these buttons by row Id.

**Interfaces:** Produces `internal readonly struct ShellRows.Btn(string key, Action click, string tip = null,
Func<bool> visible = null, Func<bool> enabled = null, bool danger = false)` and `internal static Button[]
ShellRows.Buttons(VisualElement card, params Btn[] buttons)`.

- [ ] `Buttons`: each button made by `Controls.Action`/`Danger(card, "", key, …, o => { o.Id = key; o.Tooltip = tip; })`
  (keeps search noting and Id); buttons 2..n move into the first row's `"control"` container, their own rows set
  `display: None` and never hooked visible; `visible`/`enabled` go on each button through `Controls.Hook(b, …)`; the first
  row is visible while any button is.
- [ ] Check "tuf settings: the library's three folder buttons sit on one row" (the three buttons' `worldBound.y` equal,
  one parent). Update checks that found these buttons via their row Id to find the button by name/text.
- [ ] Convert the listed cards. Build. Commit `feat: put a card's unlabeled buttons on one row`.

### Task 7 (Q): TUF Levels filters in four rows

**Files:** `Quartz/UI/FacetUi/TufPages/TufFilters.cs`; check `FacetSelfTestChecks.Tuf.cs`.

- [ ] Layout: row 1 sort chips + direction arrow + Refresh (pushed right, `marginLeft: auto`); row 2 Installed, Grid View,
  Quantum as one `Controls.MaskTiles` line (3 columns, bits over the three view switches, `Undoable = false` kept) +
  Updates button at its right (Task 6 helper or the tile row's end); row 3 Special (folded section); row 4 difficulty range;
  the Quantum range only while Quantum is on. Ids kept (`TUF_REFRESH`, `TUF_INSTALLED`, `TUF_GRID_VIEW`, `TUF_QUANTUM`,
  `TUF_CHECK_UPDATES`, `tuf-sort`, `tuf-direction`); `Controls.Hook` Ids on moved buttons.
- [ ] Check "tuf: the levels filter card is at most 4.5 rows tall with Special shut and Quantum off" (card
  `layout.height <= 4.5 * Theme.Sizes.RowHeight + card padding`).
- [ ] Build. Commit `feat: fit the TUF levels filters in four rows`.

### Task 8 (Q): Combo on tabs

**Files:** `Quartz/UI/FacetUi/OverlayPages/Combo.cs`; check `FacetSelfTestChecks.OverlayPages.Combo.cs`.

- [ ] One card holding `Facet.Tabs.Pages` with six `NavItem`s, titled by the existing keys `SECTION_COMBO`, `HEADING_LABEL`,
  `HEADING_COUNT`, `HEADING_ANIMATION`, `HEADING_COLOR`, `MENU_LAYOUT`, each building today's rows of that card unchanged.
- [ ] Check "combo: one tab's rows show at a time, and a search for a row on another tab opens it" (`COMBO_FONTSIZE` shown,
  `COMBO_COLORMAX` not; search "COMBO_COLORMAX" → its tab selected and row shown).
- [ ] Build. Commit `feat: put the combo page's groups on tabs`.

### Task 9 (Q): stat panels as list + inspector

**Files:** `Quartz/UI/FacetUi/OverlayPages/Panels.cs`, `PanelsList.cs`, `PanelsStats.cs`; Lang en-US/ko-KR; checks
`FacetSelfTestChecks.OverlayPages.Panels.cs`, `FacetSelfTestChecks.PanelsList.cs`.

**Interfaces:** Produces `internal static StatEntry PanelsStats.Selected(PanelConfig panel)` (a
`ConditionalWeakTable<PanelConfig, StatEntry>`; defaults to the first stat; cleared when the stat leaves the panel).

- [ ] Panels card: font, `PANELS_CREATE` + count, then `Facet.Tabs.Pages` with one tab per panel (its name; selection kept
  across rebuilds by name). A panel's tab: its name field and look rows as today, then Add Stat + Clear All Stats on one row
  (Task 6), the picker, then the `Reorder` list where each stat is ONE line (its text, drag to reorder; a click selects it,
  `Paint.Select` on the selected one), then an inspector card titled by the selected stat with `Tabs.Pages`:
  `PANEL_TAB_STAT` (text/image field, Show Stat, Show Label, Swap + X on one row) and `SETTING_SHORT` (today's `Settings`).
  Row Ids (`PANEL_SHOWSTAT#g` …) unchanged; a search hit on a stat's row selects that stat and its tab.
- [ ] New keys: `PANEL_TAB_STAT` "Stat" / "스탯".
- [ ] Check "panels: a stat takes one line in the list" (each Reorder item's height <= 1.5 × RowHeight) and "panels: the
  inspector shows the selected stat" (click the second stat → `PANEL_SHOWSTAT#2` shown, `#1` not). Update existing
  PanelsList/Panels checks to the new shape without dropping any.
- [ ] Build + `validate_i18n.py`. Commit `feat: edit stat panels as a stat list with an inspector`.

### Task 10 (Q): XPerfect only in competitive mode; the judgement bar; Hide Judgements on it

**Files:** `Quartz/Features/Interop/XPerfectBridge.cs`; `Quartz/UI/FacetUi/PageRules.cs`; create
`Quartz/UI/FacetUi/JudgementBar.cs`; `JudgementTiles.cs`; `VisualsPages/HideJudgementsPage.cs`;
`Quartz.Tests/UI/PageRulesTests.cs`, `Program.cs`; check `FacetSelfTestChecks.VisualsPages.cs`.

**Interfaces:** Produces `public static bool XPerfectBridge.Shown` (`ModEnabled || GameHasX && Competitive`, Competitive via
`Refl.Member(typeof(Persistence), "enableCompetitiveMode")`, false when missing); `internal static int[]
PageRules.BarBits(bool x, bool minusEarly)` (early→late: `0,1,2,3,4,5,6` without X; with X `0,1,2,early,X,late,4,5,6`
where early/late are `MinusPerfectBit`/`PlusPerfectBit` per `minusEarly`); `internal static Color JudgementBar.SlotColour(int bit)`
(live game scheme, fallback `JudgementTiles.Colour`); `internal static Color JudgementBar.Death` (`colourFail`, fallback
`Judgement.SlotColors[0]`); `internal static MaskTiles JudgementBar.Build(VisualElement page, string titleKey, Bind<int>
mask, int defaultMask, IReadOnlyList<JudgementTiles.Row> bar, IReadOnlyList<JudgementTiles.Row> extra, Action save,
Func<int, bool> blocked = null, Action<CardOptions> more = null)` — a titled card (All/None as today), the bar as one
`MaskTiles` line (`Columns = bar.Count`, no gaps, segment fill = `SlotColour`, or `Death` where `blocked(bit)`), then the
extra tiles in a normal `Columns = extra.Count` line.

- [ ] Offline test `PageRulesTests.TestBarBits` ("judgement bar orders timings early to late"): both X cases and both signs.
- [ ] `HideJudgementsPage`: `Rows` split into bar rows (via `BarBits(XPerfectBridge.Shown, XPerfectBridge.Native)`) and extra
  rows (Multipress, Miss, Overload No Fail, Auto, Overload Fail); `JudgementTiles.Grid` stays for any other caller.
- [ ] Checks "hide judgements: the bar is one row, early to late" (bar tiles share `worldBound.y`, x increasing in
  `BarBits` order, fill = `SlotColour`) and "hide judgements: no X Perfect while competitive mode is off" (set the
  pref off through `Persistence`, rebuild, no `JPOP_XPERFECT`; restore the pref).
- [ ] Build, `scripts/test.sh`. Commit `feat: draw Hide Judgements as the judgement bar, X Perfect only in competitive mode`.

### Task 11 (Q): the restriction bar marks blocked judgements

**Files:** `GameplayPages/RestrictionPage.cs`; `PageRules.cs`; `Quartz/Features/Restriction/Restriction.cs`
(`ShouldFailFor` L63-97); tests; check `FacetSelfTestChecks.GameplayForms.cs`.

**Interfaces:** Produces `internal static bool PageRules.Blocked(int mode, int allowedMask, int bit)` — mode 1: all but 3 and
the X bit; mode 2: all but X (and 3 when no X split); mode 3: `allowedMask != 0 && (allowedMask & 1 << bit) == 0`; mode
4: bit 0 only; mode 0: none. `ShouldFailFor` modes 1/3/4 call it (behaviour unchanged).

- [ ] Offline test `PageRulesTests.TestRestrictionBlocked` per mode, incl. mask 0 = nothing blocked.
- [ ] Restriction page: the mode card shows the bar (`JudgementBar.Build`, read-only outside custom mode, hidden in mode 0)
  with `blocked = b => PageRules.Blocked(C.JRestrictMode, C.JRestrictAllowedMask, b)`; X split only when mode 2 and
  `XPerfectBridge.Shown`; in custom mode the bar's toggles edit `JRestrictAllowedMask` (Multipress/Miss/Overloads as extra).
  The segment colour updates on every refresh pass (blocked ↔ allowed).
- [ ] Check "restriction: blocked judgements turn the death colour" (mode 4: Too Early segment fill == `JudgementBar.Death`
  within 0.01, Very Early == its `SlotColour`; switch mode 1 → Very Early turns Death).
- [ ] Build, test. Commit `feat: draw the judgement restriction as the bar with blocked judgements in the death colour`.

### Task 12 (Q): fonts — the KV preview uses the KV font; a game-default font item

**Files:** `Quartz/Resource/FontManager.Overlay.cs`, `FontManager.cs` (`GetAvailableFonts` L120-129, `Resolve` ~L420);
`Quartz/Overlay/OverlayFontPicker.cs` (`Display`); `KeyViewerEditor/KvElementView.cs` (`Text` L71-80); `KvEditorPage.cs`;
Lang; check `FacetSelfTestChecks.KvEditor.cs`, `FacetSelfTestChecks.OverlayPages.Panels.cs`.

**Interfaces:** Produces `public const string FontManager.GameDefault = "quartz-overlay-font-game"` (a stored overlay value;
`Resolve` returns a copy of `RDString.fontData.fontTMP`, made like `GameFont()` and remade when the game's language changes).

- [ ] Item: `OverlayFontPicker.Values()` = FollowGlobal, GameDefault, then the fonts; `Display(GameDefault)` =
  `FONT_GAME_DEFAULT` "Game default ({0})" / "게임 기본 ({0})" with the game face's name. Older stored values unchanged (a
  name or none); save/load round-trips the sentinel through `OverlayFonts`.
- [ ] KV preview: `KvElementView.Text` sets `style.unityFontDefinition = FontDefinition.FromSDFFont(ShellSettings.Face(
  FontManager.For(KeyViewerOverlay.FontKey)))` (null face → leave the default); `KvEditorPage` subscribes
  `FontManager.OnFontChanged` while built and calls `Editor.Refresh()` (unsubscribe in `Shutdown`).
- [ ] Checks "kv editor: the preview draws in the key viewer's font, live" (set KV font to another available font → a
  `kv-label`'s font asset is that face; set back) and "panels: the font menu offers the game's default font and it
  sticks" (set GameDefault for Panels, re-read `FontManager.OverlayFontName` and the dropdown value; restore).
- [ ] Build, i18n check. Commit `feat: preview the key viewer in its font and offer the game's default font`.

### Task 13 (Q): real cursors in the Key Viewer editor

**Files:** `Quartz/UI/FacetUi/QuartzHost.cs` (`OsCursor`); `Quartz/UI/Utility/NativeCursor.cs`; check
`FacetSelfTestChecks.KvCanvas.cs`.

**Interfaces:** Produces `public static void NativeCursor.Move()` (Windows `IDC_SIZEALL` 32646, macOS `openHandCursor`).

- [ ] `OsCursor`: `ResizeVertical` → `Apply(Vertical)`, `ResizeCornerNESW` → `Apply(DiagNESW)`, `Move` → `NativeCursor.Move()`.
- [ ] Check "kv canvas: hovering a key's top handle and a key show the OS's cursors" (macOS: `NativeCursor.MacShowing(
  "resizeUpDownCursor")`, then `"openHandCursor"`; skipped with an info line elsewhere).
- [ ] Build. Commit `fix: use the OS cursors for moving and resizing in the key viewer editor`.

### Task 14 (P + Q): KV preview panning — natural left/right, and an invert option

The wheel pan is Facet's (`Canvas.View.cs` `Wheel`: `_pan - (x, y) * 20`, x from `WheelEvent.delta.x / 3` or the polled
`Input.mouseScrollDelta.x`); read `Facet-0.2/.claude/skills/facet-wheel-scroll/SKILL.md` for the sign conventions before
coding (read only). (Facet workaround: the canvas is not edited.)

**Files:** P `PrismLib.UI/Toolkit/KeyLayoutEditor.Canvas.cs`, `KeyLayoutEditor.cs`; Q
`Quartz/Features/KeyViewer/KeyViewerSettings.cs`, `UI/FacetUi/OverlayPages/KeyViewer.cs` (`Cards`, the `kv` card),
`KeyViewerEditor/KvEditorPage.cs` (`Edit`), Lang, `stubs/` if they cover KeyLayoutEditor; checks LayoutProbe or Q
`FacetSelfTestChecks.KvCanvas.cs`.

**Interfaces:** Produces `public Func<bool> KeyLayoutEditor<T>.InvertPan { get; set; }` (null = off);
`public bool KeyViewerSettings.InvertPreviewPan` (default false; older files without it load as false).

- [ ] P: a `WheelEvent` handler on `Canvas.Stage.parent`, `TrickleDown`, for events without Ctrl/Cmd (zoom stays Facet's):
  `StopImmediatePropagation()` so the canvas's own handler does not also pan, then `Canvas.Pan += new Vector2(dx, -dy) * 20`
  with `dx = delta.x / 3` (sign flipped against Facet's, so a rightward swipe moves the view as the OS's natural direction
  does), `dy = delta.y / 3` keeping today's vertical direction, Shift turning a y-only wheel sideways as Facet does, and
  both axes negated when `InvertPan?.Invoke() == true`. The polled path (`ICanvasView.Polled`) cannot be reached without a
  Facet edit: log once which path a real swipe takes in Task 16 and report it if the polled path is the one Macs use.
- [ ] Q: setting row `KEYVIEWER_INVERT_PAN` "Invert scroll panning" / "스크롤 이동 반전" (tooltip `DESC_KEYVIEWER_INVERT_PAN`
  "Pans the preview the other way when you scroll." / "스크롤할 때 미리보기를 반대 방향으로 움직여요.") in the `kv` card,
  saved with the KV settings; `KvEditorPage` sets `Editor.InvertPan = () => KeyViewerOverlay.Conf.InvertPreviewPan`.
- [ ] Checks "kv canvas: a rightward wheel pans the view the natural way, vertical unchanged" (a synthetic `WheelEvent`
  with delta (3, 0) moves `Canvas.Pan.x` by +20, (0, 3) by -20 in y as before) and "kv canvas: Invert scroll panning flips
  both axes" (setting on: -20 / +20; restore).
- [ ] Build P, refresh Q's lib, build Q, i18n check. Commits: P `fix: pan the key layout preview the natural way sideways,
  with an invert switch`, Q `feat: add Invert scroll panning for the key viewer preview`.

### Task 15: install for the user's hand test (no launch)

- [ ] P `REPOS="../Quartz/Quartz-facet ../Sapphire-suite ../CamDisplay-suite" ./dev.sh` (installs PrismLib/PrismLib.UI into
  the game's mod folders); back up `UserData/Quartz/Runtime`, then Q `dotnet build Quartz/Quartz.csproj -c Debug
  -p:LoaderTarget=ML -p:AutoInstall=true`. Confirm with `adofai-rig` md5 of every copy. No self-test marker armed, no
  launch. Report to the user what to look at (one line per item) and wait for their feedback; fold it in before Task 16.

### Task 16: final runs

- [ ] RED baseline once: the base builds' (da38ddf / 6fa2aec) facet-selftest, facet-pages-selftest and LayoutProbe autotest
  with this plan's checks cherry-picked onto a scratch branch, to show each new check failing before its fix (or note the
  ones that cannot fail there, e.g. a check on a helper the base lacks).
- [ ] GREEN: Q `scripts/test.sh`, `check_conventions.py`, `validate_i18n.py`, CI stub builds (ML, UMM, KeyViewer),
  `gen-stubs.sh --check`; P xbuild + offline test; check-bridge on Quartz.dll (normal and `NO_UI=1`, ungated list +
  `PointerBlurs`), Sapphire and CamDisplay (normal); in game (one marker per launch): LayoutProbe autotest, Quartz
  facet-selftest, facet-pages-selftest, prism-selftest. PASS lists vs plan 18's final: no lost names, every new check PASS.
- [ ] Screenshots of shots 1-7 and 9-12's screens after the fix, into
  `.superpowers/sdd/2026-11-16-19-ui-feedback/after/`. Report per repo; what Topaz would need (none of its files changed).
