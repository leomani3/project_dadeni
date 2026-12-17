import struct
import sys
import zlib
from pathlib import Path

import numpy as np


def write_png(path, pixels):
    pixels = np.clip(pixels, 0.0, 1.0)
    data = (pixels * 255.0 + 0.5).astype(np.uint8)
    if data.ndim == 2:
        data = data[:, :, None]
    height, width, channels = data.shape
    color_type = {1: 0, 3: 2, 4: 6}[channels]
    raw = b"".join(b"\x00" + data[row].tobytes() for row in range(height))

    def chunk(tag, payload):
        body = tag + payload
        return struct.pack(">I", len(payload)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    header = struct.pack(">IIBBBBB", width, height, 8, color_type, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    Path(path).write_bytes(png)


def periodic_blur(image, sigma):
    size_y, size_x = image.shape
    fy = np.fft.fftfreq(size_y)[:, None]
    fx = np.fft.fftfreq(size_x)[None, :]
    kernel = np.exp(-2.0 * (np.pi * sigma) ** 2 * (fx * fx + fy * fy))
    return np.real(np.fft.ifft2(np.fft.fft2(image) * kernel))


def normalize(image):
    image = image - image.min()
    return image / max(image.max(), 1e-8)


def stamp_stroke(canvas, rng, angle, length, thickness, opacity, paint_value=None):
    size = canvas.shape[0]
    cx, cy = rng.uniform(0, size, 2)
    direction = np.array([np.cos(angle), np.sin(angle)])
    normal = np.array([-direction[1], direction[0]])
    bend = rng.uniform(-0.08, 0.08) * length
    half = length * 0.5
    reach = int(half + thickness + abs(bend) + 3)
    xs = np.arange(int(cx) - reach, int(cx) + reach + 1)
    ys = np.arange(int(cy) - reach, int(cy) + reach + 1)
    gx, gy = np.meshgrid(xs, ys)
    px = gx - cx
    py = gy - cy
    along = px * direction[0] + py * direction[1]
    across = px * normal[0] + py * normal[1]
    t = np.clip(along / half, -1.0, 1.0)
    across = across - bend * (1.0 - t * t)
    taper = np.clip(1.0 - np.abs(t) ** 3, 0.0, 1.0)
    local_thickness = thickness * (0.35 + 0.65 * taper)
    inside = (np.abs(along) <= half) & (np.abs(across) <= local_thickness + 1.0)
    coverage = np.clip(local_thickness + 0.5 - np.abs(across), 0.0, 1.0) * opacity * (0.55 + 0.45 * taper)
    coverage = np.where(inside, coverage, 0.0)
    wy = np.mod(gy, size)
    wx = np.mod(gx, size)
    if paint_value is None:
        np.maximum.at(canvas, (wy, wx), coverage)
    else:
        canvas[wy, wx] = canvas[wy, wx] * (1.0 - coverage) + paint_value * coverage


def hatch_layer(size, rng, angle, count, length_range, thickness_range, jitter):
    canvas = np.zeros((size, size), dtype=np.float64)
    for _ in range(count):
        a = angle + rng.normal(0.0, jitter)
        stamp_stroke(canvas, rng, a, rng.uniform(*length_range), rng.uniform(*thickness_range), rng.uniform(0.75, 1.0))
    return canvas


def generate_hatch(path, size=512, seed=7):
    rng = np.random.default_rng(seed)
    single = hatch_layer(size, rng, np.radians(38.0), 260, (50, 150), (1.1, 2.1), 0.05)
    cross = hatch_layer(size, rng, np.radians(-52.0), 300, (40, 130), (1.0, 1.9), 0.06)
    mask_noise = normalize(periodic_blur(rng.standard_normal((size, size)), 18.0))
    single *= np.clip(mask_noise * 1.6 - 0.15, 0.0, 1.0) * 0.5 + 0.5
    rgb = np.stack([single, cross, np.zeros_like(single)], axis=-1)
    write_png(path, rgb)


def generate_paper(path, size=1024, seed=11):
    rng = np.random.default_rng(seed)
    grain = normalize(periodic_blur(rng.standard_normal((size, size)), 0.8))
    mottling = normalize(periodic_blur(rng.standard_normal((size, size)), 24.0))
    clouds = normalize(periodic_blur(rng.standard_normal((size, size)), 90.0))
    fibers = np.zeros((size, size))
    for _ in range(900):
        stamp_stroke(fibers, rng, rng.uniform(0, np.pi), rng.uniform(8, 40), rng.uniform(0.3, 0.7), rng.uniform(0.2, 0.6))
    paper = 0.5 + (grain - 0.5) * 0.35 + (mottling - 0.5) * 0.35 + (clouds - 0.5) * 0.3 - fibers * 0.12
    write_png(path, np.clip(paper, 0.0, 1.0))


def generate_brush(path, size=1024, seed=23):
    rng = np.random.default_rng(seed)
    canvas = 0.5 + (normalize(periodic_blur(rng.standard_normal((size, size)), 60.0)) - 0.5) * 0.6
    tone = normalize(periodic_blur(rng.standard_normal((size, size)), 40.0))
    for index in range(2600):
        cx, cy = rng.integers(0, size, 2)
        base = tone[cy, cx]
        value = np.clip(base + rng.normal(0.0, 0.16), 0.0, 1.0)
        angle = np.radians(25.0) + rng.normal(0.0, 0.35)
        thickness = rng.uniform(4.0, 11.0) if index < 1800 else rng.uniform(1.5, 4.0)
        stamp_stroke(canvas, rng, angle, rng.uniform(40, 170), thickness, rng.uniform(0.35, 0.8), value)
    grain = normalize(periodic_blur(rng.standard_normal((size, size)), 1.2))
    canvas = canvas + (grain - 0.5) * 0.08
    write_png(path, np.clip(canvas, 0.0, 1.0))


def generate_tufts(path, size=1024, seed=31):
    rng = np.random.default_rng(seed)
    canvas = np.zeros((size, size))
    blade_direction = np.radians(-45.0)
    for _ in range(46):
        cx, cy = rng.uniform(0, size, 2)
        for _ in range(rng.integers(4, 9)):
            angle = blade_direction + rng.normal(0.0, 0.32)
            length = rng.uniform(45, 105)
            offset = rng.normal(0.0, 10.0, 2)
            direction = np.array([np.cos(angle), np.sin(angle)])
            center = np.array([cx, cy]) + offset + direction * length * 0.5
            stamp_at(canvas, center, angle, length, rng.uniform(2.5, 5.0), rng.uniform(0.8, 1.0))
    for _ in range(70):
        center = rng.uniform(0, size, 2)
        stamp_at(canvas, center, rng.uniform(0, np.pi), rng.uniform(20, 60), rng.uniform(1.2, 2.4), rng.uniform(0.6, 0.9))
    write_png(path, canvas)


def stamp_at(canvas, center, angle, length, thickness, opacity):
    size = canvas.shape[0]
    cx, cy = center
    direction = np.array([np.cos(angle), np.sin(angle)])
    normal = np.array([-direction[1], direction[0]])
    half = length * 0.5
    reach = int(half + thickness + 3)
    xs = np.arange(int(cx) - reach, int(cx) + reach + 1)
    ys = np.arange(int(cy) - reach, int(cy) + reach + 1)
    gx, gy = np.meshgrid(xs, ys)
    px = gx - cx
    py = gy - cy
    along = px * direction[0] + py * direction[1]
    across = px * normal[0] + py * normal[1]
    t = np.clip(along / half, -1.0, 1.0)
    local_thickness = thickness * np.clip(0.5 - t * 0.5, 0.05, 1.0)
    inside = np.abs(along) <= half
    coverage = np.clip(local_thickness + 0.5 - np.abs(across), 0.0, 1.0) * opacity
    coverage = np.where(inside, coverage, 0.0)
    np.maximum.at(canvas, (np.mod(gy, size), np.mod(gx, size)), coverage)


def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def grade(rgb):
    luma = (rgb * np.array([0.2126, 0.7152, 0.0722])).sum(axis=-1, keepdims=True)
    curve = rgb + (smoothstep(0.0, 1.0, rgb) - rgb) * 0.35
    curve_luma = (curve * np.array([0.2126, 0.7152, 0.0722])).sum(axis=-1, keepdims=True)
    saturated = curve_luma + (curve - curve_luma) * 0.97
    shadow_weight = (1.0 - smoothstep(0.0, 0.55, luma)) ** 1.5
    highlight_weight = smoothstep(0.45, 1.0, luma) ** 1.2
    shadow_tint = np.array([0.16, 0.24, 0.27])
    highlight_tint = np.array([1.0, 0.86, 0.62])
    toned = saturated * (1.0 - shadow_weight * 0.3) + shadow_tint * shadow_weight * 0.3 * (saturated.mean(axis=-1, keepdims=True) + 0.25)
    toned = toned * (1.0 - highlight_weight * 0.18) + toned * highlight_tint * highlight_weight * 0.18 * 1.12
    floor = np.array([0.03, 0.028, 0.032])
    toned = floor + toned * (1.0 - floor)
    return np.clip(toned, 0.0, 1.0)


def generate_lut(path, size=32):
    axis = np.linspace(0.0, 1.0, size)
    blue, green, red = np.meshgrid(axis, axis, axis, indexing="ij")
    rgb = np.stack([red, green, blue], axis=-1)
    graded = grade(rgb)
    strip = np.zeros((size, size * size, 3))
    for b in range(size):
        strip[:, b * size:(b + 1) * size, :] = graded[b]
    write_png(path, strip[::-1])


if __name__ == "__main__":
    output = Path(sys.argv[1])
    output.mkdir(parents=True, exist_ok=True)
    targets = sys.argv[2:] or ["hatch", "paper", "lut", "brush", "tufts"]
    if "hatch" in targets:
        generate_hatch(output / "Hatch_Ink.png")
    if "paper" in targets:
        generate_paper(output / "Paper_Grain.png")
    if "lut" in targets:
        generate_lut(output / "LUT_Ravenswatch.png")
    if "brush" in targets:
        generate_brush(output / "Brush_Strokes.png")
    if "tufts" in targets:
        generate_tufts(output / "Ground_InkMarks.png")
