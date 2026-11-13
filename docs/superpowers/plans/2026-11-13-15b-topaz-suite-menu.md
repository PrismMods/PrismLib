# Topaz on the suite menu, part B: the suite menu, the key viewer editor and the switcher (plan 15B) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Topaz's menu becomes the suite window Quartz uses, through a `TopazSuite` adapter over plan 14's `SuiteShell`. It has:
- the sidebar and its three modes, tabs, search and cards;
- the hub on Alt+T;
- the Settings-page conventions, scroll speed and smooth scrolling;
- undo/redo in the title bar;
- the pinned master switch.

Every page of the uGUI panel moves with exact parity: Overlay, Key Viewer, Input, Game UI, Appearance and Misc. `UI/Prism/PrismMenu.cs` is folded in and deleted.

Topaz's Key Viewer page is plan 13's editor frame and switcher over a Topaz model adapter mirrored from Quartz's (GPL-3.0 to GPL-3.0), with Topaz's parity items:
- "Rebind key", including mouse buttons, and "Rebind keys in order";
- Insert › Key arms a capture;
- the import picker opens in the `DmNote` folder and splits foot keys;
- a Positions drag writes the new placement;
- the switcher has a Hands "Hidden" card.

The uGUI panel stays as the fallback and behind a classic-menu link.

This is part B of plan 15. It needs everything part A (`2026-11-13-15-topaz-suite-menu.md` in this folder) produces: the SDK project, the mirrored runtime and shim, the migrated model, the self-test harness, the offline tests and `rig-topaz.sh`. The row inventory both parts use is `2026-11-13-15-topaz-suite-menu/inventory.md`.

**Architecture:**
- **One door.** `TopazSuiteDoor` is the only Topaz class that callers outside the suite code reach for the new menu.
  - Its signatures name no PrismLib.UI or Facet type, and every body that touches one is a NoInlining `…Impl` in a try/catch.
  - Its first `Usable` read probes `typeof(SuiteShell)`, `typeof(KeyLayoutEditor<>)`, `typeof(KeyLayoutSwitcher<>)` and `typeof(KeyLayoutHiding)`. When the probe fails, because PrismLib.UI is missing or older, or Facet 0.2 is absent, Alt+T opens the uGUI panel as today, with one log line.
  - The shell is held as `object` wherever a field's type could load early.
- **The adapter.** `TopazSuite : SuiteAdapter` names the categories, builds pages from `UI/Suite/Pages/*.cs`, and supplies the hub buttons, the master switch and the layout-editor round trip.
  - Its Facet host, `TopazHost`, translates an id or English string in this order: a Quartz Lang key the mirror carries (`KvText`), then Topaz's English-keyed `Loc`.
  - Shell ids (`suite.*`) and editor ids (`kle.*`) reach `Loc` as their English, because the adapter's `Key(id, english)` and the model's `Label(id, english)` return the English.
- **Pages are inventory-driven.** Each row of the inventory gets one Facet control:
  - same English label;
  - same range, step and format as the uGUI call at the inventory's line;
  - the same live apply, through `TopazSuite.Apply()`, which is `UICore.OnSettingsChanged` as `PrismMenu.cs:56-60` already uses;
  - an `Id` by the inventory's rule.
  
  A table-driven self-test checks each row's presence, label (English and Korean), write and apply, range by clamping, and search.
- **The key viewer editor.**
  - The mirror script (part A) also mirrors Quartz's editor adapter: `Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel*.cs`, `KvElementView.cs` and `KvInspectorPages*.cs`, the model-bound code plan 13 wrote in Quartz.
  - Topaz-only behaviour goes in `Extras` partials and declared patches. That covers the Hands "Hidden" state, labels returning English, preferences in Topaz's settings, and the `DmNote`-folder import picker.
  - Topaz's page (`UI/Suite/Pages/KeyViewerPage.cs`) is Topaz's own: two columns like Quartz's, with Topaz's cards on the left, Quartz's extra cards (rain, timing, ghost keys, Tabub, CSS, JS plugins) copied from the user's own `Q/Quartz/UI/FacetUi/OverlayPages/KeyViewer.cs`, and the editor on the right.
- **One addition to PrismLib.UI** (Task 1). Plan 13's switcher and strip hide only Feet. Topaz needs a Hands "Hidden" card (spec "Calls made after review" › "Switcher"), so a model may say which groups can hide. The change is optional and additive; Quartz is unchanged.

**Tech Stack:**
- Topaz: SDK `netstandard2.1`, `dotnet build`, C# latest; references Facet 0.2, PrismLib.UI and PrismLib (part A, Task 2).
- PrismLib.UI: `net48` csproj built by `xbuild`, C# 7.3 style (Task 1 only).
- Quartz: SDK, C# 12, `scripts/build.sh` (Task 1 only, Lang and one label map).
- The rig: macOS with MelonLoader + UMMBridge.

**Spec:** `/Users/preluminance/Coding/PrismMods/PrismLib/docs/superpowers/specs/2026-11-13-key-viewer-editor-and-menus-design.md`. Read:
- G1 (the editor), G2 (the switcher) and G3;
- "Calls made after review": the "Switcher", "Editor behaviour" and "Topaz" parts;
- "Constraints": "Licences", "One shared menu" and the NoInlining rule;
- "Anti-goals".

