# Unity Editor Preview Bench Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the proof-of-concept `PrismMods/PrismPreview` Unity project into a committed bench. It syncs Facet's live source in as copies, and one script plays it in the editor and screenshots every Gallery window.

**Architecture:** A Unity 6000.3.25f1 project with an embedded package `com.prism.facet` whose two asmdefs (`Facet.0.2`, `Facet.Mod`) compile copies of `Facet-0.2/Facet/**/*.cs` and `Facet.Mod/Gallery*.cs`. `tools/sync.sh` mirrors those files in; `tools/check.sh` drives the open editor through the `unity` CLI (Pipeline package). `PreviewHost.cs` opens the Gallery on Play.

**Tech Stack:** bash (macOS), Unity 6000.3.25f1 editor, `unity` CLI 1.0.0 at `~/.unity/bin/unity`, `com.unity.pipeline` 1.0.0.

**Spec:** `PrismLib/docs/superpowers/specs/2026-11-15-unity-editor-preview-design.md` (read its "Design" and "Proof of concept" sections first).

## Global Constraints

- Editor is exactly 6000.3.25f1 (`/Applications/Unity/Hub/Editor/6000.3.25f1`); never upgrade it.
- Never write anything under `FACET_SRC` (default `../Facet-0.2`) or any other repo. The key viewer program is using `Facet-0.2`, `PrismLib-suite`, `Quartz/Quartz-facet` and `Topaz-suite`.
- Commits go only to the new `PrismPreview` git repo, branch `main`, never pushed. Follow `PrismLib/agents/commits.md`: Conventional Commits, and **no AI co-author or attribution lines**.
- Copies of Facet source are never hand-edited and never committed; `sync.sh` owns them.
- Every `unity command` call passes `--project-path <PrismPreview abs path> --no-banner --caller plugin --skill unity-cli`.
- Run builds and tests through `/Users/preluminance/Coding/PrismMods/.claude/skills/quiet-build/quiet.sh`.

## Review Focus

1. **A Facet file is added, removed or moved between `Facet/` and `Facet/Core/`.** The copy set must follow it, with no stale copy left to cause a duplicate type (Task 1, `test_stale_removed`).
2. **A half-written Facet file mid-edit by a key viewer agent.** `check.sh` must report it as a compile error with the compiler's line and exit 1, not hang or claim a pass (Task 2, compile-error case).
3. **The editor is not running, is still importing, or is stuck on a dialog / in Safe Mode.** `check.sh` must open or wait for it, and name the blocker from `unity status --format json` (`blockedBy`, `safeMode`) instead of timing out silently (Task 2).
4. **An unchanged file must not be rewritten.** Otherwise every sync triggers a full recompile (Task 1, `test_unchanged_not_rewritten`).
5. **Leftover symlinks from the proof of concept** (`tools/link.sh`) must be replaced by real files on the first sync (Task 1, `test_symlink_replaced`).

---

### Task 1: Git repo and `tools/sync.sh`

