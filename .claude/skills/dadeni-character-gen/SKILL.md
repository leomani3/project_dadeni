---
name: dadeni-character-gen
description: Generate a new Dadeni character or enemy in the Ravenswatch art style with Tripo (text to model, Mixamo rig, FBX export) and wire it into the Unity project as a Humanoid prefab variant on PaintedToon materials. Use when asked to create, regenerate or restyle a unit model (hero, enemy, archetype) or a held prop (weapon, bow) for project-dadeni.
---

# Dadeni character generation

**Status, December 2026: no unit in the game comes from this pipeline anymore.** The characters listed below were replaced by premade Meshtint models as a trial, and their models, materials and the shared `Humanoid_Motions.fbx` were removed (the ones committed before that are in git history). Steps that copy from one of them need a current equivalent: `Player_Ranger` for the hero prefab, `Materials/Characters/Archer.mat` and `Materials/Enemies/Snakelet.mat` for materials, and the archer's clips as the only Humanoid ones.

This is the exact pipeline used for the previous Tripo characters:

- `Player_Ranger_Ravenswatch` (archer, 2026-12-11)
- the skeleton enemy (2026-12-16), replaced on 2026-12-18 by the chunky skeleton (`SkeletonChunkyRavenswatch`), now `Enemy_Skeleton` itself
- `Enemy_Brute`, `Enemy_Archer`, `Enemy_Bomber`, `Enemy_Shaman`, one model each (2026-12-17)

Follow it step by step. Every number below is a value that shipped. Read `.claude/rules/art-style.md` first: it holds the style's priorities. The environment is dark, muted and desaturated, and units are bright, outlined and readable from far above.

## 0. Before starting

- Decide what the new character replaces or sits beside. The references are the shipped Tripo units.
- Find the **reference prefab**: the existing character whose stats, animation set and gameplay wiring the new one inherits: `Player_Ranger_Ravenswatch` for a hero, `Enemy_Skeleton` (or the closest archetype) for an enemy.
- Never enter play mode to check the result (user preference). Verify with offline renders (section 6).
- Never edit a vendor pack.
- Never write code comments.

## 1. Tripo: generate the body

Tool: `tripo_text_to_model`.

| Setting | Value |
|---|---|
| `family` | `hd` |
| `model_version` | `v3.5-20261108` |
| `texture` | `true` |
| `pbr` | `false` (the shader does the lighting) |
| `delight` | `true` (no baked lighting in the albedo) |
| `texture_quality` | `standard` |
| `face_limit` | 20000 to 40000 (archer body 40000, skeleton 20000, props 20000) |
| `idempotency_key` | `dadeni-<name>-ravenswatch-v1`, bumped to `-v2` on any parameter change |

### Prompt recipe

Write one paragraph in this order:

1. **What it is**, plus "game character, full body, single character" and the camera context: "for a top-down tactical card game".
2. **The pose.** The archer used a neutral A-pose (arms angled down and away, legs slightly apart). The skeleton used a strict T-pose. Both rigged fine. Always ask for **empty open hands, no weapon held**: weapons are separate meshes parented to a hand bone.
3. **Proportions made to read from far above.** Chunky and exaggerated: an oversized head or skull, broad shoulders, big hands and boots. **No thin limbs.** In combat a unit is about 100 px tall, so a realistic bony arm is 3–4 px wide and the outline swallows it. The shipped skeleton asked for "thin bony arms and legs", and they turned into dark mush. Ask for thick bones and limbs, even on a skeleton or a lean archetype: lean shows in the overall shape, never in the limb width.
4. **Silhouette features**: 3 to 5 large shapes that identify the unit from above. The archer had a deep hood, a long tattered cape, a quiver with bright red fletching and one shoulder pad. The skeleton had an oversized skull, a single rusty pauldron, a torn loincloth and cape scraps.
5. **Colour blocks**: two or three large flat colour areas with strong value contrast between them, each named with its material. Keep the palette desaturated and warm. Give one accent colour (red fletching, ember eye glow). **Ask for light to mid values.** Units must be the brightest thing on the board, and lifting a dark texture in the material only lifts its noise with it. Bone is pale ivory, never amber or brown.
6. **Surface**: "Hand-painted / painterly flat texture with broad brush strokes, strong value contrast, matte, no fine noise or micro detail, no painted ambient occlusion or dark crevice lines, no baked lighting or shadows, no base or pedestal." Tripo paints dark lines into every crease by default, and at combat size they read as speckle.

