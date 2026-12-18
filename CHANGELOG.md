# Changelog

## v1.13.0.0 - Rework (2026-12-18)
<!-- announce: SimpleMarketBoard is being updated again. Please check the changelog for a few settings that changed. -->

Hi everyone, it has been a while. I am back to maintaining SimpleMarketBoard again. If you are still using this plugin and find it useful, I am really happy about that.

With the region and data centre changes in patches 7.57 and 7.58, picking a logical data centre stopped working properly. While looking into it, I also noticed quite a few old, rough designs left from when I first made the plugin, so I decided to tidy them up together in this update.

### Things to check after updating

- **Default market and active target**: The default scope is now your whole **region** instead of a single data centre, and it follows the world you are currently on rather than your home world. Your selected target will reset once to follow this new default. If you prefer a single data centre or world, change it under **Markets**, or pick one from the target menu to lock it.
- **Layout offsets**: Old layout offset values could not be carried over and have been reset to the new defaults. If you customised them before, drag the column borders directly in the main window to resize tables, and re-adjust padding or spacing under **UI**.
- **Hover delay**: This now only takes effect when the search hotkey is turned off.

(Your previous extra targets are kept automatically as favourites, so you do not need to re-add them.)

### Other changes

If you are in a hurry, feel free to skip this part. You will notice most of these while using the plugin.

- Data centres show up and work properly again after the 7.57/7.58 region changes.
- The target menu is now grouped by region, data centre and world across all regions, with favourites pinned at the top (`RClick` to add or remove). Picking a target locks it until you click **Reset**.
- Tables are now resizable by dragging column borders (widths are saved), and table heights stay fixed when switching markets so the window does not jump around.
- The old stats button now shows or hides search history.
- Added main window font size options and a unified set of padding and spacing offsets under **UI**.
- Sale velocity shows as a whole number (hover for NQ/HQ details, total units for sale and last fetch time), and ages of 24 hours or more show in days.
- Settings are now split into **General**, **Markets**, **Data** and **UI**. `RClick` any modified setting to reset it to default.
- Cache and search history are now separated by target and HQ-only mode so switching does not mix up results. `LClick` a history entry to reopen it without fetching again.
- Clipboard search now accepts a numeric item ID as well as an exact item name.
- Added a hotkey to jump between the top and bottom of the world updated list, and stopped `Tab` from being swallowed when there is nothing to search or hide.
- If you also use **BilingualTooltips**, you can now show localised item names under **General > Language** (off by default). Only the main window title and search history are replaced, and hovering shows the original name.
- Added this **Help** window (`/smb help` and `/smb changelog`), and fixed several older bugs with stuck loading indicators, chat/toast messages and failed requests.

## v1.12.0.0 (2026-06-21)

- Fix the North America Universalis route.
- Generalise world selection into market targets (regions, DCs and worlds) and migrate target settings.

## v1.11.0.1 (2026-05-01)

- Update to API 15.
- Add Chinese client compatibility.

## v1.11.0.0 (2025-12-19)

- Update to API 14.
- Default the chat output channel to Debug.

## v1.10.1.0 (2025-11-16)

- Fix settings not saving properly.

## v1.10.0.1 (2025-08-11)

- Fix a minor memory leak.

## v1.10.0.0 (2025-08-11)

- Update to API 13.

## v1.9.5.3 (2025-03-30)

- Fix the player's world not being available on login.
- Fix the home world override option.

## v1.9.5.2 (2025-03-30)

- Improve player world caching and lookup.

## v1.9.5.1 (2025-03-28)

- Update to API 12.

## v1.9.5.0 (2024-11-18)

- Update to API 11.

## v1.9.3.0 (2024-09-22)

- Fix the hotkey for opening the main window.

## v1.9.2.0 (2024-09-22)

- Improve sorting and deduplication in the world menu.

## v1.9.1.0 (2024-09-22)

- Fix background search.

## v1.9.0.0 (2024-09-21)

- Add more options for world selection.
- Fix missing icons.

## v1.8.0.0 (2024-09-18)

- Add custom theme support.
- Add a button size offset setting.
- Add configurable extra worlds, DCs and regions to the target menu.

## v1.7.0.0 (2024-09-15)

- Add right-alignment for numbers.
- Move the manual and changelog to the repository.

## v1.6.1.0 (2024-07-13)

- Update to API 10.

## v1.6.0.0 (2024-06-10)

- Add a loose keybinding option so hotkeys still trigger while holding other keys.

## v1.5.1.0 (2024-03-18)

- Fix table height layout and a price calculation bug.

## v1.5.0.0 (2024-03-18)

- Add an option to choose which price is printed to chat and toasts.

## v1.4.0.0 - Clipboard search (2024-03-15)

- Rename the main command to `/smb` and `/smb c` (or `/smb config`). `/mb` stays as an alias.
- Add clipboard search from the item icon.
- Avoid duplicate lookups on the same item.

## v1.3.1.0 (2024-02-22)

- Adjust the default main window size.

## v1.3.0.0 - Request options (2024-02-22)

- Add settings for how many listings and history entries to request from Universalis.
- Add an option to request HQ listings only.
- Add a changelog window linked from settings.

## v1.2.0.2 (2024-02-16)

- Switch font handling to Dalamud's `FontAtlas`.

## v1.2.0.0 - Theme and window hotkey (2024-02-05)

- Bundle a default theme for better compatibility.
- Add a hotkey to open and close the main window.
- Add an option to customise table column width.

## v1.1.0.0 (2024-02-03)

- Highlight prices at or above NPC vendor price in red.
- Add a loading indicator and API error handling.
- Refine configuration and async loading.

## v1.0.0.0 (2024-02-02)

- Initial release. Compact market board lookup powered by Universalis.
