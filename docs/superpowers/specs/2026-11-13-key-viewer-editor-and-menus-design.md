# Key Viewer editor, Topaz on the suite menu, and Quartz's remaining pages — design

Date: 2026-11-13. Builds on `2026-11-07-prism-suite-ui-design.md` (the suite look and Quartz's new menu, plans 7–11).
Calls marked **(call)** were made by the controller while the user slept; the user said "make sure this runs while I
sleep without interruptions", so they stand until the user reverses them.

## The user's words

1. "Next we need to port over the entire keyviewer menu (selection from preview and its corresponding selection
   settings menu underneath), use the same design in the Topaz keyviewer settings, then port the rest of the menus as
   well. (and adding anything worth adding to facet to improve its API design and make it more user-friendly)"
2. "I meant, have the selection settings under the preview in the right side, and have Topaz copy the new UI design."
3. On the first mockup: "the preview should also be interactive like the v3 Quartz KV settings menu. But enlarge the
   preview so it takes up more space than the left column."
4. On the second: "Would benefit from actual top bar since there are too many buttons. Do include import/export as DM
   note config." On the third (the menu bar): "lgtm".
5. "Topaz should adopt the exact same menu. And Quartz could benefit from a quickly accessible keyviewer switching
   scene (like in topaz, but with the new UI)". On the switcher mockup and "Topaz moves to free placement, presets
   converted, same switcher": "It sounds fine".
6. Asked whether Topaz also gets Quartz's extras (graphs, knobs, custom CSS, JS plugins): "Yes. It should get Quartz's
   extra stuff as well."

Mockups: `kv-page-layout-v3.html` and `kv-switcher.html` in the brainstorm folder (scratchpad); the recon behind this
document is in the session notes folder, files `kvport-*.md`.

## Why

The new menu still sends the most-used Quartz page, the Key Viewer layout editor, to the classic menu. Topaz is "the
lite Quartz" with its own, older menu and a row-only key viewer. One menu, one editor and one look across the suite is
the goal of the whole program; this step finishes it for the key viewer and for every Quartz page.

## Goals

### G1. Quartz's Key Viewer page gets the whole classic editor

Layout (approved, mockup v3):

- **Left column, about 36%:** the page settings that are already ported (Key Viewer, Note Rain, Dotted Ghost Rain,
  This Tabub Is Mine, Custom CSS, JavaScript Plugins, Layout cards). The row "Key layout, styles and tabs are edited in
  the classic menu — Open" goes away.
- **Right column, about 64%, pinned while the left scrolls:**
  1. **Menu bar:** File · Edit · Insert · Arrange · View, with undo/redo, Snap and zoom (−, %, +) at the bar's right end.
     - File: new layout tab, presets (the classic "add from preset" list), Import DM Note config (.json), Import Quartz
       layout (.qkv), Import DM Note CSS, Export as DM Note config (with the classic "left out" report), Export as
       Quartz layout (.qkv), Open presets folder.
     - Edit: undo, redo, cut, copy, paste, duplicate, delete, copy style, paste style, select all.
     - Insert: key, stat (KPS / Avg / Max / Total), graph.
     - Arrange: bring to front, send to back, align left/right/top/bottom, spread horizontally/vertically, hide/show.
     - View: zoom in, zoom out, reset zoom, fit, snap, grid.
     - Right-clicking an element opens the Edit and Arrange items as a context menu.
  2. **Layout tabs:** the hand strip and the foot strip, with everything classic does: select, add from preset, add foot
     (2–16), duplicate, delete with confirm, hide foot, drag to reorder, rename (moved here from the Settings tab), the
     30-tab limit.
  3. **Canvas:** everything the classic canvas does — click select, Ctrl/Cmd/Shift additive, marquee past 5 px, Esc
     clears; drag the selection with snapping to other elements, the canvas centre and the grid, with guides; Alt skips
     snap, Shift locks an axis; 8 resize handles for one selection, Shift keeps aspect, size snap; arrow nudge with key
     repeat; Delete; `[` `]` z-order; zoom 0.3–4, wheel pan, middle-drag pan, fit, centre; ghost (foot) elements
     drawn as snap targets. The canvas is bigger than the left column.
  4. **Inspector under the canvas:** the classic tabs for the selection's kind — Element, Style, Rain, Counter — with
     every classic row (about 90), multi-select editing with "Mixed", key and ghost-key capture. The classic
     "Settings" tab is the left column, so it is not repeated here.
  5. **Status line:** element count on the tab (by name, fixing the classic id quirk), import/export results, limits.
