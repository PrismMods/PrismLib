# Plan 11: how the new Quartz menu draws live preview panes

Design research for plan 11, 2026-11-07. Worktree: `Quartz/Quartz-facet`, branch `facet-preview`, at `bbf12a2`.
The spike ran once in game. It is reverted, and the installed Debug ML build has been rebuilt without it.

## Decision

**Candidate (a), in the form "borrow the live element".** While a pane is visible, it takes over the
overlay's own `Canvas`:
1. It switches the canvas to `WorldSpace`, parks it far off-world on a layer that no game camera draws,
   and forces the overlay visible with sample values.
2. A private orthographic camera renders it into a `RenderTexture`.
3. The pane shows that texture as the stage's background.

On `Hide`, everything goes back. There is no second instance and no stand-in: the pane shows the same
GameObjects, `Updater`, fonts, materials, shadows and animations that the player sees in a level.

Why not the others:
- **(b) A second instance.** Every overlay is a `public static class`: canvas, root, texts and updater
  are all static fields. A second instance means turning each class into an instance type.
  - That is moderate work for Combo, Song Title, Judgement and Progress Bar (240–400 lines each).
  - It is a rewrite for the Key Viewer (`static partial`, about 4,000 lines, with input hooks, DmNote
    rain, a JS runtime and persisted counts) and for Panels (static panel list and updater).
  - Cloning the live canvas with `Object.Instantiate` does not help. The clone carries the private
    `Updater`, which drives the *static* (original) objects. Layout is computed in `Updater.Update`
    (Combo's caption placement, size deltas), and that only runs while the original is shown, so a
    clone taken in level select is empty.
- **(c) A Facet stand-in.** Fidelity is poor:
  - The game font `godoMaum (ADOFAI)` exists only as a baked TMP atlas: `sourceFontFile` is null in a
    player build, and `FontManager.GameFont` falls back to `Instantiate(src)`. A TextCore asset cannot
    be built from it.
  - Quartz's text effects are TMP-specific: `_FaceDilate` thickness, `TMPTextShadow` (up to 9 offset
    TMP layers), per-font `ApplyAdjust` metrics, `<sprite>` tags in Panels, and the Key Viewer's
    images, rain and CSS effects.
  - It duplicates every layout rule (Combo's baseline and cap-gap maths), so the two copies drift.

## What exists today (classic menu)

- **Key Viewer page.** It does not preview the overlay. It embeds `KvCanvas`
  (`Features/KeyViewer/Editor/KvCanvas*.cs`), a layout *editor* drawn in the classic menu's uGUI. It
  is built from `KeyViewerOverlay`'s static helpers (`NewBoxVisual`, `NewText`, `LayoutDmText`,
  `ApplyImageFit`, `HexToColor`) and fed from `KvDocument`. `LiveKeyPreviewHandle`
  (`PageKeyViewer.Helpers.cs`) lights keys through `KeyViewerOverlay.OnKeyPressChanged`. It omits rain,
  glow, CSS effects and JS.
- **No other classic page previews anything.** `LivePreviewPane` (`UI/Panes/PaneHost.cs`) has a slot in
  `UICore.Bands`, but nothing calls `SetContent`.
- **The new menu already lists the Overlay tabs:** General, Key Viewer, Progress Bar, Combo, Judgement,
  Song Title, Panels and Calibration. They still say "This page is still in the classic menu → Open it".
  The spike screenshot shows this.
- **Overlays already have a sample mode for arranging.** `UICore.IsArranging` forces them visible:
  - Combo shows 42 when `Combo.Count <= 0`.
  - Song Title shows its "Artist - Title" placeholder (`SONGTITLE_PLACEHOLDER_*`).
  - The others show their live values.

  The preview reuses this mode.

## The elements

All of them live under `MainCore.Root`, which is `DontDestroyOnLoad`. They are built at mod enable
whether or not the feature is on, and are hidden by `root.SetActive(false)` from their `Updater`. The
`OnTick` → `Gate()` call stops the `Updater` once it has hidden them.

