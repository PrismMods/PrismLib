# 16:9 and custom window sizes in PrismLib (plan 22) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (light run). Steps use `- [ ]`.

**Goal:** let the player run ADOFAI in a true 16:9 window on a Mac, picked from the game's own Resolution setting, so recordings fill a YouTube frame. Any Prism mod brings it.

**Architecture:** PrismLib.UI adds the missing sizes to the list behind the game's Resolution row. The game still applies the size and Unity still saves it. The patch is installed once per process by whichever Prism mod comes first, exactly as `InputGate` and `FontFix` are. The sizes come from one new PrismLib setting, a text list the player can edit.

**Tech Stack:** C# in `PrismLib` (setting), `PrismLib.UI` (patch), `bootstrap/PrismGate.cs` (install), one bridge line per mod. xbuild and mcs.

**Spec:** the user's request (2026-12-23), their decision that it belongs in PrismLib, and the findings below. There is no separate spec.

**Status:** plan only, nothing built. The assumptions it rests on were tested in the game on 2026-12-24 (see "Tested in game"). "Unverified" marks what is still open.

---

## Stopgap: no mod needed (tested, works)

Unity's launch arguments can ask for a 2560x1440 window. Tested on this Mac: the window opened at 2560x1440 plus title bar, and the game saved that size when it quit. The arguments were passed through Steam's command line, not typed into the Launch Options box.

1. Quit the game.
2. In Steam, open **Library**, right-click **A Dance of Fire and Ice**, and choose **Properties...**
3. On the **General** tab, click in the **Launch Options** box and press **Cmd + Right Arrow** to go to the end. Leave the text that is already there: it loads the mods.
4. Type a space, then: `-screen-width 2560 -screen-height 1440 -screen-fullscreen 0`
5. Close the window and start the game as usual (Steam or Celestine Client).
6. Don't touch **Resolution** in the game's settings. It will still say 2560x1600, because the game shows the nearest size it knows. Confirming another size there puts you back at 16:10 until the next launch.
7. Quit the game once. The size is saved now, so you can remove the text you added in step 4: the game reopens at 2560x1440 without it.

**Check it:** press **Cmd + Shift + 4**, then **Space**, then hold **Option** and click the game window. The screenshot should be 2560x1496: 1440 of game plus a 56-pixel title bar.

**In OBS:** add a **macOS Screen Capture** source, set it to capture the game's window, then hold **Option** and drag the top edge of its red box down until the title bar is gone. Press **Cmd + F** to fit it to the canvas. The canvas here is already 1920x1080, so the game fills it with no bars.

**Shortcut without Steam:** with the game closed, run this once in Terminal (tested, works). It edits the size Unity saved, for a game that is already windowed and 2560 wide, as on this Mac:

```bash
defaults write com.7thbeat.adofai "Screenmanager Resolution Height" -int 1440
```

**To undo either one:** remove the added launch text if it is still there, then pick any size in the game's Resolution setting and confirm it.

Why the arguments should get through: `.celestine-launch.sh` ends in `run.sh "$@"`, `run.sh` passes unknown arguments to the game, and Celestine Client keeps whatever follows `%command%` when it rewrites the launch options (`core/lib/src/platform/steam_config.dart:548-560`). "Play without Steam.command" ignores launch options and opens at the last saved size.

---

## Findings

### 1. How the game picks a size (ADOFAI 3.4.0 IL)

| Where | What it does |
|---|---|
| `SettingsMenu.get_resolutions` (private) | `Screen.resolutions` grouped by (width, height), first of each group. This is the whole list. |
| `SettingsMenu.UpdateSetting`, `"resolution"` | Left/right only previews: the row has `deferUpdate`, so the choice sits in `PauseSettingButton.CachedValue` and is dropped when the row loses focus. Confirming calls `Screen.SetResolution(w, h, Screen.fullScreenMode)` in the same call and stores `resolutionIndex`. |
| `SettingsMenu.UpdateSetting`, `"fullscreen"` | Sets `Screen.fullScreenMode` to `FullScreenWindow` (1) or `Windowed` (3). Never exclusive. |
| `SettingsMenu.NearestResolution` | With no choice made yet (`resolutionIndex` = -100), the row shows the listed size closest to the real one. |
| `ADOStartup.FixResolution` | Only acts below 640x360 (resets to 640x360 windowed), or on a Steam Deck. |
| `ADOStartup.ForceResolutionOnLofi` | 800x400 windowed, only when `GCS.lofiVersion`. |
| Others | `mobileResolution` (percent, mobile), `scrBenchmark` (benchmark scene), `MobileMenuDebug`. No scene change re-applies a size. |

