"""Builds Goldie's barn (docs/specs/29-goldie-art.md section 3.1): the modular pieces that skin the arena of
docs/specs/27-final-boss.md rule 3.2, its props and its textures.

Run: blender -b --factory-startup --python art-source/barn/build.py [-- --preview <folder>]
Writes art-source/barn/<Model>.blend, game/Assets/Art/Models/<Model>/<Model>.fbx for each model below, and
game/Assets/Art/Textures/Barn/<Name>_Albedo.png and _Normal.png.

Frames. A wall piece stands on the floor with its inner face on z = 0, facing +z into the barn, its back to
-z, centered on x: BossArenaSkins turns it to face inward from each wall. The gable and the truss span the barn
across x at z = 0; the roof spans the whole barn in arena coordinates. Props stand on the floor at the origin.

Models:
  BarnWall, BarnWallDoorway, BarnWallFlap   one 5.556 m wall bay (50 m / 9): board and batten, girts, a post,
                                            a knee brace; the doorway bay has the 3 by 4 m opening with a header
                                            and a sliding barn door parked beside it; the flap bay has the 2 by
                                            1.5 m dog flap (part Flap, its origin on the hinge) and Goldie's name
  BarnGable                                 the board triangle from 8 m to the 20 m ridge with the window
  BarnRoof                                  the roof's underside boards and purlins, both slopes
  BarnTruss                                 a king post truss with its tie beam at 8 m
  BarnPost                                  a corner post
  HayBale, HayStack, RoundBale              square bales, a stack of six, a round bale
  BarnLantern                               a hurricane lantern on its wall bracket (glass LanternGlow)
  FeedBowl, WaterBowl                       Goldie's steel bowls, her name on the food bowl
  GiantTennisBall, RopeToy, ChewBone        her toys, at her scale
  StrawTufts                                a 4 by 4 m patch of loose straw blades for the floor
"""

import math
import os
import random
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
TEXTURES = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "Barn")

BAY = 50.0 / 9.0
WALL_HEIGHT = 8.0
RIDGE = 20.0
HALF = 25.0
WALL_THICK = 0.5
SEED = 29

# The shape helpers' roll turns about Unity -z and pitch about Unity -x; these make a positive angle lift a part's +x end and tip its top toward +z.
ROLL = -1.0
PITCH = -1.0

# Real size in meters of one texture repeat; BossArenaSkins tiles the floor with the same sizes.
WOOD_METERS = 2.0
HAY_METERS = 1.0


# ------------------------------------------------------------------- textures

