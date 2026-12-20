---
paths:
  - "Assets/_GameAssets/Scripts/Text/**"
  - "Assets/_GameAssets/Scripts/Core/Text/**"
  - "Assets/_GameAssets/Scripts/Effects/EffectConfig.cs"
  - "Assets/_GameAssets/Scripts/Cards/CardText.cs"
  - "Assets/_GameAssets/Scripts/Cards/CardInstance.cs"
  - "Assets/Team Square/FloatingText/**"
  - "Assets/_GameAssets/Resources/AccentWordLibrary.asset"
---

### Accent words (`_GameAssets/Scripts/Text/`)
`AccentWordLibrary` (a `Resources` singleton, `Assets/_GameAssets/Resources/AccentWordLibrary.asset`) is where accented words are defined, **except effects: every `EffectConfig` is an accent word by itself**, with its name, other spellings and icon, and must not be listed in the library. Each entry has its spellings (singular, plural, abbreviation), a colour source (the library's default gold, a custom colour, the shared `shieldColor`, or an `ActionResourceConfig`'s colour, so those two are never copied), and an optional icon sprite, always drawn in its own colours.

**A label opts in by carrying an `AccentText` component**, which installs itself as the label's TMP `textPreprocessor`. **Whether icons show is the caller's choice, made per call**: `accentText.SetText(text, withIcons)`, so the same word can appear with its icon in one place and without it in another; there is no per-word or per-label setting. Icons always come after the word. For now every caller shows icons and every word uses the library default colour: card descriptions pass `true`, and the `showIcons` parameter of `QueueFloatingText` / `SpawnWorldText` / `SpawnScreenText` defaults to `true`. Text authored in the inspector or assigned to the label's `.text` is accented too, with the icon choice of the last `SetText` (none by default). Callers never write accent tags themselves. TMP only runs the preprocessor for `.text` and the serialized text, not for `SetText` calls that bypass it.

Matching is `AccentWordMatcher` in `Dadeni.Core`: case-insensitive, whole words only, longest spelling first, ignoring the inside of rich-text tags. **An explicit `<color>` wins** (the rest-site upgrade green stays green; the word only gains its icon), and `<noparse>` opts a word out. **A card name written in a text goes through `CardInstance.AccentedName`**, which tags it `<card>`: it gets the library default colour and is never read as an accent word, so a card named Block shows no block icon or tooltip. Only `AccentText` labels understand the tag.

**A card description never writes the name of a resource**: it goes through `ActionResourceConfig.BuildIcons(count)`, which repeats the icon once per point ("You gain" then two arrow icons). Each is an `<icon>` tag around the word, which the label draws as the icon alone while keeping the word's tooltip. So every resource needs an entry in the library with its display name, its `<Resource>_Icon` sprite and its `ActionResourceConfig`.

Icons are packed into one generated TMP sprite asset, `Resources/Sprite Assets/AccentWordIcons`, which must stay in a `Resources/Sprite Assets` folder because TMP loads it by name. **Never edit it by hand.** It rebuilds itself when the set of icons changes; press `RebuildIconSpriteAsset` on the library after changing icon scale or offset, or repainting a sprite. Icons are addressed by sprite name, so two different icons may not share one.
