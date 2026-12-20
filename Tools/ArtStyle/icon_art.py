import argparse
from collections import Counter
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

from generate_icons import ROOT, SHEETS, SHIELD, SOURCES

SIZE = 256
SHIELD_SIZE = (224, 256)


def remove_magenta(path):
    image = Image.open(path).convert("RGB")
    key = image.getpixel((5, 5))
    span = min(key[0], key[2]) - key[1]
    if span < 150:
        raise SystemExit(f"{path} has no flat magenta background.")
    red, green, blue = ImageChops.difference(image, Image.new("RGB", image.size, key)).split()
    near_key = ImageChops.lighter(ImageChops.lighter(red, green), blue).point(lambda v: 255 if v < 70 else 0)
    edge = near_key.filter(ImageFilter.MaxFilter(9))

    def convert(pixel):
        alpha = 1 - min(1, max(0, min(pixel[0], pixel[2]) - pixel[1]) / span)
        alpha = min(1, max(0, (alpha - .12) / .8))
        if alpha < .02:
            return 0, 0, 0, 0
        return *(round(min(255, max(0, (v - (1 - alpha) * k) / alpha))) for v, k in zip(pixel, key)), round(alpha * 255)

    cache = {}
    result = Image.new("RGBA", image.size)
    result.putdata([(cache[p] if p in cache else cache.setdefault(p, convert(p))) if is_edge else (*p, 255)
                    for p, is_edge in zip(image.get_flattened_data(), edge.get_flattened_data())])
    return result


def solid(image):
    return image.getchannel("A").point(lambda v: 255 if v > 60 else 0)


def emptiest_cuts(mask, axis):
    length = mask.size[axis]
    line = list(mask.resize((length, 1) if axis == 0 else (1, length), Image.BOX).get_flattened_data())
    cuts = [0]
    for third in (length / 3, length * 2 / 3):
        window = range(int(third - length * .09), int(third + length * .09))
        emptiest = [i for i in window if line[i] == min(line[j] for j in window)]
        cuts.append(emptiest[len(emptiest) // 2])
    return cuts + [length]


def split(sheet):
    image = remove_magenta(SOURCES / f"{sheet}.png")
    mask = solid(image)
    if len(SHEETS[sheet]) == 1:
        yield image.crop(mask.getbbox())
        return
    rows = emptiest_cuts(mask, 1)
    for top, bottom in zip(rows, rows[1:]):
        columns = emptiest_cuts(mask.crop((0, top, image.width, bottom)), 0)
        for left, right in zip(columns, columns[1:]):
            cell = image.crop((left, top, right, bottom))
            yield cell.crop(solid(cell).getbbox())


def centred(icon, size):
    scale = min((size[0] - 8) / icon.width, (size[1] - 8) / icon.height)
    icon = icon.convert("RGBa").resize((round(icon.width * scale), round(icon.height * scale)), Image.LANCZOS).convert("RGBA")
    result = Image.new("RGBA", size)
    result.paste(icon, ((size[0] - icon.width) // 2, (size[1] - icon.height) // 2))
    return result


def with_exact_main_colour(icon):
    pixels = list(icon.get_flattened_data())
    counts = Counter(tuple(v // 8 for v in p[:3]) for p in pixels if p[3] == 255 and p[2] > 120)
    bucket = counts.most_common(1)[0][0]
    members = [p for p in pixels if p[3] == 255 and tuple(v // 8 for v in p[:3]) == bucket]
    main = tuple(round(sum(p[i] for p in members) / len(members)) for i in range(3))
    shadow = tuple(round(a * .62 + b * .38) for a, b in zip(main, (40, 10, 110)))
    shaded = []
    for index, pixel in enumerate(pixels):
        if max(abs(a - b) for a, b in zip(pixel, main)) <= 22:
            y, x = divmod(index, icon.width)
            is_shadow = y / icon.height > .97 - .52 * (x / icon.width) ** 1.6 - .12 * (x / icon.width)
            pixel = (*(shadow if is_shadow else main), pixel[3])
        shaded.append(pixel)
    icon.putdata(shaded)
    print(f"shieldColor #{'%02X%02X%02X' % main}  r: {main[0] / 255:.4f}, g: {main[1] / 255:.4f}, b: {main[2] / 255:.4f}")
    return icon


def cut(output):
    for sheet, entries in SHEETS.items():
        if not (SOURCES / f"{sheet}.png").exists():
            continue
        for (path, _), icon in zip(entries, split(sheet)):
            if path is None:
                continue
            icon = with_exact_main_colour(centred(icon, SHIELD_SIZE)) if path == SHIELD else centred(icon, (SIZE, SIZE))
            destination = output / Path(path).name if output else ROOT / path
            icon.save(destination)
            print(destination)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path)
    cut(parser.parse_args().output)
