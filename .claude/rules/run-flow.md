---
paths:
  - "Assets/_GameAssets/Scripts/GameFlow*.cs"
  - "Assets/_GameAssets/Scripts/RunManager.cs"
  - "Assets/_GameAssets/Scripts/Run/**"
  - "Assets/_GameAssets/Scripts/Hub/**"
  - "Assets/_GameAssets/Scripts/Combat/CombatManager.cs"
  - "Assets/_GameAssets/Scripts/Combat/CombatSandbox.cs"
  - "Assets/_GameAssets/Scripts/Editor/DebugScenario.cs"
  - "Assets/Team Square/Managers/Scripts/GameManager.cs"
  - "Assets/Team Square/Managers/Scripts/SaveManager.cs"
  - "Assets/Team Square/Utils/Bootstraper.cs"
---

### Run lifecycle
`GameManager.StartRun()` / `ResetRun()`: fade → `LeanPool.DespawnAll()` + despawn tutorials → deplete `gameSettings.resetedCurrency` → `GameData.ResetRun()`. `OnRunStart` / `OnRunEnd` are the hooks for game code. `GameManager` is `partial`, so run logic specific to the deckbuilder belongs in a second file under `_GameAssets/Scripts/`.

`RunManager` (persistent, InitScene) owns the deckbuilder run; the player entity itself belongs to `GameFlow`, which spawns it under itself so it survives scene loads. **`GameFlow` owns combat entry and exit**, because combat can be reached from a run or from the sandbox: `GameFlow.CombatEnemyPrefabs` is the enemy list `CombatManager.Start` reads (together with `GameFlow.Player`), and `GameFlow.EndCombat()` is what `CombatManager.EndCombat` calls — it routes to `RunManager.ReturnFromCombat()` during a run and to `RestartSandboxCombat()` in the sandbox. `RunManager.StartCombat(enemyPrefabs)` fills that list and the player's pose, deactivates every active MainScene root and **additively** loads `CombatScene`; `CombatManager.Start` makes its own scene active (so pooled combat spawns land in CombatScene and die with it), spawns the enemies on the grid and places the player. `RunManager.ReturnFromCombat` unloads `CombatScene`, reactivates MainScene's roots, restores the player pose and only then calls `Player.OnCombatExit()` (the NavMeshAgent warp needs MainScene's `NavMeshSurface` re-enabled). MainScene state — the current room included — survives combat. The camera needs no hand-restoring: CombatScene's `CameraFocusPoint` parks the focus anchor on the authored arena point, and `ReturnFromCombat` calls `FollowTarget(Player.transform)` to hand the view back to the player.

`GameFlow.IsInGameplay` (`Run` or `SandboxCombat`) is what `RunCanvas` and `EntityHUDModule` gate on, so the HUDs and the run canvas work in both. `RunCanvas` hides its complete-room button outside `Run`, since it drives `RunManager.CurrentRoom`.

### Combat sandbox (`_GameAssets/Scripts/Combat/CombatSandbox.cs`)
`CombatSandbox` is a fourth `Resources` singleton (`Assets/_GameAssets/Resources/CombatSandbox.asset`) and **the way to work on combat**: with `_bootStraightIntoCombat` on, pressing Play loads `CombatScene` directly — no menu, no hub, no map, no save — with one enemy family drawn at random from the asset's list and **the starting deck of the character it points at**. Edit the asset to change the fight: `_character`, `_seed` (empty for a fresh seed each boot), `_enemyFamilies` (one is drawn per fight; keep a single one to always fight it) and `_forcedEnemies` (Entity prefab + count, empty by default; when filled it replaces the family), plus an Odin button for `ForceSinglePrefab`. `BuildDeck()` expands `_testDeck` when it holds any entry, otherwise `_character.StartingDeck`. `_testDeck` is the place to try new cards without touching the character's real starting deck; empty it to fight with that deck again. It currently holds the push and pull test deck. Clearing the flag restores the normal save/hub boot.

In the sandbox the deck comes from the asset rather than `RunState`, so `GameFlow` loads it into `PlayerDeckModule` and refills health itself. **Ending combat restarts it** (fade → `LeanPool.DespawnAll()` → respawn the player → reload `CombatScene`) instead of returning to a room, which is the iteration loop. From an agent session `DebugScenario.Sandbox()` prints the loadout, `DebugScenario.StartSandboxCombat()` restarts the fight, and `DebugScenario.State()` now also reports the flow state, combat phase, active entity, living enemies and the hand/draw/discard counts.
