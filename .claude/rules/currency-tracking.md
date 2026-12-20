---
paths:
  - "Assets/Team Square/Currency/**"
  - "Assets/Team Square/ValueTracker/**"
  - "Assets/Team Square/General/**"
---

### Currency
`CurrencyAsset` (SO) wraps the `Currency` enum plus icon / display name / TMP sprite tag. `GameData.currencies` is keyed by the **enum**, so renaming or reordering `Currency` members invalidates existing saves. Currency gains can auto-feed tracked values via `CurrencyAsset.trackedValuesWithCurrencyGained`.

### Tracked values
`TrackedValueType` (enum) → `GameData.trackedValues`, with `GameData.OnTrackedValueChanged` as the broadcast hook. New metrics = new `TrackedValueType` entries (they are auto-seeded in `ResetGameData`).