- Live: every edit shows on the canvas and the real overlay at once, and is one undo step in the window's undo.
- The classic editor stays for IL2CPP and the KeyViewer-only flavour (they ship no Facet).

### G2. A quick key viewer layout switcher (Quartz and Topaz)

Approved mockup `kv-switcher.html`:

- Cards grouped Hands and Feet, each with a live mini preview of that layout; the active one of each is marked. Feet has
  a "Hidden" card.
- Click switches the on-screen key viewer at once; double-click opens the editor on that layout; right-click: Edit,
  Rename, Duplicate, Delete, Export as DM Note config; a "+ New from preset" card per group.
- Reached from **(call)** the hub (a "Layouts" button), the Key Viewer page (a "Layouts" button on the menu bar's left),
  and its own hotkey setting, unbound by default (no clash with any game or mod key).

### G3. Topaz adopts the exact same menu

- Topaz's menu becomes the same window as Quartz's new menu: sidebar with the three sidebar modes, tabs, search, cards,
  the hub on Topaz's hotkey (Alt+T), Settings page conventions, scroll speed and smooth scrolling, undo/redo in the title
  bar. Every page of Topaz's uGUI panel moves (Overlay, Key Viewer, Input, Game UI, Appearance, Misc and its pinned
  master switch), and the half-built Prism preview menu (`UI/Prism/PrismMenu.cs`) is folded in.
- Topaz's Key Viewer page is the same editor (G1) and the same switcher (G2).
- Topaz's key viewer moves from rows to Quartz's model: free placement, per-element style, stats, graphs, knobs, ghost
  keys, rain, custom CSS, JavaScript plugins, Tabub, DM Note import/export.
- Migration: on first load Topaz converts each hand and foot preset into a hand or foot layout tab (through its own
  `DmNotePreset.ToJson` mapping), keeps the active ones active, carries counts, keeps its Topaz-only options (hide in
  editor / main menu / while paused; shadow and glow map to the per-element fields), and keeps a backup of the old file.
  No player loses a layout.
- The old uGUI panel stays only as the fallback when PrismLib.UI is missing, and behind a "classic menu" link, as in
  Quartz.
- Topaz bugs the recon verified are fixed on the way (hand/foot toggles not rebuilding, preset count reset hitting every
  preset, renamed presets orphaning counts, sliders rebuilding on every drag frame, Ctrl+T vs Alt+T text, stale docs,
  key names differing between editor and overlay, missing Korean labels).

### G4. Quartz's remaining pages move

In the roadmap's order: Visuals, Gameplay, Tweaks, Editor, TUF settings (22 page keys, about 185 controls), then the
pages that aren't forms: TUF Levels and Packs browsers, the Panels reorder list, Profiles, Import, Addons and addon tabs,
Developer. Each keeps exact parity with classic (labels, ranges, live apply, search, Korean), as plans 10–11 did.

### G5. Facet gets the parts and a friendlier API

Ranked by the recon (`kvport-facet-api-friction.md`); each is used by the work above:

1. `Canvas<T>`: a selectable, editable stage over a Preview (hit-test, multi-select, marquee, drag, resize, snap with
   guides, nudge, zoom/pan, one History step per gesture). Facet draws only outlines, handles, guides, marquee and the
   zoom badge; the consumer draws the items.
2. Selection inspector: `Bind.Many` with "Mixed", and a right column that pins the canvas while the inspector scrolls.
3. History steps: snapshot/transaction steps, per-control history mode, undo that fires `Committed`.
4. Delegate-only hooks (pointer, live text, every-N-ms, while-attached) so stub-bound consumers need no event types.
5. Write-side composition (`Bind<T>.Then`, container `AfterChange`).
6. Typed dropdown and enum choice.
7. Value-following regions (`Controls.When`, `Controls.Live`, ToggleGroup returning its control, Section options).
8. Default Id from the label (opt-in).
9. One-call settings window (surface + window + nav + search + inset + raise + tick).
10. Missing parts: menu bar, dynamic context menu, toolbar and icon buttons, chips/segmented bar, reorderable strip and
    list, dialog/confirm, inline status, scrub number, card grid with live thumbnails, `Repeat<T>` lists, mask tile grid,
    tone on Info, chord key capture, image card grid, dual-range slider, search-bound list, scroll-end hook.
