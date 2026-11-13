# Plan 16 inventory: Quartz's remaining form pages, classic menu to Facet

This inventory starts from the program recon of the remaining pages. It was then checked row by row against the
classic builders in `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`, HEAD
`67b4961`). Paths are relative to `Quartz/` unless absolute.

**Abbreviations**
- **F**: the key is in the feature's own `Features/<X>/Lang/{en-US,ko-KR,zh-CN}.json`.
- **C**: the key is in core `Resource/Export/Lang/{en-US,ko-KR,zh-CN}.json`.
- **NEW**: no key exists. Plan 16 adds it in en-US and ko-KR (section 0.5).

Every key not marked NEW exists in all three languages. Exceptions:
- `MENU_SET_HOTKEY` and `MENU_CLEAR_HOTKEY` are en/ko only.
- `CHATTERBLOCKER_ENABLE` is zh only.

**Columns**
- **id**: the classic `id` string.
- **key**: the Lang key, which the new row's Id must equal.
- **field**: the settings member written.
- **cb**: what the classic callback runs after writing.
- **live**: when the effect is applied.
  - per-frame: on every drag frame.
  - release: on drag end.
  - click: at once.
- **vis**: when the classic row shows.

---

## 0. Cross-cutting

### 0.1 Pages and registration

All pages register with `OwnScroll = true`. The title key is the nav `LocaleKey`, which the new page header uses.

| page key | order | feature id | title key | classic builder | new builder (plan 16) |
|---|---|---|---|---|---|
| visuals.hidejudgements | 20 | hidejudgements (master claim `JudgementPopupHider.Conf.Enabled`) | SECTION_HIDE_JUDGEMENTS (F) | `Features/HideJudgements/PageHideJudgements.cs:13-63` | `UI/FacetUi/VisualsPages/HideJudgementsPage.cs` |
| visuals.tilearc | 25 | tilearc | SECTION_TILE_ARC (F) | `Features/TileArc/PageTileArc.cs:8-30` | `VisualsPages/TileArcPage.cs` |
| visuals.visualtweaks | 30 | visualtweaks | SECTION_VISUAL_TWEAKS (F) | `Features/VisualTweaks/PageVisualTweaks.cs:8-86` | `VisualsPages/VisualTweaksPage.cs` |
| visuals.planetcolors | 40 | planetcolors | SECTION_PLANET_COLORS (F) | `Features/PlanetColors/PagePlanetColors.cs:13-279` | `VisualsPages/PlanetColorsPage.cs` |
| visuals.ottoicon | 50 | ottoicon | SECTION_OTTO_ICON (F) | `Features/OttoIcon/PageOttoIcon.cs:9-99` | `VisualsPages/OttoIconPage.cs` |
| visuals.uihiding | 60 | uihider | SECTION_UI_HIDING (F) | `Features/UiHider/PageUiHider.cs:11-86` | `VisualsPages/UiHiderPage.cs` |
| gameplay.keylimiter | 10 | keylimiter | SECTION_KEY_LIMITER (F) | `Features/KeyLimiter/PageKeyLimiter.Builders.cs:12-178`, `.Chart.cs:5-34` | `GameplayPages/KeyLimiterPage.cs` |
| gameplay.chatter | 20 | keylimiter (same module) | SECTION_KEYBOARD_CHATTER_BLOCKER (F) | `PageKeyLimiter.Builders.cs:181-207` | `GameplayPages/ChatterPage.cs` |
| gameplay.judgement | 30 | restriction (claim `JRestrictEnabled`) | SECTION_JUDGEMENT_RESTRICTION (F) | `Features/Restriction/PageRestriction.cs:13-219` | `GameplayPages/RestrictionPage.cs` |
| gameplay.countdown | 40 | countdown | SECTION_COUNTDOWN (F) | `Features/Countdown/PageCountdown.cs:7-50` | `GameplayPages/CountdownPage.cs` |
| gameplay.death | 40 | deathlimit (claim `DeathLimitEnabled`) | SECTION_DEATH_LIMIT (F) | `Features/DeathLimit/PageDeathLimit.cs:11-73` | `GameplayPages/DeathLimitPage.cs` |
| gameplay.autodeafen | 50 | autodeafen | SECTION_AUTO_DEAFEN_DISCORD (F) | `Features/AutoDeafen/PageAutoDeafen.cs:16-238` | `GameplayPages/AutoDeafenPage.cs` |
| gameplay.practice | 60 | practice (Deps overlay) | SECTION_PRACTICE_DIFFICULTY (F) | `Features/Practice/PagePractice.cs:10-232` | `GameplayPages/PracticePage.cs` |
| tweaks.general | 10 | tweaks | TWEAKS_GENERAL (F) | `Features/Tweaks/PageTweaks.cs:5-29` | `TweaksPages/TweaksPage.cs` |
| tweaks.specialdays | 17 | specialdays | SECTION_SPECIAL_DAYS (F) | `Features/SpecialDays/PageSpecialDays.cs:8-28` | `TweaksPages/SpecialDaysPage.cs` |
| tweaks.optimizer | 20 | optimizer | SECTION_OPTIMIZER (F) | `Features/Optimizer/PageOptimizer.cs:7-121` | `TweaksPages/OptimizerPage.cs` |
| tweaks.mainmenu | 30 | mainmenu | SECTION_MAIN_MENU (F) | `Features/MainMenu/PageMainMenu.cs:6-46` | `TweaksPages/MainMenuPage.cs` |
| editor.tilereadout | 10 | editor | SECTION_SELECTED_TILE_READOUT (F) | `Features/Editor/PageEditor.cs:7-35` | `EditorPages/EditorPage.cs` `TileReadout` |
| editor.bga | 20 | editor | SECTION_BGA_MOD (F) | `PageEditor.cs:36-56` | `EditorPage.Bga` |
| editor.fliprotate | 30 | editor | SECTION_FLIP_ROTATE_TILES (F) | `PageEditor.cs:71-109` | `EditorPage.FlipRotate` |
| editor.decopreview | 40 | editor | SECTION_DECORATION_PREVIEW (F) | `PageEditor.cs:57-70` | `EditorPage.DecoPreview` |
| tuf.settings | 30 | tuf | TUF_SETTINGS (F) | `Features/Tuf/TufSettingsUI.cs:87-220` (view `:9-86`) | `TufPages/TufSettingsPage.cs` |
| settings.main › Updates | — | core | UPDATES (C) | `UI/Factory/Page/PageSettings.Updates.cs`, `PageSettings.Helpers.cs:172-257` | `UI/FacetUi/ShellSettings.Updates.cs` |
| settings.main › Font | — | core | FONT (C) | `PageSettings.Font.cs`, `PageSettings.Helpers.cs:1-170` | `UI/FacetUi/ShellSettings.Font.cs` |

Notes:
- The `tuf` category shows only when `CoreNav && FeatureCategories.IsEnabled("others")` (`UI/Nav/CorePages.cs:26-41`).
- The Editor category can be switched off as a whole.
- `tuf.levels` and `tuf.packs` are out of scope here.

### 0.2 Derivation rules

These rules come from the classic generator. The new rows must produce the same keys, or the classic search index and
the new index would disagree.

- **Lang key.** The Lang key is the id upper-cased, with each run of non-alphanumerics turned into `_`. A
  `PANEL<n>_`, `PRACTICE<n>_` or `JRSEC<n>_` prefix is stripped (`UI/Generator/GenerateUI.Text.cs:58-69`). So
  `practice0_speed` gives `PRACTICE_SPEED`, and `jrsec3_start` gives `JRSEC_START`.
- **Tooltip.** A `ToggleTip` or `AddToolTip` tooltip key is `DESC_<KEY>`.
- **Dropdown label.** A dropdown's label key is `<KEY>_LABEL`, but only when a left label is passed
  (`GenerateUI.DropDown.cs:120-123`). `jr_mode`, `update_channel` and the Practice difficulty dropdown either pass
  none or have their label key missing. Plan 16 adds those label keys (0.5).
- **Section title.** A FlatSection or Collapsible title key is `SECTION_` + the title through the same rule
  (`GenerateUI.Collapsible.cs:45-71`). For example, "Auto Deafen (Discord)" gives `SECTION_AUTO_DEAFEN_DISCORD`.
