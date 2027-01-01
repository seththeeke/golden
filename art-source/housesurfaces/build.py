"""Builds the house's surface textures (docs/specs/26-house-art.md section 4.1).

Run: blender -b --factory-startup --python art-source/housesurfaces/build.py [-- --only <Name>] [-- --preview <dir>]
Writes game/Assets/Art/Textures/House/<Name>_Albedo.png and, for most surfaces, <Name>_Normal.png.

Every texture tiles. Its real-world size is in TEXTURES below, and the Unity material's
tiling comes from that size (HouseSkins.SurfaceTile), so a plank, a brick and a tile keep
their real sizes on every wall and floor.
"""

import math
import os
import random
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402

OUT = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "House")


def hex_rgb(rgb):
    return np.array([((rgb >> 16) & 255) / 255.0, ((rgb >> 8) & 255) / 255.0, (rgb & 255) / 255.0], dtype=np.float32)


def value_noise(h, w, cells_y, cells_x, rng):
    """Tileable smooth noise in 0..1 with `cells` lattice cells across each axis."""
    grid = rng.random((cells_y, cells_x)).astype(np.float32)
    ys = np.arange(h, dtype=np.float32) * cells_y / h
    xs = np.arange(w, dtype=np.float32) * cells_x / w
    y0 = np.floor(ys).astype(int)
    x0 = np.floor(xs).astype(int)
    fy = ys - y0
    fx = xs - x0
    fy = fy * fy * (3 - 2 * fy)
    fx = fx * fx * (3 - 2 * fx)
    y1 = (y0 + 1) % cells_y
    x1 = (x0 + 1) % cells_x
    y0 %= cells_y
    x0 %= cells_x
    a = grid[np.ix_(y0, x0)]
    b = grid[np.ix_(y0, x1)]
    c = grid[np.ix_(y1, x0)]
    d = grid[np.ix_(y1, x1)]
    top = a + (b - a) * fx[None, :]
    bottom = c + (d - c) * fx[None, :]
    return top + (bottom - top) * fy[:, None]


def fractal(h, w, base_y, base_x, octaves, rng):
    total = np.zeros((h, w), dtype=np.float32)
    amp, norm = 1.0, 0.0
    for o in range(octaves):
        total += amp * value_noise(h, w, base_y * 2 ** o, base_x * 2 ** o, rng)
        norm += amp
        amp *= 0.5
    return total / norm


