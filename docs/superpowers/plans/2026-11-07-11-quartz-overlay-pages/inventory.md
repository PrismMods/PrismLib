# Plan 11 inventory: Overlay category, classic menu to Facet

Worktree `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet`, branch facet-preview. Paths below are relative to `Quartz/` (the project dir) unless absolute. Read-only; nothing changed. Facet source: `/Users/preluminance/Coding/PrismMods/Facet-0.2/Facet/`.

Abbreviations. Lang loc: **F** = feature-local (`Features/<X>/Lang/en-US.json`), **C** = core (`Resource/Export/Lang/en-US.json`). "noKO" = key absent from ko-KR. Row id = the classic `id` string (the lowercase one). **Lang key = id uppercased with every non-alphanumeric run turned into `_`** (`GenerateUI.LocaleKeyFromId`, `UI/Generator/GenerateUI.Text.cs:58-68`; `panel<N>_` and `practice<N>_` prefixes are stripped, so id `panel0_name` is key `PANEL_NAME`). **Tooltip key = `DESC_` + the same** (ToggleTip, `GenerateUI.Toggle.cs:76-88`; hand-attached `.AddToolTip(key, english)` elsewhere). A dropdown's inline label is `<ID>_LABEL` (`GenerateUI.DropDown.cs:123`). Section title key = `SECTION_` + normalised title (`GenerateUI.Collapsible.cs:62`, `:186`). Every tooltip also carries an English fallback in code, so a missing DESC_ key shows English in every language.

---
## 0. Cross-cutting facts

### 0.1 Pages and registration (all `OwnScroll = true`, category `overlay`)

| page key | order | module (file:line of AddPage) | feature id / NameKey | classic builder | visible |
|---|---|---|---|---|---|
| overlay.general | 10 | `Features/Overlay/OverlayModule.cs:9-19` | `overlay` / `MODULE_OVERLAY_CORE` (F:Overlay), page LocaleKey `OVERLAY_GENERAL` | `PageOverlayGeneral.Create` | `!Info.KeyViewerOnly` (:18) |
| overlay.keyviewer | 20 | `Features/KeyViewer/KeyViewerModule.cs:20-28` | `keyviewer` / `SECTION_KEY_VIEWER` (F) | `PageKeyViewer.Create` | always |
| overlay.progressbar | 30 | `Features/ProgressBar/ProgressBarModule.cs:12-16` | `progressbar` / `SECTION_PROGRESS_BAR` (F) | `PageProgressBar.Create` | always |
| overlay.combo | 40 | `Features/Combo/ComboModule.cs:11-15` | `combo` / `SECTION_COMBO` (F) | `PageCombo.Create` | always |
| overlay.judgement | 50 | `Features/Judgement/JudgementModule.cs:11-15` | `judgement` / `SECTION_JUDGEMENT` (F) | `PageJudgement.Create` | always |
| overlay.songtitle | 60 | `Features/SongTitle/SongTitleModule.cs:11-19` | `songtitle` / `SECTION_SONG_TITLE` (F) | `PageSongTitle.Create` | always |
| overlay.panels | 70 | `Features/Panels/PanelsModule.cs:10-14` | `panels` / `SECTION_PANELS` (F) | `PagePanels.Create` | always |
| overlay.calibration | 80 | `Features/Calibration/CalibrationModule.cs:16-24` | `calibration` / `SECTION_CALIBRATION` (F) | `PageCalibration.Create` | always |

- `CorePages.Overlay()` is empty (`UI/Nav/CorePages.cs:46-47`); only the category exists (`:31`, Togglable). Pages register from modules via `Context.AddPage`.
- Deps: every overlay-category feature except `calibration` has `Deps = {"overlay"}` (`overlay` is the Overlay Core feature). Turning `overlay` off unloads them all (`FeatureService.Collect`, `Features/FeatureService.cs:163`). `calibration` has no Deps.
- Feature on/off equals the overlay's own `Enabled` field for keyviewer/combo/progressbar/songtitle/judgement via `FeatureMasters.Claim(ConfMgr, Conf.Enabled, c => c.Enabled = true)` (e.g. ComboModule.cs:9; table `Features/FeatureMasters.cs:10-28`). None of these pages has its own "show" toggle; the header switch is it. Panels and Calibration have no `Enabled` field: Panels shows when `OverlaySwitch.Enabled && InGame` (`PanelsOverlay.cs:172-173`); Calibration reads `MainCore.IsModEnabled` (`Calibration.cs:10-18`).
- Layout-editor targets (`ShellModel.HasLayout`, `UI/FacetUi/ShellModel.cs:56-57`): keyviewer, combo, judgement, songtitle, progressbar, practice, calibration, panels. NOT `overlay` (General). `QuartzShell.Classic` adds the "Edit layout" row for those (`QuartzShell.Pages.cs:163`; row = `QuartzShell.LayoutRow`, `QuartzShell.cs:115-119`, Lang MENU_LAYOUT_HINT / MENU_EDIT_LAYOUT, both C).
- Classic Reorganize (drag surfaces, `ReorganizeHandle.CreateDragSurface/SetLayoutTarget`) is separate from the pages; it is not a settings row.

### 0.2 Classic "Use this feature" and stub

- Real page: `FeaturePages.AddSwitch(content, id)` = `GenerateUI.Toggle(Row, default true, value **hard-coded true**, v => FeatureService.SetEnabled(id, v), "Use this feature", "feature_page_enable")` (`Features/FeaturePages.cs:47-48`). Called from `PageFactory.EnsureBuilt` for non-OwnScroll pages (`UI/Factory/PageFactory.cs:14-19`) and from `PageFactory.CreateScrollablePage` for OwnScroll pages via the `switchFor` field (`:12-16`, `:97-100`). `switchFor` is set from `FeaturePages.FeatureOf(entry.Def)` (owner id when it is a feature) and cleared in finally (`:27`).
- Stub (feature off): `FeaturePages.Sync` adds page `feature-off.<id>` (same category/order/Title/LocaleKey = feature NameKey, OwnerId `feature-off:<id>`) while `!handle.Loaded` (`FeaturePages.cs:14-32`). Its `Build` (`:49-64`): H1 with `TextLocalization(NameKey)`; 74px muted note = `FEATURE_OFF_HINT` or, when a Deps blocker is off, `FEATURE_OFF_NEEDS` formatted with `MainCore.Tr.Get(blocker.Info.NameKey, blocker.Name)` (`:65-69` Blocker); "Turn On" button (`feature_turn_on`) calling `SetEnabled(id,true)`; red muted error text <= 900 chars when `handle.Error != null`. The stub's tab label is drawn at alpha 0.5 (`UI/Factory/MenuFactory.cs:190,204`).
- Facet today: `QuartzShell.BuildPage` order is Moved, then stub, then classic card (`UI/FacetUi/QuartzShell.Pages.cs:124-133`). `Stub` (`:135-145`) = `Controls.PageHeader(p, Label(page.LocaleKey, page.Title), FeatureSwitch(id), o => { Id="menu-header"; DescriptionText = () => OffText(handle) })` plus an error `Controls.Info` in a Card. `OffText` (`:147-153`) uses `QuartzHost.Text("FEATURE_OFF_HINT"/"FEATURE_OFF_NEEDS", ...)` and `QuartzHost.Text(blocker.Info.NameKey, blocker.Name)`. `FeatureSwitch(id)` = `Bind.To(() => FeatureService.IsEnabled(id), v => FeatureService.SetEnabled(id, v))` (`:39-40`; reads real state, unlike the classic hard-coded true).
- `Moved` pages run only while the feature is on (the real page exists only then). `FacetEffectRemover.Page` (`UI/FacetUi/FacetEffectRemover.cs:19-25`) = `Controls.PageHeader(page, "SECTION_EFFECT_REMOVER", QuartzShell.FeatureSwitch("effectremover"), o => { o.Id = "FXRM_HEADER"; o.Description = "FXRM_DESC"; })`. It uses a literal Lang key as the title (not `QuartzShell.Label`), plus its own description key `FXRM_DESC` (F:EffectRemover). Classic `Classic()` card header uses `Label(...)` (`:158`).
- The classic page still builds and keeps working under a moved page: its `PageEffectRemover` carries an "Open in the new menu (preview)" button (`Features/EffectRemover/PageEffectRemover.cs:19-26`, id `fxrm_open_new_menu`, shown when `UICore.NewMenuWanted`, calls `FacetBridge.OpenNewMenu("visuals.effectremover", fromClassic: true)`). Writes from Facet go through `QuartzShell.Writes` (`QuartzShell.cs:28-32`), which sets `UICore.ClassicStale = true` first so the classic menu rebuilds before it shows. Callbacks that rebuild the classic menu (e.g. progress-bar style `UICore.Rebuild()`) are called directly in FacetEffectRemover.cs:47 plus `QuartzShell.Changed()` to refresh new-menu search.
- Hidden classic behaviours a Facet row loses: every classic `GenerateUI.Toggle` with an id has right-click hotkey capture (`AttachToggleBind`, `GenerateUI.KeyBind.cs:56-81`; store `MainCore.Conf.ToggleKeybinds[id]`; fired by `ToggleBinds.HandleUpdate`, `UI/Utility/ToggleBinds.cs:41-60`, after `PageFactory.EnsureAllBuilt` builds classic pages) and middle-click reset to default (`GenerateUI.Toggle.cs:62-66`, `MainCore.Conf.MiddleClickToDefault`). Since the classic builders stay registered, existing hotkeys keep firing the classic toggle (which writes the same field); a Facet toggle has no right-click bind (Facet `ControlOptions.ContextMenu` exists, `Options.cs:26`). Hotkey keys are the lowercase classic ids (`combo_auto`, `keyviewer_dm_note`, ...). Facet `Id`s in FacetEffectRemover are the UPPERCASE Lang key, so they differ.

### 0.3 Facet controls available (Facet-0.2)

`Controls.*` (`Controls.Values.cs`, `.Structure.cs`, `.Cards.cs`, `.Layout.cs`, `.Tiles.cs`): Toggle, Slider (Min/Max/Step/Format/Scale), Number, IntSlider (Min/Max), Choice, Dropdown (`Items: IList<string>`, `ItemFont: Func<int, Font>`), Text (Width), Colour (`Alpha` bool), Key, Info(label, Func<string>), Action(label, button, onClick), Danger / DangerButton (confirm), ToggleGroup (bool, brings own switch), Section(title, defaultOpen), Card(title; Actions, Note), PageHeader(title, Bind<bool>; Description/DescriptionText), Row, Item, SubPage, ToggleSubPage, Advanced, Header, Spacer, Columns, Tiles/Tile, **Preview(stage; Aspect, Show/Tick/Hide)** (`Controls.Layout.cs:125`). Also `GradientEditor(parent, label, IList<GradientStop{Position,Colour}>, onChange, hasAlpha)` (`GradientEditor.cs:41`; not a `Control`: no Bind/Id/search/refresh; mutates the list passed in). Options common: Id, Tooltip, TooltipText, EnabledWhen, VisibleWhen, ContextMenu, Help; value controls add Default. No number-with-unit, no dropdown over enum other than index; no float text field except `Number`.
- Pattern from Effect Remover: Card(page, title) groups; `Controls.Section(card, title, defaultOpen)` nests; `o.Id`; `o.Default`; `o.Tooltip` (Lang key); `o.VisibleWhen`; non-bool follow via a `Follow()` run from a dropdown's VisibleWhen (FacetEffectRemover.cs:26-56); `Controls.Action(p, "", key, ...)` for a bare button.

### 0.4 Shared rows used by 6 of 8 pages