- **Toggle hotkeys.** Every classic `GenerateUI.Toggle`/`ToggleTip` with an id has a right-click hotkey, stored in
  `MainCore.Conf.ToggleKeybinds[id]`, and middle-click reset. The new row shares the hotkey through `classicId` = that
  id.
- **Feature switches.** The classic Features page toggles are `feature_<featureId>` (`UI/Factory/Page/PageFeatures.cs:123-130`).
  Each one is the hotkey a moved page's header switch shares (plan 16, Task 4).
- **Slider callbacks.** The classic slider is `(parent, def, min, max, val, filter, onChanged, onComplete, label, id)`.
  - Where `onChanged` only writes the field, the live column says "release".
  - Where it also calls the apply, it says "per-frame".

### 0.3 Shared rows

| row | used by | classic | new (plan 16) |
|---|---|---|---|
| Overlay font dropdown, key `FONT_OVERLAY` (C) | Practice | `OverlayFontPicker.Dropdown(body, PracticeOverlay.FontKey, "practice_font")` | `ShellRows.Font(card, PracticeOverlay.FontKey)` (exists) |
| Reset position | Practice | `practice_resetpos` → `PracticeOverlay.ResetPosition` | `ShellRows.ResetPosition` (exists) |
| File pick (status + Pick + Clear) | PlanetColors ×3, OttoIcon | status `AddMutedText`; `Button`; `Button.SetSecondary()` | `ShellRows.FilePick` (Task 4) |
| Single key capture | AutoDeafen `AD_KEY`, Practice `PRACTICE_KEY` | custom `DeafenKeyCapture` / `KeyCaptureService` button | `ShellRows.Key` (Task 4) |
| Modifier + key chord | UiHider `UIH_SHORTCUT` | `GenerateUI.KeyBind` | `ShellRows.Chord` (Task 4) |
| Capture button (toggle a key in a list) | KeyLimiter `KL_CAPTURE`, per-key `SET` | button label turns to `PRESS_A_KEY` | `ShellRows.CaptureButton` (Task 4) |
| Judgement mask grid | HideJudgements, Restriction allow list | one toggle per bit | `Controls.MaskTiles` (Task 2) + `JudgementTiles` (Task 4) |
| Growing list | KeyLimiter keys, Restriction sections, Practice bindings | `ClearChildren` + rebuild | `Controls.Repeat<T>` (plan 12) |

### 0.4 Judgement colours

The colours come from `Features/Judgement/Judgement.cs:9-19`. HitKind numbering is in `Compat/Game/HitKinds.cs`.

| HitKind (bit) | slot | colour (RGB) |
|---|---|---|
| TooEarly (0) | 1 | 1, 0.22, 0.22 |
| VeryEarly (1) | 2 | 1, 0.44, 0.31 |
| EarlyPerfect (2) | 3 | 0.63, 1, 0.31 |
| Perfect (3), Auto (10) | 4 | 0.38, 1, 0.31 |
| LatePerfect (4) | 5 | 0.63, 1, 0.31 |
| VeryLate (5) | 6 | 1, 0.44, 0.31 |
| TooLate (6) | 7 | 1, 0.22, 0.22 |
| FailMiss (8) | 8 | 0.78, 0.35, 1 |
| FailOverload (9) | 0 | 0.78, 0.35, 1 |
| Multipress (7), OverPress (11) | none | no colour (tile without an edge colour) |
| X Perfect (bit 12, `JudgementPopupHider.XPerfectPerfectBit`) | — | `JudgementOverlay.XColor()`: XPerfect's native colour, else 0.30, 0.80, 1 |
| + Perfect (13) / − Perfect (14) | 3 | 0.63, 1, 0.31 |

### 0.5 Keys plan 16 adds

Each key is added in en-US and ko-KR only. zh-CN is translator-owned (`agents/i18n.md`), and the spec's "Constraints"
names en-US + ko-KR, with Korean in -요.

| key | file | en-US | ko-KR |
|---|---|---|---|
| HIDEJUDGEMENTS_DESC | F HideJudgements | Hides the judgement popups you pick | 고른 판정 팝업을 숨겨요 |
| HIDEJUDGEMENTS_TILES | F HideJudgements | Popups to hide | 숨길 판정 팝업 |
| TILEARC_DESC | F TileArc | Rounds the corners where the path turns | 경로가 꺾이는 모서리를 둥글게 해요 |
| VISUALTWEAKS_DESC | F VisualTweaks | Small changes to how levels look | 레벨이 보이는 방식을 조금씩 바꿔요 |
| PLANETCOLORS_DESC | F PlanetColors | Recolours the planets, their tails and rings | 행성과 꼬리, 고리의 색을 바꿔요 |
| OTTOICON_DESC | F OttoIcon | Changes the Otto icon's image, colour and place | 오토 아이콘의 이미지와 색, 위치를 바꿔요 |
| UIHIDER_DESC | F UiHider | Hides parts of the game's HUD while playing or recording | 플레이하거나 녹화할 때 게임 HUD 일부를 숨겨요 |
| KEYLIMITER_DESC | F KeyLimiter | Lets only the keys you allow count as presses | 허용한 키만 입력으로 인정해요 |
| CHATTER_DESC | F KeyLimiter | Ignores a key bouncing twice in one press | 한 번 누를 때 키가 두 번 튀는 입력을 무시해요 |
| RESTRICTION_DESC | F Restriction | Ends the run when you break a judgement rule | 판정 규칙을 어기면 플레이를 끝내요 |
| COUNTDOWN_DESC | F Countdown | Keeps the countdown's tempo between two limits | 카운트다운 템포를 두 한계 사이로 맞춰요 |
| DEATHLIMIT_DESC | F DeathLimit | Ends the run after too many deaths, misses or overloads | 죽음, 미스, 과부하가 너무 많으면 플레이를 끝내요 |
| AUTODEAFEN_DESC | F AutoDeafen | Deafens you on Discord partway into a level | 레벨 도중 디스코드에서 소리를 꺼요 |
| PRACTICE_DESC | F Practice | Keys that set the difficulty and pitch between attempts | 시도 사이에 난이도와 피치를 바꾸는 키예요 |
| TWEAKS_DESC | F Tweaks | Small fixes to how the game behaves | 게임 동작을 조금씩 고쳐요 |
| SPECIALDAYS_DESC | F SpecialDays | Turns the game's seasonal events on or off | 게임의 계절 이벤트를 켜고 꺼요 |
| OPTIMIZER_DESC | F Optimizer | Makes the game run smoother | 게임을 더 부드럽게 돌려요 |
| MAINMENU_DESC | F MainMenu | Changes the title screen's music and tempo | 타이틀 화면의 음악과 템포를 바꿔요 |
| EDITOR_TILEREADOUT_DESC | F Editor | Shows the selected tiles' angle, beats and length | 선택한 타일의 각도와 박자, 길이를 보여줘요 |
| EDITOR_BGA_DESC | F Editor | Hides tiles and planets to record a background | 배경을 녹화할 수 있게 타일과 행성을 숨겨요 |
| EDITOR_FLIPROTATE_DESC | F Editor | Keeps position tracks right when you flip or rotate tiles | 타일을 뒤집거나 돌릴 때 위치 트랙을 맞춰요 |
| EDITOR_DECOPREVIEW_DESC | F Editor | Shows each decoration's image in the editor's list | 에디터 목록에 장식 이미지를 보여줘요 |
| TUF_SETTINGS_DESC | F Tuf | Where downloaded TUF levels go, and how the browser looks | 받은 TUF 레벨을 둘 곳과 브라우저 모양을 정해요 |
| JR_MODE_LABEL | F Restriction | Mode | 모드 |
| PRACTICE_DIFFICULTY_LABEL | F Practice | Difficulty | 난이도 |
| CHATTERBLOCKER_ENABLE | C (zh exists) | Enable Keyboard Chatter Blocker | 키보드 채터 차단 켜기 |
| UPDATE_CHANNEL_LABEL | C | Update channel | 업데이트 채널 |
| MENU_ALL | C | All | 모두 |
| MENU_NONE | C | None | 없음 |

### 0.6 Left alone, for parity