def normal_from_height(height, strength):
    """A tangent-space normal map (OpenGL, +Y up) from a tileable height field in 0..1."""
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5 * strength
    n = np.stack([-dx, -dy, np.ones_like(height)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


def save(name, rgb, alpha=None):
    os.makedirs(OUT, exist_ok=True)
    h, w = rgb.shape[:2]
    a = np.ones((h, w), dtype=np.float32) if alpha is None else alpha.astype(np.float32)
    rgba = np.concatenate([np.clip(rgb, 0, 1).astype(np.float32), a[..., None]], axis=-1)
    image = bpy.data.images.new(name, w, h, alpha=True)
    image.pixels = rgba.ravel()
    path = os.path.join(OUT, name + ".png")
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    print("PNG", path)


def soft_lines(coord, period, width):
    """1 on a line every `period` pixels along `coord`, fading over `width` pixels."""
    d = np.abs(((coord + period / 2) % period) - period / 2)
    return np.clip(1.0 - d / width, 0, 1)


# ------------------------------------------------------------------- surfaces

def oak_floor():
    """Honey oak planks 0.15 m wide running along u, with soft grain and dark seams; 2.4 m square."""
    size, meters = 2048, 2.4
    px = size / meters
    rng = np.random.default_rng(3)
    h = w = size
    plank_w = 0.15 * px
    rows = int(round(size / plank_w))
    plank_w = size / rows
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    base = hex_rgb(0xC49A63)
    albedo = np.zeros((h, w, 3), dtype=np.float32)
    seam = np.zeros((h, w), dtype=np.float32)
    grain = fractal(h, w, 64, 4, 3, rng)
    streak = fractal(h, w, 160, 2, 2, rng)
    for r in range(rows):
        mask_rows = slice(int(round(r * plank_w)), int(round((r + 1) * plank_w)))
        x = 0.0
        offset = rng.uniform(0, 1.2) * px
        lengths = []
        while x < size + 3 * px:
            lengths.append(rng.uniform(0.9, 2.1) * px)
            x += lengths[-1]
        starts = np.cumsum([0] + lengths[:-1]) - offset
        cols = xx[mask_rows]
        ends = starts % size
        for e in ends:
            d = np.abs(((cols - e + size / 2) % size) - size / 2)
            seam[mask_rows] = np.maximum(seam[mask_rows], np.clip(1.0 - d / 2.2, 0, 1))
        tone = rng.uniform(0.86, 1.1)
        warm = rng.uniform(-0.04, 0.04)
        tint = base * tone + np.array([warm, warm * 0.4, -warm * 0.6], dtype=np.float32)
        albedo[mask_rows] = tint
    edge = soft_lines(yy, plank_w, 2.4)
    seam = np.maximum(seam, edge)
    shade = 0.9 + 0.12 * (grain - 0.5) * 2 + 0.06 * (streak - 0.5)
    albedo *= shade[..., None]
    albedo = albedo * (1 - 0.55 * seam[..., None])
    height = 1.0 - 0.8 * seam + 0.03 * grain
    save("OakFloor_Albedo", albedo)
    save("OakFloor_Normal", normal_from_height(height, 6.0))


def plaster():
    """Beige plaster: barely mottled, with a soft trowel texture; 2 m square."""
    size = 1024
    rng = np.random.default_rng(5)
    mottle = fractal(size, size, 6, 6, 4, rng)
    fine = fractal(size, size, 64, 64, 2, rng)
    albedo = hex_rgb(0xE3D8C6)[None, None, :] * (0.97 + 0.05 * (mottle[..., None] - 0.5))
    save("Plaster_Albedo", albedo)
    save("Plaster_Normal", normal_from_height(0.5 * mottle + 0.5 * fine, 1.5))


def ceiling():
    """White ceiling with a fine orange-peel texture; 1.5 m square."""
    size = 1024
    rng = np.random.default_rng(7)
    peel = fractal(size, size, 96, 96, 2, rng)
    broad = fractal(size, size, 4, 4, 3, rng)
    albedo = hex_rgb(0xF2F0EA)[None, None, :] * (0.985 + 0.02 * (broad[..., None] - 0.5))
    save("Ceiling_Albedo", albedo)
    save("Ceiling_Normal", normal_from_height(peel, 2.5))


def white_brick():
    """White painted brick in running bond, 0.19 by 0.065 m bricks with 0.01 m mortar; 0.8 m square."""
    size, meters = 1024, 0.8
    px = size / meters
    rng = np.random.default_rng(11)
    course = 0.08 * px
    unit = 0.2 * px
    mortar = 0.01 * px
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    row = np.floor(yy / course).astype(int)
    shifted = xx + (row % 2) * unit * 0.5
    col = np.floor(shifted / unit).astype(int)
    fy = yy - row * course
    fx = shifted - col * unit
    edge = np.minimum(np.minimum(fy, course - fy), np.minimum(fx, unit - fx))
    brick = np.clip((edge - mortar * 0.5) / 2.0, 0, 1)
    bevel = np.clip((edge - mortar * 0.5) / (0.012 * px), 0, 1)
    ids = (row * 37 + col * 11) % 997
    tone = (np.sin(ids * 12.9898) * 43758.5453) % 1.0
    face = fractal(size, size, 24, 24, 3, rng)
    white = hex_rgb(0xEDEBE6)
    mortar_c = hex_rgb(0xD6D2C9)
    brick_c = white[None, None, :] * (0.95 + 0.06 * tone[..., None] + 0.04 * (face[..., None] - 0.5))
    albedo = mortar_c[None, None, :] * (1 - brick[..., None]) + brick_c * brick[..., None]
    height = 0.35 * (1 - brick) + brick * (0.75 + 0.25 * bevel) + 0.06 * face
    save("WhiteBrick_Albedo", albedo)
    save("WhiteBrick_Normal", normal_from_height(height, 8.0))


def white_tile():
    """Glossy white square tiles 0.15 m with light grey grout; 0.6 m square."""
    size, meters = 1024, 0.6
    px = size / meters
    rng = np.random.default_rng(13)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    tile = 0.15 * px
    fx = xx % tile
    fy = yy % tile
    edge = np.minimum(np.minimum(fx, tile - fx), np.minimum(fy, tile - fy))
    grout = 0.004 * px
    face = np.clip((edge - grout) / 1.5, 0, 1)
    round_edge = np.clip((edge - grout) / (0.006 * px), 0, 1)
    ids = np.floor(xx / tile) * 7 + np.floor(yy / tile) * 13
    tone = (np.sin(ids * 78.233) * 43758.5453) % 1.0
    albedo = hex_rgb(0xC9C7C2)[None, None, :] * (1 - face[..., None]) + hex_rgb(0xF4F3EF)[None, None, :] * (0.98 + 0.03 * tone[..., None]) * face[..., None]
    height = 0.3 * (1 - face) + face * (0.8 + 0.2 * np.sqrt(round_edge))
    save("WhiteTile_Albedo", albedo)
    save("WhiteTile_Normal", normal_from_height(height, 6.0))


def carpet_living():
    """A modern living-room rug: warm cream field, charcoal inset frame, two offset arcs in mustard and terracotta; one image over the whole 7.3 m rug."""
    size = 2048
    rng = np.random.default_rng(17)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    fiber = fractal(size, size, 512, 512, 1, rng)
    field = hex_rgb(0xE6DED0)
    albedo = np.broadcast_to(field, (size, size, 3)).copy()
    frame_out, frame_in = 0.06, 0.085
    d = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy))
    band = ((d > frame_out) & (d < frame_in)).astype(np.float32)
    border = (d < 0.025).astype(np.float32)
    charcoal = hex_rgb(0x3A3A3C)
    albedo = albedo * (1 - band[..., None]) + charcoal * band[..., None]
    albedo = albedo * (1 - border[..., None]) + hex_rgb(0x5A5652) * border[..., None]
    for cx, cy, r, w, color in ((0.32, 0.66, 0.34, 0.018, 0xD9A23A), (0.66, 0.36, 0.30, 0.014, 0xC26A44), (0.62, 0.62, 0.16, 0.010, 0x3A3A3C)):
        dist = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
        ring = (np.abs(dist - r) < w) & (d > frame_in + 0.01)
        albedo[ring] = hex_rgb(color)
    block = (xx > 0.14) & (xx < 0.30) & (yy > 0.16) & (yy < 0.24)
    albedo[block] = hex_rgb(0x7D8C7A)
    albedo *= (0.94 + 0.1 * fiber[..., None])
    save("CarpetLiving_Albedo", albedo)
    save("CarpetLiving_Normal", normal_from_height(fiber, 1.2))


