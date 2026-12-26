# ADOFAI facts for Prism mod development

Verified facts about the game, Unity as this game uses it, the two loaders and macOS. Every
line says where it was verified. Unless noted: ADOFAI 3.4.0 (r150), Unity 6000.3.25f1, macOS on
Apple silicon, MelonLoader 0.7.3 with UMMBridge hosting Topaz and Sapphire. "Unverified" means
seen in the code or IL but never observed in a running game.

Library mechanics (claims, InputGate, fonts, UI Toolkit landmines) stay in `../CLAUDE.md`. This
file is about the game around it.

## Scenes

Build scenes (from `globalgamemanagers`): `scnSplash`, `scnLevelSelect`, `scnCLS`, `scnGame`,
`scnEditor`, `scnLoading`, `scnCalibration`, `scnMinesweeper`, and one scene per official world:
`1-X` … `12-X`, `AB-X`, `B-X`, `ML-X`, `MN-X`, `RJ-X`, `XC-X`, `XF-X`, `XH-X`, `XN-X`, `XO-X`,
`XR-X`, `XT-X`. Topaz's key viewer also names `scnLevelSelectTaro`, `scnTaroMenu`, `scnVegaMenu`,
`scnMobileMenu` (DLC and platform menus; unverified here).

- **Boot:** `scnSplash` then `scnLevelSelect` about two seconds later.
- **Custom levels opened from the level select are played INSIDE `scnEditor`, in play mode.** A
  rule like "scnEditor means the editor" hides things during every custom level. Verified
  2026-11-06 (CamDisplay context log: `scene=scnEditor … editorPlaying=True` while the user
  played). Official levels play in their world scene (`N-X`).
