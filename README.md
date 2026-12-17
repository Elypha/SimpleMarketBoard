# SimpleMarketBoard

A compact market board plugin for Final Fantasy XIV (Dalamud) using [Universalis](https://universalis.app/).

## Features

- **Compact, customisable UI** with draggable table columns, fixed split ratios, font size tuning, and padding offsets.
- **Region, data centre (DC), and world menu** covering all regions, with favourites at the top and a separate default scope and target lock.
- **Search history and cache** split by `(item, target, HQ-only)` so switching targets never mixes results. LClick a search history entry to open its last result without fetching again.
- **Flexible triggers** - hover + hotkey (default `Tab`) or automatic hover with an optional delay, plus hotkeys for showing or hiding the window and jumping between the top and bottom of the world updated list.
- **Dual HQ filter** - local HQ filter or HQ-only requests to Universalis.
- **Extra cues** - highlights HQ rows and prices at or above NPC vendor price, shows sale velocity (hover for details), and lists how many hours ago each world was updated.

## Commands

- `/smb` (or `/mb`) - toggle the main window.
- `/smb config` (or `/smb c`) - toggle the configuration window.

## Usage

### Searching

- **Hotkey mode** (default): hover an item and press the search hotkey. Pressing it without hovering an item can also hide the main window.
- **Hover mode**: turn off the search hotkey in settings to search automatically when hovering an item (with an optional delay).
- **Clipboard**: `Ctrl+LClick` the item icon (or use its context menu) to search by exact item name or numeric item ID.

### Targets and default scope

- The target menu and default scope follow your **current world** (or a fixed world set in `Settings > Markets`).
- **Default scope** (`Region`, `DataCentre`, or `World`) defaults to `Region`, matching World Visit across logical DCs in the same region. Market boards are still per world.
- Picking a target from the target menu **locks** it across zone changes and restarts. Click `Reset` beside the target menu to reset to default scope.
- `LClick` a region or DC to pick it directly, hover to see its nested DCs and worlds, and `RClick` any entry to add or remove it as a favourite.

### Buttons

Left panel:
- **Item icon**: `LClick` to copy name, `Ctrl+LClick` to search from clipboard.
- **Refresh**: fetch the current item again with the active target and HQ-only setting (skips cache).
- **HQ**: `LClick` for local HQ filter (orange), `Ctrl+LClick` for HQ-only request (blue).
- **Reset** (beside the target menu): reset to default scope.

Right panel:
- **List**: show or hide search history (gives the remaining space to the world updated list when hidden).
- **Bin**: `LClick` to remove the current item from search history, `Ctrl+LClick` to clear search history and cache.
- **Cog**: open settings.

## Notes on v1.13.0.0

- Default scope is now your **region** instead of a single logical DC, since World Visit now covers logical DCs in the same region.
- Logical DCs are read properly again after patches 7.57/7.58.
- Previous `AdditionalTargets` move to `FavouriteTargets`. Because older configs cannot tell an auto-filled default apart from a manual choice, upgrading resets the active target to follow the new default scope (`Region`).
- Tables now use `ImGui.BeginTable` with draggable column widths and a unified set of layout settings. Older `Position Offset` values are replaced by the new defaults.

## Feedback

- **Discord**: Official Dalamud Server > `plugin-help-forum` > `Simple Market Board`
- **GitHub Issues**: [Elypha/SimpleMarketBoard](https://github.com/Elypha/SimpleMarketBoard/issues)

## Acknowledgement

Inspired by [MarketBoardPlugin](https://github.com/fmauNeko/MarketBoardPlugin), [PriceCheck](https://github.com/kalilistic/PriceCheck), and [SimpleTweaksPlugin](https://github.com/ottercorp/SimpleTweaksPlugin).
