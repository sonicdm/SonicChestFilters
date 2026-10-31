# Sonic Chest Filters

Valheim BepInEx mod for chest filter controls on nearby containers.

## Identity

| | |
| --- | --- |
| Author | SonicDM |
| Plugin name | `Sonic Chest Filters` |
| Plugin GUID | `com.sonicdm.valheim.sonicchestfilters` |
| Assembly | `SonicChestFilters.dll` |
| Version | `1.0.2` |
| Config file | `BepInEx/config/com.sonicdm.valheim.sonicchestfilters.cfg` |

## Features

- **Filter:** a live Jötunn Valheim-styled text box on the open chest. Occupied slots that do not match the query are hidden; empty slots stay usable for deposits. Matching uses `*` wildcards and substring search on localized names, tokens, and prefabs.
- **Clear Filter:** shows every slot again and clears the box.
- **Sort:** separate Sort and Options controls for player and chest inventories. Options persist independently and support up to three sort fields, ascending/descending order, and optional chest stack merging. Requires chest ownership; does not sort while an item is being dragged.
- **Sort fields:** category, localized name, subtype/skill, quality, weight, stack count, maximum stack, armor, food-first grouping, derived food focus, and food health, stamina, eitr, duration, or regeneration. Food focus groups foods by their strongest health/stamina/eitr stat; ties are grouped as balanced.
- **Quick Stack:** deposits safe, stackable backpack items across eligible nearby chests, in nearest-first order. A chest must already contain a compatible stack for that item; Quick Stack fills its matching stacks and then uses empty slots in that same chest for the remainder. Items without a matching stack stay in the backpack. Hotbar, equipped, protected, favorited, and pinned player items are skipped. Receiving chests glow briefly.
- **Restock:** tops up matching partial stacks in the safe backpack area from the currently open chest. Items must already have a stack in the backpack; hotbar, equipped, and protected extra slots are skipped.
- **Pins:** click the small pin in an item’s upper-left corner to keep that item in its current slot during sorting. Pinned player items are also skipped by Quick Stack and Restock. Per-character pin lists are saved under `BepInEx/config/SonicChestFilters/Pins` and survive ScriptEngine reloads.
- **Find items:** console/chat command `locate` glows nearby eligible chests (same matching rules as the filter). Examples: `locate Resin`, `locate` (held item), `locate clear`.

When **Nearby Crafting Forked** is installed, this mod’s `locate` command is not registered. Use NCF’s `nearby` / `locate` instead. Filter and Sort still work.

Filter is visual-only and resets when the chest is closed. Sort writes the new layout into the container inventory.

## Configuration

The configuration file is generated at:

```text
BepInEx/config/com.sonicdm.valheim.sonicchestfilters.cfg
```

Settings can also be changed through a compatible mod-config interface (for example Official BepInEx Configuration Manager).

Config groups:

- `[General]` Enabled, AutoReloadConfig, DebugLogging
- `[Containers]` range and eligibility used by item locate
- `[UI]` EnableFilterBox, EnableSortButton
- `[Chest Sorting]` Primary, Secondary, Descending, MergeStacks
- `[Player Sorting]` Primary, Secondary, Descending
- `[Item Locate]` Enabled, MaxHighlights, DurationSeconds, GlowColor (`Enabled` is ignored while Nearby Crafting Forked is loaded)

## Installation

### Mod manager (r2modman / Thunderstore)

1. Install **Jötunn** (and BepInExPack) then **Sonic Chest Filters**, or import the local package into the profile.
2. Launch once so the config file is created.

Recommended r2modman plugin layout (same pattern as other managed mods):

```text
BepInEx/plugins/SonicDM-SonicChestFilters/
  SonicChestFilters.dll
  manifest.json
  README.md
  CHANGELOG.md
  icon.png
```

### Manual

1. Install BepInExPack for Valheim.
2. Place `SonicChestFilters.dll` in `BepInEx/plugins/` (or a subfolder as above).

## Credits

- Author: **SonicDM**

## Build (developers)

Build against a local folder of Valheim / BepInEx managed DLLs. Pass that folder with `-LibDir` (do not commit those refs).

```powershell
.\build.ps1 -LibDir "path\to\ValheimRefs"
.\build.ps1 -LibDir "path\to\ValheimRefs" -Package
.\package.ps1 -LibDir "path\to\ValheimRefs"
.\package.ps1 -SkipBuild
```

`package.ps1` builds a Thunderstore-compatible zip under `dist/` per [Thunderstore package docs](https://thunderstore.io/package/create/docs/):

- `manifest.json`, `README.md`, `icon.png` (256×256), optional `CHANGELOG.md`, and `SonicChestFilters.dll` at the **zip root**
- Validates manifest fields, UTF-8 readme, and icon dimensions before packing

## Release (developers)

1. Bump `PluginVersion`, csproj `<Version>`, and `manifest.json` `version_number` together.
2. Add a `## X.Y.Z` section to `CHANGELOG.md`.
3. Run `docs/test-matrix.md` in-game (ScriptEngine + ValheimMCP) and mark every check `pass`.
4. Tag with `.\release.ps1` (validates matrix, packages, pushes `vX.Y.Z`).

`publish.yml` on the tag re-verifies build/tests/matrix, uploads Hexium and Thunderstore, and writes the GitHub Release notes from `CHANGELOG.md`.
