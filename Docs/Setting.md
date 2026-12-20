# Setting: The Cauldron of Rebirth

**Status: candidate, not decided.** This is one possible setting for the game, kept for reference. Do not use it for names, writing or art unless the setting is confirmed. Within the document, sections marked **Locked** were the parts considered settled for this candidate; sections marked **Ideas** are options to pick from.

## Premise (Locked)

The game is named after the **Pair Dadeni**, the cauldron of rebirth from the Welsh *Mabinogi* (the tale of Branwen): a cauldron that brings back anyone thrown in dead, strong and obedient, but unable to speak.

Two kingdoms of a misty Celtic archipelago went to war over it. To end the war, a prince threw himself into the cauldron alive and burst it from the inside. The war ended and the shards scattered across the isles.

A generation later, the shards are waking. Each one raises the dead around it as silent soldiers, and the shards are slowly drifting back together. The closer they get, the more the dead remember how to fight.

## The evil (Locked)

- **The cauldron itself** wants to be whole again. It has no voice and no plan, only a pull.
- **The Mute King** is the prince who broke it. He has been dead inside the cauldron's power since the war and returns when it is whole. He is not cruel: he is a hunger wearing a crown. He is the final boss.
- **The silent dead** are everyone the shards have raised. They never speak; that silence is their defining trait in art, sound and writing.

## The heroes (Locked)

The heroes were killed and raised by a shard like everyone else, but came back with their voice and their will. The silent dead call them **the Speaking**. Nobody knows why it happened to them, and that mystery is a thread the story can pay off.

- They are the only people who can approach a shard without being enslaved by it.
- Their goal is to reach the place where the shards converge and destroy the cauldron for good, before the Mute King returns.

## Death and the run loop (Locked)

When a hero dies, they dissolve and are drawn back to the nearest shard, which reforms them. This is why runs restart: the roguelike loop is part of the story, not outside it.

Each rebirth costs the hero a little of themselves. That cost is the hook for meta-progression and can be shown as a slowly changing appearance or lost memories.

## Acts (Ideas)

1. **The Barrow Coast.** Grey cliffs, burial mounds, fishing villages full of the returned dead. Enemies: drowned fishermen and barrow skeletons. Boss: **the Cairn-Wife**, a giant stitched together from a whole graveyard.
2. **The Burning Hall.** The ruined fortress where the war ended, still smouldering a generation later. Enemies: the silent army in formation. Boss: **the Two Kings Who Did Not Die**, the rival kings fused together in the cauldron.
3. **The Pool of the Cauldron.** A black lake where the shards are pulling together around half-built iron walls. Boss: **the Mute King**.

Optional: the cauldron came from **Annwn**, the Welsh Otherworld. Act 3 can show it through a few fae elites and moonlit touches. Keep this to accents: quadruped and fae enemies are expensive to produce (see Production).

## Hub (Ideas)

A ring of standing stones around the first shard the heroes found. New NPCs are other Speaking who joined the cause, each bringing an upgrade or a service.

## Mechanics the setting suggests (Ideas)

- **Shards as relics.** Each shard grants power but draws the Mute King closer: the more you carry, the more often elites appear.
- **Raise.** An effect: an enemy killed while it has it fights for the player for one turn.
- **Silence.** A status that stops a unit from using its strongest card or its intent.
- **Memories as cards.** Card names and flavour are moments from the heroes' past lives.

## Tone and palette (Locked)

Mythic and mournful, like a Welsh lament. Not grimdark, not jokey.

- Environment: grey-green mist, cold slate, wet black rock, low and desaturated.
- The only warm light is **shard-light**: bronze and amber. In story terms the warm pool of light under every unit (`UnitLight`) is the faint shard-light that animates them all, heroes included.
- Units stay brighter and outlined, as the art style requires (see `.claude/rules/art-style.md`).

## Production (Locked)

This setting was picked because it is the cheapest to produce with Tripo (3D) and ChatGPT (2D):

- **Every enemy is humanoid.** Silent soldiers, drowned fishermen and bosses all fit the Humanoid rig, so they reuse `AnimSet_Humanoid_Default` through retargeting, the way `Player_Ranger_Ravenswatch` does. The skeleton enemies are already the cauldron's dead. Bosses are humanoids with extra parts (bones, cairn stones, a second body fused on), not new rigs.
- **Environments are organic**: rocks, standing stones, cairns, mounds, dead trees, mist. Tripo handles these well, and the outline and dark palette hide its mesh flaws. Avoid relying on clean modular architecture; the Burning Hall should read as ruins, not interiors.
- **Avoid quadrupeds and thin ornate shapes** (hounds, horses, antlers, thorn crowns) unless the cost is accepted for a specific elite or boss.
- The shard is one prop with an emissive bronze material.

Card illustrations keep their own style, set in `Docs/CardIllustrationStyle.md`. The setting only decides their subjects.

### Concept image style block

Paste this first in a ChatGPT conversation when generating concept images for the setting, so every image shares one look:

```
For every image in this conversation, use this art direction:
Dark painted-ink style for a tactical roguelike deckbuilder. Hand-painted textures with visible brush strokes, ink linework and edge hatching, subtle paper grain over the whole image. The environment is muted, desaturated and dark (grey-green mist, cold slate, wet black rock, near-black shadows). Characters and enemies are brighter, more saturated and have a thin dark outline so they always stand out from the ground. Each character stands in a small, soft, warm bronze pool of light on the ground around them; the light touches the ground and nearby props, not the character. Stepped toon shading. Low-poly 3D look, chunky readable silhouettes, stylized proportions. Strong vignette, gentle bloom on light sources. No text, no UI, no logos.
```
