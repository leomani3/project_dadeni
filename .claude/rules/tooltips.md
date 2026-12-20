---
paths:
  - "Assets/_GameAssets/Scripts/UI/Tooltips/**"
  - "Assets/_GameAssets/Scripts/Entities/EntityHoverModule.cs"
  - "Assets/_GameAssets/Scripts/Effects/EffectConfig.cs"
  - "Assets/_GameAssets/Scripts/Enemies/EnemyIntentModule.cs"
  - "Assets/_GameAssets/Prefabs/UI/Tooltip*.prefab"
---

### Tooltips (`_GameAssets/Scripts/UI/Tooltips/`)
A hoverable thing carries a `TooltipSource`, which returns an ordered list of `TooltipContent` (title + body) and the screen rect to sit beside. `ShowTooltips` / `HideTooltips` act instantly, and the `HoverTooltipSource` subclass calls them on pointer enter/exit. They go through `TooltipCanvas` (under `UIManager`, sorting order 5000: above every canvas, below the fade, never blocking raycasts). While a source is hovered the canvas re-reads it every `LateUpdate`, so content changes and moving sources are followed with no notification; an empty list shows nothing. The stack goes right of the source when it fits, otherwise on the side with more room, is clamped to the screen, and wraps into further columns when taller than the screen.

- `UITooltip` — fixed tooltips authored on a UI element (or given through `SetTooltips`). The element needs a raycast-target `Graphic`.
- `EntityStatusTooltip` (on `Enemy.prefab` and `Player.prefab`, driven by `EntityHoverModule`) — docked (`TooltipSource.IsDocked`) at `TooltipCanvas.m_dockedTopRight` instead of beside the unit, so it never covers the board. The enemy intent sentence comes first, then one tooltip per effect, then one per accent word those bodies mention that has no tooltip in the list yet. Its `m_sideMargin` (world units) keeps them clear of the model and its HUD.
- `CardTooltip` (on `Card.prefab`) — first a full preview of each card the actions create (`CardAction.TryGetReferencedCard`: added cards and transform results), then one tooltip per distinct accent word of the card description, in reading order. While one of the card's info plates (`CardInfoPlate`) is hovered, that plate's tooltip replaces them all, at the same place beside the card. `CombatDeckView` drives it from its hovered view, so it hides while a card is dragged or selected.

A `TooltipContent` is either text or a card. `TooltipCanvas` keeps its own unpooled `Card` views for the latter, because it moves their anchors, and lays both out in one stack. Card previews show real values like the hand, using the hovered card's caster. `m_cardSize` is the size of a card in its `Full` form, so cards line up with the text tooltips; `CardTooltip.m_bounds` is the card's body, and `m_boundsHorizontalInset` brings every card's tooltips closer.

`TooltipView` (`Prefabs/UI/Tooltip.prefab`) has one fixed text width for every tooltip, so a stack lines up; its text width plus twice its horizontal padding equals `m_cardSize.x`, so text tooltips are exactly as wide as card previews. Its height follows the text. Titles and bodies go through `AccentText`, so accent words bring their own colour and icon. `EffectConfig` descriptions are format strings: `{0}` amount, `{1}` value of the first number change without its sign, `{2}` both multiplied, with .NET formats allowed (`{2:+0;-0}`).

**An accent word's tooltip** is titled with its first spelling. For an effect it is its general description (`{0}` value of the first number change without its sign); otherwise the `actionResource`'s description (`{0}` gain per turn end), else the entry's own `tooltip` text. A word with no text has no tooltip: Action Points has no `actionResource` on its entry for that reason, so it is accented only. Placeholder values are tinted with `uiSettings.tooltipValueColor`, through `TooltipContent.FormatBody`.
