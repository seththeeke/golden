"""Builds Goldie's dog bed (docs/specs/31-goldie-art.md section 3.2): the giant oval bolster bed at the arena's center,
8 by 6 m and 1.2 m high (docs/specs/27-final-boss.md rule 3.2.4), and its textures.

Run: blender -b --factory-startup --python art-source/dogbed/build.py [-- --preview <png>]
Writes art-source/dogbed/DogBed.blend, game/Assets/Art/Models/DogBed/DogBed.fbx and
game/Assets/Art/Textures/DogBed/<Name>_Albedo.png and _Normal.png.

A real bolster bed at Goldie's size: a brown suede bolster plumped into tufted puffs, its inside and top lined with
cream sherpa (material BedFleece, the last slot, which BossArenaSkins grows shell fur on), piped seams, a base, a
quilted cushion pressed down where she sleeps, a plaid blanket crumpled over one side, and her name embroidered on
the front. Frame: centered on the origin, standing on the floor, its long axis along x, its front toward -z.
"""

import math
import os
import random
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
TEXTURES = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "DogBed")
SEED = 31

HALF_X, HALF_Z, HEIGHT = 4.0, 3.0, 1.2
BASE = 0.22
TUBE_RADIAL, TUBE_UP = 0.62, 0.49
PUFFS = 22


# ------------------------------------------------------------------- textures

def value_noise(h, w, cy, cx, rng):
    grid = rng.random((cy, cx)).astype(np.float32)
    ys = np.arange(h, dtype=np.float32) * cy / h
    xs = np.arange(w, dtype=np.float32) * cx / w
    y0, x0 = np.floor(ys).astype(int), np.floor(xs).astype(int)
    fy, fx = ys - y0, xs - x0
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    y1, x1 = (y0 + 1) % cy, (x0 + 1) % cx
    y0 %= cy
    x0 %= cx
    a, b = grid[np.ix_(y0, x0)], grid[np.ix_(y0, x1)]
    c, d = grid[np.ix_(y1, x0)], grid[np.ix_(y1, x1)]
    top = a + (b - a) * fx[None, :]
    bottom = c + (d - c) * fx[None, :]
    return top + (bottom - top) * fy[:, None]


def fractal(h, w, by, bx, octaves, rng):
    total = np.zeros((h, w), dtype=np.float32)
    amp = norm = 1.0
    norm = 0.0
    for o in range(octaves):
        total += amp * value_noise(h, w, by * 2 ** o, bx * 2 ** o, rng)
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


