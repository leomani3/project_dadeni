import argparse
import math
import random
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
SOURCES = Path(__file__).resolve().parent / "CardSources"
ILLUSTRATIONS = ROOT / "Assets/_GameAssets/Sprites/CardIllustrations"
FRAME_TEXTURES = ROOT / "Assets/_GameAssets/S_M_T/Textures/Cards/Grimoire"

CARD_BOX = (26, 42, 997, 1500)
KNOT_BOXES = ((74, 90, 360, 350), (664, 90, 950, 350), (74, 1225, 310, 1452), (714, 1225, 950, 1452))
EDGE_WIDTH = 38
PATCHED_EDGES = ((470, 130, 300), (862, 200, 640))
PIXELS_PER_UNIT = (CARD_BOX[2] - CARD_BOX[0]) / 230
CARD_WIDTH = 260
EXTRA_WIDTH = round(CARD_WIDTH * PIXELS_PER_UNIT) - (CARD_BOX[2] - CARD_BOX[0])
FIXED_SIDE_WIDTH = 130
PILE_KNOT_UNITS = 44
KNOT_INSET_UNITS = (11, 12)
KNOT_TEXTURE_SIZE = 128
SUBJECT_MAX_SIZE = 640
OUTLINE_REACH = 0.22
OUTLINE = (4, 4, 6)
INTERIOR = (9, 9, 14)
STONE = (112, 128, 164)
STONE_SHADE = (88, 101, 136)
STONE_PALE = (132, 149, 186)
STONE_LIGHT = (196, 211, 238)
BANNER_WHITE_POINT = 225
RING_WHITE_POINT = 170


def remove_green(path):
    image = Image.open(path).convert("RGB")
    key_r, key_g, key_b = image.getpixel((5, 5))
    span = key_g - max(key_r, key_b)
    if span < 150:
        raise SystemExit(f"{path} has no flat green background.")
    cache = {}

    def convert(pixel):
        r, g, b = pixel
        alpha = 1 - min(1, max(0, g - max(r, b)) / span)
        alpha = min(1, max(0, (alpha - .1) / .84))
        if alpha < .02:
            return 0, 0, 0, 0
        r, g, b = (min(255, max(0, (v - (1 - alpha) * k) / alpha)) for v, k in ((r, key_r), (g, key_g), (b, key_b)))
        return round(r), round(min(g, max(r, b))), round(b), round(alpha * 255)

    result = Image.new("RGBA", image.size)
    result.putdata([cache[p] if p in cache else cache.setdefault(p, convert(p)) for p in image.get_flattened_data()])
    return result


