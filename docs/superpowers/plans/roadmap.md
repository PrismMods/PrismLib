# Prism UI roadmap

The long-term checklist for Prism's UI work, in order. Specs are in `../specs/`, plans in this folder.
Update this file when a plan is written, finished, or reordered. Versions and releases are always the user's
call.

## Done

- [x] **Plan 4: the Facet engine.** Spec `2026-11-06-facet-ui-engine-design.md`. Merged to Facet `main`
  (local repo, no remote yet).
- [x] **Plan 5: PrismLib.UI stands on Facet.** On `main` in PrismLib, Topaz, Sapphire and CamDisplay.
  Unpushed except CamDisplay.
- [x] **Plan 6: Quartz's Effect Remover in a Facet window.** Quartz branch `facet-preview`, 38 commits,
  unmerged and unpushed.

## Now: the suite look and the new Quartz menu

Spec `2026-11-07-prism-suite-ui-design.md`, approved 2026-11-07.

- [x] **Plan 7: Facet 0.2.** Built 2026-11-07 on Facet branch `facet-0.2` (88 commits, unmerged; in-game 500/0). The new parts, skinning hooks, the animation speed shared across versions,
  wheel ticks counted once per frame, and zh/ja font fallback.
- [x] **Plan 8: the PrismLib.UI suite skin,** worn by Prism · Settings, the debug window, the layout editor
  chrome and Toast. Also the `anim.duration` setting, in ms. Built 2026-11-07 on branch `suite-ui` in PrismLib, Topaz,
  Sapphire and CamDisplay (unmerged, unpushed; in-game LayoutProbe 140/0, CamDisplay self-test 45/0).
- [x] **Plan 9: Quartz joins PrismLib.** Bridge, shipping, the runtime store joining the copy rules, and a
  layout target for every on-screen element. Built 2026-11-07 on Quartz branch `facet-preview`, plus `suite-ui`
  in PrismLib, Topaz, Sapphire and CamDisplay (unmerged, unpushed; in game ML beside mods 204/0, UMM ko-KR 203/0,
  Quartz alone 207/0). Topaz, Sapphire and Quartz must release together (one Ctrl+Z poller per press).
- [x] **Plan 10: the new Quartz menu shell** behind "Experimental: new menu": sidebar, tabs, search, Home,
  the Features grid and Settings. Plan 6's preview button goes behind the switch. Built 2026-11-07 on Quartz
  `facet-preview`, with fixes on Facet `facet-0.2` and PrismLib `suite-ui` (unmerged, unpushed). In game:
  beside the other mods 187/0 and 207/0; Quartz alone 181/0 with a 16 ms first open; without Facet 8/0;
  without PrismLib.UI 174/0.
- [x] **Plan 11: the user's first-look fixes, then the Overlay pages with live previews,** then smooth
  scrolling in every Prism window. Built 2026-11-08 to 2026-11-13 on Quartz `facet-preview`, Facet
  `facet-0.2`, and `suite-ui` in PrismLib, Topaz, Sapphire and CamDisplay (unmerged, unpushed). In game:
  Quartz facet 445/0, prism 213/0, Facet autotest 607/18 (the known 18), CamDisplay 47/0, LayoutProbe 153/1
  (the known first-open hitch). Plan `2026-11-07-11-quartz-overlay-pages.md`.
  - The fixes: round switches, sidebar icons, a 1.2× default scale, clean edges, switches that don't
    re-animate, the hub on the menu hotkey, sidebar modes, native OS cursors in Quartz.
  - The previews borrow each overlay's real canvas into a render texture.
  - Smooth scrolling: PrismLib's `scroll.smooth` (Prism · Settings › Animation, default on), copied by every
    mod into Facet's shared flag; Facet glides 200 ms × animation speed; Quartz's classic menu follows it.

## Now: the key viewer editor, Topaz on the suite menu, and every remaining page

Spec `2026-11-13-key-viewer-editor-and-menus-design.md` (2026-11-13; the user approved each mockup, the
written spec was finished while they slept, so its marked calls are theirs to check).

- [ ] **Plan 12: Facet parts for the key viewer editor** (`2026-11-13-12-facet-key-viewer-parts.md`):
  the selectable canvas, the selection inspector with "Mixed", snapshot undo steps, the menu bar and context
  menu, the card grid, the friendlier API and the clean-up. On Facet `facet-0.2`.
- [ ] **Plan 13: the Key Viewer editor page and the layout switcher in Quartz**
  (`2026-11-13-13-key-viewer-editor.md`): the editor frame and switcher in PrismLib.UI, Quartz's model behind
  an adapter, the two-column page.
- [ ] **Plan 14: the shared suite shell** (`2026-11-13-14-shared-suite-shell.md`): Quartz's new-menu shell
  moves into PrismLib.UI so Topaz can wear the same menu.
- [x] **Plan 13b: Alt+K opens the shared layout editor** (`2026-11-13-13b-altk-shared-layout-editor.md`):
  with Quartz's new menu on, the menu hotkey opens a Quartz shortcut menu (logo, Settings, Edit layout,
  Close) in the old hub's look, shared through PrismLib.UI's `HubLook`; the shared layout editor filters by
  mod (`All | <mod>` tabs, starting on the mod that opened it). The classic hub stays when the new menu is
  off or an older PrismLib lacks the filter.
