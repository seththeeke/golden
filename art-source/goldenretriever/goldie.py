"""Builds Goldie, the boss (docs/specs/29-goldie-art.md section 3.3): the golden retriever cut into the parts her rig
poses, with the face that gives her personality.

Run: blender -b --factory-startup --python art-source/goldenretriever/goldie.py [-- --preview <png>]
Writes art-source/goldenretriever/Goldie.blend, game/Assets/Art/Characters/Goldie/Goldie.fbx and
game/Assets/Art/Textures/Goldie/Bandana_Albedo.png.

Frame: the house dog's (README rule 1): facing +z, origin on the floor under her body, 0.65 m to the top of her head.
Every part is a direct child of the root, named with its place in the rig (`Body__Head__Jaw`), its origin on its joint,
so the export keeps its frame (docs/standards lesson 35) and GoldieRig nests it in Unity:

  Body                        torso, chest, rump and neck, with the collar, tag and bandana; origin mid-torso
  Body__Head                  skull and muzzle with the nose; origin at the top of the neck
  Body__Head__Jaw             the lower jaw with the tongue; origin on the hinge, closed
  Body__Head__EarL, EarR      floppy ears; origins at their roots
  Body__Head__EyeL, EyeR      glossy eyes, iris and highlight; origins at their centers, so they turn to look
  Body__Head__LidL, LidR      both lids of each eye in the coat's color, open; shape keys Blink, Happy, Angry, Sleepy
  Body__Head__BrowL, BrowR    soft brow tufts; origins above the eyes
  Body__Leg<FL|FR|BL|BR>      upper legs; origins at the shoulders and hips
  Body__Leg<..>__Paw          lower legs and paws; origins at the elbows and hocks
  Body__Tail, Body__Tail__Tip the plume in two pieces; origins at its base and its middle

The coat (DogCoat, each coat part's last slot) carries baked occlusion in vertex color R, as the house dog's does, for
the shell fur that GoldieView grows on it; feathering tuft cards (DogFeather) fringe the chest, legs, ears and tail.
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
import golden_hair as hair  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Characters", "Goldie")
TEXTURES = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "Goldie")
COAT = 0xD9A049
FEATHER = 0xEDC071
SEED = 53

NECK = (0.0, 0.56, 0.27)
JAW_HINGE = (0.0, 0.605, 0.405)
EARS = {"L": (-0.1, 0.69, 0.36), "R": (0.1, 0.69, 0.36)}
EYES = {"L": (-0.047, 0.69, 0.465), "R": (0.047, 0.69, 0.465)}
EYE_RADIUS = 0.024
SHOULDERS = {"FL": (-0.085, 0.36, 0.2), "FR": (0.085, 0.36, 0.2), "BL": (-0.09, 0.36, -0.25), "BR": (0.09, 0.36, -0.25)}
KNEES = {"FL": (-0.085, 0.19, 0.225), "FR": (0.085, 0.19, 0.225), "BL": (-0.09, 0.2, -0.31), "BR": (0.09, 0.2, -0.31)}
PAWS = {"FL": (-0.085, 0.035, 0.255), "FR": (0.085, 0.035, 0.255), "BL": (-0.09, 0.035, -0.235), "BR": (0.09, 0.035, -0.235)}
TAIL_BASE = (0.0, 0.47, -0.31)
TAIL_MID = (0.0, 0.56, -0.43)
TORSO = (0.0, 0.42, -0.02)


class Volume:
    """Ellipsoids and capsules in Unity coordinates, fused into one smooth mesh by a voxel remesh."""

    def __init__(self):
        self.bm = bmesh.new()

    def ellipsoid(self, center, radii, yaw=0.0, pitch=0.0, roll=0.0):
        m = s._matrix(center, radii, yaw, pitch, roll)
        if m.to_3x3().determinant() < 0:
            m = m @ Matrix.Diagonal((1, 1, -1, 1))
        bmesh.ops.create_icosphere(self.bm, subdivisions=3, radius=1.0, matrix=m)

    def capsule(self, a, b, ra, rb):
        a, b = Vector(a), Vector(b)
        steps = max(2, int((b - a).length / 0.015))
        for i in range(steps + 1):
            t = i / steps
            p = a.lerp(b, t)
            r = ra + (rb - ra) * t
            self.ellipsoid(tuple(p), (r, r, r))

    def finish(self, name, voxel=0.006, smooth=6, ratio=0.2, floor=True):
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        remesh = obj.modifiers.new("Remesh", "REMESH")
        remesh.mode = "VOXEL"
        remesh.voxel_size = voxel
        sm = obj.modifiers.new("Smooth", "SMOOTH")
        sm.factor = 0.6
        sm.iterations = smooth
        dec = obj.modifiers.new("Decimate", "DECIMATE")
        dec.ratio = ratio
        g.apply_modifiers(obj)
        if floor:
            for v in obj.data.vertices:
                if v.co.z < 0.0:
                    v.co.z = 0.0
        g.fix_normals(obj)
        return obj


def set_origin(obj, unity_point):
    offset = g.to_blender(unity_point)
    for v in obj.data.vertices:
        v.co -= offset
    obj.data.update()
    obj.location = offset


def fur_mask(p):
    """1 where her fur must stay short so her face reads: around the eyes, over the nose and at the mouth."""
    mask = 0.0
    for e in EYES.values():
        d = (p - Vector(e)).length
        mask = max(mask, min(1.0, max(0.0, (0.04 - d) / 0.012)))
    if p.z > 0.5 and p.y > 0.58:
        mask = max(mask, min(1.0, (p.z - 0.5) / 0.03))
    if 0.43 < p.z and 0.57 < p.y < 0.625:
        mask = max(mask, 0.7)
    return mask


def coat_colors(obj, material):
    """Bakes occlusion into vertex color R, as the house dog's coat, the face's fur mask into B, and gives the coat its material."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.normal_update()
    normals = {v: hair.unity(v.normal).normalized() for v in bm.verts}
    occlusion = hair.bake_occlusion(bm, normals)
    layer = bm.loops.layers.float_color.new("Fur")
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for loop in f.loops:
            p = hair.unity(obj.matrix_world @ loop.vert.co)
            loop[layer] = (0.35 + 0.65 * occlusion[loop.vert], 0.2, fur_mask(p), 1.0)
            loop[uv].uv = (p.x * 4 + 0.5, p.y * 4)
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.color_attributes.active_color = obj.data.color_attributes["Fur"]
    obj.data.materials.append(material)
    g.shade_smooth(obj, 180.0)


