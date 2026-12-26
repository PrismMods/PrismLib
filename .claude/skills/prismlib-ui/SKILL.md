---
name: prismlib-ui
description: "PrismLib.UI on Facet: what moved to Facet, hosts and colours, widgets and SettingsPanel, drawn controls and Skin, cursors, window geometry, undo History, suite skin and themes, Words translation tables, fonts (files, 64px SDF, bold, FontFix), layers and popups, PrismLib's own settings (fps.show, anim.duration, scroll.smooth), performance, the uGUI migration plan, the update toast. Use before changing any PrismLib.UI window, widget, theme, font, translation or Prism setting."
---

# PrismLib.UI windows, widgets, themes, fonts and text (moved from CLAUDE.md)

`PrismLib.UI` stands on **Facet** (`../Facet`, its own repo; read `../Facet/README.md` and
`../Facet/CLAUDE.md`), a game-agnostic UI engine, `netstandard2.1`, shipped as `Facet.0.2.dll`.

- **What moved.** Surfaces and windows (`../Facet/Facet/Surface.cs`, `Window.cs`), theme and tokens
  (`Theme.cs`, `Tokens.cs`), input (`Input.cs`), key capture (`Core/KeyCapture.cs`),
  `Paint`, popups, the undo history, `Nav`, and the settings `Form` (`Form.cs`) now live in
  Facet. PrismLib.UI keeps every public type and signature and forwards to it; the Prism-only
  pieces stay here: `Words`, `Tokens` pushes from mods, `InputGate`, `DebugPanel`, the layout
  editor, `Toast`, `FpsCounter`, `RestartPrompt`.
- **Hosts.** `Toolkit/PrismHost.cs` makes the default host, named `PrismLib`, which wires Facet's log,
  language, geometry persistence and theme to PrismLib.UI's own `Ui.Log`, `Words`, `Window.Read/Write`
  and `Theme.Default`. A settings row is built under a per-owner host named `PrismLib/<owner>`,
  whose `Translate` calls `Words.T` with `Words.Owner` pinned to that owner (`Field.Owner` carries
  the name). One host per owner is what keeps `Surface.Relabel` and undo tooltips translating in the
  owner's table. `Host.Named` keeps the FIRST host of a name, and `Facet` is reserved.
- **Colours.** `Look` presets are copies; a literal colour written onto a Facet-built element sticks
  only after `Paint.Forget(e)`. `Ui.Text(color)` and `Ui.SetBorderColor` do that; do the same for
  any inline colour write on a Facet-built element.

- **Landmines.** The UI Toolkit landmines (SetActive, fonts, shrinking and scrolling containers,
  theme clipping, cursors, wheel, undo, Escape) now live in `../Facet/CLAUDE.md`, where Facet's
  rules keep them. Read it before touching a window's layout, fonts, scrolling or input.

Runtime UI Toolkit windows are used on 3.x (Unity 6); 2.6.0-2.9.8 run Unity 2022.3 and have every API
Facet needs, but no window has been drawn there yet (`docs/game-knowledge.md`, "Which Unity"). Styling is inline C#, never USS/UXML. Everything about how Facet-built windows behave is in
`../Facet/CLAUDE.md`. Landmines specific to PrismLib.UI:

- **The first Prism window drawn in a session costs ~85 ms more than any after it** — first run of
  the window, widget and UI Toolkit code, not glyphs (with every glyph pre-rasterised it was still
  91 ms; a second settings window took 17). So Facet's first `Surface` schedules
  `Facet.WarmUp.Run`: one throwaway window drawn off screen for 100 ms, half a second after load.
  The debug window's ListView still pays ~25–40 ms of its own on first open. Measured by
  LayoutProbe's `Perf.cs` ([perf] lines), 2026-11-06.
- **Long read-only text (a status, a path)** goes in a `SettingControl.Info` row, a wrapped label: a
  single-line `TextField` cuts text off at its width.

Migration is additive — new APIs land here, the mods adopt them screen by screen, nothing breaks at
once.