Also read:
- plan 14, `2026-11-13-14-shared-suite-shell.md`: Tasks 4–6 (the `SuiteAdapter`, `SuiteShell` page rows and `SuiteHub` signatures) and the section "For the Topaz plan";
- plan 13, `2026-11-13-13-key-viewer-editor.md`: Tasks 3–4 (`IKeyLayoutModel<T>`, `KeyLayoutEditor<T>`, `KeyLayoutSwitcher<T>`, `KeyLayoutText`), Tasks 6–10 (Quartz's adapter that Topaz mirrors), and the perf budgets in Task 11;
- plan 12, `2026-11-13-12-facet-key-viewer-parts.md`: `Input.HandleUndo`, `Input.HandleEscape`, `Controls.Columns`, `Controls.Key` with `KeyOptions.Chord`. (Key captures go through part A's shim, not Facet's capture.)

This part consumes those signatures as written there.

**Paths:**
- **T** = `/Users/preluminance/Coding/PrismMods/Topaz-suite` (branch `suite-ui`); **TP** = `T/Topaz`.
- **P** = `/Users/preluminance/Coding/PrismMods/PrismLib-suite` (branch `suite-ui`; Task 1).
- **Q** = `/Users/preluminance/Coding/PrismMods/Quartz/Quartz-facet` (branch `facet-preview`; Task 1 edits two files; elsewhere read only, as the mirror's source).
- **F** = `/Users/preluminance/Coding/PrismMods/Facet-0.2` (read only; `tools/rig-guard.sh`).
- **G** = `$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice`; **TD** = `$G/UMMMods/Topaz`; **D** = `$G/UserData/Quartz`.
- **B** = `$HOME/Prism-plan15-baseline` (part A created it).

The user's shell prints a listing after every `cd`, so use absolute paths in any command whose output you keep.

## Global Constraints

Part A's Global Constraints hold unchanged here: licences, commits, no private ids, build gate, mirrored files never hand-edited, no Harmony in the mirror, text, player data, the rig, and Topaz conventions. Additionally:

- **Doors.**
  - Every new PrismLib.UI member a mod calls is reached only behind a NoInlining door. In Topaz that is `TopazSuiteDoor`; in Quartz, plan 13's `KvEditorDoor`, which already gates the editor.
  - No Topaz type outside `UI/Suite/`, the mirrored editor adapter, `Extras/` and `KeyViewer/Shim/UiShim.cs` (Task 7, the stand-ins only that adapter calls) names a PrismLib.UI shell, editor or Facet type.
  - `P/tools/check-bridge.sh` passes on Topaz's DLL in both modes (normal and `NO_UI=1`).
- **PrismLib.UI rules** (Task 1): C# 7.3 style; the `mcs` lines in `dev.sh` and `release.sh` get any new BCL file; `P/CLAUDE.md` is updated where a rule changes.
- **Quartz rules** (Task 1):
  - files ≤ 500 lines;
  - Lang keys in en-US and ko-KR. Quartz's Korean ends -요 for sentences; this key is a label.
  - `python3 scripts/check_conventions.py` all `ok:`;
  - `scripts/test.sh` passes;
  - zero build warnings.
- **Parity.**
  - A moved row keeps its English label byte for byte (it is the `Loc` key), its range, step and format, its live apply and any extra call, and its visibility rule.
  - A row may change kind only where Facet has no equivalent: a `NavCard` becomes a `ToggleSubPage`, a `Segmented` becomes a `Choice`. The inventory's "new place" column is the plan, and a deviation is written into the inventory in the same commit with its reason.
- **Text.** Every new English string, including each `suite.*` and `kle.*` English fallback Topaz shows, gets a Korean `Loc` entry in Topaz's style. The mirrored inspector rows and the cards copied from Quartz keep Quartz's Korean (-요) while Topaz's own rows use -니다; the two registers on one page are accepted.
- **Performance.**
  - Topaz's new menu first open ≤ **50 ms** after `Facet.WarmUp.Done`. The closed `TopazSuiteDoor.Tick` mean ≤ **2 µs** over 10 000 calls.
  - The editor meets plan 13's budgets on Topaz's model: canvas drag of 108 elements mean ≤ **2 ms**, worst ≤ **6 ms**; inspector build for a 108-element selection ≤ **50 ms**; switcher open with 30 tabs ≤ **100 ms**.
  - Each is logged as `[perf]`.

## Review Focus

1. **An older or missing PrismLib.UI or Facet breaks Topaz** instead of leaving it on the uGUI panel with one log line. Pinned in Task 2 (`suite-fallback`, `ForceGone`) and Task 11 (the older-PrismLib.UI run and the `NO_UI=1` check-bridge).
2. **A moved row silently loses parity.** The risks are a range, a live-apply side effect, a Korean label, or a row search no longer finds. Pinned in Tasks 3–6 (the table-driven `suite-*` groups over every inventory row).
3. **Undo crosses mods or documents.** Quartz's and Topaz's editors share one Facet `History`, so a Topaz step could restore Quartz's document or the reverse. A step recorded before an import or profile load could also roll a replaced document back. Pinned in Task 8 (`kv-undo`, with Quartz's editor open beside Topaz's when Quartz is loaded).
4. **The Hands "Hidden" state goes wrong.** Hiding the hand group could fail to persist across a restart, or show a card Quartz should not have. Pinned in Task 1 (the Quartz switcher self-test unchanged) and Task 9 (`kv-switcher`).
5. **Mouse buttons are lost in the new editor's capture, or a capture swallows Escape for the window.** Pinned in Task 8 (`kv-rebind`: a `Mouse3` capture through the shim, Escape cancels without closing the window).

## File map

```
P/PrismLib.UI/Toolkit/KeyLayoutModel.cs  KeyLayoutText.cs  KeyLayoutEditor.Strip.cs  KeyLayoutSwitcher.cs   modified    Task 1
P/tools/PrismLibTest.cs  P/CLAUDE.md                                                                        modified    Task 1
Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLabels.cs  Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json            modified    Task 1
T/Topaz/UI/Suite/TopazSuiteDoor.cs  TopazHost.cs  TopazSuite.cs  TopazSuite.Settings.cs  TopazIcons.cs        new         Task 2
T/Topaz/UI/Suite/Pages/Overlay*.cs  Input.cs  GameUi*.cs  Appearance.cs  Misc*.cs  Rows.cs                  new         Tasks 3–6
T/Topaz/UI/Suite/Pages/KeyViewerPage.cs  T/Topaz/UI/Suite/KvSwitcherHotkey.cs                                new         Tasks 7, 9
T/Topaz/KeyViewer/Quartz/UI/FacetUi/KeyViewerEditor/*  (mirrored)  T/Topaz/KeyViewer/Extras/KvLayoutModel.Topaz.cs   Tasks 7–8
T/Topaz/KeyViewer/Shim/UiShim.cs                                                                             new         Task 7
T/Topaz/SelfTest/TopazSelfTest.Suite*.cs  TopazSelfTest.KvEditor.cs  TopazSelfTest.Parity.cs                 new         Tasks 2–9
T/Topaz/Util/PrismBridge.cs  T/Topaz/UI/UICore.cs  T/Topaz/MainClass.cs  T/Topaz/Util/Loc.cs                 modified    Tasks 2–10
T/Topaz/Settings/Settings.cs  (MenuScrollSpeed, KvSnapToGrid, KvShowGrid, KvShowGuides, KvSwitcherKey, KvSwitcherModifier)   Tasks 2, 7, 9
T/Topaz/UI/Prism/PrismMenu.cs                                                                                deleted     Task 10
T/docs/ui-shell.md  T/docs/keyviewer.md  T/docs/settings.md  T/README.md  T/README_kr.md                       modified    Task 10
docs/superpowers/plans/2026-11-13-15-topaz-suite-menu/inventory.md (in PrismLib main: deviations only)      modified    Tasks 3–6
```

## Run blocks

**The Topaz self-test run** is part A's run block, unchanged (`$R` and `$GROUPS`). `REPOS="../Topaz-suite"` in its `dev.sh` line installs Task 1's PrismLib.UI into Topaz's `lib/`.

**The Quartz self-test run** (Task 1 only) is plan 14's block, unchanged, with `M=facet-selftest`. Its `dev.sh` line keeps `REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite"`. It backs up Quartz's runtime store before the build and never writes the player's Quartz Active setting or feature switches outside the self-test's own DEBUG door.

---

### Task 1: A model may hide its hand group (PrismLib.UI)

The API added because plans 13 and 14 lack it: their switcher and strip hide only Feet.

**Files:**
- Modify:
  - `P/PrismLib.UI/Toolkit/KeyLayoutModel.cs`: `IKeyLayoutHiding`, `KeyLayoutHiding`.
  - `P/PrismLib.UI/Toolkit/KeyLayoutText.cs`: `HideHands`.
  - `P/PrismLib.UI/Toolkit/KeyLayoutEditor.Strip.cs`: each group's title menu.
  - `P/PrismLib.UI/Toolkit/KeyLayoutSwitcher.cs`: a Hidden card per hideable group.
  - `P/tools/PrismLibTest.cs`.
  - `P/CLAUDE.md`, one line in the key layout section.
  - `Q/Quartz/UI/FacetUi/KeyViewerEditor/KvLabels.cs` and `Q/Quartz/Resource/Export/Lang/{en-US,ko-KR}.json`. Quartz's label self-test requires every `KeyLayoutText.Ids` entry to map to a Lang key.

**Interfaces:**
- Consumes: `IKeyLayoutModel<T>.Show(LayoutGroup, string)` and `Shown(LayoutGroup)`, `LayoutGroup`, the strip's `TitleMenu`, and the switcher's `Card { Layout, Group }` (plan 13 Tasks 3–4).
- Produces:

```csharp
namespace PrismLib.UI.Toolkit {
    public interface IKeyLayoutHiding {               // optional, on the same object as IKeyLayoutModel<T>
        bool CanHide(LayoutGroup group);              // may Show(group, null) hide this group?
    }
    public static class KeyLayoutHiding {
        public static bool Allows(object model, LayoutGroup group);   // the model's CanHide when it implements it, else group == Feet
    }
    public static class KeyLayoutText {               // plan 13's class: one const list, Ids in declaration order
        // add to the const list right after HideFeet:
        HideHands = "kle.hide-hands",                 // English table: HideHands | Hide Hand Keys
    }
}
```

  `Ids` picks the new const up in declaration order. Plan 13's checks (every id has an ASCII English fallback, an unknown id falls back to itself) cover it unchanged.

- **The strip.** A group's `TitleMenu` is `[HideHands]` for Hands, or `[HideFeet]` for Feet, when `KeyLayoutHiding.Allows(model, group)`. The action is `Do(id, () => Show(group, null))`. For a model without the interface, Feet keeps `[HideFeet]` and Hands gets none, as before.
- **The switcher.** Each group's `Items` end with a Hidden card (`Layout == null`) when `Allows(model, group)`. `Active = Shown(group) == null` for that card. The click is the same `Step(model, EditLayout, () => model.Show(group, null))`.
- **Quartz.** `KvLabels` maps `HideHands` to a new key `MENU_KVE_HIDE_HANDS`: en-US "Hide Hand Keys", ko-KR "손 키 숨기기". Quartz never shows it, because its model has no `IKeyLayoutHiding`, but its label check covers every id.

- [ ] **Step 1: Write the failing offline test.** In `P/tools/PrismLibTest.cs`, beside plan 13's id checks: `KeyLayoutText.Ids.Contains("kle.hide-hands")` and `KeyLayoutText.English("kle.hide-hands") == "Hide Hand Keys"`. Run `cd P && REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`. Expected: FAIL (`HideHands` missing).
- [ ] **Step 2: Implement** the interface, the helper, the id, the strip and the switcher per the Produces block. Run `dev.sh` (same REPOS). Expected: `ALL PASS`.
- [ ] **Step 3: Commit** (P): `feat: let a key layout model hide its hand group`.
- [ ] **Step 4: Quartz.** Add the label map entry and the two Lang entries. Run `Q/scripts/test.sh` and `python3 Q/scripts/check_conventions.py`. Build with `Q/scripts/build.sh Debug ML`.
- [ ] **Step 5: Run** the Quartz self-test run with `M=facet-selftest`.

  Expected: `DONE pass=N fail=0`, and `comm -23` of plan 14's last stored pass list against this run's prints nothing (use the newest `"$HOME/Prism-plan14-baseline"/*facet-selftest.pass.now`). Plan 13's switcher checks still find Feet's card count = tabs + 1 and Hands' = tabs. The label check passes.
- [ ] **Step 6: Commit** (Q): `feat: label the shared editor's hide-hands command`.

---

### Task 2: The door, the host, the adapter, the hub and the Settings page

**Files:**
- Create in `TP/UI/Suite/`:
  - `TopazSuiteDoor.cs`;
  - `TopazHost.cs`;
  - `TopazSuite.cs`: categories, `BuildPage` dispatch, master, hub and layout round trip;
  - `TopazSuite.Settings.cs`: the Settings page;
  - `TopazIcons.cs`: 32×32 category pictograms painted in code, one per category, since Topaz ships no icon images.
- Create: `TP/SelfTest/TopazSelfTest.Suite.cs`
- Modify:
  - `TP/Util/PrismBridge.cs`:
    - `ToggleMenu` at `:386-407` opens the hub through the door;
    - the undo and Escape blocks at `:203-220` call `Facet.Input.HandleEscape`/`HandleUndo` through the door when it is usable, and keep today's code for the fallback;
    - a probe getter `SuiteUsable`;
    - NoInlining smooth-scroll get/set over `PrismLib.Config` key `scroll.smooth`, as `SmoothRaw` at `:174` reads it.
  - `TP/UI/UICore.cs`:
    - `HandleUpdate` at `:576-583`: Alt+T calls `TopazSuiteDoor.ToggleHub()` when usable, else `Toggle()`;
    - a `Stale` flag that `Open()` honours with a rebuild.
  - `TP/UI/Pages/PageMisc.cs:28-29`: "New menu (preview)" becomes "Open the new menu", shown while usable, calling `TopazSuiteDoor.Open()`.
  - `TP/UI/Pages/PageKeyViewer.cs`: the "Open" row from part A Task 10 is enabled through the door.
  - `TP/MainClass.cs`: the per-frame `TopazSuiteDoor.Tick()`; `TopazSuiteDoor.Relabel()` from the language-change path that rebuilds the uGUI panel today.
  - `TP/Settings/Settings.cs`: `public float MenuScrollSpeed = 80f;`, Quartz's default.
  - `TP/Util/Loc.cs`: Korean for every `suite.*` English in plan 14's id table and every new string here.

**Interfaces:**
- Consumes (plan 14): the `SuiteAdapter` members, `SuiteCategory`, `SuitePage`, `SuiteShell` (`Prebuild`, `Open`, `Hide`, `Go`, `Changed`, `Tick`, `Visible`, `SettingsCard`, `SidebarRow`, `SmoothRow`, `PrismLinkRow`, `ScrollSpeedRow`, `ClassicMenuRow`, `FeatureFrame`), `SuiteHub` (`Toggle`, `Visible`, `Dispose`) and `SuiteHubButton`. Also Facet's `Host.Create(name, o => …)` with `HostOptions.Translate`/`Language`/`Read`/`Write`/`WheelSpeed`, and `Host.RelabelSurfaces()`.
- Produces:

```csharp
namespace Topaz.UI.Suite {
internal static class TopazSuiteDoor {                    // no PrismLib.UI or Facet type in any field or signature
    internal static bool Usable { get; }                  // !ForceGone && probe ok && !gone; first false read logs
                                                          // "[Topaz] new menu unavailable: <reason>; using the classic panel" once
    [MethodImpl(MethodImplOptions.NoInlining)] internal static void ToggleHub();
    [MethodImpl(MethodImplOptions.NoInlining)] internal static void Open(string pageKey = null);
    [MethodImpl(MethodImplOptions.NoInlining)] internal static void Tick();      // HandleEscape, HandleUndo, editor, switcher hotkey, shell, hub
    [MethodImpl(MethodImplOptions.NoInlining)] internal static void Relabel();
    [MethodImpl(MethodImplOptions.NoInlining)] internal static void Changed();   // a setting changed outside the shell: refresh rows
    internal static bool MenuOrHubVisible { get; }        // for the shim's UICore.MenuShowing
#if DEBUG
    internal static bool ForceGone;
    internal static object Shell { get; }  internal static object Hub { get; }   // the self-test casts these
#endif
}
internal static class TopazHost { internal static Facet.Host Host { get; } }
    // Host.Create("Topaz", o => { o.Translate = s => KvText.Has(s) ? KvText.Get(s, s) : Loc.T(s);
    //   o.Language = () => Loc.Current == SystemLanguage.Korean ? "ko" : "en";
    //   o.Read/Write = PrismWindows.txt through Topaz's existing window store (PrismBridge.WireWindowStore :337);
    //   o.WheelSpeed = () => MainClass.Settings.MenuScrollSpeed; })
internal sealed class TopazSuite : SuiteAdapter {
    internal static void Apply();                         // UICore.OnSettingsChanged?.Invoke(); UICore.Stale = true
    internal static int Applied { get; }                  // DEBUG counter the parity checks read
    // Host => TopazHost.Host; WindowId => "topaz.menu"; Title => "Topaz"; HomePage => "overlay.stats";
    // Key(id, english) => english; Scale => Settings.UiScale; BlockInput => Settings.BlockInputsWhileMenuOpen;
    // KeepEscape => a Topaz key capture is listening (KeyListener or the shim's KeyCaptureService);
    // Master => Bind.To(() => Settings.ModEnabled, MainClass.SetMasterEnabled); MasterLabel => "Mod enabled";
    // HotkeyText => "Alt+T"; CanEditLayout => true; OpenLayoutEditor() => LocationEditor.Open();
    // LayoutEditorShowing => LocationEditor.IsActive; ReturnFromLayout => true;
    // HubButtons(): "layouts" (Label "Key Viewer Layouts", opens the switcher; Visible while the editor door is usable),
    //               "edit-layout" (Label "Edit positions on screen", LocationEditor), "classic" (Label "Classic menu", UICore.Open())
}
}
```

- **Categories**, in the uGUI panel's order, `Label` = the uGUI tab name:

| key | label | group | tabs | pages (key "label") |
|---|---|---|---|---|
| `overlay` | Overlay | 0 | yes | `overlay.stats` "Stats", `overlay.timing` "Timing", `overlay.level` "Level Info", `overlay.display` "Display", `overlay.positions` "Positions" |
| `keyviewer` | Key Viewer | 0 | no | `keyviewer` "Key Viewer" |
| `input` | Input | 0 | no | `input` "Input" |
| `gameui` | Game UI | 0 | yes | `gameui.hide` "Hide UI", `gameui.layout` "Layout" |
| `appearance` | Appearance | 1 | no | `appearance` "Appearance" |
| `misc` | Misc | 1 | yes | `misc.tweaks` "Tweaks", `misc.misc` "Misc" |
| `settings` | Settings | 2 | no | `settings` "Settings" |

  Until Tasks 3–9 fill a page, `BuildPage` puts the shell's `ClassicCard(page, () => UICore.Open(), false)` on it, so every page opens from the first commit.
- **The Settings page**, in plan 14's card order, with the cards Topaz has rows for:
  - "Menu": an `Info` row "Hotkey" with "Alt+T". The hotkey is PrismLib's binding, not a Topaz setting. "Block game inputs while menu is open" stays on the Input page, where the inventory puts it.
  - "Appearance": `SidebarRow`.
  - "Animation": `SmoothRow` over PrismBridge's smooth-scroll get/set, and `PrismLinkRow(card, PrismBridge.ToggleSettings, () => PrismBridge.Available)`. Both are hidden without PrismLib.dll.
  - "Behaviour": `ScrollSpeedRow` over `MenuScrollSpeed`.
  - "Experimental": `ClassicMenuRow(card, () => UICore.Open())`.
  - "Credits": `Info` rows for Topaz (sbrothers7), the key viewer runtime from Quartz (koren and square3ang), and the libraries, plus an `Action` "Third-party notices" that opens `THIRD-PARTY-NOTICES.md` in Topaz's folder.
  
  Topaz's language row stays on the Appearance page (parity).
- **Frame order in `Tick`**, per plan 12: `Facet.Input.HandleEscape(…)`, then `Facet.Input.HandleUndo(ctrlOrCmd, shift, z, y)`, then the editor's `Tick` (Task 7), the switcher hotkey (Task 9), `shell.Tick()` and the hub. All key reads run inside the shim's `PrismBridge.Exempt`. Topaz's old undo and Escape blocks run only while the door is not usable, so one press is never handled twice.
- **The uGUI panel stays.** Classic menu, the hub button, and the fallback all open it. A change made in the new menu sets `UICore.Stale`, so the panel rebuilds its rows before it shows.

- [ ] **Step 1: Write the failing groups** in `TopazSelfTest.Suite.cs`:
  - **`suite-door`:** `Usable`, and the log has no "new menu unavailable" line.
  - **`suite-hub`:**
    - `ToggleHub()` shows the hub with `hub-layouts`, `hub-edit-layout`, `hub-classic`, `hub-settings`, `hub-close` in that order and a footer containing "Alt+T";
    - `hub-classic` opens the uGUI panel;
    - `hub-settings` opens the shell;
    - a second `ToggleHub()` hides both.
  - **`suite-shell`:**
    - the rail holds the seven categories in order, in groups 0, 0, 0, 0, 1, 1, 2;
    - `Open("overlay.timing")` lands on the Timing tab;
    - `menu-master` toggles `ModEnabled` (restored by `Guard`);
    - switching `PanelLanguage` to Korean and calling `Relabel()` shows `Loc`'s Korean for "Sidebar" (`suite.sidebar`) and for the category labels.
  - **`suite-settings`:**
    - the cards appear in the order above;
    - the scroll speed row writes `MenuScrollSpeed`;
    - the classic link opens the uGUI panel;
    - Escape with the window open closes it and does not pause the game behind it (plan 14's hold).
  - **`suite-fallback`:** with `ForceGone`, Alt+T's path (`UICore.HandleUpdate` with a synthetic press through `FakeHeld`) opens the uGUI panel, and the Key Viewer page's "Open" row is disabled with its reason.
  - **`suite-perf`:** `[perf] topaz new menu first open <ms>` (FAIL above 50 ms after `Facet.WarmUp.Done`) and `[perf] topaz door closed tick mean <µs>` (FAIL above 2 µs).

  Build. Expected: FAIL (types missing).
- [ ] **Step 2: Implement** per the Produces block.
- [ ] **Step 3: Check the bridge.**
  - `P/tools/check-bridge.sh TP/bin/Debug/Topaz.dll Topaz.PrismBridge Init get_SuiteUsable ToggleMenu` passes.
  - `NO_UI=1 P/tools/check-bridge.sh TP/bin/Debug/Topaz.dll Topaz.PrismBridge get_SuiteUsable` passes; `SuiteUsable` reads false there.
- [ ] **Step 4: Run** the Topaz self-test run with `GROUPS="suite-door suite-hub suite-shell suite-settings suite-fallback suite-perf kv-fallback"`. Expected: `DONE fail=0`.
- [ ] **Step 5: Commit** (T): `feat: open Topaz's menu on the suite shell with the hub on Alt+T`.

---

### Task 3: Overlay › Stats and Level Info, with exact parity

**Files:**
- Create:
  - `TP/UI/Suite/Pages/Rows.cs`: small helpers that build a Facet row from a uGUI call's arguments and wire `TopazSuite.Apply()`, the inventory's `Id` rule and `Help` text.
  - `TP/UI/Suite/Pages/OverlayStats.cs`, `OverlayLevel.cs`.
  - `TP/SelfTest/TopazSelfTest.Parity.cs`: the table-driven check.
- Modify: `TopazSuite.cs` (dispatch), `TP/Util/Loc.cs` (new tab labels only; row labels already have entries, and a missing one is added).

**Interfaces:**
- Consumes: the inventory's `PageOverlay.cs` rows 1–37 and their helpers in "Loops" (`LabelInput`, `StatColorRows`, `BindStatColor`, `ColorSection`); Facet `Controls.Card`, `Toggle`, `ToggleSubPage`, `Slider`, `IntSlider`, `Choice`, `Text`, `Colour`, `Danger`, `Section`, `GradientEditor`.
- Produces:

```csharp
#if DEBUG
internal static partial class TopazSelfTest {
    // One entry per inventory row with a field; rows without one (headers, buttons) list Id and Label only.
    internal struct ParityRow { public string Page, Id, Label, Field; public float Min, Max; public object Sample; }
    internal static IEnumerator Parity(string group, IList<ParityRow> rows);
    // For each row: Open(Page); find Id; its label reads Loc.T(Label) in English and in Korean (PanelLanguage pinned);
    // a value write through the control sets Settings.<Field> (reflection) and bumps TopazSuite.Applied;
    // a slider written to Max + 1 reads Max and Min - 1 reads Min; Facet's search for Label returns a hit on Page.
}
#endif
```

- **Stats.**
  - The "Stats" card holds `StatSeparator`.
  - Each `NavCard` stat (Progress, Accuracy, X-Accuracy, X-Score, Timing Error, BPM, Tile BPM, KPS, Song Duration, Level Duration, Progress Bar, Best %) becomes a `ToggleSubPage` bound to its `Show*` field. Its sub-page holds:
    - the "Position" choice;
    - any "Use colors from …" switch;
    - the label `Text` row;
    - the label and value colours;
    - the gradient editor where `ColorSection` builds one;
    - the other rows at that stat's lines (Progress Bar's "Height"; Best %'s "Show in attempts block").
- **Level Info.** "Attempts": the attempts switches, X, Y, Align, and the two `Danger` buttons with the uGUI confirm behaviour.

- [ ] **Step 1: Write the failing parity table** for these rows in `TopazSelfTest.Parity.cs`, with group `suite-overlay-stats-level`. Its `Min`/`Max` come from each uGUI call at the inventory's line. Build. Expected: FAIL (ids not found).
- [ ] **Step 2: Implement** the two pages.
- [ ] **Step 3: Run** the Topaz self-test run with `GROUPS=suite-overlay-stats-level`. Expected: `DONE fail=0`. Take a screenshot of each tab through computer use while the group pauses 5 s on it, and save them to `$R`.
- [ ] **Step 4: Commit** (T): `feat: move Overlay's stats and level info onto the suite menu`.

---

### Task 4: Overlay › Timing, Display and Positions, with exact parity

**Files:**
- Create: `TP/UI/Suite/Pages/OverlayTiming.cs`, `OverlayDisplay.cs`, `OverlayPositions.cs`
- Modify: `TopazSuite.cs`, `TopazSelfTest.Parity.cs`, `TP/Util/Loc.cs`

**Interfaces:**
- Consumes: the inventory's `PageOverlay.cs` rows 38–103 (Timing Scale, Judgements, Timing Graph, Results screen, Combo Display via `BuildComboBody`, Display, the overlay card at the top of `Build`, `WeightDropdown`); `PageUI.cs` `BuildLocations` (rows 5–7) and `BuildFontSelector` (the font picker helper).
- Produces: pages only. Every font picker is one helper in `Rows.cs`: `FontRow(card, label, get, set, weightGet, weightSet)`. It is a `Dropdown` over Topaz's font list with `ItemFont` previews and the weight `Dropdown` beside it, reading weights from settings. Nothing waits for another page to build.
- **Display** holds the overlay header rows (text shadow and its colour, the master font switch and picker, the stat separator's neighbour rows at `:27-58`) and the Display section (`:364-369`). The category's header switch is `ShowOverlay`.
- **Positions** holds "Edit positions on screen" (opens `LocationEditor` through the shell's `EditLayout()`, so the window steps aside and returns) and "Reset all positions" (`Danger`; the uGUI row's action, which part A Task 7 points at `TopazKv.ResetPlacement()`).

- [ ] **Step 1: Write the failing parity rows** (group `suite-overlay-timing-display`). Build. Expected: FAIL.
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Run** with `GROUPS=suite-overlay-timing-display`, plus a check `suite-positions`: "Edit positions on screen" hides the window, `LocationEditor.IsActive`, and closing the editor brings the window back on Positions. Expected: `DONE fail=0`; screenshots as in Task 3.
- [ ] **Step 4: Commit** (T): `feat: move Overlay's timing, display and positions onto the suite menu`.

---

### Task 5: Input and Game UI, with exact parity

**Files:**
- Create: `TP/UI/Suite/Pages/Input.cs`, `GameUiHide.cs`, `GameUiLayout.cs`
- Modify: `TopazSuite.cs`, `TopazSelfTest.Parity.cs`, `TP/Util/Loc.cs`

**Interfaces:**
- Consumes: the inventory's `PageInput.cs` (8 rows), `PageHideUi.cs` (23 rows) and `PageGameUi.cs` (50 rows) with their loops (`ResultsFieldCard`, `ElementCard`, `WeightDropdown`, `RebuildTitleWeightRow`). Also `PageInput.cs:247-254`'s `KeyListener` for the key limiter's key list.
- Produces: pages only.
  - **Input.** The key limiter's "Listen" chips and key list keep `KeyListener`, which accepts mouse buttons, run inside `PrismBridge.Exempt`. `TopazSuite.KeepEscape` is true while it listens.
  - **Game UI.** "Edit UI on screen" and "Edit results on screen" open `GameUiEditor` through `EditLayout()`'s step-aside, as Positions does. Results fields and HUD elements are one `SubPage` each.

- [ ] **Step 1: Write the failing parity rows** (group `suite-input-gameui`), plus `suite-keylimiter-listen`: starting a listen and feeding `FakeHeld = { KeyCode.Mouse3 }` adds `Mouse3` to the limiter list, and Escape cancels the listen without closing the window. Build. Expected: FAIL.
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Run** with `GROUPS="suite-input-gameui suite-keylimiter-listen"`. Expected: `DONE fail=0`; screenshots.
- [ ] **Step 4: Commit** (T): `feat: move Input and Game UI onto the suite menu`.

---

### Task 6: Appearance and Misc, with exact parity

**Files:**
- Create: `TP/UI/Suite/Pages/Appearance.cs`, `MiscTweaks.cs`, `Misc.cs`
- Modify: `TopazSuite.cs`, `TopazSelfTest.Parity.cs`, `TP/Util/Loc.cs`

**Interfaces:**
- Consumes: the inventory's `PageUI.cs` (`Build`, `BuildFontAndAccent`, `BuildProfiles`), `PageFontPacks.cs`, `PageTweaks.cs` and `PageMisc.cs` rows, with the "Loops" entries for profiles and font packs. Also `Profiles.ListSaved`/`SaveCurrent`/`Load`/`Delete`, which part A wired to the layout siblings.
- Produces: pages only.
  - **Appearance.**
    - The language `Choice` writes `PanelLanguage`, then calls `TopazSuiteDoor.Relabel()` and the uGUI panel's rebuild.
    - UI scale writes `UiScale`; the shell re-reads `Scale`.
    - Accent: swatches as a `Choice` or tile row, the custom colour and the two switches. `Theme.PushTokens` and `SyncPrism` run as the uGUI rows do.
    - The font row and "Include system fonts".
    - "Font packs" is a `SubPage` whose `Revision` follows `FontPacks.Available.Count`.
    - Profiles: a list with Load and Delete, then the name, save, rescan and open-folder rows.
  - **Misc.**
    - Tweaks: custom levels, gameplay, and the countdown with its tempo rows visible while "Slow the countdown" is on.
    - Misc: "View log"; "Updates" (channel, check, install, releases page); "Optimizations" (its switch and the ten switches); "Debug" (debug mode, force reload, the dump buttons and their fields, "Trace font sweep").
    - The retired "New menu (preview)" button is not repeated: this is the new menu.

- [ ] **Step 1: Write the failing parity rows** (group `suite-appearance-misc`), plus `suite-profiles`:
  - saving `selftest-p3` from the page lists it, and its layout siblings exist;
  - Load from the page restores it;
  - Delete removes the XML and both siblings.

  The group deletes what it made. Build. Expected: FAIL.
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Run** with `GROUPS="suite-appearance-misc suite-profiles"`. Expected: `DONE fail=0`; screenshots.
- [ ] **Step 4: Commit** (T): `feat: move Appearance and Misc onto the suite menu`.

---

### Task 7: The Key Viewer page: the editor over Topaz's model

**Files:**
- Modify:
  - `T/tools/mirror-quartz-kv.py` / `MIRROR.txt`: add `Quartz/UI/FacetUi/KeyViewerEditor/KvLayoutModel.cs`, `KvLayoutModel.Elements.cs`, `KvLayoutModel.Files.cs`, `KvElementView.cs` and `KvInspectorPages*.cs`. Not `KvEditorDoor.cs`, `KvEditorPage.cs` or `KvLabels.cs`: Topaz has its own door, page and labels.
  - `TP/Settings/Settings.cs`: `KvSnapToGrid = true`, `KvShowGrid = true`, `KvShowGuides = true`.
  - `TopazSuite.cs`, `TP/Util/Loc.cs`.
- Create:
  - `TP/KeyViewer/Shim/UiShim.cs`: the Quartz UI services the adapter calls (`QuartzHost.Host`/`Text`, `QuartzShell.Changed`/`Writes`, `MainCore.Conf`'s editor fields, and whatever else the compiler names).
  - `TP/KeyViewer/Extras/KvLayoutModel.Topaz.cs`.
  - `TP/UI/Suite/Pages/KeyViewerPage.cs`.
  - `TP/SelfTest/TopazSelfTest.KvEditor.cs`.

**Interfaces:**
- Consumes:
  - plan 13: `KeyLayoutEditor<KvElement>.Build(parent, model, openSwitcher)`, `Tick(down, held, ctrlOrCmd, shift, alt)` and `Step`; `KeyLayoutSwitcher<KvElement>.Open`;
  - the mirrored `KvLayoutModel : IKeyLayoutModel<KvElement>`, `KvInspectorPages`, `KvElementView`, `KvEditEpoch`, `KvEditOps`;
  - plan 12: `Controls.Columns(p, o => { o.Left = 36; o.Right = 64; o.StackBelow = 760f; o.RightFill = true; })`;
  - Task 1: `IKeyLayoutHiding`.
- Produces:

```csharp
namespace TopazKv.UI.FacetUi.KeyViewerEditor {
    internal sealed partial class KvLayoutModel : IKeyLayoutHiding {       // Extras/KvLayoutModel.Topaz.cs
        public bool CanHide(LayoutGroup group) => true;                     // Topaz: hands-only and feet-only are both valid
        // Shown(Hands) == (Settings.ShowHandViewer ? SelectedTab : null); Shown(Feet) likewise with ShowFootViewer.
        // Show(group, null) clears that switch; Show(group, id) sets the tab and the switch. Capture() includes both switches.
    }
}
namespace Topaz.UI.Suite.Pages {
    internal static class KeyViewerPage {
        internal static void Build(VisualElement page);       // two columns; the left builds in any order (no PageOverlay dependency)
        internal static KeyLayoutEditor<KvElement> Editor { get; }  internal static KvLayoutModel Model { get; }
        internal static void OpenSwitcher();  internal static void ToggleSwitcher();
    }
}
```

- **Declared patches** in the mirrored adapter, each with its reason in `MIRROR.txt`:
  - `topaz-label`: `Label(id, en)` returns `en`, so `Loc` translates through the host.
  - `topaz-shown`: `Shown` and `Show` route through the Extras methods above.
  - `topaz-prefs`: Snap, Grid and Guides read and write Topaz's settings.
  - `topaz-import-dir`: the import picker lists `DmNote/*.json` and splits foot keys with the mirrored `SplitFootTabs`.
  - `topaz-export-dir`: "Export as DM Note config" (the File menu and the switcher's right-click) writes `DmNote/<tab name>.json` (made unique) without a save dialog, as Topaz's old export did, and reports the path and the "left out" list in the status line. The `.qkv` export keeps `FileDialog.SaveFile`.
  
  Anything else is a stand-in in `UiShim.cs`.
- **The page.**
  - **Left column:**
    1. The header: "Key Viewer", bound to `ShowKeyViewer`.
    2. The card "Key Viewer": "Hide in level editor", "Hide in main menu", Hand "Enabled", Foot "Enabled", the key viewer `FontRow` with label and count weights, and "Rain follows accent". These are the reduced page's switches, by the inventory's ids.
    3. The card "This layout", for the editor's current tab: "Persist counts" (`PersistCounts(Editing)`) and "Reset counts for this layout" (`Danger`, `ResetCounts(Editing)`).
    4. Quartz's cards from `Q/Quartz/UI/FacetUi/OverlayPages/KeyViewer.cs`: rain, timing, ghost rain, Tabub, CSS, JS plugins. They bind the same `KeyViewerSettings` fields with the same keys, ranges and formats.
       - Quartz's "Show outside game" and "Sync to key limiter" rows are left out. Topaz's hide flags and the Input page's "Use Key Viewer keys" replace them, and `TopazKv.ApplySettings` sets the two fields.
       - This card code is the user's own, so it is copied, not mirrored. Its labels are Quartz Lang keys, which `TopazHost` translates through `KvText`.
    5. Quartz's "Layout" card (`MENU_LAYOUT`), as the spec's G1 left column has it: the anchor choice (`KeyViewerOverlay.SetAnchor`), "Reset position" (`KeyViewerOverlay.ResetPosition`) and "Reset counts" (`KeyViewerOverlay.ResetCounts`, every layout; the "This layout" card resets one). The anchor row's "Closest" option is left out: Topaz's Positions editor never re-anchors.
  - **Right column:** `KeyLayoutEditor<KvElement>.Build(cols.Right, Model, OpenSwitcher)`.
  - Without the editor door, the right column shows a card "Layouts are edited in the new menu" pointing at the classic list. This cannot normally happen inside the new menu; it covers a throw.
- `TopazSuiteDoor.Tick` calls `Editor.Tick(k => Input.GetKeyDown(k), k => Input.GetKey(k), ctrlOrCmd, shift, alt)` inside `PrismBridge.Exempt`. It skips the call while a Topaz capture listens.

- [ ] **Step 1: Write the failing group** `kv-page`, in `Guard`:
  - the page builds both columns;
  - the strip lists every converted hand tab and foot tab;
  - the status text names the editing tab;
  - selecting a key element shows the inspector tabs Element, Style, Rain and Counter;
  - every row id `KvInspectorPages.RowIds(Key, false, tab)` names is present;
  - the left column holds the "Layout" card's three rows, and its "Reset position" moves the hand root to `ResetPosition`'s place;
  - a 30-frame canvas drag of one element changes its `X` on the canvas every frame, and the overlay rebuild counter (part A's DEBUG counter) stays 0 until release, then reaches 1 within 0.3 s;
  - the editor's label for a key element equals the overlay box's label text for the same element (the "key names differ between editor and overlay" fix);
  - "Persist counts" and "Reset counts for this layout" act on the editing tab only.

  Also `kv-perf-editor`: plan 13's drag (108 elements; mean ≤ 2 ms, worst ≤ 6 ms) and inspector (≤ 50 ms) budgets on Topaz's model, as `[perf]` lines.

  Build. Expected: FAIL.
- [ ] **Step 2: Mirror and compile.** Add the adapter files to the manifest and `sync`, then resolve missing types by part A Task 5's rule into `UiShim.cs`. Add the patches. `--check` prints `clean`.
- [ ] **Step 3: Implement** the Extras partial and the page.
- [ ] **Step 4: Run** with `GROUPS="kv-page kv-perf-editor kv-runtime"`. Expected: `DONE fail=0`; a screenshot of the page.
- [ ] **Step 5: Commit** (T): `feat: edit key viewer layouts on Topaz's suite menu page`.

---

### Task 8: Editor parity: rebind, insert, import, placement, undo

**Files:**
- Modify: `TP/KeyViewer/Extras/KvLayoutModel.Topaz.cs`, `TP/KeyViewer/Shim/Input.cs` (`KeyCaptureService`), `MIRROR.txt` if a patch is needed, `TP/SelfTest/TopazSelfTest.KvEditor.cs`, `TP/Util/Loc.cs`

**Interfaces:**
- Consumes: the mirrored model's `CanRebind`, `Rebind(editor, inOrder)`, `InsertItems`, `FileItems` and `Restore`/`Capture`/`UndoDocument`; part A's shim `KeyCaptureService` (polls the reads `PageInput.KeyListener` makes, mouse buttons included); part A's `KvMigrate` and `KvProfiles.Loaded`; `LocationEditor`.
- Produces: no new members; behaviour pinned by checks.

- [ ] **Step 1: Write the failing groups**, in `Guard`:
  - **`kv-rebind`:**
    - "Rebind Key" on one element, with `FakeHeld = { KeyCode.Mouse3 }` fed to the shim's capture, sets that element's global key to Mouse3's DM name, and the overlay lights it on a fake press.
    - "Rebind Keys in Order" over three elements takes three presses in reading order.
    - Escape during a capture cancels it, leaves the element unchanged, and leaves the window open (`KeepEscape`).
  - **`kv-insert`:** Insert › Key adds an element and arms a capture; the next fake press binds it. Insert offers no Knob.
  - **`kv-import`:** the import picker's list equals `DmNote/*.json`. Importing a fixture with two foot keys, written by the group as `DmNote/selftest-in.json`, adds a hand tab and a foot tab, and one undo removes both.
  - **`kv-placement-drag`:** with the menu stepped aside to the Positions editor (hub "Edit layout"), a programmatic drag of the hand root writes `Conf.DmOffsetX`/`DmOffsetY`. The editor canvas, reopened, shows the new placement, and nothing writes the legacy preset fields.
  - **`kv-undo`:**
    - a canvas move, then Ctrl+Z through `Facet.Input.HandleUndo`, restores `X` and keeps the live count the element gained after the move;
    - a step recorded before `KvProfiles.Loaded("selftest-p4")` does nothing after the load (plan 13's epoch);
    - a switcher switch and a switcher delete are each one undoable step.
    - When an assembly named `Quartz` or `QuartzUmm` is loaded and Quartz's editor is open (opened through its own door in DEBUG), a Topaz step undone with Topaz's window on top changes only Topaz's document: Quartz's `KeyViewerLayout.json` md5, recorded before the Ctrl+Z, is unchanged 1 s after it (past Quartz's 0.5 s save debounce). Otherwise `INFO quartz absent`.

  Build. Expected: FAIL where a behaviour is missing. Some may pass straight away, because plan 13 built them into the mirrored model; record which.
- [ ] **Step 2: Implement** what fails: the shim's capture (mouse buttons included), the import and export directories, and the placement path.
- [ ] **Step 3: Run** with `GROUPS="kv-rebind kv-insert kv-import kv-placement-drag kv-undo"`. Expected: `DONE fail=0`.
- [ ] **Step 4: Commit** (T): `feat: bring Topaz's editor features to the new key viewer editor`.

---

### Task 9: The switcher: hub, menu bar and hotkey

**Files:**
- Create: `TP/UI/Suite/KvSwitcherHotkey.cs`
- Modify:
  - `TP/Settings/Settings.cs`: `KvSwitcherKey = 0` (unbound), `KvSwitcherModifier = 0`.
  - `KeyViewerPage.cs`: the hotkey rows in the "Key Viewer" card, as Quartz's page has them.
  - `TopazSuite.cs`: the hub's "layouts" button.
  - `TP/SelfTest/TopazSelfTest.KvEditor.cs`, `TP/Util/Loc.cs`.

**Interfaces:**
- Consumes: `KeyLayoutSwitcher<KvElement>.Open(model, edit)`, `Toggle` and `Refresh`; Task 1's Hidden cards; plan 12's `Controls.Key` with `KeyOptions.Chord`.
- Produces:

```csharp
internal static class KvSwitcherHotkey {
    internal static void Tick();   // from TopazSuiteDoor.Tick: nothing while unbound or while a level is playing
                                   // (GameStats.InGame && !paused); works paused, in menus and in the editor; toggles the switcher
}
```

- [ ] **Step 1: Write the failing group** `kv-switcher`, in `Guard`:
  - opening from the hub's "Key Viewer Layouts" shows two grids: Hands with hand tabs + 1 cards (Hidden last), Feet with foot tabs + 1;
  - clicking Hands' Hidden hides the hand root at once and clears `ShowHandViewer`, and the setting survives a `Settings.Save` and reload;
  - clicking a hand card shows it again;
  - double-clicking opens the editor on that layout;
  - right-click › Export writes `DmNote/<name>.json` (a `selftest-*` tab, deleted after);
  - "+ New from Preset" is blocked with its `Info` line at 30 hand tabs, while the converted document may hold more (part A's cap rule).

  Also `kv-hotkey`:
  - binding `KvSwitcherKey` to F8 in `Guard`, a fake F8 press toggles the switcher in the menu;
  - with `ForceInGame` and not paused it does nothing;
  - paused, it toggles.

  And `kv-perf-switcher`: open with 30 hand tabs ≤ 100 ms, as `[perf]`. Build. Expected: FAIL.
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Run** with `GROUPS="kv-switcher kv-hotkey kv-perf-switcher"`. Expected: `DONE fail=0`; a screenshot of the switcher.
- [ ] **Step 4: Commit** (T): `feat: switch key viewer layouts from the hub, the editor and a hotkey`.

---

### Task 10: Fold the Prism preview menu, finish the Korean, update the docs

**Files:**
- Delete: `TP/UI/Prism/PrismMenu.cs`
- Modify:
  - `TP/Util/PrismBridge.cs`: `_menu`, its `Tick` and footer, and `ToggleMenu`'s `SettingsPanel` branch go.
  - `TP/UI/Pages/PageMisc.cs`.
  - `TP/Util/Loc.cs`.
  - `T/docs/ui-shell.md`: rewritten for the suite shell, the door, the hub, the classic fallback and the page map.
  - `T/docs/keyviewer.md`: the editor and switcher.
  - `T/docs/settings.md`: the new fields.
  - `T/README.md` and `T/README_kr.md`: the menu section, if they describe the panel.
  - `P/docs/superpowers/plans/2026-11-13-15-topaz-suite-menu/inventory.md`, only if a deviation was found. The plan lives in PrismLib's main checkout (`/Users/preluminance/Coding/PrismMods/PrismLib`); commit there with `docs:`.

**Interfaces:**
- Consumes: the inventory's PrismMenu table.
- Produces: no new members.

- [ ] **Step 1: Write the failing checks.**
  - `grep -rn "PrismMenu" TP` prints nothing.
  - A group `suite-loc` builds every page under Korean and walks every label. It FAILs on one that still reads as its English and has ASCII letters, unless it is on an allow list: "Topaz", "DM Note", "CSS", "JS", "KPS", "BPM", "Tile BPM", and key names.

  Expected: FAIL.
- [ ] **Step 2: Fold.**
  - Check each PrismMenu section against the inventory table. Every behaviour it had is already on a page, because it only duplicated uGUI rows.
  - Delete the file and its bridge plumbing.
  - Remove `Loc` entries that only PrismMenu used (`grep` each label first).
  - Add the Korean that `suite-loc` reports missing (the spec's "missing Korean labels").
- [ ] **Step 3: Docs.** Remove every stale statement: Ctrl+T, the "New menu (preview)" button, the row editor, and the weight-row build order.
- [ ] **Step 4: Run** with `GROUPS="suite-loc suite-shell"`. Expected: `DONE fail=0`.
- [ ] **Step 5: Commit** (T): `refactor: fold the Prism preview menu into the suite pages`, then `docs: describe Topaz's suite menu`.

---

### Task 11: The acceptance runs

**Files:** none new. Fixes found here go into the task that owns the code, with that task's commit message prefix.

- [ ] **Step 1: Beside Quartz.** The Topaz self-test run with an empty marker, which runs every group of both parts. Expected:
  - `DONE fail=0`;
  - every `[perf]` line within budget;
  - `rig-topaz.sh post` with no `unexpected` line;
  - `grep '^PASS ' … | sort` saved as `"$B/final.pass"`.
- [ ] **Step 2: Topaz alone.** As part A Task 11's alone run, with Quartz's files moved aside. Expected: `DONE fail=0`, `INFO quartz absent` in `kv-coexist` and `kv-undo`, and identical md5s after moving everything back.
- [ ] **Step 3: An older PrismLib.UI.**
  - Copy `"$HOME/Prism-plan14-baseline/old-ui/PrismLib.UI.dll"` to `"$B/old-ui/"`. If it is missing, follow plan 14 Task 1's recipe for it.
  - Set up the alone run's move-aside, and also move aside `"$G/UserLibs/PrismLib.UI.dll"` if present. Replace `"$TD/PrismLib.UI.dll"` with the old copy.
  - Run with `GROUPS="suite-door kv-fallback kv-runtime"`.

  Expected:
  - `suite-door` FAILs by design and is listed as `FAIL suite-door - not usable`. Instead, the log has exactly one `new menu unavailable` line; `grep -c` on the self-test log and on `Player.log` together gives 1.
  - `kv-fallback` and `kv-runtime` pass.
  - Through computer use, Alt+T opens the uGUI panel. Take a screenshot.

  Afterwards run `./deploy.sh` again so Topaz's own copy returns, move everything back, and compare md5s.
- [ ] **Step 4: The bridge.** `check-bridge.sh` both ways, as in Task 2 Step 3, on the final DLL.
- [ ] **Step 5: Report.**
  - First line: "A dev Topaz with the key viewer migration is installed in UMMMods/Topaz; the next launch of ADOFAI migrates your key viewer (backups: Settings.xml.pre-kv, keycounts.txt.pre-kv)."
  - The size growth against `"$B/size-before.txt"`.
  - The mirror's warning count against `"$B/mirror-warnings.txt"`.
  - The list of declared patches.
  - The Quartz follow-up from part A Task 4: the DM Note `MOUSE1` parse in Quartz's copy.
  - Any resource the shim hid (part A Task 5).
  - For the user: whether to tell koren and square3ang that Topaz carries their key viewer code (spec "Calls made after review", left to the user).

---

## Self-review

- **Spec coverage.**
  - G3, "the same window": sidebar modes, tabs, search, cards, hub on Alt+T, Settings conventions, scroll speed, smooth scrolling, undo/redo in the title bar (Task 2). "Every page … moves" (Tasks 3–7, inventory-driven). The pinned master switch (Task 2). `PrismMenu.cs` folded (Task 10).
  - G3, "the same editor (G1) and the same switcher (G2)": Tasks 7 and 9.
  - "Calls made after review" › "Switcher": cards redraw from the model (plan 13), the hotkey is ignored while playing, a switch applies at once, and the Hands "Hidden" card (Tasks 1, 9).
  - "Calls made after review" › "Editor behaviour": static canvas copy and the overlay updating on release (Task 7 `kv-page`); undo bound to the document, counts never rolled back, and import/switch/delete undoable (Task 8 `kv-undo`, Task 9); no Knob in Insert (Task 8); the Topaz parity items, with DM Note import and export in the `DmNote` folder (Tasks 7, 8); mouse-button keys (Tasks 5, 8).
  - G1's left column "Layout cards" (anchor, reset position, reset counts): Task 7.
  - The G3 bug list's remaining items: Ctrl+T in the hub footer (Task 2), key names (Task 7), Korean labels (Task 10), stale docs (Task 10).
  - "uGUI stays only as fallback and behind a classic-menu link": Tasks 2 and 11.
- **Placeholder scan.** Rows are named through the inventory by line, and the parity table carries each row's range from its line. Mirrored internals are found by the compiler under part A's rule. No step says "as needed" without a check that fails otherwise.
- **Type consistency.**
  - `TopazSuiteDoor` members are used the same way in Tasks 2, 7 and 9.
  - `KeyLayoutHiding.Allows(object, LayoutGroup)` and `IKeyLayoutHiding.CanHide(LayoutGroup)` match between Tasks 1 and 7.
  - `KeyViewerPage.Editor`/`Model`/`OpenSwitcher`/`ToggleSwitcher` are used the same way in Tasks 7–9.
  - Captures go through part A's shim `KeyCaptureService` (no Facet type) in Tasks 2, 5 and 8; placement writes `DmOffsetX`/`DmOffsetY` as part A's `KvGlobals` defines them (Task 8).
  - `TopazSuite.Apply`/`Applied` match the parity checks in Tasks 3–6.
- **Review Focus.** Each of the five has its named group: Tasks 2/11, 3–6, 8, 1/9 and 8.
- **Proportion.** Eleven tasks. Four are parity tasks of 40–90 rows each, driven by one table helper. The editor is mirrored, not rewritten.
- **Calls this part makes.**
  - The hub's "Edit layout" button opens Topaz's own Positions editor (`LocationEditor`), not PrismLib's shared layout editor, which plan 14's note named. Topaz describes no targets to the shared editor, and moving its targets there is not in the spec.
  - The scroll speed is Topaz's own setting (`MenuScrollSpeed`), like Quartz's `ScrollSpeed`. Plan 14's note expected a PrismLib-backed value, but PrismLib has no scroll-speed key (`P/PrismLib/Prism.cs` has `scroll.smooth` only).
