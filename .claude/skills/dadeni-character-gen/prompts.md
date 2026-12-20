# Shipped Tripo prompts

These were used verbatim. Copy the closest one and change the character, silhouette features and colours, keeping the structure.

## Archer body (`Ranger_Ravenswatch`, face_limit 40000, texture_quality standard)

**Prompt:**

> Stylized hand-painted fantasy archer hero for a top-down tactical card game, full body, single character standing in a neutral A-pose with arms angled down and away from the body, legs slightly apart, empty hands, no weapon held. Chunky heroic proportions made to read from far above: slightly oversized head, broad shoulders, large gloved hands and big boots. Bold instantly readable silhouette: a deep pointed hood over the head with the face in shadow but a visible chin, a long tattered cape falling to the calves, a quiver full of arrows with bright red fletching strapped across the back, layered leather shoulder pad on one shoulder, leather bracers, a wide belt with pouches. Few large flat color blocks with strong value contrast: dark forest-green hood and cape, warm brown leather, cream linen tunic, small gold buckles. Painterly texture with broad brush strokes, no fine noise, matte materials, no baked lighting, no base or pedestal.

**Negative:** bow in hands, weapon in hands, T-pose with fingers spread, realistic photo materials, metallic shine, base, pedestal, ground plane, multiple characters, tiny detail clutter

## Bow prop (`Bow_Ravenswatch`, face_limit 20000, not rigged, exported at 1024)

**Prompt:**

> Stylized hand-painted fantasy longbow prop for a top-down tactical card game, a single wooden recurve longbow seen from the side, standing perfectly vertical, thick chunky limbs with a bold readable curved silhouette, warm brown wood with a dark leather-wrapped grip in the middle and small gold tips at both ends, a thin pale bowstring pulled straight between the tips. Few large flat color blocks, painterly broad brush strokes, matte, no baked lighting, no arrow, no base, no stand.

**Negative:** arrow, quiver, hand, character, base, stand, pedestal, metallic shine, realistic photo materials

## Skeleton enemy (`Skeleton_Ravenswatch`, face_limit 20000, pbr false)

**Prompt:**

> Stylized undead skeleton warrior game character, full body, standing in a strict T-pose with arms straight out to the sides and legs slightly apart, facing forward. Dark painted ink fantasy style like Ravenswatch: bold readable silhouette with exaggerated proportions, oversized skull with deep dark eye sockets and a faint ember glow, broad hunched shoulders, thin bony arms and legs, chunky simplified shapes with no tiny details. Wears a battered rusty iron pauldron on one shoulder, a torn dark crimson loincloth and tattered hood or cape scraps, leather straps across the ribcage. Bone is warm ivory with dark painted crevices, metal is dark rusted iron, cloth is deep desaturated red. Hand-painted flat texture with strong value contrast, no baked shadows, no weapon in hands, empty open hands.

**Negative:** weapon, sword, shield, base, pedestal, ground plane, realistic photo, noisy micro detail, A-pose

**Lesson (2026-12-18):** "thin bony arms and legs" was a mistake. At combat size the limbs are 3-4 px wide, the outline covers them, and the amber bone with Tripo's painted crease lines reads as speckle. A rework asks for thick chunky bones, pale ivory bone and no crevice shading.

## Chunky skeleton (`Skeleton_Chunky_Ravenswatch`, 2026-12-18, face_limit 20000, pbr false), replaces the skeleton above

**Prompt:**

> Stylized undead skeleton warrior game character for a top-down tactical card game, full body, single character standing in a strict T-pose with arms straight out to the sides and legs slightly apart, facing forward, empty open hands, no weapon held. Dark painted ink fantasy style like Ravenswatch, chunky cartoon proportions made to read from far above: very oversized round skull with deep dark eye sockets and a faint ember glow, broad hunched shoulders, thick chunky bones on the arms and legs (bones as thick as wrists of a strong man, never thin or spindly), simplified blocky ribcage, big bony hands and big bony feet. Bold simple silhouette: one large battered rusty iron pauldron on one shoulder, a torn dark crimson loincloth, a short tattered crimson cape scrap on the back. Only three flat colour blocks: pale ivory bone (light, almost white), dark rusted iron, deep desaturated crimson cloth. Hand-painted flat texture with broad brush strokes and strong value contrast between the colour blocks, matte, no fine noise or micro detail, no painted ambient occlusion or dark crevice lines, no baked lighting or shadows, no base or pedestal.