- **Saving:** the game stores nothing itself. Unity does, in `~/Library/Preferences/com.7thbeat.adofai.plist` (`Screenmanager Resolution Width/Height`, `Fullscreen mode`, `Window Position X/Y`), and restores it at launch.
- **Why 16:9 is missing:** `Screen.resolutions` returns only the display's full-screen modes. Read in the game on this MacBook Pro, the ten sizes are 1512x982, 1920x1200, 2048x1280, 2048x1330, 2294x1432, 2294x1490, 2560x1600, 2704x1690, 2704x1756 and 3024x1890: all 1.54 to 1.60 wide. None is 1.78.
- **Why dragging can't fix it:** the game was built with `resizableWindow` = 0 (hand-decoded from `globalgamemanagers`; the neighbouring fields line up with their known values).

### 2. Do arbitrary sizes work on macOS?

- **Yes by the docs.** `Screen.resolutions` page: only exclusive full screen needs a listed size, and "All other full-screen modes support arbitrary resolutions". Exclusive mode is Windows-only. Tested here: every size in the table below was applied to the pixel, except that an odd height is rounded up (3024x1701 became 3024x1702).
- **Sizes are pixels, not points.** Measured with the game running: saved size 2560x1600, window 1280x828 points at 2x. That is 1280x800 of game plus a 28-point title bar. `macRetinaSupport` = 1.
- **What fits here:** the usable area is 1512x944 points (Dock hidden). The menu bar and notch are above it, so a window never meets the notch.

| Size (pixels) | Window in points, with title bar | On this display |
|---|---|---|
| 1280x720 | 640x388 | fits, small |
| 1920x1080 | 960x568 | fits |
| 2560x1440 | 1280x748 | fits, recommended |
| 3024x1702 | 1512x879 | largest 16:9 that fits |
| 3840x2160 | 1920x1108 | too big, needs a larger display |

- **Too big:** tested at 3840x2160. Unity does not shrink it. The window is centred, the title bar stays just under the menu bar, and the picture hangs off the left, right and bottom.
- **Full screen at 16:9:** tested at 2560x1440. The picture keeps its shape, with black bars above and below, and nothing is cut off or under the notch. Going back to windowed restores 2560x1440. Good for playing, but a recording then needs both bars cropped.
- **OBS:** the capture should be the window at 2x, title bar included (2560x1496). Unverified, so the steps above crop by eye instead of by number.

### 3. What depends on the window's shape