These have no UI in either menu, and plan 16 keeps it that way:
- `OptimizerSettings.LightTextShadows` and `ShadowUnderlayOffsetScale`.
- `EditorSettings.HorizontalProperties`.
- Slot 4 planet keys: `PCOL_BALL4`, `PCOL_BALLOP4`, `PCOL_TAIL4` and `PCOL_TAILOP4` exist, but `Slots = 3`.

`DESC_UIH_PLAY_SHORTCUT` and `DESC_UIH_REC_SHORTCUT` exist but no classic row uses them. They become the two shortcut
toggles' tooltips (a tooltip only, with no new key).

### 0.7 Settings writes on build

`PageRestriction.cs:17` writes `JRestrictMode = 1` on build when it holds 2 and XPerfect is absent. The new page only
displays 1 and never writes on build. The classic page is still built for every search index, so plan 16 (Task 7) turns
that write into a local there too. Every new page must build without writing anything. The search index builds
moved pages into a throwaway element.

---

## 1. Visuals

### 1.1 visuals.hidejudgements (12 tiles, 14 with XPerfect)

- **Classic.** FlatSection `SECTION_HIDE_JUDGEMENTS`. Every row is visible only while `conf.Enabled`.
- **Callback.** Each tile sets or clears one bit of `JudgementPopupHider.Conf.HiddenMask`, then
  `JudgementPopupHider.Save()`.
- **Live.** Applies on click.
- **Default.** `HiddenMask = 1 << 12` (X Perfect hidden). No tooltips.

| # | id | key (F): EN | bit | colour slot |
|---|---|---|---|---|
| 1 | jpop_tooearly | JPOP_TOOEARLY: Too Early | 0 | 1 |
| 2 | jpop_veryearly | JPOP_VERYEARLY: Very Early | 1 | 2 |
| 3 | jpop_earlyperfect | JPOP_EARLYPERFECT: Early Perfect | 2 | 3 |
| 4 | jpop_perfect (no XPerfect) | JPOP_PERFECT: Perfect | 3 | 4 |
| 4a | jpop_xperfect (XPerfect) | JPOP_XPERFECT: X Perfect | 12 | X colour |
| 4b | jpop_plusperfect (XPerfect) | JPOP_PLUSPERFECT: + Perfect | 13 | 3 |
| 4c | jpop_minusperfect (XPerfect) | JPOP_MINUSPERFECT: - Perfect | 14 | 3 |
| 5 | jpop_lateperfect | JPOP_LATEPERFECT: Late Perfect | 4 | 5 |
| 6 | jpop_verylate | JPOP_VERYLATE: Very Late | 5 | 6 |
| 7 | jpop_toolate | JPOP_TOOLATE: Too Late | 6 | 7 |
| 8 | jpop_multipress | JPOP_MULTIPRESS: Multipress | 7 | none |
| 9 | jpop_miss | JPOP_MISS: Miss | 8 | 8 |
| 10 | jpop_overload_nofail | JPOP_OVERLOAD_NOFAIL: Overload (No Fail) | 9 | 0 |
| 11 | jpop_auto | JPOP_AUTO: Auto | 10 | 4 |
| 12 | jpop_overload_fail | JPOP_OVERLOAD_FAIL: Overload (Fail) | 11 | none |

With XPerfect, rows 4a–4c replace row 4, so bit 3 is left as stored.

### 1.2 visuals.tilearc (1)

| # | control | id | key (F): EN | tooltip | field | range / format | cb | live |
|---|---|---|---|---|---|---|---|---|
| 1 | Slider | tilearc_intensity | TILEARC_INTENSITY: Arc Intensity | DESC_TILEARC_INTENSITY | `TileArc.Conf.Intensity` (0–1, shown ×100), default 0.9 | 0–100, round, "0" | `TileArc.Refresh(); TileArc.Save()` on complete | release (`Refresh` rebuilds the tile meshes) |

### 1.3 visuals.visualtweaks (7)

The classic page is a FlatSection `SECTION_VISUAL_TWEAKS`. There is no master claim. Every row saves through
`VisualTweaks.Save()`, and each takes effect when it is set.

| # | control | id | key (F): EN | tooltip | field | cb | vis |
|---|---|---|---|---|---|---|---|
| 1 | ToggleTip | tw_cp | TW_CP: Remove All Checkpoints | DESC_TW_CP | `RemoveAllCheckpoints` | `RefreshCheckpointTweak` | — |
| 2 | ToggleTip | tw_bcp | TW_BCP: Remove Ball Core Particles | DESC_TW_BCP | `RemoveBallCoreParticles` | `RefreshBallCoreParticlesTweak` | — |
| 3 | ToggleTip | tw_glow | TW_GLOW: Disable Tile Hit Glow | DESC_TW_GLOW | `DisableTileHitGlow` | `RefreshTileHitGlowTweak` | — |
| 4 | ToggleTip | tw_pglow | TW_PGLOW: Remove Planet Glow | DESC_TW_PGLOW | `RemovePlanetGlow` | `RefreshPlanetGlowTweak` | — |
| 5 | ToggleTip | tw_sbpm | TW_SBPM: Show BPM On Speed Change Tiles | DESC_TW_SBPM | `ShowSpeedChangeBpm` | `RefreshSpeedBpmLabels` | — |
| 6 | Dropdown | tw_sbpm_show | TW_SBPM_SHOW_LABEL: Speed Label Shows | — | `SpeedBpmDisplay` ∈ {`SpeedBpmShowBpm`, `SpeedBpmShowMultiplier`, `SpeedBpmShowBoth`}, items TW_SBPM_SHOW_BPM / _MULT / _BOTH | `RefreshSpeedBpmLabels` | always (classic) |
| 7 | Dropdown | tw_sbpm_pos | TW_SBPM_POS_LABEL: Speed Label Position | — | `SpeedBpmPosition` ∈ {`SpeedBpmAbove`, `SpeedBpmBelow`}, items TW_SBPM_POS_ABOVE / _BELOW | `RefreshSpeedBpmLabels` | always (classic) |

### 1.4 visuals.planetcolors (34 controls, 3 status lines, 5 headings)

- **Classic.** FlatSection `SECTION_PLANET_COLORS`.
- **Apply and save.** `Apply` = `PlanetColors.Refresh()`, `Save` = `PlanetColors.Save()`.
- **Colours.** `showAlpha: false`. Each colour applies on every change and saves on close.
- **Opacity sliders.** Range 0–100, round, format "0' %'". The field holds the value /100. They apply per frame and
  save on release.
- **n.** Runs over 1–3 (`PlanetColorsSettings.Slots = 3`). The field index is n−1.