| Element | Class | Canvas | Font / drawing | Depends on gameplay | Outside gameplay (level select) |
|---|---|---|---|---|---|
| Key Viewer | `KeyViewerOverlay` (static partial) | own `ScreenSpaceOverlay` canvas "QuartzKeyViewerCanvas", order 28758 | TMP from `FontManager.For("keyviewer")`, Images/RawImages, rain notes, CSS effects | counts, KPS, input queue, DmNote rain, Tabub (in game only) | shown if `Conf.ShowOutsideGame` (true on the rig: visible bottom-left in the screenshot); otherwise hidden; shown while arranging |
| Progress Bar | `ProgressBarOverlay` | `CreateOverlayCanvas`, 28755 | Images only (sliced rounded sprite), gradient fill | `GameStats.Progress`/`MapTimeRatio`, run start | hidden; while arranging, shows with progress 0 (empty fill) |
| Combo | `ComboOverlay` | 28757 | TMP `"combo"`, `_FaceDilate`, `TMPTextShadow` | `Combo.Count`, pulse | hidden; arranging shows 42 |
| Judgement | `JudgementOverlay` | 28756 | TMP `"judgement"`, 9 slots in `Judgement.SlotColors`, XPerfect variants | `Judgement.SlotCount(i)` | hidden; while arranging, shows zeros |
| Song Title | `SongTitleOverlay` | 28756 | TMP `"songtitle"`, shadow with `isolateCanvas` (a nested Canvas) | `GameStats.SongArtist/Title`; a Harmony patch hides the game's title in game | hidden; arranging shows the placeholder |
| Panels | `PanelsOverlay` (+`LivePanel`) | 28760 | TMP `"panels"`, TMP sprite assets for images | 18 `GameStats` stats, refreshed every 50 ms | hidden; while arranging, shows live (zero) values |
| Calibration popup | `CalibrationPopupUI` | built on demand, 32760 (above Facet's 29000–32500), `pixelPerfect` | menu font, Images; has its own EventSystem and GTweens | shown after a calibration suggestion | not built until `Show`/`BeginReorganize`; `BeginReorganize` is a ready sample (0 → 12 ms) |
| Practice | `PracticeOverlay` | 28754 | TMP `"practice"` | practice state | hidden |

Every `CreateOverlayCanvas` canvas uses `CanvasScaler.ScaleWithScreenSize`, 1920×1080, match 0.5. That
is the same rule as Facet's `PanelSettings` (`Surface.cs`), so **one overlay canvas unit = one Facet
panel point**. The spike measured 1.4055 against 1.4074 on a 2560×1600 backing.

## Unity facts (verified)

- **Unity and pipeline.** Unity 6000.3.25f1, **Built-in render pipeline**
  (`GraphicsSettings.currentRenderPipeline == null`), colour space **Gamma**. In Gamma there is no sRGB
  conversion between the RT and the UI Toolkit panel: the spike's RT pixels match the on-screen colours.
- **The display APIs exist.** `UnityEngine.UIElementsModule` in this game exports
  `Background.FromRenderTexture(RenderTexture)` (checked with monodis) and public
  `IPanel.scaledPixelsPerPoint`.
- **Why the canvas must switch mode.** `CanvasScaler.HandleScaleWithScreenSize` reads
  `Canvas.renderingDisplaySize`, and a `WorldSpace` canvas takes `HandleWorldCanvas`
  (`scaleFactor = dynamicPixelsPerUnit`). A `ScreenSpaceOverlay` canvas is never drawn by a camera, and
  a `ScreenSpaceCamera` canvas is fitted to its camera, so it cannot be cropped. `WorldSpace` plus our
  own orthographic camera lets us frame just the element.
- **Restoring is clean.** Switching back to `ScreenSpaceOverlay` re-drives the RectTransform. After
  restore the spike read back size 1821.47×1138.42, scale 1.41 and centre position, as before.
- **Culling uses only the root canvas's layer.** With only the root canvas on layer 31 and every child
  still on 0, the camera (mask `1<<31`) drew the full element: 1105 lit pixels, the same count as with
  every child moved. Nested `Canvas`es (Song Title's shadow) are untested, so set the layer recursively
  at `Show` to be safe.
- **Level-select cameras:**

  | Camera | Mask | Layers |
  |---|---|---|
  | `BGStaticCam` | `0x800` | 11 |
  | `BGMovingCam` | `0x400` | 10 |
  | `Camera` | `0x2FF397` | 0, 1, 2, 4, 7, 8, 9, 12–19, 21 |

  All three are orthographic and sit at z = −10, far plane 1000. **Layers 20 ("RenderTexture", which the
  game uses for its own RTs elsewhere) and 22–31 are in no mask.** Layer names 0–21 are all taken.

## The design

### Files in Quartz

- **`Quartz/Overlay/OverlayPreview.cs`**: the borrow mechanics. It names UnityEngine and UIElements
  types only, no Facet types, so it obeys the `FacetBridge` rule.
  ```csharp
  internal static class OverlayPreview {
      internal static string Target { get; private set; }          // the overlay id being previewed, or null
      internal static bool Is(string id) => Target == id;
      // Canvas source, the rects to frame, and a sample hook. Registered by each overlay; returns null if not built.
      internal static void Register(string id, Func<Canvas> canvas, Func<IEnumerable<RectTransform>> frame);
      internal static Lease Take(string id);                        // null when the overlay is not built or IsArranging
      internal sealed class Lease {
          // Restore state: canvas, old renderMode, layer, localScale, rotation, sizeDelta and position.
          internal void Render(VisualElement stage);                // RT size, framing, cam.Render()
          internal void Release();                                  // restore, destroy camera and RT
      }
  }
  ```
- **`Quartz/UI/FacetUi/FacetOverlayPreview.cs`**: one helper the page writer calls in the right column.
  It is `Controls.Preview(right, "PREVIEW", o => …)` with:
  - `Show`, `Tick` and `Hide` mapped to the lease;
  - `o.Link = "EDIT_LAYOUT"`, with `OnLink` opening PrismLib's shared editor (the spec's "Edit layout →").
- **Per overlay**, three small edits to Quartz's own classes:
  1. `ShouldShow()`: add `|| OverlayPreview.Is(Id)`. `Gate()` already ORs `ShouldShow()`.
  2. The sample value at the point where the arranging sample is chosen (next section).
  3. One `OverlayPreview.Register(...)` call in `Initialize`, and the matching unregister in `Dispose`.

### Lifetime

Facet's `Preview` already calls `Show` once when the stage becomes visible and `Hide` once when it stops:
on a page or tab switch (`Tabs.Pages` removes the page), when the surface hides, or when it is disposed.

- **`Show(stage)`:**
  1. `lease = OverlayPreview.Take(id)`; return if it is null. The pane then shows only its stage colour
     and a note.
  2. `Take` reads `canvasRect.rect.size` *while the canvas is still overlay*: that is the screen in canvas
     units.
  3. It sets `canvas.renderMode = RenderMode.WorldSpace`, `localScale = 1`, `rotation = identity`,
     `sizeDelta = logicalSize` and `position = (0, −20000, 0)`.
  4. It picks a preview layer. Prefer 31; otherwise take the highest of 22–31 that no camera in
     `Camera.allCameras` culls. It sets that layer recursively.
  5. It creates a GameObject "QuartzPreviewCamera" under `MainCore.Root` with a `Camera`: `enabled = false`
     (rendered by hand), `orthographic`, `clearFlags = SolidColor`, `cullingMask = 1 << layer`,
     `near 0.3 / far 1000`, `allowHDR = allowMSAA = useOcclusionCulling = false`.
  6. It sets `Target = id`.
- **`Tick(stage)`** (`EveryMs = 0`):
  1. Skip while `stage.worldBound.width < 1`: `Show` runs at attach, before layout.
  2. If `UICore.IsArranging`, release the lease, so the shared editor and the reorganize hub get the real
     element back.
  3. If the overlay's canvas is gone or changed (`Dispose`/`Initialize` after a mod toggle), release and
     take again.
  4. Compute the RT size: `w = round(stage.worldBound.width × stage.panel.scaledPixelsPerPoint)`, and `h`
     likewise. `worldBound` already includes the window's `Scale`. When the size changes, release the old
     RT and create `new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)`. Set `cam.targetTexture` and
     `stage.style.backgroundImage = Background.FromRenderTexture(rt)`.
  5. Frame the element. Take the world-space bounds of the overlay's frame rects (`GetWorldCorners`
     union), with `centre` and size `(bw, bh)`:
     - `trueSize = h / (2·ppp)`;
     - `fit = max(bh/2, bw/2/aspect) × 1.15`;
     - `cam.orthographicSize = max(fit, trueSize)`.

     So the element shows **at its real on-screen size** when it fits, and shrinks only when it does
     not. Then set `cam.aspect = w/h` and `cam.transform.position = (centre.x, centre.y, −20100)`.
  6. Set the clear colour to the stage's background, **opaque**. Read it from the theme's `Stage` look
     after layout, not from `resolvedStyle` in `Show`: the spike did that at attach time and got white.
     An opaque clear also avoids the wrong alpha you get when drawing UI into a transparent RT
     (edges come out alpha²).
  7. Call `cam.Render()`.