def feathers(part, rng, count, where, name):
    """Feathering tuft cards over `part` where `where(p, n)` holds, combed down and back."""
    bm = bmesh.new()
    src = bmesh.new()
    src.from_mesh(part.data)
    src.normal_update()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    records = {"faces": [], "tip": {}, "normal": {}}
    faces = list(src.faces)
    areas = [f.calc_area() for f in faces]
    placed = 0
    for _ in range(count * 6):
        if placed >= count:
            break
        f = rng.choices(faces, weights=areas)[0]
        a, b, c = (hair.unity(part.matrix_world @ v.co) for v in f.verts[:3])
        u1, u2 = rng.random(), rng.random()
        if u1 + u2 > 1:
            u1, u2 = 1 - u1, 1 - u2
        p = a + (b - a) * u1 + (c - a) * u2
        n = hair.unity(part.matrix_world.to_3x3() @ f.normal).normalized()
        comb = where(p, n)
        if comb is None:
            continue
        direction, length, width = comb
        hair.tuft_card(bm, uv_layer, p - n * 0.006, direction.normalized(), n, length * rng.uniform(0.8, 1.2), width, 0.3, rng.uniform(0, math.pi), records)
        placed += 1
    src.free()
    bm.normal_update()
    normals = {v: records["normal"].get(v) or hair.unity(v.normal).normalized() for v in bm.verts}
    color = bm.loops.layers.float_color.new("Fur")
    for f in bm.faces:
        for loop in f.loops:
            loop[color] = (0.85, 0.5 + 0.5 * records["tip"].get(loop.vert, 0.0), 0.0, 1.0)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    custom = [hair.blender_dir(normals[v]).normalized() for v in bm.verts]
    bm.free()
    mesh.materials.append(hair.fur_material("DogFeather", FEATHER, True))
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    mesh.color_attributes.active_color = mesh.color_attributes["Fur"]
    mesh.normals_split_custom_set_from_vertices(custom)
    return obj