11. Cross-mod input: one undo chord per frame, capture-aware Escape, one "block game keys" flag.
12. Small conveniences (accent, relabel/dispose, BCP-47 language, note text, max length).
13. Consistency clean-up (argument order, Action fields vs events, statics, duplicate facades, handle return types).

Facet 0.2 is unreleased, so changes and additions are allowed; anything shared across Facet copies follows the existing
shared-store rules.

## Non-goals

- Sapphire's menus (no key viewer; its suite-look move stays on the roadmap).
- Removing either classic menu; changing release versions; pushing; merging.
- New key viewer features beyond classic parity (beyond select all, cut and the switcher above).

## Anti-goals (a failure even if it works)

- A player loses a key layout, counts, or settings (Quartz `layout.json` / KeyViewerLayout.json, Topaz presets).
- The classic Quartz menu or classic editor breaks.
- Code by other authors moves into an MIT library.
- Topaz's new menu lacks anything its old menu had.
- The canvas stutters with a 108-key layout, or the menu's first open regresses past the existing budgets.

## Constraints

- **Licences (call).** Facet and PrismLib are MIT. Quartz's key viewer code is mostly koren's (56 commits) and
  square3ang's (18), the user's 17 (`git log -- Quartz/Features/KeyViewer`), so none of it moves into Facet or
  PrismLib; Facet's canvas is written from behaviour. Quartz's new-menu code (`Quartz/UI/FacetUi`) is the user's own (194
  of 194 commits), so its generic parts may move into PrismLib.UI as MIT. Topaz (GPL-3.0, the user's only) takes
  Quartz's key viewer model, renderer, CSS, JS runtime, rain and DM Note code under GPL-3.0, keeping their file headers
  and crediting koren and square3ang in Topaz's credits and third-party notices.
- **One shared menu (call).** The suite shell — window, sidebar and its modes, tabs, search, cards, hub, Settings
  conventions — and the key viewer editor page and switcher live once in PrismLib.UI, written fresh or from the user's
  own Quartz shell code. Quartz and Topaz each plug in their data through an adapter. Quartz moves onto the shared shell
  in the same plan that adds its editor.
- Release order stays "PrismLib first"; mods guard every new PrismLib/PrismLib.UI member behind NoInlining doors, since
  older PrismLib copies may be loaded.
- Quartz Lang: en-US + ko-KR, Korean in -요. PrismLib's Korean table: -니다. Topaz: its `Loc` table.
- Branches: Facet-0.2 `facet-0.2`, PrismLib-suite `suite-ui`, Quartz-facet `facet-preview`, Topaz-suite `suite-ui`.
  Nothing pushed; no history rewrites.
- The rig rules of the earlier plans hold (one game at a time, agents never quit a game, play stats kept, md5 restore).

## Calls made after review (call)

Two builder checks and a completeness critic raised these; each was settled by the controller while the user slept.

**What is shared and what is mirrored.**
- PrismLib.UI holds the shell and the editor frame once: canvas host, menu bar, tab strip, switcher grid, inspector
  container. The model-bound part (inspector rows, drawing elements from their fields, import/export) is Quartz code
  over Quartz's GPL model; Topaz mirrors it together with the runtime.
- Without a usable PrismLib.UI, Quartz falls back to the classic menu only, as under IL2CPP. `QuartzShell` and
  `QuartzHost` stay as thin Quartz-side facades so the existing self-tests keep their meaning; the self-test run
  without PrismLib.UI now checks the classic fallback.
- Every label in the shared code is a stable id with an English fallback; the hosting mod's Facet host translates it.
  Quartz maps the ids onto its existing `KVI_*`, `KEYVIEWER_*` and `MENU_*` keys (en/ko/zh/ja, Korean in -요); Topaz
  adds them to `Loc`. PrismLib's own table covers only words PrismLib introduces.

**Editor behaviour.**
- The canvas is a static editing copy drawn from element fields: hidden keys and the other hand/foot tab are dimmed
  snap ghosts, zoom and pan stay put, and presses, rain, CSS and JS are not drawn. The canvas updates every frame of a
  drag; the real overlay updates on release or through its existing 0.2 s debounce (no per-frame rebuild).
- Undo: a step is bound to the document it was recorded on and does nothing once that document has been replaced
  (profile switch, import). Snapshot restore never rolls back live press counts; only explicit count edits record
  count steps. Import, a switch in the switcher and a delete from the switcher are undoable.
- Kept from v3: cut, select all, insert a stat by type, grid and guide toggles, hide/show. Right-click on an element
  opens the context menu; right-drag past 5 px pans, as in classic. Insert offers no Knob while Quartz's overlay draws
  none; existing Knobs stay editable.
- One tab strip with a Hands group and a Feet group; "Hide foot keys" is in the Feet group's menu. Rename by
  double-clicking a tab or from its context menu. The inspector has no Settings tab.
- The "edited in the classic menu — Open" row leaves the page; classic stays reachable through the window's
  classic-menu link. Classic's quirks are fixed only in the new editor.
- Topaz's old editor features become parity for both mods: "Rebind key" in the context menu, Edit › "Rebind keys in
  order", Insert › Key arms capture, the import picker opens in Topaz's `DmNote` folder with foot keys split off,
  Topaz's Positions drag writes the new placement. Topaz keeps mouse-button keys; Quartz gains them only if its input
  reader can show them pressed.

**Switcher.** Cards redraw from the model (no press lighting). Its hotkey does nothing while a level is playing and
works when paused, in menus and in the editor; a switch applies at once. Topaz also has a Hands "Hidden" card (a
foot-only viewer is valid there). The KeyViewer flavour and IL2CPP keep the classic tab strip.

**Topaz.**
- Topaz moves to an SDK-style `netstandard2.1` project built with `dotnet`, so Quartz's key viewer runtime (C# 12,
  about 11k lines) is mirrored nearly verbatim under `Topaz/KeyViewer/Quartz/` behind one shim for Quartz services, with
  the same embedded Jint and Acornima versions. The DLL grows by about 4.7 MB.