| # | control | id | key: EN | tooltip | field | cb | vis |
|---|---|---|---|---|---|---|---|
| 1 | ToggleTip | pcol_recolor | PCOL_RECOLOR (F): Recolor Planets | DESC_PCOL_RECOLOR | `RecolorPlanets` | `PlanetColors.Restore(); Refresh(); Save` | — |
| 2 | ToggleTip | pcol_sep_tail | PCOL_SEP_TAIL (F): Separate Tail Color | DESC_PCOL_SEP_TAIL | `SeparateTailColor` | Apply, Save | — |
| h | heading | — | HEADING_PLANET_n (C): Planet n | — | — | — | — |
| 3–5 | Colour | pcol_balln | PCOL_BALLn (F): Planet n Color | — | `SetBallRgb(n-1, c)` / `BallR/G/B[n-1]` | Apply; Save on close | — |
| 6–8 | Slider | pcol_ballopn | PCOL_BALLOPn (F): Planet n Ball Opacity | — | `BallOpacity[n-1]` | Apply; Save on release | — |
| 9–11 | Colour | pcol_tailn | PCOL_TAILn (F): Planet n Tail Color | — | `SetTailRgb(n-1, c)` | Apply; Save on close | `SeparateTailColor` |
| 12–14 | Slider | pcol_tailopn | PCOL_TAILOPn (F): Planet n Tail Opacity | — | `TailOpacity[n-1]` | Apply; Save on release | always (only the colour row hides) |
| h | heading | — | HEADING_RING (C): Ring | — | — | — | — |
| 15 | Toggle | pcol_ringon | PCOL_RINGON (F): Recolor Ring | DESC_PCOL_RING | `EnableRingRecolor` | Apply, Save | — |
| 16 | ToggleTip | pcol_sep_ring | PCOL_SEP_RING (F): Separate Ring Color | DESC_PCOL_SEP_RING | `SeparateRingColor` | Apply, Save | — |
| 17 | Colour | pcol_ringcol | PCOL_RINGCOL (F): Ring Color | — | `SetRingRgb(c)` | Apply; Save on close | `!SeparateRingColor` |
| 18 | Slider | pcol_ringop | PCOL_RINGOP (F): Ring Opacity | — | `RingA` | Apply; Save on release | `!SeparateRingColor` |
| 19–21 | Colour | pcol_ringcoln | PCOL_RINGCOLn (F): Planet n Ring Color | — | `SetSlotRingRgb(n-1, c)` | Apply; Save on close | `SeparateRingColor` |
| 22–24 | Slider | pcol_ringopn | PCOL_RINGOPn (F): Planet n Ring Opacity | — | `SlotRingA[n-1]` | Apply; Save on release | `SeparateRingColor` |
| h | heading | — | HEADING_PLANET_OVERLAY (C): Overlay Image | — | — | — | — |
| 25 | ToggleTip | pcol_overlay_on | PCOL_OVERLAY_ON (F): Enable Overlay Image | DESC_PCOL_OVERLAY_ON | `EnableOverlay` | `ReloadOverlayImages(); Save` | — |
| s | status (muted) | — | `PCOL_OVERLAY_NONE` (F) "No image set", else the file name of `GetOverlayPath(n-1)` | — | — | — | — |
| 26–28 | Button | pcol_overlay_pickn | PCOL_OVERLAY_PICKn (F): Planet n Overlay Image | — | `SetOverlayPath(n-1, picked)` via `FileDialog.PickFile("", "Image", ["png","jpg","jpeg"], "Select planet overlay image")` (a throw is logged, nothing written) | `ReloadOverlayImages(); Save` | — |
| 29–31 | Button (secondary) | pcol_overlay_clearn | PCOL_OVERLAY_CLEARn (F): Clear Planet n Overlay | — | `SetOverlayPath(n-1, "")` | `ReloadOverlayImages(); Save` | — |
| 32–34 | Slider | pcol_overlay_scalen | PCOL_OVERLAY_SCALEn (F): Planet n Overlay Size | — | `OverlayScale[n-1]`, 0.001–5 (`Min/MaxOverlayScale`), no rounding, "0.000'x'" | Apply; Save on release | — |

In the overlay block, each planet's own heading `HEADING_PLANET_n` sits above its status line, Pick, Clear and Size
rows.

### 1.5 visuals.ottoicon (8 controls, 1 status line)

- **Classic.** FlatSection `SECTION_OTTO_ICON`.
- **Callbacks.** `Refresh` = `OttoIcon.Refresh()`, `Save` = `OttoIcon.Save()`.

| # | control | id | key (F): EN | tooltip | field | cb | vis / range |
|---|---|---|---|---|---|---|---|
| s | status | — | `OTTO_IMAGE_DEFAULT` "Using the built-in cat", or the file name of `ImagePath` when `OttoIcon.HasCustomImage` | — | — | — | — |
| 1 | Button | otto_image | OTTO_IMAGE: Custom Otto Image | DESC_OTTO_IMAGE | `OttoIcon.ImportImage(out _)` (its own picker) | status refresh | — |
| 2 | Button (secondary) | otto_image_clear | OTTO_IMAGE_CLEAR: Use Built-in Image | — | `OttoIcon.ClearImage()` | status refresh | — |
| 3 | ToggleTip | otto_tint_image | OTTO_TINT_IMAGE: Tint Custom Image | DESC_OTTO_TINT_IMAGE | `TintImage` | Refresh, Save | — |
| 4 | Colour (alpha) | otto_color | OTTO_COLOR: Otto Color | — | `GetColor/SetColor` | Refresh per change; Save on close | — |
| 5 | ToggleTip | otto_highbpm_on | OTTO_HIGHBPM_ON: Separate High BPM Color | DESC_OTTO_HIGHBPM_ON | `UseHighBpmColor` | Refresh, Save | — |
| 6 | Colour (alpha) | otto_highbpm_color | OTTO_HIGHBPM_COLOR: High BPM Color | — | `GetHighBpmColor/SetHighBpmColor` | Refresh; Save on close | `UseHighBpmColor` |
| 7 | Slider | otto_offset_x | OTTO_OFFSET_X: Offset X | — | `OffsetX`, default −10 | Refresh per frame; Save on release | −100–100, round, "0" |
| 8 | Slider | otto_offset_y | OTTO_OFFSET_Y: Offset Y | — | `OffsetY`, default 5 | Refresh per frame; Save on release | −100–100, round, "0" |

### 1.6 visuals.uihiding (27)

- **Classic.** FlatSection `SECTION_UI_HIDING`.
- **Callbacks.** `Apply` = `UiHider.ApplyNow()`, `Save` = `UiHider.Save()`.

| # | control | id | key (F unless C): EN | tooltip | field | cb |
|---|---|---|---|---|---|---|
| 1 | ToggleTip | uih_recmode | UIH_RECMODE: Recording Mode | DESC_UIH_RECMODE | `RecordingMode` | Apply, Save |
| 2 | Toggle | uih_useshortcut | UIH_USESHORTCUT: Use Recording Mode Shortcut | — | `UseShortcut` (default true) | Save |
| 3 | KeyBind (modifier + key) | uih_shortcut | UIH_SHORTCUT: Recording Mode Shortcut | — | `ShortcutModifier` (int `Keybind.KeyModifier`, default None), `ShortcutKey` (int KeyCode, default F8) | Save |
| — | Collapsible, shut | — | SECTION_PLAYING_PROFILE (C): Playing Profile | — | — | — |
| 4–15 | Toggle | uih_play_<x> | UIH_PLAY_<X> | `DESC_UIH_PLAY_SHORTCUT` on `_shortcut` only (new tooltip, existing key) | `conf.Playing.<Field>` | Apply, Save; `_shortcut` also `UiHider.RefreshShortcutHints()` |
| — | Collapsible, shut | — | SECTION_RECORDING_PROFILE (C): Recording Profile | — | — | — |
| 16–27 | Toggle | uih_rec_<x> | UIH_REC_<X> | `DESC_UIH_REC_SHORTCUT` on `_shortcut` only | `conf.Recording.<Field>` | same |

The 12 flags in each profile, as `<x>`: label: field.

| x | label | field |
|---|---|---|
| all | Hide Everything (No HUD) | HideEverything |
| judg | Hide Judgement Text | HideJudgment |
| miss | Hide Miss Indicators | HideMissIndicators |
| title | Hide Level Title | HideTitle |
| otto | Hide Otto / Autoplay Text | HideOtto |
| diff | Hide Difficulty Icon | HideTimingTarget |
| nofail | Hide No Fail Icon | HideNoFailIcon |
| beta | Hide Beta Build Text | HideBeta |
| result | Hide Result Text | HideResult |
| meter | Hide Hit Error Meter | HideHitErrorMeter |
| flash | Hide Last Floor Flash | HideLastFloorFlash |
| shortcut | Hide Shortcut Hints | HideShortcutHints |

---

## 2. Gameplay

### 2.1 gameplay.keylimiter (8 controls + one row per allowed key)

The classic page is a FlatSection `SECTION_KEY_LIMITER`.