| row | classic builder | writes | notes |
|---|---|---|---|
| Anchor dropdown | `OverlayAnchors.Dropdown(parent, Parse(conf.Anchor), conf.AnchorClosest, SetAnchor, onClosest, id)` `Overlay/OverlayAnchor.cs:52-58` | items = `WithClosest` [-1(Closest), 0..8]; label `<ID>_LABEL` "Anchor" (F per feature); item names `ANCHOR_CLOSEST`, `ANCHOR_TOP_LEFT`... (all C) | choosing Closest: `onClosest(true)` + `Reorganizer.SnapAllAnchors()`; choosing an anchor: `onClosest(false)` then `<Overlay>.SetAnchor(a)` = write `Conf.Anchor`, then **`ResetPosition()`** (moves element to that anchor's default offset; ComboOverlay.cs:170-173). Facet: Dropdown index 0 = Closest, 1..9 = anchors; read `AnchorClosest ? 0 : Anchor+1`. |
| Font dropdown | `OverlayFontPicker.Dropdown(parent, overlayKey, id)` `Overlay/OverlayFontPicker.cs:8-39` | no settings field: `FontManager.SetOverlayFont(key, name)` = `MainCore.Conf.OverlayFonts[key]` (`Resource/FontManager.Overlay.cs:22-32`); default `FontManager.FollowGlobal`; fires `OnFontChanged` (also drives `InGameOverlayFont.Refresh`, QuartzRuntime.cs:193) | values `[FollowGlobal, .. FontManager.GetAvailableFonts()]`; display `FONT_OVERLAY_GLOBAL` "Global font ({0})" / `FONT_DEFAULT_OF` "Default ({0})" (C); header "Font: ..." (`FONT_OVERLAY` "Font", C); each item drawn in its own font (`ItemFont`, TMP asset; Facet `ItemFont` wants UnityEngine.Font); list refreshes on `OnFontCatalogChanged`/`OnFontChanged` (Facet Items are static; needs rebuild on those events). Overlay keys: combo, judgement, songtitle, panels, keyviewer. No `_LABEL` key (inline label is the C key FONT_OVERLAY). |
| Reset Position button | `GenerateUI.Button(..., "Reset Position", "<x>_resetpos").SetSecondary()` | `ComboOverlay.ResetPosition()` etc.: write default OffsetX/OffsetY for current anchor, `Apply()`, `Save()` (Combo.cs ResetPosition at ComboOverlay.cs:161-168) | secondary-styled button, no confirm. |
| Shadow rows | SnapSlider + Toggle + ColorPicker | see pages | colour pickers all show alpha (`showAlpha` default true). |

SnapSlider = `GenerateUI.SnapSlider(body,label,id,default,min,max,val,format,step,setter,live,save)` (`GenerateUI.Slider.cs:245-262`): clamp and round to step; `OnChanged` => setter + live; `OnComplete` => setter + live + save (saves only on release). A Facet slider with `QuartzShell.Writes` that saves per change would save every drag tick; the classic saves on release.

---
## 1. overlay.general

Files: `Features/Overlay/PageOverlayGeneral.cs:10-104` (builder), `OverlaySettings.cs:7-36`, `OverlaySwitch.cs:5-47`, `OverlayMotion.cs` (394 lines). Settings file `Overlay.json` (`OverlaySwitch.ConfMgr`; `OverlaySwitch.Save()` = `RequestSave`).

| # | control | label key (loc): EN | tooltip | field | callback beyond write | visibility | id |
|---|---|---|---|---|---|---|---|
| - | H1 header | `OVERLAY_GENERAL` (F): General | - | - | - | - | - |
| - | feature switch | "Use this feature" (hard-coded; no Lang key found, `feature_page_enable` => `FEATURE_PAGE_ENABLE`) | - | feature `overlay` | `SetEnabled` cascades to every dependent overlay feature | always | feature_page_enable |
| 1 | toggle (ToggleTip, default true) :16-24 | `OVERLAY_ENABLED` (F): Overlays | `DESC_OVERLAY_ENABLED` (F): "Turns every overlay on or off: panels, progress bar, combo and judgement." | `OverlaySwitch.Enabled` (property; `OverlaySettings.Enabled`, dflt true; setter saves only when changed, `RequestSave`) | none | always | overlay_enabled |
| - | collapsible section "Pop-In Animation" (startExpanded false), with header toggle :30-43 | `SECTION_POP_IN_ANIMATION` (F): Pop-In Animation | header tip `DESC_OVERLAY_POP` (F), attached to the header Bar | 2. `conf.PopEnabled` (OverlaySettings:9, dflt true in class, Deserialize fallback false) | `OverlaySwitch.Save()`; `SetHeaderEnabled` dims header label alpha .5 when off | always | (none; collapse state keyed by `MainCore.Conf.GetCollapsibleExpanded`) |
| 3 | dropdown, 5 items :44-60 (items Nearest, Left, Right, Top, Bottom) | label `OVERLAY_POP_EDGE_LABEL` (F): Direction; items `OVERLAY_POP_EDGE_NEAREST` Nearest Edge, `_LEFT` Left, `_RIGHT` Right, `_TOP` Top, `_BOTTOM` Bottom (all F) | none | `conf.PopEdge` (enum `OverlayPopEdge`) | Save | in section | overlay_pop_edge |
| 4 | dropdown, 11 items :61-74 | label `OVERLAY_POP_EASE_LABEL` (F): Easing; items = `Easing.ToString()` untranslated: Linear, OutSine, OutQuad, OutCubic, OutQuart, OutQuint, OutExpo, OutCirc, OutBack, OutElastic, OutBounce (`OverlayMotion.Eases`, OverlayMotion.cs:20-24) | none | `conf.PopEase` (default OutCubic) | Save | in section | overlay_pop_ease |
| 5 | slider (SnapSlider) :75-79 | `OVERLAY_POP_SECONDS` (F): Duration | none | `conf.PopSeconds`; range 0.05 (`OverlayMotion.MinSeconds`) to 2, step 0.05, fmt `0.00 s`; classic default arg 0.5 (class default 1f, Deserialize 0.5f: mismatch to settle) | setter only; `Save` on release | in section | overlay_pop_seconds |
| 6 | toggle (ToggleTip, default true) :80-91 | `OVERLAY_POP_EXIT` (F): Slide Out on Death or Clear | `DESC_OVERLAY_POP_EXIT` (F) | `conf.PopExit` | Save | in section | overlay_pop_exit |

Row counts: 6 settings rows (1 master toggle, 1 section header toggle, 2 dropdowns, 1 slider, 1 toggle) + switch + 1 section. Unused keys in Overlay Lang: `OVERLAY_FPS_SMOOTH` (used by the Panels page, not here), `OVERLAY_REORGANIZE` (no code user found).
Cards: "Overlays" (row 1); "Pop-in animation" (rows 2-6; row 2 is the card's `ToggleGroup`; Facet ToggleGroup is bool-with-own-switch = exact fit, then Section rows). Non-form parts: none.

On-screen element: `OverlayMotion` (`Features/Overlay/OverlayMotion.cs`, attached by `Context.OnModEnable("OverlayMotion", Attach)`) animates every overlay canvas in/out (CanvasNames list :25-27: Panels, KeyViewer, Combo, Judgement, ProgressBar, SongTitle, Practice). It draws nothing itself. Master switch effect: each overlay's `ShouldShow` includes `OverlaySwitch.Enabled`. Classic preview: none.

---
## 2. overlay.keyviewer

Files: `Features/KeyViewer/PageKeyViewer.cs` (17), `.Helpers.cs` (63), `.Tuning.cs` (227), `.Js.cs` (102), `.Editor.cs` (185), `.EditorChrome.cs` (195), `.EditorSettings.cs` (144), `.EditorTabs.cs` (195); canvas editor `Features/KeyViewer/Editor/*.cs` (4106 lines total: KvCanvas*, KvInspector*, KvToolbar, KvTabs, KvPalette, KvWidgets*, KvPopup, KvSplit, ...); layout model `Features/KeyViewer/Layout/*.cs`. Settings `KeyViewer.json` (`KeyViewerSettings.cs`), layouts `KvStore` (separate file store).

**Structure (the page is NOT a settings form).** `PageKeyViewer.Create` (Tuning.cs:13-18) = `CreatePage(parent, out scroll)` then `AppendTo` (PageKeyViewer.cs:7-16): no heading (comment :10), one font dropdown, then `AppendEditor` (Editor.cs:31-95): the whole page is a resizable-height editor card: canvas (left), inspector pane (right, `KvSplit` + `PaneDivider`, width persisted in `MainCore.Conf.KvInspectorWidth`), toolbar, tab strip, file strip, status line. All **settings rows live inside the inspector's "Settings" tab** (`AppendEditorSettings`, EditorSettings.cs:10-143), built with compact `KvWidgets` (DmToggle/DmSlider/DmButton with `compact: true`, Tuning.cs:9-33), and a `refreshSettings` closure re-syncs widgets after Rebind/DocumentReplaced. Searchable via `SearchReveal.Reveal = inspector.ShowSettings` (Editor.cs:69).

### 2.1 Settings-form rows (candidates for a Facet card), in classic order
All ids lowercase `keyviewer_*`; loc C unless stated; "tip" = DESC_<KEY> (same loc as the label unless stated). Source lines are `PageKeyViewer.EditorSettings.cs` (ES), `.Tuning.cs` (TU), `.Js.cs` (JS).

| # | control | id / label key: EN | tip | field | callback | visible when |
|---|---|---|---|---|---|---|
| 0 | font dropdown (PageKeyViewer.cs:12) | `keyviewer_font`; inline label C `FONT_OVERLAY` | - | `MainCore.Conf.OverlayFonts["keyviewer"]` | FontManager.SetOverlayFont | always |
| 1 | text field, per-tab (ES:15-27) with header `KEYVIEWER_EDITOR_TAB_NAME` "Tab Name" | `keyviewer_editor_tab_name_ph` / `KEYVIEWER_EDITOR_TAB_NAME_PH` "Name" | - | `KvStore.Current.RenameTab(canvas.Tab, raw)` on end-edit (NOT a setting; per selected tab) | `refreshTabs()`, `KvStore.RequestSave()` | always (follows selected tab) |
| 2 | toggle (ES:28-37) | `keyviewer_showoutside` / `KEYVIEWER_SHOWOUTSIDE` "Show Outside Gameplay" | `DESC_KEYVIEWER_SHOWOUTSIDE` | `Conf.ShowOutsideGame` (dflt true) | `KeyViewerOverlay.Save()` | always |
| 3 | toggle (ES:38-52) | `keyviewer_tabub` / `KEYVIEWER_TABUB` "This Tabub Is Mine" | `DESC_KEYVIEWER_TABUB` | `Conf.TabubEnabled` (dflt false) | `KeyViewerOverlay.Apply()` + Save | always |
| 4 | slider (ES:53-61) | `keyviewer_tabub_percent` / `KEYVIEWER_TABUB_PERCENT` "Hide Tabub From" | `DESC_KEYVIEWER_TABUB_PERCENT` | `Conf.TabubPercent` 0-100 step 1 fmt `0' %'` | `Apply()` live; Save on release | always (not gated on #3) |
| 5 | slider (ES:62-70) | `keyviewer_tabub_scale` / `KEYVIEWER_TABUB_SCALE` "Tabub Image Size" | `DESC_KEYVIEWER_TABUB_SCALE` | `Conf.TabubScale` 0.1-4 step .05 fmt `0.00'x'` | `ApplyTabub()` live; Save | always |
| i | info (muted 30px, ES:72-80) | no id; computed: file name, or `KEYVIEWER_TABUB_IMAGE_DEFAULT` "Using the built-in picture", or `KEYVIEWER_TABUB_IMAGE_MISSING` "No picture set" | - | read `Conf.TabubImagePath`, `KeyViewerOverlay.HasTabubImage` | refreshed after buttons 6/7 | always |
| 6 | button (ES:81-90) | `keyviewer_tabub_image` / `KEYVIEWER_TABUB_IMAGE` "Custom Tabub Image" | `DESC_KEYVIEWER_TABUB_IMAGE` | `KeyViewerOverlay.ImportTabubImage(out _)` (**file picker**) | refresh status | always |
| 7 | button secondary (ES:91-96) | `keyviewer_tabub_image_clear` / `KEYVIEWER_TABUB_IMAGE_CLEAR` "Use Built-in Image" | - | `ClearTabubImage()` | refresh status | always |
| 8 | button secondary (ES:97-102) | `keyviewer_tabub_resetpos` / `KEYVIEWER_TABUB_RESETPOS` "Reset Tabub Position" | - | `ResetTabubPosition()` | - | always |
| 9 | toggle (TU:35-52 via ES:103) | `keyviewer_synclimiter` / `KEYVIEWER_SYNCLIMITER` "Sync Keys to Key Limiter" | `DESC_KEYVIEWER_SYNCLIMITER` | `Conf.SyncToKeyLimiter` (dflt true) via `KeyViewerOverlay.SetSyncToKeyLimiter(v)` (not a plain write) | overwrites KeyLimiter allowed keys | **only when `KvKeyLimiterBridge.Available`** (null in KeyViewer flavour; decided at build) |
| i | info (TU:83-86, `AppendDmCss` TU:81-124) | `KEYVIEWER_DM_CSS_NONE` "No custom CSS" / `KEYVIEWER_DM_CSS_LOADED` "Custom CSS: {0} chars" or an import error string | - | `Conf.DmCssText.Length` | - | always |
| 10 | toggle (TU:87-94) | `keyviewer_dm_css_enabled` / `KEYVIEWER_DM_CSS_ENABLED` "Custom CSS" | - | `Conf.DmCssEnabled` (dflt false) | `KeyViewerOverlay.Rebuild()` + Save | always |
| 11 | button (TU:95-106) | `keyviewer_dm_css_import` / `KEYVIEWER_DM_CSS_IMPORT` "Import Custom CSS" | `DESC_KEYVIEWER_DM_CSS_IMPORT` | `KeyViewerOverlay.ImportDmNoteCss(out error)` (**file picker**) | status text refresh / error text | always |
| 12 | button secondary (TU:107-118) | `keyviewer_dm_css_clear` / `KEYVIEWER_DM_CSS_CLEAR` "Clear CSS" | - | clears `DmCssText`, `DmCssPath` | Rebuild + Save + status | always |
| h | header (JS:14) | `KEYVIEWER_JS_TITLE` (F) "JavaScript Plugins" | - | - | - | - |
| i | info (JS:15-17, 42px wrap) | no key; `KvJsRuntime.Status` (+ English strings "Imported. Reopen Settings to see its toggle.", "Reloaded {0} plugin file(s).", "Removed imported plugins...", "JavaScript engine could not be loaded." hard-coded English) | - | - | - | always |
| 13 | toggle (JS:18-34) | `keyviewer_js_enabled` / `KEYVIEWER_JS_ENABLED` (F) "Enable JavaScript Plugins" | `DESC_KEYVIEWER_JS_ENABLED` (F) | `Conf.JsPluginsEnabled` | `KvJsAssemblies.EnsureLoaded()` then `KvJsRuntime.Reload(conf)`; Save; status | always |
| 14.. | dynamic toggles, one per `conf.JsPlugins` (JS:35-50) | id `keyviewer_js_plugin_<PluginId>`, label = plugin Name (no Lang) | - | `KvJsPluginRecord.Enabled` | `KvJsRuntime.Reload`; Save; status | built once per page build (new import needs page reopen) |
| 15 | button (JS:51-68) | `keyviewer_js_import` / `KEYVIEWER_JS_IMPORT` (F) "Import JavaScript Plugin" | `DESC_KEYVIEWER_JS_IMPORT` (F) | `KvJsRuntime.ImportPlugin(conf, out error)` (**file picker**) | Save; status | always |
| 16 | button sec (JS:69-78) | `keyviewer_js_reload` / `KEYVIEWER_JS_RELOAD` (F) "Reload Plugin Files" | - | `KvJsRuntime.ReloadFiles` | Save; status | always |
| 17 | button sec (JS:79-90) | `keyviewer_js_clear` / `KEYVIEWER_JS_CLEAR` (F) "Remove All Plugins" | - | `KvJsRuntime.ClearPlugins` | Save; blocks plugin toggles | always |
| 18 | toggle (TU:131-138) | `keyviewer_dm_note` "Note Rain" | - | `Conf.DmNoteEffect` (dflt true) | `Rebuild()` + Save | always |
| 19 | toggle (TU:139-146) | `keyviewer_dm_reverse` "Reverse Rain" | - | `DmNoteReverse` | `Apply()` + Save | always |
| 20 | toggle (TU:147-154) | `keyviewer_dm_counter` "Show Counter" | - | `DmShowCounter` | `Rebuild()` + Save | always |
| 21 | slider (TU:155-157) | `keyviewer_dm_scale` "Scale" | - | `DmScale` 0.2-4 step .01 `0.00 x` | `Apply()` live; Save on release | always |
| 22 | slider (TU:164-166) | `keyviewer_dm_foot_scale` "Foot Scale" | - | `DmFootScale` 0.2-4 step .01 `0.00 x` | Apply | always |
| 23 | slider (TU:173-175) | `keyviewer_dm_speed` "Note Speed" | - | `DmNoteSpeed` 10-1000 step 1 `0 px/s` | Apply | always |
| 24 | slider (TU:176-178) | `keyviewer_dm_track` "Track Height" | - | `DmTrackHeight` 0-1000 step 1 `0 px` | **`Rebuild()`** per change | always |
| 25 | slider (TU:179-181) | `keyviewer_dm_fade` "Fade (px)" | - | `DmFadePx` 0-500 `0 px` | Apply | always |
| 26 | toggle (TU:182-189) | `keyviewer_dm_delay_enabled` "Delayed Notes" | - | `DmDelayedNoteEnabled` | Apply + Save | always |
| 27 | slider (TU:190-192) | `keyviewer_dm_short_threshold` "Short Note Threshold" | - | `DmShortNoteThresholdMs` 0-2000 `0 ms` | Apply | always |
| 28 | slider (TU:193-195) | `keyviewer_dm_key_delay` "Key Display Delay" | - | `DmKeyDisplayDelayMs` 0-9999 `0 ms` | Apply | always |
| 29 | toggle (TU:196-203) | `keyviewer_dm_independent_input` "Independent Key Input" | - | `IndependentInput` | Apply + Save | always |
| 30 | slider (TU:204-206) | `keyviewer_dm_min_lit` "Minimum Lit Time" | - | `DmMinLitMs` 0-500 `0 ms` | Apply | always |
| 31 | toggle (TU:57-64) | `keyviewer_ghostraindotted` "Dotted Ghost Rain" | `DESC_KEYVIEWER_GHOSTRAINDOTTED` | `GhostRainDotted` | Save | always |
| 32 | slider (TU:69-71) | `keyviewer_ghostraindotlength` "Ghost Rain Dot Length" | - | `GhostRainDotLength` 1-60 `0 px` | Save only | always |
| 33 | slider (TU:72-74) | `keyviewer_ghostraingaplength` "Ghost Rain Gap Length" | - | `GhostRainGapLength` 1-60 `0 px` | Save only | always |
| 34 | dropdown (ES:104-113) `KvWidgets.DropDown` | `keyviewer_anchor` / `KEYVIEWER_ANCHOR_LABEL` (F) "Anchor" | - | `Conf.DmAnchorClosest` + `Conf.DmAnchor` via `KeyViewerOverlay.SetAnchor` | Closest => Save + `Reorganizer.SnapAllAnchors()` | always |
| 35 | button sec (ES:114-119) | `keyviewer_resetpos` / `KEYVIEWER_RESETPOS` "Reset Position" | - | `KeyViewerOverlay.ResetPosition()` | - | always |
| 36 | button sec (ES:120-125) | `keyviewer_resetcounts` / `KEYVIEWER_RESETCOUNTS` "Reset Counts" | `DESC_KEYVIEWER_RESETCOUNTS` | `KeyViewerOverlay.ResetCounts()` | - | always |

Not built in the editor (AppendDmTuning called with `includeOffsets: false`, ES:104): `keyviewer_dm_offsetx`, `_offsety`, `_foot_offsetx`, `_foot_offsety` (Tuning.cs:158-172) exist only for non-compact callers (none left).
Counts: 36 value/action rows in ES+TU+JS (1 text, 4 inline toggles-with-bool... precisely: 12 toggles incl. sync, 11 sliders, 9 buttons, 1 dropdown, 1 text, 1 dynamic group) + font dropdown + 3 info rows + 1 header. Lang: nearly all KEYVIEWER_* keys are core (C); only the JS keys, `KEYVIEWER_ANCHOR_LABEL` and `KVI_TOOLBAR_HINT` are feature-local. `KEYVIEWER_FONT` / `_ANCHOR` (no `_LABEL`) do not exist (font row uses C `FONT_OVERLAY`).

### 2.2 Non-form parts (must stay in classic unless noted)

| part | what it does | Facet? |
|---|---|---|
| `KvCanvas` (Editor/KvCanvas*.cs: Drag, Edit, Guides, Handles, Input, Keys, Nav, View) in `EditorRegion/EditorSplit` (EditorChrome.cs:22-110) | Zoom/pan canvas of the DM-Note-style layout: select, drag, resize, snap guides, nudge with arrows, Delete, +/- zoom; `canvas.Changed` => `KvStore.RequestSave()` + `KeyViewerOverlay.RequestLayoutRebuild()` (Editor.cs:55-59); hint `KVI_TOOLBAR_HINT` | **Stay classic** (link card). Facet `Preview` only draws a stage, not an editor. |
| `KvInspector` (Editor/KvInspector*.cs: Element, Style, Note, Counter, Multi, Toolbar) | per-element property tabs (Style, Note, Counter, Element), multi-select, toolbar buttons | Stay classic |
| `KvToolbar`, `KvTabStrip`/`KvTabs`/`KvTabDragState`, `AppendTabStrip` (EditorTabs.cs:11-): Hand/Foot tab strips with add, duplicate, delete (with confirm), drag-reorder, foot hide | edits `KvStore.Current` tabs (`SelectedTab`, `SelectedFootTab`) | Stay classic |
| `AppendFileStrip` (Editor.cs:96-184): file popup with Import (DM Note preset JSON), Export .qkv, Export .json (lists "gaps" via `KvStore.DmNoteGaps`), Open Presets Folder | file dialogs via `KvStore.Import/Export/RevealLibrary` | Could be 3 `Controls.Action` rows in a Facet card (they are not canvas dependent: `KvStore.Import(out error, out settingsApplied)` then classic canvas rebinds on next open); status text would become an Info row. Optional. |
| status line `KEYVIEWER_EDITOR_STATUS` "{0} elements on tab \"{1}\"" | element count | Info row possible |
| Tabub / CSS / JS image + file pickers | `FileDialog` | `Controls.Action` rows fine; dialogs are modal OS dialogs, same as classic |
| `LiveKeyPreviewHandle` (Helpers.cs:51-62) | defined, **no callers found** | dead |

Design rule applied: Key Viewer page = Facet card(s) for rows 0, 2-36 (form rows) + a link card "Open the layout editor in the classic menu" (`QuartzShell.OpenClassic(page.State)`; the existing `QuartzShell.Classic` card `MENU_CLASSIC_PAGE`/`MENU_CLASSIC_OPEN` is it, plus `LayoutRow` for Edit layout since `HasLayout("keyviewer")`). Search: classic rows of the page currently appear as `ClassicRows` hits (`QuartzShell.cs`-`Pages.cs:91-104`, `SettingsSearch.Rows()`), so moved rows must stop being classic hits (`IsClassic` is page-level). A moved KV page would hide the inspector rows that `SearchReveal` reaches.

### 2.3 On-screen element
`KeyViewerOverlay` (static partial across `KeyViewerOverlay*.cs`). Canvas `QuartzKeyViewerCanvas`, `ScreenSpaceOverlay`, sortingOrder **28758** (`KeyViewerOverlay.Lifecycle.cs:22-25`), CanvasScaler ScaleWithScreenSize 1920x1080 match .5 (:26-29), parented under `MainCore.Root`. Drawn with uGUI `Image` (key fill/border `Boxes.cs:118-130`), TextMeshPro labels (`tmp.font = FontManager.For(FontKey)` `Boxes.cs:141`, `DmNote.cs:171`; `FontKey = "keyviewer"`), `RawImage` for CSS gradients/pseudo layers/key images/rain/tabub. Visible: `OverlaySwitch.Enabled && Conf.Enabled && (Conf.ShowOutsideGame || GameStats.InGame) || arranging` (`Update.cs:99`): the **only** overlay that shows outside gameplay (menu, level select) by default (`ShowOutsideGame` dflt true). Classic preview: the canvas editor itself (it renders the layout, not live press state; press-state hook `OnKeyPressChanged` only used by the dead `LiveKeyPreviewHandle`).

---
## 3. overlay.progressbar

File `Features/ProgressBar/PageProgressBar.cs:10-280` (AppendTo :10-74, AppendLineSize :75-107, AppendBoxSize :108-164, AppendColors :165-278), `ProgressBarSettings.cs`, overlay `ProgressBar.cs`. File `ProgressBar.json`. No section header row at page top: `FlatSection(content,"Progress Bar")` makes an H1 `SECTION_PROGRESS_BAR` (F, "Progress Bar") (:15). Defaults come from `new ProgressBarSettings()`.

| # | control | id / label key (loc): EN | tooltip (key, loc) | field | callback beyond write | visible when |
|---|---|---|---|---|---|---|
| 1 | toggle :16-26 | `progressbar_prefillstart` / `PROGRESSBAR_PREFILLSTART` (F): Pre-fill to Start Position | `DESC_PROGRESSBAR_PREFILLSTART` (F) | `Conf.PrefillStart` (dflt false) | Save | always |
| 2 | toggle :27-37 | `progressbar_usemaptime` / `PROGRESSBAR_USEMAPTIME` (F): Smooth Fill (Map Time) | `DESC_PROGRESSBAR_USEMAPTIME` (F) | `Conf.UseMapTime` (dflt true) | `ProgressBarOverlay.Apply()` + Save | always |
| 3 | dropdown :38-59 (Modern, Line) | `progressbar_style` / inline label `PROGRESSBAR_STYLE_LABEL` (F) "Style"; items `PROGRESSBAR_STYLE_MODERN` Modern, `_LINE` Line (F) | `DESC_PROGRESSBAR_STYLE` (F) | `Conf.Style` enum | Apply, Save, **`UICore.Rebuild()`** (whole classic menu) so rows below swap | always |
| H | heading :60 | `HEADING_SIZE` (C): Size | - | - | - | - |
| 4 | slider :82-90 (Line only) | `progressbar_linethickness` / `PROGRESSBAR_LINETHICKNESS` (F): Line Thickness | - | `Conf.LineThickness` 1-40 int-rounded fmt `0 px` | OnChanged: Apply; OnComplete: Apply + Save | Style==Line |
| 5 | dropdown bool :91-106 (Top/Bottom) | `progressbar_lineedge` / `PROGRESSBAR_LINEEDGE_LABEL` (F) "Screen Edge"; items `PROGRESSBAR_LINEEDGE_TOP` Top, `_BOTTOM` Bottom (F) | `DESC_PROGRESSBAR_LINEEDGE` (F) | `Conf.LineAtBottom` | Apply + Save | Style==Line |
| 6 | slider :115-123 (Modern) | `progressbar_width` / `PROGRESSBAR_WIDTH` (F): Width | - | `Conf.Width` 200-1800 round fmt `0 px` | Apply; Save on release | Style==Modern |
| 7 | slider :125-133 | `progressbar_height` / `PROGRESSBAR_HEIGHT` (F): Height | - | `Conf.Height` 2-60 `0 px` | same | Modern |
| 8 | slider :135-143 | `progressbar_topoffset` / `PROGRESSBAR_TOPOFFSET` (F): Top Offset | - | `Conf.TopOffset` 0-200 `0 px` | same | Modern |
| 9 | slider :145-153 | `progressbar_rounding` / `PROGRESSBAR_ROUNDING` (F): Corner Rounding | - | `Conf.Rounding` 0-30 `0 px` | same | Modern |
| 10 | slider :155-163 | `progressbar_outlinethickness` / `PROGRESSBAR_OUTLINETHICKNESS` (F): Outline Thickness | - | `Conf.OutlineThickness` 0-8, step .25, fmt `0.## px` | same | Modern |
| H | heading :171 | `HEADING_COLOR` (C): Color | - | - | - | - |
| 11 | toggle :174-184 | `progressbar_fillgradient` / `PROGRESSBAR_FILLGRADIENT` (F): Fill Color Gradient | `DESC_PROGRESSBAR_FILLGRADIENT` (F) | `Conf.FillGradient.Enabled` (`StatColor`) | Apply, Save, `rebuildFill()` (swap single fill colour vs stop list) | always |
| 12a | colour (alpha) :189-197 | `progressbar_fillcolor` / `PROGRESSBAR_FILLCOLOR` (F): Fill Color | - | `Conf.GetFillColor/SetFillColor` (dflt 0.747,1,0.701,0.96) | OnChanged: Apply; OnComplete: Apply + Save | gradient off |
| 12b | per stop i (1..N, max 8): colour :203-211 | `progressbar_stopcolor_<i>` label `PROGRESSBAR_STOP_COLOR` (F) "Stop {0} Color" (formatted) | - | `FillGradient.Points[i].SetColor` | Apply; Save on release | gradient on |
| 12c | per stop slider :212-227 | `progressbar_stoppos_<i>` / `PROGRESSBAR_STOP_POS` (F) "Stop {0} Position" | - | `Point.Pos` 0-100 % int fmt `0' %'` | on release: `SortPoints`, Apply, Save, `rebuildFill` | gradient on |
| 12d | per stop button sec :228-241 | `progressbar_stopremove_<i>` / `PROGRESSBAR_STOP_REMOVE` (F) "Remove Stop {0}" | - | `Points.Remove` | SortPoints, Apply, Save, rebuild | gradient on and Count > 1 |
| 12e | button sec :243-256 | `progressbar_stopadd` / `PROGRESSBAR_STOPADD` (F): Add Stop | - | `Points.Add(new ColorPoint(0.5, Evaluate(.5)))` | SortPoints, Apply, Save, rebuild | gradient on and Count < 8 |
| 13 | colour :259-267 | `progressbar_backcolor` / `PROGRESSBAR_BACKCOLOR` (F): Background Color | - | `Conf.GetBackColor` (dflt .05,.05,.06,.8) | Apply; Save | always |
| 14 | colour :269-277 | `progressbar_outlinecolor` / `PROGRESSBAR_OUTLINECOLOR` (F): Outline Color | - | `Conf.GetOutlineColor` | Apply; Save | Modern |
| 15 | dropdown :65-66 | `progressbar_anchor` / `PROGRESSBAR_ANCHOR_LABEL` (F): Anchor | - | shared anchor row (`Conf.Anchor/AnchorClosest`, `ProgressBarOverlay.SetAnchor`) | see 0.4 | Modern |
| 16 | button sec :67-72 | `progressbar_resetpos` / `PROGRESSBAR_RESETPOS` (F): Reset Position | - | `ProgressBarOverlay.ResetPosition()` | - | Modern |

Counts: static rows Modern = 14 (rows 1,2,3,6-11,12a,13,14,15,16), Line = 8 (1,2,3,4,5,11,12a,13); + dynamic gradient stops (per stop 3 rows, up to 8 stops = 24, plus Add). 2 headings. Conditions are evaluated only when the page builds (style change triggers `UICore.Rebuild()`), and `rebuildFill` for the gradient. In Facet: `VisibleWhen` closures (`Conf.Style == Line`, `FillGradient.Enabled`).
Cards: "Progress bar" (1-3), "Size" (4-10), "Colour" (11-14), "Position" (15-16, Modern). **Gradient**: could be one `GradientEditor` (needs an `IList<GradientStop>` proxy over `ColorPoint`; its Evaluate vs `StatColor.Evaluate`; 1..8 stops; the editor has add-by-click, not capped at 8 unless the proxy refuses) or `Controls.Colour`/`Slider` pairs rebuilt by a Follow() like FXRM. Non-form parts: none (the gradient stop list is dynamic but plain rows).

On-screen: `ProgressBarOverlay` (`ProgressBar.cs`): canvas `QuartzProgressBarCanvas` sortingOrder **28755** via `UnityUtils.CreateOverlayCanvas` (ScreenSpaceOverlay; `UI/Utility/UnityUtils.cs:24-37`, 1920x1080 match .5), uGUI `Image`s only (border, back, fill: :19-22, :67-91; rounding by sliced sprite :174-181), no text/font. `ShouldShow` = `OverlaySwitch.Enabled && Conf.Enabled && GameStats.InGame || arranging` (:26-27): gameplay only. Reserves a layout band `"progressbar"` (`Context.ReserveOverlayBand`, ProgressBarModule.cs:10; `BottomEdge`), so Combo and others sit below it (ComboOverlay.cs:129). Movable via layout target `progressbar`, only when Style != Line (ProgressBar.cs:94,217). Classic preview: none.

---
## 4. overlay.combo

File `Features/Combo/PageCombo.cs:10-205` (`AppendTo` :11-203), `ComboSettings.cs`, overlay `ComboOverlay.cs`. File `Combo.json`. Defaults `new ComboSettings()`. `AppendTo` is public-static but only `Create` calls it. H1 `SECTION_COMBO` (F) "Combo" via FlatSection (:19). Save = `ComboOverlay.Save()`; Apply = `ComboOverlay.Apply()` (full relayout); ApplyCaptionShadow / ApplyCountShadow = material only.
Lang: label keys are F (Combo Lang); **none of the 8 tooltips has a `DESC_` key in any Lang file** (en/ko/zh): `DESC_COMBO_AUTO`, `DESC_COMBO_XPERFECT`, `DESC_COMBO_SOLIDCOLOR`, `DESC_COMBO_PERFECTCOLOR_ENABLED` are MISSING => English fallback from code in all languages. Headings `HEADING_LABEL`/`_COUNT`/`_ANIMATION`/`_COLOR` are C.

| # | control | id / label key: EN | tooltip | field | callback | visible |
|---|---|---|---|---|---|---|
| 1 | toggle :20-28 | `combo_auto` / `COMBO_AUTO`: Count Auto Hits (code default text "Combo Counts Auto Hits") | `DESC_COMBO_AUTO` (missing) EN: "Count auto-hit judgements (e.g. holds/repeats) toward the combo, not just manual key presses." | `Conf.CountAuto` (dflt true) | Save | always |
| 2 | toggle :29-39 | `combo_xperfect` / `COMBO_XPERFECT`: XPerfect Combo (X Only) | `DESC_COMBO_XPERFECT` (missing) | `Conf.XPerfectComboEnabled` (dflt false) | Apply + Save | **only if `XPerfectBridge.Installed`** (build-time) |
| 3 | dropdown :40-41 | `combo_anchor` / `COMBO_ANCHOR_LABEL`: Anchor | - | shared anchor row | `ComboOverlay.SetAnchor` | always |
| 4 | dropdown :42 | `combo_font` | - | shared font row (`ComboOverlay.FontKey` = "combo") | - | always |
| 5 | slider :43-45 | `combo_fontsize` / `COMBO_FONTSIZE`: Font Size | - | `Conf.FontSize` 24-120 step 1 `0 px` (dflt 56) | Apply; Save | always |
| 6 | slider :46-48 | `combo_master_size` / `COMBO_MASTER_SIZE`: Master Size | - | `Conf.MasterSize` .25-3 step .01 `0.00 x` | Apply; Save | always |
| H | :49 | `HEADING_LABEL` (C) Label | | | | |
| 7 | toggle :50-57 | `combo_caption` / `COMBO_CAPTION`: Show Caption | - | `Conf.ShowCaption` | Apply + Save | always |
| 8 | text :58-67 | `combo_captiontext` / `COMBO_CAPTIONTEXT`: Caption Label (placeholder; icon Text128; `characterLimit = 24`) | - | `Conf.CaptionText` (dflt "Combo") | Apply + Save per change | always |
| 9 | slider :68-70 | `combo_caption_size` / `COMBO_CAPTION_SIZE`: Caption Size | - | `CaptionScale` .1-1.5 step .01 `0.00 x` | Apply; Save | always |
| 10 | slider :71-73 | `combo_captionoffset` / `COMBO_CAPTIONOFFSET`: Caption Offset | - | `CaptionOffsetY` -200..200 step 1 `0 px` | Apply; Save | always |
| 11 | toggle :74-81 | `combo_caption_shadow_enabled` / `COMBO_CAPTION_SHADOW_ENABLED`: Caption Shadow | - | `CaptionShadowEnabled` | ApplyCaptionShadow + Save | always |
| 12 | slider :82-84 | `combo_caption_shadow_x` / `..._X`: Caption Shadow X | - | `CaptionShadowX` -10..10 step .1 `0.0 px` | ApplyCaptionShadow; Save | always |
| 13 | slider :85-87 | `combo_caption_shadow_y`: Caption Shadow Y | - | `CaptionShadowY` same | same | always |
| 14 | slider :88-90 | `combo_caption_shadow_softness`: Caption Shadow Softness | - | `CaptionShadowSoftness` 0-20 step .1 `0.0 px` | same | always |
| 15 | colour (alpha) :91-99 | `combo_caption_shadow_color`: Caption Shadow Color | - | `Get/SetCaptionShadowColor` (dflt 0,0,0,.502) | OnChanged ApplyCaptionShadow; OnComplete + Save | always |
| H | :100 | `HEADING_COUNT` (C) Count | | | | |
| 16 | slider :101-103 | `combo_count_thickness` / `COMBO_COUNT_THICKNESS`: Thickness | - | `CountThickness` -.5..+.5 step .01 fmt `0.00` | Apply; Save | always |
| 17 | toggle :104-111 | `combo_count_shadow_enabled`: Count Shadow | - | `CountShadowEnabled` | ApplyCountShadow + Save | always |
| 18-20 | sliders :112-120 | `combo_count_shadow_x`/`_y`/`_softness`: Count Shadow X / Y / Softness | - | `CountShadowX/Y` -10..10, `Softness` 0-20 (same ranges as 12-14) | ApplyCountShadow; Save | always |
| 21 | colour :121-129 | `combo_count_shadow_color`: Count Shadow Color | - | `Get/SetCountShadowColor` | ApplyCountShadow (+Save on release) | always |
| H | :130 | `HEADING_ANIMATION` (C) Animation | | | | |
| 22 | toggle :131-138 | `combo_nopop` / `COMBO_NOPOP`: No Pop Animation | - | `NoPopAnim` | Save | always |
| 23 | slider :139-141 | `combo_pulse_duration`: Pulse Duration | - | `PulseDuration` 0-1 step .01 `0.00 s` | **no live callback**; Save on release | always |
| 24 | slider :142-144 | `combo_pulse_count_scale`: Count Pulse Scale | - | `CountPulseScale` 0-1 step .01 `0.00 x` | Save | always |
| 25 | slider :145-147 | `combo_pulse_label_offset`: Label Pulse Offset Y | - | `LabelPulseOffsetY` 0-60 step 1 `0 px` | Save | always |
| H | :148 | `HEADING_COLOR` (C) Color | | | | |
| 26 | slider :149-151 | `combo_colormax` / `COMBO_COLORMAX`: Color Max Combo | - | `ColorMax` **int** 1-5000 step 1 fmt `0` (`Mathf.RoundToInt`) | Save | always |
| 27 | toggle :152-160 | `combo_solidcolor` / `COMBO_SOLIDCOLOR`: Solid Color | `DESC_COMBO_SOLIDCOLOR` (missing) | `SolidColor` | Save | always |
| 28 | toggle :161-169 | `combo_perfectcolor_enabled`: Perfect Color (at Max) | `DESC_COMBO_PERFECTCOLOR_ENABLED` (missing) | `PerfectColorEnabled` | Save | always |
| 29 | colour :170-178 | `combo_colorlow`: Low Combo Color | - | `Get/SetColorLow` (dflt white) | **no Apply** (read per frame), Save on release | always |
| 30 | colour :179-187 | `combo_colorhigh`: High Combo Color | - | `Get/SetColorHigh` (dflt 1,.22,.22) | same | always |
| 31 | colour :188-196 | `combo_perfectcolor` / `COMBO_PERFECTCOLOR`: Perfect Color | - | `Get/SetPerfectColor` (dflt .886,.404,.427) | same | always |
| 32 | button sec :197-202 | `combo_resetpos` / `COMBO_RESETPOS`: Reset Position | - | `ComboOverlay.ResetPosition()` | - | always |

Counts: 32 rows (31 without XPerfect): 7 toggles, 14 sliders (1 int), 4 colours, 1 text, 2 dropdowns, 1 button + 4 headings. No row is conditionally shown beyond XPerfect (shadow rows are not hidden when their toggle is off: Facet may add `VisibleWhen`). Cards: Combo (1-6), Label (7-15), Count (16-21), Animation (22-25), Colour (26-31), Position (32 + 3 anchor).
On-screen: `ComboOverlay` canvas `QuartzComboCanvas` sortingOrder **28757** (ComboOverlay.cs:61), `OverlayFontScope(Key="combo")`, two `TextMeshProUGUI` (value, caption) with `font = FontManager.For("combo")` (:92,132), `TMPTextShadow` materials (:195,206), thickness via dilate (:217). `ShouldShow` = `OverlaySwitch.Enabled && Conf.Enabled && GameStats.InGame || arranging` (:27-28): gameplay only. Below the progress-bar band (:129). Layout target `combo`. Classic preview: none.

---
## 5. overlay.judgement

File `Features/Judgement/PageJudgement.cs:10-100`, `JudgementSettings.cs`, `Judgement.cs`, `JudgementOverlay.cs` (403), `XPerfectBorder.cs`. File `Judgement.json`. The page has **no per-judgement controls and no colour rows**; the 9 slots and colours are fixed in code (see 5.2).

Structure: two collapsibles, both `startExpanded: false`, no H1: section 1 `Collapsible(content, "Judgement")` (:22) title key `SECTION_JUDGEMENT` (F); section 2 `Collapsible(content, "Judgement Popup Font", header toggle)` (:78-88) title key `SECTION_JUDGEMENT_POPUP_FONT` (C). `SetHeaderEnabled` dims the header label at alpha .5 when off (:17-21,84,88).

| # | control | id / label key (loc): EN | tooltip | field | callback | visible |
|---|---|---|---|---|---|---|
| 1 | toggle :24-32 | `judgement_xperfect` / `JUDGEMENT_XPERFECT` (C): Show XPerfect | `DESC_JUDGEMENT_XPERFECT` (C) | `Conf.ShowXPerfect` (dflt true) | Apply + Save | **only if `XPerfectBridge.Installed`** (build-time; `Installed => installed || GameHasX`, XPerfectBridge.cs:59-64) |
| H | :34 | `HEADING_LAYOUT` (C): Layout | | | | |
| 2 | dropdown :35-36 | `judgement_anchor` / `JUDGEMENT_ANCHOR_LABEL` (F): Anchor | - | shared anchor row | `JudgementOverlay.SetAnchor` | always |
| 3 | dropdown :37 | `judgement_font` | - | shared font row (key "judgement") | - | always |
| 4 | slider :38-40 | `judgement_size` / `JUDGEMENT_SIZE` (C): Size | - | `Conf.Size` .3-3 step .01 `0.00 x` (dflt .9) | Apply; Save | always |
| 5 | slider :41-43 | `judgement_spacing` / `JUDGEMENT_SPACING` (C): Spacing | - | `Conf.Spacing` -20..80 step 1 `0 px` (dflt 5) | Apply; Save | always |
| H | :44 | `HEADING_SHADOW` (C): Shadow | | | | |
| 6 | toggle :45-52 | `judgement_shadow_enabled` / `JUDGEMENT_SHADOW_ENABLED` (C): Text Shadow | - | `TextShadowEnabled` | Apply + Save | always |
| 7 | slider :53-55 | `judgement_shadow_x` (C) Shadow X | - | `TextShadowX` -20..20 step .1 `0.0 px` | Apply; Save | always |
| 8 | slider :56-58 | `judgement_shadow_y` (C) Shadow Y | - | `TextShadowY` same | same | always |
| 9 | slider :59-61 | `judgement_shadow_softness` (C) Shadow Softness | - | `TextShadowSoftness` 0-20 `0.0 px` | same | always |
| 10 | colour (alpha) :62-70 | `judgement_shadow_color` (C) Shadow Color | - | `Get/SetTextShadowColor` | Apply; Save on release | always |
| 11 | button sec :71-76 | `judgement_resetpos` / `JUDGEMENT_RESETPOS` (F): Reset Position | - | `JudgementOverlay.ResetPosition()` | - | always |
| 12 | section header toggle :78-87 (default `MainCore.Conf.FontJudgement`) | `SECTION_JUDGEMENT_POPUP_FONT` (C): Judgement Popup Font | header tip `DESC_FONT_JUDGEMENT` (C) (attached to header Bar :89) | **`MainCore.Conf.FontJudgement`** (core config, not Judgement.json) | `MainCore.ConfMgr.RequestSave()`, `InGameOverlayFont.Refresh()` | always |
| 13 | slider :93-97 | `font_judgement_popup_size` / `FONT_JUDGEMENT_POPUP_SIZE` (C): Font Size | - | `MainCore.Conf.FontJudgementSize` .25-3 step .01 `0.00 x` (dflt 1) | `InGameOverlayFont.RefreshSizeOnly(Category.Judgement)` live; `MainCore.ConfMgr.RequestSave()` on release | in section 2 |

Counts: 13 rows (12 without XPerfect), 2 sections, 2 headings. Unreferenced setting: `CompactRow` (JudgementSettings.cs:9) has no row. Note `JudgementSettings.cs` writes through `MainCore.Conf` in 12-13 (two other files than Judgement.json).
Feature-off name: `SECTION_JUDGEMENT` is F; the rest of this page's labels are C (so already survive feature-off).

### 5.1 Judgement choices today
None on the page. `Judgement.Slots = 9` (`Judgement.cs:8`), counts per `HitKind` via `GameApi.AddHitTarget` Harmony postfix (`Judgement.cs:38-45`); slot map `SlotCount` (:22-33): 0 FailOverload, 1 TooEarly, 2 VeryEarly, 3 EarlyPerfect, 4 Perfect + Auto (`PerfectSlot = 4`, JudgementOverlay.cs:49), 5 LatePerfect, 6 VeryLate, 7 TooLate, 8 FailMiss. XPerfect adds X/+/- labels (`xPlusLabel`, `xMinusLabel`, `xBorder`; :50-58, 111-117). Row layout compact (one rich-text label, default `CompactRow=true`) vs multi-label (9 TMP labels, :99-130).
### 5.2 Colours
Quartz table (hard-coded, not user-editable): `Judgement.SlotColors` (`Judgement.cs:9-19`) = purple (.78,.35,1), red (1,.22,.22), orange (1,.44,.31), lime (.63,1,.31), green (.38,1,.31), lime, orange, red, purple (slots 0-8); `SlotHex` (JudgementOverlay.cs:56-57); X colour `XPerfectColor` (.30,.80,1) or the game's native X colour when `XPerfectBridge.Native` (:54-58); +/- perfects `PlusMinusPerfectColor` (.38,1,.31) (:53).
Game palette (judgement popup / HUD colours): `RDConstants.data.hitMarginColoursUI` (type `ColourSchemeHitMargin`, `RDConstants` is a ScriptableObject singleton `RDConstants.data`; lazy getter that can throw during startup, so wrap in try/catch: Topaz `Topaz/Overlay/Overlay.cs:295-315`; fields `colourTooEarly`, `colourVeryEarly`, `colourLittleEarly`, `colourPerfect`, `colourLittleLate`, `colourVeryLate`, `colourTooLate`, `colourMultipress`, `colourFail`, and `colourXPerfect` on 3.4+ builds only, read by reflection `Topaz/Util/Margins.cs:126-142`; signed perfects use `colourPerfect`, only XPerfect has its own). The scheme actually in force per player setting is `RDC.hitMarginColoursBySettings` (Quartz already reads its `colourXPerfect` through `Refl.Member`: `Features/Interop/XPerfectBridge.cs:51-58`). `hitMarginColoursUI` is also what Sapphire assigns to `ADOFAI.ErrorMeterTick._hitMarginColors` (Sapphire `Patches/Patches.cs:358-372`). In this worktree `stubs/Assembly-CSharp/Stubs.g.cs:445-455` has `RDC` and `RDConstants` with NO colour members and no `ColourSchemeHitMargin`, `scrHitTextMesh` is in stubs (patched at `Features/InGameOverlay/InGameOverlayFont.cs:108`, font only, no colour), so Quartz can read the palette only by reflection (`Refl.Member`) at runtime, not typed. `HitMargin` -> Quartz kind mapping: `Compat/Game/HitKinds.cs`. Not verified here: whether each game colour equals Quartz's SlotColors (Quartz slots 0 and 8 are purple; game's `colourMultipress` and `colourFail` values were not read).
Note: no per-judgement settings exist, so "judgement list in the Facet page" would be new UI, not a port.

### 5.3 On-screen
`JudgementOverlay` canvas `QuartzJudgementCanvas`, sortingOrder **28756** (JudgementOverlay.cs:~72, same value as Song Title), TextMeshProUGUI labels, `font = FontManager.For("judgement")` (:124), `OverlayFontScope`, `XPerfectBorder` TMP outline. Gameplay only (`ShouldShow` :26-27, `InGame`). Layout target `judgement`, size/rotation sources. Classic preview: none. The popup font section controls the GAME's per-hit popup (`scrHitTextMesh.Show` postfix), not this overlay.

---
## 6. overlay.songtitle

File `Features/SongTitle/PageSongTitle.cs:9-90` (`AppendTo` :10-87), `SongTitleSettings.cs`, overlay `SongTitleOverlay.cs`. File `SongTitle.json`. Structure: one collapsible `Collapsible(content,"Song Title", startExpanded:false)` (:17) key `SECTION_SONG_TITLE` (F) (no H1). All labels F. No tooltip DESC_ except Strip.

| # | control | id / label key (F): EN | tooltip | field | callback | visible |
|---|---|---|---|---|---|---|
| 1 | text :18-27 (`characterLimit 80`, text icon) | `songtitle_format` / `SONGTITLE_FORMAT`: "Format: use {artist} and {title}" (placeholder-style label; code default "Format — use {artist} and {title}") | - | `Conf.Format` (dflt "{artist} - {title}") | **Save only** (no Apply; the overlay reads Format per refresh) | always |
| 2 | toggle :28-36 | `songtitle_strip` / `SONGTITLE_STRIP`: Strip Rich Text | `DESC_SONGTITLE_STRIP` (F) | `StripFormatting` | Save | always |
| 3 | dropdown :37-38 | `songtitle_anchor` / `SONGTITLE_ANCHOR_LABEL`: Anchor | - | shared anchor row | `SongTitleOverlay.SetAnchor` | always |
| 4 | dropdown :39 | `songtitle_font` | - | shared font row (key "songtitle") | - | always |
| 5 | slider :40-42 | `songtitle_fontsize` / `SONGTITLE_FONTSIZE`: Font Size | - | `FontSize` 12-120 step 1 `0 px` (dflt 40) | Apply; Save | always |
| 6 | slider :43-45 | `songtitle_master` / `SONGTITLE_MASTER`: Master Size | - | `MasterSize` .25-3 step .01 `0.00 x` | Apply; Save | always |
| 7 | colour (alpha) :46-54 | `songtitle_color` / `SONGTITLE_COLOR`: Text Color | - | `Get/SetColor` (dflt white) | OnChanged Apply; OnComplete Apply+Save | always |
| 8 | toggle :55-62 | `songtitle_shadow` / `SONGTITLE_SHADOW`: Shadow | - | `ShadowEnabled` | ApplyShadow + Save | always |
| 9 | slider :63-65 | `songtitle_shadow_x` Shadow X | - | `ShadowX` -10..10 step .1 `0.0 px` | ApplyShadow; Save | always |
| 10 | slider :66-68 | `songtitle_shadow_y` Shadow Y | - | `ShadowY` same | same | always |
| 11 | slider :69-71 | `songtitle_shadow_soft` Shadow Softness | - | `ShadowSoftness` 0-20 `0.0 px` | same | always |
| 12 | colour :72-80 | `songtitle_shadow_color` Shadow Color | - | `Get/SetShadowColor` | OnChanged ApplyShadow; +Save | always |
| 13 | button sec :81-86 | `songtitle_resetpos` / `SONGTITLE_RESETPOS`: Reset Position | - | `SongTitleOverlay.ResetPosition()` | - | always |

13 rows: 2 toggles, 5 sliders... exactly 2 toggles, 5 sliders (3 shadow + 2 size), 2 colours, 1 text, 2 dropdowns, 1 button. Unused/related Lang keys: `SONGTITLE_PLACEHOLDER_ARTIST`/`_TITLE` (used by the overlay in layout mode). Non-form parts: none. Cards: Title (1-2), Layout (3-6), Colour & shadow (7-12), (13).
On-screen: `SongTitleOverlay` canvas `QuartzSongTitleCanvas` sortingOrder **28756** (`SongTitleOverlay.cs:72`), one `TextMeshProUGUI` `font = FontManager.For("songtitle")` (:81,114), reads `GameStats.SongTitleCache` etc. Gameplay only (`ShouldShow`, :29-30, `InGame`). Layout target `songtitle`. Classic preview: none.

---
## 7. overlay.panels

Files: `Features/Panels/PagePanels.cs` (157; Create :22-53, list :55-72), `.Section.cs` (343; per-panel `CreatePanelSection` :21-342), `.Stats.cs` (140; picker :21-57, stat row :58-139), `.StatColorSettings.cs` (178; `BuildStatColorSettings` :9-130, `BuildImageSettings` :132-176), `.Helpers.cs` (126), `.Drag.cs` (152), `PanelsSettings.cs` (217), overlay `PanelsOverlay.cs` (365), `.Images.cs`, `.LivePanel.cs`. File `Panels.json` (`PanelsOverlay.Conf.Panels : List<PanelConfig>`). No `Enabled`.

**Structure: dynamic list of panels (the page is NOT a plain form).** Page-level rows: H1 `SECTION_PANELS` (F) :25-27; font dropdown `panels_font` (:28, key "panels"); button `panels_create` / `PANELS_CREATE` (F) "Create Panel" with tip `DESC_PANELS_CREATE` (C) (:29-47) => adds `PanelConfig{Name="Panel N"}` offset by 24px, `Save`, `PanelsOverlay.Rebuild()`, `RebuildPanelsList()`; then `PanelsList` container. Empty state `PANEL_NO_PANELS` "No panels. Create one above."; over `PANEL_SOFT_CAP = 10` shows `PANEL_TOO_MANY` "{0} panels is a lot. The game may slow down." (F).

Per panel (`CreatePanelSection`; id prefix `panel<index>`, stripped for Lang): collapsible section (startExpanded false) titled by `panel.Name` (no Lang; `Section_<name>`, `GenerateUI.Collapsible` skips localising in `PanelsList`, Collapsible.cs:43-44,186) with a **drag handle** (`AddPanelLayerHandle`, Helpers.cs:101-111, `PanelLayerDrag`, tip `DESC_PANEL_LAYER`) for z-order reordering (list order = draw order; `CommitPanelOrder` Helpers.cs:112-125, `Rebuild`):

| # | control (Section.cs) | id suffix / label key (F): EN | tip | field | callback | visible |
|---|---|---|---|---|---|---|
| 1 | text :29-43 limit 24 | `_name` / `PANEL_NAME`: Panel Name | `DESC_PANEL_NAME` (F) | `panel.Name` (blank => "Panel") | updates section header text; Save | always |
| H | :44 | `HEADING_STATS` (C): Stats | | | | |
| 2 | button :169-182 | `_addstat` / `PANEL_ADDSTAT` (F): "+ Add Stat" (toggles to `CLOSE` (C) "Close") | `DESC_PANEL_ADDSTAT` (F) | opens animated **stat picker** | | always |
| 3 | button sec :183-193 | `_clearstats` / `PANEL_CLEARSTATS`: Clear All Stats | - | `panel.Stats.Clear()` (no confirm) | Save, ClosePicker, RebuildRows | always |
| - | **stat picker** :194-200, 153-168; `BuildStatPickerCategories` Stats.cs:21-57 | category captions `PANEL_CATEGORY_<ACCURACY/TIME/BPM/MAP_STATS/OTHER>` (F); one secondary button per stat id `_pick_<id>` labelled `PANEL_STAT_<ID>` (F); `PANEL_ALL_STATS_ADDED` | - | adds/replaces `StatEntry` (text/image can repeat) | Save, close, RebuildRows | while open |
| - | **stat rows** (`BuildStatRow`, Stats.cs:58-139; list :201-202,122-152) | per entry: drag handle (`StatRowDrag`, reorder -> `CommitOrder`), label `PANEL_STAT_<ID>` (F) or inline text/image input (`PANEL_TEXT_PLACEHOLDER`/`PANEL_IMAGE_PLACEHOLDER`, limits 64/260; `entry.Text`/`entry.Image`), enable dot (`entry.Enabled`), "T" label dot (`entry.ShowLabel`), mini buttons `SETTING_SHORT` (C) "Setting" (expands colour body), `SWAP` (C) (replace via picker), `DELETE_SHORT` (C) "X" | - | `panel.Stats` | Save; RebuildRows | list; empty `PANEL_NO_STATS` |
| 4-21 | **per-stat expandable settings** (`BuildStatColorSettings`, StatColorSettings.cs): see below | | | | | |
| H | :203 | `HEADING_APPEARANCE` (C) | | | | |
| 4 | dropdown :204-206 | `_anchor` / `PANEL_ANCHOR_LABEL`: Anchor | - | `panel.Anchor/AnchorClosest`; `PanelsOverlay.SetAnchor(panel,(PanelAnchor)v)` | | always |
| 5 | text :207-217 limit 32 | `_prefix` / `PANEL_PREFIX`: Prefix | `DESC_PANEL_PREFIX` | `panel.Prefix` | Save | always |
| 6 | text :218-227 limit 8 | `_separator` / `PANEL_SEPARATOR`: Label Separator | - | `panel.LabelSeparator` ("|") | Save | always |
| 7 | slider :228-237 | `_fontsize` / `PANEL_FONTSIZE`: Font Size | - | `FontSize` 12-48 round `0 px` | `PanelsOverlay.Apply()`; Save on release | always |
| 8 | slider :238-247 | `_linespacing` / `PANEL_LINESPACING`: Line Spacing | - | `LineSpacing` -50..50 step .5 fmt `0.#` | Apply; Save | always |
| 9 | slider :248-256 | `_decimals` / `PANEL_DECIMALS`: Percent Decimals | - | `Decimals` int 0-6 `0` | **no Apply** (read per frame); Save | always |
| 10 | colour :257-265 | `_textcolor` / `PANEL_TEXTCOLOR`: Text Color | - | `Get/SetTextColor` | Apply; Save | always |
| 11 | toggle :266-273 | `_background` / `PANEL_BACKGROUND`: Background Panel | - | `BackgroundEnabled` | Apply + Save | always |
| 12 | colour :274-285 | `_bgcolor` / `PANEL_BGCOLOR`: Background Color | `DESC_PANEL_BGCOLOR` | `Get/SetBackgroundColor` | Apply; Save | always (tip says needs #11, not enforced) |
| 13 | toggle :286-296 | `_localizestats` / `PANEL_LOCALIZESTATS`: Localize Stat Labels | `DESC_PANEL_LOCALIZESTATS` | `LocalizeStatLabels` | Apply + Save | always |
| H | :297 | `HEADING_SHADOW` (C) | | | | |
| 14 | toggle :298-305 | `_textshadow` / `PANEL_TEXTSHADOW`: Text Shadow | - | `TextShadowEnabled` | Apply + Save | always |
| 15-17 | sliders :306-314 | `_shadow_x`, `_shadow_y`, `_shadow_softness` / `PANEL_SHADOW_X/Y/SOFTNESS` | - | `TextShadowX/Y` -20..20 step .1 `0.0 px`, `TextShadowSoftness` 0-20 | Apply; Save | always |
| 18 | colour :315-323 | `_shadow_color` / `PANEL_SHADOW_COLOR` | - | `Get/SetTextShadowColor` | Apply; Save | always |
| H | :324 | `HEADING_ACTIONS` (C) | | | | |
| 19 | button sec :325-330 | `_resetpos` / `PANEL_RESETPOS`: Reset Position | - | `PanelsOverlay.ResetPosition(panel)` | | always |
| 20 | button sec :331-341 | `_delete` / `PANEL_DELETE`: Delete Panel | - | `Conf.Panels.Remove(panel)` (no confirm; suitable for `Controls.Danger`) | Save, `PanelsOverlay.Rebuild()`, `RebuildPanelsList()` | always |

Per-panel form rows: 20 (1 text name, 3 buttons stats/delete/reset... exact: texts 3 (name, prefix, separator), sliders 6 (3 + 3 shadow... fontsize, linespacing, decimals, shadow x/y/soft), colours 3 + ... see rows) + 4 headings. Row total in the table: 20 numbered rows (rows 4-21 numbering above in the per-stat line is a range label, not rows).

Per-stat expandable body (`BuildStatColorSettings`, StatColorSettings.cs; shown per stat entry via "Setting", animated collapsible `StatColorBody`; ids `<idp>_statcolor_*`, `<idp>_image_*`):

| row | control | key (F unless noted): EN | tip | field | cond |
|---|---|---|---|---|---|
| fps only | slider :16-28 | `overlay_fps_smooth` / `OVERLAY_FPS_SMOOTH` (F:Overlay): FPS Update Interval | `DESC_OVERLAY_FPS_SMOOTH` (F:Overlay) | `MainCore.Conf.FpsRefreshInterval` 0-2 step .05 `0.00 s`; Save via `MainCore.ConfMgr.RequestSave()` | `entry.Id == "fps"` |
| image only | button :135-147 | `_image_choose` / `PANEL_IMAGE_CHOOSE`: Choose Image (file dialog `FileDialog.PickFile` png/jpg) | `DESC_PANEL_IMAGE_CHOOSE` | `entry.Image` | `entry.Id == "image"` |
| image only | button sec :148-156 | `_image_folder` / `PANEL_IMAGE_FOLDER`: Open Images Folder (`FileDialog.Reveal`) | - | - | image |
| image only | slider :157-168 | `_image_size` / `PANEL_IMAGE_SIZE`: Image Size | `DESC_PANEL_IMAGE_SIZE` | `entry.ImageScale` MinImageScale-MaxImageScale step .05 `0.00'x'` | image |
| all | toggle :27-37 | `_statcolor_on` / `PANEL_STATCOLOR_ON`: Custom Color | `DESC_PANEL_STATCOLOR_ON` | `StatColor.Enabled` | always |
| BPM stats | slider :39-52 | `_statcolor_maxbpm` / `PANEL_STATCOLOR_MAXBPM`: Color Max BPM | `DESC_PANEL_STATCOLOR_MAXBPM` | `MaxBpm` 1-9999 `0` | `StatColor.IsBpm(id)` |
| per point | slider :57-70 | `_statcolor_pos` / `PANEL_STATCOLOR_POS`: Position | - | `Point.Pos` 0-100 step .5 `0.#' %'` | `StatColor.HasRatio(id)` |
| per point | colour :78-86 | `_statcolor_color` / `PANEL_STATCOLOR_COLOR`: Color | - | `Point` colour | always |
| per point | mini "X" delete :72-76, :88-93 | `DELETE_SHORT` | - | `Points.Remove` | Points > 1 |
| ratio stats | button sec :96-108 | `_statcolor_add` / `PANEL_STATCOLOR_ADD`: "+ Add Color" | - | add point | HasRatio and Points < 8 |
| ratio stats | toggle :110-119 | `_statcolor_perfect` / `PANEL_STATCOLOR_PERFECT`: Perfect Color (100%) | `DESC_PANEL_STATCOLOR_PERFECT` | `UsePerfect` | HasRatio |
| ratio stats | colour :121-129 | `_statcolor_perfectcolor` / `PANEL_STATCOLOR_PERFECTCOLOR`: Perfect Color | - | `Perfect` colour | HasRatio |

Stat catalog (`PanelsOverlay.Catalog`, ids from PanelsOverlay.cs:~28-72; categories): progress, accuracy, xaccuracy, maxaccuracy, xscore (Accuracy); musictime, maptime (Time); checkpoints, attempt, totalattempts, best (Map Stats); tbpm, cbpm, kps, autokps (BPM); hold, timingscale, pitch, fps, text, image (Other). Plus `StatRegistry.Sources` merged in by `AllStats` (addons/features). `StatDef.Label` English; localized `PANEL_STAT_<ID>`.

Non-form parts and decision: (a) **Reorder lists** (panel z-order drag `PanelLayerDrag`, stat row drag `StatRowDrag`, `RowDrag` base with GTween reflow, `Drag.cs`) => stay classic; (b) animated stat picker; (c) per-stat colour/gradient body with dynamic point list; (d) image path inputs and file pickers; (e) add/delete/swap row buttons; (f) panels list itself is dynamic (N sections). Facet has none of: drag-reorder list, per-row dynamic collapsible with N panels (could be N `Controls.Section`s rebuilt on change). Design rule: Panels page = font dropdown + a link card (+ Edit layout row; `HasLayout("panels")`); at most the page-level rows (font) can be Facet. Possible optional Facet part: "Create panel" action + per-panel appearance forms, but panel order/stats reorder cannot move.
On-screen: `PanelsOverlay` canvas `QuartzPanelsCanvas` sortingOrder **28760** (`PanelsOverlay.cs:201`), `OverlayFontScope(Key="panels")`, per panel an `Image` background (sliced :310-312) + `TextMeshProUGUI` (`font = FontManager.For("panels")` :256,345) + image stat atlas (`PanelsOverlay.Images.cs`). Gameplay only; **no `Conf.Enabled`**, `ShouldShow = OverlaySwitch.Enabled && InGame || arranging` (:172-173). Layout targets `panel.<index>` (`LayoutIds.Panel(i)`, :244). Classic preview: none (page edits text; the HUD is not shown in the menu).

---
## 8. overlay.calibration

File `Features/Calibration/PageCalibration.cs:5-77` (`AppendTo` :6-61, history :62-75), `CalibrationSettings.cs`, `Calibration.cs`, `CalibrationPopupUI.cs` (318), `CalibrationPopup.cs`, `CalibrationDetail.cs`, `CalibrationFloatOffset.cs`, `CalibrationSong.cs`, `CalibrationTiming.cs`, `CalibrationTimingLogger.cs`. File `Calibration.json`. Feature has no Deps and no `Enabled` field (`Calibration.Enabled => MainCore.IsModEnabled`, Calibration.cs:10-14), no `FeatureMasters` row. H1 `SECTION_CALIBRATION` (F) via FlatSection (:11). All labels F; DESC_ keys F.

| # | control | id / label key (F): EN | tip | field | callback | visible |
|---|---|---|---|---|---|---|
| 1 | toggle :12-17 | `calibration_popup_on_death` / `CALIBRATION_POPUP_ON_DEATH`: Show Popup on Death | `DESC_CALIBRATION_POPUP_ON_DEATH` | `Conf.ShowPopupOnDeath` (dflt true) | Save | always |
| 2 | button sec :18-23 | `calibration_resetpos` / `CALIBRATION_RESETPOS`: Reset Popup Position | - | `CalibrationPopupUI.ResetPosition()` (`PopupOffsetX/Y`) | - | always |
| 3 | toggle :24-29 | `calibration_detailed_display` / `CALIBRATION_DETAILED_DISPLAY`: Detailed Calibration | `DESC_CALIBRATION_DETAILED_DISPLAY` | `DetailedDisplay` (dflt true) | Save | always |
| 4 | toggle :30-35 | `calibration_float_offset` / `CALIBRATION_FLOAT_OFFSET`: Decimal Offset | `DESC_CALIBRATION_FLOAT_OFFSET` | `FloatOffsetEnabled` | Save | always |
| H | :36 | `HEADING_CALIBRATION_SONG` (F): Calibration Song | | | | |
| 5 | slider :37-39 | `calibration_song_pitch` / `CALIBRATION_SONG_PITCH`: Pitch | - | `SongPitch` 1-500 step .5 fmt `0.#' %'` (dflt 100) | Save on release only | always |
| 6 | slider (int) :40-42 | `calibration_song_repeat` / `CALIBRATION_SONG_REPEAT`: Repeat Song | - | `SongRepeat` 0-20 step 1 `0 times` | Save | always |
| 7 | toggle :43-52 | `calibration_song_use_minimum` / `CALIBRATION_SONG_USE_MINIMUM`: Use Minimum Offset | `DESC_CALIBRATION_SONG_USE_MINIMUM` | `SongUseMinimum` | **`if(!v) SongMinimum = 0`**; Save | always |
| 8 | slider (int) :53-57 | `calibration_song_minimum` / `CALIBRATION_SONG_MINIMUM`: Minimum Value | - | `SongMinimum` 0-2000 step 10 `0 ms` | Save | `conf.SongUseMinimum` **at build time only** (toggle does not rebuild: stale until reopen) |
| H | :58 | `SECTION_CALIBRATION_TIMING_HISTORY` (F): Timing History | | | | |
| list | muted captions + rows :59-60,62-75 | `CALIBRATION_TIMING_CURRENT_MAP` Current Map, `CALIBRATION_TIMING_ALL_MAPS` All Maps (F); empty: `CALIBRATION_TIMING_NONE` No timings yet.; per entry newest first: muted text `Calibration.FormatMs(v) + "ms"` and a mini button `CALIBRATION_TIMING_APPLY` (F) "Apply" => `Calibration.SetOffsetMs(value)` | - | `CalibrationTimingLogger.RecentForCurrentMap()/RecentAll()` (snapshot at build; up to MaxTimingsPerMap 5 / MaxTimings 15) | writes game input offset | static snapshot |

Counts: 7 settings rows (+1 conditional) = 3 toggles + 1 toggle (min), sliders 3 (pitch, repeat, minimum), 1 button; 2 headings; history list (<=20 entries, 2 captions).
Non-form parts and decisions: (a) **Timing History**: dynamic list of value + Apply; as Facet it could be `Controls.Action(label=value "12.3ms", button "Apply")` rows rebuilt on demand, but data changes when runs end (page snapshot) so it needs a refresh hook; borderline. (b) The **popup flow** (not on the page): `CalibrationPopupUI` (`Show` on death :234, `Hide`, draggable in Reorganize :270-310) with Yes/No (`CALIBRATION_POPUP_YES/NO`, `CALIBRATION_POPUP_CHANGE_OFFSET` "Change input offset from {0}ms to {1}ms?"); (c) game calibration-screen patches: `CalibrationDetail` (writes stats into the game's `txtResults`; `CALIBRATION_DETAIL_STATS` "Avg {0}ms / Max {1}ms / Min {2}ms"), `CalibrationFloatOffset`, `CalibrationSong` (pitch/repeat/minimum), `CalibrationTiming(+Logger)`. All stay as they are; the page rows only set fields. Design rule: flows stay; the form rows are fine as a Facet card; history list optional; Edit layout row (`HasLayout("calibration")`) moves the popup.
On-screen: `CalibrationPopupUI` canvas `QuartzCalibrationPopupCanvas`, ScreenSpaceOverlay, sortingOrder **32760**, `pixelPerfect`, reference resolution `UICore.ReferenceResolution`, own `GraphicRaycaster` (always on), uGUI `Image` (sliced `Circle256P1024`), shown only on death (fade via CanvasGroup), `OnSceneUnloaded => Hide()` (:47-68). Drawn above Facet's whole band (Window 30000 / Popup 31000 / Modal 31500 / Tooltip 32000). Layout target `calibration` (`ReorganizeHandle.SetLayoutTarget`, CalibrationPopupUI.cs:168). Classic preview: none.

---
## 9. Overlay canvases, summary

| overlay | class (file) | canvas name | sortingOrder | text/graphics | font source | visible when |
|---|---|---|---|---|---|---|
| ProgressBar | `ProgressBarOverlay` (`ProgressBar.cs`) | QuartzProgressBarCanvas | 28755 | uGUI Image x3 | none | InGame |
| Judgement | `JudgementOverlay` | QuartzJudgementCanvas | 28756 | TMP | `FontManager.For("judgement")` | InGame |
| SongTitle | `SongTitleOverlay` | QuartzSongTitleCanvas | 28756 (same as Judgement) | TMP | `For("songtitle")` | InGame |
| Combo | `ComboOverlay` | QuartzComboCanvas | 28757 | TMP x2 + TMPTextShadow | `For("combo")` | InGame |
| KeyViewer | `KeyViewerOverlay` | QuartzKeyViewerCanvas | 28758 | Image, TMP, RawImage | `For("keyviewer")` | InGame, or always with `ShowOutsideGame` |
| Panels | `PanelsOverlay` | QuartzPanelsCanvas | 28760 | Image + TMP + image atlas | `For("panels")` | InGame (no Enabled flag) |
| Calibration popup | `CalibrationPopupUI` | QuartzCalibrationPopupCanvas | 32760 | Image + text | menu font | on death only |

Common: `UnityUtils.CreateOverlayCanvas(name, parent=MainCore.Root, order, out raycaster)` = Canvas ScreenSpaceOverlay + CanvasScaler ScaleWithScreenSize 1920x1080 match 0.5 + disabled GraphicRaycaster (`UI/Utility/UnityUtils.cs:24-37`); KeyViewer builds its own equivalent (`Lifecycle.cs:22-31`). `OverlayFontScope.Key` tags the canvas for the font manager (`Resource/OverlayFontScope.cs`). `GameStats.InGame` = `scrController.instance != null && gameworld && !paused` and not `scnEditor.inStrictlyEditingMode` (`Game/Stats/GameStats.cs:33-42`); per `/Users/preluminance/Coding/PrismMods/PrismLib/docs/game-knowledge.md:36-44` `gameworld` is false in `scnLevelSelect`/`scnSplash`, so these overlays do not show in menus/level select; they show in editor play mode; `UICore.IsArranging` forces them visible for the layout editor. Facet window band (sortingOrder 30000+) sits above 28755-28760, so overlays are hidden behind the new menu and the classic menu does not draw over them. None of these classic pages has an in-page live preview; Facet `Controls.Preview` exists if a preview is wanted (not required).

---
## 10. Row/line counts per page (summary)

| page | settings rows | headings/sections | conditional rows | non-form parts |
|---|---|---|---|---|
| general | 6 (master toggle, pop toggle, 2 dropdowns, slider, toggle) | 1 collapsible | none | none |
| keyviewer | 36 + font + 3 infos (tab name, tabub, css, js, tuning, ghost rain, anchor, resets) | 1 JS header | sync (Key Limiter present), dynamic JS plugin toggles | canvas editor, inspector, toolbar, tab strips, file strip |
| progressbar | 14 Modern / 8 Line (+3 per stop, max 8) | 2 headings | Style-dependent (Line vs Modern), gradient on/off | none (stop list dynamic) |
| combo | 32 (31 w/o XPerfect) | 4 headings | XPerfect row | none |
| judgement | 13 (12 w/o XPerfect) | 2 collapsibles + 2 headings | XPerfect row | none (judgement list does not exist on the page) |
| songtitle | 13 | 1 collapsible | none | none |
| panels | page 2 + per panel 20 (+ per stat up to ~9 colour rows, 4 image/fps rows) | per panel 4 headings | image/fps/bpm/ratio per stat | panel list, z-order drag, stat list, stat drag, picker, per-stat colour body, image picker |
| calibration | 7 (+1 conditional) | 2 headings | `calibration_song_minimum` | timing history list; popup + game-screen flows |

---
## 11. Lang keys and the feature-off problem

### 11.1 How unload works
- A feature registers each language JSON as a merge source `"feature <id> <resource>"` (`FeatureContext.RegisterTranslations`, `Features/FeatureContext.cs:118-134` -> `MainCore.Tr.Merge(json, source)`; the modules each call it for en-US, ko-KR, zh-CN: e.g. ComboModule.cs:6-7).
- On cleanup (feature off/unload) `FeatureContext.Cleanup` calls `MainCore.Tr.Forget("feature " + Id)` (`FeatureContext.cs:188`); `Translator.Forget(prefix)` only removes the remembered **sources** from `mergedSources` (`Localization/Translator.cs:266-272`). The merged strings remain in `translations` until the next `Translator.Load` (language change/reload) rebuilds the table from files and calls `ReapplyMerged()` with only the still-registered sources (`Translator.cs:73,83,141,145-152`). So a feature switched off keeps its English+Korean strings until the next language load, then its keys vanish: `Tr.Get(key, default)` returns the English default; `Tr.HasKeyForLanguage(key,"en-US")` turns false so `QuartzShell.Label(localeKey, title)` returns the English title (`QuartzShell.Pages.cs:36-37`).
- Keys a page header or stub needs while the feature may be OFF (all currently feature-local, therefore English after a language change in Korean/Chinese): the feature NameKey of each feature (shell tab label, stub header, tile names in Features/Home pages, `OffText` blocker name): `SECTION_KEY_VIEWER`, `SECTION_PROGRESS_BAR`, `SECTION_COMBO`, `SECTION_JUDGEMENT`, `SECTION_SONG_TITLE`, `SECTION_PANELS`, `SECTION_CALIBRATION` (each F in its own Lang), and `MODULE_OVERLAY_CORE` (F:Overlay; also the blocker name in "needs Overlay Core" for 6 dependants) plus `OVERLAY_GENERAL` (page tab, F:Overlay; the page vanishes when overlay is off but its stub tab uses `LocaleKey = handle.Info.NameKey` = MODULE_OVERLAY_CORE). Always-loaded C keys the stub uses: `FEATURE_OFF_HINT`, `FEATURE_OFF_NEEDS`, `FEATURES` (all C). Moved header description keys (like `FXRM_DESC` F) are only used while on. The Facet header for a moved page must use a key that survives off state or `QuartzShell.Label` fallback; fix = move those 8 NameKeys (+ `OVERLAY_GENERAL`) to `Resource/Export/Lang/*.json` (core) or register them from core.
- Feature NameKeys referenced in `[Feature(...)]` attributes: `OverlayModule.cs:3`, `KeyViewerModule.cs:4`, `ProgressBarModule.cs:3`, `ComboModule.cs:3`, `JudgementModule.cs:3`, `SongTitleModule.cs:3`, `PanelsModule.cs:3`, `CalibrationModule.cs:4`.

### 11.2 Where each page's keys live (F = feature-local, C = core)
Verified by script against the en-US files (resolution = `id.ToUpper`, `DESC_` + that).

| page | feature-local (F) | core (C) |
|---|---|---|
| overlay.general | all: OVERLAY_GENERAL, OVERLAY_ENABLED, DESC_OVERLAY_ENABLED, SECTION_POP_IN_ANIMATION, DESC_OVERLAY_POP, OVERLAY_POP_EDGE_LABEL + 5 `OVERLAY_POP_EDGE_*`, OVERLAY_POP_EASE_LABEL, OVERLAY_POP_SECONDS, OVERLAY_POP_EXIT, DESC_OVERLAY_POP_EXIT (+ MODULE_OVERLAY_CORE, unused OVERLAY_FPS_SMOOTH/DESC_ used by Panels, OVERLAY_REORGANIZE) | none |
| overlay.keyviewer | `KEYVIEWER_JS_TITLE`, `KEYVIEWER_JS_ENABLED`, `DESC_KEYVIEWER_JS_ENABLED`, `KEYVIEWER_JS_IMPORT`, `DESC_KEYVIEWER_JS_IMPORT`, `KEYVIEWER_JS_RELOAD`, `KEYVIEWER_JS_CLEAR`, `KEYVIEWER_ANCHOR_LABEL`, `KVI_TOOLBAR_HINT`, `SECTION_KEY_VIEWER` | all others: KEYVIEWER_SHOWOUTSIDE, KEYVIEWER_TABUB(_PERCENT/_SCALE/_IMAGE/_IMAGE_CLEAR/_IMAGE_DEFAULT/_IMAGE_MISSING/_RESETPOS), KEYVIEWER_SYNCLIMITER, KEYVIEWER_DM_* (css, note, reverse, counter, scale, offset, foot, speed, track, fade, delay, short threshold, key delay, independent input, min lit), KEYVIEWER_GHOSTRAIN*, KEYVIEWER_RESETPOS/RESETCOUNTS, KEYVIEWER_EDITOR_* (status, tab name, file/import/export, gaps `KEYVIEWER_DMGAP_*`, tabs), KEYVIEWER_STYLE_*, KEYVIEWER_FOOT_*, DESC_ for the C ones |
| overlay.progressbar | all `PROGRESSBAR_*`, `DESC_PROGRESSBAR_*`, `SECTION_PROGRESS_BAR` | `HEADING_SIZE`, `HEADING_COLOR` |
| overlay.combo | all `COMBO_*`, `SECTION_COMBO` (no DESC_COMBO_* anywhere) | `HEADING_LABEL`, `HEADING_COUNT`, `HEADING_ANIMATION`, `HEADING_COLOR` |
| overlay.judgement | `JUDGEMENT_ANCHOR_LABEL`, `JUDGEMENT_RESETPOS`, `SECTION_JUDGEMENT` | `JUDGEMENT_XPERFECT`, `DESC_JUDGEMENT_XPERFECT`, `JUDGEMENT_SIZE`, `_SPACING`, `JUDGEMENT_SHADOW_ENABLED/_X/_Y/_SOFTNESS/_COLOR`, `HEADING_LAYOUT`, `HEADING_SHADOW`, `SECTION_JUDGEMENT_POPUP_FONT`, `DESC_FONT_JUDGEMENT`, `FONT_JUDGEMENT_POPUP_SIZE`, `FONT_OVERLAY` (font row header) |
| overlay.songtitle | all `SONGTITLE_*`, `DESC_SONGTITLE_STRIP`, `SECTION_SONG_TITLE` | `FONT_OVERLAY` etc. (shared rows) |
| overlay.panels | all `PANEL_*`, `PANELS_CREATE`, `DESC_PANEL_*` (except `DESC_PANELS_CREATE` C), `PANEL_STAT_*`, `PANEL_CATEGORY_*`, `SECTION_PANELS`; `OVERLAY_FPS_SMOOTH` + `DESC_` (F:Overlay) | `DESC_PANELS_CREATE`, `HEADING_STATS`, `HEADING_APPEARANCE`, `HEADING_SHADOW`, `HEADING_ACTIONS`, `SETTING_SHORT`, `SWAP`, `DELETE_SHORT`, `CLOSE` |
| overlay.calibration | all `CALIBRATION_*`, `DESC_CALIBRATION_*`, `HEADING_CALIBRATION_SONG`, `SECTION_CALIBRATION`, `SECTION_CALIBRATION_TIMING_HISTORY` | none |
| shared (all overlay pages) | `<X>_ANCHOR_LABEL` per feature (F) | `ANCHOR_CLOSEST`, `ANCHOR_TOP_LEFT`..`ANCHOR_BOTTOM_RIGHT` (9), `FONT_OVERLAY`, `FONT_OVERLAY_GLOBAL`, `FONT_DEFAULT_OF`, `FEATURE_OFF_HINT`, `FEATURE_OFF_NEEDS`, `MENU_CLASSIC_PAGE`, `MENU_CLASSIC_OPEN`, `MENU_LAYOUT_HINT`, `MENU_EDIT_LAYOUT` |

Missing or fallback-only keys: DESC_COMBO_AUTO / _XPERFECT / _SOLIDCOLOR / _PERFECTCOLOR_ENABLED (English in code only); `COMBO_FONT_LABEL`, `<X>_FONT_LABEL` and `KEYVIEWER_FONT`/`COMBO_ANCHOR` without `_LABEL` do not exist (not needed); `FEATURE_PAGE_ENABLE`/`FEATURE_TURN_ON` ("Use this feature", "Turn On") not checked in Lang (classic only; the Facet header uses `Controls.PageHeader` and needs neither).
Facet side: `QuartzHost.Text(key, english)` and `QuartzHost.Host.Translate` translate; row labels are passed as the Lang key (FacetEffectRemover.cs uses raw keys: "FXRM_MODE_LABEL"); a key with no translation shows the key string, so every key used by a Facet row must exist in en-US (the strings in classic code like "Format — use {artist} and {title}" are NOT keys). Row `Id`s in FacetEffectRemover = the Lang key (uppercase).

---
## 12. Notes for the plan

1. Effect Remover reference: `FacetEffectRemover.cs` -> `Page(VisualElement)`; registered in `QuartzShell.Moved` (`QuartzShell.Pages.cs:16-21`). Overlay pages add `["overlay.general"] = ...` etc. The classic builders stay (hotkeys, search, classic open).
2. Page keys exactly: overlay.general, overlay.keyviewer, overlay.progressbar, overlay.combo, overlay.judgement, overlay.songtitle, overlay.panels, overlay.calibration.
3. Everything classic sets via Apply/Save has a public static on the overlay class; Facet rows should call the same (Apply before Save; save on release for sliders).
4. Dependents: moved page for a feature with Deps shows the stub (not the moved builder) when the feature or `overlay` is off.
5. Risky/uncertain: KeyViewer settings pane rows are inside the editor (search `SearchReveal`); toggle hotkeys keyed by classic ids; `PopSeconds` default mismatch (0.5 vs 1.0); judgement colours table comparison to game not verified; whether the Panels page can be partially moved (font + create) without a half-state is a design call.
