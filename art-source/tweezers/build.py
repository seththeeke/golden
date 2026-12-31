"""Builds the tweezers model (docs/specs/25-art-pipeline.md section 4.2).

Run: blender -b --factory-startup --python art-source/tweezers/build.py [-- --preview <png>]
Writes art-source/tweezers/Tweezers.blend and game/Assets/Art/Models/Tweezers/Tweezers.fbx.

Hierarchy, in Unity coordinates:
  Tweezers            root, at the HeldToolView Model origin
    ArmLeft           mesh, origin at the hinge pivot (-0.006, 0.03, 0.02)
    ArmRight          mesh, origin at the hinge pivot (0.006, 0.03, 0.02)
    ModelTip          empty at (0, 0.03, 0.18)
HeldToolView yaws each arm about its local Y axis; the blades point along local +Z.
"""

import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402

PIVOT_X = 0.006
PIVOT_Y = 0.03
PIVOT_Z = 0.02
BLADE_LENGTH = 0.16
TAIL_LENGTH = 0.014
STEEL = 0xB9BEC4
GRIP = 0x2F3A45


def blade_sections():
    """Cross sections of the right arm from tail to tip: (z, inner x, outer x, half height, top drop)."""
    sections = []
    tail = [(-TAIL_LENGTH, -PIVOT_X, -PIVOT_X + 0.0019, 0.0042, 0.0),
            (-0.009, -PIVOT_X, -PIVOT_X + 0.0019, 0.0046, 0.0),
            (-0.004, -0.0032, -0.0012, 0.0049, 0.0),
            (0.0, -0.0006, 0.0013, 0.0050, 0.0)]
    sections.extend(tail)
    steps = 22
    for i in range(1, steps + 1):
        t = i / steps
        z = BLADE_LENGTH * t
        thickness = 0.0019 - 0.0006 * t
        half_height = 0.0050 + 0.0004 * math.sin(math.pi * min(t / 0.35, 1.0)) - 0.0031 * max(0.0, (t - 0.35) / 0.65) ** 1.3
        inner = 0.0
        drop = 0.0
        if t > 0.93:
            drop = (t - 0.93) / 0.07 * 0.0022
        sections.append((z, inner, inner + thickness, half_height, drop))
    return sections


def arm_mesh(name, side, steel, grip, parent):
    """One tweezers arm; side is 1 for the right arm and -1 for the left."""
    pivot = (side * PIVOT_X, PIVOT_Y, PIVOT_Z)
    verts = []
    faces = []
    sections = blade_sections()
    for z, inner, outer, half, drop in sections:
        xi, xo = side * inner, side * outer
        top = half - drop
        bottom = -half + drop * 0.3
        ring = [(xi, bottom, z), (xo, bottom, z), (xo, top, z), (xi, top, z)]
        verts.extend((pivot[0] + x, pivot[1] + y, pivot[2] + zz) for x, y, zz in ring)
    count = len(sections)
    for s in range(count - 1):
        a, b = 4 * s, 4 * (s + 1)
        for k in range(4):
            k2 = (k + 1) % 4
            quad = [a + k, a + k2, b + k2, b + k]
            faces.append(quad if side > 0 else list(reversed(quad)))
    cap0 = [0, 3, 2, 1]
    cap1 = [4 * (count - 1) + k for k in range(4)]
    faces.append(cap0 if side > 0 else list(reversed(cap0)))
    faces.append(cap1 if side > 0 else list(reversed(cap1)))
    face_materials = [0] * len(faces)

    grip_start = len(verts)
    ridges = 7
    for r in range(ridges):
        z0 = 0.060 + r * 0.0058
        z1 = z0 + 0.0030
        half = 0.0041
        x0 = side * 0.0013
        x1 = side * 0.0021
        box = [(x0, -half, z0), (x1, -half, z0), (x1, half, z0), (x0, half, z0),
               (x0, -half, z1), (x1, -half, z1), (x1, half, z1), (x0, half, z1)]
        base = len(verts)
        verts.extend((pivot[0] + x, pivot[1] + y, pivot[2] + z) for x, y, z in box)
        box_faces = [[0, 3, 2, 1], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]]
        for f in box_faces:
            quad = [base + i for i in f]
            faces.append(quad if side > 0 else list(reversed(quad)))
            face_materials.append(1)
    assert grip_start > 0

    obj = g.mesh_object(name, verts, faces, materials=(steel, grip), face_materials=face_materials, parent=parent, unity_origin=pivot)
    bevel = obj.modifiers.new("Bevel", "BEVEL")
    bevel.width = 0.00035
    bevel.segments = 2
    bevel.limit_method = "ANGLE"
    g.apply_modifiers(obj)
    g.fix_normals(obj)
    g.shade_smooth(obj, 40.0)
    return obj


def build():
    g.reset_scene()
    steel = g.material("Steel", STEEL, roughness=0.3, metallic=1.0)
    grip = g.material("Grip", GRIP, roughness=0.6, metallic=0.2)
    root = g.empty("Tweezers")
    left = arm_mesh("ArmLeft", -1, steel, grip, root)
    right = arm_mesh("ArmRight", 1, steel, grip, root)
    g.empty("ModelTip", (0.0, PIVOT_Y, PIVOT_Z + BLADE_LENGTH), root)
    print("TRIANGLES", g.triangle_count(left) + g.triangle_count(right))
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "Tweezers.blend"))
    print("FBX", g.export_fbx("Tweezers", root))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (-0.13, 0.08, -0.05), (0.0, 0.03, 0.10), 40.0)


build()
