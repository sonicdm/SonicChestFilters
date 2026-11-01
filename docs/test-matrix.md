# Sonic Chest Filters publish test matrix

Manual checks before a `v*` tag. Everyday edits stop at `.\build.ps1` and ScriptEngine deploy.
Procedures stay the same across versions. Copy this section forward for a new version and reset results to `pending`.

## How to run

1. `.\build.ps1` then `..\tools\dev.ps1 deploy` (ScriptEngine). F9 reload after each fix.
2. Work the checks below in order. Use ValheimMCP for log/console/render rows while you play.
3. Logs: `C:\Users\Allan\AppData\Roaming\com.kesomannen.gale\valheim\profiles\Default\BepInEx\LogOutput.log` and `ValheimConsole.log`.
4. After ScriptEngine passes: `..\tools\dev.ps1 deploy -Plugins`, restart Valheim, re-check S01–S03.
5. Mark results `pass` / `fail`. Tag only when every result under the version heading is `pass`.

## Procedures

### S01 — BepInEx load line
**Rule:** Plugin loads for this version.
1. Deploy and enter a world.
2. Check logs for `Sonic Chest Filters`.
3. **Pass:** load line for this version.
4. **Fail:** missing load or immediate exception.

### S02 — No exception in Gale logs
**Rule:** Clean log for this mod after the session.
1. Search Gale logs for SonicChestFilters / exceptions.
2. **Pass:** no exception from this mod.
3. **Fail:** any exception from this mod.

### S03 — Config applies
**Rule:** BepInEx config still drives behavior.
1. Change a filter/UI related setting and save.
2. **Pass:** observed effect (reload if needed).
3. **Fail:** no effect.

### R01 — Filter focus without BlockInput spoof
**Rule:** Filter focus uses Player.TakeInput prefix (not GUIManager.BlockInput).
1. Open chest filters UI. Focus the filter field. Hover an inventory item for tooltip.
2. **Pass:** typing works in the filter; item tooltips still appear (BlockInput spoof not hiding them).
3. **Fail:** tooltips vanish for the whole panel session due to BlockInput.

### R02 — Localized UI strings
**Rule:** UI strings are Jötunn localization tokens (`$sonic_chestfilters_*`).
1. Open the panel with English (and another language if available).
2. **Pass:** strings resolve from tokens; no raw `$sonic_chestfilters_*` left visible when localized.
3. **Fail:** missing tokens show as raw keys unexpectedly, or hardcoded-only English GameObjects without tokens.

### R03 — Locate command ownership
**Rule:** `locate` is registered with Jötunn CommandManager unless NearbyCraftingForked GUID is present.
1. With NearbyCraftingForked **absent**, run `locate` / list_commands.
2. With NearbyCraftingForked **present**, confirm this mod does not double-register destructively.
3. **Pass:** locate works without NCF; with NCF present, no conflicting double handler crash.
4. **Fail:** missing command when alone, or crash when both mods load.

### R04 — Chest filter behavior smoke
**Rule:** Core chest filter UI affects which items are shown/accepted per product design.
1. Open a chest. Set a filter that excludes an item in the chest.
2. **Pass:** UI reflects the filter; excluded items behave as designed for deposit/view.
3. **Fail:** filter UI does nothing.

### R05 — Player sorting and pinned slots
**Rule:** Player sorting leaves protected slots in place and Stack on Sort can merge into a pinned stack.
1. Pin a backpack slot, sort with Stack on Sort enabled, and include a compatible unpinned partial stack.
2. **Pass:** the pinned stack is filled first and stays in its slot; equipment, hotbar, and extra protected slots stay unchanged.
3. **Fail:** a pinned item moves, is ignored as a merge target, or protected inventory changes.

### R06 — Per-chest, per-world sort profiles
**Rule:** Each chest keeps its own sort fields in the current world; reset clears its override.
1. Choose different fields on two chests and reopen each. Reset one chest.
2. **Pass:** both choices persist independently; reset returns only that chest to Category → Name → None.
3. **Fail:** profiles leak between chests/worlds or reset changes another chest.

### R07 — Restock pinned targets and preference
**Rule:** Restock can fill pinned stacks, with pinned-first preference controlled by `[Sorting] PreferPinnedStacks`.
1. Restock matching items from an open chest into a pinned partial stack. Toggle the preference and repeat with competing targets.
2. **Pass:** pinned stacks accept items without moving slots; preference changes target priority for both Restock and Stack on Sort.
3. **Fail:** pinned stacks cannot be filled or the preference has no effect.

## 1.0.2

| ID | Check | Result | Notes |
| --- | --- | --- | --- |
| S01 | BepInEx load line | pending | |
| S02 | No exception in Gale logs | pending | |
| S03 | Config applies | pending | |
| R01 | Filter focus without BlockInput spoof | pending | |
| R02 | Localized UI strings | pending | |
| R03 | Locate command ownership | pending | |
| R04 | Chest filter behavior smoke | pending | |

## 1.0.3

| ID | Check | Result | Notes |
| --- | --- | --- | --- |
| S01 | BepInEx load line | pass | User confirmed the full in-game test pass; current build load checked in live log. |
| S02 | No exception in Gale logs | pass | User confirmed the full in-game test pass; live log check showed no new mod exception. |
| S03 | Config applies | pass | Config reload observed; user confirmed behavior. |
| R01 | Filter focus without BlockInput spoof | pass | User confirmed the full in-game test pass. |
| R02 | Localized UI strings | pass | User confirmed the full in-game test pass; no raw localization tokens reported. |
| R03 | Locate command ownership | pass | User confirmed the full in-game test pass with the NCF compatibility path. |
| R04 | Chest filter behavior smoke | pass | User confirmed the full in-game test pass. |
| R05 | Player sorting and pinned slots | pass | User confirmed the full in-game test pass. |
| R06 | Per-chest, per-world sort profiles | pass | User confirmed independent profiles and reset behavior. |
| R07 | Restock pinned targets and preference | pass | User confirmed Restock and pinned stacking behavior. |
