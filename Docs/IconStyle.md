# Gameplay icons

**Status: direction validated on 2026-12-20.** Covers status effects, enemy intents, the small card information, the lethal skull and the coin. They belong to the same dark fairy-tale comic world as the card illustrations (`Docs/CardIllustrationStyle.md`), simplified because they are shown between 16 and 40 px.

## The look

- **Shape**: one huge simple silhouette, recognisable at 24 px. Few details, all of them thick.
- **Colour**: one dominant saturated colour per icon, in two or three flat tones with hard edges and blue-violet shadows.
- **Line**: very thick black outline, closed all around.
- **Never**: a rim light or any pale or orange stroke inside the outline, texture, soft glow, text.

| Icon | File | Drawing |
|---|---|---|
| Block, block intent | `Sprites/UI/Icon_Shield` | Plain azure shield. The block value is written on it, so its face stays empty. |
| Damage, every attack intent | `Sprites/UI/Icon_Damage` | Short broad red sword. |
| Buff intent | `Sprites/UI/Intent_Buff` | Teal green up arrow with a chevron. |
| Debuff intent | `Sprites/UI/Intent_Debuff` | Violet down arrow with a chevron. |
| Push | `Sprites/UI/Icon_Push` | Four golden yellow arrows pointing outward. |
| Pull | `Sprites/UI/Icon_Pull` | Four turquoise arrows pointing inward. |
| Strength | `StatusEffects/Strength` | Orange raised fist. |
| Weak | `StatusEffects/Weak` | Lavender grey broken sword. |
| Dexterity | `StatusEffects/Dexterity` | Cyan shield with a white up arrow. |
| Frail | `StatusEffects/Frail` | Grey-blue cracked shield with a missing chunk. |
| Vulnerable | `StatusEffects/Vulnerable` | Crimson split heart. |
| Poison | `StatusEffects/Poison` | Acid green droplet with a skull face. |
| Double Damage | `StatusEffects/DoubleDamage` | Two crossed red swords. |
| Bulwark | `TriggeredEffects/Effect_BlockOnAttack` | Azure shield behind a red sword. |
| Onslaught | `TriggeredEffects/Effect_DamageBurst` | Orange and yellow burst. |
| Lethal | `Sprites/UI/Icon_Skull` | Bone white skull. |
| Coin | `T_Icon_Coin_Outlined` | Gold coin with a triquetra. |
| Ignores line of sight | `Sprites/UI/Icon_IgnoresSight` | Cream eye under a red bar. |
| Effect zones | `Sprites/UI/Zone_*` | Isometric tiles or disc, greyscale because the card prefab tints them. |

## Resource badges

Action Points, Movement Points and Arrows are **abstract badges that hold a number**: one plain shape with a wide calm face, over a darker back layer. They are deliberately simpler than the icons above.

| Resource | Shape | Back layer |
|---|---|---|
| Action Points | Cyan diamond. Also the icon of the Energized effect. | Grows and shrinks |
| Movement Points | Green chevron pointing right | Slides forward |
| Arrows | Orange arrowhead, without a shaft because a thin shape cannot hold a number | Shoots up |

- **Finish: hand-painted ink wash**, validated on 2026-12-20 over flat vector shapes. Rough brush outline with small nicks, two or three painted tones, one loose light swipe at the upper left, a few ink hatch marks on the shadow side. The centre of the face stays calm for the number. Badges are the exception to the "no texture, no pale stroke" rule above.
- The painted sheet is `Tools/ArtStyle/IconSources/resource_badges.png`: faces on the top row, back layers below, one column per resource. Its prompt is `BADGES` in `generate_icons.py`. To repaint it, run this from the user's terminal, which overwrites the sheet:

  ```powershell
  python Tools/ArtStyle/generate_icons.py resource_badges Tools/ArtStyle/IconSources/resource_badges.png
  ```

- `Tools/ArtStyle/generate_resource_badges.py` cuts that sheet into both layers of each badge (`Sprites/UI/Resources/<Resource>_Face` and `_Back`), both flattened for use in text (`_Icon`), and `Effect_Energized`. It needs Pillow. `BOXES` sets where each layer sits on the shared canvas, so they line up when stacked.
- **Badges are never animated**, in the combat panel, on cards and in text.
- A card description shows the icon once per point and never writes the resource's name.
- The resource's `m_color`, used for text, stays close to the main colour of the face.
- A new resource needs its own outline, not only its own colour, so a cost reads without its number.

## The block colour

`GameConfig.uiSettings.shieldColor` is the exact main blue of `Icon_Shield`: the icon decides, the setting follows. `icon_art.py` evens out that blue and prints it. That sprite is imported uncompressed so the colour stays exact.

## Making an icon

1. Describe it in `SHEETS`, in `Tools/ArtStyle/generate_icons.py`. A sheet holds nine icons, or one.
2. Generate it through Codex, from the user's terminal, with an existing sheet as the style reference:

   ```powershell
   python Tools/ArtStyle/generate_icons.py weak Tools/ArtStyle/IconSources/icons_1.png
   ```

   The raw sheet lands in `Tools/ArtStyle/IconSources/`, on flat magenta.
3. Cut everything into a preview folder that exists and check it at 16, 24 and 40 px (needs Pillow):

   ```powershell
   python Tools/ArtStyle/icon_art.py --output Captures/icon_art/cut
   ```

4. Run it again without `--output` to write the icons over the game's files, keeping their references.
5. In Unity, a new icon is a Sprite (Single), Full Rect, mip maps on with a bias of -0.5, trilinear, clamp, high quality compression. Then press `RebuildIconSpriteAsset` on `AccentWordLibrary`: it does not notice a repainted sprite by itself.

Press it as well after repainting `Effect_Energized`.

The zone shapes are drawn by `Tools/ArtStyle/generate_targeting_icons.py`, so their geometry stays exact.