def carpet_dining():
    """A modern dining rug: slate blue field with cream and pale-blue offset stripes; one image over the 3.66 by 5.18 m rug."""
    w, h = 1448, 2048
    rng = np.random.default_rng(19)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    v = yy / h
    u = xx / w
    fiber = fractal(h, w, 512, 362, 1, rng)
    slate = hex_rgb(0x52606F)
    albedo = np.broadcast_to(slate, (h, w, 3)).copy()
    for start, width, color in ((0.14, 0.012, 0xE8E2D6), (0.175, 0.004, 0xE8E2D6), (0.82, 0.012, 0xE8E2D6), (0.79, 0.004, 0xE8E2D6), (0.47, 0.06, 0x6C7E91), (0.55, 0.008, 0xD9C7A0)):
        albedo[(v > start) & (v < start + width)] = hex_rgb(color)
    edge = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))
    albedo[edge < 0.02] = hex_rgb(0x414C58)
    albedo *= (0.93 + 0.12 * fiber[..., None])
    save("CarpetDining_Albedo", albedo)
    save("CarpetDining_Normal", normal_from_height(fiber, 1.2))


def lawn():
    """A cartoon lawn: mid green with darker and lighter patches and fine blade speckle; 4 m square."""
    size = 1024
    rng = np.random.default_rng(23)
    patches = fractal(size, size, 4, 4, 4, rng)
    speckle = fractal(size, size, 256, 256, 1, rng)
    dark, light = hex_rgb(0x4F7A3A), hex_rgb(0x7FA651)
    t = np.clip(patches * 1.3 - 0.15, 0, 1)
    albedo = dark * (1 - t[..., None]) + light * t[..., None]
    albedo *= (0.9 + 0.18 * speckle[..., None])
    save("Lawn_Albedo", albedo)
    save("Lawn_Normal", normal_from_height(speckle, 2.0))