| # | control | id | key: EN | tooltip | field / call | vis / enabled |
|---|---|---|---|---|---|---|
| 1 | Toggle | keyviewer_synclimiter | KEYVIEWER_SYNCLIMITER (C): Sync Keys to Key Limiter | DESC_KEYVIEWER_SYNCLIMITER (C) | `KeyBindSync.IsSyncing` / `SetSyncing(v)`, default `KeyBindSync.Default` | — |
| 2 | Dropdown | kl_profile | KL_PROFILE_LABEL (F): Profile | — | index into `KeyLimiter.Profiles`; `SwitchProfile(v)`, then classic `UICore.Rebuild()` | items: profile name, or "Profile n" when empty |
| 3 | Input | kl_profile_name | KL_PROFILE_NAME (F): Profile Name | DESC_KL_PROFILE_NAME | `RenameActiveProfile(v)` on change; no length limit | — |
| 4 | Button (secondary) | kl_add_profile | KL_ADD_PROFILE (F): Add Profile | — | `AddProfile()`, rebuild | — |
| 5 | Button (secondary) | kl_remove_profile | KL_REMOVE_PROFILE (F): Remove Profile | — | `RemoveActiveProfile()`, rebuild | blocked when `Profiles.Count <= 1` |
| 6 | Button | kl_capture | KL_CAPTURE (F): Add / Remove Key | DESC_KL_CAPTURE | click while capturing: `CancelCapture()`; else `StartCapture(k => ToggleAllowedKey(k), done)`; label reads `PRESS_A_KEY` (C) while capturing | blocked while syncing |
| 7 | Button (secondary) | kl_clear | KL_CLEAR (F): Clear All | — | `ClearAllowedKeys()` | blocked while syncing |
| n | muted | — | KL_SYNC_LOCKED (F) | — | — | shown while syncing |
| list | heading KL_ALLOWED_KEYS (F); per key: `Keybind.KeyName(KeyCodes.Normalize(k))` + mini SET (C) + REMOVE (C); empty: KL_NO_ALLOWED_KEYS (F) | — | — | — | SET: `StartCapture(nk => ReplaceAllowedKey(k, nk))`; REMOVE: `ToggleAllowedKey(k)` | SET/REMOVE absent while syncing; the list rebuilds on `KeyLimiter.Changed` and `KeyBindSync.Changed` |
| h | heading | — | KL_CHART_SECTION (F): Chart Key Limiter | — | — | — |
| 8 | Toggle | chartkeylimiter_enable | CHARTKEYLIMITER_ENABLE (F): Enable Chart Key Limiter | — | `ChartKeyLimiter.Conf.Enabled` | `ChartKeyLimiter.Save(); Apply()` |
| n | muted | — | KL_CHART_NOTE (F) | — | — | — |

When syncing turns on during a capture, the capture is cancelled (`ApplySyncLock`).

### 2.2 gameplay.chatter (2)

| # | control | id | key: EN | field | cb | range / live |
|---|---|---|---|---|---|---|
| 1 | FlatSection header toggle | chatterblocker_enable | CHATTERBLOCKER_ENABLE (C zh only, NEW en/ko): Enable Keyboard Chatter Blocker | `ChatterBlocker.Conf.Enabled` (default true) | `ChatterBlocker.Save()` | click |
| 2 | Slider | kcb_ms | KCB_MS (F): Threshold (ms) | `ThresholdMs` (default 35) | Save on release | 0–100, round, "0 ms"; the field is written per frame |

### 2.3 gameplay.judgement: Restriction (16 controls + 3 per section)

- **Classic.** FlatSection `SECTION_JUDGEMENT_RESTRICTION`.
- **Saving.** Every write is followed by `Restriction.Save()`.
- **Live.** Each value is read when the rule fires.

| # | control | id | key (F): EN | tooltip | field | vis / range |
|---|---|---|---|---|---|---|
| 1 | Dropdown (no left label) | jr_mode | JR_MODE_LABEL: Mode (NEW) | — | `JRestrictMode` ∈ [0, 1, 2 (XPerfect only), 3, 4]; items JR_MODE_MIN_ACCURACY "Minimum Accuracy", JR_MODE_PURE_PERFECT "Pure Perfect Only", JR_MODE_XPURE_PERFECT "X-Perfect Only", JR_MODE_CUSTOM "Custom Judgements", JR_MODE_NO_TOO_EARLY "No Too Early"; default 1 | — |
| 2 | Slider | jr_acc | JR_ACC: Min Accuracy (%) | — | `JRestrictAccuracy` | mode 0; 0–100, no rounding, "0.0"; Save on release |
| 3–13 | Toggle | jr_allow_<x> | JR_ALLOW_<X> | — | bit `1 << HitKind` of `JRestrictAllowedMask` (default 0) | mode 3 |
| h | heading | — | JR_SECTIONS: Sections | — | — | — |
| 14 | Toggle | jr_sections_on | JR_SECTIONS_ON: Restrict Only In Sections | DESC_JR_SECTIONS_ON | `JRestrictSectionsEnabled` (default false) | — |
| list | Collapsible (shut) per section, title `string.Format(JR_SECTION "Section {0}", i+1)` | jrsec<i>_* | see below | — | `JRestrictSections[i]` | list shown while `JRestrictSectionsEnabled`; empty: JR_NO_SECTIONS |
| 15 | Button | jr_sections_add | JR_SECTIONS_ADD: Add Section | DESC_JR_SECTIONS_ADD | appends `new JudgementSection()` (0–100) unless `Count >= MaxSections` (16) | shown while `JRestrictSectionsEnabled` |
| 16 | Input | jr_message | JR_MESSAGE: Restriction broken message | DESC_JR_MESSAGE | `JRestrictMessage`; no limit | — |
| n | muted | — | JR_MESSAGE_HINT | — | — | — |

The allow toggles, rows 3–13, in order (`<x>` → HitKind):
- tooearly → TooEarly
- veryearly → VeryEarly
- earlyperfect → EarlyPerfect
- perfect → Perfect
- lateperfect → LatePerfect
- verylate → VeryLate
- toolate → TooLate
- multipress → Multipress
- miss → FailMiss
- overload_nofail → FailOverload
- overload_fail → OverPress

There is no Auto tile and no XPerfect variant.

Each section holds:

| control | id | key (F): EN | field | range |
|---|---|---|---|---|
| Slider | jrsec<i>_start | JRSEC_START: Start (%) | `Start` (default 0) | 0–100, `clamp(round(v·10)/10, 0, 100)`, "0.0' %'"; Save on release |
| Slider | jrsec<i>_end | JRSEC_END: End (%) | `End` (default 100) | same, default 100 |
| Button (secondary) | jrsec<i>_remove | JRSEC_REMOVE: Remove | `RemoveAt(i)` | — |

`JudgementSection.Contains` reads `min(Start, End)` to `max(Start, End)` (`RestrictionSettings.cs:10`), so a stored
`Start > End` means the same range swapped.

### 2.4 gameplay.countdown (2)

The classic page has a heading `SECTION_COUNTDOWN` (an H1, not a section).

| # | id | key (F): EN | field | range | cb |
|---|---|---|---|---|---|
| 1 | countdown_minbpm | COUNTDOWN_MINBPM: Minimum Countdown Tempo | `MinBpm` (default 400) | 100–1000, round, "0 BPM" | on complete: if `MaxBpm < v` then `MaxBpm = v`; Save |
| 2 | countdown_maxbpm | COUNTDOWN_MAXBPM: Maximum Countdown Tempo | `MaxBpm` (default 600) | same | on complete: if `MinBpm > v` then `MinBpm = v`; Save |

Load also clamps: `if(MaxBpm < MinBpm) MaxBpm = MinBpm` (`CountdownSettings.cs:20`).

### 2.5 gameplay.death (7)

- **Classic.** FlatSection `SECTION_DEATH_LIMIT`.
- **Saving.** `DeathLimit.Save()` after every write.
- **Sliders.** Integer values, format "0". The field is written per frame and saved on release. Each slider shows
  while its toggle is on.

| # | control | id | key (F): EN | field | range |
|---|---|---|---|---|---|
| 1 | Toggle | dl_deaths_on | DL_DEATHS_ON: Limit Deaths (Miss + Overload) | `MaxDeathsOn` (true) | — |
| 2 | Slider | dl_deaths_max | DL_DEATHS_MAX: Max Deaths | `MaxDeaths` (10) | 0–100 |
| 3 | Toggle | dl_misses_on | DL_MISSES_ON: Limit Misses | `MaxMissesOn` (false) | — |
| 4 | Slider | dl_misses_max | DL_MISSES_MAX: Max Misses | `MaxMisses` (3) | 0–50 |
| 5 | Toggle | dl_overloads_on | DL_OVERLOADS_ON: Limit Overloads | `MaxOverloadsOn` (false) | — |
| 6 | Slider | dl_overloads_max | DL_OVERLOADS_MAX: Max Overloads | `MaxOverloads` (3) | 0–50 |
| 7 | Input | dl_message | DL_MESSAGE: Limit reached message (tooltip DESC_DL_MESSAGE) | `DeathLimitMessage`; no limit | — |

