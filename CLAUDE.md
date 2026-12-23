# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Unity **6000.3.9f1** (Unity 6), URP, new Input System.
This project is dedicated to building a roguelike deckbuilding game with tactical grid based combat. 

## Build / run / test

- Play mode entry: any scene works (see Bootstrap below). Scenes are `Assets/_GameAssets/Scenes/{InitScene, MenuScene, MainScene, CombatScene}.unity`, in that build order.
- `*.csproj` / `*.sln` at the repo root are Unity-generated. Never edit them; they are rewritten on asset import.
- There is no CLI build script and no lint config. Builds go through the editor.

### Fast feedback loop (use this before touching the editor)

**`Tools/CoreTests/` runs the `Dadeni.Core` tests headlessly in ~1 second, with Unity closed:**

```
cd Tools/CoreTests && dotnet run
```

It compiles `Assets/_GameAssets/Scripts/Core/**` plus `Assets/Tests/Dadeni.Core.Tests/**` into a console app and executes them with a small reflection runner over NUnit attributes (`HeadlessTestRunner.cs`). Pass a substring to filter: `dotnet run -- Pathfinder`.

It references two local DLLs — `UnityEngine.CoreModule.dll` from the installed editor and `nunit.framework.dll` from `Library/PackageCache` — so there is no NuGet restore. Both paths are properties at the top of the `.csproj` and the build fails with a clear message if either moves (a Unity upgrade or a package hash change). **The same test files also run inside Unity** as the `Dadeni.Core.Tests` EditMode assembly, so a test written once is covered both ways; keep them NUnit-only and free of `UnityEngine` runtime calls so both runners stay valid.

### Assemblies

- **`Dadeni.Core`** (`Assets/_GameAssets/Scripts/Core/`) — grid topology/pathfinding/line-of-sight/shapes, map generation, and the seeded random services. It references UnityEngine for `Vector2Int`/`Mathf` only: **no `MonoBehaviour`, `ScriptableObject`, `GameObject`, `Transform` or `Debug` may enter it**, because those need a live engine and would break the headless runner. It cannot reference `Assembly-CSharp` (asmdefs never can), so anything it needs must move in with it.
- **`Dadeni.Core.Tests`** (`Assets/Tests/Dadeni.Core.Tests/`) — EditMode, references `Dadeni.Core`.
- Everything else under `_GameAssets/` and `Team Square/` still compiles into `Assembly-CSharp`, and `Assets/Plugins/` into `Assembly-CSharp-firstpass`. Predefined assemblies automatically reference every asmdef, so game code sees `Dadeni.Core` with no wiring.

**New gameplay rules belong in `Dadeni.Core` behind a plain data interface, with the MonoBehaviour acting as an adapter.** `ArenaGrid` is the worked example: it implements `IGridTopology` over its `GridCell` dictionary and keeps its old `GridCell`-returning signatures, while the algorithms underneath are coordinate-only and testable.

### Driving the editor from an agent session

The `unityMCP` server (MCP for Unity) controls the running editor and is the intended way to verify work in the real game:

- `refresh_unity(compile="request")` then `read_console(types=["error"])` — compile and check, no editor focus needed.
- `run_tests(mode="EditMode", assembly_names=["Dadeni.Core.Tests"])` + `get_test_job(job_id, wait_timeout=60)`.
- `manage_editor(action="play"/"stop")` — **the real bootstrapper runs**, so the boot sequence is not an obstacle; do not try to bypass it.
- `manage_camera(action="screenshot", include_image=true)` — returns the frame inline. Captures land in `Captures/` (gitignored).
- `execute_code` — arbitrary C# in the editor, the escape hatch for anything else.

`Deckbuilder.EditorTools.DebugScenario` (`Assets/_GameAssets/Scripts/Editor/`) is the scripted way into a known state, because the menu buttons are `CustomButton`s and do not respond to `Button.onClick`:

- `DebugScenario.State()` — one line: play mode, loaded scenes, seed, run phase, room index/type, enemy count. **Poll this instead of sleeping**; scene loads and fades are async.
- `DebugScenario.StartRun(seed, characterId = null)` — boots a seeded run straight into room 0.
- `DebugScenario.ListCharacters()`.

Playing in the editor can mutate the checked-in `GameData.asset` (see GameData below) — check `git status` after a play-mode session.

## Key third-party plugins (`Assets/Plugins/`)

