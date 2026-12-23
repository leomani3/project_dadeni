---
paths:
  - "Assets/_GameAssets/Scripts/Traps/**"
  - "Assets/_GameAssets/Scripts/Core/Grid/TrapMap.cs"
  - "Assets/_GameAssets/Scripts/Cards/Actions/PlaceTrapCardAction.cs"
  - "Assets/_GameAssets/Prefabs/Traps/**"
  - "Assets/_GameAssets/Scripts/Cards/Actions/PlacePuddleCardAction.cs"
---

### Traps (`_GameAssets/Scripts/Traps/`)
**A trap card is any card with a `PlaceTrapCardAction`**, whose nested actions are what the trap does. The card's target zone says where it can be placed, and **its effect zone is both the cells that trigger the trap and the cells it hits**. The text never says "Place a trap": the action has the prefix "Trap: ", an accent word whose tooltip explains the rule, followed by the effects.

- `TrapMap` (Core, tested) knows which traps cover each cell. **Trap zones may overlap; only the center of a trap is closed to other traps.** A trap covers its zone minus obstacles and holes. The targeted cell must be free of units, obstacles and trap centers. A unit reaching a shared cell triggers every trap on it, in the order they were placed, each from where the previous one left the unit. Hovering a shared cell shows the tooltip of each of its traps.
- `CombatTraps`, owned by `CombatManager.Traps`, places, triggers, hovers and removes them. `Trap` is the prefab's component: model, badges, tooltip. The tooltip is the card's description without "Trap: ".

**Rules**
- **An enemy trap only triggers for its opponents** (`Trap.IsTriggeredBy`) and is drawn in orange (`EnemyTrapZoneHighlight`).
- Any unit triggers a trap of the player, the player included, by walking onto a covered cell or by being pushed or pulled onto one. **A pushed or pulled unit stops on the first trap cell it reaches**, and takes no collision damage for the cells left. A unit already standing there when the trap is placed does not.
- It works once. It leaves the map at the first trigger, then `TriggeredEffects.QueueTrap` applies it like any triggered effect: never in the middle of a card, after the slide of a pushed unit, with `IsAttack` false and the owner's current stats.
- It hits every unit in its zone, plus the unit that triggered it.
- **A push or pull trap moves units away from or toward its own center** (`CardActionContext.IsTrap`), never relative to its owner. A unit on the center is not moved. So these traps always have a cross effect zone of reach 1 (`{x: 0, y: 2}`), never a single cell: units reach an arm first and are sent along it. The unit can land on another trap, which triggers in turn.
- A walking unit waits for the trap to resolve, then goes on. It stops if it died, was moved, or its next cell got occupied, and gets its unused movement points back unless it died. A dead unit's queued actions are dropped (`EntityActionQueueModule`).
- A trap disappears when its owner dies and at the end of the fight.

**Preview**: a push, pull, recoil or dash previewed by `CardOutcomePreview` triggers the traps on its way. `DisplaceCardAction.Preview` calls `TriggerGroundUnder` for each unit it moved, and once the card's own actions are done each trap is previewed in turn, on the same units and board, at the positions they end up in. Trap chains are followed to the end, so the ghost stands on the final cell. Units the card does not touch but the trap hits get an outcome too. A trap triggers once per preview, never if its owner is killed first.

**Not covered yet**: enemy planning and movement previews ignore traps, so enemies walk into them. An enemy moved by a trap during its turn stops walking, then still tries its declared action from where it landed, which fails if the target is out of reach. Player paths do not avoid them either. Traps have no sound.

**Puddles** (`CombatPuddles.cs`, `PlacePuddleCardAction`): cells that apply an effect to the opponents of whoever left them, when they enter the cell or end their turn on it. One per cell, a new one replaces it. They last a number of player turns, outlive their owner, and are only a highlight (`PuddleHighlight`) with a tooltip. Placing one under a unit does nothing at once.

**Look**: one low square spiked frame that follows the edge of the targeted cell and leaves its middle free for the badges (`BearTrap.obj`, two copies of one arm and the hinges), a violet `TrapZoneHighlight` around all its cells, and up to three badges (icon and amount) facing the camera, always at the same size (the scale of the `Badges` object, set so that three fit in a cell). They sit nearer to the camera than the frame so its spikes never cut them. Badges come from `CardBadgeIcons`, which compact cards use too, so a new action gets its icon there once. An action without an icon only shows in the tooltip. The jaws close with a tween to `m_leftJawClosedRotation` and `m_rightJawClosedRotation`.
