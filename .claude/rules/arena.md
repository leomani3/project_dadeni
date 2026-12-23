---
paths:
  - "Assets/_GameAssets/Scripts/Grid/**"
  - "Assets/_GameAssets/Scripts/Core/Grid/**"
  - "Assets/_GameAssets/Scripts/Editor/ArenaEditorWindow.*"
  - "Assets/_GameAssets/Objects/Arenas/**"
  - "Assets/_GameAssets/Prefabs/Grid/**"
---

### Arena layouts and the Arena Editor

**The arena is data.** `ArenaLayout` (`_GameAssets/Scripts/Grid/ArenaLayout.cs`) is a ScriptableObject holding a `cellSize`, an `areaSize` in world units and one `{ coordinate, CellType }` entry per cell — a coordinate absent from the list is *no cell*, a hole in the arena. It implements `IGridTopology`, so `GridPathfinder` and `GridLineOfSight` can run straight against a layout asset in a test, with no scene and no `GameObject`. Shipped layouts live in `Assets/_GameAssets/Objects/Arenas/`; `Arena_Default.asset` is the 9x9 arena the game ships with.

**`ArenaGrid` builds its cells from that asset and nothing else.** `Build()` clears `CellsRoot`, instantiates one `Cell.prefab` per entry at `coordinate * cellSize`, applies the `CellType`, and only then does the coordinate indexing, neighbour wiring and continuity check. `m_layout` and `m_cellPrefab` are `[Required]`: there is no hand-placed-cell path and no spacing measurement any more, so a missing layout throws rather than silently producing an empty grid. Changing `cellSize` on the asset is the one knob for arena scale.

**Each spawned cell is scaled by `cellSize / m_cellPrefabFootprint`, so tiles always touch.** `Cell.prefab` is authored one unit across, which is what `m_cellPrefabFootprint` records; spacing cells at `cellSize` without scaling them is what used to leave a `cellSize - 1` gap between every tile. Change that field only if the prefab's art stops being one unit wide. If you ever want visible grout between tiles, shrink the `Model` child inside `Cell.prefab` rather than breaking the scale relationship here — the cell's footprint has to stay equal to `cellSize` or the collider no longer matches the coordinate it answers for.

**Tile colours are set on `ArenaGrid`, never on the materials.** `ApplyTileTones` derives the light tile, dark tile and obstacle colours from `m_tileBaseColor` and `m_tileToneContrast`, and writes them into the `_BaseColor` of `ArenaTileLight`, `ArenaTileDark` and `ArenaObstacle`. In the editor `Build()` runs it on every play, so a `_BaseColor` edited by hand is overwritten. CombatScene overrides `m_tileBaseColor` on its `Arena` instance; that is the value the game shows.

At runtime the old children are **detached before `Destroy`**, because `Destroy` only takes effect at end of frame and the `GetComponentsInChildren` that follows in the same call would otherwise see both generations and report every coordinate as a duplicate. In the editor the same method uses `DestroyImmediate` and `PrefabUtility.InstantiatePrefab`, so the cells stay real prefab instances.

`ArenaGrid` carries a `RebuildFromLayout` Odin button. Open `Arena.prefab`, press it, and the prefab's `_Cells` are regenerated from the asset — that is how the arena stays visible in the scene view while remaining data-driven.

**`Deckbuilder/Arena Editor`** (`_GameAssets/Scripts/Editor/ArenaEditorWindow.cs`) is the authoring tool: a standalone `EditorWindow` that needs no scene open. It draws the lattice with **the game camera's own projection** — yaw 45, pitch 55, so a cell is `1/sin(55)` = 1.22 times wider than it is tall — which means what you paint is framed exactly as the camera will frame it, not as a generic 2:1 isometric grid. CombatScene now uses pitch 45, so the window's lattice no longer matches the combat shot exactly. Left mouse paints, right mouse erases, middle or Alt drag pans, the wheel zooms about the cursor, and the number keys pick a brush, all on the left of the keyboard: `1` erases and `2..n+1` are the `CellType` values, so nothing is bound to `0`. There is no hover highlight — the footer reports the coordinate under the cursor instead.

