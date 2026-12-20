---
paths:
  - "Assets/_GameAssets/S_M_T/**"
  - "Assets/_GameAssets/Materials/**"
  - "Assets/_GameAssets/Models/**"
  - "Assets/_GameAssets/Prefabs/Entities/**"
  - "Assets/_GameAssets/Scenes/*.unity"
  - "Assets/_GameAssets/Scripts/Editor/ArtStyleWindow.*"
  - "Assets/Settings/**"
  - "Assets/Cavitoon/**"
  - "Tools/ArtStyle/**"
---

### Art style (`S_M_T/Shader/PaintedToon.shader`, `PC_Renderer`)

**The game has one look, and it lives in the pipeline, the materials and each scene's lighting — no script applies it.** It is a dark painted-ink style: a dark scene, bright units, warm light pools under the units. It is referred to as **the Ravenswatch style** (after the game it was modelled on), and it was chosen for readability: a muted, desaturated environment so the brighter, outlined units always stand out from it. The warm light is a subtle touch on the map only, never on the units themselves. Keep those priorities when tuning anything.

- **Every opaque mesh uses `Dadeni/PaintedToon`** (stepped lit/shadow/deep-shadow ramp tinted by `_LitColor` / `_ShadowColor` / `_DeepShadowColor`, desaturation and `_AlbedoTint`, world-space ink marks on up-facing surfaces from `Ground_InkMarks`, an inverted-hull `Outline` pass sized in pixels by `_OutlineWidth` and pushed back in view depth by `_OutlineDepthPush`, and a crease lift: `_CreaseLift` takes the lighter of the albedo and a blurred copy `_CreaseBlur` mips down, which softens thin painted lines; plus `_EmissionColor` multiplied by an optional `_EmissionMap`, used for glowing eyes and flames). VFX keep their own unlit shaders, and `TurnCursor` and the cell highlights stay as they are because they are gameplay markers.
- **A new material starts as a copy of an existing one of the same kind**: `Materials/Characters/Archer.mat` for a hero, `Materials/Enemies/Snakelet.mat` for an enemy, `S_M_T/Materials/ArenaObstacle.mat` for a prop, `S_M_T/Materials/RoomFloor.mat` for ground. Units are the bright, outlined ones: higher lit tint and ambient, a rim, an outline, and **`_AdditionalLightsStrength` 0, so point lights never light a unit** — keep that on every unit material.
- **Vendor packs are never edited.** An environment pack added later gets its look through our own `PaintedToon` materials, assigned as overrides on our prefabs or scene instances. Units and the arena surroundings are the exception: only the vendor files they need were copied into `_GameAssets/Models/Characters/` and `_GameAssets/Models/Environment/`, imported without materials.
- **The Ranger the game uses is `Player_Ranger`**, the Meshtint Male Archer (`_GameAssets/Models/Characters/Archer`). The body is Humanoid, with its avatar taken from `Male Main Rig.FBX`; head, face, hair, hat, quiver and bow are separate meshes under the `+ Head`, `+ Back` and `+ L Hand` nodes added on the bones. Materials: `Archer.mat`, `ArcherHair.mat` and `ArcherFace.mat`, the last one alpha clipped with no outline because the face is a decal over the head. `CharacterRanger._prefab` points at the prefab; it is the only Ranger prefab.
- **Every enemy is its own Meshtint model**, one per archetype, so each reads by silhouette. Each lives in `_GameAssets/Models/Characters/<Name>/` (model, `Textures`, `Animations`) with its own `Materials/Enemies/<Name>.mat` on the pack's texture and emission map. The Tripo models they replaced were removed in December 2026 as a trial of premade assets; each prefab is named after its model.

  **Units are drawn 1.2 times larger than their models were authored**: `ModelParent` is scaled 1.2 on the `Player` and `Enemy` base prefabs, and every variant keeps that value: size a unit on its model object instead. Scale `ModelParent`, never the root: `EntityHealthModule`'s damage punch resets the root scale to one. The heights below are the final ones in the world (`Player_Ranger` is about 2.4 to the top of its hat), chosen so a body fits a 1.75 cell. `HUDAnchor` goes where the head ends on screen, not at the model's height: the HUD draws upward from it, and from the tilted camera a big head reaches higher than its world height (2.95 for `Player_Ranger` and `Enemy_GrimReaper`). Measure with the idle playing and every renderer included.

  | Prefab | Model | Look | Height |
  |---|---|---|---|
  | `Enemy_Snakelet` | `Snakelet` | small black and orange cobra | 1.3 |
  | `Enemy_GrimReaper` | `GrimReaper` | large hooded reaper with a scythe | 2.1, 2.6 at the top of its idle bob |
  | `Enemy_Snake` | `Snake` | spiked snake that spits venom | 1.6 |
  | `Enemy_SnakeNaga` | `SnakeNaga` | large three-headed snake with claws | 2.05 |
  | `Enemy_Wraith` | `Wraith` | hooded spirit with burning bone wings, wider than a cell | 2.25 |
  | `Enemy_Flame` (does not spawn) | `Flame` | floating flame that lobs fireballs | 1.55 |
  | `Enemy_Gloom` | `Gloom` | small floating purple hooded spirit | 1.55 |

  The Wraith's clips face +X while its bind pose faces +Z, so its model object is turned -90 on Y in the prefab.

  **Eyes and other emissive parts glow through the bloom**, so `_EmissionColor` is a large HDR value on every enemy material: 40 on the Gloom, 30 on the Grim Reaper, 22 on the Snakelet and the Snake, and 10 on the Wraith and the Snake Naga, whose emission map also covers the wings and the claws. A small eye needs a high value to spill light at combat size. Never judge it from a render into an 8-bit texture: URP takes the format of the camera's target, which clamps the emission and whitens it with no glow. Render into a `RenderTextureFormat.DefaultHDR` texture and convert to gamma.

  **Units are tuned for readability at the game camera, not up close**: every unit basecolor texture imports with `mipMapBias` 1.5, unit materials use `_RampSmoothness` 0.06, `_RimStrength` 0.4, `_OutlineWidth` 2.6 with `_OutlineDepthPush` 0.15, `_CreaseLift` 0.6 with `_CreaseBlur` 2, and light shadow tints (`_ShadowColor` 0.83, `_DeepShadowColor` 0.66), `InkPaper.mat` has `_NormalEdgeStrength` 0 and `_DepthThreshold` 1 (so it inks only large depth breaks, never the inside of a unit, which has its own outline). Raising any of these makes units look richer in a close-up and noisier in play; judge changes from a 1080p render of the real camera.

  **How to render that without play mode**: CombatScene keeps one inactive instance of every unit prefab at its root (`Enemy_*`, `Player_Ranger`). Activate them, `Camera.Render()` the scene's root `Camera` into a 1920x1080 HDR `RenderTexture`, write it to `Captures/`, then deactivate them. `SetActive` from `execute_code` leaves the scene clean; `AddComponent` dirties it. Units render in their bind pose there, which is enough to judge readability. Switch one thing at a time (a renderer feature, a material value) and compare crops.

  **What made units noisy** (audit of 2026-12-18 against Ravenswatch and Monsters Are Coming screenshots, each cause isolated in such renders), and what was done:
  - **The `Outline` pass was the main source.** Pushed outward in screen space only, on a dense Tripo mesh (13–24k triangles) every fold drew its own inner contour and a 3–4 px limb turned black. `_OutlineDepthPush` now pushes the hull back in view depth, and the push fades out on faces turned to the camera, so only the silhouette and the large inner contours remain. Never set the push to 0 on a unit.
  - **SSAO, `InkPaper` and Cavitoon barely change the units.** Do not tune them to fix unit noise. SSAO is now off on `PC_Renderer`.
  - **`Easy Performant Outline` stays the hover highlight, never the ink line**: it outlines the silhouette only (no line where an arm crosses the body), comes out soft from its scaled buffer, and each `Outlinable` has one parameter set, already used by hover.
  - **SMAA cannot steady hairline hull edges**, so `PC_RPAsset` now runs 4x MSAA.
  - **The models add to it**: thin realistic limbs, dark amber bone and the dark crease lines Tripo paints into its albedos all read as noise at combat size, where a unit is roughly 100 px tall. Both references use chunky shapes, pale bone and two or three flat colours per unit. Crease lift and lighter tints hide part of it; the rest is fixed in the model (see the `dadeni-character-gen` skill). Units will never be big on screen, but they may grow (they were scaled 1.2, above).

  `Enemy_Snakelet` carries the Snakelet itself; each archetype is a variant of it that removes that model and adds its own under `ModelParent`, beside the inherited `CastOrigin` / `HitPoint` anchors, which must be kept. After changing a model, refill the prefab's `Outlinable` targets or hovering outlines nothing. What spawns is decided by the enemy families (see `enemy-ai`).
