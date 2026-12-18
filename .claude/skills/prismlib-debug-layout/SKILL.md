---
name: prismlib-debug-layout
description: "The shared Alt+D debug window (DebugPanel, ModHandle.AddLog/AddFields, Ui.AnyWindowOpen, log fonts) and the shared layout editor (Layout/LayoutTarget registry, LayoutEditor, EditTarget, LayoutMath conventions, History keys, the tools/LayoutProbe autotest rig). Use when working on either window, a mod's log/field registration, layout targets, or LayoutProbe."
---

# Shared debug window and shared layout editor (moved from CLAUDE.md)

## The shared debug window

`Alt+D` in every Prism mod — the same chord on purpose, because the window is shared: it
shows every registered mod's log and fields, not just the one whose key you pressed. Both mods poll
the chord and `StateKey.DebugPanel` decides which one draws, so two mods never stack identical
copies. With PrismLib absent a mod falls back to showing its own log alone.

Mods contribute through `ModHandle.AddLog(name, tail, path)` and `AddFields(name, read)`. Everything
is **pulled**: a source is a delegate the viewer calls on refresh, so a tab costs nothing while
nobody is looking. The `Prism` tab lists loaded mods, held claims and key conflicts — the answer to
"autoplay is broken" that used to need three log files and a guess.

`DebugPanel` takes plain strings and delegates, never PrismLib types, so `PrismLib.UI` keeps not
referencing `PrismLib.dll`.

**Fonts:** panels use `Surface`'s OS font and the log list a monospace. Do NOT feed them a mod's
`TMP_FontAsset.sourceFontFile` — that is the GAME's display face, which is unreadable as a wall of
log text and does not line its columns up.

**`Ui.AnyWindowOpen`** is how a mod knows to stand down: the editor zooms on the scroll wheel, so
scrolling a Prism list would also zoom the world behind it. Sapphire's `ZoomCamera` prefix checks
it. It cannot be enforced from the library — the input belongs to the game and the patch belongs to
the mod.

## The shared layout editor

One full-screen session for moving every Prism mod's on-screen elements: Quartz's repositioning
menu rebuilt on UI Toolkit (select, drag with edge/centre snapping, corner resize, rotation knob
snapping to quarter turns, nine-way anchor with Closest, X/Y/size/rotation fields, crop mode,
undo/redo). Spec: `docs/superpowers/specs/2026-11-06-camdisplay-design.md` Part 1.

- **Registry in `PrismLib.dll`** (`Layout`, `LayoutTarget`, `ModHandle.DescribeLayout`): every mod's
  targets must reach one editor, so it is a single shared instance. Plain delegates; a second
  `DescribeLayout` replaces the mod's list. A bridge calls `Layout.Unregister(<id>)` in Shutdown,
  next to `Diagnostics.Unregister`.
- **Editor in `PrismLib.UI`** (`LayoutEditor`, fed `EditTarget`s, which copy `LayoutTarget` field
  for field plus `Owner`). The `StateKey.LayoutEditor` claim holder builds it over a source that
  converts `Layout.All()`, opens it on `Layout.OpenRequested`, calls `Reload()` on `Layout.Changed`
  and `Tick()` every frame. Without PrismLib.dll a mod can still feed its own targets directly.
- **Conventions**: screen pixels, origin bottom-left; degrees counter-clockwise; anchors 0-8 in
  reading order from the top-left; crop `{left, bottom, right, top}` as fractions trimmed. The
  pure geometry is `LayoutMath` (BCL only, compiled straight into `tools/PrismLibTest.cs`).
- Boxes are re-read from `GetBox` every tick, never cached. Every call into a mod goes through one
  guard: a target whose mod went away is hidden and reported once, not every frame.
- History keys are per gesture (`Owner/Id#n`), never per label: `History` coalesces same-key
  entries within 0.9 s, and a label key would undo into whichever target is selected later. For the
  same reason the inspector does not use `Widgets.Text`/`Choice`, whose keys are `host/page/label#n`.
- **Test rig**: `tools/LayoutProbe` (UMM dev mod; `build.sh` after `./dev.sh`). F9 opens the editor
  over three boxes. An `autotest` file in its mod folder runs `AutoTest.cs` instead: synthetic
  UI Toolkit events against the real panel, PASS/FAIL lines in its `probe.log`, then the game
  quits. A still click must send down and up in the same frame, or the real mouse's own move event
  lands between them and turns it into a drag.