def strokes(size, count, rng, root_spread, tip_spread, tip_low, tip_high, width, curve):
    """Alpha of tapered strokes rising from the bottom center."""
    alpha = np.zeros((size, size), dtype=np.float32)
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    shade = np.zeros((size, size), dtype=np.float32)
    for _ in range(count):
        rx = 0.5 + rng.uniform(-root_spread, root_spread)
        tx = 0.5 + rng.uniform(-tip_spread, tip_spread)
        ty = rng.uniform(tip_low, tip_high)
        bend = rng.uniform(-curve, curve)
        bw = width * rng.uniform(0.7, 1.3)
        tone = rng.uniform(0.0, 1.0)
        for k in range(160):
            t = k / 159
            x = rx + (tx - rx) * t + bend * t * t
            y = 0.01 + (ty - 0.01) * t
            r = bw * (1 - t) ** 0.8 + 0.0015
            cx, cy, rr = x * size, y * size, r * size
            x0, x1 = int(max(0, cx - rr - 2)), int(min(size, cx + rr + 3))
            y0, y1 = int(max(0, cy - rr - 2)), int(min(size, cy + rr + 3))
            if x1 <= x0 or y1 <= y0:
                continue
            d = np.sqrt((xs[y0:y1, x0:x1] - cx) ** 2 + (ys[y0:y1, x0:x1] - cy) ** 2)
            stamp = np.clip(rr + 1.0 - d, 0.0, 1.0)
            newer = stamp > alpha[y0:y1, x0:x1]
            alpha[y0:y1, x0:x1] = np.maximum(alpha[y0:y1, x0:x1], stamp)
            shade[y0:y1, x0:x1] = np.where(newer, tone * 0.6 + 0.4 * t, shade[y0:y1, x0:x1])
    return alpha, shade, ys / size


def grass_card():
    """A clump of cartoon grass blades for alpha-cut cards, root at the bottom center."""
    size = 512
    rng = np.random.default_rng(29)
    alpha, shade, v = strokes(size, 26, rng, 0.18, 0.42, 0.55, 0.97, 0.022, 0.12)
    dark, light = hex_rgb(0x3F6A2E), hex_rgb(0x9CC064)
    t = np.clip(0.25 + 0.6 * shade, 0, 1)
    albedo = dark * (1 - t[..., None]) + light * t[..., None]
    save("GrassCard_Albedo", albedo, alpha)


def leaf_card():
    """A spray of rounded cartoon leaves for bush cards, a 0.5 m square card."""
    size = 512
    rng = np.random.default_rng(31)
    alpha = np.zeros((size, size), dtype=np.float32)
    tone = np.zeros((size, size), dtype=np.float32)
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32) / size
    for _ in range(55):
        cx, cy = rng.uniform(0.1, 0.9), rng.uniform(0.1, 0.9)
        if (cx - 0.5) ** 2 + (cy - 0.5) ** 2 > 0.17:
            continue
        ang = rng.uniform(0, math.pi)
        a, b = rng.uniform(0.045, 0.07), rng.uniform(0.022, 0.035)
        dx, dy = xs - cx, ys - cy
        u = dx * math.cos(ang) + dy * math.sin(ang)
        w = -dx * math.sin(ang) + dy * math.cos(ang)
        e = (u / a) ** 2 + (w / b) ** 2
        leaf = np.clip((1.0 - e) * 6.0, 0, 1)
        newer = leaf > alpha
        vein = np.clip(1 - np.abs(w) / 0.003, 0, 1) * (np.abs(u) < a * 0.8)
        alpha = np.maximum(alpha, leaf)
        tone = np.where(newer, rng.uniform(0.2, 1.0) - 0.25 * vein, tone)
    dark, light = hex_rgb(0x2F5A2A), hex_rgb(0x6FA04A)
    albedo = dark * (1 - tone[..., None]) + light * tone[..., None]
    save("LeafCard_Albedo", albedo, alpha)


