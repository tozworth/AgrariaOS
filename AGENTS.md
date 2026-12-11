# Agraria OS

Build small, usable additions to Stardew's EVE-inspired desktop. Preserve the dense layout, pixel-aligned fonts, vanilla journal and zoom actions, unrelated HUD elements and the F8 fallback. The [README](README.md) covers player controls, the feature inventory and build commands. The [original StardEVE proposal](docs/stardeve.md) is archived design history.

## Source map

- `src/ModEntry.cs` registers SMAPI events and Harmony patches. `ModEntry.ScreenSession.cs` owns desktop, movement and HUD state for each local screen. Farmer IDs identify persisted data. `Integration/` contains hooks and the optional Lookup Anything adapter.
- `Desktop/WindowManager.Apps.cs` registers Pelicom entries and persistent windows. Rail order and window placement have distinct saved IDs. `WindowManager` owns focus, input, tabs and transfers. `OsWindow` supplies shared chrome and `Desktop/Windows/` contains the individual applications.
- `Hud/` draws the status readout, compact toolbar, vitals and world overlays. Security is cosmetic. Keep farm security at 1.0, town highsec, caves lowsec and Skull Cavern at −1.0 by floor 100. Preserve the cyan/green/yellow/orange/red/purple progression. Check mine area before interpreting depth, especially for the quarry level 77377.
- `UI/` supplies pixel-aligned text, icons, trees, tables, menus and form controls. Use the [grid contract](docs/grid-view.md) for new tables and the [Options controls](docs/options.md) for settings. Inventory values follow vanilla Price Catalogue eligibility and stack sale prices.
- `Movement/` owns route planning, target resolution, stroke sampling and queues. `Interactions/` owns item, shop and context actions. Keep probes side-effect free and revalidate live targets at dispatch.
- `Configuration/` holds serialized config and normalization. Mail records live in farmer modData. Preserve existing keys and the distinction between missing and deliberately empty lists. Follow [mail reward ownership](docs/mail.md) for attachment and unread-mail changes.

## Vanilla grounding

Before relying on decompiled code in a new session or after an installation change, run `./decompile.ps1` with PowerShell 7 against the active installation. Use `-GamePath` for a custom folder, `-IncludeSmapi` for event routing and `-Force` for a fresh decompilation. The helper checks installed assembly hashes, installs ILSpy locally as needed and keeps one file per type under `.artifacts/decompiled/`.

Search `stardew/` for game behavior, `game-data/` for schemas and `smapi/` for framework internals. Read the method and its callers. For rendering, check coordinate space, scaling, render target, SpriteBatch lifetime and sampler state. For input, verify hit boxes and the native action. Prefer public properties and narrow patches. Keep the full cache local and out of releases.

## Build and verification

- Use the game-provided assemblies and the references supplied by ModBuildConfig. Keep dependencies small. Use `./build.ps1` after source or tooling changes, and keep project and manifest versions in sync for releases.
- Use focused headless checks for logic and SMAPI logs and loaded-save checks for runtime behavior. Distinguish a successful build from visual verification.
- Leave game lifetime and save loading to the user unless asked. Deploy after normal exit and preserve `config.json`.
- Keep commits and pushes user-directed.