### 2.6 gameplay.autodeafen (14 controls, 4 info lines)

- **Classic.** FlatSection `SECTION_AUTO_DEAFEN_DISCORD`.
- **Saving.** `AutoDeafen.Save()` after every write.
- **Modes.** The classic menu rebuilds when the mode changes. Modes are `AutoDeafenSettings.ModeShortcut`
  ("shortcut"), `ModeBot` ("bot") and `ModeDiscord` ("discord").

| # | control | id | key: EN | field | vis |
|---|---|---|---|---|---|
| 1 | Dropdown | ad_mode | AD_MODE_LABEL (C): Mode; items AD_MODE_SHORTCUT "Shortcut", AD_MODE_BOT "Bot", AD_MODE_DISCORD "Discord Login" (C) | `Mode` (shown: `AutoDeafen.EffectiveMode`); default `ShortcutSupported ? shortcut : bot` | always. Item list: shortcut when `AutoDeafen.ShortcutSupported`, then bot, then discord when `VoiceDeafen.Registered` |
| i | muted | — | AD_SHORTCUT_WINDOWS_ONLY (C) | — | `!ShortcutSupported` |
| 2 | Slider | ad_pct | AD_PCT (F): Deafen At % | `DeafenAtPercent` (5); 0–100, round, "0"; Save on release | always |
| 3 | Toggle | ad_start | AD_START (F): Only When Starting From 0% | `OnlyFromStart` (true) | always |
| 4 | Toggle | ad_skip_auto | AD_SKIP_AUTO (F): Don't Deafen While Auto Is On | `SkipWhenAuto` (true) | always |
| i | muted | — | AD_SHORTCUT_HINT (C) | — | mode shortcut |
| 5–8 | Toggle | ad_kb_ctrl / _shift / _alt / _meta | AD_KB_CTRL "Keybind Ctrl", AD_KB_SHIFT, AD_KB_ALT, AD_KB_META "Keybind Win" (F) | `ShortcutCtrl` (true), `ShortcutShift` (true), `ShortcutAlt` (false), `ShortcutMeta` (false) | mode shortcut |
| 9 | Key capture | (row "DeafenKey") | AD_KEY (C): Discord Key | `ShortcutKey` (int KeyCode); skips None, mouse and modifiers; Escape cancels; shows `Keybind.KeyName` | mode shortcut |
| i | muted | — | AD_DISCORD_HINT (C) | — | mode discord |
| 10 | Input | ad_client_id | AD_CLIENT_ID (F): Discord Client ID | `DiscordClientId` | mode bot |
| 11 | Button | ad_authorize | AD_AUTHORIZE (F): Authorize (Open Discord) | `AutoDeafen.OpenAuthorizeUrl()` | mode bot |
| 12 | Button (secondary) | ad_copy_url | AD_COPY_URL (F): Copy Authorize URL | `CopyAuthorizeUrl()` | mode bot |
| 13 | Button (secondary) | ad_tutorial | AD_TUTORIAL (F): Watch Tutorial | `OpenTutorial()` | mode bot |
| 14 | Button (secondary) | ad_unlink | AD_UNLINK (F): Unlink | `Unlink()` | mode bot |
| i | status | — | STATUS_PREFIX (C) "Status: " + `AutoDeafen.Status` | — | always; polled every 0.25 s |

"Mode bot" above means "neither shortcut nor discord", read from `EffectiveMode`.

### 2.7 gameplay.practice (8 controls + 6 per binding)

- **Classic.** FlatSection `SECTION_PRACTICE_DIFFICULTY`.
- **Saving.** `Save` = `PracticeDifficulty.Save()`.
- **Overlay.** The page has none of its own today. Plan 16 registers its preview (Task 6).

| # | control | id | key (F unless C): EN | tooltip | field | cb / range |
|---|---|---|---|---|---|---|
| i | muted | — | PRACTICE_HINT | — | — | — |
| 1 | Font dropdown | practice_font | FONT_OVERLAY (C) | — | `FontManager.SetOverlayFont("practice", name)` | — |
| list | Collapsible (shut) per binding, title `string.Format(PRACTICE_BINDING "Key {0}", i+1)`; empty: PRACTICE_NO_BINDINGS | practice<i>_* | see below | — | `Bindings[i]` | max 16 |
| 2 | Button | practice_add | PRACTICE_ADD: Add Key | DESC_PRACTICE_ADD | `Bindings.Add(new PracticeBinding())` unless `Count >= 16` | Save |
| h | heading | — | PRACTICE_INDICATOR: Indicator | — | — | — |
| 3 | Toggle | practice_showindicator | PRACTICE_SHOWINDICATOR: Show Difficulty Readout | DESC_PRACTICE_SHOWINDICATOR | `ShowIndicator` (true) | Save |
| 4 | Toggle | practice_showspeed | PRACTICE_SHOWSPEED: Show Pitch | DESC_PRACTICE_SHOWSPEED | `ShowSpeed` (true) | Save |
| 5 | Toggle | practice_ingameonly | PRACTICE_INGAMEONLY: Only While Playing | — | `IndicatorOnlyInGame` (true) | Save |
| 6 | Slider | practice_fontsize | PRACTICE_FONTSIZE: Font Size | — | `FontSize` (26) | 8–120, round, "0 px"; `PracticeOverlay.Apply()` per frame; Save on release |
| 7 | Colour (alpha) | practice_color | PRACTICE_COLOR: Text Color | — | `GetColor/SetColor` | Apply per change; Save on close |
| 8 | Button (secondary) | practice_resetpos | PRACTICE_RESETPOS: Reset Position | — | `PracticeOverlay.ResetPosition()` | — |

Each binding holds:

| control | id | key (F): EN | field | range / cb |
|---|---|---|---|---|
| Capture button | practice<i>_key | PRACTICE_KEY; the face is `binding.Key.ToString()`, or PRACTICE_UNBOUND "Click to bind a key" when None; tooltip DESC_PRACTICE_KEY | `Key` (KeyCode) | `KeyCaptureService`; a None result keeps the old key; Save |
| Dropdown | practice<i>_difficulty | PRACTICE_DIFFICULTY_LABEL: Difficulty (NEW); items `PracticeDifficulty.DifficultyName`: 0 PRACTICE_DIFF_LENIENT "Lenient", 1 PRACTICE_DIFF_NORMAL "Normal", 2 PRACTICE_DIFF_STRICT "Strict" | `Difficulty` (2) | Save |
| Slider | practice<i>_speed | PRACTICE_SPEED: Pitch | `Pitch` (int, 100) | `MinPitch`–`MaxPitch` (1–1000), `ClampPitch(RoundToInt(v))`, "0 %"; Save on release |
| Toggle | practice<i>_setsdiff | PRACTICE_SETSDIFF: Applies Difficulty | `SetsDifficulty` (true) | Save |
| Toggle | practice<i>_setsspeed | PRACTICE_SETSSPEED: Applies Pitch | `SetsSpeed` (true) | Save |
| Button (secondary) | practice<i>_remove | PRACTICE_REMOVE: Remove | `RemoveAt(i)` | Save |

The on-screen element:
- canvas `QuartzPracticeCanvas`, sortingOrder 28754;
- root `PracticeRoot`;
- layout target `LayoutIds.Practice`;
- `ShouldShow()` = `(OverlaySwitch.Enabled && Conf.Enabled && Conf.ShowIndicator && (!IndicatorOnlyInGame || InGame)) || UICore.IsArranging`.

---

## 3. Tweaks

### 3.1 tweaks.general (2)

The classic page has a heading `TWEAKS_GENERAL`. Both rows call `Tweaks.Save()`.

| # | id | key (F): EN | tooltip | field |
|---|---|---|---|---|
| 1 | tw_nopause | TW_NOPAUSE: Disable Auto Pause | DESC_TW_NOPAUSE | `DisableAutoPause` |
| 2 | tw_scroll | TW_SCROLL: Block Scroll While Playing | DESC_TW_SCROLL | `BlockMouseWheelScrollWhilePlaying` |

### 3.2 tweaks.specialdays (2 + hint)

- **Classic.** FlatSection `SECTION_SPECIAL_DAYS`.
- **Hint.** `SPECIALDAY_HINT` (F).
- **Dropdowns.** Both run over `SpecialDayMode` [Auto, On, Off], with items SPECIALDAY_AUTO "By date",
  SPECIALDAY_ON "Always on" and SPECIALDAY_OFF "Always off". Both call `SpecialDays.Save()`.

