---
paths:
  - "Assets/_GameAssets/Scripts/Editor/Card*"
  - "Assets/_GameAssets/Scripts/Cards/CardConfig.cs"
  - "Assets/_GameAssets/Scripts/Cards/PlayableConfig.cs"
  - "Assets/_GameAssets/Scripts/Cards/Actions/**"
  - "Assets/_GameAssets/Scripts/Cards/Conditions/**"
  - "Assets/_GameAssets/Objects/Cards/**"
  - "Content/Cards.txt"
---

### Card Editor (`Deckbuilder/Card Editor`)
`Editor/CardEditorWindow.cs` (styles in the `.uss` beside it) is where cards are authored; double-clicking a `CardConfig` opens it. Library on the left, rules and actions in the middle with base and upgraded side by side, the real `Card.prefab` and an isometric zone diagram on the right.

- **It edits the same `CardConfig` data through `SerializedObject`**, so undo works. Green marks what the upgrade changes; actions are compared by position in the list.
- **Zones are edited as distances in cells**: the window shows `range.y - 1` as the far distance, because the rules read `range.y` as a size.
- A new `CardAction` or `CardCondition` subclass appears by itself, with its fields. `ShowIf` rules are read from the Odin Visual Designer files, whose condition must name a property. Rarely used fields go in `OptionFields`, hidden while they hold their default.
- **A new per-variant field on `CardConfig` must be added by hand**: a rule row, and `VariantProperties` for `Reset to base`.
- `CardEditorWindow.Validate()` (menu `Deckbuilder/Cards/Validate`) returns the problems of every card. An action's object references are all considered required.

### The card table (`Content/Cards.txt`)

`Assets/_GameAssets/Scripts/Editor/CardTable.cs` moves the rules half of every `CardConfig` between the assets and one readable text file. Menu items live under `Deckbuilder/Cards/`; from an agent session call `CardTable.Export()` / `CardTable.Import(dryRun)` through `execute_code`.

- **`Export()`** writes every card to `Content/Cards.txt` (LF endings, so edits from any tool diff cleanly).
- **`Import(true)`** parses, validates and reports which cards *would* change, touching nothing.
- **`Import(false)`** applies, then `SaveAssets`.

**Editing that file and importing is the intended way to do a balance pass or add content in bulk** — it is far faster than one inspector per card and the diff is reviewable. The project currently ships four cards (`Objects/Cards/`): `card.attack`, `card.block`, `card.piercing_shot` (costs Arrows) and `card.nock` (costs AP, gives Arrows), which make up the Ranger's starting deck.

Rules of the format:

- Export and import share one formatter, so **export → import → export is byte-identical**. If a round trip ever changes the file, that is a bug in `CardTable`, not in the data.
- `cost` is an amount followed by an `ActionResourceConfig` asset name (`cost 1 ActionPoints`, `cost 1 Arrows`). Every card must name one.
- Only cards whose rendered text differs are written, so untouched assets keep their timestamps.
- It carries **rules only**, plus one presentation field: `cast`, the card's `CastStyle`, because it is an enum that reads well in a balance pass. The `m_illustration...` fields and `m_id` are never written.
- **Import never creates or deletes assets.** An id in the file with no asset is an error; an asset missing from the file is an error. Add the `CardConfig` in Unity first, then export.
- **Any error aborts the whole import** and writes nothing, so a bad balance pass cannot half-apply. Messages carry the line number and card, e.g. `line 37 (card.block/base): GainBlockCardAction has no field 'blok'. Known fields: targetTeams, block.`
- Fields are discovered by reflection **up the whole inheritance chain**, so a private `[SerializeField]` on a base class (`EntityCardAction.m_targetTeams`) is included. A new `CardAction` subclass needs no work here — it appears automatically.
- Asset references (`EffectConfig`, `Entity` prefabs) are written by **asset name** and resolved by exact name match; two assets with one name is an error telling you to rename.
- `Team` is a bit-combination enum without `[Flags]`, so values render as `Ally|Enemy`. The formatter decomposes any bit enum this way.
- Rewriting a card regenerates the `rid` values of its `[SerializeReference]` actions. That is harmless churn in the `.asset` diff and only happens for cards that actually changed.
