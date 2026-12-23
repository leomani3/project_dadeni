# Enemy AI

Design of how enemies decide, announce and carry out their actions in combat. It replaces the September draft ("AI Decision Architecture").

## Goal

Enemies are not trying to play well. They are trying to be **interesting to play against**: the player must be able to **read** them, then beat them with positioning and cards.

Two failures to avoid:

- **Dofus-style guesswork.** If the player cannot know what an enemy will do, block becomes a gamble and outsmarting the enemy is impossible.
- **Intents that never happen.** On a grid, a thousand things can invalidate an intent (moving out of range, breaking line of sight, pushing, pulling, summoning in the way). If invalidating is free, enemies never get to act and the threat is fake.

## The promise

**An intent never changes unless the player changes the board, and the player sees the change before committing.**

Every invalidation goes through one rule: the enemy's plan is recomputed on the board as the player would leave it, and drawn live while the player aims a move or a card. Nothing happens out of nowhere.

## Block is the default, avoiding costs something

- **Block always works** and costs a card.
- **Walking out of reach is possible but expensive.** Enemy reach (movement points + range) is generous, so escaping one enemy takes most of the player's movement, which is also needed to get into range for attacks.
- **Denying an attack with a card is the satisfying answer**: push, root, stun, a summon blocking line of sight, pulling one enemy into another's path.
- **Several enemies cover each other.** Safe cells exist but are few, and the forecast shows them.

Starting target to validate in playtests: on a good turn, the player cancels about half the incoming damage with position and cards, and blocks the rest.

## Intent kinds: each says how to stop it

| Kind | Example | What stops it |
|---|---|---|
| **Unstoppable** | Curse, "lose 5 HP", a debuff | Block, kill, stun |
| **Pursuit** | A brute charging | Push away, root, body-block, kill |
| **Line** | An archer's shot | Break line of sight, stand inside its minimum range |
| **Zone** | Marked cells | Step out (the one kind where movement is the intended answer) |
| **Support** | A shaman's heal or ward | Kill it first, move its ally out of reach |

Mixing kinds in one fight is what makes it hard: dodging the zone may step into the archer's line, pushing the brute spends the card that would have blocked the curse.

## How an enemy acts

### Timing

- Intents are **announced together at the start of the player's turn**, once every enemy has finished acting. Turn 1 intents appear at the start of the first player turn, **not during placement**.
- Since placement is blind, an enemy's first intent should not be one of its most dangerous (approach, setup, buff).
- Enemies act in a **fixed, displayed order**, because they block each other's paths and lines.
- A boss phase change or any pattern switch only takes effect at the next announcement.

### Free movement

Movement is not a card. Every unit, player and enemies, can move and act in any order as many times as its resources allow. An enemy still declares **one intent per turn** (bosses may show two), so the player has one thing to read per enemy.

### What is locked at announcement

- **The ability.** It never changes, except to its own fallback (below).
- **The target unit**, drawn as an arrow. The enemy does not silently switch targets. An enemy with an explicit trait ("attacks the nearest unit") is the exception, and its tooltip says so.
- **The cells**, for zone attacks only. The caster stays rooted, and the cells are hit whatever happens, allies included. A zone attacker with no cell in reach marks nothing: it walks toward its target with its ability's movement rule and uses its fallback.

Movement is resolved **when the enemy acts**, on the board as it is then.

### Movement rules

Each ability names one rule. It is chosen to be explainable in one sentence, which is also the test of a good enemy: if its behaviour cannot be said in one sentence, redesign it.

- **Approach**: among the cells it can act from, the one it reaches in the fewest steps. An ability used on itself works from anywhere, so the enemy walks as close as it can to its nearest opponent. **Every ability of a melee enemy uses this rule, buffs included**, so it always closes the gap.
- **Keep distance**: among the cells it can act from, the farthest from its target, then fewest steps.
- **Avoid opponents**: among the cells it can act from, the farthest from the nearest opponent, then fewest steps.
- **Stay**: does not move.