Odin Inspector (Sirenix), DOTween (Demigiant), Easy Save 3, Lean Pool (CW), MyBox (UPM, git), MPUIKit, ParticleImage, Auto Radial Layout (GIGA — drives the skill tree links), Easy Performant Outline, vHierarchy/vInspector, IngameDebugConsole.

## Architecture

### System rules (`.claude/rules/`)

Each system is documented in its own file, loaded automatically when a file matching its `paths` is read. **Nothing loads when you work through `unityMCP`, create a new file or only plan: read the matching rule yourself first.** When a system changes, update its rule file, not this one; this file only holds what every task needs.

| Rule | Covers |
|---|---|
| `ui-stack` | `UIManager`, `CanvasHandler`, `UIContainer`, `AUIElement` |
| `stats` | `StatManager`, definition and instance stats, modifiers, `StatType` |
| `entities` | `Entity`, `EntityModule` lifecycle, `EntityManager`, floating text over units |
| `animation` | `CharacterAnimationSet`, `AnimationMove`, `CastStyle`, card effect delivery, `Projectile`, Animation Lab |
| `camera` | `CameraManager`, per-scene `CameraRig`, zoom and pan, board clicks, shadow distance |
| `art-style` | `PaintedToon` materials, unit models and readability, `PC_Renderer` passes, lighting, Art Style window |
| `run-flow` | `GameFlow`, `RunManager`, entering and leaving combat, `CombatSandbox` |
| `rooms-map` | `MapGenerator`, rooms, doors |
| `randomness` | `RunRandom`, channels, seeds |
| `arena` | `ArenaLayout`, `ArenaGrid`, Arena Editor |
| `enemy-ai` | Intents, `EnemyPlanner`, `EnemyDirector`, enemy archetypes |
| `cards` | `CardConfig`, `CardInstance`, piles, categories, powers and events, conditions, card manipulation |
| `card-authoring` | Card Editor window, `Content/Cards.txt` import and export |
| `traps` | Trap cards, `CombatTraps`, `TrapMap`, triggering on walk and push, trap model and badges |
| `effects` | `EffectConfig`, `EffectModule`, triggers, amounts and durations |
| `action-resources` | AP, MP, Arrows and any other card cost |
| `combat-hand` | `CombatDeckView`: hand, card flights, selection, end of turn, real values on cards |
| `card-layouts` | `CardLayout_Horizontal` and `CardLayout_Grid`, pile viewer |
| `entity-hud` | `EntityHUD` states and morph, outcome preview while aiming, unit hover and outlines |
| `tooltips` | `TooltipSource`, `TooltipCanvas`, card and status tooltips |
| `accent-words` | `AccentText`, `AccentWordLibrary`, icon sprite asset |
| `currency-tracking` | Currencies, tracked values |
| `audio` | `SoundManager`, generated `SoundKeys` |

### Bootstrap
`Utils/Bootstraper.cs` uses `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` on an `async Task`: from any scene other than `InitScene` it disables every GameObject, `await`s `LoadSceneAsync("InitScene")` (so the persistent managers exist before anything else loads), then loads `MenuScene` — or `MainScene` when `cheatSettings.noMenu`. Set `cheatSettings.disableBootStrapper` to work in an isolated scene.

`Bootstraper` only hands over to `GameFlow.Boot()`, which decides where the game starts, in this order: **the combat sandbox** (`CombatSandbox.Instance.BootStraightIntoCombat`, on by default — see `.claude/rules/run-flow.md`), then a run save to resume, then the hub.

### Three ScriptableObject singletons in `Assets/Team Square/Resources/`
`GameConfig`, `GameData`, `GameAssets` — each exposes `static Instance` backed by `Resources.Load<T>("<Name>")`. They are the global service locator for data (`CombatSandbox`, in `.claude/rules/run-flow.md`, follows the same pattern from `Assets/_GameAssets/Resources/`):