The `negative_prompt` always contains: `weapon, sword, shield, bow in hands, base, pedestal, ground plane, realistic photo materials, metallic shine, noisy micro detail, multiple characters, thin limbs, dark crevice lines, ambient occlusion`.

The shipped prompts are in [prompts.md](prompts.md): start from the closest one.

### Props (weapons, bows)

These are a separate `tripo_text_to_model` call with the same settings and `face_limit` 20000. Describe the prop alone:

- seen from the side and standing perfectly vertical;
- chunky with a bold silhouette and few flat colour blocks;
- painterly and matte;
- "no hand, no character, no base, no stand".

Props are **not rigged**. Export them at `texture_size` 1024.

## 2. Tripo: rig and export

1. Poll `tripo_get_model_task` until it succeeds. Read `task.model_ids`.
2. Call `tripo_rig_model` with `topology: "biped"`, `spec: "mixamo"` and `idempotency_key: ...-rig-v1`. This gives `mixamorig:*` bones, which Unity maps as a Humanoid.
3. Poll until done, then call `tripo_export_model` on the **rigged** model id with `format: "fbx"`, `texture_packaging: "zip"`, `texture_size: 2048` and `name: "<Name>_Ravenswatch"`.
4. Download from `tripo_get_model_export(task.export_id)`.
   - Extract into its own empty scratchpad folder.
   - Copy only the `.fbx` and the base colour texture into the project.
   - Record the text, model, rigged model and export ids in your report.

## 3. Unity import

Put the files in `Assets/_GameAssets/Models/Characters/<Name>Ravenswatch/`:

- `<Name>_Ravenswatch.fbx`
- `<Name>_Ravenswatch_basecolor.jpg`

Use a `ModelImporter` for the body:

- `animationType = Human`
- `avatarSetup = CreateFromThisModel`
- `importAnimation = false`
- `materialImportMode = None`
- `importCameras = false`
- `importLights = false`

For a prop, set `animationType = None` and keep the same other flags.

Set the basecolor's `TextureImporter.mipMapBias` to 1.5, like every shipped unit texture. Tripo albedos carry fine painted detail that turns to speckle at the game camera's distance; the bias keeps units readable there.

Then check all three, in this order:

1. **The avatar is valid, human, and 52 bones are mapped** (`importer.humanDescription.human.Length`). The archer auto-mapped. The skeleton's auto-mapping did **not** persist (0 `humanName` entries in the `.meta`). To fix it, copy the `human` array from `Ranger_Ravenswatch.fbx`'s importer, which is the same Mixamo naming. Build the `skeleton` array from the model's own transforms. Then `SaveAndReimport`.
2. **The bind pose faces +Z, with arms straight out on X and legs straight down.** Instantiate the FBX at identity and compute `forward = Cross((RightUpperArm - LeftUpperArm).xz, up)`.
   - The skeleton export came lying with its shoulders along Z and its arms and legs bent. Retargeted clips then played facing sideways with the arms raised.
   - Fix it in the importer's `humanDescription.skeleton`, never on the prefab:
     - rotate `Armature` 90° about Y around the root until forward is +Z;
     - `FromToRotation` each of `Arm`, `ForeArm`, `Hand` (towards the first `HandMiddle` child) so they point along ±X, the side of that shoulder;
     - `FromToRotation` each of `UpLeg` and `Leg` so they point down;
     - write each bone's local position, rotation and scale back into its `SkeletonBone`, then `SaveAndReimport`.
3. **Retargeting test.** Evaluate `Humanoid_Idle` (in `Animations/Clips/Humanoid_Motions.fbx`) on the new model and on `Skeleton_Ravenswatch.fbx` through a `PlayableGraph`, with the Animator's `cullingMode` set to `AlwaysAnimate` (otherwise nothing evaluates in edit mode). `AnimationMode.SampleAnimationClip` ignores the importer's root rotation offset and baking, so it cannot judge facing. The new model must face +Z, and its hand-to-shoulder height ratio must be close to the reference's (the skeleton gives 0.80; the 2026-12-17 archetypes gave 0.76 to 0.84). If it faces sideways, the bind pose is still wrong.

Do not add a rotation on the prefab to fix the facing. The archer's first build did, and that doubled the Humanoid's own facing correction, so it faced the wrong way.

## 4. Materials (`Dadeni/PaintedToon`)

Copy the reference unit material, never a fresh shader instance:

- `Materials/Characters/RangerRavenswatch.mat` for heroes;
- `Materials/Enemies/SkeletonRavenswatch.mat` for enemies (its lift values are already in, so only `_BaseMap` changes).

