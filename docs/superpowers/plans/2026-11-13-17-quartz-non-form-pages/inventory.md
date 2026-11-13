# Plan 17 inventory: Quartz's non-form pages, classic menu to Facet

Built from the classic code in `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`,
HEAD `67b4961`), then checked against recon section 6 (`kvport-quartz-remaining-pages.md`), whose errors section 0.4
lists. Paths are relative to `Quartz/` unless absolute. Where this inventory and the plan differ, the plan wins.

**Abbreviations**
- **C**: the key is in core `Resource/Export/Lang/{en-US,ko-KR,zh-CN}.json`.
- **T**: the key is in `Features/Tuf/Lang/{en-US,ko-KR,zh-CN}.json`.
- **P**: the key is in `Features/Panels/Lang/…`.
- **NEW**: no key exists; the plan adds it in en-US and ko-KR (section 0.3).
- **Do**: the action runs through `QuartzShell.Do("<name>", …)`, the one seam a self-test intercepts (plan Task 5).

Every key not marked NEW exists in en-US, ko-KR and zh-CN. A classic `id` becomes a key through
`GenerateUI.LocaleKeyFromId` (upper case; `panel<i>_x` strips the index to `PANEL_X`).

---

## 0. Cross-cutting

### 0.1 Pages and registration

| page key | category, order | title key | classic builder | new builder (plan 17) | frame |
|---|---|---|---|---|---|
| developer.main | developer, 10; shown when `Info.IsDev` (`UI/Nav/CorePages.cs:62`) | DEVELOPER (C) | `UI/Factory/Page/PageDeveloper.cs:12-92` | `UI/FacetUi/CorePages/DeveloperPage.cs` | `QuartzShell.Header` |
| profiles.main | profiles, 10 | PROFILES (C) | `PageProfiles.cs:20-277` | `CorePages/ProfilesPage.cs` | Header |
| import.main | import, 10 | IMPORT (C) | `PageImport.cs:23-201` | `CorePages/ImportPage.cs` | Header |
| addons.main | features, 90, separator before | ADDONS (C) | `PageAddons.cs:12-171` | `CorePages/AddonsPage.cs` | Header |
| addon.&lt;Id&gt;.&lt;TITLE&gt; (settings tab) | features, 100+ (`Addons/AddonContext.cs:156-170`) | `ADDON_<TITLE>` from the title | `Addons/AddonSettingsUI.cs:11` via `RegisterSettingsTab` | `CorePages/AddonForm.cs` | Header |
| addon.&lt;Id&gt;.top.&lt;TITLE&gt; (top-level settings tab) | its own category (`AddonContext.cs:179-216`) | as above | as above via `RegisterTopLevelSettingsTab` | `AddonForm.cs` | Header |
| addon.&lt;Id&gt;.… (custom `RegisterTab`/`RegisterTopLevelTab`) | as registered | as above | the addon's own `Action<Transform>` | stays classic: plan 14's `QuartzShell.ClassicCard` | — |
| overlay.panels | overlay | SECTION_PANELS (P) | `Features/Panels/PagePanels*.cs` (1088 lines) | `UI/FacetUi/OverlayPages/Panels.cs` (plan 11's, grown) | `ShellPage.Feature` |
| tuf.levels | tuf, 10, `OwnScroll` (`Features/Tuf/TufModule.cs:16-25`) | TUF_LEVELS (T) | `TufBrowserView*.cs` (986 lines) | `UI/FacetUi/TufPages/TufLevelsPage.cs` | `ShellPage.Feature` |
| tuf.packs | tuf, 20, `OwnScroll` | TUF_PACKS (T) | `TufPacksView*.cs` (687 lines) | `TufPages/TufPacksPage.cs` | `ShellPage.Feature` |
| credits.main | credits, 10 | CREDITS (C) | `PageCredits.cs` | none: off the new menu's rail; its text is the Settings page's Credits card | — |

### 0.2 Row Ids

- A row's Id is its classic Lang key (`LocaleKeyFromId(id)` where the classic row has an id).
- A row inside a list item is `<KEY>#<n>`, n the item's 1-based position (plan 16's rule).
- Card parts that are not search rows are named elements, not Ids: `tuf-card-<levelId>`, and inside it `tuf-action`,
  `tuf-delete`, `tuf-rollback`, `tuf-badge`, `tuf-chart-<n>`; `tuf-pack-<packId>`, `tuf-folder-<key>`, `tuf-back`.

### 0.3 Keys this plan adds

| key | file | en-US | ko-KR |
|---|---|---|---|
| SECTION_SEASONAL | C | Seasonal | 시즌 이벤트 |

zh-CN gets nothing (translator-owned). The Import mode dropdown takes `IMPORT_KV_MODE` as its label, so the
`IMPORT_MODE_LABEL` the critic proposed is not needed. Developer's status block stays English (dev-only, as classic).