def textures():
    size = 1024
    rng = np.random.default_rng(SEED)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Suede: a soft nap that darkens and lightens in brushed patches; 1 m.
    nap = fractal(size, size, 8, 8, 5, rng)
    brush = fractal(size, size, 3, 40, 3, rng)
    tone = 0.82 + 0.12 * (nap - 0.5) + 0.08 * (brush - 0.5)
    save("Suede_Albedo", np.stack([tone, tone, tone], axis=-1))
    save("Suede_Normal", normal_from_height(nap * 0.5 + brush * 0.5, 1.2))
    # Sherpa: tight curls of fleece; 0.5 m.
    curls = np.zeros((size, size), dtype=np.float32)
    for _ in range(9000):
        cx, cy, r = rng.random(), rng.random(), rng.uniform(0.004, 0.009)
        x0, y0 = int(cx * size), int(cy * size)
        rr = int(r * size) + 1
        ys, xs = np.mgrid[-rr:rr + 1, -rr:rr + 1]
        d = np.sqrt(xs ** 2 + ys ** 2) / rr
        bump = np.clip(1 - d, 0, 1) ** 0.7
        curls[(y0 + ys) % size, (x0 + xs) % size] = np.maximum(curls[(y0 + ys) % size, (x0 + xs) % size], bump)
    tone = 0.86 + 0.14 * curls
    save("Sherpa_Albedo", np.stack([tone, tone * 0.98, tone * 0.93], axis=-1))
    save("Sherpa_Normal", normal_from_height(curls, 5.0))
    # Quilt: cream cotton with diamond stitching; 1 m.
    weave = (np.sin(xx * size * math.pi / 2) * np.sin(yy * size * math.pi / 2)) * 0.5 + 0.5
    d1 = np.abs(((xx + yy) * 4) % 1 - 0.5)
    d2 = np.abs(((xx - yy) * 4) % 1 - 0.5)
    seam = np.clip(1 - np.minimum(d1, d2) / 0.012, 0, 1)
    puff = np.minimum(d1, d2)
    tone = 0.9 + 0.04 * weave - 0.25 * seam
    save("Quilt_Albedo", np.stack([tone, tone * 0.96, tone * 0.9], axis=-1))
    save("Quilt_Normal", normal_from_height(puff * 2 - seam * 0.5 + weave * 0.05, 6.0))
    # Tartan: red with navy and cream bands, a twill; 1 m.
    def bands(c):
        v = np.zeros_like(c)
        for center, width, weight in ((0.2, 0.12, 1.0), (0.5, 0.05, 0.6), (0.78, 0.14, 1.0)):
            v = np.maximum(v, weight * (np.abs(((c - center + 0.5) % 1) - 0.5) < width / 2))
        return v
    red = np.array([0.66, 0.13, 0.12], dtype=np.float32)
    navy = np.array([0.1, 0.16, 0.32], dtype=np.float32)
    cream = np.array([0.92, 0.86, 0.72], dtype=np.float32)
    bx, by = bands(xx * 2 % 1), bands(yy * 2 % 1)
    thin = ((np.abs(((xx * 2 + 0.36) % 1) - 0.5) < 0.006) | (np.abs(((yy * 2 + 0.36) % 1) - 0.5) < 0.006)).astype(np.float32)
    twill = ((np.floor(xx * size / 3) + np.floor(yy * size / 3)) % 2).astype(np.float32)
    mix = np.clip(bx * 0.5 + by * 0.5, 0, 1)[..., None]
    plaid = red * (1 - mix) + navy * mix
    plaid = plaid * (1 - thin[..., None]) + cream * thin[..., None]
    plaid *= (0.92 + 0.08 * twill)[..., None]
    save("Tartan_Albedo", plaid)
    save("Tartan_Normal", normal_from_height(twill * 0.3, 2.0))


# ------------------------------------------------------------------- geometry

def to_unity(v):
    return Vector((-v.x, v.z, -v.y))