def coat_part(name, volume, origin, material, rng, feather_count=0, where=None, voxel=0.006, ratio=0.2, floor=True):
    """A coat part: its volume fused, occlusion baked, feathered where asked, the coat last among its slots, its origin on its joint."""
    body = volume.finish(name, voxel=voxel, ratio=ratio, floor=floor)
    coat_colors(body, material)
    pieces = [body]
    if feather_count and where is not None:
        pieces.insert(0, feathers(body, rng, feather_count, where, name + "Feathers"))
    obj = s.part(name, pieces, 180.0)
    set_origin(obj, origin)
    return obj


# ------------------------------------------------------------------- the bandana

def bandana_texture():
    """Red cotton with white paw prints; 0.25 m square on the bandana."""
    size = 512
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    red = np.array([0.78, 0.14, 0.16], dtype=np.float32)
    white = np.array([0.98, 0.95, 0.9], dtype=np.float32)
    mask = np.zeros((size, size), dtype=np.float32)
    rng = np.random.default_rng(SEED)
    for cy in (0.25, 0.75):
        for cx in (0.25, 0.75):
            ox = cx + (0.25 if cy == 0.75 else 0.0)
            for px, py, r in ((0, 0, 0.075), (-0.07, 0.085, 0.03), (-0.025, 0.115, 0.03), (0.025, 0.115, 0.03), (0.07, 0.085, 0.03)):
                d = np.sqrt((((xx - (ox + px)) + 0.5) % 1 - 0.5) ** 2 + (((yy - (cy + py)) + 0.5) % 1 - 0.5) ** 2)
                mask = np.maximum(mask, (d < r).astype(np.float32))
    weave = 0.94 + 0.06 * ((np.floor(xx * size / 2) + np.floor(yy * size / 2)) % 2)
    albedo = (red * (1 - mask[..., None]) + white * mask[..., None]) * weave[..., None]
    os.makedirs(TEXTURES, exist_ok=True)
    rgba = np.concatenate([albedo, np.ones((size, size, 1), dtype=np.float32)], axis=-1)
    image = bpy.data.images.new("Bandana_Albedo", size, size, alpha=True)
    image.pixels = rgba.ravel()
    image.filepath_raw = os.path.join(TEXTURES, "Bandana_Albedo.png")
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def bandana(mat):
    """A kerchief knotted at the back of her neck, its point hanging over her chest."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    center = Vector((0.0, 0.5, 0.285))
    rows, cols = 10, 28
    verts = []
    for i in range(rows + 1):
        t = i / rows
        row = []
        for j in range(cols + 1):
            a = -math.pi * 0.75 + (j / cols) * math.pi * 1.5
            width = (1.0 - t)
            ang = a * width
            r = 0.108 + 0.02 * t
            x = math.sin(ang) * r
            z = math.cos(ang) * r * 0.9
            y = 0.05 - t * 0.17 + 0.03 * (1 - math.cos(ang)) * t
            p = center + Vector((x, y, z + t * 0.05))
            row.append(bm.verts.new(g.to_blender(tuple(p))))
        verts.append(row)
    for i in range(rows):
        for j in range(cols):
            f = bm.faces.new((verts[i][j], verts[i][j + 1], verts[i + 1][j + 1], verts[i + 1][j]))
            for k, loop in enumerate(f.loops):
                p = hair.unity(loop.vert.co)
                loop[uv].uv = (p.x * 4 + 0.5, p.y * 4)
    knot = s.sphere((0.0, 0.55, 0.185), (0.028, 0.022, 0.02), mat, 2, name="Knot")
    tails = [s.box((x, 0.53, 0.17), (0.02, 0.06, 0.008), mat, roll=18 * (1 if x > 0 else -1), name="KnotTail") for x in (-0.02, 0.02)]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = s._object("Bandana", bm, mat)
    return [obj, knot] + tails


# ------------------------------------------------------------------- the face

def eye(side, mats):
    cx, cy, cz = EYES[side]
    sclera = s.sphere((cx, cy, cz), (EYE_RADIUS, EYE_RADIUS, EYE_RADIUS * 0.8), mats["white"], 3, name="Sclera")
    iris = s.sphere((cx, cy, cz + EYE_RADIUS * 0.62), (EYE_RADIUS * 0.72, EYE_RADIUS * 0.76, EYE_RADIUS * 0.3), mats["iris"], 3, name="Iris")
    pupil = s.sphere((cx, cy, cz + EYE_RADIUS * 0.74), (EYE_RADIUS * 0.42, EYE_RADIUS * 0.46, EYE_RADIUS * 0.22), mats["dark"], 3, name="Pupil")
    shine = s.sphere((cx + EYE_RADIUS * 0.3, cy + EYE_RADIUS * 0.35, cz + EYE_RADIUS * 0.86), (EYE_RADIUS * 0.2, EYE_RADIUS * 0.2, EYE_RADIUS * 0.08), mats["shine"], 2, name="Shine")
    shine2 = s.sphere((cx - EYE_RADIUS * 0.25, cy - EYE_RADIUS * 0.3, cz + EYE_RADIUS * 0.86), (EYE_RADIUS * 0.09, EYE_RADIUS * 0.09, EYE_RADIUS * 0.05), mats["shine"], 2, name="Shine")
    obj = s.part(f"Body__Head__Eye{side}", [sclera, iris, pupil, shine, shine2], 60.0)
    set_origin(obj, EYES[side])
    return obj


# Each lid's edge as a latitude on the eye, in degrees, across the eye from its outer corner (-1) to its inner (+1):
# the open eye (Basis) and the shape keys GoldieFace drives.
LID_SHAPES = {
    "Basis": (lambda u: 40.0, lambda u: -44.0),
    "Blink": (lambda u: -10.0 - 4.0 * (1 - u * u), lambda u: -14.0),
    "Happy": (lambda u: 14.0, lambda u: -8.0 + 14.0 * (1 - u * u)),
    "Angry": (lambda u: 30.0 - 26.0 * max(0.0, u) + 6.0 * max(0.0, -u), lambda u: -40.0),
    "Sleepy": (lambda u: 6.0, lambda u: -38.0),
}


def lid(side, coat):
    """Both lids of an eye: an upper and a lower band of skin on a shell just outside the eyeball, each from its pole to
    its edge, in the coat's color. The open eye is the Basis; shape keys Blink, Happy, Angry and Sleepy move the edges."""
    cx, cy, cz = EYES[side]
    sign = 1.0 if side == "L" else -1.0  # the inner corner, toward the nose, is +x for the left eye
    cols, rows = 20, 6
    params = []
    for layer, scale in ((0, 1.1), (1, 1.06)):
        for upper in (True, False):
            for i in range(rows + 1):
                for j in range(cols + 1):
                    params.append((layer, scale, upper, i / rows, -1.0 + 2.0 * j / cols))

    def point(param, shape):
        _, scale, upper, t, u = param
        edge_u, edge_l = LID_SHAPES[shape]
        pole = 88.0 if upper else -88.0
        edge = edge_u(u) if upper else edge_l(u)
        lat = math.radians(pole + (edge - pole) * t)
        lon = math.radians(u * 72.0) * sign
        r = EYE_RADIUS * scale
        return Vector((math.sin(lon) * math.cos(lat) * r, math.sin(lat) * r, math.cos(lon) * math.cos(lat) * r * 0.82))

    bm = bmesh.new()
    verts = [bm.verts.new(g.to_blender(tuple(point(q, "Basis")))) for q in params]
    per_band = (rows + 1) * (cols + 1)
    for band in range(4):
        base = band * per_band
        flip = band >= 2
        for i in range(rows):
            for j in range(cols):
                a = verts[base + i * (cols + 1) + j]
                b = verts[base + i * (cols + 1) + j + 1]
                c = verts[base + (i + 1) * (cols + 1) + j + 1]
                d = verts[base + (i + 1) * (cols + 1) + j]
                bm.faces.new((a, d, c, b) if flip else (a, b, c, d))
    obj = s._object(f"Body__Head__Lid{side}", bm, coat)
    obj.location = g.to_blender((cx, cy, cz))
    g.shade_smooth(obj, 80.0)
    obj.shape_key_add(name="Basis", from_mix=False)
    for shape in ("Blink", "Happy", "Angry", "Sleepy"):
        key = obj.shape_key_add(name=shape, from_mix=False)
        for k, q in enumerate(params):
            key.data[k].co = g.to_blender(tuple(point(q, shape)))
    return obj