**Measured 2026-09-24:** ~13,000 lines of uGUI across the two mods, and the drift between their
copies is small — `UIBuilder` 615 differing lines of 4503, `UICore` 152 of 1312, `PageStack` 42 of
398, `Theme` 38 of 284, `DragHandle` 10 of 74. It is one framework copied twice, which is what makes
centralising worth it.

Ported so far: `Surface`, `Window` (drag/resize/scale/clamp), `Ui` primitives, `Tabs`, `Anim`,
`DebugPanel`, `Toast`. `Search` is in PrismLib.dll, not .UI — it is pure logic, so it is testable
offline and usable by the settings registry and dashboard too.

Order for the rest, each step leaving both mods building:

1. `Theme` → `Tokens`: mods push their accent in; delete two near-identical Theme files.
2. `PageStack` + the settings shell → a `Page`/`Nav` API over `Window`.
3. `UIBuilder` rows (toggle, slider, dropdown, colour, keybind) → `Ui` widgets. The big one; do it
   widget by widget, with Sapphire's settings page as the first screen to move.
4. `DragHandle` / `ResizeHandle` / `RoundedRectGraphic` / `PolyGraphic` → delete; `Window` and UI
   Toolkit's own styling replace them.
5. `FieldNav` → delete; UI Toolkit has focus navigation.
6. Mod-specific screens (Sapphire's editor palettes, Topaz's `GameUiEditor`/`LocationEditor`) stay
   in their mods, built on the shared widgets.

Done: step 1 (both Themes push their palette into `Tokens`, so a shared window wears the accent of
the mod that opened it; only the accent crosses); Topaz's `LogViewer` (268 lines) deleted — the shared debug window
replaced it.

Step 3 is under way: `Widgets` (labelled rows — toggle, slider, int slider, choice, text, action,
danger, header) and `SettingsPanel`, which renders whatever the mods DESCRIBE through
`ModHandle.DescribeSettings`. Both mods now declare a real slice of their settings, so the schema
from stage 1 finally has a renderer and `Search` spans them. **Alt+P** opens it (**Alt+D** for the debug window; Prism chords are Alt+key because the editor owns Ctrl chords — Ctrl+S saves the level); the mods'
own uGUI panels are untouched, so this is additive until each screen moves across.

`SettingsPanel` takes its own `SettingRow`, not `PrismLib.SettingEntry`, for the same reason
`DebugPanel` takes `DebugTab`: PrismLib.UI must not reference PrismLib.dll. The bridge converts.
Its sidebar has one page per `SettingRow.Page`, merged over all owners (PrismLib's: General, Screen,
Shortcuts); `Matcher` is kept for old mods and never asked. To see it without the game: PrismPreview's `tools/prism.sh`.

Widgets so far: `Toggle`, `Slider`, `IntSlider`, `Choice`, `Text`, `Action`, `Danger`, `Colour`,
`Key`, `Section`, `Header`, `Spacer`. Still to port from `UIBuilder`: `NavRow`/`NavCard`/`CardGrid`
(navigation shells — they belong with step 2), `Segmented`, `CycleSelector`, `AccentSwatches`.

Drawn by hand rather than using UI Toolkit's own: `Toggle` (its `Toggle` is a tick box), `Choice`
(its `DropdownField` menu) and `Colour`. The first two are styled by the theme style sheet a runtime
mod does not have, so they would come out unstyled; `Colour` is three channel sliders instead of
Sapphire's 485-line procedural wheel, because typing an exact value is easier than aiming at one.

**Cursors are drawn, and the swap is GLOBAL.** USS `cursor` keywords are editor-only and a runtime
mod has no cursor assets, so `Cursors` draws them in code and swaps through
`UnityEngine.Cursor.SetCursor` on pointer enter. There is no per-element cursor at runtime, so every
element that sets one must clear it on exit AND on `DetachFromPanelEvent` — a panel hidden while the
pointer is over it would otherwise strand the cursor in that shape. Only the ambiguous ones get one:
a resize edge and a text field look like anything else until the cursor says otherwise, while a
button already looks like a button and the pointing hand is a web convention, not a desktop one.

