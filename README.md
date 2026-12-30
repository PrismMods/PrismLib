# PrismLib

PrismLib is the shared library of the Prism mods for *A Dance of Fire and Ice* (ADOFAI): Quartz, [Topaz](https://github.com/PrismMods/Topaz), [Sapphire](https://github.com/PrismMods/Sapphire) and CamDisplay. It records which mod owns each piece of game state, which mods bind each hotkey and what settings each mod has. A second assembly, `PrismLib.UI`, holds the interface the mods share, built on [Facet](https://github.com/PrismMods/Facet).

**Documentation: [prismmods.github.io/docs/prismlib](https://prismmods.github.io/docs/prismlib/)**

- [Install and Reference](https://prismmods.github.io/docs/prismlib/install/)
- [The Bridge Class](https://prismmods.github.io/docs/prismlib/bridge/): every mod needs one before it can refer to a PrismLib type.

## Install

Players do not need to install PrismLib, because each Prism mod [installs and updates it](https://prismmods.github.io/docs/prismlib/install/#player-installation).

## Build from Source

| Command | Purpose |
|---|---|
| `./dev.sh` | Builds and installs into the local game, without a release. |
| `./release.sh` | Builds and runs the self-check. With a version number, it stamps the version and offers to publish. |
| `tools/check-bridge.sh <Mod.dll> <Namespace.PrismBridge>` | Checks that a built mod loads without `PrismLib.dll`. |

`tools/LayoutProbe` tests the interface by driving it inside the running game.

## Notes

- **Unofficial.** PrismLib is not made by or affiliated with 7th Beat Games.
- **Stability.** Mods and mod loaders can crash the game or make it unstable. After the game updates, uninstall your mod loader, then install it again once your mods support the new version.
- **Major AI use.** AI tools wrote much of this project's code and documentation. People direct, review and test the work.

## License

MIT. See [LICENSE](LICENSE). The mods that use PrismLib are licensed under GPL-3.0; a permissive license for the library leaves that choice to each mod.