- **Levels:** the camera's height is fixed, so a wider window shows more at the sides. 16:9 is the shape the game is designed around: 1.7778 is the constant in level select, minigames and `scrScaleByAspectRatio`. At 16:10 level select zooms out a little; at 16:9 it does not.
- **Render texture:** `scrCamera.camRT` is remade whenever the screen size changes.
- **Some set-piece scenes** (`NewLife`, `ThirdSun`, `Mawaru`, `SingSing`, `DivineIntervention`) read the shape once in `Awake`. Change size in a menu, not mid-level.
- **Editor:** `UpdateCanvasScalerResolution` runs on `Start` and on UI zoom only. Resizing with the editor open leaves its UI at the old shape until you zoom the UI or reopen it.
- **Prism menus** (Facet) scale from 1920x1080 on both axes. At 2560x1440 they are about 5% smaller than at 2560x1600. At 1280x720 their text is half the size it is at 2560x1440.
- **Overlays:** Quartz and Topaz scale saved positions by the change in width and height (`OverlayCalibration`), and CamDisplay recomputes its box. They should keep their relative place (Quartz's did not until the fix under "Built"). Sapphire's render height follows `Screen.height`.

## Tested in game (2026-12-24)

ADOFAI 3.4.0 with Celestine, Sapphire, Topaz and Quartz, on this MacBook Pro, with a throwaway probe mod that has been removed. Window sizes were also read from outside the game.

| Question | Result |
|---|---|
| Launch arguments at an unlisted height | Work. 2560x1440, saved on quit |
| `defaults write` of the height | Works. The next launch opened at 2560x1440, same place |
| `SetResolution`, windowed: 1280x720, 1920x1080, 2560x1440, 2880x1620, 3840x2160 | Exact |
| 3024x1701 | Became 3024x1702 |
| `Screen.mainWindowDisplayInfo` | In pixels: display 3024x1890 (without the notch strip), `workArea` 3024x1888 |
| Full screen at 2560x1440 | Black bars, not stretched, nothing under the notch |
| Quartz's saved overlay layout | Read as unchanged here, but wrong: see "Built" |

## Design

**Home: PrismLib (user, 2026-12-23).** It suits the code already there. PrismLib has suite-wide settings of its own (`fps.show`, `anim.duration`, `scroll.smooth`), and PrismLib.UI already patches the game through whichever mod loads first. The player gets the sizes with any Prism mod, two mods never add them twice, and it does not wait for Quartz's unmerged `facet-preview`.

| Piece | Where | Why there |
|---|---|---|
| Setting `window.sizes` | `PrismLib/Prism.cs`, `DescribeOwnSettings` | One value for every mod, in `settings.txt`, shown first in Prism · Settings (Option + P) |
| Patch and size check | `PrismLib.UI/Toolkit/WindowSizes.cs` | Needs Unity, which `PrismLib.dll` must not reference |
| Parsing and fitting | `PrismLib.UI/Toolkit/WindowSizeMath.cs` | BCL only, so `PrismLibTest` can compile it, like `LayoutMath` |
| Install | `bootstrap/PrismGate.cs`; Topaz's own lines in `MainClass.cs` | PrismLib.UI has no Harmony |
| Passing the setting across | Each mod's `PrismBridge` | PrismLib.UI must not reference `PrismLib.dll`; `scroll.smooth` is the model |

**One setting instead of three.** The row is a text list, `1280x720, 1920x1080, 2560x1440, 3840x2160` by default. Adding `2880x1620` is the custom size, and clearing the row turns the feature off. There is no Apply button: a size the player adds shows up in the game's Resolution row, where the game itself previews and applies it. PrismLib therefore never resizes the window.

**Options not taken**

| Option | Why not |
|---|---|
| Launch arguments only | One fixed size, forced every launch, easy to break the mod loader's text |
| A resolution page of our own | Rebuilds what the game has, two places to set one thing |
| One mod's own patch (Quartz, Sapphire...) | Only that mod's players get it; copies in several mods would fight over one list |
| Borderless window | Unity's `-popupwindow` "isn't supported on macOS" and there is no API for it. Restyling the native window by hand risks the keyboard: a plain borderless `NSWindow` refuses focus (measured). Cropping the title bar in OBS records the same picture. |

**Windows and Linux** get it for free: same list, same patch, no Mac-only code. Untested there. Most of those displays already list 16:9.

## Global Constraints

- PrismLib work goes on `main`. Follow `agents/commits.md` (no AI co-author lines). xbuild, never `dotnet build`, for PrismLib.
- **Do not start until the uncommitted work in `PrismLib/Keys.cs`, `tools/PrismLibTest.cs` and `docs/game-knowledge.md` is committed.** Tasks 1 and 4 edit the last two.
- `PrismLib.dll` stays plain BCL. PrismLib.UI must not reference `PrismLib.dll`, Harmony or `Assembly-CSharp`; reach game types by reflection, as `InputGate` does.
- `bootstrap/*.cs` is vendored: every copy must stay byte-identical (`tools/check-vendored.sh`). Old C# only.
- **`WindowSizes` is a new type, and another mod may have loaded an older PrismLib.UI first.** Name it only inside `NoInlining` methods behind their own `catch`. If `PrismGate.Tick` named it directly, that older copy would stop `InputGate` and `FontFix` from installing too.
- Offer only sizes that fit the display, 640x360 or larger. If the display's size can't be read, leave the game's list alone.
- Sapphire, Topaz and `facet-preview` hold other sessions' uncommitted work (Sapphire's includes `MainClass.cs`). Commit only this plan's changes.
- Plan 21 (MelonLoader builds) also edits Sapphire's and Topaz's `MainClass.cs` and `PrismBridge.cs`. Run Task 4 before or after it, not at the same time.
- The user decides versions and releases.

