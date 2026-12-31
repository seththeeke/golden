"""Builds the garbage bin model (docs/specs/25-art-pipeline.md section 4.3).

Run: blender -b --factory-startup --python art-source/garbagebin/build.py [-- --preview <png>]
Writes art-source/garbagebin/GarbageBin.blend and game/Assets/Art/Models/GarbageBin/GarbageBin.fbx.

Hierarchy, in Unity coordinates relative to the GarbageBin prefab root (base center):
  GarbageBin
    Body        the can: flared shell, panels, bands, rolled rim, two loop handles
    Liner       the black bag: lines the inside, folds over the rim, hangs outside
    LidHinge    empty at (0, 1.0, -0.3), the back edge GarbageBinFeedback rotates
      Lid       domed lid with a handle, origin at (0, 0.025, 0.3) from the hinge
Each object uses one material, because InteractableHighlight tints one color per renderer.
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402

BODY = 0x2E8B57
LINER = 0x1E1F24
SEGMENTS = 64
WALL_TOP = 0.962
RIM_CENTER = (0.298, 0.978)
RIM_RADIUS = 0.024
FLOOR = 0.035
LID_ORIGIN = (0.0, 1.025, 0.0)


def outer_radius(y, theta):
    """The can's outer wall radius at height `y` and angle `theta`."""
    base = 0.256 + 0.034 * (y / WALL_TOP)
    bands = 0.015 * (math.exp(-((y - 0.10) / 0.025) ** 2) + math.exp(-((y - 0.86) / 0.025) ** 2))
    panel_zone = max(0.0, min(1.0, (y - 0.16) / 0.04, (0.80 - y) / 0.04))
    panel = 0.011 * (0.5 + 0.5 * math.cos(12 * theta)) ** 0.6 * panel_zone
    return base + bands + panel


def body_profile(theta):
    """(radius, y) from the bottom center, up the outside, over the rim, down the inside."""
    pts = [(0.0, 0.0), (0.200, 0.0), (0.236, 0.003), (0.250, 0.014)]
    for i in range(0, 33):
        y = 0.03 + (WALL_TOP - 0.03) * i / 32
        pts.append((outer_radius(y, theta), y))
    cx, cy = RIM_CENTER
    for i in range(0, 17):
        a = math.radians(-95 + 285 * i / 16)
        pts.append((cx + RIM_RADIUS * math.cos(a), cy + RIM_RADIUS * math.sin(a)))
    for i in range(0, 9):
        t = i / 8
        y = 0.968 - (0.968 - FLOOR) * t
        pts.append((0.279 - 0.031 * t, y))
    pts.extend([(0.236, FLOOR - 0.001), (0.0, FLOOR)])
    return pts


def liner_profile(theta):
    """(radius, y) of the bag: inside floor, up the inner wall, over the rim, down the outside to the hem."""
    pts = [(0.0, FLOOR + 0.004), (0.232, FLOOR + 0.004)]
    for i in range(0, 13):
        t = i / 12
        y = FLOOR + 0.02 + (0.966 - FLOOR - 0.02) * t
        r = 0.244 + 0.031 * t - 0.004
        r += 0.003 * math.sin(7 * theta + 9 * t) * t
        pts.append((r, y))
    cx, cy = RIM_CENTER
    lift = RIM_RADIUS + 0.004
    for i in range(0, 13):
        a = math.radians(190 - 280 * i / 12)
        pts.append((cx + lift * math.cos(a), cy + lift * math.sin(a)))
    hem = 0.905 + 0.018 * math.sin(5 * theta) + 0.010 * math.sin(11 * theta + 1.3)
    for i in range(1, 9):
        t = i / 8
        y = 0.972 - (0.972 - hem) * t
        wall = outer_radius(y, theta) + 0.004
        pts.append((wall + 0.006 * (1 - t) + 0.004 * math.sin(13 * theta) * t, y))
    return pts


def lathe(name, profile, closed_axis_start, closed_axis_end, origin=(0.0, 0.0, 0.0)):
    """A surface of revolution about +Y from a profile that may vary with angle."""
    bm = bmesh.new()
    rings = []
    ox, oy, oz = origin
    for j in range(SEGMENTS):
        theta = 2 * math.pi * j / SEGMENTS
        ring = []
        for r, y in profile(theta):
            ring.append(bm.verts.new(g.to_blender((r * math.cos(theta) - ox, y - oy, r * math.sin(theta) - oz))))
        rings.append(ring)
    count = len(rings[0])
    for j in range(SEGMENTS):
        a, b = rings[j], rings[(j + 1) % SEGMENTS]
        for i in range(count - 1):
            if i == 0 and closed_axis_start:
                bm.faces.new((a[0], a[1], b[1]))
            elif i == count - 2 and closed_axis_end:
                bm.faces.new((a[i], a[i + 1], b[i]))
            else:
                bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = g.to_blender(origin)
    return obj