- **GameConfig** — tuning + `cheatSettings` (`preventSave`, `startResetData`, `noFTUE`, `noCurrencyRequired`, `noMenu`, `disableBootStrapper`, `debugSeed`) and `uiSettings` (shared button hover/click tween values, and `shieldColor`: **the one blue used for anything about block/shield** — read it from there rather than hard-coding a blue). While the entity has block, `EntityHUD` frames its health bars with it (`BlockFrame`, the fill stays red so health stays readable) and pins the shield icon with the block value on the bar's left end (`Sprites/UI/Icon_Shield.png`, never tinted). **The icon sets the colour**: `shieldColor` is the exact main blue of that icon, so repainting it means copying its new blue into `shieldColor`, which `Tools/ArtStyle/icon_art.py` prints, and pressing `RebuildIconSpriteAsset` on the accent word library. `debugSeed` forces every run onto one seed; leave it empty for a fresh random seed per run.
- **GameAssets** — Odin `[AssetList]`-populated asset arrays (currencies today).
- **GameData** — *the save file*. Persisted with Easy Save 3 (`ES3.Save("GameData", this)` / `ES3.LoadInto`) into the same ScriptableObject instance. Runtime-only fields and `Action`s must be marked `[ES3NonSerializable]`. Writes set `isDirty`; `SaveManager` flushes every 5s and on `OnApplicationQuit`. Because save data loads *into the asset*, playing in the editor mutates the checked-in `GameData.asset` — use `GameData.ResetGameData()` or `cheatSettings.startResetData` to get a clean state.

### MonoBehaviour singletons
Managers derive from MyBox `Singleton<T>`: `Instance` lazily does `FindObjectOfType` and **never auto-creates**, so every manager (`GameManager`, `UIManager`, `SoundManager`, `StatManager`, `EntityManager`, `TutorialManager`, `FadeManager`, `CameraManager`, `FloatingTextManager`, `FlyingParticleManager`, `SaveManager`) must live in a loaded scene. `InitializeSingleton(persistent)` is the opt-in for `DontDestroyOnLoad` + duplicate destruction.

### Pooling
**Pool only high-churn UI; everything else uses `Instantiate` / `Destroy` until the profiler says otherwise.** Pooled today, and nothing else: card views, card trails, floating text, flying particles. Entities, entity HUDs and their status-effect icons, projectiles and every VFX are plain instances — in a turn-based game their spawn cost is invisible, while every pooled type needs its state fully reset on reuse, which is discipline we only pay for where churn justifies it. `Entity.Despawn()` runs every module's `Cleanup` and then `Destroy`s the GameObject; an entity destroyed by a scene unload skips `Cleanup`, so a module that owns something outside its own hierarchy (the HUD lives on `RunCanvas`) must also release it in `OnDestroy`. A short-lived VFX is `Destroy(Instantiate(prefab, ...).gameObject, lifetime)`, with the lifetime serialized beside the prefab reference (`EntityHealthModule._deathVFXLifetime`, `Projectile.m_vfxLifetime`). Instances spawned without a parent land in the active scene, which is `CombatScene` during a fight, so they die with it.

