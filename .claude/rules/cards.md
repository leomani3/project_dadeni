---
paths:
  - "Assets/_GameAssets/Scripts/Cards/**"
  - "Assets/_GameAssets/Scripts/Core/Cards/**"
  - "Assets/_GameAssets/Scripts/Effects/**"
  - "Assets/_GameAssets/Scripts/Enemies/EnemyAbility.cs"
  - "Assets/_GameAssets/Scripts/Actions/PlayCardAction.cs"
  - "Assets/_GameAssets/Scripts/UI/CardChoiceView.cs"
  - "Assets/_GameAssets/Scripts/UI/CombatDeckView.cs"
---

### Cards and piles (`_GameAssets/Scripts/Cards/`)
`CardConfig` (SO) is the design data: `CardType` (Attack/Skill/Power), `CardRarity` (Starter/Common/Uncommon/Rare, in `Dadeni.Core`), and a base and an upgraded block each holding cost, exhaust flag, target/effect `ZoneDefinition`, line of sight and a `[SerializeReference] List<CardAction>`, read through `GetX(bool upgraded)`. The asset splits cleanly into **rules** (cost/exhaust/zones/LOS/actions) and **presentation** (`m_illustration...`, `m_castStyle`); keep that split, because the rules half is meant to be machine-readable.

`CardInstance` is one physical card (config + upgraded state); everything at runtime — piles, execution, views — holds instances, so two copies of Attack stay distinguishable. The run's deck lives on the player as `PlayerDeckModule` (starting entries serialized on `Player.prefab`, rebuilt on `OnInitialize`). `CardPile` is an ordered list, index 0 = top, with add/take at top, bottom, any index or the first match of a predicate, plus `onCardAdded`/`onCardRemoved`/`onOrderChanged`. `CombatDeck` (serialized on `CombatManager`) owns the four combat piles: `StartCombat` shuffles the deck into Draw on `RandomChannel.Combat`, `TryDraw` reshuffles Discard into Draw when Draw is empty and sends overflow past the max hand size to Discard, `Play` moves a hand card to Exhaust or Discard. `CardPile` events carry the pile that fired them.

### Rarity
`CardConfig.m_rarity` is authored in the Card Editor's Rarity row. **Starter** marks the cards a character starts with; the other three are meant as reward tiers. **Each character owns its cards**: `CharacterConfig._startingDeck` (card, upgraded, copies) is the deck it starts with, `CharacterConfig._cardPool` is every card it can ever get. Card rewards draw from the pool and skip Starter cards, unweighted by the other rarities. The Ranger (archer) currently starts with a test deck for traps (Spring Trap x2, Grapnel Trap, Bear Trap, Shove x2, Concussive Shot, Tether Arrow x2, Undertow), and its pool holds every card of `Objects/Cards/` until its own set is designed: a new card is offered only once it is added to a pool. Starter and Common share one look, as in Slay the Spire. It is not written to `Cards.txt`.

The rarity colours the window ring and the title banner of `Card.prefab` (`Card._rarityLooks`: one ring colour and one banner colour per rarity, tinting greyscale sprites). The aiming form's window edge takes the ring colour, darkened by `_aimingWindowEdgeShade`. A new rarity needs an entry there, or `Card` throws.

### Card categories, powers and events
`CardConfig.m_type` is authored, not derived: **Attack** = the card deals damage (even if it also does something else), **Skill** = it does not, **Power** = it applies effects for the whole combat. **A power always exhausts, always targets its caster's own cell and never needs line of sight**: `CardConfig`'s getters force this and the inspector hides those fields. Otherwise it is played like any card.

Events queue activations, and they never run in the middle of a card: the queue resolves once the card's effects, projectiles included, have all applied. Turn start runs after `Entity.OnTurnStart` (block reset, resource refill), turn end before `Entity.OnTurnEnd` and before the hand is discarded. A dead unit loses its effects, so it never reacts to its own death.

