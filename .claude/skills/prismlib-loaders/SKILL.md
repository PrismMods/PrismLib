---
name: prismlib-loaders
description: "How PrismLib finds its mods root under UMM and MelonLoader (SharedDir, Ensure with modsRoot), where PrismLib.dll / PrismLib.UI.dll / Facet DLLs are installed and resolved (UserLibs, Mods, UMMMods, Plugins), and how PrismBootstrap SyncUi/Resolve treat Quartz-style runtime stores. Also PrismModHost (one mod built for both loaders: folders, settings import, turning off the UMM copy). Use when touching bootstrap/PrismBootstrap.cs or PrismModHost.cs, install paths, DLL resolution, or a MelonLoader build."
---

# PrismLib under both loaders, bootstrap and runtime stores (moved from CLAUDE.md)

- **The bootstrap carries Facet along.** `PrismBootstrap.SyncUi` gives every PrismLib.UI copy's
  folder (mod folders and `UserLibs/`) each `Facet.<major>.<minor>.dll` beside the newest copy that
  it lacks or has older, and `Resolve` answers `Facet.<major>.<minor>` from the mod's own folder,
  `UserLibs/`, then any sibling mod folder. Neither reads from or writes to the shared PrismLib
  folder. `tools/check-bootstrap.sh` (run by `release.sh`) pins both against a throwaway mods root.
  Runtime stores count as copy folders too, in both layouts (`<mods>/<Mod>/Runtime/versions/<ver>/` and
  `<game>/UserData/<Mod>/Runtime/versions/<ver>/`, under both `Mods` and `UMMMods`), and `Resolve` finds
  Facet there. Quartz ships `PrismLib.bundle`, `PrismLib.UI.dll` and `Facet.0.2.dll` only in its store
  and refreshes its gitignored `lib/` with `tools/update-prismlib.sh`; `dev.sh` refreshes any store
  copy that already holds a `PrismLib.UI.dll`. Topaz, Sapphire and CamDisplay see stores once they next
  release; until then Quartz's own sync converges every copy one launch later.

## Both loaders

UMM gives each mod a folder (`<game>/UMMMods/<Mod>/<Mod>.dll`); **MelonLoader mods are flat DLLs in
`<game>/Mods`**. `SharedDir` decides the mods root by NAME (`Mods`, `UMMMods`, `Plugins`) rather
than by walking up a fixed number of levels, which is what it used to do — that put PrismLib in the
game root for a MelonLoader mod. Verified by running `Ensure` from a DLL placed in each layout
(`/tmp/loadercheck`), not by reading the code.

A mod whose code does not run from its own folder passes the root: `Ensure(log, minimum, modsRoot)`.
Quartz loads from a versioned runtime store (`…/Runtime/versions/<ver>/`), where the guess put
PrismLib at `…/Runtime/versions/PrismLib` — reproduced, and fixed by the anchor, in the same kind of
layout check (2026-11-05). `UserLibs` is `<modsRoot>/../UserLibs` either way.

`SyncUi` and `Resolve` look at both mods roots (`Mods`, `UMMMods` and `Plugins`, whichever exist beside each
other) and at every runtime store: `<root>/<Mod>/Runtime/versions/<ver>/` and
`<game>/UserData/<Mod>/Runtime/versions/<ver>/`. The layout is Quartz's, the rule is generic: a
version folder with a `PrismLib.UI.dll` is a copy, one without is left alone.

The resolver searches beside the mod, then the shared folder, then `<game>/UserLibs`. A MelonLoader
build must not ship `PrismLib.UI.dll` in `Mods/` itself: MelonLoader scans `Mods/*.dll` for a
`MelonMod` and warns about anything that has none. CamDisplay's ML build ships it in **UserLibs**. New ML
builds use a folder per mod instead (next section): every mod shares the one `UserLibs/` copy, and
Celestine Client deletes it for all of them when it removes one mod.

## PrismModHost: one mod, two builds

`bootstrap/PrismModHost.cs` (vendored by copy, like `PrismBootstrap.cs`) holds what a loader gives a mod:
folders, logging, reload, the zip's name. No mod uses it yet; the plan is
`docs/superpowers/plans/2026-12-23-21-sapphire-topaz-melonloader-builds.md`. `Umm(…)` is one folder for
everything. `Melon(…)` splits it: `Mods/<Id>.dll`, shipped files in `Mods/<Id>Files/`, the player's in
`UserData/<Id>/`.

- Order at start: `ImportUserFiles`, `RetireUmmCopy`, `ResolvePayload`, `PrismBootstrap.SyncUi`, then
  anything that names a PrismLib.UI or Facet type. `PrismBootstrap.Resolve` looks beside the DLL, so it
  does not find `Mods/<Id>Files/`; `SyncUi` does level the copies there.
- `ImportUserFiles` copies the other build's files while this one has no `Settings.xml`. It copies the
  settings last, so an import cut short runs again.
- `RetireUmmCopy` renames `Info.json` to `Info.json.disabled`, not `.retired`: Topaz's `FromBismuth`
  deletes a Bismuth folder that holds an `Info.json.retired`, player files included.
- `tools/check-modhost.sh` (run by `release.sh`) pins all of it on throwaway game folders. It passes on desktop Mono 6.14 and
  on Unity 6000.3's Mono 6.13 (2026-12-23); not yet run in the game.
- Mono matches a loaded assembly by name and ignores the version, also when it was loaded from bytes,
  and `Assembly.LoadFrom` returns the loaded one instead of a second copy (same date, both Monos).

Nothing in PrismLib or PrismLib.UI references UMM. The mod's own entry point calls
`PrismBridge.Init`, from `OnLoad` under UMM or `OnInitializeMelon` under MelonLoader.
