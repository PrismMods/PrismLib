---
name: prismlib-bridge
description: "Rules for a mod's PrismBridge and any mod code that calls PrismLib or PrismLib.UI: which types may sit in bridge fields, NoInlining \u2026Impl wrappers, Available guards, APIs newer than 0.3.10 (Theme, Words, MacKeys), DescribeSettings, and tools/check-bridge.sh. Use when writing or editing a bridge in Topaz, Sapphire, CamDisplay or Quartz, or diagnosing TypeLoadException / MissingMethodException / MissingFieldException at mod load."
---

# PrismLib bridge rules (moved from CLAUDE.md)

- **No PrismLib type may appear in a FIELD of a mod's bridge class.** Field types are part of the
  class layout and resolve when the type loads — before any method runs, so before `Ensure()` can
  install the library. This shipped and took both mods down with
  `OnToggle: TypeLoadException`. Hold handles as `object`, cast at use. A **`PrismLib.UI` type in a
  field is fine for a mod that ships and requires PrismLib.UI beside it (Topaz, Sapphire and CamDisplay
  hold its types in bridge fields), unless a method the mod runs before checking UI availability
  names that class. A mod that must start without PrismLib.UI (Quartz, which ships it in its runtime
  store) keeps the rule for those types too.**
  The assembly ships beside the mod, but it can still be missing (deleted, blocked) or older than
  the mod expects (another mod's copy loaded first), and Mono lays out every field of a class when
  it JIT-compiles a call into it: a `Recolour` that named `PrismWindows` after its own UI check
  threw `TypeLoadException` before the check ran, and Quartz's whole runtime failed to start
  (found 2026-11-07). Reach such classes only through NoInlining `…Impl` methods, called after the
  check.
  `tools/check-bridge.sh <Mod.dll> <Namespace.PrismBridge> [ungated methods...]` catches both
  failure modes: it loads a built mod with `PrismLib.dll` absent but `PrismLib.UI.dll` present (the
  real shape of a failed install), and JIT-compiles each named method that the mod calls without
  checking `Available`:

  ```
  ./tools/check-bridge.sh …/Sapphire.dll Sapphire.PrismBridge Init Shutdown TickDebug TickAnim ToggleDebug DebugTabs
  ```

  **The JIT step alone proves nothing on this Mac's Mono (6.14.1):** `PrepareMethod` defers
  missing-type failures to run time, so a method that names a `PrismLib.dll` type JITs "ok" and
  only throws when it runs (found 2026-11-07 by Quartz's bridge task). So check-bridge also scans
  each named method's IL, resolving every token, parameter and local type with `PrismLib.dll`
  absent, follows calls into its lambdas and the `<>c`/display classes it touches, and checks those
  classes' field types. It prints the offending method and the PrismLib member. Keep the JIT step
  too: other runtimes do fail there. The scan also lays out the fields of every one of the mod's own
  classes an ungated method calls into, as Mono does at JIT time.
  **`NO_UI=1`** runs the same check with `PrismLib.UI.dll` absent too (Facet stays): use it for a mod
  that must start without PrismLib.UI (Quartz). Topaz, Sapphire and CamDisplay FAIL it by design, at their
  bridges' own PrismLib.UI fields. A normal run whose mod folder has no `PrismLib.UI.dll` (a bare
  `bin/` output) says so, because it is then a NO_UI run as well.
- **No caller outside the bridge may mention a PrismLib type** — the CLR resolves a method's types
  when that method is JITted.

`SettingsPanel` takes its own `SettingRow`, not `PrismLib.SettingEntry`, for the same reason
`DebugPanel` takes `DebugTab`: PrismLib.UI must not reference PrismLib.dll. The bridge converts.

**`DescribeSettings` REPLACES** everything a mod described; it does not append. Build the list and
hand it over once.

`Theme` and `Words` are newer than 0.3.10: bridges reach them behind NoInlining + catch and hold
a scheme as `object`, or an older copy loaded by another mod would stop the class loading.
A `SettingKind.Shortcut` row, `Keys.Choose` and `PrismShortcut` (bootstrap, so it is the mod's own copy) are newer
than 1.1.3.0 too: describe the row in a NoInlining method with a catch. A mod's shortcut is kept in
`PrismLib.Config` under `keys.<mod>.<binding id>`; every mod reads the two shared ones there each frame.
`WindowSizes`, `Prism.WindowSizesKey` and `Prism.WindowRatioKey` are newer than 1.1.3.0: the copy
(`CopySizes`) and the two install calls each have a NoInlining method and a catch of their own, so an older
copy costs the extra sizes and nothing else (tested in game with one loaded first, 2026-12-24).
