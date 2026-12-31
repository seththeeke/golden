"""Builds the hand broom and dustpan viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/broom/build.py [-- --preview <png>]
Writes art-source/tools/broom/Broom.blend and game/Assets/Art/Models/Tools/Broom/Broom.fbx.

Hierarchy, in Unity coordinates (HeldToolView's Model frame), matching BroomRig's nodes:
  Broom
    BroomPivot        origin (0, 0, 0): turned beech handle, leather loop, brass ferrule; the rig sweeps it
      Head            origin (0, -0.01, 0.17): the red block, tilted 30 degrees down at its front
        Bristles      origin under the block; the rig yaws it to trail the stroke
          Tuft0..12   one straw tuft each, origin at its root; the rig springs each one
    Dustpan           origin (-0.3, -0.08, 0.22), modelled unrotated; the rig turns it to its rest and catch
      Pan             stamped tin tray with rolled edges, rubber lip and a handle with a hang hole
      Mound           a fluffy golden mound 1 m across at origin (0, 0.003, -0.02); the rig scales it by fill
      ModelTip        the lip, where swept hair arrives
"""

import math
import os
import random
import sys

from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

HEAD = Vector((0.0, -0.01, 0.17))
TILT = math.radians(30.0)
PAN = Vector((-0.3, -0.08, 0.22))
TUFTS = 13
HEAD_WIDTH = 0.13


def tilted(local):
    """A point in the head's tilted frame (its block's center at HEAD) in Model coordinates."""
    x, y, z = local
    return HEAD + Vector((x, y * math.cos(TILT) - z * math.sin(TILT), y * math.sin(TILT) + z * math.cos(TILT)))