The brush palette is generated from `Enum.GetValues(typeof(CellType))` and `GetCellColor` falls back to a hue derived from the enum value, so **adding a `CellType` needs no edit to the window** — the brush, its hotkey and a colour appear on their own. Every edit goes through `Undo.RecordObject`, so Ctrl+Z works, **Ctrl+S saves the layout asset** (same as the toolbar's Save, with a notification), and the footer warns while either side has no spawn cell.

**The arena is sized in world units, and that size is the arena's boundary.** `m_areaSize` lives on the layout asset, not in the window, because it defines the arena rather than the view. **It is a rectangle aligned with the screen, not with the grid**: `x` is its width along the camera's right (the grid's `x - z` diagonal) and `y` its depth along the camera's ground forward (the `x + z` diagonal), both centred on cell (0, 0), so the corners left empty by a grid-aligned square are paintable. A cell belongs to the area when it fits inside the rectangle entirely: `GetAreaDiagonalReach()` is the largest `|x - z|` and `|x + z|` allowed, `floor(size / (cellSize * √2) - 1)` per axis with an epsilon, `IsInsideArea` tests that, and `GetAreaCoordinates()` lists every cell of the area — the single source of truth for what exists. The window draws the lattice **only on those cells**, outlines the rectangle itself, and refuses to paint outside; `IsInsideArea` gates both the hover readout and `PaintHovered`. A side of `n * cellSize * √2` fits exactly `n` cells along that diagonal (`Arena_Default` is 13 cells of 1.5, hence 27.58).

Editing the Width/Depth fields is a `DelayedFloatField`, so it applies on Enter rather than on every keystroke, and it immediately crops cells that fall outside the new rectangle — the data can never contradict the drawn grid. `Fill area` fills every cell of the area, **keeping the type of each cell that already falls inside**, so changing `cellSize` and pressing it re-grids the same physical footprint with obstacles and spawns intact. Because the rectangle is always centred on the origin, a layout's cells are centred too; a hand-made layout that is not will be cropped the first time the area changes. New layouts default to `Assets/_GameAssets/Objects/Arenas`, beside `Arena_Default`.

### Cell highlights

**Shape and colour each say one thing. Keep this language when adding a highlight**:

| Meaning | Look | Style asset |
|---|---|---|
| Where a unit can walk, player or enemy alike | Green outline around the whole zone, light tint | `MovementRange` (one asset for both), `PlacementCell` |
| Where a card can be aimed | Blue outline, light tint | `TargetZone` |
| In range without line of sight | Darkened cell with an X, outside the outline | `TargetZoneBlocked`, `EnemyOutOfSight` |
| What the card will hit | Gold cells, with crests of light circling the edge and motes rising off it | `EffectZone` |
| What an enemy will hit | Red striped cells. **Stripes mean certain danger and nothing else** | `EnemyTelegraph` |
| What a hovered enemy could reach | Red outline, light tint | `EnemyThreat` |
| Which cells trigger a trap | Violet outline around the trap's cells, very light tint, drawn below everything else | `TrapZone` |
| Cell under the cursor | Bone corner brackets, never while a card is being aimed | `HoveredCell` |
| Which unit attacks which cell, player or enemy alike | Painted chevron arrow from the unit to the target cell: white when the player hits no enemy, red when the player hits one or an enemy attacks. Blue chevrons flow in toward the player when they target themselves | `TargetingArrow` (UI, not a highlight) |

- Zones are outlined as one shape: `CellHighlightMeshBuilder` tells `CellHighlight.shader` which of a cell's eight neighbours are outside the zone, and the shader draws the edge from that. The same mesh carries the effect zone's animated wall (`m_wallHeight` above 0): each edge of the zone is traced as one closed loop, so the crests run around it without a seam. **It must read as moving energy, neither fire nor a still gradient** (both were rejected), and every colour is on the style asset, so it can later follow the type of action. It also carries the path arrow (`Path` mode).
- **Two tints never stack**: `CellHighlightSource.Set(cells, outlineOnlyCells)` keeps cells in the outline without filling them. `EnemyDirector` uses it so the movement zone sits inside the red reach outline untinted by it.
- The player's own movement zone is hidden while an enemy is inspected (`CombatManager.IsInspectingEnemy`), since both are the same green.
- Marked attacks and the attacks forecast to hit the player on the hovered move cell share one source (`EnemyDirector.RefreshDangerHighlight`).
- `m_order` sets both the draw order and the height above the tiles.

**No highlight is ever drawn on an obstacle cell**, because the tile would glow under the obstacle's model. `CellHighlightSource.Set` drops obstacle cells, so every highlight (hover, ranges, zones, telegraphs) follows the rule and callers pass their cells unfiltered. This is visual only: the zones used to resolve cards and enemy attacks still contain those cells.