| # | id | key (F): EN | field |
|---|---|---|---|
| 1 | specialday_halloween | SPECIALDAY_HALLOWEEN_LABEL: Halloween | `Halloween` |
| 2 | specialday_aprilfools | SPECIALDAY_APRILFOOLS_LABEL: April Fools | `AprilFools` |

### 3.3 tweaks.optimizer (12)

- **Classic.** FlatSection `SECTION_OPTIMIZER`.
- **Rows.** Every row is a ToggleTip with tooltip `DESC_<KEY>` (F).
- **Callbacks.** `Optimizer.Apply(); Optimizer.Save()`, except row 6, which only saves.

| # | id | key | field |
|---|---|---|---|
| 1 | opt_smoothgc | OPT_SMOOTHGC | `SmoothGC` |
| 2 | opt_leakguard | OPT_LEAKGUARD | `LeakGuard` |
| 3 | opt_collectonload | OPT_COLLECTONLOAD | `CollectOnLevelLoad` |
| 4 | opt_priority | OPT_PRIORITY | `BoostProcessPriority` |
| 5 | opt_runinbg | OPT_RUNINBG | `RunInBackground` |
| 6 | opt_lossytexture | OPT_LOSSYTEXTURE | `LossyTextureCompression` (Save only) |
| 7 | opt_fastbloom | OPT_FASTBLOOM | `FastBloom` |
| 8 | opt_skipnoopfilters | OPT_SKIPNOOPFILTERS | `SkipNoOpScreenFilters` |
| 9 | opt_cachescreenscale | OPT_CACHESCREENSCALE | `CacheScreenScale` |
| 10 | opt_skipidleparticles | OPT_SKIPIDLEPARTICLES | `SkipIdleParticles` |
| 11 | opt_pauseoffscreenparticles | OPT_PAUSEOFFSCREENPARTICLES | `PauseOffscreenParticles` |
| 12 | opt_renderhitsounds | OPT_RENDERHITSOUNDS | `RenderAllHitSounds` |

`OptimizerModule.cs:19-36` already shows a home card on the new home page.

### 3.4 tweaks.mainmenu (4)

- **Classic.** FlatSection `SECTION_MAIN_MENU`.
- **Saving.** `MenuTweaks.Save()`.

| # | control | id | key (F): EN | tooltip | field | range |
|---|---|---|---|---|---|---|
| 1 | ToggleTip | tw_menumusic | TW_MENUMUSIC: Disable Menu Music | DESC_TW_MENUMUSIC | `DisableMenuMusic` (false) | — |
| 2 | ToggleTip | tw_menubpm | TW_MENUBPM: Custom Menu BPM | DESC_TW_MENUBPM | `MenuBpmEnabled` (false) | — |
| 3 | Slider | tw_menuslowbpm | TW_MENUSLOWBPM: Slow BPM | — | `MenuSlowBpm` (100) | 30–600, round, "0"; Save on release; always shown |
| 4 | Slider | tw_menuhighbpm | TW_MENUHIGHBPM: High BPM | — | `MenuHighBpm` (200) | same |

---

## 4. Editor (feature `editor`, one switch for all four pages)

Every toggle is a ToggleTip with tooltip `DESC_<KEY>` (F).

| page | # | id | key (F): EN | field (default) | cb |
|---|---|---|---|---|---|
| tilereadout | 1 | editor_show_floor_angle | EDITOR_SHOW_FLOOR_ANGLE: Show selected tiles' angle | `ShowFloorAngle` (true) | `EditorFeature.Apply(); Save()` |
| | 2 | editor_show_floor_beats | EDITOR_SHOW_FLOOR_BEATS: Show selected tiles' beats | `ShowFloorBeats` (false) | same |
| | 3 | editor_show_floor_count | EDITOR_SHOW_FLOOR_COUNT: Show selected tiles' count | `ShowFloorCount` (false) | same |
| | 4 | editor_show_floor_duration | EDITOR_SHOW_FLOOR_DURATION: Show selected tiles' duration (in seconds) | `ShowFloorDuration` (false) | same |
| | 5 | editor_use_tulttak_behavior | EDITOR_USE_TULTTAK_BEHAVIOR: Prevent the last tile from being counted in timing calculation | `UseTulttakModBehavior` (false) | same |
| bga | 1 | editor_bga_mod | EDITOR_BGA_MOD: Hide tiles and planets | `BgaMod` (false) | Apply, Save |
| | 2 | editor_bga_hide_tile_deco | EDITOR_BGA_HIDE_TILE_DECO: Disable tile decorations | `BgaHideTileDeco` (false) | Apply, Save |
| | 3 | editor_bga_hide_planet_deco | EDITOR_BGA_HIDE_PLANET_DECO: Disable planet decorations | `BgaHidePlanetDeco` (false) | Apply, Save |
| decopreview | 1 | editor_deco_preview | EDITOR_DECO_PREVIEW: Preview decoration images in the list | `DecoPreview` (false) | `RefreshDecoPreview(); Save()` |
| | i | — | EDITOR_DECO_PREVIEW_CREDIT (F), muted | — | — |
| fliprotate | 1 | editor_flip_adjust | EDITOR_FLIP_ADJUST: Adjust Position Track when flipping | `AdjustOnFlip` (false) | Save |
| | 2 | editor_rotate_adjust | EDITOR_ROTATE_ADJUST: Adjust Position Track when rotating | `AdjustOnRotate` (false) | Save |
| | 3 | editor_custom_angle | EDITOR_CUSTOM_ANGLE: Use a custom rotation angle | `CustomAngleRotation` (false) | Save |
| | 4 | editor_custom_angle_value | EDITOR_CUSTOM_ANGLE_VALUE: Rotation angle (Slider) | `CustomAngle` (90) | 1–359, `clamp(round(v·1000)/1000, 1, 359)`, "0.###°"; Save on release; always shown |
| | h | — | HEADING_SHORTCUTS (C): Shortcuts | — | — |
| | i×5 | — | EDITOR_FLIPROTATE_SHORTCUT_FLIP_H, _FLIP_V, _ROT_CCW, _ROT_CW, _ROT_180 (C), muted | — | — |

---

## 5. tuf.settings (6 controls, 4 info lines)

- **Classic.** Heading `TUF_SETTINGS`.
- **Service.** `TufService.Instance` may be null. The classic page then shows only the heading.
- **Refresh.** `TufSettingsView.Refresh` runs on `service.Changed`.

| # | control | id | key (F): EN | tooltip | field / call | vis |
|---|---|---|---|---|---|---|
| 1 | ToggleTip | tuf_link_helper | TUF_LINK_HELPER: Link to TUFHelperLite Directories | DESC_TUF_LINK_HELPER | `service.LinkTufHelperLite` / `SetLinkTufHelperLite` (default false) | `TufHelperLiteLink.Installed` |
| 2 | ToggleTip | tuf_previews | TUF_PREVIEWS: Level Previews | DESC_TUF_PREVIEWS | `ShowPreviews` / `SetShowPreviews` (true) | — |
| 3 | ToggleTip | tuf_grid_view | TUF_GRID_VIEW: Grid View | DESC_TUF_GRID_VIEW | `GridView` / `SetGridView` (false) | — |
| h | heading | — | TUF_LIBRARY: Level Library | — | `service.EnsureLibraryMeasured()` on build | — |
| i | muted | — | `string.Format(TUF_LIBRARY_SUMMARY "{0} level(s) · {1}", InstalledCount, TufDiskSpace.Describe(LibraryBytes))` | — | — | — |
| i | muted | — | `service.ActiveRootPath` | — | — | — |
| 4 | Button (secondary) | tuf_open_folder | TUF_OPEN_FOLDER: Open Levels Folder | DESC_TUF_OPEN_FOLDER | `Directory.CreateDirectory(path); FileDialog.Reveal(path)`, a throw logged | — |
| 5 | Button (secondary) | tuf_pick_folder | TUF_PICK_FOLDER: Change Levels Folder | DESC_TUF_PICK_FOLDER | `FileDialog.PickFolder(ActiveRootPath, null, null, TUF_PICK_FOLDER_TITLE)`, then `SetCustomLevelsRoot(picked, out reason)`; a rejection shows the notice | — |
| 6 | Button (secondary) | tuf_reset_folder | TUF_RESET_FOLDER: Use the Default Folder | DESC_TUF_RESET_FOLDER | `ClearCustomLevelsRoot(out reason)`; a rejection shows the notice | — |
| i | warning (amber) | — | TUF_LIBRARY_LINK_OVERRIDE | — | — | helper installed and `LinkTufHelperLite && CustomLevelsRoot` not empty |
| i | status | — | see the next table | — | — | — |

