import argparse
import re
import shutil
import subprocess
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

from icon_art import remove_magenta

ROOT = Path(__file__).resolve().parents[2]
SOURCES = Path(__file__).resolve().parent / "UISources"
CARD = Path(__file__).resolve().parent / "CardSources/card_frame_stone_source.png"
SPRITES = ROOT / "Assets/_GameAssets/Sprites/UI/Kit"
RAW = ROOT / "Captures/ui_kit/raw"
REFERENCE = ("panel", "banner", "dialog", "primary", "secondary", "slot_on", "tooltip")

INTRO = (
    "Use the built-in image_gen tool exactly once, then report the saved file path. Do not edit any project file and do not run anything else. "
    "Two images are attached. The first is the approved interface kit of this game: match its drawing, colours and materials exactly. "
    "The second is the playing card shown on top of this interface, which must always be the brightest and most detailed thing on screen. "
    "Prompt: Landscape 3:2 image, a sprite sheet of separate empty interface elements for a dark Celtic fairy-tale card game, seen perfectly flat from the front, none touching or overlapping, with wide gaps. ")
RULES = (
    "The interface stays quiet. A panel is a solid very dark SHAPE with an interesting broken silhouette, not a picture frame. "
    "Panel faces are flat near-black blue #12151F. Panel edges are only a thin chipped bevel in dark slate #2B3346, barely lighter than the face: no light grey borders, no bright highlights, no thick stone frame. "
    "Only the title elements use a mid tone, a muted desaturated slate blue #465672. Ornament marks importance: only the elements described with a knot have one, everything else is plain. "
    "Strong saturated colour appears only where described: brick red #B5332B for the main action, amber gold #F2B33D for what is selected. ")
COMMON = (
    " All elements are empty, symmetrical and have a calm plain centre where text will be printed. Straight sides stay simple between the corners because they will be stretched. "
    "Closed near-black hand-inked outlines of varying width, hard-edged flat cel-shaded tones, a few bold hatch marks at most. Not glossy, not photorealistic, no 3D render, no soft gradients. "
    "The whole background is one perfectly flat pure magenta #FF00FF with no gradient, shadow or glow, and no element contains magenta or pink. No text, letters, numbers, labels or grid lines.")


def reference_sheet():
    sheet = Image.new("RGB", (1600, 1000), (255, 0, 255))
    x = y = 20
    row_height = 0
    for name in REFERENCE:
        element = Image.open(SOURCES / f"{name}.png").convert("RGBA")
        if x + element.width > sheet.width - 20:
            x, y, row_height = 20, y + row_height + 20, 0
        sheet.paste(element, (x, y), element)
        x += element.width + 20
        row_height = max(row_height, element.height)
    RAW.mkdir(parents=True, exist_ok=True)
    path = RAW / "reference.png"
    sheet.save(path)
    return path


def generate(name, elements):
    command = ["codex.cmd", "exec", "--sandbox", "read-only", f"--image={reference_sheet()}", f"--image={CARD}", "-"]
    result = subprocess.run(command, input=INTRO + RULES + elements + COMMON, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=900)
    log = result.stdout + "\n" + result.stderr
    session = re.search(r"session id:\s*([0-9a-f-]+)", log)
    images = sorted((Path.home() / ".codex/generated_images" / session.group(1)).glob("*.png")) if session else []
    if not images:
        raise SystemExit(log)
    shutil.copyfile(images[-1], RAW / f"{name}.png")
    print(RAW / f"{name}.png")


def without_specks(image):
    r, g, b, alpha = image.split()
    solid = alpha.point(lambda v: 255 if v > 100 else 0).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(9))
    return Image.merge("RGBA", (r, ImageChops.darker(g, ImageChops.lighter(r, b)), b, ImageChops.multiply(alpha, solid)))


def cut(raw, name, box):
    sheet = remove_magenta(raw)
    element = without_specks(sheet.crop(box) if box else sheet)
    element.crop(element.getchannel("A").getbbox()).save(SOURCES / f"{name}.png")
    publish()


def publish():
    SPRITES.mkdir(parents=True, exist_ok=True)
    for path in sorted(SOURCES.glob("*.png")):
        name = "UI_" + "".join(word.capitalize() for word in path.stem.split("_"))
        shutil.copyfile(path, SPRITES / f"{name}.png")
        print(name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest="command", required=True)
    command = commands.add_parser("generate")
    command.add_argument("name")
    command.add_argument("elements")
    command = commands.add_parser("cut")
    command.add_argument("raw", type=Path)
    command.add_argument("name")
    command.add_argument("--box", type=int, nargs=4)
    commands.add_parser("publish")
    arguments = parser.parse_args()
    if arguments.command == "generate":
        generate(arguments.name, arguments.elements)
    elif arguments.command == "cut":
        cut(arguments.raw, arguments.name, arguments.box)
    else:
        publish()