def build():
    g.reset_scene()
    rng = random.Random(11)
    beech = g.material("Beech", 0xC99A63, roughness=0.45)
    leather = g.material("LoopLeather", 0x6B3F22, roughness=0.7)
    brass = g.material("Brass", 0xC9A14A, roughness=0.3, metallic=1.0)
    block = g.material("BlockRed", 0xC23B2E, roughness=0.35)
    straw = g.material("Straw", 0xE0C27A, roughness=0.8)
    tin = g.material("Tin", 0xA9B0B6, roughness=0.3, metallic=1.0)
    rubber = g.material("PanRubber", 0x2E2E30, roughness=0.8)
    fluff = g.material("SweptHair", 0xD9A441, roughness=0.9)

    root = g.empty("Broom")
    pivot = t.node("BroomPivot", (0, 0, 0), root)
    handle = t.lathe([(0.0, -0.03), (0.007, -0.03), (0.011, -0.022), (0.0105, -0.005), (0.012, 0.03), (0.0115, 0.08), (0.0135, 0.12), (0.0135, 0.14), (0.0, 0.14)], beech, axis="z", segments=28)
    hole = s.torus((0, 0, -0.022), 0.004, 0.0016, brass, axis="x", major_segments=16, minor_segments=6)
    loop = s.tube([(0, 0.004, -0.022), (0, -0.01, -0.04), (0, -0.028, -0.044), (0, -0.034, -0.03), (0, -0.004, -0.022)], 0.0017, leather, segments=6)
    ferrule = t.lathe([(0.0, 0.135), (0.0145, 0.135), (0.0155, 0.14), (0.0155, 0.152), (0.0, 0.152)], brass, axis="z", segments=28)
    t.piece("Handle", [handle, hole, loop, ferrule], (0, 0, 0), pivot)

    head = t.node("Head", tuple(HEAD), pivot)
    corners = [tilted((sx * (HEAD_WIDTH / 2 + 0.006), sy * 0.0125, sz * 0.02)) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    lo = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    body = s.box(tuple(HEAD), (HEAD_WIDTH + 0.012, 0.026, 0.042), block, bevel=0.006, segments=3, pitch=30)
    stripe = s.box(tuple(tilted((0, 0.0132, 0))), (HEAD_WIDTH + 0.004, 0.002, 0.012), brass, bevel=0.0006, pitch=30)
    t.piece("Block", [body, stripe], tuple(HEAD), head)
    root_line = tilted((0, -0.0125, 0))
    bristles = t.node("Bristles", tuple(root_line), head)
    for i in range(TUFTS):
        x = -HEAD_WIDTH / 2 + HEAD_WIDTH * i / (TUFTS - 1)
        splay = (i - (TUFTS - 1) / 2) / ((TUFTS - 1) / 2)
        base = tilted((x, -0.0125, 0))
        strands = []
        for k in range(16):
            offset = Vector((rng.uniform(-0.004, 0.004), 0, rng.uniform(-0.014, 0.014)))
            start = tilted((x + offset.x, -0.012, offset.z))
            length = 0.055 * rng.uniform(0.85, 1.05)
            direction = Vector((splay * 0.22 + rng.uniform(-0.06, 0.06), -1.0, rng.uniform(-0.12, 0.12))).normalized()
            direction = Vector((direction.x, direction.y * math.cos(TILT) - direction.z * math.sin(TILT), direction.y * math.sin(TILT) + direction.z * math.cos(TILT)))
            mid = start + direction * length * 0.5 + Vector((0, 0, -0.002))
            end = start + direction * length + Vector((rng.uniform(-0.002, 0.002), 0, -0.004))
            strands.append(s.tube([tuple(start), tuple(mid), tuple(end)], 0.0011, straw, segments=4))
        t.piece(f"Tuft{i}", strands, tuple(base), bristles)

    pan = t.node("Dustpan", tuple(PAN), root)
    p = PAN
    tray = t.loft([[tuple(p + Vector(q)) for q in ring] for ring in (
        [(-0.09, 0.0, -0.075), (0.09, 0.0, -0.075), (0.09, 0.0, 0.075), (-0.09, 0.0, 0.075)],
        [(-0.09, 0.004, -0.075), (0.09, 0.004, -0.075), (0.09, 0.004, 0.075), (-0.09, 0.004, 0.075)])], tin)
    back = s.box(tuple(p + Vector((0, 0.03, -0.075))), (0.184, 0.06, 0.005), tin, bevel=0.0015)
    # Tapered sides, tall at the back and low at the lip, each with a rolled top edge.
    sides = [s.extrude_profile([(-0.075, 0.0), (-0.075, 0.06), (0.075, 0.008), (0.075, 0.0)], 0.005, tin, axis="x", center=tuple(p + Vector((sx * 0.0915, 0, 0)))) for sx in (-1, 1)]
    rims = [s.tube([tuple(p + Vector((sx * 0.0915, 0.06, -0.075))), tuple(p + Vector((sx * 0.0915, 0.034, 0.0))), tuple(p + Vector((sx * 0.0915, 0.008, 0.075)))], 0.0028, tin, segments=10) for sx in (-1, 1)]
    rims.append(s.cylinder(tuple(p + Vector((0, 0.06, -0.075))), 0.0028, 0.185, tin, axis="x", segments=10))
    lip = s.box(tuple(p + Vector((0, -0.0015, 0.082))), (0.182, 0.003, 0.02), rubber, bevel=0.001, pitch=10)
    grip = s.tube([tuple(p + Vector(q)) for q in ((0, 0.03, -0.077), (0, 0.045, -0.11), (0, 0.06, -0.15), (0, 0.068, -0.18))], 0.009, block, segments=14)
    hang = s.torus(tuple(p + Vector((0, 0.068, -0.172))), 0.0045, 0.0018, brass, axis="x", major_segments=16, minor_segments=6)
    t.piece("Pan", [tray, back] + sides + rims + [lip, grip, hang], tuple(PAN), pan)
    # A fluffy mound one meter across, which the rig scales: lumpy, flat underneath.
    import bmesh
    import bpy
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=4, radius=0.5)
    for v in bm.verts:
        d = v.co.normalized()
        lump = 1.0 + 0.08 * math.sin(11 * d.x + 3) * math.sin(9 * d.y + 1) * math.sin(13 * d.z)
        v.co = v.co * lump
        if v.co.z < 0:
            v.co.z *= 0.15
    mound = t._finish("Mound", bm, fluff)
    mound.location = g.to_blender(tuple(p + Vector((0, 0.003, -0.02))))
    t.attach(mound, pan)
    t.node("ModelTip", tuple(p + Vector((0, 0.01, 0.08))), pan)
    t.export("Broom", root, HERE)
    if g.argument("preview"):
        mound.scale = (0.12, 0.1, 0.03)
        g.preview(g.argument("preview"), (0.15, 0.15, -0.25), (-0.12, -0.04, 0.17), vertical_fov_degrees=40.0)


build()