The status line shows the first case that holds:

| case | text | colour |
|---|---|---|
| a notice is set | the notice | amber |
| `MoveState == Moving` | `string.Format(TUF_MOVE_PROGRESS, MoveDone, MoveTotal)` | white 0.6 |
| `Failed` | `MoveError` | amber |
| `Done` (shown only when `MoveTotal > 0`) | `string.Format(TUF_MOVE_DONE, MoveTotal)` | green |
| otherwise | hidden | — |

A notice clears on the next Pick or Reset.

The rejection reasons map to these keys:

| reason | key |
|---|---|
| linked | TUF_FOLDER_LINKED |
| not-empty | TUF_FOLDER_NOT_EMPTY |
| volume-root | TUF_FOLDER_VOLUME_ROOT |
| nested | TUF_FOLDER_NESTED |
| busy | TUF_FOLDER_BUSY |
| symlink | TUF_FOLDER_SYMLINK |
| anything else | TUF_FOLDER_UNUSABLE |

---

## 6. settings.main › Updates and Font

These sections stay on the classic Settings page unchanged. `QuartzShell.LeftClassic` lists their row keys today.

### 6.1 Updates (`PageSettings.Updates.cs`, `RefreshUpdates` at `PageSettings.Helpers.cs:178-236`)

All keys here are (C). The section refreshes on `UpdateService.OnChanged` and on a language change.

| # | control | id | key: EN | tooltip | call | vis / enabled |
|---|---|---|---|---|---|---|
| h | heading | — | UPDATES: Updates | — | `updatesAnchor` (scroll target) | — |
| 1 | Dropdown (no left label) | update_channel | UPDATE_CHANNEL_LABEL: Update channel (NEW); items UPDATE_CHANNEL_STABLE / _BETA / _ALPHA | DESC_UPDATE_CHANNEL | `MainCore.Conf.UpdateChannel = (int)ch; ConfMgr.RequestSave(); UpdateLaunchPrefs.Write()`; shown `Conf.GetUpdateChannel()` | — |
| 2 | Button | update_check | CHECK_FOR_UPDATES: Check for Updates | — | `UpdateService.Check()` | blocked while `Checking` or `Installing` |
| i | status | — | per `UpdateService.Status` (table below) | — | — | — |
| i | progress | — | track + fill (min 3 %), label `"{round(p·100)}%"` | — | `UpdateService.Progress` | `Installing && Progress >= 0` |
| i | version | — | `v{Info.DisplayVersion}  →  {info.Tag}[  —  {info.Name}][ UPDATE_SIMULATED]` | — | — | available |
| 3 | Button (secondary) | update_notes | UPDATE_NOTES: Notes | DESC_UPDATE_NOTES | `Application.OpenURL(Available.Url)` when not empty | available |
| 4 | Button (secondary) | update_skip | UPDATE_SKIP: Skip | DESC_UPDATE_SKIP | `UpdateService.Skip(Available)` | available |
| 5 | Button | update_install | UPDATE_INSTALL: Install | — | `UpdateService.Install(Available)` | available |
| 6 | Button (secondary) | update_undo | UPDATE_UNDO: Undo | — | `UpdateService.UndoSkip()` | `Status == Skipped` |
| 7 | Button | update_restart | UPDATE_RESTART: Restart Game | DESC_UPDATE_RESTART | first click arms (label UPDATE_RESTART_CONFIRM "Restart now?"); second: `GameRestarter.Restart()`, on false shows UPDATE_RESTART_FAILED | `Installed && GameRestarter.Available`; disarms when hidden |

Here "available" means `Status == Available && Available != null`.

The status text by `UpdateService.Status`:

| status | text |
|---|---|
| Checking | UPDATE_CHECKING |
| UpToDate | UPDATE_UP_TO_DATE |
| Available | UPDATE_AVAILABLE |
| Installing | UPDATE_DOWNLOADING |
| Installed | the restart error, or `UpdateService.Message`, or UPDATE_INSTALLED |
| Skipped | `string.Format(UPDATE_SKIPPED, SkippedTag)` |
| anything else | empty |

Failed shows the key for its `UpdateService.Failure`:

| failure | key |
|---|---|
| Network | UPDATE_FAILED_NETWORK |
| NotFound | UPDATE_FAILED_NOT_FOUND |
| RateLimited | UPDATE_FAILED_RATE_LIMIT |
| InstallError | UPDATE_FAILED_INSTALL |
| anything else | UPDATE_FAILED_CHECK |

`UpdateToast.OpenSettings` (`UI/UpdateToast.cs:313-321`) opens this classic page and scrolls to the heading. Plan 16
leaves it as it is.

### 6.2 Font (`PageSettings.Font.cs`, helpers `PageSettings.Helpers.cs:1-170`)

All keys here are (C).

| # | control | id | key: EN | tooltip | call | vis |
|---|---|---|---|---|---|---|
| h | heading | — | FONT: Font | — | — | — |
| 1 | Dropdown | font_dropdown | (no label) | — | values `GetAvailableFonts()` + `AddSentinel`; text: DefaultName → `string.Format(FONT_DEFAULT_OF, DefaultFontFile)`, sentinel → FONT_ADD "＋  Add custom font…"; item face `FontManager.GetFont(name)`; pick: `SetFontStatus(null); FontManager.SetFont(name, true)` | — |
| 1a | (sentinel pick) | — | FONT_PICK_TITLE | — | `FileDialog.PickFile(null, "Font", ["ttf","otf","ttc"], …)`; `ImportFont(path)`: null → FONT_IMPORT_FAILED, else select it and `FONT_ADDED` | — |
| 2 | SnapSlider | font_scale | FONT_SCALE: Font Size | DESC_FONT_SCALE | `SetAdjust(Current, v, line)`; 0.5–2 (`Min/MaxAdjust`), step 0.01, "0.00 x", default 1; per frame; `ConfMgr.RequestSave()` on release | — |
| 3 | SnapSlider | font_line_spacing | FONT_LINE_SPACING: Line Spacing | DESC_FONT_LINE_SPACING | `SetAdjust(Current, scale, v)`; same range | — |
| 4 | Input | font_rename | placeholder FONT_NAME "Font Name"; limit 40 | — | pending name | `IsCustomFont(Current)` |
| 5 | Button | font_rename_btn | FONT_RENAME: Rename | — | `RenameFont(cur, pending, out error)`: FONT_RENAMED or the error | custom |
| 6 | Button (secondary, armed) | font_delete | FONT_DELETE: Delete; armed FONT_DELETE_CONFIRM "Sure?" | — | `DeleteFont(cur)` then FONT_DELETED | custom |
| i | status (muted) | — | the last message | — | — | shown while not empty |
| h | heading | — | SETTINGS_FONT: Settings Window Font | — | — | — |
| 7 | Dropdown | settings_font_dropdown | (no label) | DESC_SETTINGS_FONT | values [UiDefault, SameAsOverlay, …fonts]; text FONT_UI_DEFAULT "Default (SUIT)", FONT_SAME_AS_OVERLAY, FONT_DEFAULT_OF; pick: `Conf.SettingsFontName = name == UiDefault ? "" : name; RequestSave(); FontManager.ApplyMenuFont()` | — |
| 8–9 | SnapSlider ×2 | font_scale / font_line_spacing (same ids again) | FONT_SCALE / FONT_LINE_SPACING | same | the target is `SettingsAdjustTarget()`: UiDefault when the name is empty, null for SameAsOverlay, else the name | hidden when the target is null |

Both dropdowns re-read on `FontManager.OnFontCatalogChanged` (`PageSettings.cs:58-59`). The new menu already rebuilds
its open page on that event.