def concrete():
    """Light grey brushed concrete with expansion joints every 1.2 m; 2.4 m square."""
    size, meters = 1024, 2.4
    px = size / meters
    rng = np.random.default_rng(37)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    mottle = fractal(size, size, 8, 8, 4, rng)
    brush = fractal(size, size, 256, 8, 2, rng)
    joint = np.maximum(soft_lines(yy, 1.2 * px, 2.5), soft_lines(xx, 1.2 * px, 2.5))
    albedo = hex_rgb(0xB4B0A8)[None, None, :] * (0.94 + 0.08 * (mottle[..., None] - 0.5) + 0.04 * (brush[..., None] - 0.5))
    albedo *= (1 - 0.35 * joint[..., None])
    save("Concrete_Albedo", albedo)
    save("Concrete_Normal", normal_from_height(0.5 * brush + 0.3 * mottle - 0.8 * joint, 3.0))


# ----------------------------------------------------- whole-house surfaces

def square_tiles(size, px, tile, grout_m):
    """Per-pixel tile ids, the face mask (1 inside a tile) and the rounded-edge ramp of a square grid of `tile` pixels."""
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    fx, fy = xx % tile, yy % tile
    edge = np.minimum(np.minimum(fx, tile - fx), np.minimum(fy, tile - fy))
    grout = grout_m * px
    face = np.clip((edge - grout) / 1.5, 0, 1)
    ids = np.floor(xx / tile) * 7.0 + np.floor(yy / tile) * 13.0
    tone = (np.sin(ids * 78.233) * 43758.5453) % 1.0
    return face, tone, np.clip((edge - grout) / (0.004 * px), 0, 1)


def floor_tile():
    """Kitchen floor: warm greige porcelain 0.6 m tiles, faint stone clouding, light grout; 1.2 m square."""
    size, meters = 1024, 1.2
    px = size / meters
    rng = np.random.default_rng(41)
    face, tone, ramp = square_tiles(size, px, 0.6 * px, 0.0025)
    cloud = fractal(size, size, 6, 6, 5, rng)
    albedo = hex_rgb(0xCFC6B8)[None, None, :] * (0.95 + 0.06 * tone[..., None] + 0.08 * (cloud[..., None] - 0.5))
    albedo = albedo * face[..., None] + hex_rgb(0xA79F94) * (1 - face[..., None])
    save("FloorTile_Albedo", albedo)
    save("FloorTile_Normal", normal_from_height(0.25 * (1 - face) + face * (0.8 + 0.2 * np.sqrt(ramp)) + 0.02 * cloud, 5.0))


def bath_tile():
    """Bath floors: white marble-look 0.3 m tiles with soft grey veins, grey grout; 1.2 m square."""
    size, meters = 1024, 1.2
    px = size / meters
    rng = np.random.default_rng(43)
    face, tone, ramp = square_tiles(size, px, 0.3 * px, 0.002)
    warp = fractal(size, size, 4, 4, 4, rng)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    vein = np.abs(np.sin((xx + yy * 0.6) / size * 2 * math.pi * 3 + warp * 9.0 + tone * 6.0))
    vein = np.clip(1 - vein / 0.05, 0, 1) * 0.5 + np.clip(1 - vein / 0.015, 0, 1) * 0.5
    albedo = hex_rgb(0xF1EFEB)[None, None, :] * (0.97 + 0.03 * tone[..., None]) * (1 - 0.22 * vein[..., None])
    albedo = albedo * face[..., None] + hex_rgb(0xB8B6B2) * (1 - face[..., None])
    save("BathTile_Albedo", albedo)
    save("BathTile_Normal", normal_from_height(0.25 * (1 - face) + face * (0.8 + 0.2 * np.sqrt(ramp)), 5.0))


