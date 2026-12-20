---
paths:
  - "Assets/Team Square/Stat System/**"
---

### Stat system (`Team Square/Stat System/`, namespace `Stats`)
`StatManager` owns every `Stat`, across two independent axes:
- **Entity axis** — keyed by `EntityType` (a `[Flags]` enum), seeded at `Awake` from `EntityStatDefinition` assets.
- **Source axis** — keyed by any `ScriptableObject` (card, ability, item), each holding a `Stat[MAX_STEPS, MAX_APPLICATIONS]` grid addressed by `(step, application)`. This is the generalized form of the source project's ability stats; nothing in the framework names a concrete source type.

Each axis has a **definition** tier (persistent, what meta-progression modifies) and an **instance** tier (per spawned GameObject). Instance stats subscribe to their definition `Stat.OnValueChanged`, so a definition upgrade propagates live to everything already spawned. `EntityStatModule` registers/unregisters the entity automatically; `UnregisterInstance` unsubscribes both axes — skipping it leaks into the definition's event.

`StatModifier` carries either an `entityType` or a `statSource` + `step`/`application`; the single-argument `AddDefinitionModifier(mod)` / `RemoveDefinitionModifier(mod)` route to the right axis. An entity-axis modifier applies to *every flag* in the mask via `EntityTypeExtensions.GetFlags()`.

`Stat` caches lazily and computes `flat * (1 + addedPercent / 100) * multiplier` — **`ModifierType.Percentage` values are whole percents (25 = +25%)**, not fractions. Modifiers with a non-null `id` are *replaced* rather than stacked; `AddModifier` stores a `Copy()`.

`StatType` uses explicit numbering with gaps, because its values are serialized inside `EntityStatDefinition` assets and modifiers — add entries, never renumber.
