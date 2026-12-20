import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

SUPERSAMPLE = 3
PANEL = 256
GLOW_MARGIN = 48
CORNER_CUT = 22


def noise(size, cell, seed, blur=0.0):
    rng = random.Random(seed)
    small = Image.new("L", (max(2, size[0] // cell), max(2, size[1] // cell)))
    small.putdata([rng.randrange(256) for _ in range(small.width * small.height)])
    image = small.resize(size, Image.BICUBIC)
    return image.filter(ImageFilter.GaussianBlur(blur)) if blur else image


def chipped_panel(size, inset, seed, roughness, cut=CORNER_CUT):
    rng = random.Random(seed)
    s = SUPERSAMPLE
    width, height = size[0] * s, size[1] * s
    near = inset * s
    corner = cut * s
    corners = [
        (near + corner, near), (width - near - corner, near), (width - near, near + corner),
        (width - near, height - near - corner), (width - near - corner, height - near),
        (near + corner, height - near), (near, height - near - corner), (near, near + corner)]
    points = []
    for index, start in enumerate(corners):
        end = corners[(index + 1) % len(corners)]
        steps = max(2, int(math.dist(start, end) / (9 * s)))
        for step in range(steps):
            t = step / steps
            jitter = 0 if step == 0 else roughness * s
            points.append((start[0] + (end[0] - start[0]) * t + rng.uniform(-jitter, jitter),
                           start[1] + (end[1] - start[1]) * t + rng.uniform(-jitter, jitter)))
    mask = Image.new("L", (width, height), 0)
    ImageDraw.Draw(mask).polygon(points, fill=255)
    return mask.filter(ImageFilter.GaussianBlur(1.2 * s)).point(lambda v: max(0, min(255, (v - 96) * 4))).resize(size, Image.LANCZOS)


def with_alpha(grey, alpha, tint=(1.0, 1.0, 1.0)):
    channels = [grey.point(lambda v, t=t: min(255, int(v * t))) for t in tint]
    return Image.merge("RGBA", (*channels, alpha))


def blend_levels(base, grain, strength):
    return ImageChops.add(base, grain.point(lambda v: int(v * strength)), 1, -int(127 * strength))


def body():
    size = (PANEL, PANEL)
    alpha = chipped_panel(size, 3, 11, 0.5)
    grey = blend_levels(Image.new("L", size, 40), noise(size, 24, 2), 0.06)
    grey = blend_levels(grey, noise(size, 3, 3, 0.6), 0.05)
    inner = chipped_panel(size, 18, 11, 0.5).filter(ImageFilter.GaussianBlur(9))
    grey = ImageChops.multiply(grey, inner.point(lambda v: 130 + int(v * 125 / 255)))
    return with_alpha(grey, alpha, (0.94, 0.96, 1.08))


def frame():
    size = (PANEL, PANEL)
    outer, ink = chipped_panel(size, 3, 11, 0.5), chipped_panel(size, 7, 11, 0.6)
    bevel, inner = chipped_panel(size, 11, 11, 0.6), chipped_panel(size, 15, 11, 0.7)
    hole = chipped_panel(size, 18, 11, 0.7)
    grey = Image.new("L", size, 12)
    light = Image.linear_gradient("L").resize(size).point(lambda v: 225 - int(v * 70 / 255))
    grey.paste(light, (0, 0), ink)
    grey.paste(light.point(lambda v: int(v * 0.66)), (0, 0), bevel)
    grey.paste(12, (0, 0), inner)
    worn = noise(size, 7, 5, 1.0).point(lambda v: 150 + int(v * 105 / 255))
    grey = ImageChops.multiply(grey, worn)
    return with_alpha(grey, ImageChops.subtract(outer, hole))


def glow():
    size = (PANEL + GLOW_MARGIN * 2,) * 2
    shape = chipped_panel(size, GLOW_MARGIN + 2, 11, 0.5)
    soft = shape.filter(ImageFilter.GaussianBlur(13)).point(lambda v: min(255, int(v * 1.5)))
    tight = shape.filter(ImageFilter.GaussianBlur(4)).point(lambda v: min(255, int(v * 1.9)))
    alpha = ImageChops.lighter(soft.point(lambda v: int(v * 0.6)), tight)
    return with_alpha(Image.new("L", size, 255), alpha)


def title_band():
    size = (320, 64)
    grey = blend_levels(Image.new("L", size, 150), noise((320, 64), 10, 8).resize(size), 0.16)
    draw = ImageDraw.Draw(grey)
    for y, value in ((0, 10), (1, 10), (2, 10), (3, 235), (4, 205), (5, 60), (58, 60), (59, 190), (60, 170), (61, 10), (62, 10), (63, 10)):
        draw.line((0, y, size[0], y), fill=value)
    return with_alpha(grey, Image.new("L", size, 255))


def shade():
    size = (256, 160)
    core = Image.new("L", size, 0)
    ImageDraw.Draw(core).rectangle((20, 18, 236, 108), fill=255)
    alpha = core.filter(ImageFilter.GaussianBlur(17)).point(lambda v: int((255 - v) * 0.88))
    return with_alpha(Image.new("L", size, 8), alpha)


TEXTURES = {
    "CardInk_Body": body, "CardInk_Frame": frame, "CardInk_Glow": glow,
    "CardInk_Title": title_band, "CardInk_IllustrationShade": shade}

if __name__ == "__main__":
    folder = Path(sys.argv[1])
    folder.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[2:] or TEXTURES:
        TEXTURES[name]().save(folder / f"{name}.png")