## Review Focus

- An older PrismLib.UI loaded first: no error every frame, `InputGate` and `FontFix` still install, the sizes are simply absent.
- The mod that installed the patch is switched off: another Prism mod takes over, or the game's own list returns. The row never throws.
- The game moved to a smaller display: sizes that no longer fit leave the list.
- Garbage, empty or enormous numbers in the text list: no exception, valid entries still work.
- A game build without these `SettingsMenu` members (2.x): one log line, no patch.

---

### Task 1: Size rules

**Files:** Create `PrismLib.UI/Toolkit/WindowSizeMath.cs`; add it to `PrismLib.UI.csproj` and to the `mcs` test line in both `dev.sh` and `release.sh`. Test in `tools/PrismLibTest.cs`.

**Produces:**

```csharp
public static class WindowSizeMath {
    public const string Default = "1280x720, 1920x1080, 2560x1440, 3840x2160";
    public const int MinWidth = 640, MinHeight = 360; // below this the game resets its window at startup
    public const int TitleBar = 64;                   // 56 px on a Retina Mac, with a little spare
    public static List<int[]> Parse(string text);     // every WIDTHxHEIGHT in the text, in order; null reads as Default
    public static List<int[]> Extra(ICollection<int[]> listed, string text, int areaWidth, int areaHeight);
}
```

- [x] **Step 1: write the failing tests.**
  - `Extra` with {1920x1200, 2560x1600, 3024x1964}, text null, area 3024x1824 gives exactly 1280x720, 1920x1080, 2560x1440.
  - Area 3840x2160 also gives 3840x2160. Area 0x0 gives nothing. Text `""` gives nothing.
  - A listed 1920x1080 is not repeated, and neither is a size written twice.
  - `Parse("2880x1620, 2560 X 1440;1920×1080")` gives those three.
  - An odd height is rounded up to even, as happens on a Retina Mac: `3024x1701` gives 3024x1702. The 640x360 minimum is checked first, on the size as typed.
  - `abc`, `2560`, `639x360` and `99999999999x1` add nothing and don't throw; `abc, 1280x720` still gives 1280x720.
- [x] **Step 2:** compile and run the test with the `mcs` and `mono` lines from `release.sh`, not `dev.sh` (it installs into the game). It fails on the missing type.
- [x] **Step 3:** implement both methods.
- [x] **Step 4:** the test passes.
- [x] **Step 5:** commit `feat: add size rules for extra window sizes`.

### Task 2: The setting

