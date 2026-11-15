# Unity editor preview bench for Prism UI

Date: 2026-11-15. Status: approved 2026-11-15; revised after the proof of concept.

## Intent

The user wants future Prism UI development to go "through the Unity editor". Asked what that should
mean, they chose **preview over design**: UI stays built in C# (Facet, PrismLib.UI, the mods), and
the editor becomes the place to *look at* and *inspect* it, fast, without launching ADOFAI.

What the bench buys:

- **A faster look.** Save a `.cs` file, the editor recompiles, press Play, see the change, instead of
  `build.sh` + copy DLL + launch the game through Steam + wait for the rig.
- **Inspection.** The UI Toolkit Debugger shows a running panel's live element tree, resolved styles
  and layout boxes, which today only the in-game probes and logs approximate.
- **Screenshots without the game.** An agent can drive the editor with the `unity` CLI
  (skill `unity:unity-cli`), enter Play mode and capture the Game view. Visual checks then no longer
  need the player's game closed and the Steam rig free. They still need an unlocked screen.

## Goals

1. A Unity 6000.3.25f1 project, `PrismMods/PrismPreview`, that compiles Facet's current source and
   opens Facet's existing Gallery in Play mode.
2. Edit Facet source in its worktree, and the preview picks the change up with no build step. A sync
   copies changed files into the project, and the editor recompiles.
3. A scripted, headless-capable check: open the project, play, open the Gallery, read the console,
   save a Game view screenshot (for agents and future plans). The editor window is visible and takes focus while it runs.