- **`Hide()`:**
  1. `Target = null`.
  2. If the canvas still exists, set `renderMode = ScreenSpaceOverlay` and restore the layer recursively
     (the old values). The overlay mode re-drives the RectTransform.
  3. Destroy the camera's GameObject, `rt.Release()` and `Destroy(rt)`.
  4. Clear `stage.style.backgroundImage`.

  On the next `Gate()`/`Updater` frame the overlay hides itself again outside gameplay (verified).
- **Two leases on one canvas** cannot happen: one page shows at a time. `Take` refuses if `Target` is
  already set.

### Sample state per element

Rule: the sample shows only outside a level. In a level, the pane shows the real values.

| Element | Edit |
|---|---|
| Combo | `count = (arranging \|\| previewing) && Combo.Count <= 0 ? 42 : Combo.Count` (reuse the arranging sample, or 123 if the writer prefers). Caption, X-caption, colour-by-count and pulse all come from the real `Updater`. |
| Song Title | `BuildBody(arranging \|\| previewing)`: the placeholder "Artist - Title" through `Conf.Format` (the format is visible); the real title in a level. |
| Judgement | In `UpdateMultiLabel`/`UpdateCompact`, `previewing && !GameStats.InGame ? Sample[i] : Judgement.SlotCount(i)`, with a fixed 9-slot sample row. |
| Progress Bar | In `GetProgressValues`, `previewing && !InGame` gives `start = 0, now = 0.42f`, so the fill, gradient and outline show. Frame the Line style as a centred slice at true size (it spans the screen width). |
| Key Viewer | `show = … \|\| arranging \|\| previewing`. Keys light from real input, which is "live" for free. Frame the union of `root` and `footRoot` (the rect `RefreshDragBounds` already computes). |
| Panels | Live `GameStats` values, as while arranging today (zeros outside a level). Optional later: per-`StatDef` sample strings. Frame only the last shown `LivePanel.Rect`, at true size, and nothing when none shows (the note says why). The union of the active rects is usually most of the screen, and scaled down to fit it left the text too small to judge the font the page edits. |
| Calibration popup | A `BeginPreview` twin of `BeginReorganize`: no `EnsureEventSystem`, no drag object. The popup sorts at 32760, but in world space that does not matter. Low priority. |
| Practice | Same pattern as Combo. |

