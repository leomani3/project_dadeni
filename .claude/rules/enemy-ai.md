---
paths:
  - "Assets/_GameAssets/Scripts/Enemies/**"
  - "Assets/_GameAssets/Scripts/Core/EnemyAI/**"
  - "Assets/_GameAssets/Scripts/Entities/Enemy.cs"
  - "Assets/_GameAssets/Objects/Enemy Abilities/**"
  - "Assets/_GameAssets/Prefabs/Entities/Enemy*"
  - "Assets/Tests/Dadeni.Core.Tests/Enemy*"
  - "Docs/EnemyAI.md"
---

### Enemy AI (`Docs/EnemyAI.md`, `Scripts/Enemies/`, `Core/EnemyAI/`)

**The design is in `Docs/EnemyAI.md`; read it before changing behaviour.** Intents are announced at the start of the player's turn (never during placement). An intent locks the **ability and the target unit** (and the cells, for `MarkedCells` abilities). Movement is resolved only when the enemy acts. An enemy that cannot act still advances, then uses its ability's fallback.

- `EnemyAbility` (`Objects/Enemy Abilities/`) is a `PlayableConfig` like `CardConfig`, so it reuses zones, `CardAction`s, `CardExecutor`, `PlayCardAction` (with `_isFromDeck` false) and `CardOutcomePreview`. It adds target mode, `EnemyMovementRule`, retreat, fallback and intent icon. The icon says the kind of action, never the exact one: every attack uses `Icon_Damage`, block uses `Icon_Shield`, buffs use `Intent_Buff` and debuffs `Intent_Debuff`.
- `EnemyIntentModule` (on `Enemy_Snakelet` and every variant) holds the pattern (`Cycle` / `RandomNoRepeat` on `RandomChannel.EnemyIntent`), the current intent and its HUD widget and tooltip. **Every enemy prefab needs one.**
- `EnemyPlanner` (Core, tested in `EnemyPlannerTests`) is the only place that decides where an enemy moves and whether it can act, on a `TacticalBoard`. `EnemyDirector` (owned by `CombatManager`) uses the same call for the live forecast, every frame of the player turn (the player's hovered move cell included), and for execution, so the forecast cannot drift from what happens. Enemies are forecast in order on one board, carrying `UnitOutcomePreview`s, so kills and block chain across enemies.
- **Paths stay hidden** unless `CombatManager.m_revealsEnemyMovement` is on. Hovering an enemy shows its movement range (`EnemyPlanner.CollectReachableCells`) and attack range (`EnemyPlanner.CollectThreatenedCells`), or its locked zone, and planning avoids the cells other pending enemies have marked (`EnemyPlanRequest.AvoidedCells`).
- Archetypes are variants of `Enemy_Snakelet`, each on its own Meshtint model, material and animation set (see Art style), with their own `EntityType` and stat definition (registered on `StatManager.prefab`). Prefab, `EntityType`, stat definition, material and animation set all carry the name of the model.
- **A fight is one `EnemyFamily`** (`Objects/Enemy Families/`, a list of enemy prefabs; list one twice to spawn two): `Family_Reapers` (Gloom, Wraith, Grim Reaper) and `Family_Snakes` (Snakelet, Snake, Snake Naga). `EnemyFamily.PickRandom` draws one on `RandomChannel.Encounter`, in `CombatSandbox.BuildEnemyPrefabs` for the sandbox and in `EntityGroup.Awake` for a run, so the group seen in the room is the one fought. `Enemy_Flame` is in no family and does not spawn.
