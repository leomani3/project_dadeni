import argparse
import re
import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCES = Path(__file__).resolve().parent / "IconSources"
UI = "Assets/_GameAssets/Sprites/UI/"
STATUS = "Assets/_GameAssets/S_M_T/Textures/StatusEffects/"
TRIGGERED = "Assets/_GameAssets/S_M_T/Textures/TriggeredEffects/"
COIN = "Assets/_GameAssets/S_M_T/Textures/T_Icon_Coin_Outlined.png"
SHIELD = UI + "Icon_Shield.png"

SHEETS = {
    "icons_1": [
        (SHIELD, "BLOCK, a solid heater shield with a completely plain empty face, bright azure blue #2F80FF as the main tone"),
        (UI + "Icon_Damage.png", "ATTACK, one short very broad red sword pointing to the upper right"),
        (STATUS + "Strength.png", "STRENGTH, an orange clenched fist raised upright"),
        (UI + "Intent_Buff.png", "BUFF, one huge fat upward arrow in emerald teal green, with one thick chevron of the same colour under it"),
        (UI + "Intent_Debuff.png", "DEBUFF, one huge fat downward arrow in deep violet purple, with one thick chevron of the same colour above it"),
        (None, "SPARE, a short broad grey-violet broken sword"),
        (STATUS + "Poison.png", "POISON, one fat acid-green droplet with a simple skull face made of two big black eye holes and two thick teeth"),
        (STATUS + "Vulnerable.png", "VULNERABLE, a crimson heart split in two halves by one wide black jagged crack"),
        (UI + "Icon_IgnoresSight.png", "IGNORES LINE OF SIGHT, a cream white eye with a big black pupil crossed by one thick red diagonal bar"),
    ],
    "icons_2": [
        (None, "SPARE, a light cyan heater shield"),
        (STATUS + "Frail.png", "FRAIL, the same heater shield but dull pale grey-blue, broken: one wide black jagged crack from top to bottom and one big chunk missing from its upper right edge"),
        (TRIGGERED + "Effect_BlockOnAttack.png", "BULWARK, the same azure blue heater shield with one broad red sword standing upright in front of it, point up, taller than the shield"),
        (STATUS + "DoubleDamage.png", "DOUBLE DAMAGE, two short very broad red swords crossed in an X, points up"),
        (TRIGGERED + "Effect_DamageBurst.png", "ONSLAUGHT, one fat eight-pointed explosion star, orange-red with a big yellow centre"),
        (UI + "Icon_Skull.png", "LETHAL, one chunky bone white skull seen from the front with two huge black eye sockets and few thick teeth"),
        (COIN, "COIN, one thick round gold coin with a simple bold triquetra knot engraved on it"),
        (None, "SPARE, a dull grey-violet clenched fist hanging limply downward"),
        (None, "SPARE, one fat violet droplet"),
    ],
    "dexterity": [
        (STATUS + "Dexterity.png", "DEXTERITY, the same heater shield as in the reference but in light cyan, with one huge fat white upward arrow with a thick black outline on its face"),
    ],
    "weak": [
        (STATUS + "Weak.png", "WEAK, one broken sword pointing to the upper right in light lavender grey: a big chunky hilt and a very broad, very short blade stump that ends in a jagged break, with no separate broken piece"),
    ],
    "push": [
        (UI + "Icon_Push.png", "PUSH, four short very fat golden yellow arrows forming an X, all pointing outward away from the centre toward the four corners, with a clear gap between their tails at the centre"),
    ],
    "pull": [
        (UI + "Icon_Pull.png", "PULL, four short very fat turquoise arrows forming an X, all pointing inward from the four corners toward the centre, their heads close together around a small gap at the centre"),
    ],
}

INTRO = ("Use the built-in image_gen tool exactly once, then report the saved file path. Do not edit any project file and do not run anything else. "
         "The attached image is the style reference: same shapes language, same line weight, same colours. Prompt: Square 1:1 image. ")