def brow(side, mat):
    cx, cy, cz = EYES[side]
    x = cx * 1.05
    tuft = s.sphere((x, cy + 0.033, cz - 0.004), (0.022, 0.009, 0.014), mat, 2, name="Brow")
    obj = s.part(f"Body__Head__Brow{side}", [tuft], 60.0)
    set_origin(obj, (x, cy + 0.033, cz - 0.004))
    return obj


def main():
    g.reset_scene()
    bandana_texture()
    rng = random.Random(SEED)
    coat = hair.fur_material("DogCoat", COAT, False)
    mats = {
        "white": g.material("GoldieEyeWhite", 0xF6F1EA, 0.2),
        "iris": g.material("GoldieIris", 0x6B3B18, 0.1),
        "dark": g.material("DogDark", 0x1C1412, 0.15),
        "shine": g.material("DogShine", 0xFFFFFF, 0.05),
        "brow": g.material("GoldieBrow", 0xB07A33, 0.9),
        "ear": g.material("DogEar", 0xC0853A, 0.9),
        "tongue": g.material("DogTongue", 0xE67C8A, 0.4),
        "mouth": g.material("DogMouth", 0x6B2A2E, 0.6),
        "collar": g.material("DogCollar", 0x2B58A8, 0.5),
        "tag": g.material("DogTag", 0xD4AF37, 0.25, 1.0),
        "bandana": g.material("GoldieBandana", 0xFFFFFF, 0.8),
    }
    down = Vector((0, -1, 0))
    back = Vector((0, 0, -1))

    # Body: torso, chest, rump and the neck up to the head's joint.
    vol = Volume()
    vol.ellipsoid((0, 0.42, -0.03), (0.135, 0.13, 0.3))
    vol.ellipsoid((0, 0.43, 0.17), (0.145, 0.155, 0.14))
    vol.ellipsoid((0, 0.38, -0.25), (0.13, 0.125, 0.12))
    vol.capsule((0, 0.48, 0.22), (0, 0.56, 0.28), 0.1, 0.09)
    for x in (-0.085, 0.085):
        vol.ellipsoid((x, 0.34, 0.2), (0.06, 0.08, 0.07))
        vol.ellipsoid((x * 1.05, 0.33, -0.25), (0.066, 0.11, 0.1), pitch=-15)

    def body_feathers(p, n):
        if p.z > 0.12 and p.y < 0.5 and n.z > 0.2:
            return (n * 0.55 + down * 0.6 + back * 0.2, 0.09, 0.065)
        if 0.22 < p.y < 0.34 and n.y < -0.3:
            return (n * 0.5 + down * 0.6, 0.08, 0.06)
        if p.y > 0.42 and abs(n.y) < 0.95 and rng.random() < 0.3:
            return (n * 0.45 + Vector((0, -0.2, -1)) * 0.7, 0.05, 0.045)
        return None

    body = coat_part("Body", vol, TORSO, coat, rng, 900, body_feathers)

    # Head: skull, cheeks, muzzle and nose, with the mouth line; the jaw is its own part.
    vol = Volume()
    vol.ellipsoid((0, 0.665, 0.38), (0.115, 0.108, 0.12))
    vol.ellipsoid((0, 0.64, 0.475), (0.066, 0.052, 0.09), pitch=4)
    for x in (-1, 1):
        vol.ellipsoid((x * 0.052, 0.62, 0.45), (0.032, 0.03, 0.048))
        vol.ellipsoid((x * 0.07, 0.655, 0.41), (0.045, 0.045, 0.05))
    vol.capsule((0, 0.58, 0.3), (0, 0.63, 0.34), 0.085, 0.09)
    head = vol.finish("HeadCoat", voxel=0.005, ratio=0.25, floor=False)
    coat_colors(head, coat)
    nose = s.sphere((0, 0.648, 0.566), (0.03, 0.022, 0.02), mats["dark"], 3, name="Nose")
    nose_shine = s.sphere((0.008, 0.659, 0.578), (0.008, 0.005, 0.005), mats["shine"], 2, name="NoseShine")
    mouth = s.sphere((0, 0.606, 0.47), (0.055, 0.03, 0.066), mats["mouth"], 3, name="MouthLine")
    head_part = s.part("Body__Head", [nose, nose_shine, mouth, head], 180.0)
    set_origin(head_part, NECK)

    # Jaw: closed, the tongue resting inside it; GoldieRig opens it for barks, pants and roars.
    vol = Volume()
    vol.ellipsoid((0, 0.588, 0.465), (0.056, 0.024, 0.072), pitch=4)
    vol.ellipsoid((0, 0.582, 0.43), (0.058, 0.028, 0.05))
    jaw = vol.finish("JawCoat", voxel=0.004, ratio=0.3, floor=False)
    coat_colors(jaw, coat)
    tongue_vol = Volume()
    path = [Vector(p) for p in ((0, 0.603, 0.425), (0, 0.606, 0.49), (0, 0.6, 0.54), (0, 0.584, 0.565), (0, 0.56, 0.575))]
    for k in range(len(path) - 1):
        a, b = path[k], path[k + 1]
        d = b - a
        pitch = math.degrees(math.atan2(-d.y, d.z))
        for i in range(8):
            q = a.lerp(b, i / 8)
            tongue_vol.ellipsoid(tuple(q), (0.03 - 0.003 * k, 0.01, 0.018), pitch=pitch)
    tongue = tongue_vol.finish("Tongue", voxel=0.0025, smooth=3, ratio=0.35, floor=False)
    tongue.data.materials.append(mats["tongue"])
    g.shade_smooth(tongue, 180.0)
    jaw_part = s.part("Body__Head__Jaw", [tongue, jaw], 180.0)
    set_origin(jaw_part, JAW_HINGE)

    parts = [body, head_part, jaw_part]

    # Ears: floppy flaps hanging from the skull, feathered at their edges.
    for side, root in EARS.items():
        x, y, z = root
        sign = -1 if side == "L" else 1
        vol = Volume()
        vol.ellipsoid((x + sign * 0.018, y - 0.065, z), (0.03, 0.085, 0.062))
        vol.ellipsoid((x + sign * 0.012, y, z + 0.005), (0.032, 0.03, 0.05))
        flap = vol.finish("EarCoat" + side, voxel=0.004, ratio=0.3, floor=False)
        for v in flap.data.vertices:
            p = hair.unity(v.co)
            drop = max(0.0, y - p.y)
            p.x += sign * 0.16 * drop
            v.co = g.to_blender(p)
        flap.data.update()
        coat_colors(flap, coat)
        ear_feathers = feathers(flap, rng, 60, lambda p, n: (n * 0.4 + down, 0.05, 0.04) if n.y < 0.5 else None, "EarFeathers" + side)
        ear = s.part(f"Body__Head__Ear{side}", [ear_feathers, flap], 180.0)
        set_origin(ear, root)
        parts.append(ear)

    for side in ("L", "R"):
        parts += [eye(side, mats), lid(side, coat), brow(side, mats["brow"])]

    # Legs: upper legs from the shoulders and hips to the elbows and hocks; lower legs with the paws and their toes.
    for leg, shoulder in SHOULDERS.items():
        knee, paw = KNEES[leg], PAWS[leg]
        front = leg[0] == "F"
        vol = Volume()
        vol.capsule(shoulder, knee, 0.058 if front else 0.066, 0.046)
        if not front:
            vol.ellipsoid((shoulder[0], shoulder[1] - 0.04, shoulder[2]), (0.064, 0.1, 0.09), pitch=-15)
        upper = coat_part(f"Body__Leg{leg}", vol, shoulder, coat, rng, 110,
                          lambda p, n: (n * 0.55 + down * 0.7 + back * 0.3, 0.075, 0.055) if n.z < -0.25 else None, floor=False)
        vol = Volume()
        vol.capsule(knee, (paw[0], paw[1] + 0.03, paw[2] - 0.01), 0.044, 0.036)
        vol.ellipsoid((paw[0], paw[1], paw[2] + 0.01), (0.046, 0.035, 0.062))
        for tx in (-0.022, 0.0, 0.022):
            vol.ellipsoid((paw[0] + tx, paw[1] - 0.005, paw[2] + 0.05), (0.016, 0.018, 0.02))
        lower = coat_part(f"Body__Leg{leg}__Paw", vol, knee, coat, rng, 50 if front else 30,
                          lambda p, n: (n * 0.5 + down * 0.7 + back * 0.4, 0.06, 0.05) if n.z < -0.3 and p.y > 0.08 else None)
        parts += [upper, lower]

    # Tail: a plume in two pieces, feathered all round.
    plume = lambda p, n: (n * 0.6 + Vector((0, 0.3, -1)) * 0.6, 0.11, 0.07)  # noqa: E731
    vol = Volume()
    vol.capsule(TAIL_BASE, TAIL_MID, 0.038, 0.031)
    parts.append(coat_part("Body__Tail", vol, TAIL_BASE, coat, rng, 140, plume, voxel=0.005, floor=False))
    vol = Volume()
    vol.capsule(TAIL_MID, (0.0, 0.64, -0.57), 0.031, 0.02)
    parts.append(coat_part("Body__Tail__Tip", vol, TAIL_MID, coat, rng, 140, plume, voxel=0.005, floor=False))

    # The collar with her tag, and the bandana; they ride on the body.
    collar = [s.torus((0, 0.535, 0.262), 0.098, 0.013, mats["collar"], axis="z", major_segments=40, minor_segments=8, pitch=-58, name="Collar"),
              s.cylinder((0, 0.44, 0.33), 0.022, 0.005, mats["tag"], axis="z", segments=24, name="Tag")]
    accessories = s.part("Body__Collar", collar + bandana(mats["bandana"]), 60.0)
    set_origin(accessories, TORSO)
    parts.append(accessories)

    root = g.empty("Goldie")
    for p in parts:
        p.parent = root
    print("MODEL Goldie triangles", sum(g.triangle_count(p) for p in parts))
    g.save_blend(os.path.join(HERE, "Goldie.blend"))
    print("FBX", g.export_fbx("Goldie", root, colors="LINEAR", folder=OUT))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (0.75, 0.7, 0.95), (0.0, 0.45, 0.1), 40.0)
        g.preview(shot.replace(".png", "_face.png"), (0.0, 0.7, 0.95), (0.0, 0.63, 0.4), 22.0)


main()