**Negative:** weapon, sword, shield, bow in hands, base, pedestal, ground plane, realistic photo materials, metallic shine, noisy micro detail, multiple characters, thin limbs, spindly bones, dark crevice lines, ambient occlusion, A-pose

Result: pale ivory bone, two pauldrons instead of one, arms slightly bent rather than a strict T-pose (the bind-pose fix handled it). It needed the same bind-pose fix as the others, and its auto-mapping missed `Left Thumb Distal` (`mixamorig:LeftHandThumb3`), added by hand. Being pale, its material uses `_AlbedoTint` 1.1 and `_Desaturate` 0.3: the archetypes' 1.4 turned the bone yellow.

**Rig failure (2026-12-18):** Tripo's auto-rig put this model's arm bones 7-8 cm outside the arm mesh (about 3x the limb radius; healthy rigs stay under 0.6x) and its finger bones behind the wrist, so the forearms smeared and the hands broke apart in every clip. Re-rigging is deterministic: task `01a28ae4-bae6-7c55-87de-9f5e3ece7b6c` returned identical weights on all 13,431 vertices. Repairing the weights in Unity only removed the worst spikes, because the joints were in the wrong place. The fix is to export the unrigged model (export `01a28af5-61d3-78cd-8295-9ee6c0aa8ac5`, `fbx_preset` mixamo) and rig it with Mixamo's auto-rigger, placing the markers by hand. Check every new rig by measuring, per limb bone, how far the centroid of the vertices it drives sits from the bone line compared with the limb radius.

## Ids (for recovery or re-export)

| Asset | Text task | Model | Rigged model | Export |
|---|---|---|---|---|
| Skeleton | `01a28123-dd79-7088-87b1-324a30350d72` | `01a28124-9e92-7a1f-ad14-2efe68df9bbc` | `01a28125-9107-7c13-9dbc-eb211445bc2c` | `01a28125-ce79-7884-a6b2-70d3cac02420` |
| Archer body | `01a265c7-1665-730d-97fc-63c36ebe6b74` | `01a265c8-59a4-7caa-956c-69e9634fa10e` | `01a265c9-8fd7-7a88-9cf7-3a1ceddbd297` | |
| Bow | | `01a265ca-4133-7a8e-96e4-3199ff49de77` | (not rigged) | |
| Chunky skeleton | `01a28ac0-f0ce-75a3-b23c-7825272a5c53` | `01a28ac1-d784-71b6-b676-1f6ff34c940d` | `01a28ac3-23c9-708a-9bb9-5bd843d55c04` | `01a28ac5-94b9-719a-a888-faf621034531` |

## Archetype enemies (2026-12-17, face_limit 20000, Brute 25000, strict T-pose, empty hands)

Each starts from the skeleton prompt and changes the silhouette, proportions and colour blocks:

- **Brute:** "Massive hulking proportions ... enormous broad hunched shoulders and barrel chest, huge heavy fists ... small horned skull head sunk low between the shoulders with one glowing ember eye ... heavy spiked iron pauldrons on both shoulders, thick riveted iron chest plate, heavy chains wrapped around both forearms, torn dark crimson tabard". Negative adds `axe`.
- **Archer:** "Lean, tall and wiry ... deep pointed hood over the skull, long tattered cloak, large quiver full of arrows with bright green fletching strapped across the back, leather bracers, ragged scarf around the jaw ... dark mossy green hood and cloak". Negative adds `crossbow`.
- **Bomber:** "Short, squat and stocky hunched ... dented iron pot helmet and big round brass goggles pushed up on the forehead ... large wooden powder barrel strapped high on its back with a short lit fuse, bandolier of round black bombs across the chest, thick soot-stained leather apron ... charcoal-black soot and iron, burnt orange cloth". Negative adds `mace, bomb in hands`.
- **Shaman:** "Tall slender with a slight hunch ... oversized ram skull mask with large curling horns ... long ragged hooded robe to the ankles, thick mantle of dark feathers over the shoulders, strings of bone charms and small carved totems, glowing runes down the robe ... deep desaturated midnight-blue robe, one bright cyan-blue accent". Negative adds `staff`. The robe renders dark: its material needs a bigger lift.