- **`scrController.instance.EnterLevel("1-1", false)` from the level select loads `scnGame`, not
  `1-X`.** `gameworld` is true and `paused` false 0.8 s later, with the level waiting for its
  first key. `scnGame.Play` has already run by then, so anything that counts attempts on it
  (Quartz's PlayCount) counts one with no key pressed, and the game writes `currentLevel` into
  `User/data.sav` (and `data.sav.old`). A self-test that enters a level must snapshot and restore
  both. Verified 2026-11-08 (Quartz in-level self-test log; PlayCount 3 → 4 before the restore).
- **An official level's music is not scheduled until its first key press.** `scrConductor.StartMusic`
  runs from `scnGame.Play` in the editor (custom levels included), but outside it only once the
  waiting level gets a key (`WaitForStartCo`, then `Start_Rewind`). Hit sounds and the count-in are
  timed from `scrConductor.addoffset` there, so change the song offset before that call. Verified
  2026-12-24 (Topaz `offset-pause` self-test on 1-1).
- **Restarting a level does not change scene.** `scrController.Awake_Rewind` fires on every
  start and retry; `SceneManager.activeSceneChanged` does not. Verified 2026-11-06 (Topaz hook log
  plus CamDisplay's scene-change log over four retries).

## Game state flags

Read by name (`Type.GetType("scrController, Assembly-CSharp")`, fields or properties) to stay
binary-compatible across 2.9 and 3.x. CamDisplay's `Cam/SceneWatch.cs` does this.

| | `scnSplash` | `scnLevelSelect` | `scnEditor`, editing | `scnEditor`, playing |
|---|---|---|---|---|
| `scrController.instance` | null | set | set | set |
| `scrController.gameworld` | false | false | **true** | true |
| `scrController.paused` | false | false | true | false |
| `scnEditor.instance.playMode` | n/a | n/a | false | **true** |

Verified 2026-11-06 (CamDisplay log, real play). Consequences:

- `gameworld` cannot tell editing from playing in the editor scene; `scnEditor.playMode` can
  (Topaz's key viewer relies on it too).
- A working "is a level being played" test: `gameworld && !paused`, and in `scnEditor` also
  `playMode`. Paused in a level reads as `paused == true`.
- `ADOBase` has bool properties `isLevelEditor`, `isCLSLevel`, `isEditingLevel`, `isCLS`,
  `isLevelSelect`, `isOfficialLevel`, `isDLCLevel`, `isBossLevel` and more (3.4.0 IL). Present,
  semantics unverified.
- `paused` is also the global audio pause: `scrController.audioPaused`'s setter is
  `AudioListener.pause`, and `TogglePauseGame` sets it to `paused`. Back in the editor after a
  playtest, `scnGame.ResetScene` pauses the game (`isLevelEditor && !paused` → `TogglePauseGame`),
  so editing holds `AudioListener.pause` on; a scene load clears it (`scrLoader.UnpauseAudioListener`).
  A mod's own `AudioSource` in the editor (a song preview, a metronome) needs
  `ignoreListenerPause = true`, as the game's own previews do (`PracticeTimeline.PlaySong`,
  `HitSoundPreviewPlayer`, `scnEditor.Start`). Without it, Sapphire's audio window played only
  until the first playtest (3.4.0 IL, 2026-12-18; not measured in game).
- Official levels: `scrController.levelName` is the internal name; for custom levels it is
  `"scnGame"` and `scnGame.instance.levelPath` holds the file (Topaz `Util/LevelKey.cs`).
- **How fast a run is played:** `GCS.currentSpeedTrial` (1 = 100 %), and in the editor scene also times
  `scnEditor.instance.playbackSpeed`. The chart's own pitch is in neither. To enter a level at another speed,
  call `EnterLevel(name, true)`, then set `GCS.nextSpeedRun` (`EnterLevel` sets it too, so not before);
  `scrController.Start` copies it into `currentSpeedTrial`. Verified in game 2026-12-24 (Stats self-test: 90 % and 110 %).
- **Autoplay (`RDC.auto`) is switched off by loading a level** (`scrController.Awake` and `Start` both set it):
  set it after the level is up.
- **`gameworld` turns false in a free-roam part** of a level (`scrPlanet.MoveToNextFloor`) and true again after it
  (`scrController.UpdateFreeroam`), so it going false does not mean that the level was left (3.4.0 IL, 2026-12-24).
- **With asynchronous input one key read per frame misses presses.** `scrController.UpdateInput` goes through the frame's
  key events by their time, and clears `AsyncInputManager.keyDownMask` before each new moment. To see every press, read
  `RDInput.GetMainPressKeys` in a prefix on `scrController.ProcessKeyInputs(long)` and keep the `AsyncKeyCode` ones;
  other devices are read once a frame. The async keyboard is active only in state `PlayerControl`. To inject a
  real-looking event, enqueue a `SkyHook.SkyHookEvent` in `AsyncInputManager.keyQueue`. Verified in game 2026-12-24.
- **The hit that ends a run can come after the state change it causes:** `scrPlanet.SwitchChosen` calls `OnDamage` before
  `AddHit`, so with `GCS.hitMarginLimit` set the controller is already in `Fail` when the judgement is added.
- **A no-fail run with misses is no result to the game:** `scrMistakesManager.Save` and `SaveCustom` return early when
  `controller.noFail` and `marginTracker.GetDeaths() > 0`; `OnPlayerDied` is not called for those misses.
- **The game's own judgement counts** for player 1 are `scrMistakesManager.marginTrackers[0].hitMarginsCount`.
  `IsAllPurePerfect()` on the same tracker is the game's pure perfect: no start from a checkpoint, no `FailedFloor`,
  and only `HitMarginHelper.PerfectHitMargins` = PerfectMinus, XPerfect, PerfectPlus, Auto, Midspin **and Multipress**
  (OverPress is not in it). It says nothing about the end being reached.
  `percentXAcc` = sum of `PlayerHitMarginWeights` (three perfects 1, Early/LatePerfect 0.75, VeryEarly/VeryLate 0.4,
  TooEarly/TooLate/FailedFloor 0.2, FailMiss/FailOverload 0) over the number of those hits, outside the editor scene
  times 0.9875 per checkpoint used. Multipress, OverPress, Auto and Midspin are not in it.
- **Hits the game makes by itself:** `scrPlayer.OttoHoldHit` sets `RDC.auto` true around each one, also on a chart's
  AutoPlayTiles (`scrFloor.auto`), so a postfix on `AddHit` can tell them by `RDC.auto`. The margin does not: the hit
  that leaves an autoplay hold for a normal tile is an XPerfect, not `Auto` (3.4.0 IL).
- **A level's styled name:** the game shows `LevelData.fullCaptionTagged` (artist + " - " + `song`) as rich text, so a tag
  opened in `artist` is often closed in `song` (`REX</color>`): read the two together. More than half of the custom levels at
  hand use `<color>`/`<size>`. Levels that show their title themselves hide this one with `<color=#00000000>` (HALL, TUF 5376).
- **A picture of the screen without a hitch:** at `WaitForEndOfFrame`, `ScreenCapture.CaptureScreenshotIntoRenderTexture`, then
  `AsyncGPUReadback`. It comes upside down where `SystemInfo.graphicsUVStartsAtTop` (checked on Metal in the editor, 2026-12-25; not yet
  in the game or on Windows). `CaptureScreenshotAsTexture` waits for the graphics card: not during play. Used by Stats' `UI/Frame.cs`.
  To leave a uGUI element out of it, set its `canvasRenderer.cull` in `Canvas.willRenderCanvases` for that frame: `enabled` is set again
  by owners that sync in `LateUpdate` (Quartz's live key viewer image). Checked in the editor, 2026-12-26.
- **What replaces the open level:** `scnEditor.UndoOrRedo` assigns another `LevelData` to `scnGame.levelData`;
  `scnGame.LoadLevel` and `scnEditor.NewLevel` refill the same object (3.4.0 IL).
  Names come from `RDString.GetWithCheck("HitMargin." + name, out exists)`, colours from
  `RDConstants.data.hitMarginColoursUI.SelectByHitMargin(margin)`, both in the game's language and theme.
  UI colours (3.4.0): TooEarly/TooLate FF0000, VeryEarly/VeryLate FF6F4D, Early/LatePerfect FCFF4D, PerfectMinus/Plus 5FFF4E,
  XPerfect FFFFFF, Multipress 00FFED, fails DA59FF. Over the planets XPerfect also gets a second text behind it with a
  gradient outline (`scrHitTextMesh.xPerfectBorder`), which the colour table knows nothing of.
- **Which perfects the player is told apart:** `Persistence.hitMarginPerfectText` ("XPerfect Judgment Text", 3.4.0): Default = all three as
  one Perfect; ShowXPerfect(WithParticle) = Perfect (- and + together) and XPerfect; ShowSignedPerfects = -Perfect, Perfect, Perfect+;
  the two ...AndSignedPerfects = all three. The result screen (`DetailedResults.GenerateResults`) groups its counts the same way, so a
  count of "Perfect" a player reports may be both. Names there are `status.results.*`: XPerfect is 절대정확, while `HitMargin.XPerfect` is
  정확, the same word as `HitMargin.Perfect`. The hits themselves always come as PerfectMinus, XPerfect or PerfectPlus.
- `GCS.steamBranchName` (null on the public branch) is set once at startup from Steam's beta name, in
  `ADOStartup`'s local function `InitializeSteamIntegration` (2.9.8: Steamworks.NET
  `SteamApps.GetCurrentBetaName`; 3.4.0: Facepunch `SteamApps.CurrentBetaName`; 1.8.0.1 has no such field).
  It is the Steam account's branch, not the files': older files swapped in under a beta branch still show
  `scrEnableIfBeta`'s "<Branch> Build" text, and 2.9.8's `scnSplash.ShowAlphaWarningCoroutine` (which asks
  Steamworks itself) holds an alpha-branch warning for `alphaWarningDuration` plus two 0.5 s fades before
  `GoToMenu`: 6.4 s of the 8.56 s to level select. While one of Celestine Client's downloaded builds is in
  place, its launch file inserts `libcelestine_branch.dylib` (Celestine `native/`), which answers that Steam call from
  `CELESTINE_STEAM_BRANCH` (empty = no beta) under any loader: 2.9.8 then reaches level select in 2.78 s (2026-12-15).

## Unity behaviour in this game

- **The UI font PrismLib.UI picks on macOS has no Hangul.** On Unity 6, PrismLib.UI's OS-family font
  (Helvetica Neue, with Menlo as its fallback) has no glyphs for 크 or 기, so Korean text in Prism
  windows has no glyph to draw. Facet fixes it by appending the OS CJK face
  (`/System/Library/Fonts/AppleSDGothicNeo.ttc`) to the regular and bold fallback tables. Its
  autotest checks glyph presence, not label width. Verified 2026-11-06 (Facet Task 8, FontAsset
  HasCharacters in game). PrismLib.UI gets the fix when it moves onto Facet.
- **A TextMeshPro text of a mod needs a font with Hangul given to it:** `RDString.GetFontDataForLanguage(SystemLanguage.Korean).fontTMP`
  (`RDConstants.koreanFontTMPro`, 3.4.0 IL). `ModUpdate` does; a `Toast` of one's own takes it as `Theme.Font`.
- **Which Unity each game version runs** (read from each build's `globalgamemanagers`, 2026-12-22):
  2.0-2.1 = 2021.2, 2.2-2.5 = 2021.3, **2.6.0-2.9.8 = 2022.3** (2.6.0 2022.3.3f1, 2.9.8 2022.3.62f2),
  3.x = 6000.x (3.3.1 6000.3.10f1). An earlier note here said 2.9.x doesn't run Unity 2022; that was wrong.
  Facet and PrismLib.UI name nothing that 2022.3 lacks (metadata check, 2.6.0 up); 2021 lacks
  `Painter2D` and the public `FontAsset.CreateFontAsset(path)`, so their windows can't draw before 2.6.0.
- **What 2.x lacks or does differently** (metadata and IL of 2.6.0-3.4.0, 2026-12-22):
  - `LevelEvent.Encode(bool)` returns a JSON fragment string on 2.x, a Dictionary on 3.x.
  - `ffxPlusBase.StartEffect()` takes no argument on 2.x, `StartEffect(scrPlanet)` on 3.x; its
    `Decode`/`floors`/`floorID` and `TextureManager` came after 2.9.0.
  - `scrController.tileSize` and `PropertyInfo.affectsPath` came in 2.9.8 (before: the constant 1.5, and
    `affectsFloors`); `scrCamera.instance` is a field on 2.x, a property from 3.1.
  - `skipUpdate`, `furthestPlanet`: 3.1. Particles, `CheckIfShown`, `useRTCam`, `scrDecoration.parentFloor`: 2.8.
  - `scrCamera` `frompos`/`pos`/`topos` are Vector3 on 2.x, Vector2 on 3.x. File dialogs: `SFB.StandaloneFileBrowser`
    (firstpass) on 2.x, `UnityFileDialog` on 3.x. The three `Persistence` autoplay prefs: 3.3.
  - Mono compiles a method whole: one member the build lacks fails every call of it, so put each in its own
    `[MethodImpl(NoInlining)]` method behind a check.
- **A tile range in an event** (`startTile`/`endTile`, `Tuple<int, TileRelativeTo>`; `scnGame.IDFromTile`, IL 3.4.0):
  ThisTile = `e.floor + v`, Start = `v`, End = `floors.Count - 1 + v`, clamped. Inserting tiles must move Start and
  End values; the game's `OffsetFloorIDsInEvents` moves only `e.floor`.
- **Unity stops a `WebCamTexture` on every scene change** (`AVCaptureSession stopRunning` called
  from `UnityPlayer` on the main thread). Marking it `HideFlags.DontUnloadUnusedAsset` does not
  prevent it. `Play()` is synchronous on the main thread: about 0.9–1.2 s for the first start,
  about 130 ms for a restart after a scene change, about 1.2 s when entering the editor.
  Verified 2026-11-06 (CamDisplay).
- **The game loop pauses while the window is unfocused**, and stays paused while the Mac is locked
  even with `Application.runInBackground = true` (no frames, coroutines stall). Unattended tests
  need an unlocked session. Verified 2026-11-06.
- `Application.dataPath` on macOS is `…/ADanceOfFireAndIce.app/Contents` (not `…/Resources/Data`).
  Walk up to the `.app` instead of counting levels. Verified 2026-11-06.
- **`GC.GetAllocatedBytesForCurrentThread()` reads 0 in this game**, even across code that
  certainly allocates, so it cannot measure an allocation budget. Instead, measure heap growth with
  `GC.GetTotalMemory(false)` over many synchronous iterations (about 2000), with
  `GarbageCollector.GCMode = Disabled` around the loop (restored in `finally`). Calibrate against a
  known allocation, such as 2000 × 128-byte arrays (about 0.3 MB): heap size moves in whole blocks,
  so a single iteration reads nothing. Verified 2026-11-13 (Facet 0.2 autotest, macOS, MelonLoader).
- **Sorting layers, back to front:** Bg, Floor, FloorCover, FloorTop, Ring, Planet, Default,
  Petals, FgFlash, ForegroundUI (read from `globalgamemanagers`). Floors sit on Floor at order
  (100 + count − i)·5; hold bars on FloorCover at their floor's order + 200; a lit floor moves to
  FloorTop (`scrFloor.LightUp`, flash style 7); planets on Planet. A decoration's depth d gives
  order −d on Bg (d ≥ 0, under the track) or Default (d < 0, over the planets too);
  `syncFloorDepth` takes its parent floor's layer and order instead (`scrObjectDecoration.SetDepth`).
  Verified 2026-12-01 in IL (Sapphire hit stand-ins).
- A runtime UI Toolkit panel accepts synthetic input: `PointerDownEvent.GetPooled(new Event {…})`
  with panel coordinates, sent through `root.panel.visualTree.SendEvent`. Buttons answer
  `NavigationSubmitEvent`. The real mouse still sends its own move events in between, so a still
  click must send down and up in the same frame. Verified 2026-11-06 (LayoutProbe autotest).
- **TMP's `m_InternalUpdateQueue` is not a dirty list.** Every enabled `TextMeshProUGUI` and
  `TextMeshPro` registers there in `OnEnable`, and `TMP_UpdateManager.DoRebuilds` calls
  `InternalUpdate` on each one every frame (a `lossyScale` compare, about 0.1 µs a label: 33 labels
  cost 5 µs). What is really regenerated sits in `m_LayoutRebuildQueue` and `m_GraphicRebuildQueue`,
  which `DoRebuilds` clears, so read them from a Harmony prefix on `DoRebuilds`; a stack trace from
  a prefix on `SetVerticesDirty` names who dirtied a label. Verified 2026-12-23 (Topaz probe).
- **Level select's news sign regenerates its text every frame.** When the fetched news has a link,
  `NewsSign.ShowNews` starts an endless `text.DOColor(clickableColor, 2f)` yoyo loop; each
  `TMP_Text.set_color` calls `SetVerticesDirty`, so the 3D label `Phase 0/News Container/Canvas/Text
  (TMP)` is rebuilt in every `Canvas.willRenderCanvases`: 0.75-0.8 ms a frame at 120 fps (101
  characters), against 0.004 ms with that label hidden. It is the game's own cost, paid by whatever
  renders first in the frame, and is absent until the news has arrived (and, unverified, when the
  fetch fails or the news has no link). Measure canvas or TMP cost in `scnLevelSelect` with that in
  mind. Verified 2026-12-23 (Topaz probe, five launches).

- **The autoplay label (`scrShowIfDebug` on `txtDebug`) is one legacy `Text` showing three texts.**
  It hangs from the canvas's top-left corner, left-pivoted at (73.5, -60), sized by a `ContentSizeFitter`, and
  hidden with `txt.enabled = false; txt.text = ""`, not by deactivating the object.
  `scrShowIfDebug.Update` writes `status.autoplay` while `RDC.auto` is on (plus " (old)", or
  " + " and `status.paused` in the editor), `status.autoTile` in orange while autoplay is off and
  `currFloor.nextfloor.showStatusText` is true (the floor's `auto` and `_showStatusText`), and
  "Debug Mode". In Korean the autoplay text is 146.9 units wide and the auto-tile one 215.6, so
  anything that centres the label from its measured width must pick which text it measures.
  Setting those two fields on the next floor makes the indicator show in any level, for a test.
  Verified 2026-12-23 (Topaz probe in `scnLevelSelect` and `scnGame` 1-1).
- **The HUD canvas is 1000 units tall at every window size; its width follows the window's shape** (`CanvasScaler`
  2400x1000, match height, in every level file): 1600 at 16:10, 1778 at 16:9. An offset from the left edge that centres
  something in one shape is off in another (128 px at 2560x1440 for Topaz's autoplay label, seen in game 2026-12-24).
## Level events (custom charts)

Read from the 3.4.0 IL on 2026-12-23 while converting a chart; none of it run under a debugger.

- **A new MoveCamera first jumps the running one to its end.** `ffxCameraPlus.StartEffect` calls
  `Kill(complete: true)` on the static X/Y tween when the event sets a position or a `relativeTo`
  (rotation and zoom tweens the same, each only when its field is set). Overlapping camera moves
  therefore snap; a chain of glides must have each one finish before the next starts. `MoveTrack`
  (`ffxMoveFloorPlus`) kills a floor's running tweens the same way.
- **Events fire by song time, checked once a frame.** `scrVfxPlus.Update` starts each effect when
  `songposition_minusi >= startTime` (`startTime` = floor `entryTime` + angle offset in beats of
  that floor), only after `hasSongStarted`; nothing makes up for a late frame. Song position 0 is
  the first tile's entry, where the countdown starts (`GetCountdownTime(i)` is position `i` beats;
  whether `i` starts at 0 was not checked): `scrLevelMaker.CalculateFloorEntryTimes`
  puts the second tile's entry `countdownTicks - 1` beats plus the first tile's own angle later, and
  the planet circles the first tile all that time. **Nothing can be timed before position 0:**
  `scnGame.PrepVfx` calls `ScrubToTime(0)` while the level loads, which starts every effect whose
  `startTime <= 0` and, if it also ends by 0, finishes it on the spot (`Kill(complete)`). A
  first-tile event with a negative angle offset is therefore already over when the level appears
  (user saw exactly that on 2026-12-23: a countdown spin built from them never turned); to animate
  through the countdown, start on the first tile at a small positive angle offset. Only a floor's
  `veryEarlyEffects` go through
  `StartEffectWithOffset` (a `DelayedCall` from the hit).
- **AnimateTrack hides a tile after the NEXT tile is entered.** `ffxFloorDisappearPlus.SetStartTime`:
  next floor's `entryTime` + `beatsBehind`; appearing (`ffxFloorAppearPlus`) is the tile's own
  `entryTime` - `beatsAhead` (doubled for Drop/Rise, never before position 0). Beats are of that
  tile's own BPM, not the event's. The last tile is never hidden. The animation lasts half a beat of
  that BPM, 0.5 s at most (Drop/Rise: all of `beatsAhead`), so on very fast tiles it is instant.
- **Free camera is really free.** After a `Tile`/`Global`/`LastPosition` MoveCamera
  (`SetToFreeMode`) nothing follows the planet: `UpdateFollowCam` and the `topos` write in
  `scrController.PlayerControl_Update` are both gated on `followMode`.
- **Twirl icon colour is turn size, not direction.** `scrFloor.UpdateIconSprite`: red when the
  planet turns less than 180 degrees on that tile (after the twirl), blue otherwise (a 0-degree
  turn counts as 360); a midspin twirl is red. The icon is mirrored while `isCCW`.
- **MoveTrack turns and scales each tile about its own centre**, to `startRot + rotationOffset`
  (positive = counter-clockwise); offsets, rotation and scale are absolute against the tile's
  original state, not added to the last event.

## Loaders

- **Load order under MelonLoader:** `UserLibs/*.dll` (PrismLib.UI included), then `Plugins/`
  (UMMBridge), then `Mods/`; ML mods initialise before the UMM mods UMMBridge hosts. So an ML mod
  is first to call `InputGate.EnsureInstalled` (log: `installed by CamDisplay`). Verified
  2026-11-06.
- MelonLoader warns `'<Mod>' is missing the following dependencies: 'PrismLib'` for a mod that
  references `PrismLib.dll`: the check runs before PrismBootstrap installs the shared copy. Harmless,
  but players will see it. Verified 2026-11-06.
- MelonLoader's assembly has a `Harmony` namespace, so `Harmony` alone does not compile in an ML
  build; write `HarmonyLib.Harmony`. Harmony versions differ between the loaders: use only APIs
  both have (`CreateProcessor`, `AddPrefix/Postfix/Transpiler/Finalizer`, `Patch`, `GetPatchInfo`).
  `UnpatchAll(string)` is an obsolete error in the ML copy.
- **UMM's on/off switch calls `OnToggle`; a mod that does not set it keeps running** (camera,
  overlays, registrations) while "off". `OnUpdate` stops while the mod is inactive. Verified
  2026-11-06 by toggling `ModEntry.Active` in CamDisplay's self-test.
- **UMMBridge loads PrismLib.dll from bytes, so `Assembly.Location` is empty for it**; never
  derive a path from it. (Its `Assembly.LoadFrom` interceptor logs `[UMMBridge] Patched assembly:
  PrismLib.dll`.) Verified 2026-11-07 by Quartz's bridge self-test under MelonLoader + UMMBridge.
- **UMM's window is blank on Unity 6 when its `UIFont` is a face name, on Windows too.**
  `Params.xml` (beside `UnityModManager.dll`) can hold a name from `Font.GetOSInstalledFontNames`
  such as `Arial Italic`; TextCore cannot load the dynamic OS font and falls back to
  `FontAsset.CreateFontAsset(font.name, "Regular")`, and "Arial Italic" is no family. Log:
  `Unable to find a font file with the specified Family Name [Arial Italic] and Style [Regular]`
  every frame. `FontFix` only stops the spam here, since it retries other styles of the same family.
  UMM 0.33.5+ fixes it (upstream #182: validates the font, falls back to a preferred one or the
  built-in); on 0.33.3 set `<UIFont>Arial</UIFont>`. Read from IL and UMM source 2026-12-09, not
  run on Windows.
- UMM 0.33.4+ bundles Harmony 2.4.3 (0.33.3 and older: 2.3.6), which removed `MethodPatcher`.
- MelonLoader attribute for this game: `[assembly: MelonGame("7th Beat Games", "A Dance of Fire and Ice")]`.
- `xbuild` silently drops an `EmbeddedResource` whose file has no extension; copy it to a `.bin`
  in a pre-build step and give it a `LogicalName`. Verified 2026-11-06.

## Keybinds

Prism chords are plain **Alt+key** (2026-11-06): **Alt+D** debug window, **Alt+P** Prism
settings, **Alt+T** Topaz's menu, **Alt+C** CamDisplay's settings. The game and its editor own the
Ctrl chords (Ctrl+S saves the level, Ctrl+Z undoes, Ctrl+C/V copy and paste), and never use Alt.
On macOS read the letter through `MacKeys` (Unity drops letters under Option; see `../CLAUDE.md`).
Topaz's key limiter lets Alt chords through while its menu is open.

## Window size and the Resolution setting

IL of 3.4.0, and measured in game on a MacBook Pro 14" (2x, notch) with a probe mod, 2026-12-24.

- **The list is `Screen.resolutions` grouped by size** (`SettingsMenu.get_resolutions`), so it holds the
  display's full-screen modes only. A MacBook has no 16:9 one: ten sizes, all 1.54 to 1.60 wide. The
  window itself takes any size (`Screen.SetResolution`), exact to the pixel, except that an odd height is
  rounded up. Sizes are pixels, not points; a windowed title bar is 56 px on top.
- **Picking:** left/right only previews. The choice sits in `PauseSettingButton.CachedValue` until Enter
  calls `SetResolution`. The game finds it again by comparing whole `Resolution` values, refresh rate
  included, and keeps a `resolutionIndex` into the list (-100 = nothing picked, read the real window), so
  a patch that changes the list must reset both or the game reads outside it. A list of one size is fine.
- A window whose size is not in the list shows as the nearest one that is (`NearestResolution`).
- `Screen.mainWindowDisplayInfo` is in pixels: display 3024x1890 (without the notch strip), `workArea`
  3024x1888 with the Dock hidden. A window larger than that is not shrunk; it hangs off three sides.
- Full screen is always borderless. At a 16:9 size it shows black bars above and below, unstretched, and
  the mouse lines up.
- The game saves no size. Unity does, in `com.7thbeat.adofai` (`Screenmanager Resolution Width/Height`,
  `Fullscreen mode` 3 = windowed, `Window Position X/Y`), and restores it at launch. `defaults write` with
  the game closed and `-screen-width/-screen-height` both work. No scene change re-applies a size.
- **A HUD placed in pixels must be placed again when `Screen.width/height` changes**, and must not be saved
  from its position before that: Quartz's overlays did, and a resize followed by a quit moved every one of
  them by the ratio of the two sizes.
- The window cannot be dragged to a size (`resizableWindow` = 0).

## macOS

- **The camera needs two things the stock game lacks** (CamDisplay spec, "macOS camera access"):
  the camera entitlement plus `NSCameraUsageDescription` (re-sign ad-hoc, keeping the stock
  entitlements), and the game being its own TCC "responsible process". Steam starts the game as
  its child, so macOS asks Steam, which only declares the microphone. CamDisplay's launcher calls
  `posix_spawn` with `responsibility_spawnattrs_setdisclaim` and `POSIX_SPAWN_SETEXEC`. A spawned
  child made Steam's Stop take 36 s; exec in place makes it 3 s.
- The first launch after the app at the game path changes (an update, or an instance swap) waits for a Gatekeeper/
  XProtect scan before the game runs: `syspolicyd` `GK performScan` to `GK evaluateScanResult` took 5.1-7 s for 2.9.8
  (2026-12-15); later launches skip it. Vanilla waits the same.
- Stock signature: Developer ID `7th Beat Games S.A.C. (V44H323E4G)`, hardened runtime,
  entitlements `allow-dyld-environment-variables`, `allow-unsigned-executable-memory`,
  `disable-executable-page-protection`, `disable-library-validation`, `network.client`.
  `codesign -d --entitlements :-` is deprecated; use `--entitlements - --xml`.
- Re-signing or overwriting the executable of a RUNNING game is unproven; CamDisplay queues it for
  after the game exits.
- **Re-signing loses Input Monitoring, and with it async input** (seen 2026-11-06): the ad-hoc
  re-signed game, launched as its own responsible process, logs `SkyHookException: NOT_PERMITTED`
  in `~/Library/Logs/7th Beat Games/A Dance of Fire and Ice/Player.log` and falls back to Unity's
  keyboard (`RDInputType_Keyboard`; Topaz's limiter log shows `direct kc=` instead of
  `async label=`). That path drops every `SpecialKeys` press before counting a hit: Tab, F1-F12,
  End, Print, SysReq, both Alt, Command and Windows keys. The async path's `SpecialKeys` is only
  three labels (F12 among them), so Tab and F1-F11 hit fine there. Same table in the June 2026
  build. Fix: grant the game Input Monitoring again (Privacy & Security); an ad-hoc grant is per
  signature, so every re-sign or game update needs it redone.
- **A self-signed certificate keeps TCC grants across re-signs; ad-hoc cannot** (tested 2026-11-06
  on a probe app that opens an IOHIDManager the way SkyHook does). macOS stores a grant with the
  app's designated requirement: ad-hoc's is `cdhash H"…"`, new on every build, while a cert's is
  `identifier "…" and certificate leaf = H"…"`, the same for every build signed with it. Granted
  once, three different builds swapped in at the same path stayed granted; an ad-hoc build there
  got `NOT_PERMITTED`, and the cert-signed build was granted again after it. The cert needs no
  trust setting (`CSSMERR_TP_NOT_TRUSTED` signs and runs fine with hardened runtime), but
  `codesign` only finds an identity in a keychain on the user's search list, even with
  `--keychain`. **Verified on the game the same day:** CamDisplay's patch signs with a local
  "CamDisplay Local Signing" cert. Input Monitoring was granted once, then the game was re-signed
  with a changed Info.plist (new cdhash, same requirement), and it still hooked the keyboard with
  Tab and F-keys hitting. The Camera grant across a re-sign is still untested (the cam was off in
  that run), though it is the same mechanism. Re-signing identical content gives the identical
  cdhash. CamDisplay's DEBUG self-test re-patches (undo + apply) on every run; under ad
  hoc that silently dropped the grant each time.
- **Which grant counts depends on how the game starts** (verified 2026-12-18 on 3.4.0 r150 and
  2.9.8 r136): started by Steam (launch options, run.sh), the game is Steam's child and macOS
  judges Input Monitoring by Steam's grant, so the game's own signature does not matter; started
  through LaunchServices (`open`, CamDisplayLaunch, Celestine's "Play without Steam") it is its own
  responsible process and its own grant must fit its signature. A cert-signed 3.4.0 under a grant
  made for 7th Beat's signature: no error from Steam, `NOT_PERMITTED` via `open`. Steam's SkyHook
  builds (2.9.8, 3.x) share 7th Beat's requirement; 1.16.0 (ad hoc) and 1.8.0 (unsigned, bundle id
  `com.7thbeat.adofaimac`) have no SkyHook and never ask. Celestine Client (branch `stable-signing`)
  signs every build it switches in with the CamDisplay certificate; then 3.4.0 → 1.8.0 → 3.4.0 and
  2.9.8 kept one grant, and an ad hoc 2.9.8 was refused without losing it.
- UMMInstall sets Steam's launch options to `"<game>/setup_helper.sh" %command%` (an arm64
  re-exec plus the MelonLoader `DYLD_INSERT_LIBRARIES`), not MelonLoader's own
  `melonloader-launch.sh`. Anything that wraps the launch goes in front of whichever is there.
- A player's macOS Screen Time limit can cover the game with a shield while it keeps running;
  never press "Ignore Limit" in automation.

## Testing without a human

- **Simulated key presses barely reach the game's async input** (2026-12-24, computer use): a held arrow
  read as down on 190 frames of `UnityEngine.Input` but on 8 of the game's `RDInput`, with no input gate up.
  Real keys work. Drive the game's own code from a probe mod instead of concluding that a key is dead.
- **Playing a level from a self-test, keys included** (verified in game 2026-12-24, Stats' `Dev/SelfTest.cs`): postfix
  `RDInput.GetMain(state)` and `RDInput.GetStateKeys(list, state)` to add a key, and `scrPlayer.ValidInputWasTriggered`
  as well, or the level's first press is not seen and it never starts. `scrPlanet.AutoShouldHitNow()` on
  `controller.planetarySystem.chosenPlanet` says when to press. Go back with `scrController.instance.QuitToMainMenu()`
  before entering the next level. `EnterLevel("1-1", false)` has only 9 tiles;
  `scrController.LoadCustomLevel(path, id, fromBundle)` plays a chart of the test's own, in `scnGame`.
- **DEBUG-only self-tests** that log PASS/FAIL and then call `Application.Quit()`: CamDisplay's
  `Dev/SelfTest.cs` (armed by a `selftest` file in its data folder) and PrismLib's
  `tools/LayoutProbe/AutoTest.cs` (an `autotest` file). Launch with `open steam://rungameid/977950`,
  wait for the DONE line, read the log.
- To see what the game did with the camera or other OS services: `/usr/bin/log show --predicate
  'processID == <pid>'`. In zsh, bare `log` is a shell builtin and prints nothing useful.
- **Launching the game resets macOS HID idle once, about 6 s in,** as its window comes up, with
  no user input. A low `HIDIdleTime` right after a launch is not proof that the user is at the
  Mac; sample it once a second through the run instead. Verified 2026-11-08 (idle climbed to
  89 s, dropped to 0 once after the launch, then climbed unbroken).
- `screencapture` raises a screen-recording consent prompt on recent macOS; unattended runs should
  rely on logs, not screenshots.
