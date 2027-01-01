"""Helpers for the utensil models (docs/specs/27-tool-art.md).

Every point is Unity meters in the frame of HeldToolView's Model node (+Y up, +Z out of
the screen toward the target). A moving part is a `piece`: one mesh object, its origin
at its pivot, parented under the root or another piece so Unity sees the same
hierarchy the rig animates. `export` writes Assets/Art/Models/Tools/<Name>/<Name>.fbx.
"""

import math
import os

import bmesh
import bpy
from mathutils import Vector

import golden_blender as g
import golden_shapes as s

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS_DIR = os.path.join(g.MODELS_DIR, "Tools")


def _finish(name, bm, mat):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    if mat is not None:
        mesh.materials.append(mat)
    return obj


def frame(axis):
    """Two unit vectors perpendicular to Unity `axis` ("x", "y" or "z") and the axis itself."""
    return {"x": (Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0))),
            "y": (Vector((1, 0, 0)), Vector((0, 0, 1)), Vector((0, 1, 0))),
            "z": (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))}[axis]


def lathe(profile, mat, axis="z", center=(0, 0, 0), segments=40, name="Lathe", closed=False):
    """A profile [(radius, along), ...] turned about a Unity axis through `center`; open profiles end on the axis."""
    u, v, w = frame(axis)
    c = Vector(center)
    bm = bmesh.new()
    rings = []
    for k in range(segments):
        a = 2 * math.pi * k / segments
        d = u * math.cos(a) + v * math.sin(a)
        rings.append([bm.verts.new(g.to_blender(c + d * r + w * t)) for r, t in profile])
    n = len(profile)
    for k in range(segments):
        ra, rb = rings[k], rings[(k + 1) % segments]
        for i in range(n if closed else n - 1):
            i2 = (i + 1) % n
            if (ra[i].co - ra[i2].co).length < 1e-9 and (rb[i].co - rb[i2].co).length < 1e-9:
                continue
            bm.faces.new((ra[i], ra[i2], rb[i2], rb[i]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-7)
    return _finish(name, bm, mat)


def loft(rings, mat, cap=True, closed=True, name="Loft"):
    """A surface through rings of Unity points, all the same length."""
    bm = bmesh.new()
    verts = [[bm.verts.new(g.to_blender(Vector(p))) for p in ring] for ring in rings]
    n = len(rings[0])
    for a, b in zip(verts, verts[1:]):
        for k in range(n if closed else n - 1):
            k2 = (k + 1) % n
            bm.faces.new((a[k], a[k2], b[k2], b[k]))
    if cap:
        bm.faces.new(verts[0])
        bm.faces.new(list(reversed(verts[-1])))
    return _finish(name, bm, mat)


def polygon(n, radius, center, axis="z", phase=0.0, corner=0.0):
    """A ring of `n` points around a Unity axis; `corner` > 0 rounds each corner with that many extra points' worth of radius."""
    u, v, _ = frame(axis)
    c = Vector(center)
    points = []
    for k in range(n):
        a = phase + 2 * math.pi * k / n
        points.append(c + (u * math.cos(a) + v * math.sin(a)) * radius)
    return points


def rounded_rect(half_u, half_v, radius, center, axis="z", steps=6):
    """A rounded rectangle around a Unity axis: half sizes along the frame's u and v, corner `radius`."""
    u, v, _ = frame(axis)
    c = Vector(center)
    points = []
    for cu, cv, a0 in ((1, 1, 0.0), (-1, 1, 90.0), (-1, -1, 180.0), (1, -1, 270.0)):
        oc = c + u * (cu * (half_u - radius)) + v * (cv * (half_v - radius))
        for i in range(steps + 1):
            a = math.radians(a0 + 90.0 * i / steps)
            points.append(oc + (u * math.cos(a) + v * math.sin(a)) * radius)
    return points


def helix(center, radius, wire, length, turns, mat, axis="y", segments=10, name="Helix", steps_per_turn=24):
    """A wire wound `turns` times around a Unity axis over `length`, as a tube."""
    u, v, w = frame(axis)
    c = Vector(center)
    points = []
    count = max(8, int(turns * steps_per_turn))
    for i in range(count + 1):
        t = i / count
        a = 2 * math.pi * turns * t
        points.append(tuple(c + (u * math.cos(a) + v * math.sin(a)) * radius + w * (length * (t - 0.5))))
    return s.tube(points, wire, mat, segments=segments, name=name)


def piece(name, objects, pivot=(0, 0, 0), parent=None, smooth=40.0):
    """Joins `objects` into one mesh named `name` with its origin at the Unity `pivot`, under `parent`."""
    obj = s.part(name, objects, smooth)
    offset = g.to_blender(pivot)
    for vtx in obj.data.vertices:
        vtx.co -= offset
    obj.data.update()
    obj.location = offset
    attach(obj, parent)
    return obj


def node(name, position, parent=None):
    """An empty pivot at a Unity world position under `parent`."""
    obj = g.empty(name, position)
    attach(obj, parent)
    return obj


SEPARATOR = "__"


def attach(obj, parent):
    """Places `obj` under `parent` in the exported hierarchy, keeping its world position.

    Blender's FBX export turns every grandchild of the root 90 degrees when it bakes the axis
    change, so every object is exported as a direct child of the root, named with its path
    (`Drum__Roll`); ToolRig.Nest rebuilds the nesting in Unity.
    """
    if parent is None:
        return
    if parent.parent is None:
        obj["path"] = obj.name
        root = parent
    else:
        obj["path"] = parent["path"] + SEPARATOR + obj.name
        root = parent
        while root.parent is not None:
            root = root.parent
        obj.name = obj["path"]
        if obj.type == "MESH":
            obj.data.name = obj["path"]
    bpy.context.view_layer.update()
    world = obj.matrix_world.copy()
    obj.parent = root
    obj.matrix_world = world
    bpy.context.view_layer.update()


def export(name, root, folder=None, preview=None, eye=(0.25, 0.12, -0.25), target=(0, 0.03, 0.12)):
    """Saves art-source/tools/<folder>/<Name>.blend and writes Assets/Art/Models/Tools/<Name>/<Name>.fbx."""
    bpy.context.view_layer.update()
    tris = sum(g.triangle_count(o) for o in root.children_recursive if o.type == "MESH")
    print("MODEL", name, "triangles", tris)
    if folder:
        g.save_blend(os.path.join(folder, name + ".blend"))
    print("FBX", g.export_fbx(name, root, folder=os.path.join(TOOLS_DIR, name)))
    if preview:
        g.preview(preview, eye, target, vertical_fov_degrees=40.0)
