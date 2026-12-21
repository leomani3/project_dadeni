---
paths:
  - "Assets/_GameAssets/Scripts/UI/**"
  - "Assets/_GameAssets/Scripts/Core/Cards/CardArrangement.cs"
  - "Assets/_GameAssets/Prefabs/UI/Card Layouts/**"
---

### Card layouts (`_GameAssets/Scripts/UI/CardLayouts/`)
**Any screen that lines up cards drops in one of the two prefabs of `Prefabs/UI/Card Layouts/`**, never a hand-made layout: `CardLayout_Horizontal` (one centred row, overlapping once it is wider than its rect) and `CardLayout_Grid` (columns deduced from its width, incomplete rows aligned left, vertical scroll). Resize the instance's rect and override card scale, spacing or max columns on it; selecting it outlines the cards in the Scene view. Both follow their rect when it is resized.

`Show(cards)`, `Add`, `Remove` and `Clear` own the pooled `Card` views, hover scale and tooltips. The screen listens to `onCardClicked` / `onCardHoverChanged` and calls `SetEmphasized` on its selected cards. **`Clear` a layout before its screen is destroyed**, since it parents pooled clones. A view owned elsewhere (the picked cards of the hand) only borrows the positions, through `GetWorldPosition`.

**A hovered card always ends at scale 1.13, in every layout and in the hand, the same as `TooltipCanvas.m_scale`, so its text matches its tooltips.** The prefabs rest at 0.9 with an `m_hoverScale` of 1.2556, which multiplies the card scale: overriding one on an instance means changing the other. Hover wins over emphasis, so a picked card still grows to be read. The picked cards of a hand choice stay at 1, because `CombatDeckView` does not enlarge them on hover.

Unity's `LayoutGroup`s are not used on cards: they overwrite the anchors of pooled views and fight their tweens. The positions are `CardArrangement` in `Dadeni.Core`.

| Where | Layout | Component |
|---|---|---|
| Picked cards of a hand choice | `CardLayout_Horizontal` (positions only) | `CombatDeckView._pickedRow` |
| Pile choice, cards fitting in one row | `CardLayout_Horizontal` | `CardChoiceView._pileRow` |
| Pile choice, more cards | `CardLayout_Grid` | `CardChoiceView._pileGrid` |
| Pile viewer | `CardLayout_Grid` | `CardPileView._grid` |
| Card reward choice | `CardLayout_Horizontal` | `CombatRewardView._cardChoiceRow` |

Minimal use: `_layout.onCardClicked += HandleCardClicked; _layout.Show(cards);` and later `_layout.Clear();`. Keep the table up to date when a screen starts using one.

**Clicking a combat pile opens `CardPileView`** (draw, discard, exhaust), which closes only with its button or Escape, and follows the pile while open. `CombatDeck.GetCardsForDisplay` orders it: the draw pile sorted so its real order stays hidden, the others most recent first. While it is open `CombatManager.IsViewingPile` blocks the board, the hand and the hotkeys. It cannot open during a card choice, and a choice closes it.