- [ ] **Plan 15: Topaz on the suite menu,** with Quartz's key viewer model, the same editor and switcher, and
  its presets converted on first load. Two parts, in order: `2026-11-13-15-topaz-suite-menu.md`, then
  `2026-11-13-15b-topaz-suite-menu.md`.
- [ ] **Plan 16: Quartz's remaining settings pages** (`2026-11-13-16-quartz-settings-pages.md`): Visuals, Gameplay, Tweaks, Editor, TUF settings,
  Settings › Updates and Font. Judgement choices as coloured tiles come with them, and the Facet parts only
  these pages use.
- [x] **Plan 17: the pages that aren't settings forms** (`2026-11-13-17-quartz-non-form-pages.md`): the TUF Levels and Packs browsers, Panels' reorder
  list, Profiles, Import, Addons (settings tabs native, custom tabs linked to classic), Developer.
  - Stays classic: Credits (off the new menu's rail; its content is the Settings page's Credits card) and custom
    addon pages (`RegisterTab`; only the addon can draw them, so they keep a card that opens the classic menu).
    `PageRules.StaysClassic` records each reason and the `coverage` self-test section checks every page against it.
  - `PartlyMoved` is gone: no page is moved in part.

## Next (user, 2026-11-07: "This will be the next task")

- [ ] **Sapphire's own uGUI menu moves onto the suite look.** Topaz's moves in plan 15.

## Later

- [ ] **A way for addons to add pages to the new menu.**
- [ ] **New menu becomes the default, then the classic menu is removed.** This can only happen once every
  page above has moved, and it is the user's call.

## Open items carried over

- [ ] **Per-script CJK face sets in Facet.** Today the first CJK font loaded in a process supplies the shared Han
  characters for every language: ko-first draws zh/ja Han in Korean forms, zh-first draws ja in Chinese forms.
  Plan 7 Task 4 documented this limit (`Facet/CLAUDE.md`, `Fonts.cs`).

- [ ] **Quartz-only first open is 70.6 ms** against a 50 ms target: one noisy sample, plan 6 residual P27.
  The idea is to pre-build the window hidden after warm-up.
- [ ] **PrismLib's next release ships Facet in its feed** before any mod release that needs it.
- [ ] **One undo per Ctrl+Z, decided in one place.** Today each mod gates its own poll (only the Prism-window
  claim holder polls; nobody while the layout editor is open, spotted by its surface name `PrismLayoutEditor`).
  Edge cases remain: nobody retakes a dropped debug claim, so Ctrl+Z goes dead; Quartz notices another mod's
  editor only through its own targets. A once-per-frame undo stamp in Facet or PrismLib.UI, like `HandleEscape`,
  would replace every per-mod gate.
- [ ] **Prism · Settings closes on the Escape that cancels a key capture** when other Prism mods are loaded.
  The panel has no Escape handler that knows about captures, and PrismLib.UI has no public "raise" for an open
  panel. Quartz's own windows already handle both.
- [ ] **Quartz's new-menu labels for a switched-off feature go English in Korean.** A feature's name keys
  unload with it, so its stub page, Home tile and Features tile lose the translation until it is back on.
  Fix in plan 11.
- [ ] **Facet's own autotest fails 18 hover and animation checks beside Prism mods.** Each bridge writes
  `anim.duration` into Facet's animation speed every frame, which fights the autotest. It needs a test-only
  pause.
- [ ] **The new menu's search pays about 0.5 s again after any feature toggle,** because it rebuilds the
  classic pages, as the classic search does.
- [ ] **The layout editor's undo steps outlive its session:** an undo from another Facet window after the editor
  closes still reaches layout targets.
- [ ] **Undo of an anchor change in Quartz's new menu doesn't restore the offsets the anchor reset.**
  Record the anchor and the offsets as one undo step (`ShellRows.SetAnchor`). Classic has no undo, so it is not
  a regression.
- [ ] **The first Prism window of a session opens with a ~75 ms hitch** in LayoutProbe (target 50 ms), also on
  builds before plan 11.
- [ ] **Preview rendering costs ~1 ms, against 0.2–0.3 ms earlier,** and flakes Quartz's 1 ms [perf] ceiling under
  load. An A/B against older builds gave the same, so the cause is outside plan 11; it is all `Camera.Render`.
- [ ] **A clean-room native cursor for the suite,** so Topaz and Sapphire get OS cursors too. Quartz's
  `NativeCursor` is another author's GPL code and stays in Quartz.
- [ ] **In-game test runs with Quartz loaded through MelonLoader** should also back up `UserLibs/Params.xml` and
  `Log.txt`.
- [ ] **Quartz's Calibration popup preview sits under the hub card** (also on Quartz's main branch).
- [ ] **Topaz's and Sapphire's uGUI menus don't follow smooth scrolling** (their Facet windows do).
- [ ] **Facet's page navigation gives up restoring a scroll offset** when the page lays out a frame late.
- [ ] **Facet's GitHub repository and the pushes:** the user's call.
