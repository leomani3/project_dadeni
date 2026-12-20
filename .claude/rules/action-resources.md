---
paths:
  - "Assets/_GameAssets/Scripts/ActionResources/**"
  - "Assets/_GameAssets/Scripts/Entities/EntityCombatMoverModule.cs"
  - "Assets/_GameAssets/Scripts/UI/CombatCanvas.cs"
  - "Assets/_GameAssets/Scripts/Cards/Actions/GainActionResourceCardAction.cs"
  - "Assets/_GameAssets/Objects/Action Resources/**"
---

### Action resources (`_GameAssets/Scripts/ActionResources/`)
**AP, MP and every character-specific resource are one concept: an `ActionResourceConfig` asset** (`Objects/Action Resources/`: `ActionPoints`, `MovementPoints`, `Arrows`). It carries the display data (name, short name, colour, and its badge: a face and a back sprite, where the number sits, and how the back layer moves; see `Docs/IconStyle.md`) and the rules: the max is **always a stat** (`m_maxStat`, read from the entity's stats at combat start and every turn start, so meta-progression and modifiers raise it like any other stat), whether combat starts full, whether it refills at turn start, and how much is gained at turn end (never above the max). **Whether cards and effects can give more than the max is set per resource** (`m_canExceedMax`: on for AP and MP, off for Arrows, which do not refill and would stockpile across turns). A turn-start refill sets the resource back to its max. Arrows read `StatType.MaxArrows` (3 on `Player_StatDefinition`), start full, do not refill, and gain 1 per turn end. A new resource therefore also needs its own `StatType` entry and a base value on the stat definition of every entity that has it.

`EntityActionResourceModule` holds the list of resources an entity has (`Player.prefab`: AP + MP; `Player_Ranger.prefab` overrides it to add Arrows; `Enemy.prefab`: MP) and owns their pools: `CanAfford` / `TrySpend` / `Gain`, `OnResourceChanged(resource, remaining, max)`. Asking for a resource the entity does not have throws, except `CanAfford`, which just says no. `EntityCombatMoverModule` spends its `m_movementResource` (MP) per step and refunds a cancelled path.

Cards name their cost resource per variant (`m_costResource` / `m_costResourceUpgraded`), and `GainActionResourceCardAction` gives any resource. **`ResourceBadge` is the only thing that draws a badge**: on the card's cost (`Card._costBadge`) and in `ActionResourceLabel`. **The back layer moves only in `ActionResourceLabel`**, the combat panel showing the amount and the max, and only while some is left: moving badges anywhere else, cards included, make too much noise. `CombatCanvas` spawns one `ActionResourceLabel.prefab` (badge with the remaining amount, then the max) per resource of the player into `ResourcePanel`, so a new character resource needs only its asset with its two badge sprites, an accent word with its icon (see `accent-words`) and an entry in that character's prefab list — no UI or code work. A rejected card shakes the label of the resource it lacked.
