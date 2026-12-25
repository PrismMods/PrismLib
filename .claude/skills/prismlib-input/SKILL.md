---
name: prismlib-input
description: "How Prism windows take keys, mouse and wheel from the game (InputGate, BlocksGameInput, Block/Exempt, icall mouse redirects), Alt chords on macOS (MacKeys, why Input.GetKeyDown drops Option letters), the game starting without the focus on macOS (MacFocus, why Application.isFocused is wrong then), wheel/trackpad scrolling causes, Escape handling (Ui.HandleEscape, ConsumeEscape), keybind capture, and Topaz's key block. Use when a chord, Escape, scrolling, clicks, or game-input blocking misbehaves, or before editing that code."
---

# PrismLib input: InputGate, MacKeys, wheel, Escape, keybinds (moved from CLAUDE.md)

**Escape** closes the top Prism window and is consumed only when one was open. Facet's internal
window stack (`Facet.Ui.Stack`) orders open surfaces; clicking a window raises it by taking a
`sortingOrder` above the highest used, since separate `UIDocument` panels order by that number and
nothing else.

**Keybind capture is polled by the MOD, not read from a UI event** — Tab, the arrows and Escape are
all worth binding and all get eaten as navigation inside a panel. `SettingRow.Capture` is the hook;
`PrismSettingRows.Tick` is the poller. A shortcut is one row, taken in one press with the modifiers held
(`PrismShortcut.Read`); never a second row for the modifier.

