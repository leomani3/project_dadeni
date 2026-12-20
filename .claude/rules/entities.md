---
paths:
  - "Assets/Team Square/Entity System/**"
  - "Assets/_GameAssets/Scripts/Entities/**"
  - "Assets/_GameAssets/Scripts/Characters/**"
  - "Assets/Team Square/FloatingText/**"
  - "Assets/_GameAssets/Prefabs/Entities/**"
---

### Entity system (`Team Square/Entity System/`)
`Entity` is the composition root: it holds the `EntityType`, discovers its `EntityModule` components and drives their lifecycle — `Initialize`/`OnInitialize` per module → `OnAllModuleInitialized` once all exist → `Cleanup` on despawn. Modules find each other through `Entity.TryGetModule<T>()` rather than direct references, and the module dictionary is keyed by every type in the inheritance chain, so `TryGetModule<EntityHealthModule>()` also finds a subclass.

`Entity` implements LeanPool's `IPoolable`: `OnSpawn` initializes modules and registers with `EntityManager`; `OnDespawn` cleans them up. `EntityManager` is the runtime registry (all entities, enemies, entity-by-collider) — nothing needs a scene search. The player is owned by `RunManager`, not the registry. `Entity.OnDestroy` unregisters too, because scene unloads destroy entities without despawning them.

Shipped modules: `EntityStatModule` (instance stats), `EntityHealthModule` (health/damage/death, MaxHealth read from the stats), `EntityTeamModule` (`Team.Player`/`Team.Enemy`, drives EntityManager bucketing), `EntitySpawnModule` (spawn animation + VFX window), `EntitySheenModule` (white emission flash on hit). **Every floating text over an entity goes through `EntityHUDModule.QueueFloatingText`** (damage, heal, block gained, status effect names): it releases one text per `_floatingTextInterval` and gives each the lowest free vertical slot (`_floatingTextSpacing` canvas units apart, held for the text's lifetime), so the texts from one card never overlap. Never call `FloatingTextManager.SpawnWorldText` directly for an entity. Game-specific reactions belong in listeners of `EntityHealthModule`'s events or in a subclass overriding `PlayDamageFeedback` / `Die`.