### 0.4 Recon section 6, corrected

| recon | correction |
|---|---|
| 6.1 "infinite scroll (LoadMore)" in `.Actions.cs` | It is a per-frame poll in `TufBrowserView.cs:Update` (`max <= 0 \|\| y >= max - 400` while `HasMore && !LoadingMore && State == Ready`). |
| 6.1 "a YouTube thumbnail" | YouTube `mqdefault` or a Bilibili cover (`TufThumbnail.cs:4-8`), blurred 8 px, JPEG cached on disk at `<TufPath>/Thumbnails/<key>.jpg`, at most 300 textures in memory, oldest destroyed first (`TufPreviewCache.cs:36,274-281`). |
| 6.1 (not stated) | `TufPreviewCache.Pump` skips every frame while `GameStats.InGame && !UICore.IsOpen` (`TufPreviewCache.cs:92`): with only the new menu open in a level, thumbnails never decode. Plan Task 12 adds `FacetBridge.NewMenuVisible()` to that test. |
| 6.1 "modal dialog" | `TufRollbackDialog` is a uGUI overlay at sort order 32767 over the classic menu. `TufUnsavedDialog` appears only after `UICore.Dismiss()` closed both menus (`TufLevelLauncher.cs:116`), so it is not a menu page and stays as it is. |
| 6.1 (not stated) | Any failed launch, aborts included, reopens the classic menu with `UICore.Open(true)` (`TufLevelActionRunner.cs:179-183`) even when the launch came from the new menu. Plan Task 5 adds `UICore.Reopen()`. |
| 6.2 (not stated) | Pack sort and direction are session-only (`TufPackService.cs:82-90`, no save); level sort in Levels persists to `<TufPath>/Settings.json`. The pack level-sort direction chip is tinted when descending, the Levels one when ascending. |
| 6.3 | The reorder list is two lists: panels (header handle, `PagePanels.Helpers.cs:101-125`) and each panel's stats (`PagePanels.Drag.cs`). Delete Panel has no confirm (`PagePanels.Section.cs:331-340`). |
| 6.4 "Facet `Danger` for delete (it already confirms)" | Classic delete is an armed button: the first click turns it red with `PROFILE_DELETE_CONFIRM` ("Sure?"), with no timeout; the second deletes. There is no rename or duplicate. `Create` writes a default profile and **applies it** (`IO/ProfileManager.cs:81-94`). |
| 6.6 (not stated) | `AddonUpdateCheck.Check` (a web request) runs at page build (`PageAddons.cs:96`), so the search index's classic build reaches it too. The new page runs it only while attached; in a self-test run the plan's DEBUG `SelfTestDoor` holds it back. |
| 6.7 "no new Facet part is needed" | Two are: `Form` uses the label as the Id, but a row's Id must be the classic key `ADDON_<ID>_<MEMBER>` while its label falls back to English; and `Form`'s `Set` runs on every write, while a classic slider saves on release. Plan Task 4 adds `Field.Id`, `Field.Committed` and `Field.UndoDocument` (an undo after the addon unloaded must write nothing). The recon's "SPEC non-goals keep addon pages out" is superseded by "Calls made after review". |
| 6.10 "There are no Lang keys" | `DEVELOPER`, `DEV_SIM_UPDATE`, `DEV_CHECK`, `DEV_CLEAR_SKIP`, `DEV_REFRESH`, `DEV_APRIL_FOOLS`, `SECTION_UPDATER` and `SECTION_STATUS` exist (C). Only `SECTION_SEASONAL` is missing. The status text is English. |

### 0.5 Side effects and how the self-test keeps clear of them

