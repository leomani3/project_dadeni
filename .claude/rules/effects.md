---
paths:
  - "Assets/_GameAssets/Scripts/Effects/**"
  - "Assets/_GameAssets/Scripts/Cards/TriggeredEffects.cs"
  - "Assets/_GameAssets/Scripts/Cards/CardText.cs"
  - "Assets/_GameAssets/Scripts/Cards/Actions/ApplyEffectCardAction.cs"
  - "Assets/_GameAssets/Scripts/Core/Cards/Trigger*"
  - "Assets/_GameAssets/Scripts/Core/Cards/NumberModifiers.cs"
  - "Assets/_GameAssets/Scripts/Cards/CardOutcomePreview.cs"
  - "Assets/_GameAssets/Resources/Effects/**"
---

### Effects (`Resources/Effects/`, `EffectConfig`)
**One `EffectConfig` asset per effect is the only place that holds its name, icon, text and rule.** The library is the folder `Assets/_GameAssets/Resources/Effects`: dropping an asset there is enough. Never copy an effect's name or icon anywhere else.

**The effect says what it does, the card says how much, when it starts and how long it lasts.** Cards only use `ApplyEffectCardAction`: effect, `amount`, `delayInTurns` (0 = now, 1 = next turn), `duration` (`WholeCombat`, `Turns` counting the turn it starts in, `UntilNextTurnStart`), `maxActivations` (0 = no limit), `staysOnTargetCell`. An upgrade changes the amount or the timing. A different rule, or two independent numbers, needs another effect.

**An effect is a list of behaviours** (`EffectBehaviours.cs`), so a new effect needs no code:
- `ReactToEventBehaviour`: a `CardTrigger` plus steps, the actions applied with the unit that has the effect as caster. A step that scales has its number multiplied by the amount (`CardAction.CreateMultiplied`), so write 1 to get exactly the amount. Write steps as `Self` or a group preset, since the effect zone belongs to the card. An action used in a scaling step overrides `MultiplyAmount`.
- `ModifyNumberBehaviour`: changes damage dealt, damage taken or block gained, by adding or by a percent, times the amount or not, for Attacks only or not. **Additions apply before percents** (`NumberModifiers` in Core).
- `LoseAmountBehaviour`: loses 1 each turn. `OwnerTurnEnd` skips the end of the turn it was applied in when that is the owner's turn, so a debuff on oneself is not wasted; `OwnerTurnEndIncludingCurrent` does not. The number of such an effect is its duration, so **the card's duration is ignored** and hidden.
- `NegateDebuffsBehaviour`: blocks the next debuff and loses 1 (no shipped effect uses it yet).
- `PreventMovementBehaviour`: no movement points while active, pushes and pulls still work (Rooted).
- `PreserveOpponentsEffectBehaviour`: while a living unit has it, its opponents stop losing one given effect each turn (Rot Aura).
- `GrowBodyBehaviour`: scales the unit's model with the amount (Bloating).

`m_usesAmount` off = the unit has it or not. `m_isSpelledOut` (only with a single reaction) = a card applying it to its caster writes the whole rule, otherwise "You gain 2 Strength this turn". Other effects need an authored description.

**`EffectModule` on each unit owns its applications** and is the only place that changes numbers: `ModifyDamageDealt` / `ModifyDamageTaken` / `ModifyBlockGained` read the total amount of each active effect, and their static versions take any such totals, which is what `UnitOutcomePreview` uses. `TriggerSubscription` (Core) decides when each application starts, listens and ends. `TriggeredEffects` only turns events into queued activations. Turn start: applications begin, reactions are queued with their amounts captured, then amounts are lost. Turn end: reactions resolve, applications end, then amounts are lost. **`OwnerDeath` reactions** are captured before the dead unit's effects are cleared, then applied from the cell where it died after `CombatManager.DeathReactionDelay`; `CardOutcomePreview` previews them, chains included. `RemoveAllOwnedBy` must stay after that capture.

**Applications of one effect add up**, so 2 Strength this turn plus 1 for the combat gives 3, then 1, and reactions activate once with the sum. Reactions stay apart only when their zone, fixed cell or `CardResolution` differ. The amount is captured when applied, so upgrading the card later changes nothing.

**Every effect is visible on its owner**: one badge per effect with its total, and a separate dimmed one per start turn while it has not started. Spelled-out and waiting effects use `TriggeredEffectDisplay.prefab`. Hovering the unit lists them as tooltips: a spelled-out or waiting effect is titled with the card's name when all its applications come from the same card, any other with the effect's name. A temporary one says what is left (`TriggerWording.GetRemainingLine`). `CardText` builds the text of both cards and these tooltips, joining consecutive actions that share a `DescriptionPrefix` ("Next turn, A and B").

Icons live in `S_M_T/Textures/TriggeredEffects` and `StatusEffects`; they follow `Docs/IconStyle.md`. Energized uses the Action Points badge. The names Bulwark, Energized and Onslaught are still placeholders.
