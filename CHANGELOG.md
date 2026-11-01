# Changelog

## 1.0.3

- Add per-chest sort profiles saved per world, with Reset this chest to clear an override.
- Add shared Stack on Sort for player and chest inventories, including merging movable stacks into pinned player stacks.
- Allow Restock to fill pinned stacks and add a shared preference to prioritize pinned stacks.
- Keep stack pins character-specific and slot-based; preserve protected inventory slots during sorting and transfers.
- Gate successful sort and transfer diagnostics behind General.DebugLogging.
- Align inventory controls and close advanced panes with their inventory UI.

## 1.0.2

- Fix item tooltips not showing. Filter focus no longer uses Jötunn `BlockInput` (that made the game think a text dialog was open), and hidden slots no longer disable tooltip components.

## 1.0.1

- Item locate is now the single `locate` command (`locate Resin`, `locate` for the held item, `locate clear`). `find` / `finditem` are removed so they do not shadow vanilla `find`.

## 1.0.0

- Filter the open chest with a live search box. Occupied slots that do not match are hidden; empty slots stay usable. Matching supports `*` wildcards and substrings on localized names, tokens, and prefabs. Filter is visual-only and clears when the chest closes.
- Clear Filter restores the full chest view.
- Sort merges compatible stacks, then orders by type, name, and quality. Click again to reverse. Requires chest ownership; skipped while dragging an item.
- `find` / `finditem` glow nearby eligible chests that contain an item (`find Resin`, `find` for the held item, `find clear`). Not registered when Nearby Crafting Forked is loaded; use its `nearby` / `locate` instead.
