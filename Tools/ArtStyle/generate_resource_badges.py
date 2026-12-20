from PIL import Image

from generate_icons import BADGE_SHEET, ROOT, SOURCES
from icon_art import remove_magenta, solid

BADGES = ROOT / "Assets/_GameAssets/Sprites/UI/Resources"
ENERGIZED_ICON = ROOT / "Assets/_GameAssets/S_M_T/Textures/TriggeredEffects/Effect_Energized.png"
SIZE = 256
LAYERS = ("Face", "Back")
BOXES = {
    "ActionPoints": {"Face": (34, 34, 222, 222), "Back": (7, 7, 249, 249)},
    "MovementPoints": {"Face": (36, 45, 206, 211), "Back": (75, 45, 245, 211)},
    "Arrows": {"Face": (27, 36, 229, 213), "Back": (2, 4, 254, 229)},
}


def cut_layer(sheet, column, row, box):
    width, height = sheet.width / len(BOXES), sheet.height / len(LAYERS)
    cell = sheet.crop((round(column * width), round(row * height), round((column + 1) * width), round((row + 1) * height)))
    cell = cell.crop(solid(cell).getbbox())
    left, top, right, bottom = box
    layer = Image.new("RGBA", (SIZE, SIZE))
    layer.paste(cell.convert("RGBa").resize((right - left, bottom - top), Image.LANCZOS).convert("RGBA"), (left, top))
    return layer


if __name__ == "__main__":
    sheet = remove_magenta(SOURCES / f"{BADGE_SHEET}.png")
    for column, (name, boxes) in enumerate(BOXES.items()):
        layers = {layer: cut_layer(sheet, column, row, boxes[layer]) for row, layer in enumerate(LAYERS)}
        for layer, image in layers.items():
            image.save(BADGES / f"{name}_{layer}.png")
        icon = Image.alpha_composite(layers["Back"], layers["Face"])
        icon.save(BADGES / f"{name}_Icon.png")
        if name == "ActionPoints":
            icon.save(ENERGIZED_ICON)