def value_noise(h, w, cells_y, cells_x, rng):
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
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5 * strength
    n = np.stack([-dx, -dy, np.ones_like(height)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


def save(name, rgb):
    os.makedirs(TEXTURES, exist_ok=True)
    h, w = rgb.shape[:2]
    rgba = np.concatenate([np.clip(rgb, 0, 1).astype(np.float32), np.ones((h, w, 1), dtype=np.float32)], axis=-1)
    image = bpy.data.images.new(name, w, h, alpha=True)
    image.pixels = rgba.ravel()
    path = os.path.join(TEXTURES, name + ".png")
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    print("PNG", path)


def strokes(size, count, rng, angle_spread, length_range, width, base_angle=0.0):
    """Tileable straw: `count` thin bright strokes over dark gaps, each a shade of gold; returns tone and height."""
    tone = np.zeros((size, size), dtype=np.float32)
    height = np.zeros((size, size), dtype=np.float32)
    for _ in range(count):
        x0, y0 = rng.random() * size, rng.random() * size
        angle = base_angle + (rng.random() - 0.5) * angle_spread
        length = rng.uniform(*length_range)
        shade = rng.uniform(0.55, 1.0)
        steps = int(length)
        ts = np.arange(steps, dtype=np.float32)
        xs = (x0 + np.cos(angle) * ts).astype(int) % size
        ys = (y0 + np.sin(angle) * ts).astype(int) % size
        for d in range(-(width // 2), width // 2 + 1):
            xx = (xs + (d if abs(math.sin(angle)) > 0.7 else 0)) % size
            yy = (ys + (0 if abs(math.sin(angle)) > 0.7 else d)) % size
            tone[yy, xx] = np.maximum(tone[yy, xx], shade * (1.0 - abs(d) * 0.3))
            height[yy, xx] += 0.35
    return tone, np.clip(height, 0, 1)


def barn_wood():
    """Weathered barn boards: grain along v, knots, nail holes and gray sun-bleached streaks; 2 m square."""
    size = 1024
    rng = np.random.default_rng(SEED)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    warp = fractal(size, size, 4, 16, 4, rng)
    rings = np.sin((xx * 30.0 + warp * 5.0) * 2 * math.pi)
    fine = fractal(size, size, 180, 6, 2, rng)
    streak = fractal(size, size, 2, 40, 3, rng)
    knots = np.zeros((size, size), dtype=np.float32)
    for _ in range(14):
        cx, cy, r = rng.random(), rng.random(), rng.uniform(0.008, 0.02)
        d = np.sqrt(((xx - cx + 0.5) % 1 - 0.5) ** 2 + (((yy - cy + 0.5) % 1 - 0.5) * 0.35) ** 2)
        knots += np.clip(1.0 - d / r, 0, 1) ** 1.5
    tone = 0.78 + 0.08 * rings + 0.12 * (fine - 0.5) - 0.35 * np.clip(knots, 0, 1)
    gray = np.clip((streak - 0.45) * 2.2, 0, 1)
    wood = np.stack([tone, tone * 0.93, tone * 0.86], axis=-1)
    weathered = np.stack([tone * 0.92, tone * 0.9, tone * 0.88], axis=-1)
    albedo = wood * (1 - gray[..., None] * 0.6) + weathered * (gray[..., None] * 0.6)
    save("BarnWood_Albedo", albedo)
    save("BarnWood_Normal", normal_from_height(0.6 * fine + 0.25 * rings - 0.5 * np.clip(knots, 0, 1), 3.0))


def straw_floor():
    """Loose straw over packed dirt: thousands of crossing blades; 2 m square."""
    size = 1024
    rng = np.random.default_rng(SEED + 1)
    dirt = fractal(size, size, 6, 6, 4, rng)
    tone, height = strokes(size, 5200, rng, math.pi * 2, (30, 110), 3)
    gold = np.array([0.93, 0.76, 0.40], dtype=np.float32)
    brown = np.array([0.36, 0.26, 0.15], dtype=np.float32) * (0.8 + 0.4 * dirt[..., None])
    mix = np.clip(tone * 1.2, 0, 1)[..., None]
    albedo = brown * (1 - mix) + gold * (0.6 + 0.4 * tone[..., None]) * mix
    save("Straw_Albedo", albedo)
    save("Straw_Normal", normal_from_height(height * 0.8 + dirt * 0.2, 4.0))


def hay_texture():
    """Pressed hay: dense strokes mostly along u, greener and paler than the floor; 1 m square."""
    size = 1024
    rng = np.random.default_rng(SEED + 2)
    tone, height = strokes(size, 9000, rng, 0.9, (40, 140), 3)
    base = np.array([0.55, 0.45, 0.22], dtype=np.float32)
    top = np.array([0.92, 0.82, 0.50], dtype=np.float32)
    albedo = base + (top - base) * tone[..., None]
    save("Hay_Albedo", albedo)
    save("Hay_Normal", normal_from_height(height, 4.0))


# ------------------------------------------------------------------- geometry helpers

def to_unity(v):
    return Vector((-v.x, v.z, -v.y))


def box_uv(obj, meters):
    """Box-projected UVs at `meters` per repeat, in Unity axes: walls run u along their length and v up."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv = mesh.uv_layers.active.data
    world = obj.matrix_world
    for poly in mesh.polygons:
        n = to_unity(world.to_3x3() @ poly.normal)
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            p = to_unity(world @ mesh.vertices[mesh.loops[li].vertex_index].co)
            if ax == 0:
                u, v = p.z, p.y
            elif ax == 1:
                u, v = p.x, p.z
            else:
                u, v = p.x, p.y
            uv[li].uv = (u / meters, v / meters)


def text(body, size, depth, mat, center, yaw=0.0, name="Text"):
    """Flat raised lettering centered at `center`, facing Unity +z turned by `yaw`."""
    curve = bpy.data.curves.new(name, "FONT")
    curve.body = body
    curve.size = size
    curve.extrude = depth / 2.0
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    obj = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(obj)
    g.activate(obj)
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.object
    # Blender text lies in its XY plane facing +Z; Unity +z faces Blender -Y.
    obj.matrix_world = Matrix.Translation(g.to_blender(center)) @ Matrix.Rotation(math.radians(-yaw), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "X")
    g.activate(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    return obj


def finish_part(name, objects, meters=WOOD_METERS, smooth=30.0):
    obj = s.part(name, objects, smooth)
    box_uv(obj, meters)
    return obj


def build(name, parts, preview_eye=None, preview_target=None):
    root = s.model(name, parts, folder=HERE)
    folder = g.argument("preview")
    if folder and preview_eye is not None:
        g.preview(os.path.join(folder, name + ".png"), preview_eye, preview_target)
    return root


# ------------------------------------------------------------------- materials

def mats():
    return {
        "boards": [g.material(f"BarnBoard{i}", rgb, 0.85) for i, rgb in enumerate((0x8A5A33, 0x7A4E2C, 0x9A6B40, 0x6E4A2E))],
        "frame": g.material("BarnTimber", 0x5A3B22, 0.8),
        "gap": g.material("BarnGap", 0x1C140E, 1.0),
        "iron": g.material("BarnIron", 0x2B2B2E, 0.45, 0.8),
        "paint": g.material("BarnPaintRed", 0xA8322D, 0.7),
        "cream": g.material("BarnPaintCream", 0xF1E4C6, 0.7),
        "glass": g.material("BarnWindowGlass", 0xFFF1C9, 0.1),
    }


# ------------------------------------------------------------------- walls

def boards(m, rng, x0, x1, y0, y1, clip=None, width=0.28, z=0.0):
    """Vertical boards from x0 to x1 between y0 and y1, with battens on the seams; `clip(x)` caps a board's top."""
    out, battens = [], []
    x = x0
    while x < x1 - 1e-3:
        w = min(width * rng.uniform(0.85, 1.15), x1 - x)
        top = y1 if clip is None else min(y1, clip(x + w / 2))
        if top - y0 > 0.02:
            out.append(s.box((x + w / 2, (y0 + top) / 2, z - 0.015), (w - 0.006, top - y0, 0.03), rng.choice(m["boards"]), name="Board"))
            battens.append(s.box((x + w, (y0 + top) / 2, z + 0.012), (0.07, top - y0, 0.025), rng.choice(m["boards"]), bevel=0.006, name="Batten"))
        x += w
    return out, battens


def bay_frame(m, rng, width, opening=None):
    """A bay's post on its left edge, its girts, its kick board and a knee brace; girts stop at `opening` (x0, x1, top)."""
    f = m["frame"]
    parts = [s.box((-width / 2 + 0.15, WALL_HEIGHT / 2, 0.15), (0.3, WALL_HEIGHT, 0.3), f, bevel=0.02, name="Post")]
    for gy in (2.6, 5.4):
        if opening and gy < opening[2] + 0.3:
            left, right = -width / 2 + 0.3, opening[0]
            if right - left > 0.2:
                parts.append(s.box(((left + right) / 2, gy, 0.1), (right - left, 0.2, 0.2), f, bevel=0.01, name="Girt"))
            left, right = opening[1], width / 2
            if right - left > 0.2:
                parts.append(s.box(((left + right) / 2, gy, 0.1), (right - left, 0.2, 0.2), f, bevel=0.01, name="Girt"))
        else:
            parts.append(s.box((0.15, gy, 0.1), (width - 0.3, 0.2, 0.2), f, bevel=0.01, name="Girt"))
    parts.append(s.box((0.0, 7.85, 0.12), (width, 0.3, 0.24), f, bevel=0.01, name="Plate"))
    parts.append(s.box((-width / 2 + 0.75, 7.15, 0.12), (0.12, 1.4, 0.12), f, roll=ROLL * 40, name="Brace"))
    if not opening or opening[0] > -width / 2 + 0.6:
        parts.append(s.box((0.0, 0.15, 0.03), (width, 0.3, 0.06), f, name="Kick"))
    # Nail heads along the girts.
    for gy in (2.6, 5.4):
        for k in range(8):
            nx = -width / 2 + 0.5 + k * (width - 1.0) / 7
            if opening and opening[0] - 0.1 < nx < opening[1] + 0.1 and gy < opening[2] + 0.3:
                continue
            parts.append(s.cylinder((nx, gy + 0.05, 0.205), 0.018, 0.012, m["iron"], axis="z", segments=8, name="Nail"))
    return parts


def wall(kind):
    g.reset_scene()
    m = mats()
    rng = random.Random(SEED + {"BarnWall": 0, "BarnWallDoorway": 1, "BarnWallFlap": 2}[kind])
    w = BAY
    opening = None
    if kind == "BarnWallDoorway":
        opening = (-1.5, 1.5, 4.0)
    elif kind == "BarnWallFlap":
        opening = (-1.0, 1.0, 1.5)
    board_parts, batten_parts = [], []
    if opening is None:
        b, t = boards(m, rng, -w / 2, w / 2, 0.0, WALL_HEIGHT)
        board_parts += b
        batten_parts += t
    else:
        for x0, x1 in ((-w / 2, opening[0]), (opening[1], w / 2)):
            b, t = boards(m, rng, x0, x1, 0.0, WALL_HEIGHT)
            board_parts += b
            batten_parts += t
        b, t = boards(m, rng, opening[0], opening[1], opening[2], WALL_HEIGHT)
        board_parts += b
        batten_parts += t
    back = s.box((0.0, WALL_HEIGHT / 2, -0.06), (w, WALL_HEIGHT, 0.02), m["gap"], name="Back")
    parts = [finish_part("Boards", board_parts + batten_parts), s.part("Back", [back])]
    frame = bay_frame(m, rng, w, opening)
    extras = []
    if kind == "BarnWallDoorway":
        x0, x1, top = opening
        frame += [s.box((0.0, top + 0.18, 0.12), (x1 - x0 + 0.6, 0.36, 0.26), m["frame"], bevel=0.02, name="Header"),
                  s.box((x0 - 0.1, top / 2, 0.1), (0.2, top, 0.22), m["frame"], bevel=0.02, name="Jamb"),
                  s.box((x1 + 0.1, top / 2, 0.1), (0.2, top, 0.22), m["frame"], bevel=0.02, name="Jamb")]
        # The sliding door parked on its track beside the opening: red boards, a white Z brace, an iron rail.
        door_x = x1 + 0.25 + 0.6
        leaf = [s.box((door_x, 2.05, 0.3), (1.2, 4.0, 0.06), m["paint"], bevel=0.01, name="Leaf")]
        for dy in (0.25, 2.05, 3.85):
            leaf.append(s.box((door_x, dy, 0.345), (1.2, 0.16, 0.03), m["cream"], name="Rail"))
        diag = s.box((door_x, 1.15, 0.345), (0.12, 1.95, 0.03), m["cream"], roll=ROLL * -33, name="Diag")
        diag2 = s.box((door_x, 2.95, 0.345), (0.12, 1.95, 0.03), m["cream"], roll=ROLL * 33, name="Diag")
        leaf += [diag, diag2]
        extras.append(finish_part("Door", leaf, 1.0))
        rail = [s.box((0.9, 4.3, 0.36), (4.8, 0.08, 0.05), m["iron"], bevel=0.01, name="Track")]
        for rx in (door_x - 0.45, door_x + 0.45):
            rail.append(s.cylinder((rx, 4.2, 0.37), 0.08, 0.05, m["iron"], axis="z", segments=16, name="Roller"))
            rail.append(s.box((rx, 4.12, 0.36), (0.05, 0.2, 0.02), m["iron"], name="Hanger"))
        extras.append(s.part("Hardware", rail))
    if kind == "BarnWallFlap":
        x0, x1, top = opening
        trim = [s.box((0.0, top + 0.08, 0.06), (x1 - x0 + 0.3, 0.16, 0.12), m["cream"], bevel=0.01, name="Trim"),
                s.box((x0 - 0.08, top / 2, 0.06), (0.16, top, 0.12), m["cream"], bevel=0.01, name="Trim"),
                s.box((x1 + 0.08, top / 2, 0.06), (0.16, top, 0.12), m["cream"], bevel=0.01, name="Trim")]
        frame += trim
        # The flap: a red board door hinged at its top, its origin on the hinge line so it swings up inward.
        flap_boards = []
        for k in range(6):
            fx = x0 + (k + 0.5) * (x1 - x0) / 6
            flap_boards.append(s.box((fx, top / 2, 0.0), ((x1 - x0) / 6 - 0.01, top - 0.04, 0.05), m["paint"], name="FlapBoard"))
        flap_boards.append(s.box((0.0, top * 0.75, 0.035), (x1 - x0 - 0.1, 0.1, 0.02), m["cream"], name="FlapRail"))
        flap_boards.append(s.box((0.0, top * 0.25, 0.035), (x1 - x0 - 0.1, 0.1, 0.02), m["cream"], name="FlapRail"))
        flap_boards.append(s.cylinder((0.0, top - 0.02, 0.0), 0.04, x1 - x0, m["iron"], axis="x", segments=12, name="Hinge"))
        flap = finish_part("Flap", flap_boards, 1.0)
        # Its origin moves to the hinge, at the opening's top.
        hinge = g.to_blender((0.0, top, 0.0))
        flap.data.transform(Matrix.Translation(-hinge))
        flap.location = hinge
        extras.append(flap)
        # Goldie's name on a cream plank over the flap, with a paw print either side.
        sign = [s.box((0.0, 2.35, 0.08), (2.4, 0.6, 0.06), m["cream"], bevel=0.02, name="Plank")]
        extras.append(finish_part("NamePlank", sign, 1.0))
        extras.append(s.part("Name", [text("GOLDIE", 0.42, 0.03, m["paint"], (0.0, 2.35, 0.125))]))
        paws = []
        for px in (-1.55, 1.55):
            paws.append(s.cylinder((px, 2.35, 0.115), 0.11, 0.01, m["paint"], axis="z", segments=20, name="Pad"))
            for k, (dx, dy) in enumerate(((-0.11, 0.13), (-0.04, 0.18), (0.04, 0.18), (0.11, 0.13))):
                paws.append(s.cylinder((px + dx, 2.35 + dy, 0.115), 0.04, 0.01, m["paint"], axis="z", segments=12, name="Toe"))
        extras.append(s.part("Paws", paws))
    parts.append(finish_part("Frame", frame, WOOD_METERS, 20.0))
    build(kind, parts + extras, (0.0, 3.0, 7.0), (0.0, 3.0, 0.0))


def gable():
    g.reset_scene()
    m = mats()
    rng = random.Random(SEED + 3)
    half = HALF + WALL_THICK
    rise = RIDGE - WALL_HEIGHT
    win = (-1.5, 1.5, 14.0, 16.0)

    def top(x):
        return WALL_HEIGHT + rise * (1.0 - abs(x) / half)

    parts = []
    b_all, t_all = [], []
    for x0, x1 in ((-half, win[0]), (win[1], half)):
        b, t = boards(m, rng, x0, x1, WALL_HEIGHT, RIDGE, clip=top)
        b_all += b
        t_all += t
    for y0, y1 in ((WALL_HEIGHT, win[2]), (win[3], RIDGE)):
        b, t = boards(m, rng, win[0], win[1], y0, y1, clip=top)
        b_all += b
        t_all += t
    parts.append(finish_part("Boards", b_all + t_all))
    f = m["frame"]
    frame = [s.box((0.0, win[2] - 0.1, 0.08), (3.6, 0.2, 0.2), f, bevel=0.02, name="Sill"),
             s.box((0.0, win[3] + 0.1, 0.08), (3.6, 0.2, 0.2), f, bevel=0.02, name="Head"),
             s.box((win[0] - 0.1, 15.0, 0.08), (0.2, 2.4, 0.2), f, bevel=0.02, name="Jamb"),
             s.box((win[1] + 0.1, 15.0, 0.08), (0.2, 2.4, 0.2), f, bevel=0.02, name="Jamb"),
             s.box((0.0, 15.0, 0.02), (0.08, 2.0, 0.08), f, name="Mullion"),
             s.box((-0.75, 15.0, 0.02), (0.05, 2.0, 0.06), f, name="Muntin"),
             s.box((0.75, 15.0, 0.02), (0.05, 2.0, 0.06), f, name="Muntin"),
             s.box((0.0, 15.0, 0.02), (3.0, 0.06, 0.06), f, name="Muntin")]
    # Girts across the gable, stopping at the window.
    for gy in (10.5, 13.0, 17.5):
        span = half * (1.0 - (gy - WALL_HEIGHT) / rise) - 0.3
        if gy < win[3] and gy > win[2] - 0.5:
            continue
        frame.append(s.box((0.0, gy, 0.1), (2 * span, 0.2, 0.2), f, bevel=0.01, name="Girt"))
    parts.append(finish_part("Frame", frame))
    parts.append(s.part("Glass", [s.box((0.0, 15.0, -0.03), (3.0, 2.0, 0.02), m["glass"], name="Pane")]))
    back = g.mesh_object("Back", [(-half, WALL_HEIGHT, -0.06), (half, WALL_HEIGHT, -0.06), (0.0, RIDGE, -0.06)], [(0, 1, 2), (0, 2, 1)], [m["gap"]])
    parts.append(s.part("Back", [back]))
    build("BarnGable", parts, (0.0, 12.0, 20.0), (0.0, 14.0, 0.0))


def roof():
    g.reset_scene()
    m = mats()
    rng = random.Random(SEED + 4)
    run = HALF + WALL_THICK
    rise = RIDGE - WALL_HEIGHT
    slope = math.hypot(run, rise)
    angle = math.degrees(math.atan2(rise, run))
    length = 2 * HALF + 2 * WALL_THICK
    parts = []
    for side in (-1.0, 1.0):
        planks = []
        d = 0.0
        while d < slope - 0.01:
            w = rng.uniform(0.22, 0.3)
            t = (d + w / 2) / slope
            x = side * run * (1.0 - t)
            y = WALL_HEIGHT + rise * t
            # Boards run along the ridge on the roof's underside, just inside the roof slab.
            planks.append(s.box((x, y - 0.05, 0.0), (w - 0.008, 0.03, length), rng.choice(m["boards"]), roll=ROLL * side * angle, name="Plank"))
            d += w
        parts.append(finish_part("Boards" + ("West" if side < 0 else "East"), planks))
        purlins = []
        for t in (0.2, 0.42, 0.64, 0.86):
            x = side * run * (1.0 - t)
            y = WALL_HEIGHT + rise * t - 0.28
            purlins.append(s.box((x, y, 0.0), (0.2, 0.28, length), m["frame"], bevel=0.02, roll=ROLL * side * angle, name="Purlin"))
        parts.append(finish_part("Purlins" + ("West" if side < 0 else "East"), purlins))
    parts.append(finish_part("Ridge", [s.box((0.0, RIDGE - 0.35, 0.0), (0.3, 0.4, length), m["frame"], bevel=0.02, name="RidgeBeam")]))
    build("BarnRoof", parts, (0.0, 4.0, -20.0), (0.0, 14.0, 0.0))


def truss():
    g.reset_scene()
    m = mats()
    f = m["frame"]
    run = HALF
    rise = RIDGE - WALL_HEIGHT - 0.6
    y0 = WALL_HEIGHT - 0.2
    pieces = [s.box((0.0, y0, 0.0), (2 * run, 0.45, 0.3), f, bevel=0.03, name="Tie")]
    length = math.hypot(run, rise)
    angle = math.degrees(math.atan2(rise, run))
    for side in (-1.0, 1.0):
        pieces.append(s.box((side * run / 2, y0 + rise / 2 + 0.2, 0.0), (length, 0.45, 0.3), f, bevel=0.03, roll=ROLL * side * angle, name="Rafter"))
        # Queen post and strut.
        qx = side * run * 0.5
        qh = rise * 0.5
        pieces.append(s.box((qx, y0 + qh / 2, 0.0), (0.25, qh, 0.25), f, bevel=0.02, name="Queen"))
        strut_len = math.hypot(run * 0.5, rise * 0.75)
        pieces.append(s.box((side * run * 0.25, y0 + rise * 0.375, 0.0), (strut_len, 0.22, 0.22), f, bevel=0.02, roll=ROLL * -side * math.degrees(math.atan2(rise * 0.75, run * 0.5)), name="Strut"))
        for px in (side * run * 0.98, qx):
            pieces.append(s.box((px, y0, 0.16), (0.5, 0.5, 0.02), m["iron"], name="Plate"))
            for bx, by in ((-0.15, -0.15), (0.15, -0.15), (-0.15, 0.15), (0.15, 0.15)):
                pieces.append(s.cylinder((px + bx, y0 + by, 0.18), 0.03, 0.03, m["iron"], axis="z", segments=8, name="Bolt"))
    pieces.append(s.box((0.0, y0 + rise / 2, 0.0), (0.3, rise, 0.3), f, bevel=0.02, name="King"))
    pieces.append(s.box((0.0, y0 + rise * 0.62, 0.0), (run * 0.72, 0.3, 0.25), f, bevel=0.02, name="Collar"))
    pieces.append(s.box((0.0, y0 + rise - 0.2, 0.16), (0.6, 0.6, 0.02), m["iron"], name="Plate"))
    build("BarnTruss", [finish_part("Truss", pieces)], (0.0, 10.0, 18.0), (0.0, 12.0, 0.0))


def post():
    g.reset_scene()
    m = mats()
    build("BarnPost", [finish_part("Post", [s.box((0.0, WALL_HEIGHT / 2, 0.0), (0.45, WALL_HEIGHT, 0.45), m["frame"], bevel=0.03, name="Post")])])


# ------------------------------------------------------------------- hay

def hay_mats():
    return g.material("Hay", 0xE3C77A, 0.95), g.material("Twine", 0x8B5E34, 0.9), g.material("StrawBlade", 0xE8C978, 0.9)


def blades(rng, count, center, spread, length, lift, mat, name="Blades", ground=0.0):
    """Loose straw blades: thin two-sided ribbons lying about `center` with a little lift."""
    bm = bmesh.new()
    for _ in range(count):
        cx = center[0] + rng.uniform(-spread[0], spread[0])
        cz = center[2] + rng.uniform(-spread[2], spread[2])
        cy = center[1] + rng.uniform(0, spread[1])
        a = rng.uniform(0, math.tau)
        ln = rng.uniform(*length)
        d = Vector((math.cos(a), rng.uniform(-0.1, lift), math.sin(a))).normalized()
        side = Vector((-d.z, 0, d.x)).normalized() * rng.uniform(0.003, 0.006)
        p0 = Vector((cx, max(cy, ground + 0.004), cz))
        mid = p0 + d * (ln * 0.5) + Vector((0, rng.uniform(0, 0.03), 0))
        p1 = p0 + d * ln
        p1.y = max(p1.y, ground + 0.002)
        verts = [bm.verts.new(g.to_blender(tuple(v))) for v in (p0 - side, p0 + side, mid + side * 0.8, mid - side * 0.8, p1)]
        bm.faces.new((verts[0], verts[1], verts[2], verts[3]))
        bm.faces.new((verts[3], verts[2], verts[4]))
    obj = s._object(name, bm, mat)
    return obj


def hay_bale_parts(rng, center, yaw, hay, twine, blade):
    cx, cy, cz = center
    size = (1.0, 0.42, 0.5)
    body = s.box(center, size, hay, bevel=0.06, segments=3, yaw=yaw, name="Bale")
    bands = []
    for off in (-0.25, 0.25):
        # Twine wraps the bale as four thin strips around its short section.
        r = Matrix.Rotation(math.radians(yaw), 3, "Y")
        for dy, dz, sy, sz in ((0.215, 0, 0.006, 0.51), (-0.215, 0, 0.006, 0.51), (0, 0.255, 0.43, 0.006), (0, -0.255, 0.43, 0.006)):
            local = r @ Vector((off, dy, dz))
            bands.append(s.box((cx + local.x, cy + local.y, cz + local.z), (0.012, sy, sz), twine, yaw=yaw, name="Twine"))
    wisps = blades(rng, 70, (cx, cy + 0.1, cz), (0.55, 0.15, 0.3), (0.06, 0.18), 0.6, blade, name="Wisps")
    return body, bands, wisps


def hay_bale_model():
    g.reset_scene()
    hay, twine, blade = hay_mats()
    rng = random.Random(SEED + 5)
    body, bands, wisps = hay_bale_parts(rng, (0.0, 0.21, 0.0), 0.0, hay, twine, blade)
    parts = [finish_part("Bale", [body], HAY_METERS), s.part("Twine", bands), s.part("Wisps", [wisps])]
    build("HayBale", parts, (1.4, 1.0, 1.8), (0.0, 0.2, 0.0))


def hay_stack():
    g.reset_scene()
    hay, twine, blade = hay_mats()
    rng = random.Random(SEED + 6)
    bodies, all_bands, all_wisps = [], [], []
    layout = [(-0.52, 0.21, 0.0, 2), (0.52, 0.21, 0.0, -3), (-0.5, 0.21, 0.55, 4), (0.55, 0.21, 0.55, -2),
              (0.0, 0.63, 0.1, 5), (0.05, 1.05, 0.2, -8), (1.2, 0.21, 1.2, 70)]
    for x, y, z, yaw in layout:
        b, bands, w = hay_bale_parts(rng, (x, y, z), yaw, hay, twine, blade)
        bodies.append(b)
        all_bands += bands
        all_wisps.append(w)
    all_wisps.append(blades(rng, 500, (0.2, 0.0, 0.4), (1.8, 0.03, 1.4), (0.08, 0.25), 0.2, blade, name="Floor"))
    parts = [finish_part("Bales", bodies, HAY_METERS), s.part("Twine", all_bands), s.part("Wisps", all_wisps)]
    build("HayStack", parts, (3.0, 2.0, 3.5), (0.3, 0.6, 0.4))


def round_bale():
    g.reset_scene()
    hay, twine, blade = hay_mats()
    rng = random.Random(SEED + 7)
    body = s.cylinder((0.0, 0.8, 0.0), 0.8, 1.3, hay, axis="x", segments=40, bevel=0.08, name="Round")
    rings = []
    for k in range(1, 7):
        rings.append(s.torus((0.66, 0.8, 0.0), 0.8 * k / 7, 0.012, hay, axis="x", major_segments=40, minor_segments=4, name="Ring"))
        rings.append(s.torus((-0.66, 0.8, 0.0), 0.8 * k / 7, 0.012, hay, axis="x", major_segments=40, minor_segments=4, name="Ring"))
    wraps = []
    for x in (-0.35, 0.0, 0.35):
        wraps.append(s.torus((x, 0.8, 0.0), 0.805, 0.006, twine, axis="x", major_segments=48, minor_segments=4, name="Net"))
    wisps = blades(rng, 160, (0.0, 0.0, 0.0), (0.7, 0.05, 0.9), (0.1, 0.3), 0.2, blade, name="Wisps")
    parts = [finish_part("Round", [body] + rings, HAY_METERS), s.part("Twine", wraps), s.part("Wisps", [wisps])]
    build("RoundBale", parts, (2.5, 1.6, 2.5), (0.0, 0.8, 0.0))


def straw_tufts():
    g.reset_scene()
    _, _, blade = hay_mats()
    rng = random.Random(SEED + 8)
    clumps = []
    for _ in range(26):
        c = (rng.uniform(-1.8, 1.8), 0.0, rng.uniform(-1.8, 1.8))
        clumps.append(blades(rng, rng.randint(60, 140), c, (rng.uniform(0.15, 0.45), 0.04, rng.uniform(0.15, 0.45)), (0.08, 0.3), 0.25, blade, name="Clump"))
    clumps.append(blades(rng, 900, (0.0, 0.0, 0.0), (2.0, 0.01, 2.0), (0.06, 0.22), 0.05, blade, name="Scatter"))
    build("StrawTufts", [s.part("Blades", clumps)], (2.5, 1.5, 3.5), (0.0, 0.0, 0.0))


# ------------------------------------------------------------------- props

def lantern():
    g.reset_scene()
    iron = g.material("BarnIron", 0x2B2B2E, 0.45, 0.8)
    glow = g.material("LanternGlow", 0xFFC46B, 0.2)
    brass = g.material("LanternBrass", 0xB8863B, 0.35, 0.9)
    frame = [s.box((0.0, 0.0, 0.2), (0.06, 0.06, 0.4), iron, name="Arm"),
             s.box((0.0, -0.1, 0.02), (0.08, 0.3, 0.04), iron, name="Plate"),
             s.cylinder((0.0, -0.08, 0.4), 0.015, 0.16, iron, segments=8, name="Hook")]
    frame.append(s.torus((0.0, -0.22, 0.4), 0.06, 0.008, iron, axis="z", major_segments=16, minor_segments=4, name="Bail"))
    body = [s.cylinder((0.0, -0.62, 0.4), 0.11, 0.06, brass, segments=24, name="Base"),
            s.cylinder((0.0, -0.33, 0.4), 0.07, 0.05, brass, segments=24, radius_top=0.04, name="Cap"),
            s.cylinder((0.0, -0.3, 0.4), 0.03, 0.04, brass, segments=12, name="Vent")]
    cage = []
    for k in range(4):
        a = k * math.pi / 2
        cage.append(s.tube([(math.cos(a) * 0.1, -0.6, 0.4 + math.sin(a) * 0.1), (math.cos(a) * 0.115, -0.47, 0.4 + math.sin(a) * 0.115), (math.cos(a) * 0.08, -0.35, 0.4 + math.sin(a) * 0.08)], 0.006, iron, segments=6, name="Wire"))
    cage.append(s.torus((0.0, -0.47, 0.4), 0.115, 0.006, iron, major_segments=24, minor_segments=4, name="Ring"))
    globe = s.sphere((0.0, -0.47, 0.4), (0.095, 0.12, 0.095), glow, detail=3, name="Globe")
    parts = [s.part("Iron", frame + cage), s.part("Brass", body), s.part("Glow", [globe])]
    build("BarnLantern", parts, (0.8, -0.2, 1.2), (0.0, -0.4, 0.4))


def bowls():
    g.reset_scene()
    steel = g.material("BowlSteel", 0xC9CDD2, 0.25, 1.0)
    red = g.material("BarnPaintRed", 0xA8322D, 0.7)
    kibble = g.material("Kibble", 0x7A4A22, 0.7)
    rng = random.Random(SEED + 9)
    profile = [(0.0, 0.0), (0.62, 0.0), (0.66, 0.02), (0.8, 0.34), (0.86, 0.38), (0.84, 0.4), (0.76, 0.38), (0.62, 0.1), (0.0, 0.1)]
    bowl = s.lathe(profile, (0.0, 0.0, 0.0), steel, segments=64, name="Bowl")
    bits = []
    for _ in range(260):
        r = math.sqrt(rng.random()) * 0.62
        a = rng.uniform(0, math.tau)
        y = 0.12 + (0.62 - r) * 0.35 + rng.uniform(0, 0.08)
        bits.append(s.sphere((math.cos(a) * r, y, math.sin(a) * r), (0.045, 0.03, 0.04), kibble, detail=1, name="Kibble"))
    band = s.box((0.0, 0.2, 0.735), (0.9, 0.2, 0.03), red, bevel=0.01, pitch=PITCH * -24, name="Band")
    name = text("GOLDIE", 0.15, 0.02, steel, (0.0, 0.2, 0.76), name="Name")
    build("FeedBowl", [s.part("Bowl", [bowl]), s.part("Kibble", bits), s.part("Band", [band, name])], (1.5, 1.4, 2.0), (0.0, 0.2, 0.0))
    g.reset_scene()
    steel = g.material("BowlSteel", 0xC9CDD2, 0.25, 1.0)
    water = g.material("BowlWater", 0x7FB7D6, 0.05)
    bowl = s.lathe(profile, (0.0, 0.0, 0.0), steel, segments=64, name="Bowl")
    surface = s.cylinder((0.0, 0.3, 0.0), 0.74, 0.01, water, segments=48, name="Water")
    build("WaterBowl", [s.part("Bowl", [bowl]), s.part("Water", [surface])], (1.5, 1.4, 2.0), (0.0, 0.2, 0.0))


def toys():
    g.reset_scene()
    felt = g.material("TennisFelt", 0xD7E83B, 0.95)
    seam = g.material("TennisSeam", 0xF4F4EE, 0.6)
    ball = s.sphere((0.0, 0.6, 0.0), (0.6, 0.6, 0.6), felt, detail=4, name="Ball")
    pts = []
    for k in range(73):
        t = k / 72 * math.tau
        # The classic tennis ball seam: a curve winding between two poles.
        x = 0.606 * (math.cos(t) * 0.75 + math.cos(3 * t) * 0.25)
        z = 0.606 * (math.sin(t) * 0.75 - math.sin(3 * t) * 0.25)
        y = 0.606 * math.sin(2 * t) * 0.66
        v = Vector((x, y, z)).normalized() * 0.607
        pts.append((v.x, v.y + 0.6, v.z))
    seam_obj = s.tube(pts, 0.018, seam, segments=8, name="Seam")
    build("GiantTennisBall", [s.part("Ball", [ball]), s.part("Seam", [seam_obj])], (1.6, 1.2, 1.8), (0.0, 0.6, 0.0))

    g.reset_scene()
    colors = [g.material("RopeRed", 0xC0392B, 0.9), g.material("RopeCream", 0xF1E4C6, 0.9), g.material("RopeBlue", 0x2E6DA4, 0.9)]
    strands = []
    length = 2.2
    for k in range(3):
        pts = []
        for i in range(121):
            t = i / 120
            a = t * 18 * math.tau + k * math.tau / 3
            pts.append((-length / 2 + t * length, 0.12 + math.sin(a) * 0.05, math.cos(a) * 0.05))
        strands.append(s.tube(pts, 0.055, colors[k], segments=10, name="Strand"))
    knots = [s.sphere((x, 0.16, 0.0), (0.2, 0.17, 0.2), colors[0], detail=3, name="Knot") for x in (-length / 2, length / 2)]
    rng = random.Random(SEED + 10)
    fray = []
    for x in (-length / 2 - 0.2, length / 2 + 0.2):
        for k in range(40):
            a = rng.uniform(0, math.tau)
            d = Vector((math.copysign(1, x) * rng.uniform(0.5, 1.0), math.sin(a) * 0.5, math.cos(a) * 0.5)).normalized()
            p0 = Vector((x, 0.16, 0.0))
            fray.append(s.tube([tuple(p0), tuple(p0 + d * 0.15), tuple(p0 + d * rng.uniform(0.25, 0.4) + Vector((0, -0.05, 0)))], 0.01, colors[k % 3], segments=5, name="Fray"))
    build("RopeToy", [s.part("Rope", strands + knots), s.part("Fray", fray)], (1.8, 1.4, 2.2), (0.0, 0.2, 0.0))

    g.reset_scene()
    bone_mat = g.material("ChewBone", 0xEFE2C8, 0.6)
    shaft = s.cylinder((0.0, 0.2, 0.0), 0.16, 1.5, bone_mat, axis="x", segments=24, name="Shaft")
    ends = [s.sphere((x, 0.2, z), (0.24, 0.24, 0.24), bone_mat, detail=3, name="Knob") for x in (-0.78, 0.78) for z in (-0.16, 0.16)]
    build("ChewBone", [s.part("Bone", [shaft] + ends)], (1.4, 1.2, 1.8), (0.0, 0.2, 0.0))


def main():
    barn_wood()
    straw_floor()
    hay_texture()
    for kind in ("BarnWall", "BarnWallDoorway", "BarnWallFlap"):
        wall(kind)
    gable()
    roof()
    truss()
    post()
    hay_bale_model()
    hay_stack()
    round_bale()
    straw_tufts()
    lantern()
    bowls()
    toys()


main()