**Built-in controls have NO appearance.** UI Toolkit styles `Slider`, `TextField` and `ScrollView`
from the default theme style sheet, which is an asset a runtime mod cannot have. `Toggle` and the
dropdown were cheap to draw by hand; these are not — their dragging, focus and scrolling logic is
worth more than their looks — so `Skin` sets inline styles on their named parts
(`unity-base-slider__tracker`, `unity-base-slider__dragger`, `unity-base-text-field__input`). Those
names are Unity's: a rename makes a control invisible again, so every lookup is null-checked, and
`Skin.When` waits for `AttachToPanelEvent` because the parts do not exist until the control joins a
panel.

**Window geometry** persists through `Window.Read`/`Window.Write`, host-supplied delegates —
PrismLib.UI cannot own a file. Each mod writes `PrismWindows.txt` beside its own data, flat
`key=value`, flushed at most once a second because a drag writes on every frame. Deliberately not
the mod's XML settings: a mid-write crash must not be able to corrupt real settings.
Window position and size no longer cross a game restart (user, 2026-12-14): `PrismHost` and the suite menus'
hosts (Topaz, Sapphire, CamDisplay) drop `window.*` keys both ways, Facet keeps a dragged rect in memory for
the run, and a window with nothing stored opens centred. The other keys (menu page, tabs) still persist.
`SuiteAdapter.HubCentred` (Topaz) also centres the hub each time it shows again.

**Undo/redo (`History`) is session-wide and by VALUE.** Every widget records how to put its change
back and how to do it again; nothing snapshots a mod's settings object, which may be large and
diffing it per keystroke is both slower and less exact than remembering the one number. Two rules
keep it honest: `History.Applying` must suppress recording while an undo runs, or the widget's own
change handler pushes a fresh entry and undo becomes inescapable; and consecutive changes to the
same key within `CoalesceSeconds` merge, keeping the FIRST undo and the LAST redo, so a slider drag
is one step instead of sixty. After an undo or redo Facet re-reads every visible surface's
controls in place (its `Refresher`), so a window shows the restored value without a rebuild;
`History.AfterApply` is only an extra hook for a mod's own panel.

**Nothing in a built-in control is positioned without the theme.** Both a slider's tracker AND its
dragger are laid out by the default style sheet, so each has to be placed by hand against the drag
container's midline. Fixing only the dragger moves the mismatch instead of removing it — the track
was not centred either.

**Fonts load from FILES, then by family name** (`Surface.FileFontAsset`). A family+style FontAsset only
works while TextCore can find that family again — it reloads the face by name whenever it adds
glyphs, and on Steam Linux Runtime that reload asks for "DejaVu Sans" / "Regular", which
fontconfig's "Book"-tagged DejaVu does not answer to: the asset built fine, then every label drew
nothing. Inside the runtime container the game sees its own DejaVu under `/usr/share/fonts` and the
host's fonts under `/run/host/usr/share/fonts`. Every panel also gets one shared `PanelTextSettings`
whose default font is ours and whose fallback list is empty — left null, UI Toolkit falls back to a
built-in default that does the same failing OS lookup.

