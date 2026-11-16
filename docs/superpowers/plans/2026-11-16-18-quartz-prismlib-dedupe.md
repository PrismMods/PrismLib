# Plan 18: Quartz to PrismLib dedupe (audit steps 1–6)

**Source:** the read-only audit of 2026-11-16 (Quartz code that duplicates PrismLib.UI/Facet or has no shared home). The user approved steps 1–6 to run after plan 13b ("Yes, after 13b"). Steps 7+ (Features Toolbar/Search, BlocksGameKeys, KeyLayoutEditor.Tick watch, LayoutEditor.AnyShown, SuiteHub adoption, OS cursors) are NOT approved: do not start them.

**Repos:** Quartz-facet (Q, facet-preview), PrismLib-suite (P, suite-ui), CamDisplay-suite (C, suite-ui), Sapphire-suite (S, suite-ui). **Topaz-suite is postponed by the user and its tree holds uncommitted paused work: do not touch it**; note in the report what Topaz needs (one line per shared file). Facet is frozen (1cb4c920 in every copy): no Facet change or rebuild. CLAUDE.md and .claude/ in every repo are the user's — never edit, stage or commit.

**Global rules:** behaviour stays the same unless the item says otherwise; every change RED then GREEN where a check can show it (offline first, in-game where the item touches in-game code); no check renamed or lost; every commit builds on its own (Quartz CI stub builds included; regenerate stubs in the same commit that needs them); older PrismLib/PrismLib.UI copies keep degrading as before (NoInlining doors, probes, check-bridge incl. NO_UI); zero-GC paths stay zero-GC.

### Task 1: Small dedupes onto existing Facet/PrismLib.UI calls
1. `Quartz/UI/FacetUi/TufPages/TufPacksPage.cs` private `FadeIn` (~L365-368) → `Facet.Anim.FadeIn(e, 200)` (pass 200: Anim.Normal is 180). Leave the staggered fade in `TufCards.cs` alone.
2. `Quartz/UI/FacetUi/ShellRows.cs` `ShellRows.Text` (~L98-107) hand-written length cut → `TextOptions.MaxLength = limit` (Facet `Controls.Values.cs`); keep the Writes plumbing.
3. `Quartz/UI/FacetUi/QuartzHost.cs` `Accent` (~L61-65, used by MakeTheme/Recolour) → Facet `Theme.SetAccent(Color)`. Then `PrismLib.UI/Toolkit/Theme.cs` `Theme.Recolour` (~L78-86) calls `Twin.SetAccent(accent)` so AccentText stops going stale after a recolour in every mod. Confirm SetAccent exists in the Facet copy every repo builds against (1cb4c920); if it does not, do the Quartz half only if it does, and log the rest. Check that `Suite.Wear` does not set AccentText on purpose.
Checks: existing self-tests cover these; add a PrismLib.UI offline or probe check that a Recolour updates AccentText (RED before, GREEN after).

### Task 2: In-Quartz cleanups
- Delete the 6 dead try/catch blocks around FileDialog in AddonsPage, ProfilesPage Import/Export, PanelsStats, PlanetColorsPage, TufSettingsPage (keep the two in KvLayoutModel.Files). Verify each is dead (FileDialog cannot throw there) before deleting.
- Make `TufPacksPage.Arrow` internal and call it from `TufFilters` (element name stays "tuf-direction").
- Delete `PointerAt<T>` in `FacetSelfTestChecks.PanelsList.cs`, call `Pointer<T>`.
- `TufDifficultyRangeBar.BuildGradientTexture`: add `hideFlags = HideFlags.HideAndDontSave`.
- `ShellRows.Font`: set `o.ItemFace` via the existing Face helper.

### Task 3: Shared PrismGate source file
`Quartz/Prism/PrismGate.cs` (InputGate/FontFix Harmony adapter) is copied near-verbatim in Quartz, CamDisplay, Sapphire (and Topaz). Make one shared source file in `PrismLib-suite/bootstrap/PrismGate.cs`, included by each mod the same way it includes PrismBootstrap.cs today (link or cmp-identical vendored copy, matching that mod's existing pattern; add a check like the bootstrap's cmp check). Parameterise only what differs (owner string, Harmony id, host type). No file-scoped namespaces, no `??=` (older LangVersion). PrismLib.UI and Facet stay Harmony-free. Quartz keeps its `#if` guard and DEBUG hooks. Adopt in Q, C, S; not Topaz.

### Task 4: Shared PrismSettingRows source file
`Quartz/Prism/PrismWindows.cs` SettingRows/Capturer/Kind (~L181-219) and TickCapture/CancelCapture/CaptureOwner (~L158-177) → `PrismLib-suite/bootstrap/PrismSettingRows.cs`, same inclusion pattern, NoInlining kept, with two hooks (capture-claim callback, usable-key predicate). Adopt in Q and S (not Topaz). This fixes Sapphire's drift bugs: a capture left armed after the window closes binds the next key; no usable-key filter; the Capturer closure holds a PrismLib type in a bridge-reachable spot. RED: a check (offline or in Sapphire's/Quartz's self-test) that shows the stale capture, GREEN after.

### Task 5: Final runs and report
Q test.sh, conventions, CI stub builds, gen-stubs --check; P dev.sh (REPOS for the suite worktrees); C and S tests; check-bridge (normal, NO_UI for Quartz, old-ui) for Q, C, S. In game: probe, CamDisplay, Quartz A and C (facet + prism + pages), Sapphire if it has a self-test; PASS lists vs plan 13b's final (no lost names). Report lines saved per repo and what Topaz needs.
