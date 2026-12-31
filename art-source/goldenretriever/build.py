"""Builds the standing golden retriever (docs/specs/26-house-art.md section 4.10).

Run: blender -b --factory-startup --python art-source/goldenretriever/build.py [-- --preview <png>]
Writes art-source/goldenretriever/GoldenRetriever.blend and
game/Assets/Art/Characters/GoldenRetriever/GoldenRetriever.fbx.

Frame: facing +z, origin on the floor under the body. A cartoon golden: a smooth body fused from
volumes by a voxel remesh, feathered fur on the chest, belly, legs, ears and plumed tail as
CartoonFur tuft cards, glossy eyes, a black nose, a pink tongue in a smile, and a red collar with
a brass tag. Coat vertex colors carry baked occlusion (R) and thinness (G), as the hair piles do.
"""

import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
CHARACTERS = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Characters")
COAT = 0xD49A45
FEATHER = 0xE6B865
SEED = 41


class Volume:
    """Ellipsoids, capsules and cones in Unity coordinates, fused into one smooth mesh."""

    def __init__(self):
        self.bm = bmesh.new()

    def ellipsoid(self, center, radii, yaw=0.0, pitch=0.0, roll=0.0):
        m = s._matrix(center, radii, yaw, pitch, roll)
        if m.to_3x3().determinant() < 0:
            m = m @ Matrix.Diagonal((1, 1, -1, 1))
        bmesh.ops.create_icosphere(self.bm, subdivisions=3, radius=1.0, matrix=m)

    def capsule(self, a, b, ra, rb):
        a, b = Vector(a), Vector(b)
        steps = max(2, int((b - a).length / 0.02))
        for i in range(steps + 1):
            t = i / steps
            p = a.lerp(b, t)
            r = ra + (rb - ra) * t
            self.ellipsoid(tuple(p), (r, r, r))

    def finish(self, name, voxel=0.006, smooth=6):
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
        dec.ratio = 0.14
        g.apply_modifiers(obj)
        for v in obj.data.vertices:
            if v.co.z < 0.0:
                v.co.z = 0.0
        g.fix_normals(obj)
        return obj


def body_volume():
    vol = Volume()
    vol.ellipsoid((0, 0.42, -0.03), (0.135, 0.13, 0.3))
    vol.ellipsoid((0, 0.43, 0.17), (0.14, 0.15, 0.14))
    vol.ellipsoid((0, 0.38, -0.25), (0.13, 0.12, 0.12))
    for x in (-0.085, 0.085):
        vol.capsule((x, 0.045, 0.235), (x, 0.36, 0.2), 0.04, 0.055)
        vol.ellipsoid((x, 0.035, 0.255), (0.045, 0.035, 0.06))
        vol.ellipsoid((x * 1.05, 0.33, -0.25), (0.065, 0.11, 0.1), pitch=-15)
        vol.capsule((x, 0.24, -0.29), (x, 0.06, -0.255), 0.04, 0.036)
        vol.ellipsoid((x, 0.035, -0.23), (0.045, 0.035, 0.06))
    vol.capsule((0, 0.5, 0.24), (0, 0.6, 0.33), 0.095, 0.085)
    vol.ellipsoid((0, 0.66, 0.38), (0.112, 0.105, 0.118))
    vol.ellipsoid((0, 0.62, 0.48), (0.062, 0.056, 0.085), pitch=6)
    vol.ellipsoid((0, 0.6, 0.47), (0.06, 0.045, 0.07), pitch=8)
    vol.capsule((0, 0.47, -0.32), (0, 0.56, -0.43), 0.035, 0.03)
    vol.capsule((0, 0.56, -0.43), (0, 0.63, -0.55), 0.03, 0.022)
    return vol.finish("Body")


def fur(body, rng):
    """Feathering tuft cards on the chest, belly, legs, ears and tail, sampled over the body by area."""
    bm = bmesh.new()
    src = bmesh.new()
    src.from_mesh(body.data)
    src.normal_update()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    records = {"faces": [], "tip": {}, "normal": {}}
    faces = list(src.faces)
    areas = [f.calc_area() for f in faces]
    for _ in range(1100):
        f = rng.choices(faces, weights=areas)[0]
        a, b, c = (hair.unity(v.co) for v in f.verts[:3])
        u1, u2 = rng.random(), rng.random()
        if u1 + u2 > 1:
            u1, u2 = 1 - u1, 1 - u2
        p = a + (b - a) * u1 + (c - a) * u2
        n = hair.unity(f.normal).normalized()
        chest = p.z > 0.12 and p.y < 0.5 and n.z > 0.2
        belly = p.y < 0.34 and p.y > 0.2 and n.y < -0.3
        tail = p.z < -0.38
        legs = p.y < 0.36 and n.z < -0.4
        ears = p.y > 0.55 and abs(p.x) > 0.09
        neck = 0.4 < p.y < 0.6 and 0.15 < p.z < 0.36
        coat = rng.random() < 0.35 and p.y > 0.3 and abs(n.y) < 0.95
        if not (chest or belly or tail or legs or ears or neck or coat):
            continue
        down = Vector((0, -1, 0))
        if tail:
            d = (n * 0.6 + Vector((0, 0.3, -1)) * 0.6).normalized()
            length, width = rng.uniform(0.09, 0.13), 0.07
        elif ears:
            d = (n * 0.4 + down).normalized()
            length, width = rng.uniform(0.05, 0.07), 0.05
        elif chest or belly or legs or neck:
            d = (n * 0.55 + down * 0.6 + Vector((0, 0, -0.2))).normalized()
            length, width = rng.uniform(0.06, 0.1), 0.06
        else:
            d = (n * 0.45 + Vector((0, -0.2, -1)) * 0.7).normalized()
            length, width = rng.uniform(0.035, 0.055), 0.045
        hair.tuft_card(bm, uv_layer, p - n * 0.006, d, n, length, width, 0.3, rng.uniform(0, math.pi), records)
    src.free()
    bm.normal_update()
    normals = {v: records["normal"].get(v) or hair.unity(v.normal).normalized() for v in bm.verts}
    color = bm.loops.layers.float_color.new("Fur")
    for f in bm.faces:
        for loop in f.loops:
            loop[color] = (0.85, 0.5 + 0.5 * records["tip"].get(loop.vert, 0.0), 0.0, 1.0)
    mesh = bpy.data.meshes.new("Fur")
    bm.to_mesh(mesh)
    custom = [hair.blender_dir(normals[v]).normalized() for v in bm.verts]
    bm.free()
    mesh.materials.append(hair.fur_material("DogFeather", FEATHER, True))
    obj = bpy.data.objects.new("Fur", mesh)
    bpy.context.scene.collection.objects.link(obj)
    mesh.color_attributes.active_color = mesh.color_attributes["Fur"]
    mesh.normals_split_custom_set_from_vertices(custom)
    return obj