def cut(raw, name):
    subject = remove_green(raw)
    box = subject.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox()
    touching = [side for side, value, edge in zip(("left", "top", "right", "bottom"), box, (0, 0, *subject.size)) if abs(value - edge) < 3]
    if touching:
        print(f"WARNING: the subject touches the image edge ({', '.join(touching)}) and is probably cropped.")
    subject = subject.crop((max(0, box[0] - 4), max(0, box[1] - 4), min(subject.width, box[2] + 4), min(subject.height, box[3] + 4)))
    subject = shrink(subject, SUBJECT_MAX_SIZE / max(subject.size))
    padded = Image.new("RGBA", tuple(math.ceil(side / 4) * 4 for side in subject.size))
    padded.paste(subject, ((padded.width - subject.width) // 2, (padded.height - subject.height) // 2))
    subject = padded
    path = ILLUSTRATIONS / f"{name}_subject.png"
    subject.save(path)
    print(path, subject.size, "cut from", box)
    outline(name)


def outline(name):
    subject = Image.open(ILLUSTRATIONS / f"{name}_subject.png").getchannel("A")
    reach = round(subject.height * OUTLINE_REACH)
    padded = Image.new("L", (subject.width + reach * 2, subject.height + reach * 2))
    padded.paste(subject, (reach, reach))
    half = padded.resize((padded.width // 2, padded.height // 2), Image.BOX)
    distances = distance_to_shape(half)
    distances.putdata([round(min(1, d * 2 / reach) * 255) for d in distances.get_flattened_data()])
    path = ILLUSTRATIONS / f"{name}_outline.png"
    distances.convert("L").resize((half.width // 2, half.height // 2), Image.BOX).save(path)
    print(path)


def distance_to_shape(mask):
    width, height = mask.size
    pixels = list(mask.get_flattened_data())
    far = width + height
    columns = []
    for x in range(width):
        column = [0 if pixels[y * width + x] > 127 else far for y in range(height)]
        for y in range(1, height):
            column[y] = min(column[y], column[y - 1] + 1)
        for y in range(height - 2, -1, -1):
            column[y] = min(column[y], column[y + 1] + 1)
        columns.append(column)
    result = []
    for y in range(height):
        squares = [columns[x][y] ** 2 for x in range(width)]
        centers, starts = [0], [-math.inf]
        for x in range(1, width):
            while True:
                c = centers[-1]
                crossing = (squares[x] + x * x - squares[c] - c * c) / (2 * (x - c))
                if crossing > starts[-1]:
                    break
                centers.pop()
                starts.pop()
            centers.append(x)
            starts.append(crossing)
        index = 0
        for x in range(width):
            while index + 1 < len(centers) and starts[index + 1] < x:
                index += 1
            result.append(math.sqrt((x - centers[index]) ** 2 + squares[centers[index]]))
    distances = Image.new("F", mask.size)
    distances.putdata(result)
    return distances


def background(raw, name):
    path = ILLUSTRATIONS / f"{name}_background.png"
    Image.open(raw).convert("RGB").resize((SUBJECT_MAX_SIZE,) * 2, Image.LANCZOS).save(path)
    print(path)


def shrink(image, scale):
    size = max(1, round(image.width * scale)), max(1, round(image.height * scale))
    return image.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def polygon_mask(size, points):
    mask = Image.new("L", (size[0] * 4, size[1] * 4))
    ImageDraw.Draw(mask).polygon([(x * 4, y * 4) for x, y in points], fill=255)
    return mask.resize(size, Image.LANCZOS)


def masked(image, mask):
    result = image.copy()
    result.putalpha(ImageChops.multiply(image.getchannel("A"), mask))
    return result


def rectangle_mask(size, box):
    mask = Image.new("L", size)
    ImageDraw.Draw(mask).rectangle(box, fill=255)
    return mask


def arch_window():
    corners = [(136, 430), (136, 250), (330, 230), (512, 105)]
    left = [(200, 880), (136, 800)]
    for step in range(33):
        t = step / 32
        weights = (1 - t) ** 3, 3 * t * (1 - t) ** 2, 3 * t * t * (1 - t), t ** 3
        left.append(tuple(sum(w * c[axis] for w, c in zip(weights, corners)) for axis in (0, 1)))
    return left + [(1024 - x, y) for x, y in reversed(left[:-1])]


def petal_window():
    cx, cy = 512, 500
    lobes = [(cx + 238 * math.cos(math.radians(k * 45 + 22.5)), cy + 222 * math.sin(math.radians(k * 45 + 22.5))) for k in range(8)]
    points = []
    for step in range(720):
        angle = math.radians(step / 2)
        dx, dy = math.cos(angle), math.sin(angle)
        reach = 0
        for x, y in lobes:
            along = (x - cx) * dx + (y - cy) * dy
            off = (x - cx) ** 2 + (y - cy) ** 2 - along ** 2
            if off < 165 ** 2:
                reach = max(reach, along + math.sqrt(165 ** 2 - off))
        points.append((cx + dx * reach, cy + dy * reach))
    return points


WINDOWS = {"Skill": arch_window, "Power": petal_window}


def grown(mask, amount):
    distances = distance_to_shape(mask.resize((mask.width // 2, mask.height // 2), Image.BOX))
    near = distances.point(lambda d: (amount / 2 - d) * 255 + 127.5).convert("L")
    return near.resize(mask.size, Image.BICUBIC)


def fitted_source():
    source = Image.open(SOURCES / "card_frame_stone_source.png").convert("RGBA")
    source = source.crop(source.getchannel("A").point(lambda v: 255 if v > 200 else 0).getbbox())
    left, top, right, bottom = CARD_BOX
    result = Image.new("RGBA", (1024, 1536))
    fitted = source.convert("RGBa").resize((right - left, bottom - top), Image.LANCZOS).convert("RGBA")
    result.paste(fitted, (left, top))
    return result


def without_knots(source):
    r, g, b, alpha = source.split()
    greenness = ImageChops.subtract(g, ImageChops.lighter(r, b))
    corners = Image.new("L", source.size)
    for box in KNOT_BOXES:
        corners.paste(255, box)
    knots = ImageChops.multiply(greenness.point(lambda v: min(255, int(v * 1.9))), corners)
    neutral = Image.merge("RGBA", (r, ImageChops.darker(g, ImageChops.lighter(r, b)), b, alpha))
    neutral.paste(INTERIOR, (0, 0), knots)
    return neutral


def window_hole(source):
    hole = source.getchannel("A").point(lambda v: 255 if v < 128 else 0)
    ImageDraw.floodfill(hole, (2, 2), 0)
    return hole


def banner_cloth(neutral):
    r, _, b, _ = neutral.split()
    warm = ImageChops.subtract(r, b).point(lambda v: 255 if v > 22 else 0)
    band = Image.new("L", neutral.size)
    band.paste(warm.crop((0, 850, neutral.width, 1075)), (0, 850))
    cloth = band.filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.MinFilter(17))
    edge = ImageChops.subtract(grown(cloth, 7), cloth)
    result = neutral.copy()
    sides = Image.new("L", neutral.size, 255)
    sides.paste(0, (104, 0, 920, neutral.height))
    result.paste(OUTLINE, (0, 0), ImageChops.multiply(edge, sides))
    result.putalpha(ImageChops.lighter(cloth, edge))
    return result


def without_window_and_banner(neutral):
    result = neutral.copy()
    left, _, right, _ = CARD_BOX
    for start, length, donor in PATCHED_EDGES:
        for x in (left, right - EDGE_WIDTH):
            result.paste(neutral.crop((x, donor, x + EDGE_WIDTH, donor + length)), (x, start))
    inside = (left + EDGE_WIDTH, 94, right - EDGE_WIDTH, 1430)
    result.paste(neutral.crop((570, 42, 660, 100)), (467, 42))
    result.paste(INTERIOR, inside)
    return result


def stone_texture(size):
    generator = random.Random(7)
    texture = Image.new("RGB", size, STONE)
    draw = ImageDraw.Draw(texture)
    for _ in range(170):
        x, y = generator.randrange(size[0]), generator.randrange(size[1])
        length = generator.randrange(14, 60)
        shade = generator.choice((STONE_SHADE, STONE_SHADE, STONE_PALE))
        for line in range(generator.randrange(2, 6)):
            offset = line * 8
            draw.line((x + offset, y, x + offset - length, y + length * .8), fill=shade, width=generator.choice((2, 3, 4)))
    return texture


def widened(image):
    width, height = image.size
    result = Image.new(image.mode, (width + EXTRA_WIDTH, height))
    left, _, right, _ = CARD_BOX
    start, end = left + FIXED_SIDE_WIDTH, right - FIXED_SIDE_WIDTH
    middle = image.crop((start, 0, end, height))
    middle = (middle.convert("RGBa") if image.mode == "RGBA" else middle).resize((end - start + EXTRA_WIDTH, height), Image.BICUBIC)
    result.paste(image.crop((0, 0, start, height)), (0, 0))
    result.paste(middle.convert(image.mode), (start, 0))
    result.paste(image.crop((end, 0, width, height)), (end + EXTRA_WIDTH, 0))
    return result


def frame_with_window(plain, hole):
    outer, stone, inner = (grown(hole, amount) for amount in (34, 27, 7))
    facing_light = ImageChops.subtract(stone, ImageChops.offset(stone, 5, 7))
    result = plain.copy()
    opaque = ImageChops.lighter(plain.getchannel("A"), outer)
    result.paste(OUTLINE, (0, 0), outer)
    result.paste(stone_texture(plain.size), (0, 0), stone)
    result.paste(STONE_LIGHT, (0, 0), facing_light)
    result.paste(OUTLINE, (0, 0), inner)
    result.putalpha(ImageChops.subtract(opaque, hole))
    return result


def tintable(image, white_point):
    lightness = image.convert("L").point(lambda v: min(255, round(v * 255 / white_point)))
    result = Image.merge("RGBA", (lightness, lightness, lightness, image.getchannel("A")))
    return result


def window_ring(framed, hole):
    ring = ImageChops.subtract(grown(hole, 34), hole)
    result = framed.copy()
    result.putalpha(ImageChops.multiply(framed.getchannel("A"), ring))
    return tintable(result, RING_WHITE_POINT)


def band(size, scale, points, width, closed):
    count = len(points)
    sides = []
    for side in (-1, 1):
        edge = []
        for index, (x, y) in enumerate(points):
            before = points[index - 1] if closed or index > 0 else None
            after = points[(index + 1) % count] if closed or index + 1 < count else None
            normals = []
            for start, end in ((before, (x, y)), ((x, y), after)):
                if start is not None and end is not None:
                    length = math.dist(start, end)
                    normals.append(((start[1] - end[1]) / length, (end[0] - start[0]) / length))
            mx, my = sum(n[0] for n in normals), sum(n[1] for n in normals)
            reach = side * width / (mx * normals[0][0] + my * normals[0][1]) / 2
            edge.append((x + mx * reach, y + my * reach))
        sides.append(edge)
    mask = Image.new("L", (size, size))
    draw = ImageDraw.Draw(mask)
    to_pixels = lambda edge: [(x * scale, size - y * scale) for x, y in edge]
    if closed:
        outlines = sorted((to_pixels(edge) for edge in sides), key=lambda edge: max(x for x, _ in edge) - min(x for x, _ in edge))
        draw.polygon(outlines[1], fill=255)
        draw.polygon(outlines[0], fill=0)
    else:
        draw.polygon(to_pixels(sides[0]) + to_pixels(sides[1])[::-1], fill=255)
    return mask


def bow_knot():
    size = KNOT_TEXTURE_SIZE * 8
    scale = size / 200
    limbs_points = [(10, 200), (10, 105), (105, 10), (200, 10)]
    loop_points = [(10, 10), (10, 45), (82, 117), (117, 82), (45, 10)]
    limbs = band(size, scale, limbs_points, 20, False)
    loop = band(size, scale, loop_points, 20, True)
    tips = Image.new("L", limbs.size, 255)
    for tip in ([(0, 200), (30, 170), (30, 230)], [(200, 0), (170, 30), (230, 30)]):
        ImageDraw.Draw(tips).polygon([(x * scale, size - y * scale) for x, y in tip], fill=0)
    limbs = ImageChops.multiply(limbs, tips)
    left_half = Image.new("L", limbs.size)
    ImageDraw.Draw(left_half).polygon([(0, 0), (size, 0), (0, size)], fill=255)
    wide_limbs = band(size, scale, limbs_points, 32, False)
    wide_loop = band(size, scale, loop_points, 32, True)
    limbs = ImageChops.subtract(limbs, ImageChops.multiply(wide_loop, left_half))
    loop = ImageChops.subtract(loop, ImageChops.multiply(wide_limbs, ImageChops.invert(left_half)))
    knot = Image.new("RGBA", (KNOT_TEXTURE_SIZE,) * 2, (255, 255, 255, 255))
    knot.putalpha(ImageChops.lighter(limbs, loop).resize(knot.size, Image.LANCZOS))
    return knot


def pile_back(body, knot):
    pile = body.copy()
    side = round(PILE_KNOT_UNITS * PIXELS_PER_UNIT)
    inset_x, inset_y = (round(units * PIXELS_PER_UNIT) for units in KNOT_INSET_UNITS)
    corner = Image.new("L", body.size)
    corner.paste(knot.getchannel("A").resize((side, side), Image.LANCZOS), (inset_x, body.height - inset_y - side))
    corners = ImageChops.lighter(corner, corner.transpose(Image.FLIP_LEFT_RIGHT))
    corners = ImageChops.lighter(corners, corners.transpose(Image.FLIP_TOP_BOTTOM))
    pile.paste(STONE + (255,), (0, 0), corners)
    return pile


def frame():
    source = fitted_source()
    left, _, right, bottom = CARD_BOX
    neutral = without_knots(source)
    plain = without_window_and_banner(neutral)

    half = plain.crop((left, 1060, right, bottom))
    body = Image.new("RGBA", (half.width, half.height * 2))
    body.paste(half.transpose(Image.FLIP_TOP_BOTTOM), (0, 0))
    body.paste(half, (0, half.height))
    silhouette = Image.new("RGBA", body.size, (255, 255, 255, 255))
    silhouette.putalpha(body.getchannel("A"))

    knot = bow_knot()
    FRAME_TEXTURES.mkdir(parents=True, exist_ok=True)
    knot.save(FRAME_TEXTURES / "CardKnot_Bow.png")
    textures = {
        "CardFrame_Body": body,
        "CardFrame_LowerBody": half,
        "CardFrame_Silhouette": silhouette,
        "CardFrame_Pile": pile_back(body, knot),
    }
    banner = banner_cloth(neutral).crop((46, 859, 980, 1066))
    textures["CardFrame_Banner"] = tintable(banner, BANNER_WHITE_POINT)

    star = window_hole(source)
    star.paste(255, (400, 860, 624, 910))
    holes = {"Attack": star}
    holes.update({name: polygon_mask(source.size, window()) for name, window in WINDOWS.items()})
    wide_plain = widened(plain)
    size = wide_plain.size
    top_box = (left, 26, right + EXTRA_WIDTH, 950)
    for name, hole in holes.items():
        hole = widened(hole)
        framed = frame_with_window(wide_plain, hole)
        mask = Image.new("RGBA", size, (255, 255, 255, 255))
        mask.putalpha(grown(hole, 4))
        textures[f"CardFrame_{name}_Top"] = framed.crop(top_box)
        textures[f"CardFrame_{name}_Window"] = mask.crop(top_box)
        lower_half = rectangle_mask(size, (97, 520, 928 + EXTRA_WIDTH, 950))
        textures[f"CardFrame_{name}_LowerFront"] = masked(framed, lower_half).crop(top_box)
        ring = window_ring(framed, hole)
        textures[f"CardFrame_{name}_Ring"] = ring.crop(top_box)
        textures[f"CardFrame_{name}_LowerRing"] = masked(ring, lower_half).crop(top_box)
    for name, image in textures.items():
        shrink(image, .5).save(FRAME_TEXTURES / f"{name}.png")
        print(name, image.size)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest="command", required=True)
    for step in ("cut", "background"):
        command = commands.add_parser(step)
        command.add_argument("raw", type=Path)
        command.add_argument("name")
    commands.add_parser("outline").add_argument("names", nargs="+")
    commands.add_parser("frame")
    arguments = parser.parse_args()
    if arguments.command == "cut":
        cut(arguments.raw, arguments.name)
    elif arguments.command == "background":
        background(arguments.raw, arguments.name)
    elif arguments.command == "outline":
        for subject_name in arguments.names:
            outline(subject_name)
    else:
        frame()