**On macOS Unity's `Input` drops some letters while Option is held, and which depends on the key.**
In-game on Unity 6 (2026-11-05), `AltDiag` (which scans every `GetKeyDown`) saw D and S arrive under
Option+Shift, but for Option+Shift+K and Option+Shift+P only `LeftAlt` and `LeftShift`. Plain
Option+D / Option+S never fired either. So `MacKeys` (PrismLib.UI)
reads the window server on a Mac (`CGEventSourceKeyState`, focus-gated, InputGate-respecting):
`Down` is a rising edge and must be polled **every frame**, `Held` ORs in the window server's
modifier flags so a chord landing in one frame lines up. Never read an Alt chord's letter through
`Input.GetKeyDown`. The chords (2026-11-06, the player's to change since 2026-12-25) are plain **Alt+key**: **Alt+D** debug, **Alt+P** Prism
settings, and each mod's own menu (**Alt+T** Topaz, **Alt+C** CamDisplay). No Ctrl fallbacks: the
game's editor owns the Ctrl chords (Ctrl+S saves the level).
`MacKeys` is newer than 0.3.10, so bridges call it behind a NoInlining wrapper and a catch (another
mod's older PrismLib.UI may be the loaded one), falling back to `Input`.

**On macOS the game can start without the focus, and `Application.isFocused` does not say so** (measured
2026-12-23, Unity 6000.3.25f1, macOS 15.8.3). Steam runs the game as its own child process, so the system
does not bring it to the front, and Unity's player never asks. Unity changes `isFocused` only on an
activation event, so a game that was never active keeps the initial `true`: `[NSApp isActive]` was 0 with no
key window while `isFocused` said true. Seen in 5 of 5 windowed Steam launches; in 15 of 15 fullscreen
launches (Steam, its shortcut app, Celestine Client, without Steam, the .app itself; all in fullscreen mode 1) the game had the focus. `MacFocus` (ticked by
`InputGate.Exempt(Action)`, which every current mod calls each frame) takes the focus once, within 30 s of
its first tick: at once if the game was never active, or after 2 s if it is fullscreen and lost the focus
while its Space stayed on screen. It logs `MacFocus: …`, in whichever Prism mod's log or loader log, so search them all. Do not use `isFocused` alone at startup to ask
whether the game has the keyboard. A click on the unfocused window activates the game without any code, but
macOS keeps that first click (Unity's view has no `acceptsFirstMouse:`) and the next one reaches the game,
windowed and fullscreen. `[NSApp activate]` did nothing while another ordinary app was in front;
`SetFrontProcessWithOptions` worked.

**The game can also be in front without being active: gray title bar, no key window, keys and clicks dead until
the player switches to another app and back** (2026-12-24, the player's own windowed launch from Celestine Client).
Something re-opens the game while it is still loading (the Client's "Bring the game to the front when it opens", a
Dock click). macOS makes it the front app, but AppKit waits about a second for the activation event, logs
`AppleEvent activation suspension timed out` and never activates the app. Most such launches escape it; why is not
known. Confirm it with that line in `log show --info --predicate 'process == "ADanceOfFireAndIce"'`. In that state
`lsappinfo front` names the game while `[NSApp isActive]` is 0. `SetFrontProcessWithOptions` on itself, `activate`,
`activateIgnoringOtherApps:` and re-opening the app all do nothing, since the game already has the front;
`makeKeyAndOrderFront:` and hide/unhide lose it. Posting the lost event to NSApp works (`NSEventTypeAppKitDefined`,
subtype `applicationActivated`), and `MacFocus` does so whenever `[NSRunningApplication currentApplication]` is
active and NSApp is not for 0.5 s, at any time, since it takes nothing from another app. Tested in game by dropping
the event on purpose, windowed and fullscreen; not yet on a launch that failed by itself.

**Clicks and keys sent while the game is still loading are lost, focus or not** (2026-12-24, one windowed and
one fullscreen launch timed): the main thread freezes in steps for about 4 s after the first frame, and
nothing sent in that time, or up to about 0.2 s after, reached `Input`. Input sent 0.8 s after the last freeze
did. Do not read this as a focus fault.

**`WheelEvent` delivery differs BETWEEN panels, so the question is per-frame, not ever.** The
settings page receives them and the debug list does not. A single "the host sends wheel events"
flag, set by the first panel to see one, therefore switched polling off for the list and stopped the
log scrolling. `Ui.TickWheel` now stands down only on frames where one actually arrived.
`Skin.WatchWheel` registers with `TrickleDown` because a `ScrollView` that handles the wheel stops
it bubbling — a bubbling handler would never hear about the case it exists to detect.

Three separate causes hid behind one symptom, which is why "scrolling is broken" took so many
passes. All were found by logging numbers, none by reading code:

- **A trackpad reports fractions.** The measured delta was `-0.05`; at 40px per unit that moved the
  page two pixels, which looks exactly like nothing.
- **`RuntimePanelUtils.ScreenToPanel` divides by the panel scale and does NOT flip y.** Measured:
  screen `(1606,300)` came back as panel `(1141,213)`, exactly `/1.405`. The flip belongs to the
  caller.
- **A virtualised `ListView` never grows its content container** — that is what virtualising means —
  so measuring `contentContainer.height` says a 53-row log has nothing to scroll. Ask the list for
  its item count instead.

**Topaz's key block was a separate cause of the same symptom.** The diagnostic showed `LeftAlt` and
the letter both arriving for D and S (not for every letter; see above). `KeyLimiter.GetKeyDownPostfix` returns
false for every key but `T` while Topaz's panel is open, *including for Topaz's own poll*, so
the shared windows were unreachable from the moment that panel was up. An Alt chord now reads
through the block (Topaz's own Alt+T included). `PrismBridge.AltDiag` still logs `alt+<key>` for
anything that comes up later.

**Windows keep keys and the wheel from the game** (`InputGate`, `Surface.BlocksGameInput`, on by
default; `DebugPanel`/`SettingsPanel` pass it through). While any visible surface has it, Unity's
`GetKey`/`GetKeyDown`/`GetKeyUp`, `mouseScrollDelta` and scroll axes, and RDInput's
`GetMain`/`WentDown`/`IsDown`/`GetState` read as nothing pressed. PrismLib.UI has no Harmony, so each
mod calls `InputGate.EnsureInstalled(id, postfix)` every frame with a delegate that patches through
its own Harmony — the first wins, and `Uninstalled(id)` on master-off lets the other take over. Each
mod runs its own UI update and the bridge tick inside `InputGate.Exempt`, or the Escape/chord/wheel
polls that drive Prism would be blocked too; autoplay is a registered bypass. Verified in-game: with
a window open, presses neither move the level-select planet nor open the pause menu.

- **A mod's own uGUI menu holds the same gate with `InputGate.Block(id, active)`** (Quartz's menu,
  for "block inputs while the menu is open"). Same id replaces; `Unblock` removes. It still needs
  `AddMouseExemption` for its own clicks and `Exempt` around its own key polls.
- **The key that closes a window is still down for the rest of that frame.** A hiding surface holds
  the gate shut until the frame ends, or Escape closed the window and then paused the game behind it.
- **Engine calls (icalls) cannot be patched** on the game's Mono + UMM Harmony 2.3.6 ("Invalid IL
  code"). `GetKey(KeyCode)` & co. are managed wrappers and patch fine; `GetMouseButton*` and
  `anyKeyDown` ARE icalls. So mouse buttons are gated at the CALLERS: an IL scan finds every
  Assembly-CSharp method calling them (18 on the 2026-10-22 build, incl. Rewired's
  `UnityInputSource`, which feeds uGUI) and the mod transpiles each call to `InputGate.MouseButton*`
  (patch kind `"redirect"`). `anyKeyDown` stays ungated.
- **A mod transpiler that MATCHES `Input.GetMouseButton*` in a game method must run before the
  redirect**: `[HarmonyPriority(Priority.First)]`. Transpilers of equal priority run in registration
  order, so whenever the gate patched first (another mod claimed it, or the mod was reloaded with
  Ctrl+F10) the call it looks for is already `InputGate.MouseButton*` and the match silently fails.
  Bit Sapphire's free-angle rebind on `scnEditor.HandleMouseActions`, 2026-12-06.
- **UI Toolkit reads the same `Input` calls**, but only through
  `DefaultEventSystem.LegacyInputProcessor.Input`; every method of that wrapper runs exempt
  (prefix + finalizer), so windows keep their clicks and wheel. A mod's own uGUI panels stay
  clickable through `AddMouseExemption` (Sapphire: `PanelKit.AnyPanelHovered`, Topaz: its menu).
- Verified in-game: with a window open, clicks no longer move the level-select planet. NOT verified:
  real clicks on Prism controls — `ydotool` presses never reach UI Toolkit, gate or no gate.
- A mod's own postfix on a gated method may run BEFORE the gate's and still see the key (Topaz's
  `KeyLimiter press` log does) — that is not the game seeing it.

**Escape is answered once** (`Ui.HandleEscape`; `CloseTop` routes to it): the topmost visible
surface takes it — a focused text field in it blurs first, then its `EscapeHandler` (the popup host
closes only its newest popup), else it hides. At most once per frame, because every mod's bridge
polls Escape and calls it; a mod that spent the key on a keybind capture says so with
`Ui.ConsumeEscape`. The game still sees Escape (pause menu) — the key is the game's.