- An activation already queued still applies if its effect then expires.
- A card never triggers the effects it applies itself, and `OwnerPlaysCard` activations apply after the played card's effects.
- The effect zone is the card's, centred on the owner's cell or on the cell the card was played on with `staysOnTargetCell`. The entities in it are read when the event happens.
- Values known only when the card is played go in `CardResolution`, which is copied into every activation.
- `IsAttack` is true only for the direct damage of a played Attack card, never for an effect.

A new event needs a `CardTrigger` entry (append, never renumber), its wording in `TriggerWording`, and a `Queue...` method on `TriggeredEffects` called where it happens. Code that walks a card's actions for display must also walk `CardAction.NestedActions`. Every action's description format must start with a letter and read as a clause, since it may follow such a prefix. In `Cards.txt`, a Power has no `exhausts`, `los` or `target` lines.

**An action's `targets`** is `EffectZone` (filtered by `targetTeams`), `Self`, or a preset reaching the whole arena whatever the zones: `AllEnemies`, `AllAllies` (caster included), `AllUnits`. Presets are relative to the caster's team and ignore `targetTeams`. `CardTargets` is the frozen snapshot of caster, zone entities and every living unit that `Affects`, execution and both previews share. A new `EntityCardAction` writes its preset text in `GetGroupDescriptionFormat`.

### Push and pull (`DisplaceCardAction`, `Core/Grid/GridDisplacement.cs`)
**One action moves units on the grid: `DisplaceCardAction`** (`kind` Push or Pull, `distance`, `untilBlocked`). It reads "Push 2" / "Pull 3", "Push all the way" with `untilBlocked`, and on `Self` "Recoil" (push) or "Dash" (pull). The four words are accent words. The Push tooltip only explains the collision damage and Pull has none, since the word is self-explanatory. The Push and Recoil tooltips write that damage as 3 by hand, so change them with `pushCollisionDamagePerCell`.

- **Direction**: away from (push) or toward (pull) the target cell, except for the unit standing on the target cell, which is moved from or toward the caster. A trap always uses its own center instead. So a single-target card pushes away from the caster and a zone card pushes away from the zone's centre. The move is always straight or diagonal: the delta's dominant axis, diagonal only when both axes are equal (`GetDominantDirection`), so a free-aim card picks the dominant direction.
- **What stops it**: a trap (see `traps`), a missing cell, an obstacle or a unit, and a diagonal step between two obstacles. A pull never passes its origin (it may end on an empty target cell).
- **Collision damage**: a push of a set distance that is stopped deals `GameConfig.gameSettings.pushCollisionDamagePerCell` per cell not travelled to the pushed unit, through `TakeDamage` (block and Vulnerable apply, Strength does not). Pulls and "all the way" never do, which is why "all the way" is a flag and not a large number.
- **Order**: several units moved by one action resolve on a `GridOccupancyOverlay`, pushes farthest from their origin first and pulls nearest first, so a line of units moves together. At runtime the whole action is planned on its first unit and stored in `CardResolution.Displacements`, then each unit plays its own result, so projectiles landing at different times cannot reorder it. Dead units are skipped and still block. Simplification: the plan ignores a per-target condition that would skip one of the units.
- `EntityCombatMoverModule.Displace` moves the occupancy at once and slides the model (ease-out, then a bump toward what stopped it); `PlayCardAction` waits for every slide before the card ends.
- **Preview**: it overrides `Preview` instead of `PreviewOn` so units resolve in that order on the preview's own `Board`. `UnitOutcomePreview` carries each unit's coordinate (`Displace`, `IsDisplaced`) and takes the collision damage, so the HUD shows it like any damage, and the HUD draws a ghost on the final cell (see `entity-hud`). `CardOutcomePreview` therefore needs the target cell; the enemy forecast passes its plan's cell but reads unit positions from the live grid, so enemy abilities with push or pull would preview from the wrong cells.

**An action can refuse a target cell** with `CardAction.CanTargetCell` (a trap needs a free cell that is not the center of another trap). `CardExecutor.CanTarget` checks it and the launch zone leaves refused cells out. Enemy planning does not read it.

