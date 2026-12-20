import re
import uuid
from pathlib import Path

from PIL import Image, ImageFilter

from icon_art import remove_magenta

ROOT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).resolve().parent / "IconSources/targeting_arrow.png"
SPRITES = ROOT / "Assets/_GameAssets/Sprites/UI/Targeting Arrow"
META = ROOT / "Assets/_GameAssets/Sprites/UI/Resources/Arrows_Face.png.meta"
HEIGHT = 160
BRIGHTNESS_STEPS = (0, 125, 235, 345)
WHITE_TONES = ((8, 7, 12), (120, 96, 84), (232, 216, 180), (255, 248, 224))
BLUE_TONES = ((8, 7, 12), (24, 58, 128), (70, 150, 240), (190, 228, 255))


def recolour(image, tones):
    def convert(pixel):
        value = min(pixel[0] + pixel[1], BRIGHTNESS_STEPS[-1])
        step = next(i for i in range(3) if value <= BRIGHTNESS_STEPS[i + 1])
        ratio = (value - BRIGHTNESS_STEPS[step]) / (BRIGHTNESS_STEPS[step + 1] - BRIGHTNESS_STEPS[step])
        return *(round(a + (b - a) * ratio) for a, b in zip(tones[step], tones[step + 1])), pixel[3]

    result = image.copy()
    result.putdata([convert(pixel) for pixel in image.get_flattened_data()])
    return result


def save(image, name):
    SPRITES.mkdir(parents=True, exist_ok=True)
    path = SPRITES / f"{name}.png"
    image.save(path)
    meta = Path(f"{path}.meta")
    if not meta.exists():
        text = re.sub(r"(?m)^guid: .*$", f"guid: {uuid.uuid4().hex}", META.read_text(encoding="utf-8"), count=1)
        text = re.sub(r"spriteID: \w+", f"spriteID: {uuid.uuid4().hex}", text)
        meta.write_text(text, encoding="utf-8", newline="\n")
    print(path.name, image.size)


def main():
    sheet = remove_magenta(SOURCE)
    middle = sheet.width // 2
    for name, box in (("Chevron", (0, 0, middle, sheet.height)), ("Head", (middle, 0, sheet.width, sheet.height))):
        piece = sheet.crop(box)
        piece = piece.crop(piece.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox())
        piece = piece.resize((round(piece.width * HEIGHT / piece.height), HEIGHT), Image.LANCZOS)
        save(piece, f"Arrow_{name}_Red")
        save(recolour(piece, WHITE_TONES), f"Arrow_{name}_White")
        if name == "Chevron":
            save(recolour(piece, BLUE_TONES), "Arrow_Chevron_Blue")
    alpha = Image.new("L", (128, 32), 0)
    alpha.paste(255, (10, 10, 118, 22))
    shadow = Image.new("RGBA", alpha.size, (5, 5, 10, 0))
    shadow.putalpha(alpha.filter(ImageFilter.GaussianBlur(4)))
    save(shadow, "Arrow_Shadow")


if __name__ == "__main__":
    main()
