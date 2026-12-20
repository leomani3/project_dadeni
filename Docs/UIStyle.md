# UI style: Barrow Stone

## Fonts

Piazzolla is the only font of the game, for titles and text. It covers English, French, German, Italian, Spanish, Brazilian Portuguese, Polish and Russian.

| Font asset | Use |
|---|---|
| `Piazzolla-Black SDF` | Titles, buttons, banners, card names |
| `Piazzolla-Black_Outlined` | Numbers and titles over art: costs, health, statuses, floating text, tooltip titles |
| `Piazzolla-Medium SDF` | Text, and the TextMesh Pro default. Its bold is `Piazzolla-Bold SDF` |
| `Piazzolla-Bold SDF` | Plain numbers |

- Never set the Bold style on a Black asset: it only smears the letters.
- Write labels in sentence case ("End turn"), not in capitals.
- The `.ttf` files are modified: static weights, tighter line height and a wider word space, because TextMesh Pro reads neither variable fonts nor spacing settings per font. Rebuild them from the Google Fonts file `Piazzolla[opsz,wght].ttf` with `python Tools/ArtStyle/build_fonts.py <file>` (needs `fonttools`).
- Chosen for later, not in the project yet, as title / text: Noto Serif SC Black / Noto Sans SC for Simplified Chinese, Kaisei Tokumin ExtraBold / Noto Sans JP for Japanese, Hahmlet ExtraBold / Noto Sans KR for Korean. Swap the pair with the language instead of mixing them as fallbacks, because Chinese and Japanese draw the same characters differently.