**Files:** Modify `PrismLib/Prism.cs`, `PrismLib.UI/Toolkit/Words.cs`, `README.md` (its list of PrismLib's own settings). Test in `tools/PrismLibTest.cs`.

**Produces:** `Prism.WindowSizesKey` = `"window.sizes"`, `Prism.WindowSizesDefault` (same text as `WindowSizeMath.Default`).

- [x] **Step 1: failing tests.** The two defaults are equal. The entry is listed after `update.restart`. `Get` returns the default when nothing is stored, and `""` after `Set("")`.
- [x] **Step 2: add the entry.** `SettingKind.Text`, page `PrismLib`, group `Window`, `Order = int.MinValue + 4`. Label: "Extra window sizes". Tooltip: "Added to the game's Resolution setting when they fit your screen. Add your own, like 2880x1620, or clear this for none. 16:9 sizes suit YouTube." Keywords: resolution, window, size, 16:9, record, youtube, obs.
- [x] **Step 3:** add Korean for the label, group and tooltip in `Words.cs`.
- [x] **Step 4:** tests pass. Commit `feat: add a setting for extra window sizes`.

### Task 3: The patch

**Files:** Create `PrismLib.UI/Toolkit/WindowSizes.cs` (and its csproj line). Modify `bootstrap/PrismGate.cs`.

**Consumes:** Task 1. **Produces:** `WindowSizes.List` (string; null reads as the default), `WindowSizes.EnsureInstalled(string owner, Action<MethodBase, MethodInfo, string> patch)`, `WindowSizes.Uninstalled(string owner)`. The last two behave as in `FontFix`.

- [x] **Step 1: the area (values are in pixels, tested).** From `Screen.mainWindowDisplayInfo`: `workArea` minus `TitleBar` of height when `Screen.fullScreenMode` is `Windowed`, otherwise the display's `width` and `height`.
- [x] **Step 2: postfix on `SettingsMenu.get_resolutions`.** Append `WindowSizeMath.Extra(...)` and sort by width, then height. Give new entries a default refresh rate: the game finds an entry again by comparing whole `Resolution` values, so they must be identical on every call.
- [x] **Step 3: postfix on `SettingsMenu.UpdateSetting`.** Set `resolutionIndex` back to -100 (`ref int ___resolutionIndex`). The game keeps an index into a list that can now change length, and would read past its end. At -100 it looks up the real window size each time. Nothing stale is left if the patches are later removed.
- [x] **Step 4: prefix on `SettingsMenu.UpdateSetting`,** for the row named `resolution` only: clear `CachedValue` when that size has left the list, or the game indexes at -1.
- [x] **Step 5: log once** on install, and once per size change: `Screen` size, mode, display size and `workArea`. The in-game checks need it.
- [x] **Step 6: `PrismGate.cs`.** Call `EnsureInstalled` from `Tick` and `Uninstalled` from `Shutdown`, each through its own `NoInlining` method and `catch`. After one failure, stop trying.
- [x] **Step 7:** both PrismLib projects build with xbuild, and `mcs` compiles the bootstrap as `release.sh` does. Commit `feat: offer 16:9 sizes in the game's resolution setting`.

### Task 4: The mods and docs

**Files:** each mod's `PrismGate.cs` copy (Sapphire `Util/`, CamDisplay `Util/`, Quartz `vendor/`), Topaz `MainClass.cs` beside its `InputGate`/`FontFix` lines (247-248) and wherever it calls their `Uninstalled`, and each `PrismBridge` where it copies `scroll.smooth` (Topaz `TickAnim` is the model; Quartz's is `PrismBridge.Smooth.cs`).

- [x] **Step 1:** copy `PrismGate.cs` over unchanged; `tools/check-vendored.sh` says `ok` for every copy. Quartz's copy is already one change behind today (its `Shutdown` leaves the patches in place), so there this also brings in that fix. In Topaz add the same two isolated calls.
- [x] **Step 2:** in each bridge, copy the setting every frame, behind `NoInlining` and a `catch` of its own: `WindowSizes.List = Config.Get(Prism.WindowSizesKey)`. Unstored gives null, which is the default.
- [x] **Step 3:** Quartz only: refresh `lib/`, run `tools/gen-stubs.sh`, and build the ML, UMM and stub flavours. `facet-preview` holds another session's uncommitted files, including stubs, so do Quartz last and commit only these files.
- [x] **Step 4:** `tools/check-bridge.sh` passes for all four mods (`NO_UI=1` for Quartz).
- [x] **Step 5:** add findings 1 and 2 to `docs/game-knowledge.md`, a paragraph to skill `prismlib-ui` beside the other settings, and the new API to the public docs in PrismWebsite.
- [x] **Step 6:** one commit per repo: `feat: offer PrismLib's extra window sizes`.

### Task 5: In-game run

`./dev.sh` installs PrismLib into the game, so run it and launch (skill `adofai-launch`) only when the player is not using the game.