| page | action | writes or starts | self-test |
|---|---|---|---|
| Developer | DEV_SIM_UPDATE | `UpdateService.SetDevSimulate` | Do, intercepted |
| Developer | DEV_CHECK | `UpdateService.Check()` (network) | Do, intercepted (never check for updates) |
| Developer | DEV_CLEAR_SKIP | `Conf.SkippedVersion = ""`, save | Do, intercepted |
| Developer | DEV_APRIL_FOOLS | the seasonal force flag | Do, intercepted |
| Profiles | PROFILE_ADD | `ProfileManager.Create` (writes a profile, then applies it), `UICore.Rebuild(true)` | Do, intercepted; the name checks before it run for real |
| Profiles | PROFILE_SELECT#n | `ProfileManager.Apply` (rewrites the root settings), rebuild | Do, intercepted |
| Profiles | PROFILE_DELETE#n | `ProfileManager.Delete` (removes a directory) | Do, intercepted; never a real profile |
| Profiles | PROFILE_EXPORT#n, PROFILE_IMPORT, PROFILE_OPEN_FOLDER | file dialogs, Finder | Do, intercepted |
| Profiles | PROFILE_RECALIBRATE | rescales every overlay, writes `CalibWidth/Height` | Do, intercepted |
| Profiles | PRESET_APPLY#n | `ProfileManager.ApplyPreset` | Do, intercepted |
| Import | IMPORT_DO#n, IMPORT_PROFILE#n | `FeatureImport.EnsureForKind` (feature switches), `SettingsImporter.Import*` | Do, intercepted |
| Addons | ADDON_&lt;UNIT&gt; toggle | `AddonService.SetAddonEnabled` (load or unload) | Do, intercepted |
| Addons | ADDONS_ADD, ADDONS_RELOAD, ADDONS_OPEN_FOLDER, ADDONS_REMOVE#n, actions, update link | file dialog, reload, Finder, delete, URL | Do, intercepted |
| Addons | update check (classic at build, new page while attached) | `AddonUpdateCheck.Check` (network) | held back by `SelfTestDoor` for the whole run; the new page's call also goes through Do |
| Addon tab | any row | the addon's `SaveSettings` (its settings file); ReloadRequired reloads every addon | a DEBUG fixture tab whose save counts calls; reload through Do |
| Panels | PANELS_CREATE, PANEL_DELETE#n | `Conf.Panels`, `PanelsOverlay.Save/Rebuild` | real, on a panel the test created, then removed; md5 equal after |
| Panels | PANEL_IMAGE_CHOOSE#n, PANEL_IMAGE_FOLDER#n | file dialog, Finder | Do, intercepted |
| TUF | sort, direction, filters, grid | `<TufPath>/Settings.json` | real, each put back; md5 equal after |
| TUF | search, Refresh, scroll-end, pack list, pack levels | API fetches | the DEBUG `SelfTestDoor` serves fixtures for the whole run (empty pages by default); any request method still reached throws and is counted |
| TUF | Installed chip | `ToggleInstalled` then `LoadInstalled` (prunes and adopts into `Installed.json`, may fetch level info) | Do, intercepted |
| TUF | daily update check (`EnsureLoaded` then `AutoCheckUpdates`) | network, `LastUpdateCheckUtc` in Settings.json | held back by `SelfTestDoor.NoAutoCheck` for the whole run |
| TUF | card action, delete, rollback restore, update badge, Updates, chart row, offline switch | downloads, installs, launches, deletes, restores | Do, intercepted |
| TUF | thumbnails | network, `<TufPath>/Thumbnails/*.jpg` | `TufPreviewCache.Request` asks the door's `Preview` hook for JPEG bytes and feeds the real decode, blur, upload and eviction; no download and no disk |

### 0.6 Async loads, caches and subscriptions

| page | classic, at build | new page |
|---|---|---|
| tuf.levels | `service.Changed += Rebuild`, `service.EnsureLoaded()` (first fetch and `AutoCheckUpdates`), `TufPreviewGroup` subscribes `TufPreviewCache.Changed` | all three in `Ui.WhileAttached`; nothing at build |
| tuf.packs | `service.Changed += Rebuild`, `EnsureLoaded()` | the same, while attached |
| addons.main | `AddonUpdateCheck.Check` per loaded addon | while attached, through Do |
| developer | `UpdateService.OnChanged += RefreshStatus`, once per session (static `hooked`) | the status follows `OnChanged` while attached (`Ui.WhileAttached`) |
| profiles, import | none (reads only) | the page holds its lists, re-read on attach and after actions |
| overlay.panels | none | none |

---

## 1. Developer (`PageDeveloper.cs`)

| id | key | control | action |
|---|---|---|---|
| (header) | DEVELOPER | heading | — |
| (collapsible "Updater", open) | SECTION_UPDATER | section | — |
| dev_sim_update | DEV_SIM_UPDATE | toggle, value `UpdateService` simulate flag | `UpdateService.SetDevSimulate(v)` |
| dev_check | DEV_CHECK | button "Run Update Check" | `UpdateService.Check()` |
| dev_clear_skip | DEV_CLEAR_SKIP | button "Clear Skipped Version" | `Conf.SkippedVersion = ""`, save, refresh status |
| dev_refresh | DEV_REFRESH | button "Refresh Status" | refresh status |
| (collapsible "Seasonal", open) | SECTION_SEASONAL (NEW) | section | — |
| dev_april_fools | DEV_APRIL_FOOLS | toggle "Force April Fools" | sets the seasonal force flag (`PageDeveloper.cs:47-58`) |
| (collapsible "Status", open) | SECTION_STATUS | section | — |
| — | — | multi-line English status (`PageDeveloper.cs:61-90`: channel, current, available or "none", skipped, simulate) | read at build and on Refresh |