**Every Prism window wears the suite skin (`Suite`); each mod keeps its accent.** Every theme
PrismLib.UI makes is shaped by `Suite` when it is made (`Theme.Default` and `new Theme()` wear it whole;
`Theme.FromAccent` takes the sizes and looks, not the colours): Celestine's neutral greys, window corners of 6 and
control corners of 3 (switches are pills), no cards and no lines between rows, the accent only on state,
and every field of Facet's `Sizes` and `Looks`. `SuiteChrome` dresses the window frame (drawn undo and redo, a "Close"
button, the diagonal grip, section headings as written), and `Suite.FullSize` (1.25) is what a mod's 100% draws at. The neutrals are the suite's: of a mod's `PushTokens`
only `Tokens.Accent` reaches a window (Default reads it live). Sizes come from `Tokens` when a theme is
made, so set them before. `FromAccent` keeps Quartz's derived colours in the suite's sizes and looks;
`Recolour` on a suite theme re-dresses it in the suite and sets the accent. Widgets read `Theme.For(element)`: the nearest
themed ancestor (a Surface, a popup card that took its anchor's), else the `Theme.Use` scope being
built, else `Theme.Default`. Panels build their window in the constructor, so bridges build them inside
their own scheme (`Wearing(() => new SettingsPanel(…))`); setting `.Theme` afterwards misses the
chrome. A theme another host made is never dressed; a Facet-native host (Quartz) dresses its own with
`Suite.Wear(t)`, then sets `Role.Accent` and `Role.Focus` (and `t.Notify()` on a later change).

**Text goes through `Words.T`** — `Ui.Text`, `Ui.Btn`, row labels and tooltips, setting rows on
intake — so page code never calls it. English is the key. **A string is translated only by the
table of whoever wrote it**: English keys carry no context, so CamDisplay's "Undo" (remove the
camera patch) once came out as the editor's 실행 취소 from PrismLib's table. PrismLib.UI's own
Korean table answers only `Words.Own`/`OwnF`, which PrismLib's code calls for its own literals
(write new ones that way), plus rows PrismLib registers itself and the shared "Prism · Settings"/
"Prism · Debug" titles. A settings row is built with `Words.Owner` set to its mod, so only that
mod's translator answers (a translator belongs to the assembly its delegate was compiled in, which
is named after the mod), and a mod with no table shows English. Outside rows, every mod's
translator (`Words.AddTranslator(Loc.T)`) answers in order. `Words.Language` comes from the
bridge's language setting. A
duplicate key in that table's initializer would throw from the static constructor and take every
string with it — check with `sed -n '/Korean = new/,$p' PrismLib.UI/Toolkit/Words.cs | grep -o '{ "[^"]*",' | sort | uniq -d` (the Korean table only: the `Shared` set above it would print a false hit).

**Fonts are sampled at 64px, not at the size they draw.** 14–16px SDF masters with 9px padding were
magnified by the panel scale (1.4 at 1440p) and a Retina backing scale, and every Prism window's text
came out blurry; 64/6 fixed it (confirmed in-game 2026-11-05). Keep padding near a tenth of the size.

**Bold is a real face, not faux bold.** The bold file is attached as weight 700
(`fontWeightTable[7].regularTypeface`); without it UI Toolkit dilates the regular SDF glyphs, which
came out smeared on every header.

**UMM's window showed blank or borrowed text on Linux — fixed by `FontFix`.** UMM's IMGUI font is a
dynamic OS font ("DejaVu Sans"); TextCore builds a FontAsset for it with the style hard-coded to
"Regular", and fontconfig tags DejaVu's regular weight "Book" (often the only family in the Steam
runtime). Every label failed every frame — ~10,000 "Unable to find a font file" lines a second — and
the window, with nothing of its own to draw, showed whatever TextCore generated last (a Prism label,
then the FPS counter on every label). `FontFix` patches `FontAsset.CreateFontAsset(family, style,
size)` (through the mod's Harmony, like InputGate): a "Regular" miss retries "Book"/"Normal"/…, and
every result, misses included, is cached. Measured: errors 10k/s → 0, UMM text back.

**Layers.** `Surface` takes a `Layer` (Window, Popup, Modal, Tooltip); each owns a band of
`PanelSettings.sortingOrder` (30000/31000/31500/32000), so raising a window never lifts it over an
open popup. Facet's window stack is kept in (layer, raise) order. A uGUI canvas sorted higher than
the panel still draws on top — Topaz's uGUI menu covers popups, which is correct, not a band failure.

**Popups** (`Popup.Open`, `Popup.Menu`) share one Popup-layer surface, sit under their anchor (above
it when there is no room), take the anchor's window scale, and close on an outside click (a
transparent catcher under the card), on Escape, when their window hides, or when the anchor leaves
the panel. Place from the PANEL's size — a just-shown surface has no layout yet.

