# Plan 20: delete Quartz's classic uGUI menu from every flavour

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (light run). Steps use `- [ ]`.

**Goal:** no classic menu code left in Quartz: no `QUARTZ_CLASSIC_UI`, no `<Compile Remove>` list, no classic files.

**Where it stands (2026-11-16, Quartz-facet `facet-preview` 5ff3745):**
- Mono ML and UMM already build without the classic menu. `Quartz.csproj` sets `QUARTZ_CLASSIC_UI` only for IL2CPP and
  `Flavor=KeyViewer`, and otherwise drops the classic files with a `<Compile Remove>` list.
- `UICore.Lean.cs` is the menu core of the lean builds.
- 47 shared `.cs` files carry `#if QUARTZ_CLASSIC_UI` blocks: every `*Module.cs`, FeatureService/Pages/Categories,
  NavRegistry, CorePages, UpdateToast, ToggleBinds, Reorganizer*, Addon*, ProfileManager.IO, OverlayAnchor/FontPicker,
  PrismBridge.Smooth, ShellRows and FacetSelfTest.
- The ML Release DLL went from 11,646,464 to 11,088,896 bytes.

**Repos:** Quartz-facet (Q) only. Facet and PrismLib untouched. No `.claude/` or CLAUDE.md edits. Commits follow
`agents/commits.md`, with no AI attribution.

## What IL2CPP and KeyViewer need first (blocking)

The classic menu is the only menu in both flavours: neither ships Facet, PrismLib or PrismLib.UI (`Quartz.csproj` empties
`FacetDll`/`PrismLibDll`/`PrismLibUiDll` for them). Deleting the menu needs one of these per flavour. The user decides which:

- **IL2CPP:** either (a) drop the IL2CPP flavour (the game is Mono on Unity 6; check whether any supported build still
  needs IL2CPP), or (b) make Facet run under IL2CPP (UI Toolkit runtime + Il2CppInterop; Facet is frozen, so this is
  Facet's own plan), or (c) ship IL2CPP with no menu: overlays only, settings edited in the JSON files.
  This Mac cannot build IL2CPP (missing UnityEngine refs), so the change needs a Windows or CI build.
- **KeyViewer flavour:** either (a) ship Facet + PrismLib(.UI) in it like the main build, so it gets the new menu with the
  key viewer page and `KeyLayoutEditor`, or (b) fold the flavour into the main build (Quartz with only Key Viewer on).
  Either way, `KvEditorDoor.Usable` stops returning false for the flavour, and the `#if !QUARTZ_KEYVIEWER` gates in
  FacetUi go.
- **Stubs:** `tools/gen-stubs.sh` builds the KeyViewer flavour only to keep the classic uGUI surface in `stubs/`. Drop that
  input once no flavour builds classic, then regenerate (`tools/gen-stubs.sh`, then `--check`).

## Settings and API only the classic menu used (decide keep, migrate or drop)

- `ExperimentalNewMenu` / `PRISM_NEW_MENU`.
- `Tooltip` (SHOW_TOOLTIP).
- `MiddleClickToDefault`.
- `ColorPickerHorizontal`.
- `PanelWidth`/`PanelHeight`/`PanelWidthFrac`/`PanelHeightFrac`, and the hold-hotkey size reset.
- `ReorganizePanelX`/`Y`, plus the reorganize hub and its undo.
- The `IsFirstRun` helper.
- Addon SDK: custom `RegisterTab` pages and `BuildSettingsUI`/`GenerateUI` cannot be drawn (the lean build shows
  `MENU_ADDON_PAGE_UNDRAWABLE`). Either give addons a Facet hook or announce the removal in the SDK notes.
- The update toast opens Settings at the top, not at the Updates section.
- Drop a setting by leaving the JSON field readable (old files must still load) and removing every writer and row.
  Delete Lang keys only when no code or test names them (`validate_i18n`).

## Order

- [ ] **1. Flavour decisions.** The user picks IL2CPP (a/b/c) and KeyViewer (a/b). Do this before any code.
- [ ] **2. KeyViewer flavour onto the new menu (or folded).** Ship the libraries and lift the `QUARTZ_KEYVIEWER` gates in
  FacetUi/KvEditorDoor. Its build then defines no `QUARTZ_CLASSIC_UI`. Checks: KV ML + UMM Release, KV stub build, and
  KV self-tests in game.
- [ ] **3. IL2CPP per decision.** Drop the configurations and their CI job, or remove the define for IL2CPP.
- [ ] **4. Delete the classic files.** Use `git rm` on every path in the csproj's `<Compile Remove>` list:
  - `UI/Factory/`, `UI/Generator/`, `UI/Objects/Impl/`, `UI/Objects/UIObject.cs`, `UI/Panes/`, `UI/Transition/`,
    `UI/Search/`, `UI/Home/HomeUI.cs`.
  - `UI/UICore.{cs,Bands,FirstRun,Power,Reorganize,Shell,Theme,Visibility}.cs` and `UI/MenuHandOff.cs`.
  - The listed `UI/Utility/*`.
  - `Features/**/Page*.cs`, and `Features/KeyViewer/Editor/**` except `KvProps.cs`.
  - The TUF `*View*`/`*UI.cs`/`TufDifficultyRangeBar.cs` files, and `Addons/AddonSettingsUI.cs`.
  - Then remove the ItemGroup and the define from the csproj, and drop the `#if !QUARTZ_CLASSIC_UI` guard in
    `UICore.Lean.cs` (rename it `UICore.cs` in the same commit).
- [ ] **5. Strip `#if QUARTZ_CLASSIC_UI` blocks** from the 47 shared files listed above. Delete each classic branch
  and keep the `#else` body. Go one area per commit (Features modules, Nav/UI, Addons/IO/Overlay/Prism), and build after
  each.
- [ ] **6. Dead code sweep.** Remove helpers that only the classic files used: the forwarders left by a0667fe in
  UI/Generator users, `QuartzShell.ClassicRows`/`IsClassic` remnants, `ClassicPx` in self-tests, `UICore.ReferenceResolution`
  if unused, and Lang keys `MENU_CLASSIC_*` if unused. Use `grep` plus the compiler; do not guess.
- [ ] **7. Settings from the list above.** Apply the user's keep/migrate/drop decision.
- [ ] **8. Stubs and docs.** Regenerate stubs without the KV input. Update `agents/project.md` (the UI system section
  describes the classic menu at length) and `quartz-guide` if it names classic files.

## Checks (each commit builds)

- Q: Debug ML, then Release ML / UMM / KeyViewer (ML + UMM). IL2CPP too if it stays and a machine can build it.
- CI stub builds: `stubs/Stubs.proj`, then Quartz with `-p:UseStubs=true` for ML, UMM and KeyViewer.
- `scripts/test.sh`, `check_conventions.py`, `tools/gen-stubs.sh --check`, `validate_i18n.py`.
- From PrismLib: `tools/check-bridge.sh` on the Release Quartz.dll, both normal and `NO_UI=1`.
- `grep -rn QUARTZ_CLASSIC_UI Quartz` returns nothing; report the ML Release DLL size before and after.
- In game, once at the end: back up `UserData/Quartz/Runtime`, then install Debug ML. Run `facet-selftest`, then
  `facet-pages-selftest`, then `prism-selftest` (one marker per launch), and then the same runs on the KV flavour build.