### Pixel density

The RT matches the stage's physical pixels exactly (`worldBound × scaledPixelsPerPoint`). TMP is SDF and
renders sharp at that resolution, and images sample as they do on screen. Spike: stage
775.5×435.6 pt, ppp 1.407, RT **1090×613**.

## Cost

| | Shown | Hidden |
|---|---|---|
| `Camera.Render()` (CPU) | **0.35–0.38 ms per frame**: Combo, 1090×613, Apple-silicon Mac at 2560×1600, Stopwatch over 40 and 120 renders; frame average 8.44 ms | 0: the camera is destroyed |
| The overlay's own `Updater` | as in a level; heavy only for the Key Viewer (the same cost players already pay with `ShowOutsideGame` on) | 0: gated off again by `Gate()` |
| RT memory | `w × h × 4` bytes, no depth buffer: **2.6 MB** in the spike, about 5–6 MB on a 4K screen; one RT, since one pane is visible at a time | 0: released and destroyed |
| Facet tick | allocation-free while shown | paused |

One camera and one RT per *visible* pane is fine; there is only ever one. If the 0.35 ms matters,
`EveryMs = 33` renders at about 30 Hz. Latency then stays within about 50 ms, but Combo's pulse and the
Key Viewer's rain look choppier. Keep 0 unless a profile says otherwise.