**PrismLib has settings of its own** (`PrismLib.Config`: key=value in `<mods root>/PrismLib/settings.txt`,
beside the DLL). They are described under an owner "PrismLib" that is NOT a loaded mod, at
`Order = int.MinValue`, so they come first in Prism · Settings. The first is `fps.show`: the FPS
readout moved out of Topaz (and Quartz) into `FpsCounter` — bottom-right, where Topaz's sat — on
the new `Layer.Hud`, which is never in Facet's window stack, never counted as open, never closed by
Escape and never blocks input. Bridges call `FpsCounter.Tick(setting)` every frame; it counts a frame
once even with two mods ticking. Topaz carries an old `ShowFps = true` across once.

The second is `anim.duration` (0-400 ms, default 120): Facet's shared animation speed is the setting
/ 120, and it reaches only Facet-built windows, never a mod's old uGUI menus. PrismLib.dll cannot
reference Facet, so each bridge copies `Prism.AnimDuration` into `PrismLib.UI.Toolkit.Anim.Duration`
every frame, as `fps.show` is handled: Topaz's `PrismBridge.TickAnim` is the model (called at the top
of `TickDebug`; CamDisplay calls it first in `Tick`). Both calls sit behind NoInlining and one
catch, since an older PrismLib or PrismLib.UI may be the one loaded; list `TickAnim` among
check-bridge's ungated methods.

The third is `scroll.smooth` (on by default, in the Animation group after `anim.duration`): every Facet
window glides to where the mouse wheel sends it. It reads off only when the stored value, trimmed, is
"0" or "false" (any case); missing, empty or garbage reads on, so not `Config.GetBool`, which reads
garbage as off. Bridges read `Config.Get(Prism.SmoothKey)` and parse it by that rule themselves rather
than call `Prism.SmoothScroll`, which a published 0.3.12 install lacks (the `RestartKey` precedent).
Each bridge copies it into `PrismLib.UI.Toolkit.Anim.SmoothScroll` every frame, which writes Facet's
shared `Facet.SmoothScroll` only on a change. Since every bridge rewrites that switch each frame, a
check sets `scroll.smooth` through Config and makes the bridge's copy in the frame it steps, never
Facet's flag alone (LayoutProbe's `SuiteSmooth`).

The Loading screen group (`load.logo`, `load.bar`; Mac only, on by default when Sapphire is installed) switches
the two parts of `LoadBar`, which came from Sapphire: `PrismGate` installs its patches and ticks
it, each bridge copies both switches every frame (`CopyLoading`, its own catch: newer than 1.1.3.0).
`LoadBar.Hold`/`Show`/`Status` are for a mod that loads something ahead of the game (Sapphire's decorations).
`LoadTimes` keeps how long each load took, which is what the bar fills by.

The Window group (after `update.restart`) changes the game's own Resolution row, whose list on a MacBook
has no 16:9 size. `window.sizes` (text) adds sizes to it; `window.ratio` ("16:9", empty = every shape)
hides the other shapes, the game's own sizes included. `WindowSizeMath` parses and filters (pure, tested in
`PrismLibTest`; a shape matches within 3%, wide enough for 21:9 screens and still clear of a notched Mac's
1.54); `WindowSizes` holds the three patches, applied by a mod through `PrismGate` (Topaz: `MainClass`)
like `InputGate` and `FontFix`. Bridges copy both keys into `WindowSizes.List` and `.Ratio` every frame
(`CopySizes`), with no fallback: a null list means never set and reads as the default, "" means none. The
default text exists twice (`Prism.WindowSizesDefault`, `WindowSizeMath.Default`) because PrismLib.UI cannot
see PrismLib.dll; a test keeps them equal. Only sizes that fit are added: the work area minus the title bar
in a window, the display in full screen. The size in use is never filtered out, or the row would show the
nearest other one as if it were picked. The patches never apply a size themselves. Game side:
`docs/game-knowledge.md`, "Window size and the Resolution setting". Verified in game 2026-12-24 (Celestine,
Mac): list, walk, pick, relaunch, full screen, live edits, filter, mods off and on, an older PrismLib.UI
loaded first.

