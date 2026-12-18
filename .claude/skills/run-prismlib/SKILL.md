---
name: run-prismlib
description: "How to build PrismLib and PrismLib.UI, install them into the game with ./dev.sh (REPOS for worktrees), refresh Facet.0.2.dll (tools/update-facet.sh), cut a release with ./release.sh <ver>, ship PrismLib.bundle and PrismLib.UI.dll in a mod's zip, version rules, and how to test (offline tools/PrismLibTest.cs, Linux ydotool rig). Use before any build, deploy, install, release, version bump, Facet DLL refresh, or in-game test of PrismLib."
---

# PrismLib dev loop, build, release and testing (moved from CLAUDE.md)

- **Each mod's `release.sh` must copy `lib/PrismLib.UI.dll` into the zip.** Leaving it out breaks
  released builds the same way, on users' machines instead of yours.
- **`PrismLib.dll` ships too, as `PrismLib.bundle` — never as a `.dll`.** `Ensure` installs it
  into the shared folder when it is newer, so a first launch needs no network; the feed keeps
  updating it in the background. Named `.dll` it would sit where MelonLoader's UserLibs or
  UMMBridge load DLLs from, and a second PrismLib would load beside the shared one. A mod's
  `release.sh` runs `lib/update-prismlib.sh` first (SHA-checked against the feed), so it ships the
  latest PUBLISHED PrismLib and fails to build if it needs an unreleased API — release PrismLib
  first. Mods pass `modsRoot` and the bundle path to `Ensure` from their UMM `modEntry.Path`.
- `AssemblyVersion` in both `Properties/AssemblyInfo.cs` must track `Prism.Version` — the
  bootstrapper picks a copy by assembly version read from file metadata.
- `raw.githubusercontent` caches `prismlib.json` for a few minutes, so a just-published release is
  not visible to clients or to `lib/update-prismlib.sh` straight away.

## Dev loop

`./dev.sh` — build both assemblies, run the offline test, and install straight into the game:
`PrismLib.dll` where the bootstrapper would have put it, `PrismLib.UI.dll` (with the Facet copy it
references) into every mod folder that already has one. It also copies them into each repo's `lib/`
named by `REPOS`, a space-separated list of sibling paths; unset, it is `../Sapphire ../Topaz
../CamDisplay`, and `REPOS=""` opts out. It prints every target it will touch (`game`, `mods`,
`repo`) and each copy as it makes it. A run from a worktree MUST pass `REPOS` (for example
`REPOS="../Topaz-suite ../Sapphire-suite ../CamDisplay-suite" ./dev.sh`), or it refreshes the main
checkouts instead. Then reload in-game (Ctrl+F10).

**No release for a test.** The release path exists so end users get the library; it has no business
in the edit-test loop. Leave the version alone while iterating — the bootstrapper only replaces its
copy when the feed's version is strictly newer, so an unbumped dev build survives the next launch.
Cut a release when something is ready to ship, not to try it.

## Build & release

- `./release.sh` — builds both projects, runs `tools/PrismLibTest.cs` (offline, asserts the
  claim/key/search rules), and compile-checks the bootstrap standalone. **xbuild, never
  `dotnet build`** (no v4.8 reference assemblies in the modern SDK).
- `./release.sh <ver>` also stamps both AssemblyInfos and `Prism.Version`, and regenerates
  `prismlib.json`. Then upload BOTH DLLs to the `v<ver>` GitHub release and push.
- **Version steps by 0.0.1** unless the change is genuinely major. The user decides versions.
- `./release.sh <ver>` also uploads `lib/Facet.0.2.dll` as a release asset and writes a `facet` entry
  (name, url, sha256) into `prismlib.json`.
- Consuming mods refresh with `lib/update-prismlib.sh` (which fetches `facet` when the feed has one);
  `deploy.sh` calls it when a DLL is missing, and fails if `lib/Facet.0.2.dll` is still missing.

- **Shipping.** `Facet.0.2.dll` ships wherever `PrismLib.UI.dll` ships: each UMM mod folder,
  `UserLibs/` for MelonLoader builds, and each mod's `lib/`. Never name or place it so that
  `PrismLib.dll`'s shared folder could load it. `./dev.sh` refreshes every copy it finds (the
  mod folders, `UserLibs/`, the standalone `UMMMods/Facet`, and each repo in `REPOS`, default Sapphire,
  Topaz and CamDisplay, space-separated, e.g. `REPOS="../Topaz-suite" ./dev.sh`; `REPOS=""` skips them all; a run from a worktree must pass REPOS explicitly) from PrismLib's
  `lib/`. It also puts `PrismLib.dll` into both shared folders that exist: `UMMMods/PrismLib/` and
  MelonLoader's `Mods/PrismLib/`. **The csproj alone names the Facet minor** (its `Reference Include`);
  every script reads it from there, so a new minor is a csproj edit plus `tools/update-facet.sh`.
  A stale `Facet.0.2.dll` elsewhere in the game folder loads first, so after `dev.sh` compare md5s.
  `tools/update-facet.sh` (`FACET_ROOT` names the tree, default `../Facet`) rebuilds Facet and refreshes PrismLib's own `lib/Facet.0.2.dll` only (dev
  machines; `dev.sh` calls it when the file is missing; it refuses a Facet tree with uncommitted
  changes unless `FORCE=1`). `release.sh <ver>` uploads it with the release and lists it
  in `prismlib.json` as `facet`, so a mod's `lib/update-prismlib.sh` fetches it with a SHA-256 check;
  until a release carries it, a mod's `lib/` gets it from PrismLib's `./dev.sh` on a dev machine.

- **Compatibility (R21).** A Facet patch release adds no public API; any new public member bumps the
  minor (a new file name). Within one minor the first loaded copy wins, so a Facet copy beside an
  older PrismLib.UI must be harmless.

## Testing

There is no headless mode. On macOS anything visual is verified by a human reloading in-game (UMM
Ctrl+F10) and screenshotting. On the Linux/Hyprland machine it can be driven from a shell:
`steam -applaunch 977950`, wait for the mod's log line, `ydotool key …` for chords (Alt+D is
`56:1 32:1 32:0 56:0`; needs `ydotoold` running), `hyprctl dispatch 'hl.dsp.cursor.move({x=…, y=…})'`
to place the pointer, and `grim -o <output>` to screenshot. Pointer MOVES reach UI Toolkit (hover
works); `ydotool` button presses reach the GAME (they move the level-select planet) but never
register as clicks in UI Toolkit, so trigger a widget from code to test it. Either way: put logic that can be checked offline in `PrismLib.dll` and check it in
`tools/PrismLibTest.cs`; the game also swallows exceptions silently, so instrument rather than assume.