New page: three `Controls.Section`s (Open; classic's stored collapsible state is not carried), the status as one
`Controls.Info` (wrapped, read on build, on Refresh and on `UpdateService.OnChanged` while attached). Shown only where
the classic page is (`Info.IsDev`); the builder is registered regardless, so `ThrowawayBuilds` covers it.

## 2. Profiles (`PageProfiles.cs`)

| id | key | control | action / notes |
|---|---|---|---|
| (header) | PROFILES | heading | — |
| — | PROFILE_HINT | muted wrapped text | — |
| profile_name | PROFILE_NAME (placeholder) | text input, 32 characters, session-local `pendingName` | none until Add |
| profile_add | PROFILE_ADD | button, tip DESC_PROFILE_ADD | `Sanitize`; empty or invalid: status PROFILE_STATUS_NAME_INVALID; `Exists`: PROFILE_STATUS_NAME_TAKEN; else clear `pendingName`, the input and the status, then next pump `Create` then `UICore.Rebuild(true)`, failure PROFILE_STATUS_CREATE_FAILED |
| profile_import | PROFILE_IMPORT | button, tip DESC_PROFILE_IMPORT | `FileDialog.PickFile([.. ImportExtensions, "json"], PROFILE_IMPORT_TITLE)`; `Import(path)`; PROFILE_STATUS_IMPORT_FAILED / PROFILE_STATUS_IMPORTED "{0}" |
| profile_open_folder | PROFILE_OPEN_FOLDER | button | create `ProfilesPath`, `FileDialog.Reveal` |
| profile_recalibrate | PROFILE_RECALIBRATE | secondary button, tip DESC_PROFILE_RECALIBRATE | `RecalibrateDisplay` (`:95-107`); status PROFILE_RECALIBRATED |
| (header) | PRESETS | heading, only when `ListPresets()` is non-empty | — |
| preset_apply (per preset) | label `Localize("PRESET_" + name.ToUpperInvariant(), name)` (only some presets have a key; the rest show the folder name); PRESET_APPLY button | row | `ApplyPreset(path)` then rebuild; PROFILE_STATUS_PRESET_FAILED |
| — | — | status line (muted), after the Presets card | the last status text; cleared by a delete |
| — (per profile, `List()` order) | name label; active row tinted | row | — |
| profile_select | PROFILE_SELECT#n | button, hidden on the active row | blocked at once; next pump `Apply(name)`, then `UICore.Rebuild(true)`, else the list rebuilds |
| profile_export | PROFILE_EXPORT#n | secondary button | `FileDialog.SaveFile("<name>.<EXPORT_EXTENSION>", …, PROFILE_EXPORT_TITLE)`; adds `.<EXPORT_EXTENSION>` unless the path ends in `.<EXPORT_EXTENSION>`, `.<LEGACY_EXTENSION>` or `.json`; PROFILE_STATUS_EXPORTED "{0}" / PROFILE_STATUS_EXPORT_FAILED |
| profile_delete | PROFILE_DELETE#n | secondary button, hidden on the active row | first click: label PROFILE_DELETE_CONFIRM, red, no timeout; second: `Delete(name)`, status cleared, list rebuilt |

**KeyViewerLayout.json.** `KvStore.LayoutPath` is `RootPath/KeyViewerLayout.json` (`Features/KeyViewer/Layout/KvStore.cs`).
`CaptureTo` copies every `RootPath/*.json` except `PlayCount`, `Profiles`, `CalibrationTimings`, `FAQ` and `Features`
(`IO/ProfileManager.cs:21-28`, `ProfileManager.IO.cs:53-61`), so every profile capture carries it and `Apply`
restores it. A new profile starts from `DefaultProfileFiles` (the carried config keys only), so its key viewer starts
from defaults, as classic. No sibling file is needed; that is Topaz's scheme, not Quartz's.

## 3. Import (`PageImport.cs`)

| id | key | control | action / notes |
|---|---|---|---|
| (header) | IMPORT_HEADER | heading | — |
| — | IMPORT_HINT | muted wrapped text | — |
| import_rescan | IMPORT_RESCAN | secondary button, tip DESC_IMPORT_RESCAN | rebuild the list (`GetAvailableOptions`, `GetAllInstalledMods`) |
| — | — | status line | last result |
| — | IMPORT_NONE | muted text, when no option and no incompatible mod | — |
| per option (`option.Label`; compatible options, then incompatible mods, each sorted by `Label` with `OrdinalIgnoreCase`, `PageImport.cs:83-84`) | IMPORT_DO#n, IMPORT_PROFILE#n | buttons, tips DESC_IMPORT_DO, DESC_IMPORT_PROFILE | `RunImport(option, false/true)`: `FeatureImport.EnsureForKind` first (status IMPORT_ENABLING, run next pump); results IMPORT_FAIL "{0}", IMPORT_PROFILE_OK "{0} {1} {2}", IMPORT_OK "{0} {1}", IMPORT_OK_NONE "{0}" |
| per option with a KeyViewer payload (`HasKeyViewerPayload`) | IMPORT_KV_MODE | muted heading, then dropdown `import_mode_<OptionId>`: IMPORT_MODE_REPLACE_ALL / _REPLACE_CERTAIN / _KEEP_OLD, default Replace all | session-static `modes[OptionId]`, list rebuilds |
| ReplaceCertain only | IMPORT_PART_KEYS / _LABELS / _COLORS / _RAIN / _POSITION, each #n | toggles, default all on | session-static `parts[OptionId]` flags |
| per incompatible installed mod | IMPORT_NOT_COMPATIBLE | name + muted tag | — |

New page: the dropdown's label is `IMPORT_KV_MODE`, Id `IMPORT_KV_MODE#n` (no separate heading). The mode and part
choices are the new page's own session state, as classic's are its own; neither persists.

## 4. Addons

### 4.1 addons.main (`PageAddons.cs`)

| id | key | control | action |
|---|---|---|---|
| (header) | ADDONS | heading | — |
| — | ADDONS_HINT | muted text | — |
| addons_add | ADDONS_ADD | button, tip DESC_ADDONS_ADD | `PickFile(ImportExtensions, ADDONS_ADD_TITLE)`, `ImportAddon(path)` |
| addons_reload | ADDONS_RELOAD | button, tip DESC_ADDONS_RELOAD | next pump `AddonService.Reload` |
| addons_open_folder | ADDONS_OPEN_FOLDER | button, tip DESC_ADDONS_OPEN_FOLDER | `OpenAddonsFolder` |
| — | ADDONS_EMPTY | muted text when `Addons.Count == 0` | — |
| per handle: `addon_<UnitId>` | `ADDON_<UNITID>`, label `h.Name` | toggle | `SetAddonEnabled(h, v)` |
| per handle | — | status: error (Danger, tip the error ≤ 900 chars), ADDONS_STATUS_DISABLED, or `v{Version}[ · author] · {file}` | — |
| per loaded handle | ADDONS_UPDATE_AVAILABLE "{0}" | appended to the status after `AddonUpdateCheck.Check`; click opens `result.Url` | network |
| per handle, no error, `NeedsRestart` | ADDONS_RESTART_REQUIRED | warning text | — |
| per `Context.Actions` | the action's label | buttons, three per row | `run` |
| addons_remove | ADDONS_REMOVE#n | armed button: ADDONS_REMOVE_CONFIRM, tip DESC_ADDONS_REMOVE | `RemoveAddon(h)` |

### 4.2 Settings tabs (`AddonSettingsUI.cs`)

Members: public instance fields, then read-write non-indexed properties, minus `[Ignore]`, in metadata order. Row id
`addon_<ctx.Id>_<Member>`, key `LocaleKeyFromId(id)`; label `[Name]` or `SplitPascal(member)`; tip
`DESC_<key>` with `[Desc]`; `[Section(title)]` puts a header `<id>_section` before the member, labelled through
`LocalizeById` (key `LocaleKeyFromId("<id>_section")`, the title as fallback). Enum option labels are
`SplitPascal(value.ToString())`. Only int, float and double count as numbers.

| member type | classic control | commit | new control |
|---|---|---|---|
| bool | toggle | per change | `FieldKind.Bool` |
| enum | dropdown over `Enum.GetValues` | per change | `Dropdown` over the names |
| string with `[Choices]` | dropdown over the values | per change | `Dropdown` |
| int/float/double with `[Slider(min,max,step)]` | slider; int rounds, else snaps to step | `Set` per frame, save and reload on release | `Float`/`Int` slider, `Field.Committed` saves |
| int/float/double, nullable or not, no slider | text input, invariant culture; empty sets null when nullable; bad text reverts | on complete | `Text` with the same parse (`AddonFieldRules.ParseNumber`) |
| string | text input | on complete | `Text` |
| UnityEngine.Color | colour picker | `Set` per change; save and reload on release (`onComplete` = `Commit`) | `Colour`, `Field.Committed` saves |
| Dictionary&lt;string,string&gt; | label row + `DictRows` | per edit | a label row and a `Controls.Repeat` of key/value rows with add and remove |
| List&lt;KeyValuePair&lt;string,string&gt;&gt; | as above | per edit | as above |
| anything else (long, `bool?`, a nullable enum, …) | nothing; logs "settings member '<name>': type <T> has no auto UI — add [Ignore] or build it with RegisterTab" | — | nothing (`Unsupported`), the same warning |

`[ReloadRequired]`: after the save, `MainThread.Enqueue(AddonService.Reload)`, once per commit.

## 5. Panels (`PagePanels*.cs`)

Page level: heading SECTION_PANELS; font dropdown `panels_font`; PANELS_CREATE (tip DESC_PANELS_CREATE) adds a panel and
rebuilds; PANEL_NO_PANELS when empty; PANEL_TOO_MANY "{0}" past `PanelSoftCap`. Plan 11's page already draws the font,
create and count rows.

Per panel (collapsible, title = `panel.Name`, starts closed; `idp = "panel<i>"`):

| id | key | control | live / save |
|---|---|---|---|
| (header handle) | DESC_PANEL_LAYER tip | drag handle reorders panels | on drop: `Conf.Panels` reordered, `Save`, `Rebuild` |
| panel<i>_name | PANEL_NAME | text, 24 characters, tip DESC_PANEL_NAME | on complete: name (blank saves as "Panel"), section title, `Save` |
| — | HEADING_STATS | heading | — |
| stat rows | `PANEL_STAT_<ID>` label; SWAP, DELETE_SHORT buttons | drag handle reorders stats; Swap; X removes; tap expands colour settings | each: `Save`, `Apply` |
| text / image stat | PANEL_TEXT_PLACEHOLDER / PANEL_IMAGE_PLACEHOLDER | text field | on complete |
| image stat | PANEL_IMAGE_CHOOSE, PANEL_IMAGE_FOLDER, PANEL_IMAGE_SIZE | pick file, reveal folder, size slider | Do for the first two |
| fps stat | OVERLAY_FPS_SMOOTH | slider 0–2 s, 0.05, `MainCore.Conf.FpsRefreshInterval` | `RequestSave` |
| stat colour | PANEL_STATCOLOR_ON, _MAXBPM, _POS, _COLOR, _ADD, _PERFECT, _PERFECTCOLOR | toggle, sliders, colour points, add point | `Save` |
| panel<i>_addstat | PANEL_ADDSTAT (label flips to CLOSE) | opens the stat picker, grouped by `PANEL_CATEGORY_<CAT>`; PANEL_ALL_STATS_ADDED | pick: add, `Save` |
| panel<i>_clearstats | PANEL_CLEARSTATS | button | clear, `Save` |
| — | PANEL_NO_STATS | muted | — |
| — | HEADING_APPEARANCE | heading | — |
| panel<i>_anchor | anchor dropdown + Closest | `OverlayAnchors.Dropdown` | `SetAnchor`; Closest saves |
| panel<i>_prefix | PANEL_PREFIX, tip DESC_PANEL_PREFIX | text, 32 characters | on complete, `Save` |
| panel<i>_separator | PANEL_SEPARATOR | text, 8 characters | on complete, `Save` |
| panel<i>_fontsize | PANEL_FONTSIZE | slider 12–48, round | per frame `Apply`, release `Save` |
| panel<i>_linespacing | PANEL_LINESPACING | slider −50–50, step 0.5 | per frame `Apply`, release `Save` |
| panel<i>_decimals | PANEL_DECIMALS | slider 0–6, int | per frame sets `panel.Decimals` (no `Apply`), release `Save` |
| panel<i>_textcolor | PANEL_TEXTCOLOR | colour | per frame `Apply`, end `Save` |
| panel<i>_background | PANEL_BACKGROUND | toggle | `Apply`, `Save` |
| panel<i>_bgcolor | PANEL_BGCOLOR, tip DESC_PANEL_BGCOLOR | colour | as text colour |
| panel<i>_localizestats | PANEL_LOCALIZESTATS, tip DESC_PANEL_LOCALIZESTATS | toggle | `Apply`, `Save` |
| — | HEADING_SHADOW | heading | — |
| panel<i>_textshadow | PANEL_TEXTSHADOW | toggle | `Apply`, `Save` |
| panel<i>_shadow_x/_y/_softness | PANEL_SHADOW_X/_Y/_SOFTNESS | sliders ±20 / 0–20, 0.1, "0.0 px" | per frame `Apply`, release `Save` |
| panel<i>_shadow_color | PANEL_SHADOW_COLOR | colour | as text colour |
| — | HEADING_ACTIONS | heading | — |
| panel<i>_resetpos | PANEL_RESETPOS | button | `ResetPosition(panel)` |
| panel<i>_delete | PANEL_DELETE | button, no confirm | remove, `Save`, `Rebuild` |

The exact labels, defaults and tips are at `PagePanels.Section.cs:26-343`, `.Stats.cs`, `.StatColorSettings.cs`; the
page task copies them from there. Every key above that is not in P is already used by the classic page through
`LocaleKeyFromId`, so it resolves wherever classic's does.

## 6. TUF Levels (`TufBrowserView*.cs`, `TufService*.cs`)

### 6.1 Filters

| classic | key | service call | persists |
|---|---|---|---|
| search field, 128 chars, single line | TUF_SEARCH_PLACEHOLDER | `SetQuery(text)` per keystroke; the service debounces 300 ms | no |
| Refresh chip | TUF_REFRESH | `Refresh()` | — |
| sort chips Recent / Difficulty / Clears / Likes | TUF_SORT_RECENT, _DIFFICULTY, _CLEARS, _LIKES | `SetSort(s)` | Settings.json |
| direction chip ↑/↓, active when ascending | — | `ToggleAscending()` | Settings.json |
| Installed chip, tip DESC_TUF_INSTALLED | TUF_INSTALLED | disarm delete, `ToggleInstalled()` | no |
| Updates chip, tip DESC_TUF_CHECK_UPDATES | TUF_CHECK_UPDATES / TUF_CHECKING_UPDATES "{0}/{1}" / TUF_UPDATE_ALL "{0}" | `UpdatesAvailable > 0 ? UpdateAll() : CheckUpdates()` | Installed.json |
| grid chip (icon), tip DESC_TUF_GRID_VIEW | — | `SetGridView(!GridView)` | Settings.json |
| Special drop-left, tip TUF_SPECIAL | TUF_SPECIAL; TUF_SPECIAL_UNRANKED, _CENSORED, _IMPOSSIBLE (tips: the raw names) | `ToggleSpecialDifficulty(name)` | Settings.json |
| difficulty range (gradient, ranked names, commit on release) | TUF_DIFFICULTY_FILTER; value "min  —  max" | `SetDifficultyRange(min, max)` | Settings.json |
| Quantum chip; quantum range (compact names) shown when on | TUF_QUANTUM | on: `SetQuantumRange`; off: `ClearQuantum()` | Settings.json |

### 6.2 List states (`TufBrowserView.Cards.cs:19-56`, `.Widgets.cs`)

| state | shows |
|---|---|
| Loading | spinner + TUF_LOADING |
| Error, no levels, offline, not Installed | TUF_OFFLINE + error; TUF_OFFLINE_SWITCH "{0}" (installed > 0, accent) or TUF_OFFLINE_SWITCH_EMPTY → `ShowInstalledLevels()`; TUF_RETRY → `Refresh()` |
| Error, no levels, otherwise | TUF_API_ERROR + error, click retries |
| Empty | TUF_EMPTY, or in Installed: TUF_INSTALLED_EMPTY (no query) / TUF_INSTALLED_NO_MATCH |
| Ready | cards; then: more and loading: spinner TUF_LOADING; more and error: TUF_RETRY → `LoadMore()`; no more: Installed footer (TUF_INSTALLED_COUNT "{0}", `TufDiskSpace.Describe(LibraryBytes)`, TUF_UPDATES_READY "{0}") or TUF_END |

Timeout errors read TUF_TIMEOUT. Scroll-end: `LoadMore()` within 400 px of the end, or when the content does not fill
the viewport.

### 6.3 Card (list 94 px; grid 176 px, columns `clamp(floor((w + 8) / (268 + 8)), 1, 6)`)

- Thumbnail behind everything (when `ShowPreviews`), 50% black scrim, fades in over 0.28 s.
- Difficulty rail: `DifficultyColor` (white when unparseable). `#<id>` at 48% white. Difficulty name in the rail colour
  with a white outline.
- Badge (installed only): TUF_UPDATE_CHECKING / TUF_UPDATE_AVAILABLE / TUF_UPDATE_CURRENT / TUF_UPDATE_RUNNING /
  TUF_INSTALLED. Clickable unless launching or checking/updating: Available → `UpdateLevel`, else `CheckUpdate`.
  Tip DESC_TUF_UPDATE_BADGE.
- Song, or TUF_UNKNOWN_LEVEL + " #<id>". List meta: `Artist · Creator · ✓ clears ♥ likes[ · size]`, or
  TUF_INSTALLED_UNKNOWN[ · size]. Grid: credits line, stats line when known.
- Action button: label by state (table 6.4); enabled when actionable and not launching; click `Act(level)`. Tip
  DESC_TUF_QUEUED when queued; the error (≤ 900 chars) when set.
- Delete (installed): first click arms for 4 s (red), second `DeleteInstalled`; disabled while busy; tip
  DESC_TUF_DELETE. Installed, Updates and the offline switch disarm it.
- Rollback (installed with snapshots): opens the rollback list; disabled while busy; tip DESC_TUF_ROLLBACK.
- Chart chooser (state ChooseChart): one row per chart, "▶  <path relative to ChartsRoot>", click `LaunchChart`;
  rows fade in 35 ms apart. In grid mode they follow the grid row.

`installed` = `InstallFolder != null` and state not Downloading, Extracting or Loading.

### 6.4 Action labels (`TufBrowserView.Actions.cs:132-150`)

| state | label | actionable |
|---|---|---|
| Downloading, progress < 0 | TUF_DOWNLOADING | no |
| Downloading | TUF_DOWNLOADING_PROGRESS "{0}" (0–100) | no |
| Extracting | TUF_EXTRACTING | no |
| Loading | TUF_LOADING_LEVEL | no |
| Load | TUF_LOAD | yes |
| Retry | TUF_RETRY | yes |
| Unavailable | `TufMainLevel.Resolve`: Play → TUF_PLAY, BuyDlc → TUF_BUY_DLC, else TUF_UNAVAILABLE | Play/BuyDlc only |
| ChooseChart | TUF_CANCEL | yes |
| Queued | TUF_QUEUED "{0}" (queue position) | yes (dequeues) |
| otherwise | TUF_DOWNLOAD | yes |

### 6.5 Rollback list (`TufRollbackDialog.cs`)

Title TUF_ROLLBACK_TITLE over "song  ·  #id"; one row per snapshot: `Describe(snapshot)` (local time, size,
TUF_ROLLBACK_UNIX + stamp) and TUF_ROLLBACK_RESTORE → `RestoreSnapshot(level, stamp)`; TUF_ROLLBACK_CANCEL. No
snapshots: `RefreshSnapshotCounts()` and rebuild instead.

### 6.6 Launch and dismissal

`Act` → cached chart: one chart launches, several enter ChooseChart. Launch: `QuizGate.GateChart`, then
`TufLevelLauncher.Launch`, which calls `UICore.Dismiss()` on success (both menus close) and, with unsaved editor
changes, dismisses first and shows `TufUnsavedDialog` (Save / Discard / Cancel). Base-game levels:
`TufMainLevel.Launch(code)` then `UICore.Dismiss()`. Any failure, aborts included: `UICore.Open(true)` (plan: `Reopen()`, which does nothing while a menu still shows, as
after the launcher's early failures, which come before any `Dismiss`). The quiz overlay also calls `UICore.Dismiss()`
(`QuizOverlay.cs:47`), so a second `Dismiss` with nothing open must keep the first's target.

## 7. TUF Packs (`TufPacksView*.cs`, `TufPackService.cs`)

- List view: search TUF_PACK_SEARCH_PLACEHOLDER (`SetQuery`), TUF_REFRESH (`RefreshPacks`), sort chips TUF_SORT_RECENT /
  TUF_PACK_SORT_NAME / TUF_PACK_SORT_LEVELS (`SetSort`, not saved), direction (`ToggleAscending`, not saved).
- States: TUF_PACK_LOADING; offline: TUF_OFFLINE + switch (→ `TufService.ShowInstalledLevels()` and the Levels page)
  + TUF_RETRY (`RefreshPacks`); error TUF_PACK_API_ERROR; empty TUF_PACK_EMPTY; footer TUF_END / loading / TUF_RETRY
  (`LoadMore`). Scroll-end only in the list view.
- Pack card (88 px): thumbnail `ForPack(IconUrl, FirstLevelId)` keyed `pack-<id>`; name; TUF_PACK_LEVEL_COUNT "{0}"
  · owner · ♥ favourites[ · preview names]. Click `OpenPack(pack)`.
- Detail view: back row "←", pack name, level count → `ClosePack()`. States TUF_PACK_LOADING_LEVELS, offline (retry
  `RetryPackLevels`), TUF_PACK_LEVELS_ERROR, TUF_PACK_NO_LEVELS. Level sort row: TUF_PACK_SORT_ORDER /
  TUF_SORT_DIFFICULTY / TUF_SORT_CLEARS (`SetLevelSort`) and direction (`ToggleLevelAscending`); sorting reorders levels
  only, folders keep their slots.
- Folder rows: indent 26 px per depth, arrow, name, TUF_PACK_LEVEL_COUNT; click toggles; the expanded set clears when
  another pack opens.
- Level cards: as Levels' list card without badge, delete or rollback; the song shows as given. Thumbnail
  `TufPreviewSource.Video(level.VideoLink)` keyed by the level id (`TufPacksView.Rows.cs:130`), as Levels'. Chart chooser
  as Levels.
- Opening a pack scrolls to the top; going back restores the list's scroll. The switch slides 48 px and fades 0.2 s.

## 8. What stays classic, and why

| page | reason |
|---|---|
| credits.main | Off the new menu's rail; its content is the Settings page's Credits card (plan 10). Not in G4's list. |
| custom addon pages (`RegisterTab`, `RegisterTopLevelTab`) | "Calls made after review" › "Pages and order": they keep a card linking to the classic menu, no SDK change. |
| `addon.selftest.classic` (DEBUG, self-test runs only) | The fixture that stands in for a custom addon page in the hand-off checks; the custom addon page rule above covers it (owner `selftest`, no settings-tab record). |
