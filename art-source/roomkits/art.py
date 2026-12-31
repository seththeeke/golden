"""Paints the room kits' twelve canvases (docs/specs/26-house-art.md section 4.12).

Run: blender -b --factory-startup --python art-source/roomkits/art.py [-- --out <dir>]
Writes game/Assets/Art/Textures/House/Art_KitArt<n>_Albedo.png, n 0 to 11, 1024 square.

Original paintings in the house's warm palette: hills, a seascape, color fields, a
mid-century geometric, a botanical, a sunset, mountains, circles, stripes, a meadow, arches
and a harbor. Each kit canvas draws one, chosen per piece in HouseSkins.
"""

import math
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
import golden_blender as g  # noqa: E402

SIZE = 1024


def rgb(h):
    return np.array([((h >> 16) & 255) / 255.0, ((h >> 8) & 255) / 255.0, (h & 255) / 255.0], dtype=np.float32)


def grid():
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE
    return x, 1.0 - y


def noise(rng, cells):
    base = rng.random((cells + 1, cells + 1)).astype(np.float32)
    x, y = grid()
    gx, gy = x * cells, y * cells
    x0, y0 = np.floor(gx).astype(int), np.floor(gy).astype(int)
    fx, fy = gx - x0, gy - y0
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    x1, y1 = np.minimum(x0 + 1, cells), np.minimum(y0 + 1, cells)
    top = base[y0, x0] * (1 - fx) + base[y0, x1] * fx
    bottom = base[y1, x0] * (1 - fx) + base[y1, x1] * fx
    return top * (1 - fy) + bottom * fy


def fill(img, mask, color):
    img[mask] = rgb(color)


def vertical(top, bottom):
    x, y = grid()
    return rgb(bottom)[None, None, :] * (1 - y[..., None]) + rgb(top)[None, None, :] * y[..., None]


def hills(rng):
    img = vertical(0xF3D9A4, 0xF7EBD3)
    x, y = grid()
    for i, (color, base, amp, freq) in enumerate(((0x9DB07A, 0.42, 0.06, 2.0), (0x6F8F5B, 0.3, 0.07, 3.1), (0x4E6B47, 0.16, 0.05, 4.3))):
        ridge = base + amp * np.sin(x * freq * math.pi + i * 1.7) + 0.02 * (noise(rng, 6) - 0.5)
        fill(img, y < ridge, color)
    sun = (x - 0.72) ** 2 + (y - 0.72) ** 2 < 0.012
    fill(img, sun, 0xE9A23B)
    return img


def seascape(rng):
    img = vertical(0xBFD8E4, 0xF2EEE4)
    x, y = grid()
    sea = y < 0.42
    img[sea] = (vertical(0x5E8FA8, 0x2F5D78))[sea]
    for k in range(9):
        band = np.abs(y - (0.38 - k * 0.04) - 0.006 * np.sin(x * 30 + k)) < 0.003
        img[band & sea] = rgb(0xE8F0F2)
    fill(img, (y < 0.12) & (y < 0.12 - 0.05 * np.sin(x * 3.0)), 0xD9C49A)
    fill(img, (np.abs(x - 0.3) < 0.002) & (y > 0.42) & (y < 0.5), 0x3A3A3C)
    fill(img, ((x - 0.3) ** 2 * 6 + (y - 0.5) ** 2 * 40 < 0.002) & (x > 0.3), 0xF4F2EC)
    return img


def color_fields(rng):
    img = np.broadcast_to(rgb(0xE7DCC6), (SIZE, SIZE, 3)).copy()
    x, y = grid()
    edge = 0.015 * (noise(rng, 24) - 0.5)
    fill(img, (y > 0.55 + edge) & (y < 0.9) & (x > 0.08) & (x < 0.92), 0xC0623E)
    fill(img, (y > 0.12) & (y < 0.5 + edge) & (x > 0.08) & (x < 0.92), 0x3F5E6E)
    fill(img, (y > 0.5) & (y < 0.55) & (x > 0.08) & (x < 0.92), 0xE0B04B)
    return img


def geometric(rng):
    img = np.broadcast_to(rgb(0xF1E8D6), (SIZE, SIZE, 3)).copy()
    x, y = grid()
    fill(img, (x < 0.5) & (y > 0.5), 0x2F4A57)
    fill(img, (x - 0.5) ** 2 + (y - 0.5) ** 2 < 0.09, 0xD9A23A)
    fill(img, ((x - 0.5) ** 2 + (y - 0.5) ** 2 < 0.09) & (x > 0.5) & (y < 0.5), 0xC26A44)
    fill(img, (np.abs(x - y) < 0.01), 0x2B2B2B)
    fill(img, (x > 0.7) & (x < 0.88) & (y > 0.68) & (y < 0.86), 0x7D8C7A)
    return img


def botanical(rng):
    img = np.broadcast_to(rgb(0xF4EEE2), (SIZE, SIZE, 3)).copy()
    x, y = grid()
    stem = np.abs(x - 0.5 - 0.04 * np.sin(y * 5)) < 0.006
    fill(img, stem & (y > 0.1) & (y < 0.85), 0x4E6B47)
    for k in range(9):
        t = 0.18 + k * 0.075
        side = 1 if k % 2 else -1
        cx = 0.5 + 0.04 * math.sin(t * 5) + side * 0.11
        ang = side * 0.6
        dx, dy = x - cx, y - t
        u = dx * math.cos(ang) + dy * math.sin(ang)
        v = -dx * math.sin(ang) + dy * math.cos(ang)
        leaf = (u / 0.12) ** 2 + (v / 0.035) ** 2 < 1
        fill(img, leaf, 0x6F8F5B if k % 3 else 0x8FA86E)
    fill(img, (x - 0.5) ** 2 + (y - 0.88) ** 2 < 0.004, 0xE07A5F)
    return img