All four needed the bind-pose fix (turned 90°, limbs straightened).

| Asset | Text task | Model | Rigged model | Export |
|---|---|---|---|---|
| Brute | `01a28334-d5ac-776a-aa4f-c65492d1c8a4` | `01a28335-b547-7587-b842-6f0f9327b694` | `01a28337-5eee-7973-9844-e8c6bb4ab742` | `01a28338-e645-7bae-b47d-d1360d10e41c` |
| Archer | `01a28334-d875-7429-89e7-62d6686ab66b` | `01a28335-93ea-75cb-b27b-23822940c768` | `01a28337-646a-740f-9481-e391e392f296` | `01a28338-e6f0-762b-91fa-7482b79234df` |
| Bomber | `01a28334-db2c-7a08-98d8-8eb0797b9d83` | `01a28335-dde7-7d10-a430-62f6204de048` | `01a28337-6c6a-70fd-b396-258ba81636df` | `01a28338-f7ef-738e-bac3-2984b3760dc9` |
| Shaman | `01a28334-ddc7-740a-8fc5-60f9dd06226b` | `01a28335-c26a-72e1-8421-4bc2427e2baf` | `01a28337-610b-70ed-a3be-8f7417914b11` | `01a28338-fdf4-7423-850e-0c6c5e9590d3` |

## Shared motions (`Animations/Clips/Humanoid_Motions.fbx`, 2026-12-17)

Every clip is a Tripo motion retargeted (`tripo_retarget_model`) onto the skeleton's rigged model `01a28125-9107-7c13-9dbc-eb211445bc2c`. All of them are baked into one export, `tripo_export_model` with fbx, zip and `animations` = the retarget task ids in the order below. Export task `01a2837e-e286-7ded-8973-a062edf2608f`, export `01a2837f-1016-7287-b257-027327ee655d`.

Import: Humanoid, `avatarSetup` CopyFromOther with the `Skeleton_Ravenswatch` avatar. Per clip: `rotationOffset` -90 (Tripo motions face -X), root rotation and height baked, XZ baked except on the run, idle and run loop.

| Clip | Source | Retarget task | Trim |
|---|---|---|---|
| `Humanoid_Idle` | text: "A warrior stands upright facing forward in a relaxed ready stance, straight back, chest up, head level, feet shoulder width apart, arms hanging at the sides. Slow breathing: knees bend slightly then straighten so the body gently bobs up and down. Torso upright, feet planted, seamless loop." (3 s) | `01a2837e-5234-77d3-a6ee-2ba7a5a51abd` | whole take |
| `Humanoid_Run` | text: "A warrior jogs forward at a steady medium pace with an upright torso, chest up and head level looking ahead, arms swinging naturally at the sides, knees lifting moderately. Even rhythmic steps, seamless looping jog cycle." (3 s) | `01a2837a-ad5d-7be4-83c2-70f72e2ad067` | frames 42-60, one stride cycle |
| `Humanoid_Death` | text motion | `01a2836d-2d7a-7b28-87dd-d4ab5ba9478c` | whole take |
| `Humanoid_Slash` | preset `slash` | `01a2836c-1a98-7e69-bc73-4b64fce08236` | 0.75-3.75 s |
| `Humanoid_Smash` | text motion | `01a28372-03c3-746d-bee4-ff5c2d170fcf` | 0-2.25 s |
| `Humanoid_Throw` | preset `pitch_baseball` | `01a2836c-2e5f-7b28-b2a9-1c9fa94b614a` | 0.25-2.6 s |
| `Humanoid_Cast` | text motion | `01a28372-05bd-7b55-913e-3985c3969dd1` | whole take |
| `Humanoid_BowShot` | text motion | `01a2836d-3929-7464-849b-683de4b72ada` | whole take |

Lessons:

- The presets `chop` (identical to `slash`), `cast_a_spell` (turns 90°) and `idle` (no bob) were unusable.
- Text idles and runs come out hunched unless the prompt insists on an upright torso. Measure the hips-to-head angle from vertical per frame: the bind pose gives 1-5°, the shipped idle 23-30° and the run 6-13°.
- Some text-to-motion tasks sit in `submit` for good; resubmit under a new idempotency key after about 5 minutes.
