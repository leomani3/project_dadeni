# UI style: Barrow Stone

Every interface element belongs to one hand-inked kit of dark slate, torn cloth and iron. The sprites are in `Assets/_GameAssets/Sprites/UI/Kit/`, and their masters in `Tools/ArtStyle/UISources/`.

## Rules

- **The interface stays quiet, so cards and units stand out.** A panel is a near-black shape with a broken silhouette and a barely visible edge, not a bright frame.
- **Only titles use the mid tone**, a muted slate-blue cloth, with cream text (`#ECE0BC`).
- **Strong colour means something**: red is the one main action of a screen, amber is what is selected, and content brings its own colours. Never recolour an element just to make it pop.
- **Ornament marks importance.** Knotwork belongs to cards and large panels only.
- **A card choice has no window**: the cards sit on the dimmed scene.
- One red button per screen at most. Every other button is the slate one.

## Elements

| Sprite | Use | In the game |
|---|---|---|
| `UI_Primary` | Main action | End Turn, Lock in, Confirm |
| `UI_Secondary` | Any other button | End Combat, View board, Close, Complete room |
| `UI_Banner` | Large announcement | Turn banner |
| `UI_Header` | Title of a screen or section | Pile viewer, card choice prompt |
| `UI_Tooltip`, `UI_TooltipNegative` | Tooltip slab, and its dark red version for negative effects | `Tooltip.prefab`, detailed `EntityHUD` panel |
| `UI_Panel` | Large window | Combat rewards list |
| `UI_Dialog`, `UI_Plate` | Dialogue box and the speaker's name | not used yet |
| `UI_Row`, `UI_RowOn` | List row, normal and selected | Combat reward rows |
| `UI_Slot`, `UI_SlotOn` | Icon slot, normal and selected or triggered | Status effects on the unit HUD |
| `UI_Portrait`, `UI_Counter`, `UI_Tag`, `UI_Divider`, `UI_Close` | Portrait frame, round counter, price tag, separator, close button | not used yet |

The card frame is described in `CardIllustrationStyle.md`. The piles show `CardFrame_Pile`, a small card back.

## Fonts

Piazzolla is the only font of the game, for titles and text. It covers English, French, German, Italian, Spanish, Brazilian Portuguese, Polish and Russian.

| Font asset | Use |
|---|---|
| `Piazzolla-Black SDF` | Titles, buttons, banners, card names |
| `Piazzolla-Black_Outlined` | Numbers and titles over art: costs, health, statuses, floating text, tooltip titles |
| `Piazzolla-Medium SDF` | Text, and the TextMesh Pro default. Its bold is `Piazzolla-Bold SDF` |
| `Piazzolla-Bold SDF` | Bold words inside text only |

- Never set the Bold style on a Black asset: it only smears the letters.
- Write labels in sentence case ("End turn"), not in capitals.
- The `.ttf` files are modified: static weights, tighter line height and a wider word space, because TextMesh Pro reads neither variable fonts nor spacing settings per font. Rebuild them from the Google Fonts file `Piazzolla[opsz,wght].ttf` with `python Tools/ArtStyle/build_fonts.py <file>` (needs `fonttools`).
- Chosen for later, not in the project yet, as title / text: Noto Serif SC Black / Noto Sans SC for Simplified Chinese, Kaisei Tokumin ExtraBold / Noto Sans JP for Japanese, Hahmlet ExtraBold / Noto Sans KR for Korean. Swap the pair with the language instead of mixing them as fallbacks, because Chinese and Japanese draw the same characters differently.

## Text styles

**Every text has a `StyledText` component with one category, which sets its font, size and line spacing.** The values are in `Resources/TextStyleLibrary.asset`: edit them there and the whole game follows. Never set a font or size on a label by hand. Colour and alignment stay on the label.

| Category | Font, size | Use |
|---|---|---|
| `Display` | Black 58 | Full-screen announcement: turn banner |
| `H1` | Black 38 | Title of a screen, choice prompt |
| `H2` | Black 28 | Section title, message standing alone on a screen |
| `H3` | Black outlined 20 | Title of a small element: tooltip, tag |
| `Body` | Medium 20 | Any text to read: tooltips, tutorial. Same size as `CardDescription`, so a hovered card and its tooltips match (both are shown at 1.13) |
| `Button` | Black 28 | Every button |
| `CardTitle` | Black outlined 20 | Card name, cream, so it reads on every rarity's banner |
| `CardDescription` | Medium 20, tight lines | Card text |
| `CardCost` | Black outlined 38 | The cost in a card's corner badge |
| `NumberLarge` | Black outlined 28 | Resources, pile counts, currencies |
| `NumberMedium` | Black outlined 24 | Secondary numbers: maximums, prices, card range and area |
| `NumberSmall` | Black outlined 18 | Numbers over units: health, block, intents, stacks |
| `FloatingCritical`, `FloatingNumber`, `FloatingMessage` | Black outlined 56, 40, 34 | Floating text, picked by `FloatingTextConfig` |

- **Auto-size is forbidden**: two elements of the same kind always have the same text size. When a text does not fit, shorten it or enlarge its box.
- A card description holds five lines. A sixth runs into the corner ornaments, so shorten the wording or split the card.
- Sizes are for a 1920 x 1080 canvas. 18 is the minimum for text to read, and 15 for numbers.
- Use an existing category before adding one. A new one is for a new role, never for a size in between.

## Using one in Unity

- Banners, headers, plates, tags and buttons are sliced **in width only**. Set `Pixels Per Unit Multiplier` to the sprite's height divided by the height of the rect, or their ends get squashed: 108 / 88 for the current buttons.
- The tooltip, dialog, panel, rows and slots are sliced both ways. The tooltip uses a multiplier of 3. Its edge is a lighter slate than the other panels (about #6C799A), because it is the only one shown on top of cards and other elements.
- A disabled button is darkened by the `Button` colour tint (0.45, 0.45, 0.5), never faded, so the board does not show through.

## Adding an element

```powershell
python Tools/ArtStyle/generate_ui_kit.py generate tabs "Exactly two elements side by side: (1) one tab..., (2) the same tab when selected..."
```

Look at the raw sheet in `Captures/ui_kit/raw/`, then cut each element, which also copies the kit into the project:

```powershell
python Tools/ArtStyle/generate_ui_kit.py cut Captures/ui_kit/raw/tabs.png tab --box 0 0 768 1024
```

Give the new sprite the import settings of `UI_Primary`, with its own borders. Show a direction to the user before making a whole set.