def sunset(rng):
    img = vertical(0xE9A06A, 0xF5D7A1)
    x, y = grid()
    sky = vertical(0x6B5B95, 0xE8875B)
    img = np.where((y > 0.35)[..., None], sky, img)
    fill(img, (x - 0.5) ** 2 + (y - 0.36) ** 2 < 0.02, 0xF6C25B)
    fill(img, y < 0.3, 0x3D3B4F)
    for k in range(6):
        fill(img, (np.abs(y - (0.27 - k * 0.04)) < 0.004) & (np.abs(x - 0.5) < 0.18 - k * 0.02), 0xF2B45A)
    return img


def mountains(rng):
    img = vertical(0xDCE6EA, 0xF5F0E6)
    x, y = grid()
    for color, peak, height, width in ((0x8A9BA8, 0.35, 0.75, 0.45), (0x5D707E, 0.68, 0.62, 0.4), (0x3D4E5A, 0.15, 0.5, 0.35)):
        slope = height - np.abs(x - peak) / width * height
        fill(img, y < slope, color)
        fill(img, (y < slope) & (y > height - 0.08) & (y > slope - 0.08), 0xF4F2EC)
    fill(img, y < 0.12, 0x6F8F5B)
    return img


def circles(rng):
    img = np.broadcast_to(rgb(0x2F3A40), (SIZE, SIZE, 3)).copy()
    x, y = grid()
    for cx, cy, r, color in ((0.32, 0.62, 0.2, 0xD9A23A), (0.62, 0.42, 0.24, 0xC26A44), (0.7, 0.72, 0.1, 0xE7DCC6), (0.25, 0.25, 0.08, 0x7D8C7A)):
        ring = np.abs(np.sqrt((x - cx) ** 2 + (y - cy) ** 2) - r) < 0.02
        img[ring] = rgb(color)
    return img


def stripes(rng):
    img = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
    x, _ = grid()
    palette = [0xE7DCC6, 0xC0623E, 0xE0B04B, 0x3F5E6E, 0x7D8C7A, 0xF1E8D6, 0x2F4A57]
    widths = rng.uniform(0.05, 0.2, 12)
    edges = np.cumsum(widths / widths.sum())
    for i in range(len(edges)):
        lo = 0 if i == 0 else edges[i - 1]
        fill(img, (x >= lo) & (x <= edges[i] + 1e-6), palette[i % len(palette)])
    return img


def meadow(rng):
    img = vertical(0xCFE3EA, 0xF4EEDC)
    x, y = grid()
    fill(img, y < 0.45 + 0.03 * np.sin(x * 4), 0x8FA86E)
    for _ in range(260):
        cx, cy = rng.random(), rng.random() * 0.4
        color = [0xE07A5F, 0xF2CC5B, 0xF4F2EC, 0xB07AA1][rng.integers(4)]
        fill(img, (x - cx) ** 2 + (y - cy) ** 2 < 0.00008 + 0.0002 * (0.4 - cy), color)
    return img


def arches(rng):
    img = np.broadcast_to(rgb(0xF1E4CF), (SIZE, SIZE, 3)).copy()
    x, y = grid()
    for k, color in enumerate((0xC26A44, 0xD9A23A, 0x7D8C7A)):
        r_out, r_in = 0.36 - k * 0.1, 0.27 - k * 0.1
        d = np.sqrt((x - 0.5) ** 2 + (y - 0.2) ** 2)
        fill(img, (d < r_out) & (d > max(r_in, 0.0)) & (y > 0.2), color)
        fill(img, (np.abs(x - 0.5) < r_out) & (np.abs(x - 0.5) > r_in) & (y > 0.08) & (y <= 0.2), color)
    return img


def harbor(rng):
    img = vertical(0xF0D9B5, 0xF6EFE2)
    x, y = grid()
    fill(img, y < 0.35, 0x41708A)
    for k, (cx, color) in enumerate(((0.2, 0xC0623E), (0.45, 0xE0B04B), (0.72, 0xF4F2EC))):
        hull = (np.abs(x - cx) < 0.09 - (0.33 - y) * 0.4) & (y > 0.3) & (y < 0.36)
        fill(img, hull, color)
        fill(img, (np.abs(x - cx) < 0.003) & (y > 0.36) & (y < 0.6), 0x3A3A3C)
        sail = (x > cx + 0.005) & (x < cx + 0.005 + (0.6 - y) * 0.35) & (y > 0.38) & (y < 0.6)
        fill(img, sail, 0xF4F2EC if k != 2 else 0xD9A23A)
    return img


PAINTINGS = [hills, seascape, color_fields, geometric, botanical, sunset, mountains, circles, stripes, meadow, arches, harbor]


def build():
    out = g.argument("out") or os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "House")
    os.makedirs(out, exist_ok=True)
    for n, paint in enumerate(PAINTINGS):
        rng = np.random.default_rng(100 + n)
        img = paint(rng)
        x, y = grid()
        canvas = 0.93 + 0.07 * noise(rng, 180)
        img = np.clip(img * canvas[..., None], 0, 1)
        rgba = np.concatenate([img.astype(np.float32), np.ones((SIZE, SIZE, 1), dtype=np.float32)], axis=-1)
        image = bpy.data.images.new(f"Art_KitArt{n}", SIZE, SIZE, alpha=True)
        image.pixels = np.flipud(rgba).ravel()
        path = os.path.join(out, f"Art_KitArt{n}_Albedo.png")
        image.filepath_raw = path
        image.file_format = "PNG"
        image.save()
        bpy.data.images.remove(image)
        print("PNG", path)


build()
