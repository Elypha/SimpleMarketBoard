# SimpleMarketBoard

A compact market board plugin powered by Universalis.

Hover an item and press your search hotkey (default `Tab`) to check current listings, recent sales, and when each world was last updated. Open settings with `/smb c` or the cog above.

## Searching

- **Hotkey mode** (default): hover an item and press the search hotkey. Pressing it without hovering an item can also hide the main window.
- **Hover mode**: turn off the search hotkey under **General** to search automatically when hovering an item, with an optional hover delay.
- **Clipboard**: `Ctrl+LClick` the item icon, or use its context menu, to search by exact item name or numeric item ID.

## Targets and default scope

The target menu and default scope follow your **current world**, or a fixed world set under **Markets**.

- **Default scope** (`Region`, `DataCentre`, or `World`) defaults to `Region`, matching World Visit across logical DCs in the same region. Market boards are still per world.
- Picking a target from the target menu **locks** it across zone changes and restarts. Click `Reset` beside the target menu to reset to default scope.
- `LClick` a region or DC to pick it directly, hover to see its nested DCs and worlds, and `RClick` any entry to add or remove it as a favourite.

## Buttons

Left panel:

- **Item icon**: `LClick` to copy name, `Ctrl+LClick` to search from clipboard.
- **Refresh**: fetch the current item again with the active target and HQ-only setting, skipping the cache.
- **HQ**: `LClick` for local HQ filter (orange), `Ctrl+LClick` for HQ-only request (blue).
- **Reset**: reset to default scope.

Right panel:

- **List**: show or hide search history, giving the remaining height to the world updated list when hidden.
- **Bin**: `LClick` to remove the current item from search history, `Ctrl+LClick` to clear search history and cache.
- **Cog**: open settings.

## Localised item names

If you also use **BilingualTooltips**, you can display item names in another language under **General > Language**. It is **Off** by default.

Only the main window title and search history entries are replaced. Hover a localised name to see the original client name when they differ. Chat output, toasts, copy actions, and clipboard search stay in your client language.

> Turning this on asks BilingualTooltips for that language's item names. If a required resource package is missing or out of date, BilingualTooltips may open its **Resources** tab.

## Cache and layout

- Search history and cache entries are keyed by `(item, target, HQ-only)`, so switching targets never mixes results. `LClick` a search history entry to open its last result without fetching again.
- Sale velocity shows as a whole number. Hover it for NQ and HQ details, total units for sale, and the last fetch time.
- Drag table column borders in the main window to resize them (saved by ImGui). Adjust split ratios, font sizes, and pixel density offsets under **UI**.