Where pooling is used it is direct Lean Pool: `LeanPool.Spawn(prefab, ...)` / `LeanPool.Despawn(this)`. **No pool setup is needed** — an unknown prefab gets a `LeanGameObjectPool` created on demand in the active scene (our fork used to log an error there; it no longer does). Hand-placed pools (Card and CardTrail under `CombatCanvas`'s `_Pools`) exist only to choose where despawned clones are parented. Never enable **Recycle** on a pool whose clones are owned by something (cards): at capacity it steals the oldest *live* clone from its owner. A pooled object must reset all of its state in its spawn/init path or `IPoolable.OnDespawn` — kill tweens, cancel async loops, clear callbacks (`UIFlyingParticle` cancels its burst loop this way). Never parent a pooled clone under a non-pooled object: destroying the parent destroys the clone behind its pool's back. UI spawners (`FloatingTextManager`, `FlyingParticleManager`) expose a parent Transform field because UI clones must land under a Canvas to render.

## Conventions

- **Showing several cards on a screen always goes through a card layout prefab** (`Prefabs/UI/Card Layouts/`, see `.claude/rules/card-layouts.md`): never spawn and position cards by hand, never put a Unity `LayoutGroup` on them.
- **Card illustrations and the card frame follow `Docs/CardIllustrationStyle.md`**: a cut-out subject over a separate scenery image, generated through Codex and cut by `Tools/ArtStyle/card_art.py`, never Tripo. Read it before making or revising any card art.
- **Every UI element follows `Docs/UIStyle.md`**: the Barrow Stone kit of `Sprites/UI/Kit/`. Read it before adding or restyling any interface.
- **Every text has a `StyledText` with a category** (H1, Body, CardDescription...), which sets its font and size from `TextStyleLibrary`. Never set a font or size by hand, never use auto-size. The categories are in `Docs/UIStyle.md`.
- **Every gameplay icon follows `Docs/IconStyle.md`** (statuses, intents, card info). Read it before making or revising one.
- Serialized private fields use `_camelCase`; method parameters are often `_camelCase`; public SO/data fields are plain `camelCase`.
- Logging goes through the `DrowsyLogger` extension methods on `UnityEngine.Object`: `this.Log(msg)`, `this.LogWarning(msg)`, `this.LogError(msg)` — colored and prefixed with the object name. Prefer these over raw `Debug.Log` in new MonoBehaviours.
- Inspector-visible dictionaries/sets use `Utils.SerializableDictionary` / `SerializableHashSet`.
- Tweening is DOTween; store tweens and `Kill()` them before restarting (see `UIContainer`, `CustomButton`).
- Large numbers are displayed via `NumberFormatter.FormatValue` / `value.ToSmartString()`. Currency amounts are `double` (or `ulong` in `Cost`).
- Functions and variable names should make what they're about obvious
- **Gameplay randomness goes through `RunRandom.GetStream(RandomChannel.X)`, never `UnityEngine.Random` or `CusRandom`** — seed sharing and bug reproduction depend on it. Pick the channel that matches the system you are in, and add a channel rather than borrowing an unrelated one. `CusRandom` / `UnityEngine.Random` stay fine for purely cosmetic effects (VFX, audio pitch, floating text).
- **Domain reload is disabled when entering play mode**, so statics are never reset automatically. Every mutable `static` field must be cleared by a static method marked `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, which runs before any scene loads on each play. The exception is a `UnityEngine.Object` static that is only ever read through `if (x == null)`: Unity's overloaded `==` reports a destroyed object as null, so it self-heals (this is why MyBox `Singleton<T>` and the cached `Material` statics survive). `??`, `is null` and `?.` do *not* — they are plain C# checks and see a stale reference. Assets from `Resources.Load` are never destroyed, so they self-heal in no case at all and always need the explicit reset.
- Never write any comment
- Input goes through the new Input System: the project is `activeInputHandler: 1` (new input only), so legacy `Input.*` calls compile fine and throw at runtime — never reintroduce them.
- Odin inspector-customization attributes are forbidden — `[ShowIf]`, `[InlineEditor]`, `[TitleGroup]` and every other group, and anything else that changes how the inspector is laid out or displayed — because inspector customization is handled elsewhere since the tool's latest version. Remove them when touching a file. The layout and visibility rules live in Odin Visual Designer files, `Assets/Plugins/Sirenix/Odin Inspector/Visual Designer/Saved/*.ovdf` (plain text, one per type, inherited by subclasses): that is where to put a `ShowIf` or a group, and fields that have an `Upgraded` twin go in `CardConfig`'s left and right columns. Odin `[Button]` is allowed for editor-invocable actions, debug helpers included.
- Avoid GetComponent in awake as it hides the responsability of getting the component. Always serialize what need to be there and use [RequireComponent], [Required] and Reset() to help with getting it

## Known hazards

- A **baked NavMesh stored inside a scene** forces that whole scene file to binary, because `NavMeshData` prefers binary serialization — even with `m_SerializationMode: 2` (ForceText). Bake through the editor, or, when baking from script, follow it with `AssetDatabase.CreateAsset(surface.navMeshData, "Assets/.../<SceneName>/NavMesh-<object>.asset")` so the data lives in its own asset and the scene stays diffable (this is how `MainScene/NavMesh-Ground.asset` and `MenuScene/NavMesh-HubGround.asset` exist).

- `GameData.SpendCurrency` indexes `currencies[currency]` after an `||` with `noCurrencyRequired`, so enabling that cheat for a currency that was never added throws. `ResetCurrencies()` seeds every key from `GameAssets`.
- Every runtime file that touches `UnityEditor` is wrapped in `#if UNITY_EDITOR` (verified). Keep it that way — an unguarded `using UnityEditor;` compiles fine in the editor and only fails at player-build time.
- To verify compilation without the editor: Assembly-CSharp can be compiled headlessly with Unity's Roslyn (`dotnet "<UnityRoot>/Editor/Data/DotNetSdkRoslyn/csc.dll" @rsp`), feeding it the `HintPath` references and `DefineConstants` from the generated `Assembly-CSharp.csproj` plus `Library/ScriptAssemblies/*.dll` (excluding `Assembly-CSharp*.dll`). Useful when the editor holds the project lock.
