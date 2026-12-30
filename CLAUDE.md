# PrismLib

Shared library under QuartzTeam's ADOFAI mods — Topaz, Sapphire, and Quartz later. Public repo
`PrismMods/PrismLib`, MIT (the mods that link it are GPL-3.0). Split out of Sapphire's workspace on
2026-09-24; the conversation history that produced it is in this project's transcript.

**Game facts** (scenes, state flags, Unity quirks, loader order, macOS signing and camera, how to
test unattended) live in `docs/game-knowledge.md`, shared by every Prism mod. Add to it whenever a
session verifies something about the game; say where and when it was verified.

## Why it exists

The three mods write the same globals (`RDC.auto`, no-fail, the editor camera, the path lock, HUD
visibility) and read the same keyboard, and none of them can see the others doing it. That is not a
conflict any loader detects — it surfaces as "autoplay is broken" with three suspects. PrismLib is
the arbiter, and increasingly the shared interface.

Direction: grow into a Quartz-Addons-style host plus a Creative-Cloud-style dashboard — central
management for logs, player data, save data and fields, so the mods feel like one suite.

## Two assemblies, and the rule that decides which

**Does the thing need a SINGLE SHARED INSTANCE across mods?**

- **Yes → `PrismLib.dll`.** Claims, keys, settings schema, and anything the dashboard aggregates.
  Plain BCL — no Unity, Harmony or game reference — so it loads before anything and its logic is
  testable outside the game (`tools/PrismLibTest.cs`). Auto-installed into `<mods root>/PrismLib/`
  by `bootstrap/PrismBootstrap.cs`, so **every call site needs an `Available` guard**.
- **No → `PrismLib.UI.dll`.** References Unity/TMP. **Shipped inside each mod folder** as an
  ordinary dependency, so its call sites need no guard. Two mods each drawing their own toast is
  correct; `ToastStack` coordinates them by GameObject name, not shared memory.

## Landmines that apply everywhere

- **No PrismLib type in a FIELD of a mod's bridge class, and no caller outside the bridge names a
  PrismLib type** — both throw `TypeLoadException` before `Ensure()` can run. Full rules, the
  PrismLib.UI exceptions and `tools/check-bridge.sh`: skill `prismlib-bridge`.
- **`./dev.sh` from a worktree MUST pass `REPOS`** (e.g. `REPOS="../Topaz-suite ../Sapphire-suite
  ../CamDisplay-suite" ./dev.sh`), or it refreshes the main checkouts instead.
- **xbuild, never `dotnet build`.** The user decides versions; no release just to test.

## Facet

`PrismLib.UI` stands on **Facet** (`../Facet`, its own repo; its docs are in
`../PrismWebsite/docs/facet/docs/`), a game-agnostic UI engine shipped as
`Facet.0.2.dll`. Facet's UI Toolkit landmines (SetActive, fonts, shrinking and scrolling containers,
theme clipping, cursors, wheel, undo, Escape) live with Facet; read them before touching a window's
layout, fonts, scrolling or input.

## Skills (load the one that matches the task before starting it)

Area knowledge lives in `.claude/skills/`, loaded on demand instead of every session:

- `prismlib-bridge` — bridge field rules, NoInlining wrappers, newer-than-0.3.10 APIs, check-bridge.
- `run-prismlib` — `dev.sh`, `release.sh`, versions, Facet DLL shipping, testing.
- `prismlib-loaders` — UMM vs MelonLoader roots, bootstrap `SyncUi`/`Resolve`, runtime stores.
- `prismlib-debug-layout` — Alt+D debug window, shared layout editor, LayoutProbe rig.
- `prismlib-input` — InputGate, MacKeys/Alt chords, wheel, Escape, keybind capture.
- `prismlib-ui` — widgets, themes/suite skin, fonts, `Words`, layers/popups, Prism settings, perf.

A new finding goes into the skill for its area, not back into this file.

## Conventions

- Terse "why" comments only; no banners, no narration of the diff. Keep landmine substance.
- `CONFLICTS.md` is the cross-mod audit (C1–C15). **Gitignored on purpose** — it names bugs in
  another author's mod and is not public until they agree.
- Cross-mod facts live in this project's memory (`prismlib`, `versioning`, `conventions`).
- **Public docs** live in PrismWebsite (`../PrismWebsite/docs/prismlib/docs/`, published at
  prismmods.github.io/docs/prismlib/). A public API change updates them in the same pass, written per
  `../PrismWebsite/agents/docs.md` (formal voice, an example per API, every example checked against source).

## Commits

Read `agents/commits.md` (kept locally, not in the repo) before any commit or push (format, splitting, no AI co-author lines).