def coat_colors(body):
    """Bakes occlusion into the body's vertex colors (R) with low thinness (G)."""
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.normal_update()
    normals = {v: hair.unity(v.normal).normalized() for v in bm.verts}
    occlusion = hair.bake_occlusion(bm, normals)
    layer = bm.loops.layers.float_color.new("Fur")
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for loop in f.loops:
            loop[layer] = (0.35 + 0.65 * occlusion[loop.vert], 0.2, 0.0, 1.0)
            loop[uv].uv = (0.5, 0.5)
    bm.to_mesh(body.data)
    bm.free()
    body.data.color_attributes.active_color = body.data.color_attributes["Fur"]
    body.data.materials.append(hair.fur_material("DogCoat", COAT, False))
    g.shade_smooth(body, 180.0)


def ears():
    """Two floppy ears hanging from the skull, a shade darker than the coat."""
    mat = g.material("DogEar", 0xB97C36, roughness=0.9)
    flaps = []
    for x in (-1, 1):
        flaps.append(s.sphere((x * 0.118, 0.625, 0.36), (0.03, 0.085, 0.062), mat, 3))
        flaps.append(s.sphere((x * 0.112, 0.69, 0.365), (0.032, 0.03, 0.05), mat, 2))
    obj = s.part("Ears", flaps, 60.0)
    for v in obj.data.vertices:
        p = hair.unity(v.co)
        side = 1 if p.x > 0 else -1
        drop = max(0.0, 0.69 - p.y)
        p.x += side * 0.18 * drop
        v.co = g.to_blender(p)
    obj.data.update()
    return obj


def details():
    dark = g.material("DogDark", 0x241A16, roughness=0.15)
    shine = g.material("DogShine", 0xFFFFFF, roughness=0.1)
    pink = g.material("DogTongue", 0xE07A86, roughness=0.4)
    red = g.material("DogCollar", 0xB23A30, roughness=0.5)
    brass = g.material("DogTag", 0xC9A44A, roughness=0.25, metallic=1.0)
    eyes = s.part("Eyes", [s.sphere((x, 0.69, 0.468), (0.019, 0.021, 0.014), dark, 3) for x in (-0.048, 0.048)]
                  + [s.sphere((x + 0.006, 0.698, 0.478), (0.005, 0.005, 0.004), shine, 2) for x in (-0.048, 0.048)], 60.0)
    nose = s.part("Nose", [s.sphere((0, 0.64, 0.565), (0.028, 0.02, 0.018), dark, 3)], 60.0)
    tongue = s.part("Tongue", [s.sphere((0, 0.565, 0.515), (0.026, 0.008, 0.038), pink, 3)], 60.0)
    collar = s.part("Collar", [s.torus((0, 0.545, 0.275), 0.1, 0.014, red, axis="z", major_segments=40, minor_segments=8, pitch=-58),
                               s.cylinder((0, 0.46, 0.33), 0.018, 0.004, brass, axis="z", segments=20)], 60.0)
    return [eyes, nose, tongue, collar]


def build():
    g.reset_scene()
    rng = random.Random(SEED)
    body = body_volume()
    coat_colors(body)
    parts = [body, fur(body, rng), ears()] + details()
    root = g.empty("GoldenRetriever")
    for p in parts:
        p.parent = root
    print("MODEL GoldenRetriever triangles", sum(g.triangle_count(p) for p in parts))
    g.save_blend(os.path.join(HERE, "GoldenRetriever.blend"))
    print("FBX", g.export_fbx("GoldenRetriever", root, colors="LINEAR", folder=os.path.join(CHARACTERS, "GoldenRetriever")))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (0.9, 0.75, 0.9), (0, 0.4, 0.05), 40.0)
        g.preview(shot.replace(".png", "_side.png"), (1.3, 0.55, 0.0), (0, 0.4, 0.0), 40.0)


build()
