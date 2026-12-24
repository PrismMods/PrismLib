# MelonLoader builds of Sapphire and Topaz (plan 21) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Status:** written 2026-12-23. Tasks 1 to 4, 6, 7 and 9 are done, checked without the game, reviewed and fixed (see "Review of tasks 1 to 7"). Nothing has run in the game yet: Tasks 5 and 8 come next, then Task 10. The user settled decisions 1 to 8 on 2026-12-23 ("Use the defaults"). Decision 9 is open and blocks only Task 10. The user said to go on with the next tasks on 2026-12-24.

**Goal:** Sapphire and Topaz each ship a second build that MelonLoader (ML) loads directly, without UMMBridge, from the same source tree and at the same version as the Unity Mod Manager (UMM) build.

**Architecture:**
- Each mod's code stops naming UMM types. A small host object (`PrismModHost`, one shared source file) carries what a loader provides: id, version, folders, logging, reload.
- Two thin entry files fill it in: `Startup.cs` for UMM (as today) and a new `LoaderMl.cs` for ML. The csproj compiles one or the other, chosen by a `LoaderTarget` property. This is CamDisplay's pattern. Quartz's versioned runtime store is not needed.
- The ML build is one DLL in `Mods/`, one folder with the shipped files beside it, and the player's own files in `UserData/`.

**Tech Stack:** SDK-style csproj (`Sapphire` net48, `Topaz` netstandard2.1), `dotnet build`, Harmony 2.3.6/2.4.3 under UMM, HarmonyX 2.10.2 under ML, MelonLoader 0.7.3, PrismLib/PrismLib.UI/Facet 0.2, Dart for Celestine Client.

**Spec:** the user's request, verbatim: "Also plan for ML builds for both sapphire and topaz for the first time". There is no design document. The sections "Design" and "Decisions for the user" stand in for one.

## Global Constraints

