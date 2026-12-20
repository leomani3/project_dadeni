---
paths:
  - "Assets/Team Square/SoundLibrary/**"
---

### Audio
`SoundManager` (pooled `AudioPlayer`s, dedicated music/ambient players, per-sound throttling) plays entries from a `SoundLibrary` by the `SoundKeys` enum. **`Team Square/SoundLibrary/Scripts/SoundKeys.cs` is generated** — an Odin `[Button]` on `SoundLibrary` rewrites that exact file from the library's entries. Never hand-edit it; edit the library and regenerate.