An ability may also **retreat after acting**: with the movement points left, it moves to the reachable cell farthest from its opponents.

Before any of these, an enemy prefers a cell outside the cells another enemy has marked and not yet hit, so it never walks into a bombardment when it has a choice. It still stands in one when no other cell lets it act.

Every tie ends on a fixed order of cells, so the result is deterministic: the forecast and the real turn always agree.

**Where an enemy will walk is hidden by default.** Some characters place traps, and seeing every path would make choosing trap cells trivial. `CombatManager.m_revealsEnemyMovement` (off) draws the paths, for a relic or similar to turn on.

### When it cannot act: the fallback

If no reachable cell lets the enemy use its ability, it **still moves toward its target** with all its movement points, then uses its **fallback ability** instead (gain block, gain Strength, take aim...). The switch is shown live by the forecast while the player hovers the move that causes it.

Conditions on fallbacks:

1. The enemy advances either way, so kiting never gains distance for free.
2. The fallback costs the player about as much as the damage dodged, otherwise kiting is free. Prefer effects that last or come back (Strength, a stronger next attack, a debuff on the player), with limits on stacking.
3. A fallback must never be better for the player than being hit. Compare its value with the attack it replaces when tuning.

The intent tooltip does not write the fallback up front: the live forecast already gives the information.

The pattern advances whether the ability or its fallback was used, but **after a turn spent on a fallback, abilities the enemy uses on itself are skipped**: an enemy that could only buff last turn always threatens something next.

## The live forecast

This is the feature the rest relies on.

- The same planner computes the forecast and drives the real turn. They must never disagree.
- Enemies are simulated **in order** on one board: earlier movements change later paths and lines, a unit an earlier enemy kills is gone for the later ones, block spent against one enemy is gone against the next, and a unit an enemy pushes or pulls is where it lands for the later ones. Hovering an enemy that would move the player shows the player's ghost on the landing cell.
- **Always visible**: each enemy's intent icon and number (damage after Strength, Weak, Vulnerable...) and the cells of locked zone attacks.
- **The player's health bar never previews the incoming damage.** The intents must be readable enough for the player to add it up.
- **Hovering an enemy** outlines in green the cells it can walk to, exactly like the player's own movement (never which one it will pick), and in red every cell its attack can reach this turn, movement included. Cells in range it has no line to are darkened with an X. An enemy that already marked its cells shows that zone in red instead of its whole reach. None of this, nor the unit's tooltips, shows while a card is hovered, dragged or aimed: the unit only gets its outline.
- **Hovering the player** shows the arrow of every enemy that would hit or affect them where they stand, and stripes the cells those hit.
- **Hovering a move cell** replays the forecast with the player on that cell: intents switch to fallbacks live, and the cells hit by every enemy that would reach the player there are striped in red, like marked attacks.
- **The intent states facts only, and no more than needed.** Only attacks and blocks show a number. The tooltip is one sentence: "Intends to attack you for 6 damage.", "Intends to attack you for 4 damage and pull you.", "Intends to give 8 block.", "Intends to buff.", "Intends to debuff you." A buff never says which one, nor on whom. When the forecast switches to the fallback, the fallback is shown exactly as if it were the intent. The turn order is not shown. A unit's tooltips are docked at the right edge of the screen instead of beside the unit, so they never cover the board.
- **Aiming a card** (push, pull, summon, kill) should replay the forecast on the board the card would leave. This needs the outcome preview to move and remove units, which is planned but not built yet.

## Choosing the next ability

Each ability has a weight, and the next one is drawn at random by weight on a dedicated `RunRandom` channel, so a seed replays the same fight. The weight depends on the distance to the player, on what already affects them, and on the last turns: an ability can have a cooldown, a first turn, or be forced after a number of turns.