def ring_mesh(name, mats):
    """The bolster: an oval tube swept around the bed, plumped into tufted puffs; faces toward the inside and over
    the top take the fleece (slot 1), the outside the suede (slot 0)."""
    segs, sides = 220, 28
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    cx, cz = HALF_X - TUBE_RADIAL, HALF_Z - TUBE_RADIAL
    rings = []
    for i in range(segs):
        a = i / segs * math.tau
        center = Vector((cx * math.cos(a), BASE + TUBE_UP, cz * math.sin(a)))
        outward = Vector((math.cos(a) / cx, 0, math.sin(a) / cz)).normalized()
        # Puffs: each tufted section bulges between its pinched seams.
        phase = (i / segs * PUFFS) % 1.0
        puff = 0.93 + 0.1 * math.sin(phase * math.pi) ** 0.6
        ring = []
        for j in range(sides):
            b = j / sides * math.tau
            r = TUBE_RADIAL * puff * (1 + 0.04 * math.sin(3 * b + a * 7))
            p = center + outward * (math.cos(b) * r) + Vector((0, math.sin(b) * TUBE_UP * puff, 0))
            p.y = max(p.y, BASE - 0.02)
            ring.append(bm.verts.new(g.to_blender(tuple(p))))
        rings.append(ring)
    for i in range(segs):
        for j in range(sides):
            a, b = rings[i][j], rings[i][(j + 1) % sides]
            c, d = rings[(i + 1) % segs][(j + 1) % sides], rings[(i + 1) % segs][j]
            f = bm.faces.new((a, b, c, d))
            angle = (j + 0.5) / sides * math.tau
            # Outward and below the equator is suede; the top and the inside are fleece.
            f.material_index = 0 if (math.cos(angle) > 0.2 and math.sin(angle) < 0.55) or math.sin(angle) < -0.3 else 1
            for k, loop in enumerate(f.loops):
                ii = i + (1 if k in (2, 3) else 0)
                jj = j + (1 if k in (1, 2) else 0)
                loop[uv].uv = (ii / segs * 24.0, jj / sides * 2.5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = s._object(name, bm, mats[0])
    obj.data.materials.append(mats[1])
    g.shade_smooth(obj, 80)
    return obj


def base_mesh(mat, piping):
    base = s.cylinder((0.0, BASE / 2, 0.0), 1.0, BASE, mat, segments=96, bevel=0.03, name="Base")
    base.scale = (HALF_X, HALF_Z, 1.0)
    g.activate(base)
    bpy.ops.object.transform_apply(scale=True)
    pipes = []
    for y in (0.02, BASE):
        t = s.torus((0.0, y, 0.0), 1.0, 0.025, piping, major_segments=160, minor_segments=8, name="Piping")
        t.scale = (HALF_X, HALF_Z, 1.0)
        g.activate(t)
        bpy.ops.object.transform_apply(scale=True)
        # The torus's tube scaled with it; pull it back to round.
        pipes.append(t)
    return base, pipes


def cushion_height(x, z):
    """The cushion's top: a puffy lens, pressed down where Goldie sleeps, rippled by its quilting."""
    ex, ez = HALF_X - 2 * TUBE_RADIAL + 0.15, HALF_Z - 2 * TUBE_RADIAL + 0.15
    q = min(1.0, math.sqrt((x / ex) ** 2 + (z / ez) ** 2))
    top = BASE + 0.12 + 0.38 * (1 - q ** 4) ** 0.35
    dent = 0.16 * math.exp(-(((x + 0.3) / 1.5) ** 2 + ((z - 0.1) / 1.0) ** 2))
    quilt = 0.018 * math.cos(x * 7.5 + z * 7.5) * math.cos(x * 7.5 - z * 7.5)
    return top - dent + quilt, ex, ez


def cushion_mesh(mat):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    rings, segs = 40, 128
    _, ex, ez = cushion_height(0, 0)
    center = bm.verts.new(g.to_blender((0.0, cushion_height(0, 0)[0], 0.0)))
    grid = []
    for r in range(1, rings + 1):
        f = r / rings
        row = []
        for k in range(segs):
            a = k / segs * math.tau
            x, z = math.cos(a) * ex * f, math.sin(a) * ez * f
            y = cushion_height(x, z)[0]
            row.append(bm.verts.new(g.to_blender((x, y, z))))
        grid.append(row)
    skirt = [bm.verts.new(g.to_blender((math.cos(k / segs * math.tau) * ex, BASE, math.sin(k / segs * math.tau) * ez))) for k in range(segs)]
    faces = []
    for k in range(segs):
        faces.append(bm.faces.new((center, grid[0][(k + 1) % segs], grid[0][k])))
    for r in range(rings - 1):
        for k in range(segs):
            faces.append(bm.faces.new((grid[r][k], grid[r][(k + 1) % segs], grid[r + 1][(k + 1) % segs], grid[r + 1][k])))
    for k in range(segs):
        faces.append(bm.faces.new((grid[-1][k], grid[-1][(k + 1) % segs], skirt[(k + 1) % segs], skirt[k])))
    for f in faces:
        for loop in f.loops:
            p = to_unity(loop.vert.co)
            loop[uv].uv = (p.x / 1.0, p.z / 1.0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = s._object("Cushion", bm, mat)
    g.shade_smooth(obj, 80)
    return obj


def blanket_mesh(mat, rng):
    """A plaid blanket crumpled over the cushion's right side and slumping over the bolster."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    nu, nv = 48, 36
    w, h = 3.2, 2.6
    yaw = math.radians(24)
    verts = []
    for i in range(nu + 1):
        row = []
        for j in range(nv + 1):
            u, v = i / nu, j / nv
            lx, lz = (u - 0.5) * w, (v - 0.5) * h
            x = 1.6 + lx * math.cos(yaw) - lz * math.sin(yaw)
            z = -0.6 + lx * math.sin(yaw) + lz * math.cos(yaw)
            base, ex, ez = cushion_height(x, z)
            q = math.sqrt((x / (HALF_X - TUBE_RADIAL)) ** 2 + (z / (HALF_Z - TUBE_RADIAL)) ** 2)
            if q > 0.82:
                # Over the bolster: follow its round top, then hang down the outside.
                base = max(base, BASE + TUBE_UP * 2 - (q - 1.0) ** 2 * 6.0)
                if q > 1.18:
                    base = BASE + TUBE_UP * 2 - (q - 1.18) * 3.0 - 0.05
            folds = 0.07 * math.sin(u * 11 + v * 3) * math.sin(v * 7 - u * 2) + 0.05 * math.sin(u * 23 + 1.3) * (1 - v)
            y = max(base + 0.04 + folds, 0.03)
            row.append(bm.verts.new(g.to_blender((x, y, z))))
        verts.append(row)
    for i in range(nu):
        for j in range(nv):
            f = bm.faces.new((verts[i][j], verts[i + 1][j], verts[i + 1][j + 1], verts[i][j + 1]))
            for k, loop in enumerate(f.loops):
                ii = i + (1 if k in (1, 2) else 0)
                jj = j + (1 if k in (2, 3) else 0)
                loop[uv].uv = (ii / nu * w, jj / nv * h)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = s._object("Blanket", bm, mat)
    g.shade_smooth(obj, 80)
    return obj


def text(body, size, depth, mat, center, yaw=0.0):
    curve = bpy.data.curves.new("Text", "FONT")
    curve.body = body
    curve.size = size
    curve.extrude = depth / 2
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    obj = bpy.data.objects.new("Text", curve)
    bpy.context.scene.collection.objects.link(obj)
    g.activate(obj)
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.object
    from mathutils import Matrix
    obj.matrix_world = Matrix.Translation(g.to_blender(center)) @ Matrix.Rotation(math.radians(-yaw), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "X")
    g.activate(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    return obj


def main():
    textures()
    g.reset_scene()
    rng = random.Random(SEED)
    suede = g.material("BedSuede", 0x6E4127, 0.9)
    fleece = g.material("BedFleece", 0xF2E8D5, 0.95)
    quilt = g.material("BedQuilt", 0xE9DCC3, 0.9)
    plaid = g.material("BedPlaid", 0xFFFFFF, 0.9)
    piping = g.material("BedPiping", 0x4A2A18, 0.8)
    thread = g.material("BedEmbroidery", 0xE8B04A, 0.6)
    base, pipes = base_mesh(suede, piping)
    bolster = ring_mesh("Bolster", (suede, fleece))
    cushion = cushion_mesh(quilt)
    blanket = blanket_mesh(plaid, rng)
    # Her name, embroidered in gold on the bolster's front.
    name = text("GOLDIE", 0.42, 0.03, thread, (0.0, BASE + TUBE_UP * 0.9, -(HALF_Z + 0.045)), yaw=180.0)
    name_plate = s.box((0.0, BASE + TUBE_UP * 0.9, -(HALF_Z + 0.02)), (2.3, 0.55, 0.03), piping, bevel=0.01, name="Patch")
    parts = [s.part("Base", [base]), s.part("Piping", pipes), bolster, cushion, blanket, s.part("Name", [name, name_plate])]
    for p in parts:
        g.shade_smooth(p, 60)
    root = s.model("DogBed", parts, folder=HERE)
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (6.5, 5.0, -8.5), (0.0, 0.5, 0.0), 50)
    return root


main()