def bedroom_carpet():
    """Bedroom wall-to-wall carpet: soft oatmeal plush with a fine loop texture; 1 m square."""
    size = 1024
    rng = np.random.default_rng(47)
    loops = fractal(size, size, 384, 384, 1, rng)
    tufts = fractal(size, size, 96, 96, 2, rng)
    shade = fractal(size, size, 6, 6, 3, rng)
    height = 0.6 * loops + 0.4 * tufts
    albedo = hex_rgb(0xCDBFAA)[None, None, :] * (0.86 + 0.2 * height[..., None] + 0.05 * (shade[..., None] - 0.5))
    save("BedroomCarpet_Albedo", albedo)
    save("BedroomCarpet_Normal", normal_from_height(height, 2.5))


def pool_deck():
    """Pool room floor: smooth pale cement, trowel swirls, saw-cut joints every 1.5 m; 3 m square."""
    size, meters = 1024, 3.0
    px = size / meters
    rng = np.random.default_rng(53)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    mottle = fractal(size, size, 6, 6, 5, rng)
    swirl = fractal(size, size, 24, 24, 3, rng)
    joint = np.maximum(soft_lines(yy, 1.5 * px, 1.6), soft_lines(xx, 1.5 * px, 1.6))
    albedo = hex_rgb(0xC9C5BC)[None, None, :] * (0.93 + 0.1 * (mottle[..., None] - 0.5) + 0.05 * (swirl[..., None] - 0.5))
    albedo *= (1 - 0.4 * joint[..., None])
    save("PoolDeck_Albedo", albedo)
    save("PoolDeck_Normal", normal_from_height(0.3 * swirl + 0.2 * mottle - 0.9 * joint, 2.0))


def gravel():
    """Garden paths: pea gravel of mixed warm greys and tans, stones 8 to 18 mm; 1 m square."""
    size = 1024
    px = size / 1.0
    rng = np.random.default_rng(59)
    height = np.zeros((size, size), dtype=np.float32)
    albedo = np.broadcast_to(hex_rgb(0x6E655A), (size, size, 3)).copy()
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    palette = [0xBDB3A4, 0xA89C8B, 0xD2CABD, 0x8F8578, 0xC4AE8E, 0x9A9690]
    for _ in range(9000):
        cx, cy = rng.uniform(0, size), rng.uniform(0, size)
        r = rng.uniform(0.004, 0.009) * px
        sx, sy = rng.uniform(0.75, 1.25), rng.uniform(0.75, 1.25)
        x0, x1 = int(cx - r * 1.4), int(cx + r * 1.4) + 1
        y0, y1 = int(cy - r * 1.4), int(cy + r * 1.4) + 1
        ys = np.arange(y0, y1) % size
        xs = np.arange(x0, x1) % size
        dy = (np.arange(y0, y1)[:, None] - cy) / (r * sy)
        dx = (np.arange(x0, x1)[None, :] - cx) / (r * sx)
        dome = np.clip(1 - dx * dx - dy * dy, 0, 1)
        h = np.sqrt(dome) * r / px * 60
        block = height[np.ix_(ys, xs)]
        top = h > block
        block[top] = h[top]
        height[np.ix_(ys, xs)] = block
        color = hex_rgb(palette[rng.integers(len(palette))]) * rng.uniform(0.88, 1.08)
        a = albedo[np.ix_(ys, xs)]
        lit = (0.75 + 0.25 * np.sqrt(dome))[..., None]
        a[top] = (color[None, :] * lit)[top]
        albedo[np.ix_(ys, xs)] = a
    save("Gravel_Albedo", albedo)
    save("Gravel_Normal", normal_from_height(height, 4.0))


# -------------------------------------------- furniture detail (tinted in Unity)

def wood_grain():
    """Furniture wood: long flowing grain along v, light enough to take the material color as a tint; 1 m square."""
    size = 1024
    rng = np.random.default_rng(61)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    warp = fractal(size, size, 3, 24, 4, rng)
    rings = np.sin((xx * 38.0 + warp * 4.0) * 2 * math.pi)
    fine = fractal(size, size, 2, 300, 2, rng)
    boards = (np.sin(np.floor(xx * 7.0) * 12.9898) * 43758.5453) % 1.0
    tone = 0.84 + 0.07 * rings + 0.07 * (fine - 0.5) + 0.06 * (boards - 0.5)
    albedo = np.stack([tone, tone * 0.97, tone * 0.93], axis=-1)
    save("WoodGrain_Albedo", albedo)
    save("WoodGrain_Normal", normal_from_height(0.5 * fine + 0.2 * rings, 1.5))