**Diminishing returns.** Each ability has a coefficient from 0 to 1: how much less an ally wants to announce the same thing on the same target. At 0 everybody can do it, at 1 almost nobody repeats it. Some randomness always remains. For marked cells, the coefficient is the chance to aim somewhere else than the cells already marked.

An older pattern, cycled or drawn without repeating, still exists for enemies outside the families.

## Enemy abilities are not cards

A card models a player's choice: cost, exhaust, upgrade, piles. Enemies need intent data instead: target, movement rule, fallback, icon. So an `EnemyAbility` shares everything below the card (zones, line of sight, `CardAction`s, effects, cast style, projectiles) through a common base with `CardConfig`, without cost, piles or upgrades. Every new card effect works for enemies for free, except those where the player picks cards. "Add a Wound to the player's deck" stays possible.

## Families and fights

A fight uses one family of six monsters: 2 easy, 2 medium, 1 hard, 1 elite. Easy fights mix easy and medium monsters, normal fights can add the hard one, elite fights are the elite and companions of its family. The first fights of a run are easy. Each monster then rolls a level from 1 to 3, high ones being rare, which multiplies its health and damage.

The models are placeholders, shared by monsters of the same rank. The elite uses the model of the hard monster, larger.

### Hunters (`Family_Reapers`)

| Monster | Model | Health / MP | Behaviour in one sentence |
|---|---|---|---|
| **Tracker** (easy) | Gloom | 18 / 3 | Marks you from afar, and its next shot hurts much more. |
| **Prowler** (easy) | Gloom | 20 / 4 | Pounces, harder for each cell it ran, then backs away. |
| **Harpooner** (medium) | Wraith | 30 / 3 | Far away it mostly hooks you 3 cells closer, near you it mostly strikes. |
| **Trapper** (medium) | Wraith | 28 / 3 | Places up to 2 visible traps that root, between you and the edge, and hits a rooted target twice as hard. |
| **Huntsman** (hard) | Grim Reaper | 45 / 2 | Gains 2 Strength each turn you are 3 cells away or more. |
| **Master Huntsman** (elite) | Grim Reaper, larger | 90 / 2 | Every 2 or 3 turns, hits you if you are outside a circle at the centre, smaller each time. |

### Plague bearers (`Family_Snakes`)

| Monster | Model | Health / MP | Behaviour in one sentence |
|---|---|---|---|
| **Spitter** (easy) | Snakelet | 16 / 3 | Poisons marked cells and leaves a toxic puddle on them. |
| **Crawler** (easy) | Snakelet | 20 / 4 | Bites and poisons, and leaves a puddle where it dies. |
| **Plaguebearer** (medium) | Snake | 32 / 3 | Shuffles Miasmas into your deck: unplayable, they poison you if you keep them in hand. The more you have, the less it adds. |
| **Bloated** (medium) | Snake | 30 / 3 | Swells each turn and explodes when it dies, hurting and poisoning every unit around it. |
| **Alchemist** (hard) | Snake Naga | 42 / 2 | Poisons you, then attacks harder for each Poison you have. |
| **Putrid Mother** (elite) | Snake Naga, larger | 85 / 2 | Every 2 turns poisons part of the arena. While it lives, your Poison never decreases. |

**Rooted** units cannot move for one turn but can be pushed and pulled. Rooting them again adds nothing.

The abilities live in `Assets/_GameAssets/Objects/Enemy Abilities/`, the families in `Assets/_GameAssets/Objects/Enemy Families/`. All numbers are first guesses to tune in play.

## Not covered yet

- Forecast while aiming a card (needs push/pull and a board-moving preview).
- Push and Pull card actions. They become some of the strongest cards in this system.
- Turn-start effects of enemies (poison killing an enemy before it acts) and triggered reactions are not simulated by the forecast.
- Tackle (leaving a cell next to an enemy costs extra movement), kept in reserve if kiting proves too strong.
- Boss phases, choosing among several groups in a room, and gold that follows the risk taken.