**Performance, measured 2026-10-25** (frame-time probe, Linux, fast CPU): windows add nothing per
frame once built (10.0 ms avg / 12–14 ms worst at 100 FPS, open or closed); first open is one
80–100 ms spike. The debug window used to re-read, re-split and `Rebuild()` its list every second —
now it skips while the tab's file and the view are unchanged and `RefreshItems()` in place, with line
numbers formatted only for bound rows. The big Linux lag source was the font failure above (UMM's
window, and PrismLib's own panels before fonts were loaded from files) — ~10,000 log lines a second.
Changing UMM's `UIFont` does not help (in the runtime UMM resets it to the only family it can see),
and neither does `GUI.skin.font` (UMM overwrites it in ScaleGUI).

**Steps 2, 4, 5 and 6 are blocked behind 3**, and doing them early breaks things rather than
helping: a page shell has nothing to put on it before the widgets exist, and `DragHandle`,
`ResizeHandle`, `RoundedRectGraphic`, `PolyGraphic` and `FieldNav` are still what every uGUI panel
in both mods is built from. Step 3 first, widget by widget.

**A mod updates itself with `ModUpdate`** (Stats, CamDisplay; Topaz, Sapphire and Quartz have their own):
the rules are in `Toolkit/UpdateFeed.cs`, without Unity, and tested by `tools/check-update.sh`.
`Auto = true` (Stats) installs without a click, for the next start; the internal `ModUpdate.From` can point it at a made-up feed.

**The update toast stays uGUI on purpose.** `ToastStack` is a cross-mod convention keyed on a
`Canvas` NAMED `<Mod>UpdateToastCanvas`, and Quartz already follows it. A UI Toolkit panel has no
Canvas, so porting the toast would make our card invisible to Quartz's scan and the two would
overlap again — the exact bug the convention exists to prevent. That is also why PrismLib.UI still
carries `RoundedRectGraphic`.

## Animated full pages (`Toolkit/Reel/`)

`ReelStage` is the moving, page-by-page look of Quartz's credits for any mod, with colours passed in as a
`ReelLook`: give it a list of `ReelSection`s (one page each, `Arrange` for layout, `Pose` for a moment in time).
Ready parts: `ReelLetters`, `ReelHeading`, `ReelClouds`, `ReelShards`, `ReelPattern`, `ReelTile`, `ReelBand`,
`ReelBands`. `Jump(page, time)` with `Still` holds one moment for a picture. `new ReelStage(root, pages, brisk: true)`
turns pages in half a second at one notch of the wheel, with thin marks for dots. Used by the Stats mod (`Stats/UI/`),
which has a plain look of its own and none of the parts above except the stage, `ReelKit` and `ReelSection`. Quartz still has its own copy in `Quartz/UI/FacetUi/CreditsReel`.

**Large text has round, chewed corners.** Facet samples its fonts at 64 px; drawn at 200 px and more, every corner of a letter turns
round. `Stats/UI/Big.cs` makes a second `FontAsset` from the same file (`m_SourceFontFilePath`, 180 px, padding 12, atlas 2048)
with the panel's bold face as its fallback, and gives it to headlines and large numbers only. Its glyphs' `horizontalBearingX`
is the empty strip to take off when large text should stand exactly on an edge.

**Moving many elements in every frame.** `ReelKit.Box`/`Text` set `UsageHints.DynamicTransform | DynamicColor`, and the element
that carries all pages has `GroupTransform`. Measured on 13 pages at 3024x1832 (M3 Pro, frame rate uncapped, 95% frame while a
page turns): 6.5 > 2.6 ms, 4.8 > 2.0 ms, together with the next three. `usageHints` can only be set before the element is on a
panel; afterwards Unity throws. Roll digits by sliding a strip of 0-9, not by setting `text`; slide a bar (`translate`), not its
`right`; give parts that change colour an element each, not one `generateVisualContent` redrawn per frame.

**Sapphire limits the editor's frame rate** (`Util/EditorIdle.cs`: default 60, the user's 30 fps) after 1 s without input, also
under an open window, so an animation there jerks. Stats writes `Sapphire.EditorIdle._lastActive` while it is open. Never save and
put back `targetFrameRate`/`vSyncCount` around a window: opened while limited, that keeps the limit for good.

Measure motion, not a page at rest: `Stats/Stats/Dev/SelfTest.cs`, mode `speed`, times each frame.