- Storage: the layout goes in its own `KeyViewerLayout.json` in Topaz's folder (atomic write, corrupt-file
  quarantine). Profiles carry it as a sibling `<name>.KeyViewerLayout.json`; a profile without one (an old profile,
  Default, Azure) is converted from its own presets on load.
- Migration: `Settings.xml` and `keycounts.txt` are backed up first; a marker records it; the old preset fields stay in
  the file, frozen, so a downgrade still finds the player's presets. The 30-tab cap blocks only new tabs. Presets the
  DM Note mapping would drop are kept (no rows: an empty tab; unreadable tokens are logged). The active presets'
  placement and rain timing become the globals; other presets keep their size (scale baked into geometry) and log
  their dropped offset. Rain colour is baked as players see it today (white top row, accent below unless custom), with
  a Topaz-only "rain follows accent" switch defaulting to the player's accent setting. Glow is colour × tint; Topaz's
  halo shadow keeps a Topaz-side size field. Foot counts and per-tab "persist counts" stay (Topaz-only fields).
- The classic/fallback Key Viewer page keeps the switches, hide flags, font and a layout list (choose, rename,
  duplicate, delete, DM Note import/export) plus "Layouts are edited in the new menu — Open". It never writes the old
  presets.

**Pages and order.**
- Settings › Updates and Font move with the form pages. The non-form pages are in this work, last; the user's "port
  the rest of the menus" supersedes the earlier spec's TUF deferral.
- Addons: settings tabs render natively through a reflection-to-`Form` adapter; custom `RegisterTab` pages keep a card
  linking to the classic menu; no SDK change.
- The first Facet plan covers what G1–G3 use (G5 #1–#9, #11–#13, and from #10 the menu bar, context menu, toolbar and
  icon buttons, chips, reorderable strip, dialog, status, scrub number, card grid, `Repeat<T>`, chord capture, tone on
  Info). The parts only G4 uses (image card grid, search-bound list, dual range, scroll-end hook, mask tiles) open the
  G4 plan. All land in Facet 0.2.

**For the user to decide later.** Whether to tell koren and square3ang that Topaz carries a GPL copy of their key viewer
code, or have it rewritten instead.

## Left to the builder

- Exact Facet API shapes, within the ranked list.
- How the canvas draws elements (VisualElements from element fields, or the overlay rendered through the preview
  lease), as long as it matches the classic canvas's look at least and hit-testing is exact.
- How the adapter between the shared editor and each mod's model is cut.
- The split of this work into plans and their order, except that Facet's parts come first and the user's order (Quartz
  editor, Topaz, remaining pages) holds after that.
