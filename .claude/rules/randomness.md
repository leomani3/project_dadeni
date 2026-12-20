---
paths:
  - "Assets/_GameAssets/Scripts/Core/Random/**"
  - "Assets/_GameAssets/Scripts/Core/Map/**"
  - "Assets/_GameAssets/Scripts/Core/Grid/GridPathfinder.cs"
  - "Assets/_GameAssets/Scripts/RunManager.cs"
  - "Assets/_GameAssets/Scripts/Run/**"
  - "Assets/Team Square/Utils/CusRandom.cs"
---

### Run randomness (`_GameAssets/Scripts/Run/`)
**Every gameplay-affecting random draw must go through `RunRandom`.** A run is defined by a single seed, so a player can share a seed string and another player gets the identical run.

`RunRandom` is a static, seed-owning service: `Initialize(seed)` at run start, then `GetStream(RandomChannel.X)` anywhere. `RandomChannel` (`Map`, `Encounter`, `CardReward`, `Treasure`, `Shop`, `Event`, `Combat`) splits the seed into **one independent `RandomStream` per domain**, derived via `RandomStream.Mix(seed, channel)`. The channels exist so that consuming a draw in one system never shifts another system's sequence — add a die roll to shop pricing and the map for a given seed stays byte-identical. Adding a channel is free; reordering or renumbering `RandomChannel` invalidates every existing seed.

`RandomStream` (`Team Square/Utils/`) is a SplitMix64 generator — deliberately *not* `System.Random` or `UnityEngine.Random`, whose sequences are not guaranteed stable across platforms and engine versions, which would break seed sharing. It exposes `Value`, `Range`, `Chance`, `Pick`, `Shuffle`. `RunRandom.GetStream` throws if called before `Initialize`, and its statics are cleared on `SubsystemRegistration`.

Seeds are base-34 strings (`0-9A-Z` minus `I` and `O`, the two that read as `1` and `0` — `S` *is* in the alphabet); `ParseSeed` falls back to hashing so any typed word is a valid seed. Seed precedence in `RunManager.StartRun(seed)`: explicit argument → `GameConfig.cheatSettings.debugSeed` → fresh random seed.

`Utils/CusRandom` and raw `UnityEngine.Random` remain acceptable **only for cosmetic, non-reproducible effects** — VFX jitter, floating-text offsets, spawn rotation, audio pitch. Anything a player could replay or a bug report could reference belongs on a channel.

`GridPathfinder` no longer reaches for a stream itself: `TryFindPath` takes an optional `RandomStream`, where `null` means the deterministic exploration order. `ArenaGrid.FindPath` passes `RunRandom.GetStream(RandomChannel.Combat)` when its `_randomize` flag is set, so the decision now lives at the call site and the algorithm stays testable. Prefer that shape — an injected stream, never a static lookup — for any new Core code.
