# Agraria OS

Agraria OS gives Stardew Valley a compact, EVE-inspired desktop. The transparent status readout shows location, cosmetic security, time, weather and gold. Pelicom, the narrow icon rail, opens the windows you use to manage the farm.

## Using the desktop

| Control | Action |
| --- | --- |
| F8 | Switch between Agraria and the vanilla HUD. |
| O | Open the Overview of nearby entities, resources and exits. |
| Click a rail icon | Open, minimize or restore its window. Drag an icon to reorder the rail. |
| Drag a title bar | Move the window. Drop it on another title bar to group them as tabs. |
| Click the world | Release desktop focus and resume single-player time with the windows still open. |
| Ctrl-click a destination | Append a waypoint. Hold Shift for manual tool input. |

Inventory and chest windows share sortable grids. Wallet itemizes trade and shipping, Mining Ledger tracks ore pickups, and Bundles shows community-center requirements when available. Mail, Journal, Social, Livestock, Chat, Notes, Notifications and Options open from the same rail. Window placements, tab groups and column choices follow each farmer across reloads.

In online co-op the shared world keeps running while you use a window. In split screen, time pauses when every local player requests it.

Click ground to walk. Drag across rocks to queue mining, across ready machines or crops to collect, or across livestock with the appropriate tool to harvest. Options → System controls rail placement and auto-hide. Its Experimental section offers rectangle selection and queues longer than nine targets. The Exit rail action quits the game immediately without saving.

## Install or build

Install SMAPI, extract the release ZIP into the game's Mods folder and launch through SMAPI. Lookup Anything is optional and adds **Show Info** to supported context menus.

Building from source requires a .NET SDK and a Stardew installation with SMAPI. The mod targets .NET 6. The local development build uses .NET SDK 10, Stardew Valley 1.6.15 and SMAPI 4.5.2.

| Command | Result |
| --- | --- |
| `./build.ps1` | Build Release and write the ZIP to `dist/`. |
| `./build.ps1 -Install` | Build, package and copy into the game's Mods folder. |
| `./build.ps1 -Launch` | Install and start SMAPI. |
| `./build.sh --no-deploy` | Build and package with Bash. |
| `./build.sh` | Build, package and install with Bash. |
| `./tools/check-release.ps1` | Verify the ZIP, staged install, config preservation, selection and scrolling. |

Close the game before updating an installed copy. Both build scripts accept the `GAME_PATH` environment variable for a nonstandard install. PowerShell also accepts `-GamePath`. Build products and the local decompilation cache live under `.artifacts/`.

## Project notes

- [Grid views](docs/grid-view.md), [desktop focus and pause](docs/desktop-pause.md), [Options](docs/options.md)
- [Click-to-move](docs/click-to-move.md), [Overview actions](docs/overview-menus.md), [map exits](docs/overview-warps.md)
- [Mail and rewards](docs/mail.md), [Lookup Anything integration](docs/lookup-anything.md)
- [Development conventions](AGENTS.md), [original StardEVE proposal](docs/stardeve.md), [license](LICENSE)