def torus(center, axis, major, minor, origin=(0.0, 0.0, 0.0)):
    """A torus mesh object in Unity coordinates around `axis`."""
    bm = bmesh.new()
    c = g.to_blender(Vector(center) - Vector(origin))
    up = g.to_blender(Vector(axis)).normalized()
    rot = up.to_track_quat("Z", "Y").to_matrix().to_4x4()
    major_segments, minor_segments = 32, 12
    verts = []
    for i in range(major_segments):
        u = 2 * math.pi * i / major_segments
        ring = []
        for k in range(minor_segments):
            v = 2 * math.pi * k / minor_segments
            p = Vector(((major + minor * math.cos(v)) * math.cos(u), (major + minor * math.cos(v)) * math.sin(u), minor * math.sin(v)))
            ring.append(bm.verts.new(Matrix.Translation(c) @ rot @ p))
        verts.append(ring)
    for i in range(major_segments):
        a, b = verts[i], verts[(i + 1) % major_segments]
        for k in range(minor_segments):
            k2 = (k + 1) % minor_segments
            bm.faces.new((a[k], a[k2], b[k2], b[k]))
    mesh = bpy.data.meshes.new("Torus")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Torus", mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = g.to_blender(origin)
    return obj


def lid_profile(theta):
    """(radius, y) of the lid in bin coordinates: dome, edge, lip, underside."""
    pts = []
    for i in range(0, 15):
        t = i / 14
        r = 0.30 * t
        pts.append((r, 1.088 - 0.052 * t ** 2))
    pts.extend([(0.318, 1.034), (0.330, 1.024), (0.334, 1.008), (0.333, 0.982), (0.327, 0.976),
                (0.321, 0.982), (0.321, 1.004), (0.29, 1.006), (0.0, 1.010)])
    return pts


def join(objects, name, mat):
    g.activate(objects[0])
    for o in objects[1:]:
        o.select_set(True)
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    obj.data.name = name
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    g.fix_normals(obj)
    g.shade_smooth(obj, 50.0)
    return obj


def build():
    g.reset_scene()
    body_mat = g.material("BinBody", BODY, roughness=0.55)
    liner_mat = g.material("BinLiner", LINER, roughness=0.3)
    root = g.empty("GarbageBin")
    shell = lathe("Shell", body_profile, True, True)
    handles = [torus((side * 0.296, 0.79, 0.0), (0, 1, 0), 0.062, 0.013) for side in (-1, 1)]
    for h in handles:
        h.scale = (1.0, 1.0, 1.0)
    body = join([shell, *handles], "Body", body_mat)
    body.parent = root

    bag = lathe("Liner", liner_profile, True, False)
    solid = bag.modifiers.new("Solid", "SOLIDIFY")
    solid.thickness = 0.003
    solid.offset = 0.0
    g.apply_modifiers(bag)
    liner = join([bag], "Liner", liner_mat)
    liner.parent = root

    hinge = g.empty("LidHinge", (0.0, 1.0, -0.3), root)
    dome = lathe("Lid", lid_profile, True, True, origin=LID_ORIGIN)
    grip = torus((0.0, 1.080, 0.0), (0, 0, 1), 0.060, 0.016, origin=LID_ORIGIN)
    grip.scale = (1.0, 1.0, 1.0)
    lid = join([dome, grip], "Lid", body_mat)
    lid.parent = hinge
    lid.matrix_parent_inverse = hinge.matrix_world.inverted()

    for obj in (body, liner, lid):
        print("PART", obj.name, "triangles", g.triangle_count(obj))
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "GarbageBin.blend"))
    print("FBX", g.export_fbx("GarbageBin", root))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.1, 1.45, -1.5), (0.0, 0.55, 0.0), 40.0)
        hinge.rotation_euler = (0.0, 0.0, 0.0)
        hinge.rotation_euler[0] = math.radians(-100)
        g.preview(shot.replace(".png", "_open.png"), (0.7, 1.9, -1.0), (0.0, 0.7, 0.0), 40.0)


build()
