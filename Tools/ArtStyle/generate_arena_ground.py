import math
import random
import struct
import sys
import zlib
from pathlib import Path


def write_png(path, size, channels, rows):
    raw = b"".join(b"\x00" + bytes(row) for row in rows)

    def chunk(tag, payload):
        body = tag + payload
        return struct.pack(">I", len(payload)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    header = struct.pack(">IIBBBBB", size, size, 8, {1: 0, 3: 2}[channels], 0, 0, 0)
    Path(path).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def smoothstep(edge0, edge1, value):
    t = min(max((value - edge0) / (edge1 - edge0), 0.0), 1.0)
    return t * t * (3.0 - 2.0 * t)


def noise_layer(size, cells, rng):
    grid = [[rng.random() for _ in range(cells)] for _ in range(cells)]
    axis = []
    for index in range(size):
        position = index * cells / size
        cell = int(position)
        t = position - cell
        axis.append((cell, (cell + 1) % cells, t * t * (3.0 - 2.0 * t)))
    rows = []
    for y0, y1, ty in axis:
        blended = [a + (b - a) * ty for a, b in zip(grid[y0], grid[y1])]
        rows.append([blended[x0] + (blended[x1] - blended[x0]) * tx for x0, x1, tx in axis])
    return rows


def fractal_noise(size, octaves, rng):
    layers = [(noise_layer(size, cells, rng), weight) for cells, weight in octaves]
    total = sum(weight for _, weight in layers)
    return [[sum(layer[y][x] * weight for layer, weight in layers) / total for x in range(size)] for y in range(size)]


def generate_paint(path, size=1024, seed=5):
    rng = random.Random(seed)
    broad = fractal_noise(size, [(7, 1.0), (15, 0.5), (41, 0.22), (120, 0.14), (300, 0.08)], rng)
    second = fractal_noise(size, [(10, 1.0), (23, 0.5), (64, 0.25), (170, 0.14)], rng)
    grain = fractal_noise(size, [(90, 1.0), (256, 0.7)], rng)
    soil, moss, clay, ash = (0.41, 0.375, 0.30), (0.355, 0.37, 0.275), (0.465, 0.395, 0.30), (0.325, 0.32, 0.29)
    rows = []
    for y in range(size):
        row = []
        for x in range(size):
            moss_amount = smoothstep(0.50, 0.55, broad[y][x])
            clay_amount = smoothstep(0.55, 0.60, second[y][x])
            ash_amount = 1.0 - smoothstep(0.37, 0.42, broad[y][x])
            shade = 0.93 + 0.14 * grain[y][x]
            for channel in range(3):
                value = soil[channel] + (moss[channel] - soil[channel]) * moss_amount
                value += (clay[channel] - value) * clay_amount * 0.8
                value += (ash[channel] - value) * ash_amount
                row.append(min(255, max(0, int(value * shade * 255.0 + 0.5))))
        rows.append(row)
    write_png(path, size, 3, rows)


def stamp(canvas, size, x0, y0, x1, y1, width0, width1, opacity):
    dx, dy = x1 - x0, y1 - y0
    squared = dx * dx + dy * dy or 1e-6
    margin = max(width0, width1) + 1.5
    for y in range(int(min(y0, y1) - margin), int(max(y0, y1) + margin) + 1):
        row = canvas[y % size]
        for x in range(int(min(x0, x1) - margin), int(max(x0, x1) + margin) + 1):
            t = min(max(((x - x0) * dx + (y - y0) * dy) / squared, 0.0), 1.0)
            distance = math.hypot(x - x0 - dx * t, y - y0 - dy * t)
            coverage = min(max(width0 + (width1 - width0) * t + 0.5 - distance, 0.0), 1.0) * opacity
            value = int(coverage * 255.0)
            if value > row[x % size]:
                row[x % size] = value


def blade(canvas, size, rng, x, y, angle, length, width):
    bend = rng.uniform(-0.35, 0.35)
    points = [(x, y)]
    for step in range(3):
        heading = angle + bend * step
        points.append((points[-1][0] + math.cos(heading) * length / 3.0, points[-1][1] + math.sin(heading) * length / 3.0))
    widths = [width * 0.7, width, width * 0.65, 0.2]
    for index in range(3):
        stamp(canvas, size, *points[index], *points[index + 1], widths[index], widths[index + 1], 1.0)


def generate_ink(path, size=2048, seed=19):
    rng = random.Random(seed)
    canvas = [bytearray(size) for _ in range(size)]
    screen_up = math.radians(-45.0)
    for _ in range(26):
        field_x, field_y, spread = rng.uniform(0, size), rng.uniform(0, size), rng.uniform(40, 170)
        for _ in range(int(spread / 9)):
            tuft_x, tuft_y = rng.gauss(field_x, spread), rng.gauss(field_y, spread)
            for _ in range(rng.randint(3, 7)):
                blade(canvas, size, rng, tuft_x + rng.gauss(0, 13), tuft_y + rng.gauss(0, 7), screen_up + rng.gauss(0, 0.3), rng.uniform(28, 66), rng.uniform(1.8, 3.2))
    for _ in range(15):
        x, y, angle = rng.uniform(0, size), rng.uniform(0, size), rng.uniform(0, math.pi)
        for index in range(rng.randint(2, 4)):
            length, gap = rng.uniform(50, 115), index * rng.uniform(13, 17)
            blade(canvas, size, rng, x - math.sin(angle) * gap, y + math.cos(angle) * gap, angle + rng.gauss(0, 0.05), length, rng.uniform(1.5, 2.6))
    for _ in range(12):
        x, y, angle = rng.uniform(0, size), rng.uniform(0, size), rng.uniform(0, 2 * math.pi)
        count = rng.randint(5, 10)
        for index in range(count):
            heading = angle + rng.gauss(0, 0.55)
            length = rng.uniform(22, 50)
            next_x, next_y = x + math.cos(heading) * length, y + math.sin(heading) * length
            stamp(canvas, size, x, y, next_x, next_y, 2.4 * (1 - index / count) + 0.3, 2.4 * (1 - (index + 1) / count) + 0.3, 0.9)
            if rng.random() < 0.35:
                side = heading + rng.choice((-0.9, 0.9))
                stamp(canvas, size, next_x, next_y, next_x + math.cos(side) * 26, next_y + math.sin(side) * 26, 1.5, 0.2, 0.9)
            x, y = next_x, next_y
    write_png(path, size, 1, canvas)


if __name__ == "__main__":
    output = Path(sys.argv[1])
    output.mkdir(parents=True, exist_ok=True)
    targets = sys.argv[2:] or ["paint", "ink"]
    if "paint" in targets:
        generate_paint(output / "ArenaGround_Paint.png")
    if "ink" in targets:
        generate_ink(output / "ArenaGround_Ink.png")