Name the copy `<Name>Ravenswatch.mat` and set `_BaseMap` to the Tripo texture. Keep these at the copy's values:

- `_AdditionalLightsStrength` 0 (point lights never light units)
- `_OutlineWidth` 2.6 and `_OutlineDepthPush` 0.15 (never 0 on a unit: without the push the outline draws over every fold of a Tripo mesh)
- `_CreaseLift` 0.6 and `_CreaseBlur` 2 (erases the dark crease lines Tripo paints)
- `_ShadowColor` (0.83, 0.82, 0.87) and `_DeepShadowColor` (0.66, 0.63, 0.72)
- `_RimStrength` 0.4, `_RimThreshold` 0.55, `_RimColor` (1, 0.86, 0.6)

Then lift the Tripo texture, which comes out dark. The values below are the ones each unit first shipped with; on 2026-12-18 every unit's `_AlbedoTint` was multiplied by 1.25 on top of them, so read the copy's current value rather than this table:

| | Archer body | Skeleton | Archetype tints | Prop (bow) |
|---|---|---|---|---|
| `_AlbedoTint` | (1.35, 1.3, 1.25) | (1.12, 1.1, 1.08) | (1.3, 1.3, 1.3) | 1 |
| `_AmbientStrength` | 1.6 | 1.3 | 1.3 | 1.2 |
| `_LitColor` | (1.2, 1.15, 1.08) | (1.12, 1.1, 1.06) | as skeleton | (1.2, 1.15, 1.08) |
| `_Desaturate` | 0 | 0.15 | 0.15 | 0 |
| `_BaseColor` | white | white | tint | white |

Tune by eye in a render under the game lighting (section 6). Units must stand out from the dark `RoomFloor`.

**Colour variants of one model** (archetypes) are copies named `<Name>Ravenswatch_<Variant>.mat` that tint `_BaseColor`. A tint multiplies the albedo, so on a warm texture it needs to be strong to read. The shipped tints are:

| Variant | `_BaseColor` |
|---|---|
| Brute | (1, 0.5, 0.45) |
| Archer | (0.5, 1, 0.45) |
| Bomber | (1, 0.68, 0.22) |
| Shaman | (0.42, 0.62, 1) |

## 5. Prefab

Build it as a **variant of the reference's base** so stats, intents, resources and colliders come along:

- **Hero:** a new prefab from `Player.prefab` named `Player_<Name>_Ravenswatch`. Copy from `Player_Ranger_Ravenswatch`:
  - `m_animationSet`;
  - `m_resources`;
  - the collider's `m_Height` / `m_Radius` / `m_Center`.
- **Enemy:** a variant of `Enemy_Skeleton` named `Enemy_<Name>`. Destroy the inherited skeleton model under `ModelParent`; the variant records it as a removed GameObject. **`ModelParent` also holds the `CastOrigin` and `HitPoint` anchors** that `EntityAnimationModule` points at: remove only the child carrying an Animator or renderer, never everything under `ModelParent`.

Then:

1. Instantiate the FBX under `ModelParent` and name it `<Name>Ravenswatch`.
   - Animator: `applyRootMotion = false`, `runtimeAnimatorController = null`. `EntityAnimationModule` builds the override controller at runtime.
   - Every renderer gets the material, `shadowCastingMode = On` and `updateWhenOffscreen = true`.
2. **Scale.** Match the reference model's height.
   - Measure with baked meshes (`SkinnedMeshRenderer.BakeMesh` plus the vertices transformed to world). Do not use `Renderer.bounds`: it is loose and gave ×2.18 instead of ×2.32.
   - `BakeMesh(mesh, true)` then `renderer.transform.TransformPoint` per vertex gives the true world height. Tripo FBXs put a 1.3 scale on the mesh node itself, so a matrix that drops the renderer's own scale under-measures.
   - Shipped heights: Ranger scale 2.0518; Skeleton 2.27 (scale 2.316841); Brute 2.75, Archer 2.4, Bomber 2.0, Shaman 2.5. These are the model's own height under `ModelParent`; `ModelParent` itself is scaled 1.2 on the base prefabs, so on screen units are 1.2 times that. A variant that changes its size overrides `ModelParent` with `1.2 × factor` and scales `HUDAnchor` and the collider by the same amount, never the root.
   - Put the feet on the root: `localPosition` y = root y − lowest vertex.