**Watch out:** dragging the window's *resize* edge changes `worldBound` every frame, so the RT is
re-created every frame during the drag. Accept that, or round the size to multiples of 32 px.

## What the self-test can assert

These go in plan 6's DEBUG self-test, as a new `FacetSelfTestChecks.Previews.cs`. Reach the live
elements through DEBUG-only probes on each overlay (for example
`internal static TextMeshProUGUI ProbeValue => valueText`) or through reflection, as the spike did.

1. **Show.** Open the page and wait at most 10 frames. Check that:
   - `OverlayPreview.Target == id`;
   - the canvas `renderMode == WorldSpace`;
   - the root is `activeInHierarchy`;
   - the RT exists, and its size is within 2 px of `worldBound × ppp`.
2. **Updates within 150 ms**, read from the live element, not from pixels. Change a setting **through the
   page's Facet control** (`Control<T>.Set`, the same path as a click), so the test also proves the bind
   calls the overlay's `Apply()`. Then poll once per frame with `Time.realtimeSinceStartup`. What to read
   per element:
   - Combo: `valueText.fontSize` / `color`;
   - Song Title: `text.color` / `fontSize`;
   - Judgement: `labels[i].fontSize`;
   - Progress Bar: `back.color`, or `fill.color` for the gradient;
   - Panels: `LivePanel.Background.color`;
   - Key Viewer: a key's fill `Image.color`.

   Pass if it is ≤ 150 ms. The spike measured **8.2 ms, 1 frame** for Combo `FontSize` +30 via
   `Conf` + `ComboOverlay.Apply()`.
   - **Do not read TMP `.text` for counts.** `UnityUtils.SetCount` uses `SetCharArray`, which leaves
     `.text == ""`; the spike read `text=''` while "123" was on screen. Use `GetParsedText()` after
     `ForceMeshUpdate()`, or `textInfo.characterCount`.
3. **Something is drawn.** This is the one pixel check, and it guards against a layer or culling
   regression. `ReadPixels` the RT and count pixels that differ from the clear colour: there should be
   more than 50 (the spike found 1105).
4. **Hide.** Switch the tab. Check that:
   - Hide ran once and the tick count stops;
   - `renderMode == ScreenSpaceOverlay` and the layer is restored;
   - the camera and RT are null;
   - `Target == null`;
   - within 3 frames the root is inactive again (outside a level).
5. **Arranging.** Start arranging with a pane shown; the lease is released the same frame.

## Risks