**Files:**
- Create: `PrismPreview/tools/sync.sh`, `PrismPreview/tools/test-sync.sh`
- Delete: `PrismPreview/tools/link.sh`
- Modify: `PrismPreview/.gitignore` (exists from the proof of concept)
- Keep, commit as they are: `Assets/Preview/PreviewHost.cs`, `Packages/com.prism.facet/{package.json, Facet/Facet.0.2.asmdef, Gallery/Facet.Mod.asmdef, Gallery/MainShim.cs}` and their `.meta`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/`

**Interfaces:**
- Produces: `tools/sync.sh [--watch]`, env `FACET_SRC` (default `<repo>/../Facet-0.2`) and env `PREVIEW_PKG` (default `<repo>/Packages/com.prism.facet`; tests point it at a scratch folder). It prints one line, `synced <n> files (<c> changed, <d> removed) from <abs src>`, and exits 0. A missing `FACET_SRC/Facet` prints an error and exits 2.

- [ ] **Step 1: Write `tools/test-sync.sh`.** It builds a throwaway `FACET_SRC` and a throwaway copy of the package folders in `$(mktemp -d)`, runs `sync.sh` against them (the package root comes from env `PREVIEW_PKG`, default `<repo>/Packages/com.prism.facet`), and prints `PASS <name>` / `FAIL <name>`. The last line is `DONE pass=N fail=M`, and the script exits 1 on any failure. Fixture source: `Facet/A.cs`, `Facet/Core/B.cs`, `Facet/bin/X.cs`, `Facet/obj/Y.cs`, `Facet.Mod/Gallery.cs`, `Facet.Mod/GalleryParts.cs`, `Facet.Mod/Main.cs`. Cases:
  - `test_copies`: package has `Facet/Facet_A.cs`, `Facet/Facet_Core_B.cs`, `Gallery/Facet.Mod_Gallery.cs` and `Gallery/Facet.Mod_GalleryParts.cs`, all regular files (`[ -f ] && [ ! -L ]`), each with content identical to its source (`cmp`).
  - `test_excluded`: no copy of `X.cs`, `Y.cs` or `Main.cs`.
  - `test_kept`: pre-seeded `Facet/Facet.0.2.asmdef`, `Gallery/Facet.Mod.asmdef` and `Gallery/MainShim.cs` survive byte-identical.
  - `test_stale_removed`: after deleting source `Core/B.cs` and re-syncing, `Facet_Core_B.cs` and its pre-seeded `.meta` are gone.
  - `test_unchanged_not_rewritten`: copy mtime is unchanged by a second sync (`stat -f %m` before/after, with `sleep 1` between).
  - `test_changed_rewritten`: editing source `A.cs` and re-syncing makes the copy match again.
  - `test_symlink_replaced`: a pre-seeded symlink `Facet/Facet_A.cs` becomes a regular file.
  - `test_missing_src`: `FACET_SRC=/nonexistent` exits 2.
  - `test_existing_names`: the copy names match today's proof-of-concept names (`Facet_Anim.cs`, `Facet.Mod_Gallery.cs`), so `.meta` files carried over from the proof of concept stay valid.

- [ ] **Step 2: Run it; expect failures.** Run: `bash tools/test-sync.sh`. Expected: `FAIL` lines (no `sync.sh` yet), exit 1.

- [ ] **Step 3: Write `tools/sync.sh`.**
  - Name rule: the path relative to `FACET_SRC`, with `/` turned into `_` (`Facet/Core/Bind.cs` becomes `Facet_Core_Bind.cs`; `Facet.Mod/Gallery.cs` becomes `Facet.Mod_Gallery.cs`).
  - Sources: `find "$src/Facet" -name '*.cs' -not -path '*/bin/*' -not -path '*/obj/*'` into `Facet/`; `"$src"/Facet.Mod/Gallery*.cs` into `Gallery/`.
  - Write a copy only when `cmp -s` says it differs or it is a symlink (`rm` the link first). Use `cp -p`.
  - Remove any `*.cs` in either folder (and its `.meta`) that is not in the new set, except `MainShim.cs`.
  - `--watch`: loop forever, re-syncing every 1 s, quiet unless something changed. Use `fswatch` if `command -v fswatch` finds it; it is not installed today, so the poll is the real path.

- [ ] **Step 4: Run the tests; expect them to pass.** Run: `bash tools/test-sync.sh`. Expected: `DONE pass=9 fail=0`.

- [ ] **Step 5: Real sync and `.gitignore`.** `rm tools/link.sh`. Run `tools/sync.sh`; expected `synced 72 files` (67 Facet + 5 Gallery). Every `Packages/com.prism.facet/{Facet,Gallery}/*.cs` is now a regular file. Append to `.gitignore`:
  ```
  Packages/com.prism.facet/Facet/*.cs
  Packages/com.prism.facet/Facet/*.cs.meta
  Packages/com.prism.facet/Gallery/*.cs
  Packages/com.prism.facet/Gallery/*.cs.meta
  !Packages/com.prism.facet/Gallery/MainShim.cs
  !Packages/com.prism.facet/Gallery/MainShim.cs.meta
  ```
  Check that the editor still compiles: `unity command script eval --code 'UnityEditor.AssetDatabase.Refresh(); return "ok";'`, then `unity command script recompile_status` shows `compilationFailed: false`.

- [ ] **Step 6: Commit.**
  ```bash
  git init -b main && git add -A && git status --short   # no synced .cs in the list
  git commit -m "feat: preview bench project with synced Facet source"
  ```

### Task 2: `tools/check.sh`

**Files:**
- Create: `PrismPreview/tools/check.sh`

**Interfaces:**
- Consumes: `tools/sync.sh` (Task 1); `Facet.Mod.Gallery.Open()`, `Facet.Mod.GalleryParts.Open()`, `Facet.Mod.GalleryEditor.Open()` (all `public static`, in the synced source).
- Produces: `tools/check.sh`, which prints one `SHOT <abs png path>` line per window and ends with `CHECK DONE errors=<e> warnings=<w>`.
  - Exit 0: clean.
  - Exit 1: a compile error, or any console warning or error. It prints each compiler or console message's first line.
  - Exit 3: the editor is not ready within 600 s. It prints `blockedBy` / `safeMode` from `unity status --format json`.
  - Exit 4: the screen is locked.
- Screenshots go to `Screenshots/<yyyyMMdd-HHmmss>-{main,parts,editor}.png`.

- [ ] **Step 1: Write `tools/check.sh`, in this order:**
  1. Refuse a locked screen: `ioreg -n Root -d1 | grep -q '"CGSSessionScreenIsLocked"=Yes'` gives exit 4 (same check as `Facet-0.2/tools/rig-guard.sh:17`).
  2. Run `tools/sync.sh`.
  3. If `unity status --project-path … --format json` lists no instance, run `unity open <project>`. Poll `unity status --format json` every 5 s for up to 600 s until `state == "ready"`; otherwise exit 3, printing `blockedBy` and `safeMode`.
  4. If Play mode is on, run `editor.playmode stop`.
  5. Force a refresh with `script eval --code 'UnityEditor.AssetDatabase.Refresh(); return "ok";'`. Poll `script recompile_status` until not compiling. On `compilationFailed: true`, print its `errors` and exit 1.
  6. Run `console clear`, then `editor.playmode start`. Then confirm frames advance: two `script eval --code 'return UnityEngine.Time.frameCount;'` calls 1 s apart must differ, else exit 3 with `editor not advancing (unfocused?)`.
  7. Wait 2 s, then `capture game_view --width 1920 --height 1080 --output-path Screenshots/<stamp>-main.png`.
  8. `script eval --code 'Facet.Mod.GalleryParts.Open();'`, wait 2 s, capture `-parts`. Same for `GalleryEditor.Open()` and `-editor`.
  9. Run `console get --level warn --tail 200` and take `counts.error` and `counts.warn`. Then `editor.playmode stop`. Print `CHECK DONE …` and exit 1 if either count is non-zero.
  - Parse JSON with `python3 -I -c` reading stdin; no `jq` dependency.

- [ ] **Step 2: Clean run.** Run: `$QB tools/check.sh`. Expected: three `SHOT` lines, `CHECK DONE errors=0 warnings=0`, exit 0. Open each PNG and confirm it shows the named window.

- [ ] **Step 3: Console-warning case.** Create `Assets/Preview/WarnProbe.cs`, a MonoBehaviour-free static class with `[RuntimeInitializeOnLoadMethod] static void W() => UnityEngine.Debug.LogWarning("probe");`. Run `tools/check.sh`. Expected: exit 1, a `probe` line, `warnings=1`. Delete the file and its `.meta`.

- [ ] **Step 4: Compile-error case.** Without touching Facet-0.2, point `FACET_SRC` at a scratch copy: `cp -R ../Facet-0.2/Facet ../Facet-0.2/Facet.Mod $TMP/src/`, then append `}` to `$TMP/src/Facet/Anim.cs`. Run `FACET_SRC=$TMP/src tools/check.sh`. Expected: exit 1, with a compiler line naming `Facet_Anim.cs`. Then run `tools/sync.sh` (default source) and `tools/check.sh` again; expected exit 0.

- [ ] **Step 5: Commit.** `git add tools/check.sh && git commit -m "feat: check.sh plays the Gallery windows and screenshots them"`

### Task 3: Bench docs and skill

**Files:**
- Create: `PrismPreview/CLAUDE.md`, `PrismPreview/.claude/skills/run-preview/SKILL.md`
- Modify: `PrismMods/CLAUDE.md` (the workspace table; not a git repo)
- Modify: memory `~/.claude/projects/-Users-preluminance-Coding-PrismMods/memory/unity-editor-ui-direction.md`

**Interfaces:**
- Consumes: `tools/sync.sh`, `tools/check.sh` and their exit codes (Tasks 1–2).

- [ ] **Step 1: `PrismPreview/CLAUDE.md`, under 40 lines.** Include:
  - what the bench is, and that it is a viewer, not a test gate (the in-game autotest still is);
  - never edit synced copies, and never write to `FACET_SRC`;
  - the layout;
  - "load skill `run-preview` before any run".

- [ ] **Step 2: `run-preview` SKILL.md.** Use frontmatter `name: run-preview` and a description that names sync, check, by-hand Play and the UI Toolkit Debugger. Body:
  - exact commands for `sync.sh`, `sync.sh --watch` and `check.sh`, with their exit codes;
  - by hand: open the project, press Play; Window > UI Toolkit > Debugger, pick the `FacetGallery` panel;
  - the proof-of-concept findings worth keeping: symlinks are not re-read; the first open needs the terms dialog; captures need `--width/--height` or come out soft; windows look faintly see-through (unconfirmed against the game);
  - `FACET_SRC` for another worktree;
  - what the bench does not prove (from the spec).

- [ ] **Step 3: Workspace table.** Add a row to `PrismMods/CLAUDE.md`: `` | `PrismPreview` | PrismPreview · main | `run-preview` | ``.

- [ ] **Step 4: Memory.** In `unity-editor-ui-direction.md`, replace "As of 2026-11-15 no Unity editor is installed on this Mac" with: the editor and CLI are installed (paths above), the bench lives in `PrismMods/PrismPreview`, the user chose preview over UXML authoring, and the spec path.

- [ ] **Step 5: Verify, then commit.** A fresh shell runs `tools/check.sh` from the skill's commands alone and exits 0. Then:
  ```bash
  git add CLAUDE.md .claude && git commit -m "docs: bench guide and run-preview skill"
  ```

## Deviations from the spec (plan's calls)

- **No `PreviewMenu.cs`.** `check.sh` opens windows through `script eval`, which the proof of concept proved works, so an editor menu adds nothing yet.
- **No `Preview.unity` scene.** `PreviewHost` boots itself with `[RuntimeInitializeOnLoadMethod]` in whatever scene is open.
