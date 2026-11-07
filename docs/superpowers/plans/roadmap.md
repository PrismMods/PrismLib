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
- [ ] **Plan 11: the user's first-look fixes, then the Overlay pages with live previews.** Plan
  `2026-11-07-11-quartz-overlay-pages.md`, with its inventory, preview design and the user's feedback in the
  folder of the same name.
  - The fixes: round switches, sidebar icons, a 1.2× default scale, clean edges, and switches that don't
    re-animate.
  - The previews borrow each overlay's real canvas into a render texture.
- [ ] **Plan 12 and on: the rest of Quartz's pages move to the new menu,** in this order: Visuals, Gameplay,
  Tweaks, Editor, TUF settings. Judgement choices as coloured tiles come with the Gameplay and Visuals pages.

## Next (user, 2026-11-07: "This will be the next task")

- [ ] **Topaz's and Sapphire's own uGUI menus move onto the suite look,** so every Prism mod looks the
  same.

## Later

- [ ] **Rebuild Quartz's pages that aren't settings forms** with new Facet parts (an image card grid and a
  reorder list): the TUF Levels and Packs browsers, Panels' reorder list, and the Profiles, Import,
  Addons-manager and Calibration flows.
- [ ] **The Key Viewer canvas editor** on Facet.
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
- [ ] **Facet's GitHub repository and the pushes:** the user's call.