1. **Borrowing mutates the live element.**
   - While its page is shown, the element leaves the real screen. This only shows when the menu is
     opened mid-level; in level select the element is hidden anyway, except the Key Viewer with
     `ShowOutsideGame`.
   - Every exit must give the canvas back: `Hide`, `IsArranging`, overlay `Dispose`/re-`Initialize`, and
     Quartz disable or unload.
   - Facet stops ticking after three `Tick` throws but still calls `Hide` when the page hides, so a
     throwing `Render` keeps the element borrowed until then. Keep `Release` idempotent and null-safe
     (the canvas may already be destroyed).
2. **Other scenes' cameras are unverified.** Only level select's three cameras were seen. Gameplay, the
   level editor and the workshop thumbnail camera (layer 17 "WorkshopThumbnail" exists) may use other
   masks, or "Everything". Defences:
   - park the canvas at y = −20000;
   - re-pick the layer on each `Show` and on `SceneManager.activeSceneChanged`.

   Not tested: a scene change while a pane is shown. The canvas and camera live under the
   `DontDestroyOnLoad` root, so they survive it.
3. **Per-element work lands in Quartz's overlay classes** (GPL code the Quartz team owns): a preview
   clause in `ShouldShow`, the sample values, and a frame function, for each of 7–8 classes. Specific
   cases:
   - The Key Viewer's heavy `Update` (input pump, DmNote) runs while its page is open.
   - Progress Bar's Line style and Panels need special framing.
   - The Calibration popup needs its own `BeginPreview`, because `BeginReorganize` creates an
     EventSystem.

Smaller risks:
- The opaque clear colour must follow the theme; a light skin would need a light stage. Bright-white
  elements on a light stage are unreadable, so consider a fixed dark "screen" backdrop instead.
- Post-processing is not an issue in the Built-in RP: our camera carries no image-effect components. If
  a future game version moves to URP, `Camera.Render()` and `CameraClearFlags` need the URP path
  (`RenderPipeline.SubmitRenderRequest`).
- IL2CPP flavours: ignored; they don't build Facet.

## Spike result

**Candidate (a) proven on Combo: 16 PASS, 0 FAIL.**

Setup:
- Level select, 2560×1600, the Quartz menu open beside the spike window.
- Throwaway `UI/FacetUi/SpikePreview.cs`, run as `FacetSelfTest("preview-spike", …)`.
- `ComboOverlay.ShouldShow` and the count sample patched.

What it showed:
- The real Combo ("123", caption "Combo", its font and shadow) was drawn into a 1090×613 RT through a
  real Facet `Controls.Preview` in a Facet `Window`.
- The latency, cost and restore figures are the ones quoted in the sections above.

What it did not test:
- Bounds framing used Combo's 768-wide root.
- The clear colour came out white because the colour was read at attach. The element still read
  clearly, but production must fix it (see `Tick` step 6).
- Other overlays, a scene change and gameplay were not run.

Files (scratchpad, session-local):
- In-game screenshot with the pane:
  `/private/tmp/claude-501/-Users-preluminance-Coding-PrismMods/4d035537-c954-4404-aa08-bf522ef1f88b/scratchpad/spike-preview/screen-preview.png`
- The RT alone:
  `/private/tmp/claude-501/-Users-preluminance-Coding-PrismMods/4d035537-c954-4404-aa08-bf522ef1f88b/scratchpad/spike-preview/combo-rt.png`
  - after +30 font size: `…/spike-preview/combo-rt-bigger.png`
  - root-layer-only variant: `…/spike-preview/combo-rt-rootlayer.png`
- After restore: `…/spike-preview/screen-after.png`
- The self-test log: `…/spike-preview/preview-spike.log`
- The runtime backup taken before the AutoInstall: `…/spike-preview/Runtime-backup/`

Cleanup:
- `git -C Quartz/Quartz-facet status --short` is empty.
- The Debug ML build was rebuilt and installed without the spike: no `SpikePreview` in the installed
  `Quartz.dll`.
- The marker and log were removed from `UserData/Quartz`.
- `Combo.json` is unchanged (FontSize 56, OffsetY 67.13, matching `Profiles/Default`).
- The game quit itself through `Application.Quit`.