- **`PC_Renderer` (the pipeline's only renderer) adds two full-screen passes**: `InkPaper` (`S_M_T/Materials/InkPaper.mat`, `Dadeni/InkPaperFullscreen`: depth/normal ink edges and paper grain, before post-processing) and `Cavitoon Cavity` (the `Assets/Cavitoon` plugin: darkens crevices, lightens ridges). **F2 toggles Cavitoon at runtime** (`CameraManager._cavityFeature` / `_cavityToggleKey`), and its authored state is restored when the manager is destroyed, so toggling in play mode never changes the asset. Its strength is the feature's Radius / Ridge / Valley on `PC_Renderer`.
- **The grade is `Assets/Settings/ArtStyle_VolumeProfile.asset`** (LUT `LUT_Ravenswatch`, exposure, contrast, bloom, vignette), on the persistent camera's Volume and on CombatScene's preview camera. It overrides only those settings: everything else still comes from the pipeline's `DefaultVolumeProfile`. The persistent camera clears to a solid near-black (0.03, 0.03, 0.035) rather than the skybox.
- **Each unit carries its warm pool**: a shadowless `UnitLight` point light child on the `Player` and `Enemy` base prefabs (1.5 above the root, range 5), which every variant inherits. It lights the ground and props around the unit and, because of the rule above, never the unit itself.
- **Lighting is per scene and must match the style**: Trilight ambient and a warm, slightly dimmed sun. CombatScene and MainScene use sky (0.15, 0.17, 0.22), equator (0.11, 0.115, 0.13), ground (0.06, 0.055, 0.055) and a sun (1, 0.88, 0.72) at 0.85. The hub (MenuScene) is a touch brighter: (0.22, 0.25, 0.30), (0.17, 0.18, 0.19), (0.09, 0.085, 0.08) and a sun (1, 0.9, 0.76) at 1. A new scene copies one of these.
- **`Deckbuilder/Art Style`** (`Editor/ArtStyleWindow.cs`) puts every knob above in one window, editing the real assets (so undo works and nothing is duplicated). Its tabs are:
  - **Units / Environment**: all `PaintedToon` materials under `_GameAssets`, found by shader, split by folder (`Materials/Characters` and `Materials/Enemies` are units). Each tab has a shared multi-material editor that sets one value on all of them, then one foldout per material. Units also has the base textures' mip bias.
  - **Ink & Paper**: `InkPaper.mat`.
  - **Passes**: the on/off toggle of every `PC_Renderer` feature, plus the Cavitoon settings.
  - **Grade**: `ArtStyle_VolumeProfile`.
  - **Lighting**: the `UnitLight` on the `Player` / `Enemy` base prefabs, and the active scene's ambient colours and directional lights.

  A property added to `PaintedToon` or `InkPaperFullscreen` shows up under "Other" until it is added to a group in the window.

  **Save** writes every value the window covers to disk and records them in `UserSettings/ArtStyleSnapshot.json`. That file is per user and gitignored. **Reset to last save** writes those values back, after a confirmation, and Ctrl+Z still works.
  - Objects are recorded by `GlobalObjectId` (`EditorJsonUtility` for materials, renderer features, volume components and lights). Transforms keep only their local position and rotation. Mip bias is recorded per texture path.
  - Scene lighting is recorded per scene, for the active scene only. A save keeps the entries of scenes that are not loaded.
  - Reset marks the scene dirty but never saves it.
  - In play mode, both buttons skip scene lighting.
- `Tools/ArtStyle/generate_ravenswatch_textures.py <output folder> [hatch paper lut brush tufts]` regenerates the hatch, paper grain, LUT, brush and ink-mark (`tufts`) textures, all of them when no target is named; it needs only numpy.
- **The arena surroundings are one prefab, `Prefabs/Environment/ArenaEnvironment.prefab`**, placed in CombatScene beside `Arena`: a dark graveyard made of a ground plane, props, bones, candles and six shadowless point lights (warm at the candles, teal at the mushrooms). It is scenery only and has no collider, so it never takes a board click.
  - Models come from the FANTASTIC Halloween Pack (`Models/Environment/Graveyard`) and Meshtint Forest Ruins (`Models/Environment/Ruins`), all on the `Materials/Environment/Env*.mat` materials.
  - The ground is `EnvGround.mat`: painted colour patches (`ArenaGround_Paint`) under black ink grass, scratches and cracks (`ArenaGround_Ink`, through `_MarkMap`, drawn so the blades point up on screen at yaw 45). `Tools/ArtStyle/generate_arena_ground.py <output folder> [paint ink]` regenerates both and needs only the Python standard library.
  - It is laid out for the authored combat shot, which is also the zoom-out limit. Keep it darker than the tiles, keep tall props off the bottom edge, and keep shadows off the board: the sun throws them to the left of the screen, so tall props on the right either stand well clear or cast none.
- **The hub has no environment art yet**: MenuScene is the four placeholder POIs on `HubGround`, a plane carrying the hub's `NavMeshSurface` (data in `MenuScene/NavMesh-HubGround.asset`), sized to cover the POIs and the player spawn. Replace it with real ground when the hub gets art, and rebake.