GRID = ("A sprite sheet of exactly nine separate game UI icons in a strict 3 by 3 grid, all the same visual size, each centred in its own equal cell, with wide empty gaps between them. "
        "From left to right, top to bottom: ")
SINGLE = "Exactly one game UI icon, centred, filling most of the image with a clear empty margin on every side. "
STYLE = ("Style: dark fairy tale comic simplified for tiny icons. Chunky slightly irregular hand-inked shapes, very thick tapering black outlines, two or three large flat cel-shaded tones per colour with darker blue-violet shadows. "
         "Absolutely no rim light: no orange, white or pale stroke, line, edge light or highlight running along the inside of any outline, even if the reference has them. Colour blocks go straight to the black outline. No texture. "
         "Every icon must be recognised instantly when shrunk to 24 pixels: one huge simple silhouette, one dominant saturated colour, very few details, all details thick. "
         "The whole background is one perfectly flat pure magenta #FF00FF with no gradient and no shadow, and no icon contains magenta or pink. Every shape is solid and hard-edged with a closed thick black outline: no soft glow, no transparency, no blur, no drop shadow. No text, no letters, no numbers, no grid lines.")


BADGE_SHEET = "resource_badges"
BADGES = ("Use the built-in image_gen tool exactly once, then report the saved file path. Do not edit any project file and do not run anything else. "
          "The attached image is the reference for the layout, silhouettes, colours and painting style. Prompt: Landscape 3:2 image, a sprite sheet of exactly six separate game UI badges for a dark fairy-tale fantasy card game, 3 columns by 2 rows, each centred in its own equal cell with wide empty gaps. "
          "Top row, the front plates: (1) a cyan diamond, (2) a fresh green chevron pointing right, (3) an amber orange arrowhead pointing up. "
          "Bottom row, the back plates of the same three shapes: (4) a deep royal blue diamond, (5) a dark forest green chevron pointing right, (6) a dark burnt red-orange arrowhead pointing up. "
          "Silhouettes are drawn by hand: slightly irregular edges, subtly bowed sides, tiny nicks, corners that are not mathematically perfect. "
          "Style: hand-painted dark fairy-tale comic, expressive brush-ink outline that swells and tapers, two or three rough-edged painted tones with dry-brush transitions, a few bold tapering ink hatch marks on the shadow side, one loose lighter brush swipe at the upper left. "
          "A bold white number will be printed over the centre of each front plate, so its centre stays calm and mid-toned, with the richest painting near the edges. The badges are shown between 24 and 60 pixels: big readable brush shapes, no fine detail. Each front plate keeps one dominant saturated colour. "
          "Each badge has a closed thick near-black hand-inked outline of varying width. The whole background is one perfectly flat pure magenta #FF00FF, no gradient, no shadow, no glow on it, and no badge contains magenta or pink. No text, no numbers, no symbols, no grid lines.")


def build_prompt(sheet):
    if sheet == BADGE_SHEET:
        return BADGES
    icons = "".join(f"({i + 1}) {description}. " for i, (_, description) in enumerate(SHEETS[sheet]))
    return INTRO + (GRID if len(SHEETS[sheet]) > 1 else SINGLE) + icons + STYLE


def generate(sheet, reference):
    result = subprocess.run(["codex.cmd", "exec", "--sandbox", "read-only", f"--image={reference}", "-"], input=build_prompt(sheet),
                            cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=900)
    log = result.stdout + "\n" + result.stderr
    session = re.search(r"session id:\s*([0-9a-f-]+)", log)
    images = sorted((Path.home() / ".codex/generated_images" / session.group(1)).glob("*.png")) if session else []
    if not images:
        raise SystemExit(log[-2000:] + "\nCodex made no image.")
    SOURCES.mkdir(exist_ok=True)
    shutil.copyfile(images[-1], SOURCES / f"{sheet}.png")
    print(SOURCES / f"{sheet}.png")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("sheet", choices=[*SHEETS, BADGE_SHEET])
    parser.add_argument("reference", type=Path)
    arguments = parser.parse_args()
    generate(arguments.sheet, arguments.reference.resolve())