def fabric_weave():
    """Upholstery: a soft basket weave with slub threads, near white for tinting; 0.25 m square."""
    size = 512
    rng = np.random.default_rng(67)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    period = size / 64.0
    wu = 0.5 + 0.5 * np.sin(xx / period * 2 * math.pi)
    wv = 0.5 + 0.5 * np.sin(yy / period * 2 * math.pi)
    over = ((np.floor(xx / period) + np.floor(yy / period)) % 2).astype(np.float32)
    weave = over * wu + (1 - over) * wv
    slub = fractal(size, size, 4, 64, 2, rng)
    tone = 0.86 + 0.1 * weave + 0.06 * (slub - 0.5)
    save("FabricWeave_Albedo", np.stack([tone] * 3, axis=-1))
    save("FabricWeave_Normal", normal_from_height(weave, 1.8))


def leather():
    """Leather: fine pebbled grain with soft creases; 0.5 m square."""
    size = 512
    rng = np.random.default_rng(71)
    pebble = fractal(size, size, 96, 96, 2, rng)
    crease = fractal(size, size, 6, 6, 3, rng)
    height = 0.7 * pebble + 0.3 * crease
    tone = 0.88 + 0.12 * (height - 0.5) + 0.06 * (crease - 0.5)
    save("Leather_Albedo", np.stack([tone] * 3, axis=-1))
    save("Leather_Normal", normal_from_height(height, 2.0))


def marble():
    """Counters and vanity tops: white quartz-marble with soft grey veining; 1.5 m square."""
    size = 1024
    rng = np.random.default_rng(73)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    warp = fractal(size, size, 3, 3, 5, rng)
    speck = fractal(size, size, 200, 200, 1, rng)
    vein = np.abs(np.sin((xx * 1.0 + yy * 0.7) * 2 * math.pi * 2 + warp * 10.0))
    vein = np.clip(1 - vein / 0.06, 0, 1) * 0.6 + np.clip(1 - vein / 0.012, 0, 1) * 0.4
    tone = (0.95 + 0.03 * (speck - 0.5)) * (1 - 0.25 * vein)
    albedo = np.stack([tone, tone * 0.995, tone * 0.985], axis=-1)
    save("Marble_Albedo", albedo)
    save("Marble_Normal", normal_from_height(0.1 * speck, 1.0))


def brushed_metal():
    """Steel and appliances: fine brushing along u, almost no color change; 0.5 m square."""
    size = 512
    rng = np.random.default_rng(79)
    brush = fractal(size, size, 256, 2, 2, rng)
    tone = 0.92 + 0.08 * (brush - 0.5)
    save("BrushedMetal_Albedo", np.stack([tone] * 3, axis=-1))
    save("BrushedMetal_Normal", normal_from_height(brush, 0.8))


TEXTURES = {
    "Concrete": concrete,
    "OakFloor": oak_floor,
    "Plaster": plaster,
    "Ceiling": ceiling,
    "WhiteBrick": white_brick,
    "WhiteTile": white_tile,
    "CarpetLiving": carpet_living,
    "CarpetDining": carpet_dining,
    "Lawn": lawn,
    "GrassCard": grass_card,
    "LeafCard": leaf_card,
    "FloorTile": floor_tile,
    "BathTile": bath_tile,
    "BedroomCarpet": bedroom_carpet,
    "PoolDeck": pool_deck,
    "Gravel": gravel,
    "WoodGrain": wood_grain,
    "FabricWeave": fabric_weave,
    "Leather": leather,
    "Marble": marble,
    "BrushedMetal": brushed_metal,
}


def build():
    only = g.argument("only")
    for name, fn in TEXTURES.items():
        if only and name != only:
            continue
        fn()


build()