- [x] 1. Settings > Resolution, windowed: 1280x720, 1920x1080 and 2560x1440 are listed once each, in order; 3840x2160 is not.
- [x] 2. Pick and confirm each. The logged `Screen` size matches exactly, and an Option window screenshot is that size plus 56 pixels of title bar.
- [x] 3. The logged `workArea` is 3024x1888, as in the test above.
- [x] 4. Hold right, then left, through the whole list. No step is skipped or stuck.
- [x] 5. Quit at 2560x1440 and relaunch: same size and place, and the row says 2560x1440.
- [x] 6. Turn Full screen on at 2560x1440: black bars, nothing stretched, the mouse lines up with buttons, nothing under the notch. Turn it off: the window comes back at 16:9. If the game ignores keys in full screen, that is the separate focus problem, not this change.
- [x] 7. Prism · Settings: add `2880x1620` and it appears in the game's row. `3840x2160` alone adds nothing here. Clear the row and only the game's sizes are left. Relaunch: the text is kept.
- [x] 8. With all mods on, the log shows one install. Switch off the mod that installed it: another takes over and the sizes stay. Switch every Prism mod off: the game's own list, no error.
- [x] 9. Repeat 8 with a size previewed and the row still focused.
- [x] 10. Put a released mod with the old PrismLib.UI beside an updated one: no repeated errors, and typing in a Prism window still doesn't reach the game.
- [x] 11. Play a level, open level select, and open the editor at 1920x1080 and 2560x1440. Check the HUD, Key Viewer, hand cam and each mod's menu for anything off screen.
- [ ] 12. OBS: capture the window, crop the title bar, fit to a 1920x1080 canvas. No bars on any side. Note the source size OBS reports.
- [ ] 13. With an external display if one is at hand: 3840x2160 appears where it fits. Unplug it, relaunch, and check that the title bar and settings can still be reached.

## Built (2026-12-24)

Tasks 1 to 4 are done and committed on main in each repo (Quartz: `facet-preview`); nothing is pushed or released. Checks 1 to 11 were run in game, started through Celestine Client, with a probe mod driving the game's own settings code.

- **Added on request (user, 2026-12-24): a filter by aspect ratio.** `window.ratio` in Prism · Settings: All, 16:9, 16:10, 21:9, 4:3. It hides the other shapes from the game's Resolution row, except the size in use. In game: 16:9 left 1280x720, 1920x1080 and 2560x1440; 4:3, which this display has none of, left only the size in use, and stepping was safe.
- **4, held keys:** simulated presses do not reach the game's input reliably, so the walk through the list went through the game's code; the player confirmed that the real arrow keys work.
- **8, everything off:** Quartz switched off in the loader keeps its Prism patches by its own design, so the sizes stay with it.
- **10:** typing in a Prism window beside the old copy was not tried.
- **11:** the title, settings and level 1-1 at both sizes; the editor at 2560x1440 only. The hand cam was not looked at (CamDisplay is not installed here).
- **12 and 13:** not run. They need OBS and an external display.
- **Found and fixed in Quartz:** changing the window size and then closing the game moved every saved overlay by the ratio of the sizes, with the game's own sizes too. The overlays are now placed again when the size changes, and Recalibrate Display no longer moves them.
- **Found and fixed in PrismLib:** headings in Prism · Settings stayed English when Quartz drew the window.
- **Left:** the row's field shows about three of the four default sizes; the rest scrolls. Facet has one fixed width for every text field.

## Shipping

Release PrismLib first, then the mods: their `release.sh` takes the latest published PrismLib. One updated mod is enough for a player to get the sizes, so the four need not release together.

## Getting back from a bad size

- Sizes that don't fit are never offered, so there is no countdown dialog.
- The game's own sizes stay in the same row, and a size there is only applied once confirmed.
- If the window can't be used at all, quit the game and run the line below. Unity then starts from the game's defaults. Deleting only these three keys keeps every other setting. Unverified.

```bash
for k in "Resolution Width" "Resolution Height" "Fullscreen mode"; do defaults delete com.7thbeat.adofai "Screenmanager $k"; done
```

- If check 13 leaves a window that can't be reached, add a startup check that picks the largest listed size that fits. It is left out until that happens.

## Decisions

- **Decided:** it lives in PrismLib (user, 2026-12-23).
- **Decided:** one editable list of sizes, not a switch with width and height boxes (user, 2026-12-23).
- **Open 1, the title bar:** crop it in OBS (recommended), or is a borderless window worth a separate experiment?
- **Open 2, releases:** the PrismLib version number, and which mod ships it first.

## Unverified

- The same launch text typed into Steam's Launch Options box. Only Steam's command line was tested.
- The mouse lining up with buttons in full screen at 16:9.
- Levels and the editor at 16:9: only the title screen was looked at.
- The size OBS reports for the window.
- The patch itself, under both Harmony versions and on game 2.x.
- Everything on Windows and Linux, and on an external display.