- The UMM build keeps its names and behaviour: assembly `Sapphire.dll` / `Topaz.dll`, `Info.json`, entry `<Mod>.Startup.Load`, `Settings.xml` format, zip names `Sapphire-<version>.zip` and `Topaz.zip`. Installed copies and released updaters depend on them.
- `LoaderTarget` defaults to `UMM`, so every existing script and check keeps building what it builds today.
- Both builds of a mod always release together, with the same version, in the same GitHub release.
- The ML zip's name must not start with `Sapphire` or `Topaz` (see "Artifacts").
- `PrismLib.dll` ships only as `PrismLib.bundle`, never as a `.dll`.
- Files in `PrismLib/bootstrap/` are vendored by copy and must stay byte-identical (`PrismLib/tools/check-vendored.sh`). They use older C#: no file-scoped namespaces, no `??=`.
- Use only Harmony calls that exist in both Harmony versions (`PrismLib/docs/game-knowledge.md`, "Loaders").
- Keep the "This game is modded (…)" log line in both builds (7th Beat Games' modding rules).
- Player-facing text and install steps are written for beginners: click by click, one OS at a time.
- Commit only files the task changed. Both repos have other people's uncommitted work. Read the repo's `agents/commits.md` before each commit (format, no AI co-author lines).

## Review Focus

1. A player who used the UMM build on MelonLoader through UMMBridge installs the ML build: their settings, key counts, profiles and backups must be there on first start (Tasks 1 and 9).
2. Both builds are installed at once on MelonLoader: only the ML build runs. No doubled overlay, menu or patches (Task 1).
3. An older released Sapphire or Topaz checks for updates after a release that carries both zips: it must install the UMM zip, whatever order GitHub lists the files in (Tasks 4 and 7).
4. Several suite mods with different PrismLib.UI versions on MelonLoader: exactly one copy loads, and removing one mod does not break another (Tasks 3 and 5).
5. The game closes, or MelonLoader shuts down, without the player closing the menu: settings and key counts are saved (Tasks 3, 5 and 8).

---

## What was checked, and how

Paths are relative to `/Users/preluminance/Coding/PrismMods`. Line numbers were read on 2026-12-23 in working trees that had uncommitted edits, so search for the name if a line has moved.

**Checked by building throwaway copies outside the repos.** Both mods were ported the way this plan describes and built for both loaders: four builds, 0 errors.
- The ML DLLs reference `MelonLoader` and `0Harmony` 2.10.2 and do not reference `UnityModManager`. Embedded resource names are the same in both builds.
- Real MelonLoader has a global `Harmony` namespace, which breaks the bare type name `Harmony` that both mods use. Referencing MelonLoader through an extern alias avoids it, with no other file changed.
- Switching `LoaderTarget` back and forth in one tree works when the ML build has its own `obj/ml` and `bin/ml`.

**Checked by running the real `PrismBootstrap.cs` on desktop Mono with stand-in DLLs.** Two ML mods, each with its own `PrismLib.UI.dll` in a folder under `Mods/`: the older copy was upgraded before either loaded, and both mods shared one loaded copy.

**Read in code or IL.**
- UMM's `ModSettings` is a plain `XmlSerializer` file, `<mod folder>/Settings.xml`, and the base class adds no fields. A settings class without the base reads and writes the same file.
- MelonLoader 0.7.3 calls `OnDeinitializeMelon` for every mod when the game quits, so saving there is enough.
- MelonLoader 0.7.3 patches a mod's whole assembly by itself unless it carries `[assembly: HarmonyDontPatchAll]`. Both mods already patch themselves, so without it every patch applies twice.
- MelonLoader 0.7.3 looks inside a folder under `Mods/` only if it holds a `manifest.json` (default settings).
- UMMBridge starts UMM, which then reads the `Info.json` files, in its `OnApplicationStarted`. `game-knowledge.md` records that ML mods initialise before that.
- Celestine skips **both** mods when two have the same id (`Celestine/src/…/LoadOrder.cs`). It ignores a folder in `Mods/` with no `Info.json` or `mod.json`.

**Unverified** (no MelonLoader install was available on this Mac, and the game was not to be started):
- Anything about the ML builds actually running in the game.
- That retiring the UMM copy (Task 1) takes effect in the same launch rather than the next one.
- The behaviour of MelonLoader versions other than 0.7.3.
- The order in which GitHub's API lists a release's files. The plan avoids depending on it.
- What Celestine Client does with a Topaz or Sapphire install when the player switches the game between loaders.
- Whether either mod is listed on TUF, where the Client picks a `.zip` by its own rule.

## Design

### 1. What ties each mod to UMM, and the seam

| | Sapphire | Topaz |
|---|---|---|
| Entry | `Startup.cs` | `Startup.cs` |
| Lifecycle, logger, paths | `MainClass.cs` L9–125, L161, L578 | `MainClass.cs` L9–140, L268, L278, L365, L395, L555 |
| Settings base class | `Settings/Settings.cs` L47, L240 | `Settings/Settings.cs` L64, L824 |
| Reload button | `Util/ModReload.cs`, `UI/Menu/Pages.cs` L388 | `Util/ModReload.cs`, `UI/Menu/Pages.Misc.cs` L198 |
| Updater | `Util/UpdateService.cs` L157, L231 (paths and file name only) | `Util/UpdateChecker.cs` L100, L330, L371, L466 |
| Other | `Util/PrismBridge.cs` L38 (mods folder guessed from `ModPath`) | `Util/PrismBridge.cs` L39 (same), `Util/GameFontApplier.Scope.cs` L111 (reads UMM's mod list) |

Everything else already goes through `MainClass.Logger`, `MainClass.ModPath` and `Settings.Save`, which keep their names. Frames come from each mod's own ticker object, not from UMM, so ML needs no `OnUpdate`.

Two other approaches were rejected:
- **Stand-in UMM types inside the ML build.** Slightly fewer edits, but every later reader has to know the types are fake.
- **`#if` blocks through `MainClass`.** Two versions of the same lifecycle code to keep in step.

### 2. ML lifecycle

| Moment | UMM build (unchanged) | ML build |
|---|---|---|
| Start | `Startup.Load`: `SyncUi`, `Setup`; then UMM calls `OnToggle(true)` | `OnEarlyInitializeMelon`: resolver, `SyncUi`, take over the UMM copy's files, turn that copy off. `OnInitializeMelon`: `Setup`, `SetEnabled(true)` |
| UI not ready yet | Existing deferred start on the first scene load | Same code |
| Per frame | Own ticker | Own ticker |
| On/off switch | UMM's checkbox | None: MelonLoader has no such switch. Topaz's own master switch and Sapphire's corner switch stay |
| Settings button | UMM's window | None: Alt+T / Alt+E as always |
| Save | Menu close, UMM's save, unload | Menu close, `OnDeinitializeMelon` |
| Reload | UMM or Celestine | Not possible: the button shows the existing text "This loader can't reload mods. Restart the game instead." |
| Log | UMM log, `TopazLog.txt` / `SapphireLog.txt` | MelonLoader log, same files in `UserData/<Mod>/` |

### 3. Files on disk under ML

```
<game>/Mods/Topaz.dll                      the mod (assembly name Topaz, as in the UMM build)
<game>/Mods/TopazFiles/                    shipped files; every update replaces them
    manifest.json                          MelonLoader skips a folder without one
    Runtime/versions/UserLibs/PrismLib.UI.dll
    Runtime/versions/UserLibs/Facet.0.2.dll
    PrismLib.bundle
    Resources/…
<game>/UserData/Topaz/…                    the player's files; never in a zip
<game>/Mods/PrismLib/PrismLib.dll          the shared copy, installed by PrismBootstrap as today
```

This differs from CamDisplay, which puts `PrismLib.UI.dll` and Facet in `UserLibs/` and its bundle in `UserData/`. Reading Celestine Client showed two problems with copying that layout to more mods:
- The Client records every path a zip placed. Removing, turning off or updating one mod removes its recorded `UserLibs/PrismLib.UI.dll`, which the other suite mods need too (`core/lib/src/mod_ops.dart`, `remove`).
- On an update, files under `UserData/` always win over the new ones (`_restoreUserFiles`). Shipped fonts and `PrismLib.bundle` in there would stay at the first installed version for good.

With a folder per mod, nothing is shared on disk, `SyncUi` keeps the copies level as it does for UMM, and the zip never touches the player's files.

Every part of `Runtime/versions/UserLibs` counts. MelonLoader looks at each type of a mod before the mod's own code runs, so PrismLib.UI must be found by then. Below a folder with a `manifest.json` it loads what is in a folder named `UserLibs` before any mod, and takes the newest copy of all mods. `<mod>/Runtime/versions/<any name>/` is a place `SyncUi` already keeps level, so `PrismBootstrap.cs` did not change. A small resolver in the ML entry stays, for Celestine's stand-in MelonLoader and for a MelonLoader set to skip subfolders. `tools/check-mlzip.sh <zip> <Mod>` loads a release zip the way MelonLoader does and fails when a type cannot be found.

The copy that CamDisplay's ML build puts in the game's own `UserLibs/` takes part in the same choice, so an older one there does no harm.

The assembly name stays `Topaz` / `Sapphire` in both builds, because released Sapphire versions find Topaz by that name for Edit mode (`Sapphire/Sapphire/Util/Tweaks.cs` L51).

### 4. Moving from the UMM build

On its first ML start, with no `UserData/<Mod>/Settings.xml` yet, the mod **copies** the player's files from the UMM copy (`UMMMods/<Mod>/` or `Mods/<Mod>/`). It skips DLLs, `Info.json`, `Resources/`, `PrismLib.bundle`, the log and updater leftovers, the same rule as `Topaz/Topaz/Util/FromBismuth.cs` `CopyData`. The originals stay. The copy happens once: later changes do not travel back.

If the UMM copy is in `UMMMods/`, UMMBridge would run it as well, so the ML build renames its `Info.json` to `Info.json.disabled`. Topaz already turns off old Bismuth installs with such a rename, but its name for it, `Info.json.retired`, must not be reused: `FromBismuth` deletes a Bismuth folder that holds that file. Reinstalling the UMM build brings the file back.

Going the other way, a UMM build that finds no `Settings.xml` of its own copies from `UserData/<Mod>/`.

### 5. Loaders side by side

| Setup | Result |
|---|---|
| MelonLoader, ML build only | Works without UMMBridge. This is the point of the build |
| MelonLoader + UMMBridge, both builds of one mod | The ML build runs and retires the UMM copy |
| MelonLoader + UMMBridge, mixed suite (Quartz ML, Topaz UMM, …) | Supported. The mods meet through the one shared `PrismLib.dll`, as Quartz ML and Topaz UMM do now. The shared copy is `Mods/PrismLib/` or `UMMMods/PrismLib/`; the first one loaded serves everyone, and `Ensure` refuses one that is too old |
| Celestine | Keeps getting the UMM build, which has the on/off switch and Reload there. The ML build should also load, without either |
| Celestine, both builds by hand | Neither loads ("duplicate id"). The README says to keep one |
| Native UMM | UMM build only |
| MelonCompat | No longer maintained and points to UMMBridge. Not a target |

### 6. Artifacts and Celestine Client

| | UMM (unchanged) | ML (new) |
|---|---|---|
| Sapphire | `Sapphire-<version>.zip` | `ML-Sapphire-<version>.zip` |
| Topaz | `Topaz.zip` | `ML-Topaz.zip` |

Released updaters take the **first** `.zip` whose name starts with `Sapphire` or `Topaz` (`UpdateService.cs` L157, `UpdateChecker.cs` L330). An ML zip called `TopazMl.zip` could therefore be unpacked into players' UMM folders. The `ML-` prefix rules that out for every version already out there.

`mods.json` already has fields for a second build, and the bot fills in the rest: add `"assetMelon": "^ML-Topaz\\.zip$"` and `"assetMelon": "^ML-Sapphire-.*\\.zip$"`. The Client gives MelonLoader players the ML build, and gives Celestine players the ML build only when its version is newer than the UMM one. Equal versions keep Celestine on the UMM build.

**This must not be switched on before Task 9.** Once `assetMelon` is there, the next version moves every MelonLoader player from `UMMMods/Topaz` to the ML build. The Client removes the old folder first, and the player's files go into its undo history, where the mod cannot find them.

## Decisions for the user

**Settled 2026-12-23:** the user chose the default for 1 to 8, and the tasks below follow those. 9 has no default and stays open until the first release.

1. **Who is the ML build for?** Default: MelonLoader players only. Celestine keeps the UMM build, because Celestine cannot switch ML mods on and off or reload them.
2. **Both builds present on MelonLoader: may the ML build retire the UMM copy** by renaming its `Info.json`? Default: yes. The alternative is a guard like Quartz's, where the second build stays asleep. It only works once both installed builds have the guard.
3. **Settings when switching.** Default: copied once, originals kept. The alternative is one shared folder for both builds, which would move every UMM player's files.
4. **File layout.** Default: a folder per mod in `Mods/`, as above. The alternative is CamDisplay's `UserLibs/` layout, which needs two more Client fixes first.
5. **Zip names** `ML-Topaz.zip` and `ML-Sapphire-<version>.zip`. Any name works that does not start with the mod's name.
6. **When the Client offers it.** Default: publish the ML zips for hand installation in one release, and add `assetMelon` one release later, after the Client update from Task 9 is out. Older Clients read the same `mods.json` and would still lose sight of the settings; it was not checked how many players run one.
7. **Order.** Default: Sapphire first. It is the smaller port, its updater already unpacks the right way, and it is in alpha.
8. **Where to test on real MelonLoader.** Celestine's README says MelonLoader 0.7.3 has no Apple Silicon build (support is listed for 0.7.4, which this plan has not checked against), and no install was found on this Mac. Default: a separate MelonLoader instance made with Celestine Client. If it does not start on this Mac, a Windows machine or a tester is needed before release.
9. **Version numbers** for the first releases with ML builds.

## Tasks

Order: 1, then 2–5 (Sapphire), then 6–8 (Topaz), then 9 and 10. Task 1 is shared and done once. Task 9 touches only the Client and can run any time.

**Before Task 1:** the PrismLib `Keys.cs` fix and the open Sapphire and Topaz edits must be committed by whoever owns them, since Tasks 2, 6 and 7 change some of the same files (Topaz's `Settings.cs`, `Topaz.csproj`). Run every build and test through the `quiet-build` skill.

### Task 1: Shared host file (PrismLib)

**Files:**
- Create: `PrismLib/bootstrap/PrismModHost.cs`
- Create: `PrismLib/tools/check-modhost.sh` (same style as `check-bootstrap.sh`: `mcs` and a temporary game folder)
- Modify: the header comment of `PrismLib/tools/check-vendored.sh`, skill `prismlib-loaders`

**Interfaces — produces** (namespace `PrismLib.Bootstrap`, no Unity or loader types):

```csharp
public sealed class PrismModHost
{
    public string Id, Version;
    public string Data;         // the player's files: settings, logs, profiles
    public string Payload;      // shipped files: Resources/, PrismLib.bundle
    public string ModsRoot;     // the folder PrismLib/ is installed under
    public string InstallRoot;  // where this build's release zip unpacks
    public string AssetPrefix;  // first part of this build's zip name
    public Action<string> Log, Warning;
    public Func<string> Reload;                 // null: this loader cannot reload
    public Func<IEnumerable<string>> OtherMods; // ids of the other loaded mods

    public const string NoReload = "This loader can't reload mods. Restart the game instead.";
    public static PrismModHost Umm(string id, string version, string modPath);
    public static PrismModHost Melon(string id, string version, string gameRoot);
    public void ImportUserFiles();   // once: from the other build's folder, when Data has no Settings.xml
    public void RetireUmmCopy();     // ML only: UMMMods/<Id>/Info.json -> Info.json.disabled
    public void ResolvePayload();    // ML only: AssemblyResolve for PrismLib.UI and Facet.* from Payload
}
```

- `Umm`: `Data` = `Payload` = `modPath`; `ModsRoot` = `InstallRoot` = its parent; `AssetPrefix` = `id`.
- `Melon`: `Data` = `<gameRoot>/UserData/<id>` (created); `Payload` = `<gameRoot>/Mods/<id>Files`; `ModsRoot` = `<gameRoot>/Mods`; `InstallRoot` = `gameRoot`; `AssetPrefix` = `"ML-" + id`.
- `ImportUserFiles` sources: for ML, the folders in `UMMMods/` and `Mods/` whose `Info.json` or `Info.json.disabled` names this id (an old Topaz can sit in a `Bismuth` folder), and the one with the newest `Settings.xml` when both exist. For UMM, `UserData/<id>`. It never overwrites and never deletes.
- `ResolvePayload` must return an already loaded assembly of that name before loading from disk. Mono's `LoadFrom` gives the same answer by itself (checked on desktop Mono and Unity 6000.3's), so no test can fail without the check.

- [x] **Step 1: Write `check-modhost.sh`** with these cases, each on a fresh temporary game folder:
  - `import-from-ummmods`: `UMMMods/Topaz` with `Info.json`, `Settings.xml`, `keycounts.txt`, `Profiles/a.xml`, `Fonts/x.ttf`, `Topaz.dll`, `PrismLib.bundle`, `Resources/s.ttf`, `TopazLog.txt`. Afterwards `UserData/Topaz` holds exactly `Settings.xml`, `keycounts.txt`, `Profiles/a.xml` and `Fonts/x.ttf`, and the source is unchanged.
  - `import-once`: `UserData/Topaz/Settings.xml` exists. Nothing is copied.
  - `import-newest`: both `Mods/Topaz` and `UMMMods/Topaz` exist. The newer `Settings.xml` wins.
  - `import-foreign-id`: `UMMMods/Topaz/Info.json` has another id. Nothing is copied.
  - `import-back`: a UMM host without `Settings.xml` and with `UserData/Topaz/Settings.xml` gets the file.
  - `retire`: `UMMMods/Topaz/Info.json` is renamed. `Mods/Topaz/Info.json` is left alone. A second call does nothing.
  - `retire-readonly`: the rename fails. One warning, no exception.
  - `resolve-one-copy`: two loader DLLs with PrismLib.UI 1.1 and 1.2 in their folders, `SyncUi` run by each. One PrismLib.UI is loaded, version 1.2, and both files on disk are 1.2.
- [x] **Step 2: Run it.** Expected: it fails to compile, because `PrismModHost` does not exist.
- [x] **Step 3: Write `PrismModHost.cs`** to the interface above.
- [x] **Step 4: Run `tools/check-modhost.sh` and `tools/check-bootstrap.sh`.** Expected: every line `ok`, exit 0.
- [x] **Step 5: Commit** in PrismLib. No PrismLib release is needed: the mods copy the source file.

### Task 2: Sapphire on the host, UMM build only

**Done** 2026-12-24 (PrismLib `f5142a2`, `aac6973`; Sapphire `54ece8a`, `441c9ad`). Different from the text below:
- `LoadSettings<T>()` and `SaveSettings<T>(T)` are on `PrismModHost`, not on each mod's `Settings`: both mods need the same code, and `check-modhost.sh` can test it there. The save goes through a temporary file. `MainClass.SaveSettings()` keeps its name in Sapphire.
- No `tools/settings-check`. A throwaway program ran the real `Settings.xml` through the old and the new DLL: the saved files are the same, byte for byte (Topaz too).
- `Startup.cs` also calls `ImportUserFiles()`, which "Design" 4 asks for and this task forgot to list.

**Files:**
- Create: `Sapphire/Sapphire/Util/PrismModHost.cs` (copy of Task 1's file)
- Modify: `Sapphire/Sapphire/Startup.cs`, `MainClass.cs`, `Settings/Settings.cs`, `Util/ModReload.cs`, `UI/Menu/Pages.cs:388`, `Util/PrismBridge.cs:31-46`, `Util/FontLoader.cs:213-236`
- Modify: `Sapphire/deploy.sh`, `Sapphire/release.sh` (add the new file to the `check-vendored.sh` list)

**Interfaces:**
- Consumes: `PrismModHost` (Task 1).
- Produces, and Task 6 gives Topaz the same: `MainClass.Host`, `MainClass.Logger => Host`, `MainClass.ModPath => Host.Data`, `static void Setup(PrismModHost)`, `static void SetEnabled(bool)`, `static void PersistNow()`, `static void Unload()`, `static Settings Settings.Load(string dir, Action<string> warn)`, `void Settings.Save(string dir)`, `FontLoader.ScanFonts(string dataDir, string payloadDir)`.

- [x] **Step 1: Save the baseline.** Build the current UMM DLL. Keep it, the output of `tools/refcheck/check.sh` on it, and a copy of a real `Settings.xml`.
- [x] **Step 2: Move the UMM glue into `Startup.cs`:** `[EnableReloading]`, `OnToggle`, `OnGUI`, `OnSaveGUI`, `OnUnload`, and the `ModEntry` that `ModReload.Request` needs, passed as `Host.Reload`. After this, only `Startup.cs` and `ModReload.cs` name UMM types. `PrismBootstrap.SyncUi()` stays the first call.
- [x] **Step 3: Replace the settings base class.** `Load` and `Save` use `XmlSerializer` on `<dir>/Settings.xml`. When the file cannot be read, copy it to `Settings.xml.bad`, warn, and start from defaults. UMM starts from defaults too, but its next save overwrites the player's file.
- [x] **Step 4: Pass the folders instead of guessing them.** `PrismBridge.Init` gives `Ensure` `Host.ModsRoot` and `Host.Payload/PrismLib.bundle`. `ScanFonts` reads `Fonts/` from the data folder and `Resources/` from the payload folder.
- [x] **Step 5: Verify.**
  - `grep -rln UnityModManager Sapphire/Sapphire --include='*.cs'` lists only `Startup.cs` and `ModReload.cs`.
  - The UMM build has 0 errors, and `refcheck` prints the same lines as the baseline.
  - Loading and saving the real `Settings.xml` through the new code gives a file with the same elements and values. Do this in a small `tools/settings-check` program that references the built DLL.
  - The other `tools/*-check` programs still pass.
- [x] **Step 6: Commit.**

### Task 3: Sapphire ML build

**Done** 2026-12-24 (Sapphire `fc3e06c`, `64eb616`). `refcheck` stopped at the first patch attribute on a Celestine install, because it did not look there for Harmony; it now runs to the end. Old build, UMM build and ML build give the same 111 lines, most of them Facet types it has no copy of.

**Files:**
- Create: `Sapphire/Sapphire/LoaderMl.cs`
- Modify: `Sapphire/Sapphire/Sapphire.csproj`, `Sapphire/tools/refcheck/RefCheck.cs` (add `MelonLoader` to the `Skip` set)

- [x] **Step 1: Add `LoaderTarget` to the csproj.** This is the fragment that built. `MelonDll` defaults to the game's `MelonLoader/net35/MelonLoader.dll`, else `../../Celestine/vendor/melonloader/MelonLoader.dll`. Do not build against `celestine/MelonLoader.dll`: that is Celestine's own stand-in.

```xml
<PropertyGroup>
    <LoaderTarget Condition=" '$(LoaderTarget)' == '' ">UMM</LoaderTarget>
    <RootNamespace>Sapphire</RootNamespace>
    <AssemblyName>Sapphire</AssemblyName>
    <OutputPath>bin/$(Configuration)/</OutputPath>
</PropertyGroup>
<PropertyGroup Condition=" '$(LoaderTarget)' == 'ML' ">
    <IntermediateOutputPath>obj/ml/$(Configuration)/</IntermediateOutputPath>
    <OutputPath>bin/ml/$(Configuration)/</OutputPath>
</PropertyGroup>
<ItemGroup Condition=" '$(LoaderTarget)' == 'ML' ">
    <Compile Remove="Startup.cs;Util/ModReload.cs" />
    <PackageReference Include="HarmonyX" Version="2.10.2" PrivateAssets="all" ExcludeAssets="runtime" />
    <Reference Include="MelonLoader"><HintPath>$(MelonDll)</HintPath><Private>False</Private><Aliases>ML</Aliases></Reference>
</ItemGroup>
<ItemGroup Condition=" '$(LoaderTarget)' != 'ML' ">
    <Compile Remove="LoaderMl.cs" />
</ItemGroup>
```

  The existing `0Harmony` and `UnityModManager` references get the condition `'$(LoaderTarget)' != 'ML'`.

- [x] **Step 2: Write `LoaderMl.cs`.**
  - First lines `extern alias ML;` and `using ML::MelonLoader;`. The alias is what lets the rest of the code keep writing `Harmony`.
  - Attributes: `MelonInfo(typeof(Sapphire.LoaderMl), "Sapphire", "<version>", "PrismMods", "https://github.com/PrismMods/Sapphire")`, `MelonGame("7th Beat Games", "A Dance of Fire and Ice")`, `HarmonyDontPatchAll`.
  - `OnInitializeMelon`, in this order: create the host, `ResolvePayload()`, `PrismBootstrap.SyncUi()`, `ImportUserFiles()`, `RetireUmmCopy()`, then a separate `NoInlining` method with `MainClass.Setup(host)` and `MainClass.SetEnabled(true)`. No field or signature in this class may use a PrismLib.UI or Facet type.
  - `OnDeinitializeMelon`: `MainClass.Unload()`.
  - `OtherMods` is not needed here (Topaz only).
- [x] **Step 3: Build both targets, then UMM once more.** Expected: 0 errors each time. `monodis --assemblyref` on the ML DLL lists `MelonLoader` and not `UnityModManager`; on the UMM DLL it is the other way round.
- [x] **Step 4: Run `tools/refcheck/check.sh bin/ml/Release/Sapphire.dll`.** Expected: the same lines as the UMM build.
- [x] **Step 5: Commit.**

### Task 4: Sapphire updater and scripts

**Done** 2026-12-24 (Sapphire `b78d731`, `6c33c80`). Different from the text below:
- No `PickAsset`: `UpdateService.Newest(json)` picks the release and the zip, and `tools/updater-check` tests that.
- The list of shipped files is in `tools/payload.sh`, used by both scripts.
- `deploy.sh` has not been run. Its loader choice was tested on its own, and the files it copies are the ones `release.sh` packs.
- The README tells players to copy the two items out of the zip's `Mods` folder. On macOS, copying the folder itself would replace the player's `Mods` with every mod in it.

**Files:**
- Modify: `Sapphire/Sapphire/Util/UpdateService.cs:140-165, 225-250`, `Sapphire/deploy.sh`, `Sapphire/release.sh`, `Sapphire/README.md`

- [x] **Step 1: Make the updater build-aware.** Move the choice of file into `internal static string PickAsset(IEnumerable<string> names, string prefix)`: the first name that starts with `prefix` and ends with `.zip`, ignoring case. The caller passes `Host.AssetPrefix`. `DoInstall` unpacks into `Host.InstallRoot`.
- [x] **Step 2: Test it** in `Sapphire/tools/updater-check` (compile `UpdateService`'s pure part from source, as the other checks do):
  - `["ML-Sapphire-1.0.0.zip", "Sapphire-1.0.0.zip"]`, in both orders: prefix `Sapphire` gives the UMM zip and prefix `ML-Sapphire` gives the ML zip.
  - Only the UMM zip present, prefix `ML-Sapphire`: null, and no update is offered.
  - Unpacking a test ML zip into a temporary game folder leaves `UserData/Sapphire/Settings.xml` untouched.
- [x] **Step 3: `deploy.sh [UMM|ML]`.** Default: `ML` when `MelonLoader/net35/MelonLoader.dll` exists and `UMMMods/` holds no Sapphire, else `UMM`. The ML path copies `Mods/Sapphire.dll` and `Mods/SapphireFiles/`, and never touches `UserData/`.
- [x] **Step 4: `release.sh`.** Stamp the version into `LoaderMl.cs`'s `MelonInfo` along with `Info.json`. Build both targets. Write `ML-Sapphire-<version>.zip` with `Mods/Sapphire.dll` and `Mods/SapphireFiles/{PrismLib.UI.dll,Facet.0.2.dll,PrismLib.bundle,Resources/}` at its root. Stop unless the ML DLL references MelonLoader, the UMM DLL does not, and `MelonInfo` carries the version. List both zips in the printed `gh release create` line. `release.sh modlist` adds `--file "melonloader=$ML_URL"`.
- [x] **Step 5: Build a tester zip of each kind** (no version argument, so nothing is bumped) and compare `unzip -l` with the layout in "Files on disk".
- [x] **Step 6: README.** Install steps for MelonLoader, per OS. "Use one build, not both." Where settings live. How to go back to the UMM build.
- [x] **Step 7: Commit.**

### Review of tasks 1 to 7

A fresh reviewer read the changes of both mods on 2026-12-24. Fixed the same day (PrismLib `9a0e38b`, `9eac1c8`; Sapphire `900f3ff` to `610349d`; Topaz `16c72c2` to `8c25b65`):
- **Critical, ML builds:** PrismLib.UI was found too late, so the menu's types failed for the whole session. Shown on the real zips with `check-mlzip.sh`, then fixed by the layout in "Design" 3.
- The UMM copy was turned off one launch late when UMMBridge is installed. The entry now does it in `OnEarlyInitializeMelon`.
- `release.sh` refused 10-character versions, and `release.sh modlist` refused a release without an ML zip.
- The READMEs told players to copy into `Mods` before MelonLoader had made that folder.
- `SaveSettings` had no way out when a file can be written but not replaced, as a Topaz comment reports for Wine. It now writes in place, as UMM does.
- Topaz saves once more before it closes its editors, in case closing them fails while the game quits.

Left as it is:
- The first ML start copies Sapphire's `Backups/` on the main thread. With large backups that start is slow, once, and they take up the space twice.
- A file that cannot be copied then is not tried again. A warning names it, and the original stays. Holding back the settings until every file copies would be worse.
- On ML, Topaz knows other ML mods by name, but of the UMM mods under UMMBridge only Sapphire. Its game font option can change the text of the others.
- MelonLoader 0.7.0 looks for `UserLibs` one level below the manifest only, so the menu would still fail there. Celestine Client installs 0.7.3.

### Task 5: Sapphire in game

Launch through Celestine Client (skill `adofai-launch`), read logs with `adofai-rig`, and back up the settings first. `rig.sh`'s `sapphire` and `topaz` names point at the UMM folders, so give it the `UserData/<Mod>/…Log.txt` path for the ML build.

- [ ] **UMM build on Celestine (regression).** Loads, the Alt+E menu opens, a changed setting survives a restart, Reload works, the on/off switch works, the editor suite works. Edit mode still hides Topaz's overlay.
- [ ] **ML build on real MelonLoader, clean install.** The log shows `[patch] applied` with the same class count as the UMM build. The symbol font loads (no missing icons). PrismLib loads from `Mods/PrismLib/`. The menu, one charting tool, undo and the level backup work. Quit with a changed setting: it is in `UserData/Sapphire/Settings.xml`. MelonLoader's warning about a missing PrismLib dependency is expected and harmless; note its exact text for the README.
- [ ] **ML build over a UMM copy with UMMBridge.** Settings, custom shapes and backups came over. Only one Sapphire runs, already on the first launch. If the UMM copy still ran once, write that down and tell the user.
- [ ] **Mixed suite.** Sapphire ML with Topaz UMM and Quartz ML: one PrismLib.UI loaded, shared windows and key conflicts work, Edit mode hides Topaz's overlay.
- [ ] **ML build on Celestine (smoke test).** Loads and saves on quit.
- [ ] **Report** each line as pass or fail with its log line. Fix failures before Task 6, since Topaz copies this work.

### Task 6: Topaz on the host, UMM build only

**Done** 2026-12-24 (Topaz `54ab452`), before Task 5 and not after it as planned: Task 5 needs the game. A fault found there has to be fixed in both mods.

Same as Task 2, for Topaz's files in the table under "Design" 1. The Topaz-only parts:

- [x] **Step 1: Baseline**, then `PrismModHost.cs` into `Topaz/Topaz/Util/`, added to a new `check-vendored.sh` call in `deploy.sh` and `release.sh` that covers `PrismBootstrap.cs` too. Topaz has no such check today.
- [x] **Step 2: Lifecycle.** `Unload()` closes `LocationEditor` and `GameUiEditor` first, as `OnUnload` does now. `PersistNow()` saves key counts, then settings. `FromBismuth.Run` stays before the settings load.
- [x] **Step 3: `GameFontApplier.Scope.cs:103-123`** takes its ids from `Host.OtherMods`. UMM passes its mod list. "Sapphire" is now always included, not only when the list is empty. Add `MelonLoader` to the assembly names at L160.
- [x] **Step 4: Verify** as in Task 2 Step 5, plus `./test.sh` ending in `ALL PASS`. Add `../Topaz/Util/PrismModHost.cs` to `Topaz.Tests.csproj` only if a test there needs it.
- [x] **Step 5: Commit.**

### Task 7: Topaz ML build, updater and scripts

**Done** 2026-12-24 (Topaz `02a4d01`, `f61144c`, `e3f12ee`). `ReleaseAsset.Pick` and `ReleaseAsset.Target` are tested in `Topaz.Tests`. `release-linux.sh` builds only `Topaz.zip`, and says so, when there is no `MelonLoader.dll`; it was not run on Linux.

**Files:**
- Create: `Topaz/Topaz/LoaderMl.cs`
- Modify: `Topaz/Topaz/Topaz.csproj`, `Util/UpdateChecker.cs:100-130, 297-345, 371-440, 466-480`, `deploy.sh`, `release.sh`, `release-linux.sh`, `README.md`, `README_kr.md`, `docs/updater.md`

- [x] **Step 1: csproj and `LoaderMl.cs`** as in Task 3, with Topaz's names. `OtherMods` returns the names in `MelonBase.RegisteredMelons`, from a separate `NoInlining` method inside a try/catch: Celestine's stand-in MelonLoader does not have that member.
- [x] **Step 2: Updater.** `PickAsset` as in Task 4, in its own file `Util/ReleaseAsset.cs` so `Topaz.Tests` can compile it, with the same cases using `Topaz.zip` and `ML-Topaz.zip`. On ML, `Begin` skips `DetectInstalls` and the duplicate-install window, and `Install` unpacks into `Host.InstallRoot` without stripping a top folder, taking only entries under `Mods/`.
- [x] **Step 3: Scripts.** As in Task 4, producing `ML-Topaz.zip`. `Repository.json` is unchanged: it is UMM's feed, and its first entry must stay on 1.4.0's `Bismuth.zip` (`docs/updater.md`). `release-linux.sh` passes `MelonDll` through, or says plainly that it builds only the UMM zip when MelonLoader's DLL is absent.
- [x] **Step 4: Verify.** UMM, ML, UMM builds with 0 errors. `./test.sh` ends in `ALL PASS`. `unzip -l` of both zips matches the layouts.
- [x] **Step 5: READMEs and `docs/updater.md`:** the install steps, and why the ML zip's name must not start with `Topaz`.
- [x] **Step 6: Commit.**

### Task 8: Topaz in game

- [ ] Task 5's passes, with Topaz's features: overlay, key viewer (its embedded script engine loads), judgement and combo text, game fonts, Alt+T menu, master switch off and on, profiles, font packs, the DM Note preset images.
- [ ] Key counts go up during a level and are in `UserData/Topaz/keycounts.txt` after quitting without opening the menu.
- [ ] Topaz's own DEBUG self-test passes on MelonLoader, with its marker file in `UserData/Topaz/`. Check `tools/rig-topaz.sh` first: its default folder is `UMMMods/Topaz`, so set `TOPAZ_DIR`.
- [ ] Game text replaced by Topaz's font does not change Sapphire's or Quartz's own windows.
- [ ] Both mods as ML builds together: one PrismLib.UI. Delete one mod's DLL and folder: the other still works.

### Task 9: Celestine Client carries settings across (needed before `assetMelon`)

**Done** 2026-12-24 (CelestineClient `1c0a4e5`, `fad7aaa`; not released).

Step 3 was simulated on throwaway folders through the Client's core code, not clicked through in the Client and not with a real loader:
- Switching a game between MelonLoader, Celestine and UMM leaves `Mods/Topaz.dll`, `Mods/TopazFiles/` and `UserData/Topaz/` where they are, with and without a UMM copy beside them.
- MelonLoader to Celestine leaves a UMM copy in `UMMMods/`. MelonLoader to UMM warns that the DLL will not load, and moves a UMM copy from `UMMMods/` to `Mods/`.
- After a switch, equal version numbers mean no update is offered: the player has to install the mod again to get the other build.

Known limits: the Client warns that MelonLoader won't load `Mods/PrismLib/`, which more players will see once ML builds ship; and an ML build the player copied in by hand leaves its `XFiles/` behind when the Client removes `X.dll`.

**Files** (in `CelestineClient/.claude/worktrees/main`):
- Modify: `core/lib/src/mod_ops.dart` (`upgrade`, `_restoreUserFiles`)
- Test: `core/test/mod_ops_test.dart`

- [x] **Step 1: Write the failing tests:**
  - Upgrade from `UMMMods/Topaz` (with `Settings.xml`, `keycounts.txt`, `Resources/a.ttf`, `Topaz.dll`, `Info.json`, `PrismLib.bundle`) to a zip with `Mods/Topaz.dll` and `Mods/TopazFiles/`. Afterwards `UserData/Topaz/` holds `Settings.xml` and `keycounts.txt` and nothing else.
  - The same with an existing `UserData/Topaz/Settings.xml`: the existing file stays.
  - ML build to a newer ML build: files in `Mods/TopazFiles/` are the new ones.
  - Undo of the first case brings `UMMMods/Topaz` back complete.
- [x] **Step 2: Implement.** When an old mod folder with an `Info.json` has no counterpart in the new version, and the new version is one of our own ML builds, copy its files to `UserData/<id>/` by the rule in "Design" 4, never overwriting.
- [x] **Step 3: Check by hand, in an instance:** switching a game with Topaz between UMM, MelonLoader and Celestine in the Client. This behaviour was not analysed for this plan. Write down what happens to the ML DLL, its folder and `UserData/Topaz/`.
- [x] **Step 4: Run the core tests and commit.** Releasing the Client is the user's call.

### Task 10: Release and catalog (the user starts each step)

- [ ] Sapphire: a release with both zips. On a copy of the previous released version, check that its built-in updater still installs the UMM zip.
- [ ] Topaz: the same.
- [ ] After the Client update from Task 9 is out: add `assetMelon` to both entries in `mods.json`. Then, on a MelonLoader test instance with the old UMM version, update through the Client and check that the settings are there.
- [ ] Announce it: who needs the ML build (MelonLoader players), and who does not (everyone on Celestine or UMM).
- [ ] Record what was learned: loader facts in `PrismLib/docs/game-knowledge.md`, the per-mod layout in skill `prismlib-loaders`, build and deploy commands in `run-sapphire` and `run-topaz`.

## Risks

| Risk | Handling |
|---|---|
| Players' settings seem lost when the Client moves them to the ML build | Task 9 before `assetMelon`; nothing is deleted, and the Client's undo still has the old folder |
| An older updater installs the wrong zip | The `ML-` prefix; tested in Tasks 4 and 7, and on a real old version in Task 10 |
| Both builds run together | The ML build retires the UMM copy. If the rename fails, both run and the log says so |
| No MelonLoader on this Mac to test with | Decision 8. Do not release an ML build that has not run in the game |
| The refactor breaks the UMM build most players use | Tasks 2 and 6 change only the UMM build and are checked against a baseline before any ML code goes in |
| Other people's open edits in the same files | Start only when they are committed |

## Follow-ups, not part of this plan

- **CamDisplay's ML zip** has the `UserLibs/` and `UserData/` problems described in "Files on disk". It is not offered to MelonLoader players through `mods.json` today, so nobody is affected yet. Move it to the per-mod folder before that changes.
- **`PrismBootstrap.SyncUi()` finds its folder from where the code was loaded.** On desktop Mono, an assembly loaded from bytes, as Celestine and UMMBridge load UMM mods, reports a path outside the game, so the copies would not be levelled there. A `SyncUi(string modsRoot = null)` would fix that for all four mods. Not checked in the game.
- **Celestine** could keep one of two mods with the same id instead of skipping both.