### Cards that hurt the player
`CardConfig.m_isUnplayable` makes a card impossible to play: it shows "Unplayable" and no cost. `HeldAtTurnEndCardAction` applies its nested actions if the card is in the hand when the player's turn ends, and does nothing when played. Miasma uses both; it is in no card pool.

`DealScalingDamageCardAction` adds damage for each point of an effect on the target, which it can remove, and for each cell its caster walked this turn (`EntityCombatMoverModule.CellsTravelledThisTurn`).

### Conditions on cards (`Cards/Conditions/`)
**`ConditionalCardAction` is one `CardCondition` plus the actions it guards**, written on a card or an effect step like any action. Conditions: `BlockCondition`, `HealthCondition` (percent of max), `EffectCondition`, `OpponentDistanceCondition`, `ResourceCondition`, `KillCondition`, `PileCondition`, `CardsPlayedCondition`. Put one conditional inside another for "and".

- **It is never applied itself.** `CardStep.Expand` flattens it, and `CardExecutor` and `CardOutcomePreview` both ask `CardConditionResults`. Code that walks actions to apply them must do the same.
- **A condition is checked once, when its first action is reached**, so the block its first action gives does not cancel the second. Two separate conditionals are each checked, and their texts are never merged.
- Subject `Target` filters each unit. `Self`, card and cell actions then apply once if any unit of the effect zone meets it. `Caster` is all or nothing.
- **A dead unit only meets `KillCondition`**: to reward hitting a Vulnerable unit even on a kill, write the conditional before the damage.
- `CardsPlayedCondition` counts cards whose effects have ended this turn, so never the card being played.

A new unit condition subclasses `UnitCondition` and reads `UnitOutcomePreview`, which is also how living units are read during execution. One about the deck subclasses `DeckCondition`. Wording goes in `ConditionWording` (Core).

### Card manipulation
Card actions that act on the combat piles all resolve in `CardAction.ApplyToCards`, a coroutine, because they may wait for the player. `DrawCardsCardAction` and `AddCardsCardAction` select nothing; every other one derives from **`SelectCardsCardAction`** (pile + selection + count + type filter) and only says what happens to the selected cards: `MoveCards` (discard, exhaust, retrieve, put on top/bottom, shuffle in), `UpgradeCards`, `CopyCards`, `TransformCards`, `ChangeCardCost`, `RetainCards`. `lookedAtCount` limits a choice to the top cards of the draw pile and always shows them.

**Wording rule: if a card does not say "random", the player chooses** (top, bottom and all are spelled out too). Text and prompts come from `CardWording` in `Dadeni.Core`, built from the same `CardSelectionRule` that picks the cards. Never hand-write them.

- **Execution pauses on a choice**: `CardExecutor.ApplyOn...` are coroutines iterated without losing a frame when nothing waits. A card whose leading (release) actions need a choice asks before its cast animation. Other cards and powers wait for the current one, and `CombatManager.IsChoosingCards` locks all other input.
- A choice with nothing to decide (as many candidates as required, or none) resolves without a prompt.
- **A card being played is already in Discard/Exhaust but `CombatDeck.IsBeingPlayed` hides it** from selections and reshuffles until its effects end, so it never picks or draws itself.
- **Combat plays copies** of the run's cards, so upgrades, transforms and cost changes last for the fight only. Cost changes live in `CardInstance.CostModifiers`; `Cost` is the modified cost, `BaseCost` the authored one.
- Draws and cards sent to a full hand go to Discard. Filtered draws take the next match in the draw pile and reshuffle Discard only if it holds one.
- `CardActionContext.Resolution.LastSelectedCardCount` is what `drawsThatMany` reads.
- Change a card in a pile, then call `CombatDeck.NotifyCardChanged`: the hand view refreshes, and a card outside the hand is revealed mid-screen. New cards are revealed the same way.

`CardChoice<T>` (Core) holds the picks and their limits. Hand choices happen in the hand itself (`CombatDeckView`: click or number keys, picks move to a row above); pile choices open `CardChoiceView`, as a row when the cards fit in one and as a scrollable grid otherwise, with a button (Tab) to look at the board. Space or Enter confirms. The draw pile is shown sorted so its order stays hidden.
