# Plan 15 inventory: every row of Topaz's uGUI panel, and where it goes

Worktree `/Users/preluminance/Coding/PrismMods/Topaz-suite`, branch `suite-ui`. Paths are relative to `Topaz/` (the project folder). Read only; nothing changed.

This appendix serves both parts of plan 15:
- `../2026-11-13-15-topaz-suite-menu.md` (part A: build, key viewer runtime, migration);
- `../2026-11-13-15b-topaz-suite-menu.md` (part B: the suite menu).

Part B's parity tasks (Tasks 3–6) and its self-test check every row below.

How the tables were made. The section tables list every `UIBuilder.<factory>(` call in `UI/Pages/*.cs` at the head above, found by a script and then mapped by hand:
- **label** is the first string literal of the call. That is the English `Loc` key, because `UIBuilder` translates internally.
- **writes** is the first `s.<Field> =` in the call's callback, where there is one.
- Rows inside helpers (`builder` = a helper's name) are built once per stat, element, field or font. The "Loops" section lists what each helper is called for.
- Ranges, steps and formats are not copied here. Part B reads each from the call at the line given, so the source stays the single truth.

---

## 0. Cross-cutting facts

### 0.1 Tabs today and pages tomorrow

| uGUI tab (`MainClass.cs:361-399`) | builders | new category | new page keys (tabs) |
|---|---|---|---|
| Overlay | `PageOverlay.Build`, then `PageUI.BuildLocations` | Overlay (header switch `ShowOverlay`) | `overlay.stats`, `overlay.timing`, `overlay.level`, `overlay.display`, `overlay.positions` |
| Key Viewer | `PageKeyViewer.Build` (reduced by part A Task 10) | Key Viewer (header switch `ShowKeyViewer`) | `keyviewer` (two columns: cards on the left, the editor on the right) |
| Input | `PageInput.Build` | Input | `input` |
| Game UI | `PageHideUi.Build`, then `PageGameUi.Build` | Game UI | `gameui.hide`, `gameui.layout` |
| Appearance | `PageUI.Build` (language, scale, font, accent, profiles; font packs as a nav row) | Appearance | `appearance` (font packs as a `SubPage`) |
| Misc | `PageTweaks.Build`, then `PageMisc.Build` | Misc | `misc.tweaks`, `misc.misc` |
| pinned "Mod enabled" (`:398`, `AddMasterSwitch` → `MainClass.SetMasterEnabled`) | — | the shell's `Master` / `MasterLabel` | — |
| — | — | Settings (shell conventions) | `settings` |

- **Live apply.**
  - Every uGUI row ends in `UICore.OnSettingsChanged`. That is set in `MainClass.BuildUI` to apply the overlay, the key viewer, the key limiter and the game UI layout, and the settings are then saved by the panel.
  - The new rows call the same delegate through `TopazSuite.Apply()`. `UI/Prism/PrismMenu.cs:56-60` already does exactly this, which is why it can be folded with no behaviour change.
  - A row whose uGUI callback does more (it rebuilds a body, sets a `GameObject` active, or calls `Tweaks.*`, `Countdown.OnSettingChanged`, `GameUiLayout.*`) does the same extra call in the new row. Read it at the line given.
- **Show/hide inside a page.** Bodies that show only while a switch is on (`bpmHost.SetActive(v)` and the like) become `ToggleGroup`/`ToggleSubPage` or `VisibleWhen`.
- **Navigation cards.** `NavCard`/`NavRow` items open a sub-page in the uGUI panel. They become Facet `ToggleSubPage` (with a switch) or `SubPage` (without).
- **Helpers.** `SectionHeaderWithHelp` becomes a `Controls.Section` (or a card title) with `Help` set to the same English text. Its help string is a `Loc` key too, so keep it byte-identical.
- **Ids.** A new row's `Id` is `tz.<Field>` when the row writes one field, else `tz.<page key>.<label in lowercase, non-alphanumerics as '-'>`. The self-test finds rows by these ids.

### 0.2 Things the uGUI panel does that are not rows

- The weight rows of the Key Viewer page used to need `PageOverlay` built first (`MainClass.cs:369-372`). Part A Task 10 removes that dependency. Part B's pages are built lazily, one at a time, and must not reintroduce it.
- `PageMisc.cs:28-29` "New menu (preview)" opened `PrismBridge.ToggleMenu` (the `PrismMenu` window). In part B the classic panel's button becomes "Open the new menu", shown while the door is usable.
- Key capture (`PageInput.cs:247-254`, `KeyListener`) accepts mouse buttons. Its rows move as they are; the new menu's key rows use the shim's capture with `mouse: true`.
- The panel's own toggle hint text was "Ctrl + T" (`UI/UICore.cs:103`, `:563`; `Util/PrismBridge.cs:402`). Part A fixes it to "Alt + T".
- `UI/LocationEditor.cs` ("Edit positions on screen") and `UI/GameUiEditor.cs` ("Edit UI on screen", "Edit results on screen") are full-screen uGUI editors. The new rows open them as the uGUI buttons do.

---

## Loops: rows built per item

| helper (file:line) | built for | becomes |
|---|---|---|
| `PageOverlay.LabelInput` (`:377`) | each stat's custom label (`StatLabels`-style entries) | a `Text` row in that stat's subpage |
| `PageOverlay.StatColorRows` / `BindStatColor` (`:397`, `:409`) | each stat's label and value colour (`StatColor` entries) | two `Colour` rows (alpha as the uGUI picker has it) in that stat's subpage |
| `PageOverlay.ColorSection` → `UIBuilder.GradientBody` (`:421-422`) | the gradient-coloured stats (progress, accuracy, X-accuracy, BPM, tile BPM, KPS, combo) | `Facet.GradientEditor` with the same list of stops; changes call `TopazSuite.Apply()` |
| `PageOverlay.WeightDropdown` (`:572`) | each font picker's weight (overlay master font, combo, key viewer label and count) | a `Dropdown` beside its font picker |
| `PageUI.BuildFontSelector` (`:144-252`) | every font choice (overlay, combo, appearance, key viewer) | a `Dropdown` with `ItemFont` previews and a weight `Dropdown`; "(none loaded)" keeps its empty state |
| `PageGameUi.ResultsFieldCard` / `BuildResultsFieldBody` / `ResultsFieldColor` (`:193-251`) | each results-screen field (`ResultsField` entries) | a `SubPage` per field with the eight rows listed under `PageGameUi.cs` |
| `PageGameUi.ElementCard` / `BuildLayoutBody` (`:265`, `:351-373`) | each game HUD element with a layout override (`GameUiOverride` entries) | a `SubPage` per element with position, scale, rotation, align and reset |
| `PageGameUi.RebuildTitleWeightRow` (`:468`) and `WeightDropdown` (`:336`) | the game text title weight and per-element weights (`GameUiTextWeight`) | `Dropdown` rows |
| `PageUI.BuildProfiles` (`:290-324`) | the saved profile list (`Profiles.ListSaved`) plus "Default" and "Azure" | a list of profile rows with Load / Delete actions, then the name field and the three buttons |
| `PageFontPacks.Build` (`:24-51`) | the font pack list from the feed | a list of packs with Install / Installed, then the four buttons; the page's revision follows `FontPacks.Available.Count`, as `PrismMenu.cs:38-40` does |

## The row editor (`UI/Pages/PageKeyViewer.Rows.cs`, 839 lines; deleted by part A Task 10)

Rows, cells, cell width multipliers, per-key label size, per-row rain colour and width, the rebind capture (including "rebind in order"), and the ghost-key slot list. None of it is ported as rows. Each capability lands in the editor (spec G1) over the converted model:

| row-editor capability | where it lands |
|---|---|
| add / remove / reorder rows and cells | canvas: Insert › Key (arms capture), Duplicate, Delete, Arrange |
| cell width multiplier, row height | element size on the canvas and in the inspector's Element tab |
| per-key label override and size | inspector Element tab (label text) and Style tab (font size) |
| per-row rain colour / custom flag / width / show rain | inspector Rain tab per element; the colour was baked by part A's converter, and "Rain follows accent" lives on the page |
| rebind one key / rebind keys in order (mouse buttons too) | context menu "Rebind Key", Edit › "Rebind Keys in Order" (plan 13); Topaz's capture accepts mouse buttons |
| ghost-key slots | inspector Element tab (the ghost key of a key element) |

## The Prism preview menu (`UI/Prism/PrismMenu.cs`, 436 lines; folded and deleted in part B Task 10)

Every row it builds duplicates a uGUI row above, sometimes under another label. The uGUI label wins (it is the one players know, and the one `Loc` has). Folding means checking each section against the tables, then deleting the file and `PrismBridge.ToggleMenu`'s `SettingsPanel("Topaz", …)`.

| PrismMenu section (method:line) | same rows as | label differences to drop |
|---|---|---|
| Overlay › Readouts (`OverlayReadouts:103`, `Stat:135`, `StatColour:147`) | `PageOverlay.cs` Stats + Level Info + stat subpages | "Full attempts only" (uGUI "Show full attempts") |
| Overlay › Judgement (`OverlayJudgement:162`) | `PageOverlay.cs:273` Judgements; key viewer hand and foot switches | "Hand viewer" / "Foot viewer" (uGUI "Enabled" under Hand / Foot) |
| Overlay › Timing (`OverlayTiming:170`) | `PageOverlay.cs:134`, `:261-331` | — |
| Overlay › Style (`OverlayStyle:179`) | `PageOverlay.cs:27-58` | "Shadow colour", "Apply the master font to all overlays" |
| Interface › Hide UI (`HideUi:64`) | `PageHideUi.cs` | "No-fail badge", "Level name", "Controls tip", "Beta build label", "Perfect", "Pure perfect", "Early / late perfect", "Early / late", "Miss", "Death" |
| Interface › Appearance (`Appearance:204`) | `PageUI.cs:18-101` | "Use a custom colour", "Accent colour", "Apply accent as theme colour" |
| Interface › Fonts (`FontPacksPage:241`) | `PageFontPacks.cs` | — |
| Interface › Profiles (`ProfilesPage:282`) | `PageUI.cs:290-324` | — |
| Interface › Game UI (`GameUi:330`) | `PageGameUi.cs:50-111` | — |
| Interface › Positions (`Positions:359`) | `PageUI.cs:42-45` | — |
| Gameplay › Input (`Input:371`) | `PageInput.cs` | — |
| Gameplay › Tweaks (`Tweaks:391`) | `PageTweaks.cs` | — |
| System › Diagnostics (`Diagnostics:405`) | `PageMisc.cs` Debug + View log | — |

A PrismMenu label that differs from the uGUI one may already have a Korean entry in `Loc`. Such an entry is removed only if nothing else uses it: `grep -rn '"<label>"' Topaz --include=*.cs` after the fold.

---

## Section tables (generated, 297 rows)

Line numbers are at Topaz `suite-ui` commit `ec37000`, before part A. Part A moves some lines: Task 6 moves the row model out of `Settings.cs`, and Task 10 rewrites `PageKeyViewer.cs`. Part B re-finds a row by its label when its line moved.
- The `PageKeyViewer.cs` table records the page **before** part A. Its first nine rows survive on the reduced page (part A Task 10, which lists that page's rows) and move to the new Key Viewer page's left column. The preset editor rows (`BuildEditorContent`) are replaced by the editor, as the "new place" column says.
- The rows with `kind = Collapsible` are switches (`UIBuilder.Collapsible`, `UIBuilder.cs:336`). A switch can have an optional body, which its arrow expands independently of the switch. A switch without a body becomes a `Toggle`; one with a body becomes a `ToggleSubPage`, with the body's rows on the sub-page.

### `UI/Pages/PageOverlay.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 23 | Build | SectionHeader | Overlay |  | overlay (category header switch) |
| 2 | 24 | Build | Collapsible | Enable | `ShowOverlay` | overlay (category header switch) |
| 3 | 27 | Build | Collapsible | Text shadow | `OverlayShadowEnabled` | overlay.display › Overlay |
| 4 | 34 | Build | ColorPicker | Color | `FontName` | overlay.display › Overlay |
| 5 | 50 | Build | Collapsible | Apply master font to all overlays | `OverlayMasterFontEnabled` | overlay.display › Overlay |
| 6 | 60 | Build | SectionHeaderWithHelp | Stats |  | overlay.stats › Stats |
| 7 | 63 | Build | TextInput | Separator text | `StatSeparator` | overlay.stats › Stats |
| 8 | 77 | Build | CardGrid | Progress |  | overlay.stats › one ToggleSubPage per stat |
| 9 | 79 | Build | NavCard | Progress | `ShowProgress` | overlay.stats › one ToggleSubPage per stat |
| 10 | 84 | Build | Segmented | Position | `ProgressPosition` | overlay.stats › one ToggleSubPage per stat |
| 11 | 90 | Build | NavCard | Accuracy | `ShowAcc` | overlay.stats › one ToggleSubPage per stat |
| 12 | 95 | Build | Segmented | Position | `AccPosition` | overlay.stats › one ToggleSubPage per stat |
| 13 | 101 | Build | NavCard | X-Accuracy | `ShowXAcc` | overlay.stats › one ToggleSubPage per stat |
| 14 | 106 | Build | Segmented | Position | `XAccPosition` | overlay.stats › one ToggleSubPage per stat |
| 15 | 111 | Build | Collapsible | Use colors from Accuracy | `XAccUseAccGradient` | overlay.stats › one ToggleSubPage per stat |
| 16 | 124 | Build | NavCard | X-Score | `ShowXScore` | overlay.stats › one ToggleSubPage per stat |
| 17 | 129 | Build | Segmented | Position | `XScorePosition` | overlay.stats › one ToggleSubPage per stat |
| 18 | 134 | Build | NavCard | Timing Error | `ShowHitError` | overlay.stats › one ToggleSubPage per stat |
| 19 | 139 | Build | Segmented | Position | `HitErrorPosition` | overlay.stats › one ToggleSubPage per stat |
| 20 | 145 | Build | NavCard | BPM | `ShowBpm` | overlay.stats › one ToggleSubPage per stat |
| 21 | 150 | Build | Segmented | Position | `BpmPosition` | overlay.stats › one ToggleSubPage per stat |
| 22 | 156 | Build | NavCard | Tile BPM | `ShowTileBpm` | overlay.stats › one ToggleSubPage per stat |
| 23 | 161 | Build | Segmented | Position | `TileBpmPosition` | overlay.stats › one ToggleSubPage per stat |
| 24 | 165 | Build | Collapsible | Use colors from BPM | `TileBpmUseBpmGradient` | overlay.stats › one ToggleSubPage per stat |
| 25 | 178 | Build | NavCard | KPS | `ShowKps` | overlay.stats › one ToggleSubPage per stat |
| 26 | 183 | Build | Segmented | Position | `KpsPosition` | overlay.stats › one ToggleSubPage per stat |
| 27 | 187 | Build | Collapsible | Use colors from Tile BPM | `KpsUseTileBpmGradient` | overlay.stats › one ToggleSubPage per stat |
| 28 | 200 | Build | NavCard | Song Duration | `ShowSongDuration` | overlay.stats › one ToggleSubPage per stat |
| 29 | 205 | Build | Segmented | Position | `SongDurationPosition` | overlay.stats › one ToggleSubPage per stat |
| 30 | 210 | Build | NavCard | Level Duration | `ShowLevelDuration` | overlay.stats › one ToggleSubPage per stat |
| 31 | 215 | Build | Segmented | Position | `LevelDurationPosition` | overlay.stats › one ToggleSubPage per stat |
| 32 | 220 | Build | NavCard | Progress Bar | `ShowProgressBar` | overlay.stats › one ToggleSubPage per stat |
| 33 | 224 | Build | Slider | Height | `ProgressBarHeight` | overlay.stats › one ToggleSubPage per stat |
| 34 | 235 | Build | NavCard | Best % | `ShowBestProgress` | overlay.stats › one ToggleSubPage per stat |
| 35 | 244 | Build | Collapsible | Show in attempts block | `BestInAttempts` | overlay.stats › one ToggleSubPage per stat |
| 36 | 252 | Build | Segmented | Position | `BestPosition` | overlay.stats › one ToggleSubPage per stat |
| 37 | 259 | Build | SectionHeaderWithHelp | Timing |  | overlay.timing |
| 38 | 261 | Build | CardGrid | Timing Scale |  | overlay.timing |
| 39 | 263 | Build | NavCard | Timing Scale | `ShowTimingScale` | overlay.timing |
| 40 | 267 | Build | Slider | Y offset | `TimingScaleY` | overlay.timing |
| 41 | 269 | Build | Slider | Size | `TimingScaleSize` | overlay.timing |
| 42 | 273 | Build | NavCard | Judgements | `ShowJudgements` | overlay.timing |
| 43 | 277 | Build | Slider | Y offset | `JudgementsY` | overlay.timing |
| 44 | 279 | Build | Slider | Size | `JudgementsSize` | overlay.timing |
| 45 | 281 | Build | Slider | Gap | `JudgementsGap` | overlay.timing |
| 46 | 285 | Build | NavCard | Timing Graph | `ShowTimingGraph` | overlay.timing |
| 47 | 289 | Build | Slider | X | `TimingGraphX` | overlay.timing |
| 48 | 291 | Build | Slider | Y | `TimingGraphY` | overlay.timing |
| 49 | 293 | Build | Slider | Width | `TimingGraphWidth` | overlay.timing |
| 50 | 295 | Build | Slider | Height | `TimingGraphHeight` | overlay.timing |
| 51 | 298 | Build | Slider | Range (ms, 0 = auto) | `TimingGraphRangeMs` | overlay.timing |
| 52 | 300 | Build | Slider | Rotation | `TimingGraphRotation` | overlay.timing |
| 53 | 302 | Build | IntSlider | Buckets | `TimingGraphBuckets` | overlay.timing |
| 54 | 304 | Build | Collapsible | Background | `TimingGraphBackground` | overlay.timing |
| 55 | 308 | Build | SectionHeaderWithHelp | Results screen |  | overlay.timing |
| 56 | 314 | Build | Collapsible | Separate results position | `TimingGraphResultsPos` | overlay.timing |
| 57 | 323 | Build | Slider | Results X | `TimingGraphResultsX` | overlay.timing |
| 58 | 325 | Build | Slider | Results Y | `TimingGraphResultsY` | overlay.timing |
| 59 | 327 | Build | Slider | Results scale | `TimingGraphResultsScale` | overlay.timing |
| 60 | 329 | Build | Slider | Results rotation | `TimingGraphResultsRotation` | overlay.timing |
| 61 | 331 | Build | Slider | Move time | `TimingGraphMoveTime` | overlay.timing |
| 62 | 336 | Build | NavCard | Combo Display | `ShowComboDisplay` | overlay.timing |
| 63 | 342 | Build | SectionHeader | Level Info |  | overlay.level › Attempts |
| 64 | 346 | Build | NavRow | Attempts |  | overlay.level › Attempts |
| 65 | 349 | Build | Collapsible | Show attempts | `ShowAttempts` | overlay.level › Attempts |
| 66 | 351 | Build | Collapsible | Show full attempts | `ShowFullAttempts` | overlay.level › Attempts |
| 67 | 353 | Build | Slider | X | `AttemptsX` | overlay.level › Attempts |
| 68 | 355 | Build | Slider | Y | `AttemptsY` | overlay.level › Attempts |
| 69 | 357 | Build | Segmented | Align | `AttemptsAlign` | overlay.level › Attempts |
| 70 | 359 | Build | DangerButton | Reset current level |  | overlay.level › Attempts |
| 71 | 360 | Build | DangerButton | Reset all levels |  | overlay.level › Attempts |
| 72 | 364 | Build | SectionHeader | Display |  | overlay.display › Display |
| 73 | 365 | Build | Slider | Overlay scale | `Scale` | overlay.display › Display |
| 74 | 367 | Build | Slider | Row spacing | `StatRowSpacing` | overlay.display › Display |
| 75 | 369 | Build | IntSlider | Decimal places | `Precision` | overlay.display › Display |
| 76 | 377 | LabelInput | TextInput | Label |  | inside each stat subpage (helper) |
| 77 | 397 | StatColorRows | SectionHeader | Color |  | inside each stat subpage (helper) |
| 78 | 409 | BindStatColor | ColorPicker | (dynamic) |  | inside each stat subpage (helper) |
| 79 | 421 | ColorSection | SectionHeader | Color |  | inside each stat subpage (helper) |
| 80 | 422 | ColorSection | GradientBody | (dynamic) |  | inside each stat subpage (helper) |
| 81 | 430 | BuildComboBody | SectionHeader | Main |  | overlay.timing › Combo Display subpage |
| 82 | 439 | BuildComboBody | Collapsible | Count autoplay tiles | `ComboCountAuto` | overlay.timing › Combo Display subpage |
| 83 | 444 | BuildComboBody | Collapsible | Only XPerfect counts | `ComboXPerfectOnly` | overlay.timing › Combo Display subpage |
| 84 | 446 | BuildComboBody | Slider | Gradient max | `ComboGradientMax` | overlay.timing › Combo Display subpage |
| 85 | 448 | BuildComboBody | Slider | Y offset | `ComboDisplayY` | overlay.timing › Combo Display subpage |
| 86 | 450 | BuildComboBody | Slider | Size | `ComboDisplaySize` | overlay.timing › Combo Display subpage |
| 87 | 454 | BuildComboBody | SectionHeader | Label |  | overlay.timing › Combo Display subpage |
| 88 | 455 | BuildComboBody | TextInput | Text | `ComboDisplayText` | overlay.timing › Combo Display subpage |
| 89 | 457 | BuildComboBody | Slider | Y offset | `ComboLabelY` | overlay.timing › Combo Display subpage |
| 90 | 459 | BuildComboBody | Slider | Size | `ComboLabelSize` | overlay.timing › Combo Display subpage |
| 91 | 463 | BuildComboBody | Slider | Shadow X | `ComboLabelShadowOffsetX` | overlay.timing › Combo Display subpage |
| 92 | 465 | BuildComboBody | Slider | Shadow Y | `ComboLabelShadowOffsetY` | overlay.timing › Combo Display subpage |
| 93 | 470 | BuildComboBody | ColorPicker | Shadow color |  | overlay.timing › Combo Display subpage |
| 94 | 475 | BuildComboBody | SectionHeader | Count |  | overlay.timing › Combo Display subpage |
| 95 | 476 | BuildComboBody | Slider | Size | `ComboCountSize` | overlay.timing › Combo Display subpage |
| 96 | 480 | BuildComboBody | Slider | Shadow X | `ComboShadowOffsetX` | overlay.timing › Combo Display subpage |
| 97 | 482 | BuildComboBody | Slider | Shadow Y | `ComboShadowOffsetY` | overlay.timing › Combo Display subpage |
| 98 | 487 | BuildComboBody | ColorPicker | Shadow color |  | overlay.timing › Combo Display subpage |
| 99 | 492 | BuildComboBody | SectionHeader | Pulse animation |  | overlay.timing › Combo Display subpage |
| 100 | 493 | BuildComboBody | Slider | Y offset | `ComboPulseOffsetY` | overlay.timing › Combo Display subpage |
| 101 | 495 | BuildComboBody | Slider | Scale | `ComboPulseScale` | overlay.timing › Combo Display subpage |
| 102 | 497 | BuildComboBody | Slider | Duration | `ComboPulseDuration` | overlay.timing › Combo Display subpage |
| 103 | 572 | WeightDropdown | Dropdown | (dynamic) |  | helper: weight row beside each font picker |

### `UI/Pages/PageUI.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 18 | Build | SectionHeader | Language |  | appearance › Language / Scale |
| 2 | 20 | Build | Dropdown | Language | `PanelLanguage` | appearance › Language / Scale |
| 3 | 26 | Build | SectionHeader | Scale |  | appearance › Language / Scale |
| 4 | 27 | Build | Slider | UI scale |  | appearance › Language / Scale |
| 5 | 42 | BuildLocations | SectionHeaderWithHelp | Positions |  | overlay.positions |
| 6 | 44 | BuildLocations | Button | Edit positions on screen |  | overlay.positions |
| 7 | 45 | BuildLocations | DangerButton | Reset all positions | `StatusLeftX` | overlay.positions |
| 8 | 67 | BuildFontAndAccent | SectionHeader | Font |  | appearance › Font / Accent |
| 9 | 72 | BuildFontAndAccent | NavRow | Font packs |  | appearance › Font / Accent |
| 10 | 76 | BuildFontAndAccent | Collapsible | Include system fonts | `IncludeSystemFonts` | appearance › Font / Accent |
| 11 | 85 | BuildFontAndAccent | SectionHeader | Accent |  | appearance › Font / Accent |
| 12 | 89 | BuildFontAndAccent | AccentSwatches | Accent color |  | appearance › Font / Accent |
| 13 | 90 | BuildFontAndAccent | ColorPicker | Custom color |  | appearance › Font / Accent |
| 14 | 92 | BuildFontAndAccent | Collapsible | Use custom color | `UiAccentCustom` | appearance › Font / Accent |
| 15 | 101 | BuildFontAndAccent | Collapsible | Apply accent as theme color | `AccentAsTheme` | appearance › Font / Accent |
| 16 | 144 | BuildFontSelector | Dropdown | (none loaded) |  | helper: font picker (Dropdown with ItemFont) |
| 17 | 244 | BuildFontSelector | Dropdown |   Weight |  | helper: font picker (Dropdown with ItemFont) |
| 18 | 252 | BuildFontSelector | Dropdown | (dynamic) |  | helper: font picker (Dropdown with ItemFont) |
| 19 | 290 | BuildProfiles | SectionHeaderWithHelp | Profiles |  | appearance › Profiles |
| 20 | 315 | BuildProfiles | TextInput | New profile name |  | appearance › Profiles |
| 21 | 316 | BuildProfiles | Button | Save current settings as profile |  | appearance › Profiles |
| 22 | 323 | BuildProfiles | Button | Rescan profiles folder |  | appearance › Profiles |
| 23 | 324 | BuildProfiles | Button | Open profiles folder |  | appearance › Profiles |

### `UI/Pages/PageInput.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 17 | Build | SectionHeader | Menu |  | input |
| 2 | 18 | Build | Collapsible | Block game inputs while menu is open | `BlockInputsWhileMenuOpen` | input |
| 3 | 24 | Build | SectionHeader | Key Limiter |  | input |
| 4 | 25 | Build | Collapsible | Enable | `KeyLimiterEnabled` | input |
| 5 | 29 | Build | Collapsible | Use Key Viewer keys (active preset) | `KeyLimiterUseKvKeys` | input |
| 6 | 51 | Build | SectionHeader | Chatter Blocker |  | input |
| 7 | 52 | Build | Collapsible | Enable | `ChatterBlockerEnabled` | input |
| 8 | 54 | Build | IntSlider | Threshold (ms) | `ChatterThresholdMs` | input |

### `UI/Pages/PageHideUi.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 15 | Build | SectionHeader | Hide UI |  | gameui.hide |
| 2 | 16 | Build | Collapsible | Enable | `HideUiEnabled` | gameui.hide |
| 3 | 24 | Build | Collapsible | Hide all UI | `HideAllUI` | gameui.hide |
| 4 | 36 | Build | SectionHeaderWithHelp | Individual |  | gameui.hide |
| 5 | 39 | Build | CardGrid | Hit error meter |  | gameui.hide |
| 6 | 40 | Build | ToggleCard | Hit error meter | `HideHitmeter` | gameui.hide |
| 7 | 42 | Build | ToggleCard | Autoplay text | `HideAutoplayText` | gameui.hide |
| 8 | 44 | Build | ToggleCard | Autoplay icon | `HideAutoplayIcon` | gameui.hide |
| 9 | 46 | Build | ToggleCard | No-Fail | `HideNoFail` | gameui.hide |
| 10 | 48 | Build | ToggleCard | Difficulty | `HideDifficulty` | gameui.hide |
| 11 | 50 | Build | ToggleCard | Song title | `HideLevelName` | gameui.hide |
| 12 | 52 | Build | ToggleCard | Beta build text | `HideBetaBuild` | gameui.hide |
| 13 | 54 | Build | ToggleCard | Autoplay controls | `HideControlsTip` | gameui.hide |
| 14 | 58 | Build | SectionHeaderWithHelp | Judgements |  | gameui.hide |
| 15 | 66 | Build | Collapsible | Hide judgements | `HideJudgementsEnabled` | gameui.hide |
| 16 | 77 | Build | CardGrid | (dynamic) |  | gameui.hide |
| 17 | 82 | Build | ToggleCard | All judgements | `HideJudgementsAll` | gameui.hide |
| 18 | 84 | Build | ToggleCard | Perfects | `HideJudgementsPerfect` | gameui.hide |
| 19 | 87 | Build | ToggleCard | XPerfects | `HideJudgementsXPerfect` | gameui.hide |
| 20 | 89 | Build | ToggleCard | E/LPerfects | `HideJudgementsELPerfect` | gameui.hide |
| 21 | 91 | Build | ToggleCard | Early/Late | `HideJudgementsEarlyLate` | gameui.hide |
| 22 | 93 | Build | ToggleCard | Misses | `HideJudgementsMiss` | gameui.hide |
| 23 | 95 | Build | ToggleCard | Deaths | `HideJudgementsDeath` | gameui.hide |

### `UI/Pages/PageGameUi.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 50 | Build | SectionHeaderWithHelp | Layout |  | gameui.layout |
| 2 | 54 | Build | Button | Edit UI on screen |  | gameui.layout |
| 3 | 55 | Build | DangerButton | Reset layout to Topaz defaults |  | gameui.layout |
| 4 | 61 | Build | DangerButton | Reset layout to game defaults |  | gameui.layout |
| 5 | 70 | Build | SectionHeader | Game text |  | gameui.layout |
| 6 | 101 | Build | Slider | Game text size | `GameTextScale` | gameui.layout |
| 7 | 106 | Build | Slider | Line spacing | `GameTextLineSpacing` | gameui.layout |
| 8 | 111 | Build | Slider | Level stats size | `GameStatsScale` | gameui.layout |
| 9 | 121 | Build | SectionHeaderWithHelp | Elements |  | gameui.layout |
| 10 | 135 | RebuildElements | CardGrid | (dynamic) |  | gameui.layout |
| 11 | 145 | RebuildElements | NavCard | Judgements |  | gameui.layout |
| 12 | 147 | RebuildElements | NavCard | Level Name |  | gameui.layout |
| 13 | 149 | RebuildElements | NavCard | Error Meter |  | gameui.layout |
| 14 | 153 | RebuildElements | SectionHeaderWithHelp | Results Screen |  | gameui.layout |
| 15 | 162 | RebuildElements | Collapsible | Custom detailed results |  | gameui.layout |
| 16 | 170 | RebuildElements | Button | Edit results on screen |  | gameui.layout |
| 17 | 173 | RebuildElements | Slider | Field spacing |  | gameui.layout |
| 18 | 176 | RebuildElements | CardGrid | (dynamic) |  | gameui.layout |
| 19 | 182 | RebuildElements | CardGrid | (dynamic) |  | gameui.layout |
| 20 | 193 | ResultsFieldCard | NavCard | (dynamic) |  | gameui.layout |
| 21 | 208 | BuildResultsFieldBody | TextInput | Label |  | gameui.layout |
| 22 | 212 | BuildResultsFieldBody | Slider | X |  | gameui.layout |
| 23 | 214 | BuildResultsFieldBody | Slider | Y |  | gameui.layout |
| 24 | 216 | BuildResultsFieldBody | Slider | Scale |  | gameui.layout |
| 25 | 218 | BuildResultsFieldBody | Slider | Rotation |  | gameui.layout |
| 26 | 221 | BuildResultsFieldBody | Slider | Spacing (0 = default) |  | gameui.layout |
| 27 | 224 | BuildResultsFieldBody | Segmented | Label align |  | gameui.layout |
| 28 | 226 | BuildResultsFieldBody | Segmented | Value align |  | gameui.layout |
| 29 | 230 | BuildResultsFieldBody | SectionHeader | Color |  | gameui.layout |
| 30 | 235 | BuildResultsFieldBody | DangerButton | Reset this field |  | gameui.layout |
| 31 | 251 | ResultsFieldColor | ColorPicker | Label color |  | gameui.layout |
| 32 | 265 | ElementCard | NavCard | (dynamic) |  | gameui.layout |
| 33 | 290 | BuildJudgementsBody | Slider | Size | `GameJudgementScale` | gameui.layout |
| 34 | 310 | BuildLevelNameBody | Collapsible | Use overlay font | `LevelNameUseOverlayFont` | gameui.layout |
| 35 | 315 | BuildLevelNameBody | Slider | Position X | `LevelNameX` | gameui.layout |
| 36 | 317 | BuildLevelNameBody | Slider | Position Y | `LevelNameY` | gameui.layout |
| 37 | 319 | BuildLevelNameBody | Slider | Scale | `LevelNameScale` | gameui.layout |
| 38 | 336 | WeightDropdown | Dropdown | Weight |  | gameui.layout |
| 39 | 351 | BuildLayoutBody | Slider | Position X |  | gameui.layout |
| 40 | 353 | BuildLayoutBody | Slider | Position Y |  | gameui.layout |
| 41 | 355 | BuildLayoutBody | Slider | Scale |  | gameui.layout |
| 42 | 357 | BuildLayoutBody | Slider | Rotation |  | gameui.layout |
| 43 | 365 | BuildLayoutBody | Segmented | Align |  | gameui.layout |
| 44 | 373 | BuildLayoutBody | DangerButton | Reset to default |  | gameui.layout |
| 45 | 386 | BuildMeterBody | Collapsible | Override position | `GameErrorMeterOverride` | gameui.layout |
| 46 | 390 | BuildMeterBody | Slider | Position X | `GameErrorMeterX` | gameui.layout |
| 47 | 392 | BuildMeterBody | Slider | Position Y | `GameErrorMeterY` | gameui.layout |
| 48 | 394 | BuildMeterBody | Slider | Scale | `GameErrorMeterScale` | gameui.layout |
| 49 | 396 | BuildMeterBody | DangerButton | Reset to default |  | gameui.layout |
| 50 | 468 | RebuildTitleWeightRow | Dropdown | Title weight | `GameTextTitleWeight` | gameui.layout |

### `UI/Pages/PageTweaks.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 14 | Build | SectionHeader | Custom levels |  | misc.tweaks |
| 2 | 15 | Build | Slider | Preview volume % | `ClsPreviewVolume` | misc.tweaks |
| 3 | 24 | Build | SectionHeader | Gameplay |  | misc.tweaks |
| 4 | 25 | Build | Toggle | Hide planet orbit rings | `HidePlanetRings` | misc.tweaks |
| 5 | 29 | Build | SectionHeaderWithHelp | Custom countdown |  | misc.tweaks |
| 6 | 38 | Build | Toggle | Slow the countdown | `CountdownSlowdown` | misc.tweaks |
| 7 | 48 | Build | Slider | Minimum tempo | `CountdownMinBpm` | misc.tweaks |
| 8 | 55 | Build | Slider | Maximum tempo | `CountdownMaxBpm` | misc.tweaks |

### `UI/Pages/PageMisc.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 19 | Build | SectionHeader | Misc |  | misc.misc › Misc |
| 2 | 27 | Build | Button | View log |  | misc.misc › Misc |
| 3 | 29 | Build | Button | New menu (preview) |  | retired: the classic panel gets "Open the new menu" (part B Task 2) |
| 4 | 46 | BuildDebug | SectionHeader | Debug |  | misc.misc › Debug |
| 5 | 49 | BuildDebug | Toggle | Debug mode | `DebugMode` | misc.misc › Debug |
| 6 | 67 | BuildDebug | Button | Force reload |  | misc.misc › Debug |
| 7 | 69 | BuildDebug | TextInput | Filter |  | misc.misc › Debug |
| 8 | 75 | BuildDebug | Button | Dump texts |  | misc.misc › Debug |
| 9 | 76 | BuildDebug | Button | Dump images |  | misc.misc › Debug |
| 10 | 77 | BuildDebug | Button | Dump assets (sprites/textures) |  | misc.misc › Debug |
| 11 | 80 | BuildDebug | TextInput | Component type |  | misc.misc › Debug |
| 12 | 81 | BuildDebug | Button | Dump components |  | misc.misc › Debug |
| 13 | 83 | BuildDebug | Toggle | Trace font sweep |  | misc.misc › Debug |
| 14 | 137 | BuildUpdates | NavRow | Updates |  | misc.misc › Updates |
| 15 | 146 | BuildUpdates | CycleSelector | Build channel | `UpdateChannel` | misc.misc › Updates |
| 16 | 156 | BuildUpdates | Button | Check now |  | misc.misc › Updates |
| 17 | 160 | BuildUpdates | Button | Install update |  | misc.misc › Updates |
| 18 | 162 | BuildUpdates | Button | Open releases page |  | misc.misc › Updates |
| 19 | 241 | BuildOptimizations | NavRow | Optimizations | `OptimizationsEnabled` | misc.misc › Optimizations |
| 20 | 245 | BuildOptimizations | Collapsible | Spectrum Throttle (every 2nd frame) | `OptSpectrumThrottle` | misc.misc › Optimizations |
| 21 | 249 | BuildOptimizations | Collapsible | Texture Non-Readable | `OptTextureNonReadable` | misc.misc › Optimizations |
| 22 | 253 | BuildOptimizations | Collapsible | DXT Compression (lossy) | `OptTextureDXT` | misc.misc › Optimizations |
| 23 | 257 | BuildOptimizations | Collapsible | Physics NonAlloc | `OptPhysicsNonAlloc` | misc.misc › Optimizations |
| 24 | 261 | BuildOptimizations | Collapsible | Unload Assets on Scene Change | `OptUnloadAssets` | misc.misc › Optimizations |
| 25 | 265 | BuildOptimizations | Collapsible | Volume Track DOTween Fix | `OptVolumeTrackDOTween` | misc.misc › Optimizations |
| 26 | 269 | BuildOptimizations | Collapsible | Skip No-Op Screen Filters | `OptSkipNoOpScreenFilters` | misc.misc › Optimizations |
| 27 | 273 | BuildOptimizations | Collapsible | Leak Guard | `OptLeakGuard` | misc.misc › Optimizations |
| 28 | 277 | BuildOptimizations | Collapsible | Fast Bloom | `OptFastBloom` | misc.misc › Optimizations |
| 29 | 281 | BuildOptimizations | Collapsible | Render All Hit Sounds | `OptRenderAllHitSounds` | misc.misc › Optimizations |

### `UI/Pages/PageFontPacks.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 24 | Build | SectionHeaderWithHelp | Font packs |  | appearance › Font packs subpage |
| 2 | 36 | Build | Button | Retry |  | appearance › Font packs subpage |
| 3 | 43 | Build | Button | Refresh list |  | appearance › Font packs subpage |
| 4 | 47 | Build | Button | Load font list |  | appearance › Font packs subpage |
| 5 | 51 | Build | Button | Open Fonts folder |  | appearance › Font packs subpage |

### `UI/Pages/PageKeyViewer.cs`

| # | line | builder | kind | label (English, the Loc key) | writes | new place |
|---|---|---|---|---|---|---|
| 1 | 42 | BuildListView | SectionHeader | Key Viewer |  | keyviewer › header + Key Viewer card |
| 2 | 43 | BuildListView | Collapsible | Enable | `ShowKeyViewer` | keyviewer › header + Key Viewer card |
| 3 | 45 | BuildListView | Collapsible | Hide in level editor | `HideKeyViewerInEditor` | keyviewer › header + Key Viewer card |
| 4 | 47 | BuildListView | Collapsible | Hide in main menu | `HideKeyViewerInMainMenu` | keyviewer › header + Key Viewer card |
| 5 | 68 | BuildListView | SectionHeader | Hand |  | keyviewer › Key Viewer card (Hand/Foot shown) |
| 6 | 69 | BuildListView | Collapsible | Enabled | `ShowHandViewer` | keyviewer › Key Viewer card (Hand/Foot shown) |
| 7 | 74 | BuildListView | SectionHeader | Foot |  | keyviewer › Key Viewer card (Hand/Foot shown) |
| 8 | 75 | BuildListView | Collapsible | Enabled | `ShowFootViewer` | keyviewer › Key Viewer card (Hand/Foot shown) |
| 9 | 80 | BuildListView | NavRow | DM Note presets |  | keyviewer › editor File › Import (DmNote folder) |
| 10 | 89 | BuildDmNotePage | SectionHeaderWithHelp | DM Note presets |  | keyviewer › editor File › Import (DmNote folder) |
| 11 | 121 | BuildDmNotePage | Button | Rescan folder |  | keyviewer › editor File › Import (DmNote folder) |
| 12 | 122 | BuildDmNotePage | Button | Open DM Note folder | `KvActiveFoot` | keyviewer › editor File › Import (DmNote folder) |
| 13 | 166 | BuildPresetList | Button | (dynamic) |  | keyviewer › editor strip + switcher |
| 14 | 369 | BuildEditorContent | TextInput | Name |  | keyviewer › tab rename |
| 15 | 371 | BuildEditorContent | DangerButton | Reset counters for this preset |  | keyviewer › This layout card |
| 16 | 380 | BuildEditorContent | Button | Export to DM Note |  | keyviewer › editor File › Export / switcher menu |
| 17 | 388 | BuildEditorContent | SectionHeader | Main |  | inspector Style/Counter tabs |
| 18 | 389 | BuildEditorContent | Slider | Key width |  | editor canvas (element size, Arrange) |
| 19 | 391 | BuildEditorContent | Slider | Gap |  | editor canvas (element size, Arrange) |
| 20 | 393 | BuildEditorContent | Slider | X |  | globals: Positions drag + KV scale row |
| 21 | 395 | BuildEditorContent | Slider | Y |  | globals: Positions drag + KV scale row |
| 22 | 397 | BuildEditorContent | Slider | Scale |  | globals: Positions drag + KV scale row |
| 23 | 399 | BuildEditorContent | Collapsible | Persist counts |  | keyviewer › This layout card |
| 24 | 403 | BuildEditorContent | SectionHeaderWithHelp | Rows |  | inspector Style/Counter tabs |
| 25 | 413 | BuildEditorContent | SectionHeaderWithHelp | Style |  | inspector Style/Counter tabs |
| 26 | 417 | BuildEditorContent | CardGrid | Background |  | inspector Style/Counter tabs |
| 27 | 419 | BuildEditorContent | NavCard | Background |  | inspector Style/Counter tabs |
| 28 | 429 | BuildEditorContent | NavCard | Border |  | inspector Style/Counter tabs |
| 29 | 433 | BuildEditorContent | IntSlider | Radius |  | inspector Style/Counter tabs |
| 30 | 435 | BuildEditorContent | Slider | Width |  | inspector Style/Counter tabs |
| 31 | 443 | BuildEditorContent | NavCard | Label Text |  | inspector Style/Counter tabs |
| 32 | 447 | BuildEditorContent | IntSlider | Font size |  | inspector Style/Counter tabs |
| 33 | 455 | BuildEditorContent | NavCard | Count Text |  | inspector Style/Counter tabs |
| 34 | 459 | BuildEditorContent | IntSlider | Font size |  | inspector Style/Counter tabs |
| 35 | 467 | BuildEditorContent | NavCard | Key Rain |  | inspector Rain tab + Rain card |
| 36 | 471 | BuildEditorContent | SectionHeader | Track |  | inspector Rain tab + Rain card |
| 37 | 472 | BuildEditorContent | Slider | Track length |  | inspector Rain tab + Rain card |
| 38 | 474 | BuildEditorContent | Slider | Fade start |  | inspector Rain tab + Rain card |
| 39 | 476 | BuildEditorContent | Slider | Speed (px/sec) |  | inspector Rain tab + Rain card |
| 40 | 480 | BuildEditorContent | SectionHeader | Shape |  | inspector Rain tab + Rain card |
| 41 | 481 | BuildEditorContent | Slider | Width step |  | inspector Rain tab + Rain card |
| 42 | 483 | BuildEditorContent | IntSlider | Corner radius |  | inspector Rain tab + Rain card |
| 43 | 487 | BuildEditorContent | SectionHeader | Shadow |  | inspector Rain tab + Rain card |
| 44 | 488 | BuildEditorContent | Slider | Size |  | inspector Rain tab + Rain card |
| 45 | 494 | BuildEditorContent | SectionHeaderWithHelp | Glow |  | inspector Rain tab + Rain card |
| 46 | 497 | BuildEditorContent | Slider | Size |  | inspector Rain tab + Rain card |
| 47 | 507 | BuildEditorContent | NavCard | Ghost Keys |  | inspector Element tab (ghost key) + Ghost card |
| 48 | 511 | BuildEditorContent | SectionHeaderWithHelp | Slots |  | inspector Element tab (ghost key) + Ghost card |