3. `EntityAnimationModule.m_animator` points at the new Animator. Any other `m_animator` / `_animator` field does too.
4. **Outline.** `Outlinable.outlineTargets` lists every renderer of the model and its props, with `CullMode` 2, `CutoutMask` 8, `CutoutThreshold` 0.5 and `SubmeshIndex` 0. Each target GameObject carries an `EPOOutline.TargetStateListener`.
   - Clear the private `outlineTargets` list by reflection and call `Outlinable.AddTarget(new OutlineTarget(renderer) { CullMode = Back, CutoutMask = (ColorMask)8, CutoutThreshold = 0.5f })`. Writing it through `SerializedObject` left the list empty after save.
5. **Held props**, both in the hand bone's space:
   - **New Tripo prop (bow):**
     - sample a pose clip (`Move_BowShot` at 0.45) on both `Player_Ranger_Ravenswatch` and the new model;
     - measure the reference prop's long axis, belly side and grip from its vertices;
     - rotate the new prop onto that frame and scale it to the reference length × 0.75;
     - move its grip to `newHand + (refGrip − refHand)`;
     - parent it to `mixamorig:LeftHand` (or `RightHand`) keeping world, and store the local transform.
6. **Wire it in.**
   - Point `CharacterConfig._prefab` (hero) or the spawn lists at the new prefab: an `EnemyFamily` asset in `Objects/Enemy Families/`.
7. Do the Unity work through `unityMCP.execute_code` when the editor is open.
   - It compiles with CodeDom (C# 6), so write `UnityEngine.Object.DestroyImmediate`: bare `Object` is ambiguous.
   - **Never call `SerializedObject.ApplyModifiedProperties*` on components inside `PrefabUtility.LoadPrefabContents`.** On 2026-12-17 it crashed the editor in native audio code (`AudioModule::SetBypassOnDSP` from `AwakeFromLoad`). Set fields by reflection instead, and rebuild one prefab per `execute_code` call.
   - When the editor is closed, put a temporary `Assets/_GameAssets/Scripts/Editor/<Name>Builder.cs` (`#if UNITY_EDITOR`) behind `Unity.exe -batchmode -quit -projectPath <repo> -executeMethod <Class>.<Method>`. Delete the script and its `.meta` when done.

## 6. Verify (offline, never play mode)

Render to `Captures/` (gitignored) and look at every image:

1. Set up the preview: `EditorSceneManager.NewPreviewScene()`, or an empty scene in batch mode, with:
   - Trilight ambient: sky (0.15, 0.17, 0.22), equator (0.11, 0.115, 0.13), ground (0.06, 0.055, 0.055);
   - a sun (1, 0.88, 0.72) at 0.85;
   - a `RoomFloor.mat` ground plane;
   - a global Volume on `Assets/Settings/ArtStyle_VolumeProfile.asset`;
   - an orthographic camera at the game angle `Euler(55, 45, 0)`, 50 units back, with post-processing on.

   A preview scene ignores `RenderSettings` ambient, so add two or three directional lights there, or the render comes out black. **Animators in a preview scene are not sampled**: the model renders in its raw file pose (lying sideways). Pose in the open scene instead: put the instances under a `HideFlags.DontSave` root far from the origin (5000, 0, 5000), render with a camera aimed there, then destroy the root and re-save the scene.
2. Pose with `AnimationMode.SampleAnimationClip` on the model's Animator: idle at 0.3, the attack clip near its impact time. Render `Enemy_Skeleton` (or the Ranger) next to the new character.
3. Render at two sizes: close (ortho size ≈ 2) for the silhouette, hands and props, and game scale for readability against the floor. Ortho 6 flatters a unit. The real combat shot is CombatScene's own `Camera` (pitch 45, ortho 10) at 1920x1080: render it with the staged unit instances activated, as described in `.claude/rules/art-style.md`, and judge the new unit beside the others there.
4. Check:
   - it faces the camera side;
   - the arms hang naturally in idle;
   - the props sit in the hand and point the right way;
   - the outline covers body and props;
   - the colour reads against the floor;
   - at combat size the arms and legs stay light and readable rather than turning black, and the body is not covered in dark speckle.
5. Check the editor:
   - `AnimationLabWindow.Validate()` returns no problems;
   - `read_console(types=["error"])` shows no new errors;
   - each prefab's Animator avatar is valid and human, and its outline target count matches its renderers.

## 7. Document

Add or update a bullet in `.claude/rules/art-style.md`, beside the Ranger bullet, or a row in the enemy table. Give the prefab name, the model folder, the material, any importer corrections and what spawns it. If an archetype or enemy rule changed, also update the "Enemy AI" archetypes line. Commit nothing unless asked.