4. Room to add **one mod screen at a time** later (user's choice: "3, start with parts").

## Non-goals

- Authoring UI in UI Builder, UXML or USS, and shipping editor-made assets (AssetBundles) to the
  mods. Rejected in favour of preview. Recorded below so it is not re-argued; it can be revisited as its
  own spec.
- Replacing any existing test. `test.sh`, the CI stub builds and the in-game autotests stay the
  gate; the preview is a viewer.
- Mod screens (Quartz pages, key viewer editor, Topaz, Sapphire, CamDisplay) in this first cut.
- Running Facet's AutoTest inside the editor. Possible later; not needed for "see it".

## Anti-goals (a failure even if it works)

- Any change to shipped code or packaging to suit the editor. The bench adapts to Facet, not the
  reverse; nothing is written into `Facet-0.2` or any other mod repo.
- Disrupting the running key viewer program (plans 17, 15A, 13b, 15B). Those plans stay code-built,
  do not use the bench, and the bench never builds into or writes to their worktrees.
- A preview that silently drifts from what ships (for example a forked copy of Facet source). It must
  compile copies of the live files, re-synced before every look and never hand-edited.

## Constraints (verified 2026-11-15)

- **Editor version:** the game is Unity 6000.3.25f1 (`docs/game-knowledge.md`); the editor must be that
  exact build. None is installed on this Mac (no `/Applications/Unity`, no `unity` CLI). Installing needs
  the user's go-ahead and a Unity account sign-in that only the user can do (Personal licence).
- **Platform modules:** none needed. Preview runs in the Mac editor; nothing is built for Windows or
  Linux, so no build-support modules.
- **Facet is game-agnostic:** nothing under `Facet/` may name the game, so the preview project lives
  outside the Facet repo. That is also where later mod screens must live.
- **Facet compiles cleanly as Unity source:** netstandard2.1, only dependency `UnityEngine.Modules`
  (compile-only), no C# 10+ syntax found (no file-scoped namespaces, global usings, raw strings),
  one subfolder (`Facet/Core`). Its assembly name is `Facet.0.2` and it grants
  `InternalsVisibleTo("Facet.Mod")`.
- **The Gallery is loader-free:** in `Facet.Mod/`, only `Main.cs` names a loader. `Gallery*.cs` uses
  Facet plus one call to `Main.Log`.
- **`bin/` and `obj/` sit inside `Facet/`** and hold generated `.cs` (`Facet.AssemblyInfo.cs`). Unity
  would compile those too (duplicate attributes), so the project cannot take the whole folder.
- **IL2CPP is not a factor.** Facet UI is Mono-only already; the IL2CPP and KeyViewer builds ship no
  Facet menu (`Quartz.csproj`).
- **Quartz CI** builds against stubs and never sees this project; nothing changes there.

## Approaches considered

- **A. Compile the source in the editor (chosen).** The preview project brings in Facet's `.cs` files
  and compiles them in two asmdefs. Fastest loop (save, sync, recompile, Play), full debugger, no Facet
  repo change. First drafted as per-file symlinks; the proof of concept showed that Unity does not
  reliably re-read a symlink's target (see Proof of concept), so the files are copied by a sync script.
  Trade-off: the editor compiles Facet itself, so it is not the shipped binary byte for byte; the
  in-game autotest remains the proof.
- **B. Drop in built DLLs.** Exactly what ships, but each look costs build + copy + reimport, and the
  Gallery lives in `Facet.Mod.dll`, which needs the loader DLLs, so a separate gallery DLL would
  have to be invented. Rejected: slow loop, extra artefact.
- **C. Unity project inside the Facet repo.** Rejected: later mod screens name the game, which Facet
  forbids, and `Facet-0.2` is busy with the key viewer program.
- **Authoring UXML/USS and shipping AssetBundles** (a different scope, not an approach to this one).
  Rejected by the user in favour of preview. Notes kept for a future spec: runtime cannot parse
  UXML/USS but can load editor-compiled assets from bundles; bundles are per platform (three per
  mod); Facet parts in UI Builder would need Unity's UxmlElement source generator, which only runs on
  editor-compiled code; Topaz shipped fonts as a bundle until 1.3.x and dropped it.

## Design

### Toolchain

1. Install the `unity` CLI, then Unity 6000.3.25f1 for macOS Apple silicon, no extra modules
   (`unity:unity-cli`, references/editors-install.md). **Ask the user before each install.** The user
   signs in and activates the Personal licence themselves.
2. Create `PrismMods/PrismPreview` as a 3D (built-in render pipeline) project; no template content is
   needed. Add `com.unity.pipeline` so the CLI can drive the editor (`unity pipeline install`).
3. Own git repo, `main` branch, standard Unity `.gitignore` (`Library/`, `Temp/`, `Logs/`,
   `UserSettings/`, `obj/`). Not pushed until the user says so.

### Project layout

```
PrismPreview/
  Assets/
    Preview/
      Preview.unity            one scene: camera + a PreviewHost GameObject
      PreviewHost.cs           on Play: opens Facet's Gallery (Gallery.Open)
      Editor/PreviewMenu.cs    menu item + CLI entry: play, open Gallery, screenshot
  Packages/
    com.prism.facet/
      package.json
      Facet/      Facet.0.2.asmdef  + copies of Facet-0.2/Facet/**/*.cs      (synced, gitignored)
      Gallery/    Facet.Mod.asmdef  + copies of Facet-0.2/Facet.Mod/Gallery*.cs (synced, gitignored)
                  MainShim.cs       `Facet.Mod.Main.Log` -> Debug.Log (stands in for Main.cs)
  tools/
    sync.sh       copies the source in from FACET_SRC (default ../Facet-0.2); --watch keeps doing it
    check.sh      the visual check: sync, play, open each Gallery window, console errors, screenshots
```

- **Copies, not symlinks.** The proof of concept found that Unity does not reliably re-read a symlink's
  target. `sync.sh` mirrors every `*.cs` under `Facet/` (excluding `bin`, `obj`) and
  `Facet.Mod/Gallery*.cs` into the package folders. It deletes copies whose source is gone, rewrites only
  files whose content changed (so the editor recompiles only for real edits), and leaves the asmdefs and
  `MainShim.cs` alone. `--watch` re-syncs on change (`fswatch`, if installed, else a 1 s poll) for working
  by hand. `check.sh` always syncs first. The copies are gitignored and never edited in place: a change
  made there would be overwritten on the next sync.
- **Flattened names.** A file is copied as its path with `/` turned into `_` (`Core/Bind.cs` becomes
  `Core_Bind.cs`), so two folders cannot collide.
- **Asmdef names match the shipped assemblies** (`Facet.0.2`, `Facet.Mod`) so `InternalsVisibleTo`
  keeps working and the Gallery sees what it sees in game.
- **`FACET_SRC` picks the worktree** (Facet-0.2 today, `Facet` main or a later minor tomorrow).
  The editor only reads those files, so pointing it at a worktree a plan is editing is safe. It may
  show a half-written state mid-edit, which is a viewing artefact, not a problem.
- `MainShim.cs` is the only preview-side stand-in for game or loader code in this cut.

### Running and testing

- **By hand:** open the project, open `Preview.unity`, Play; the Gallery appears in the Game view;
  Window > UI Toolkit > Debugger, pick the Gallery panel.
- **By agent (`tools/check.sh`):** `sync.sh`; `unity open` (or batch editor); wait ready;
  `unity command editor.playmode start`; the PreviewMenu command opens the Gallery and waits for
  `WarmUp.Drawn`-equivalent (one drawn frame); read console errors; save
  `PrismPreview/Screenshots/<time>.png`; stop Play. It exits non-zero on a compile error or any console
  error. Follow `unity:unity-cli` references/playmode-verification-loop.md: an unfocused editor can
  freeze at frame 1, so confirm frames advance before trusting a screenshot.
- **The check runs a visible, focused editor window** (decision: drafter's call). The Game view needs
  one, and an unfocused editor can freeze at frame 1. This matches the in-game rule that test
  launches may take focus. A truly headless run would mean rendering Facet's privately created
  `PanelSettings` into a RenderTexture by reflection. That is a separate mechanism, out of scope here.
  Like the rig, `check.sh` refuses a locked screen.
- **Picking up edits.** `check.sh` syncs, then forces an asset refresh (`AssetDatabase.Refresh` through
  `script eval`) and waits for compilation to finish before playing. By hand, run `tools/sync.sh --watch`;
  the editor sees the copies change when it regains focus, or press Cmd+R.
- **What the check shows** (decision: drafter's call). It opens the Gallery's main window, then the Parts
  window and the Editor window, waits for each to draw a frame, and saves one screenshot per window.
  The Editor window's per-frame key polling (`GalleryEditor.PollKeys`) is not required to work in
  this cut; it may be inert in Play mode.
- **What the bench does not prove:** font loading from game paths, the game's input hold, loader
  wiring, cross-mod shared state, and Unity-2022 behaviour. The in-game autotest still covers those.

### What stays code-built

Everything. Facet parts, PrismLib.UI, every mod screen and every in-flight plan keep their C#
construction and their tests. The bench adds a viewer and changes no shipped file.

## Adoption order

1. **Bench with Facet parts** (this spec). Usable read-only during the key viewer program; the
   program's own agents do not call it.
2. **First Facet plan after the key viewer program** adds a "look in the preview" step to its visual
   tasks (screenshot via `check.sh`), alongside, not instead of, the in-game autotest.
3. **Mod screens, one per plan that changes one.** The plan adds that screen to the preview with fake
   data and whatever stubs it needs (Quartz's `stubs/` is the likely source for game types). First
   candidate: whichever screen the next post-program plan touches. Not chosen here.

## Left to the builder

- Exact CLI commands and the batch-versus-interactive split in `check.sh`.
- How `PreviewHost` supplies the Facet host options the Gallery expects (mirror what `Main.cs` sets
  up, minus loader calls).
- Screenshot resolution and naming.

## Proof of concept (2026-11-15)

Done by hand in `PrismMods/PrismPreview` (not yet in git):

- **Installed:** the `unity` CLI at `~/.unity/bin/unity`, editor 6000.3.25f1 arm64 at
  `/Applications/Unity/Hub/Editor/6000.3.25f1`, and a Personal licence (the user activated it and accepted
  the editor's terms dialog on first open). `com.unity.pipeline` 1.0.0 is in the project manifest.
- **Compiles unchanged:** 67 Facet files plus `Gallery*.cs` built as `Facet.0.2` and `Facet.Mod` with
  0 errors and 0 warnings; `InternalsVisibleTo` works.
- **Draws:** in Play mode the Gallery, Parts and Editor windows render, console clean.
  `PreviewHost` boots itself with `[RuntimeInitializeOnLoadMethod]`, so no scene asset is needed.
- **CLI commands that work:** `unity command editor.playmode start|stop`,
  `capture game_view --output-path <png>`, `console get --level warn`,
  `script eval --code 'Facet.Mod.GalleryParts.Open();'`, `script recompile_status`.
- **Symlinks fail:** an edit to a symlink's target was not compiled after `AssetDatabase.Refresh`,
  `ImportAsset(ForceUpdate)` or `touch -h` on the link, and re-creating the link gave a value one edit
  behind. A plain file in the same folder updated every time. Hence the copy layout above.
- **Seen, not investigated:** windows are faintly see-through (rows of a window behind show); captures
  look soft because `capture game_view` downsamples a 1386×781 Retina Game view to 1280×720 (pass
  `--width/--height` or fix the Game view size). Compare both against the game before calling either a bug.

## Next step

Turn this into an implementation plan (`superpowers:writing-plans`): sync script, the PoC files
tidied into git, `check.sh`, and a short skill for the bench.
