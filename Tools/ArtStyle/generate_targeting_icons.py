from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

ROOT = Path(__file__).resolve().parents[2] / "Assets/_GameAssets"
BLACK = (0, 0, 0, 255)
WHITE = (255, 255, 255, 255)
SIDE = (120, 120, 135, 255)


def zone_shape(shape, is_hollow):
    width, height, scale, shrink, depth = 136, 76, 16, 0.92, 6
    image = Image.new("RGBA", (width * scale, height * scale), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    center_x, center_y = width / 2, height / 2 - depth / 2

    def ellipse(radius, color, drop=0):
        radius *= shrink
        draw.ellipse([(center_x - radius * 2) * scale, (center_y + drop - radius) * scale,
                      (center_x + radius * 2) * scale, (center_y + drop + radius) * scale], fill=color)

    def extruded(draw_shape, color):
        for step in range(depth * 4 + 1):
            draw_shape(color, depth - step / 4)

    if shape == "Circle":
        extruded(lambda color, drop: ellipse(33, color, drop), BLACK)
        extruded(lambda color, drop: ellipse(29, color, drop), SIDE)
        ellipse(29, WHITE)
        if is_hollow:
            ellipse(15, BLACK)
            hole = Image.new("L", image.size, 255)
            radius = 11 * shrink
            ImageDraw.Draw(hole).ellipse([(center_x - radius * 2) * scale, (center_y - radius) * scale,
                                          (center_x + radius * 2) * scale, (center_y + radius) * scale], fill=0)
            image.putalpha(ImageChops.multiply(image.getchannel("A"), hole))
        return image.resize((width * 2, height * 2), Image.LANCZOS)

    cells = [(x, y) for x in (-1, 0, 1) for y in (-1, 0, 1)
             if (shape == "Square" or x == 0 or y == 0) and not (is_hollow and x == 0 and y == 0)]

    def tiles(half, color, drop=0):
        for x, y in cells:
            cell_x, cell_y = center_x + (x - y) * 20.5 * shrink, center_y + drop + (x + y) * 10.25 * shrink
            size = half * shrink
            draw.polygon([(px * scale, py * scale) for px, py in (
                (cell_x - size * 2, cell_y), (cell_x, cell_y - size), (cell_x + size * 2, cell_y), (cell_x, cell_y + size))], fill=color)

    extruded(lambda color, drop: tiles(13.5, color, drop), BLACK)
    extruded(lambda color, drop: tiles(8.6, color, drop * 0.3), SIDE)
    tiles(8.6, WHITE)
    return image.resize((width * 2, height * 2), Image.LANCZOS)


def plate():
    width, height, scale = 64, 38, 16
    image = Image.new("RGBA", (width * scale, height * scale), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    for inset, cut, color in ((0, 10, BLACK), (2, 9.2, (112, 128, 164, 255)), (4.2, 8.3, (9, 9, 14, 255))):
        right, bottom = width - inset, height - inset
        corners = [(inset + cut, inset), (right - cut, inset), (right, inset + cut), (right, bottom - cut),
                   (right - cut, bottom), (inset + cut, bottom), (inset, bottom - cut), (inset, inset + cut)]
        draw.polygon([(x * scale, y * scale) for x, y in corners], fill=color)
    return image.resize((width * 4, height * 4), Image.LANCZOS)


if __name__ == "__main__":
    for shape in ("Circle", "Cross", "Square"):
        zone_shape(shape, False).save(ROOT / f"Sprites/UI/Zone_{shape}.png")
        zone_shape(shape, True).save(ROOT / f"Sprites/UI/Zone_{shape}Hollow.png")
    plate().save(ROOT / "S_M_T/Textures/Cards/Grimoire/CardFrame_BadgePlate.png")
