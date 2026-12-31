"""Shape helpers for the house's furniture and fixtures (docs/specs/26-house-art.md section 3.2).

Every helper takes Unity coordinates (meters, +Y up, +Z forward) and returns a Blender mesh
object. `part` joins shapes into one object per material slot, and `model` parents parts to
an empty root and exports the FBX, so each model script states only its shapes.
"""

import math

import bmesh
import bpy
from mathutils import Matrix, Vector

import golden_blender as g


def _object(name, bm, mat):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    if mat is not None:
        mesh.materials.append(mat)
    return obj


def _matrix(center, size=(1, 1, 1), yaw=0.0, pitch=0.0, roll=0.0):
    """Unity center, size and Euler angles (degrees, applied Z, X, Y as Unity does) to a Blender matrix."""
    rot = (Matrix.Rotation(math.radians(-yaw), 4, "Z")
           @ Matrix.Rotation(math.radians(pitch), 4, "X")
           @ Matrix.Rotation(math.radians(roll), 4, "Y"))
    sx, sy, sz = size
    return Matrix.Translation(g.to_blender(center)) @ rot @ Matrix.Diagonal((sx, sz, sy, 1.0))


def box(center, size, mat=None, bevel=0.0, segments=2, yaw=0.0, pitch=0.0, roll=0.0, name="Box"):
    """A box of Unity `size` at `center`, with rounded edges of radius `bevel`."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0, matrix=_matrix(center, size, yaw, pitch, roll))
    obj = _object(name, bm, mat)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = "NONE"
        g.apply_modifiers(obj)
    return obj


def cylinder(center, radius, height, mat=None, axis="y", segments=32, radius_top=None, bevel=0.0, name="Cylinder", yaw=0.0, pitch=0.0, roll=0.0):
    """A cylinder (or cone with `radius_top`) along Unity `axis`, centered at `center`."""
    bm = bmesh.new()
    top = radius if radius_top is None else radius_top
    turn = {"y": (0.0, 0.0, 0.0), "x": (0.0, 0.0, 90.0), "z": (0.0, 90.0, 0.0)}[axis]
    m = _matrix(center, (1, 1, 1), yaw + turn[0], pitch + turn[1], roll + turn[2])
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segments, radius1=radius, radius2=top, depth=height, matrix=m)
    obj = _object(name, bm, mat)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = "ANGLE"
        g.apply_modifiers(obj)
    return obj


def sphere(center, radii, mat=None, detail=3, name="Sphere"):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1.0, matrix=_matrix(center, radii))
    return _object(name, bm, mat)


def torus(center, major, minor, mat=None, axis="y", major_segments=48, minor_segments=12, name="Torus", yaw=0.0, pitch=0.0):
    """A ring of `major` radius around Unity `axis`, with tube radius `minor`."""
    bm = bmesh.new()
    turn = {"y": (0.0, 0.0, 0.0), "x": (0.0, 0.0, 90.0), "z": (0.0, 90.0, 0.0)}[axis]
    m = _matrix(center, (1, 1, 1), yaw + turn[0], pitch + turn[1], turn[2])
    rings = []
    for i in range(major_segments):
        u = 2 * math.pi * i / major_segments
        ring = []
        for k in range(minor_segments):
            v = 2 * math.pi * k / minor_segments
            p = Vector(((major + minor * math.cos(v)) * math.cos(u), (major + minor * math.cos(v)) * math.sin(u), minor * math.sin(v)))
            ring.append(bm.verts.new(m @ p))
        rings.append(ring)
    for i in range(major_segments):
        a, b = rings[i], rings[(i + 1) % major_segments]
        for k in range(minor_segments):
            k2 = (k + 1) % minor_segments
            bm.faces.new((a[k], a[k2], b[k2], b[k]))
    return _object(name, bm, mat)


def tube(points, radius, mat=None, segments=10, name="Tube"):
    """A round tube through Unity `points`, capped at both ends."""
    bm = bmesh.new()
    pts = [g.to_blender(p) for p in points]
    rings = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        helper = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
        a = d.cross(helper).normalized()
        b = d.cross(a).normalized()
        rings.append([bm.verts.new(p + (a * math.cos(2 * math.pi * k / segments) + b * math.sin(2 * math.pi * k / segments)) * radius) for k in range(segments)])
    for i in range(len(rings) - 1):
        for k in range(segments):
            k2 = (k + 1) % segments
            bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    obj = _object(name, bm, mat)
    g.fix_normals(obj)
    return obj


def extrude_profile(profile, length, mat=None, name="Profile", axis="x", center=(0.0, 0.0, 0.0)):
    """A closed cross-section `profile` [(a, b), ...] swept `length` along Unity `axis`, centered on `center`.

    For axis x the profile is (z, y); for axis z it is (x, y).
    """
    bm = bmesh.new()
    cx, cy, cz = center
    ends = []
    for s in (-0.5, 0.5):
        ring = []
        for a, b in profile:
            if axis == "x":
                p = (cx + s * length, cy + b, cz + a)
            else:
                p = (cx + a, cy + b, cz + s * length)
            ring.append(bm.verts.new(g.to_blender(p)))
        ends.append(ring)
    n = len(profile)
    for k in range(n):
        k2 = (k + 1) % n
        bm.faces.new((ends[0][k], ends[0][k2], ends[1][k2], ends[1][k]))
    bm.faces.new(ends[0])
    bm.faces.new(list(reversed(ends[1])))
    obj = _object(name, bm, mat)
    g.fix_normals(obj)
    return obj


def lathe(profile, center=(0.0, 0.0, 0.0), mat=None, segments=48, name="Lathe"):
    """A surface of revolution about Unity +Y from an open profile [(radius, y), ...] from the axis back to the axis."""
    bm = bmesh.new()
    cx, cy, cz = center
    rings = []
    for j in range(segments):
        t = 2 * math.pi * j / segments
        rings.append([bm.verts.new(g.to_blender((cx + r * math.cos(t), cy + y, cz + r * math.sin(t)))) for r, y in profile])
    count = len(profile)
    for j in range(segments):
        a, b = rings[j], rings[(j + 1) % segments]
        for i in range(count - 1):
            bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    obj = _object(name, bm, mat)
    g.fix_normals(obj)
    return obj


def part(name, objects, smooth_angle=35.0):
    """Joins `objects` into one object named `name`, keeping each one's material, with smooth shading."""
    objects = [o for o in objects if o is not None]
    g.activate(objects[0])
    for o in objects[1:]:
        o.select_set(True)
    if len(objects) > 1:
        bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    obj.data.name = name
    g.fix_normals(obj)
    g.shade_smooth(obj, smooth_angle)
    return obj


def model(name, parts, folder=None, preview=None):
    """Parents `parts` to an empty root `name`, saves `<folder>/<name>.blend` and exports the FBX."""
    root = g.empty(name)
    for p in parts:
        p.parent = root
    tris = sum(g.triangle_count(p) for p in parts if p.type == "MESH")
    print("MODEL", name, "triangles", tris)
    if folder:
        g.save_blend(f"{folder}/{name}.blend")
    print("FBX", g.export_fbx(name, root))
    return root
