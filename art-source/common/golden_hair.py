"""Cartoon hair locks and piles for the hair pile models (docs/specs/22-art-pipeline.md section 4.4).

A pile model is normalized: its footprint radius is 1 and it sits on y = 0, centered on
the origin. HairPileVisual scales it evenly to the zone it shows. A lock is a flattened,
tapered tube that follows a curve and curls at its tip; a body is a soft dome under the
locks, in a darker shade, so gaps between locks read as depth.
"""

import math
import random

import bmesh
import bpy
from mathutils import Vector

import golden_blender as g

BASE = 0xD9A441
SHADE = 0xC08A36
LIGHT = 0xF2C96A
LOCK_RINGS = 7
LOCK_SIDES = 6


class PileSpec:
    """The parameters of one pile model."""

    def __init__(self, name, seed, height, locks, lock_length, lock_width, body, lobes, strays, lie):
        self.name = name
        self.seed = seed
        self.height = height
        self.locks = locks
        self.lock_length = lock_length
        self.lock_width = lock_width
        self.body = body
        self.lobes = lobes
        self.strays = strays
        self.lie = lie


def surface(spec, r, theta):
    """Height of the pile's body at polar (r, theta), for r from 0 to 1."""
    if r >= 1.0:
        return 0.0
    lobes = 1.0
    for k, (angle, offset, amount) in enumerate(spec.lobes):
        lobes += amount * math.exp(-((r - offset) / 0.35) ** 2) * (0.5 + 0.5 * math.cos(theta - angle))
    return spec.height * (1.0 - r * r) ** 0.85 * lobes


def normal_at(spec, r, theta):
    e = 0.01
    p = point(spec, r, theta)
    pr = point(spec, min(r + e, 0.999), theta)
    pt = point(spec, r, theta + e)
    n = (pt - p).cross(pr - p)
    if n.y < 0:
        n = -n
    return n.normalized() if n.length > 1e-9 else Vector((0, 1, 0))


def point(spec, r, theta):
    return Vector((r * math.cos(theta), surface(spec, r, theta), r * math.sin(theta)))


def body_mesh(spec, mat):
    """The dome under the locks, 0.9 of the footprint, closed at the floor."""
    bm = bmesh.new()
    rings, segments = 14, 40
    top = bm.verts.new(g.to_blender(point(spec, 0.0, 0.0) * Vector((1, 0.97, 1))))
    grid = []
    for i in range(1, rings + 1):
        r = 0.9 * i / rings
        row = []
        for j in range(segments):
            theta = 2 * math.pi * j / segments
            p = point(spec, r, theta)
            p.y = max(0.0, p.y * 0.97 - (0.02 * spec.height if i == rings else 0.0))
            row.append(bm.verts.new(g.to_blender(p)))
        grid.append(row)
    for j in range(segments):
        j2 = (j + 1) % segments
        bm.faces.new((top, grid[0][j2], grid[0][j]))
        for i in range(rings - 1):
            bm.faces.new((grid[i][j], grid[i][j2], grid[i + 1][j2], grid[i + 1][j]))
    bm.faces.new([grid[-1][j] for j in range(segments)])
    mesh = bpy.data.meshes.new("Body")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Body", mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def lock(bm, rng, spec, start, direction, normal, length, width, material_index, mats_out):
    """One lock: a flat ribbon, narrow at its root, widest a third along, pointed at its tip.

    On a pile with a body, each ring is pulled back onto the body's surface, so locks drape
    over it like combed fur; without a body they lie on the floor.
    """
    curl = rng.uniform(0.5, 1.3) * rng.choice((-1, 1))
    rise = rng.uniform(0.0, 0.5)
    clearance = width * 0.30
    rings = []
    d = direction.normalized()
    p = start.copy()
    n = normal.normalized()
    step = length / (LOCK_RINGS - 1)
    for i in range(LOCK_RINGS):
        t = i / (LOCK_RINGS - 1)
        w = width * max(0.05, math.sin(math.pi * (0.18 + 0.82 * t)) ** 0.9 * (1.0 - 0.35 * t))
        thick = w * 0.34
        s_axis = d.cross(n).normalized()
        n_axis = s_axis.cross(d).normalized()
        ring = []
        for k in range(LOCK_SIDES):
            a = 2 * math.pi * k / LOCK_SIDES
            q = p + s_axis * (math.cos(a) * w) + n_axis * (math.sin(a) * thick)
            ring.append(bm.verts.new(g.to_blender(q)))
        rings.append(ring)
        side = d.cross(n).normalized()
        d = (d + side * (curl * t * 1.4 / (LOCK_RINGS - 1))).normalized()
        p = p + d * step
        r = math.hypot(p.x, p.z)
        theta = math.atan2(p.z, p.x)
        if spec.body and r < 0.99:
            floor = surface(spec, r, theta)
            n = normal_at(spec, r, theta)
        else:
            floor = 0.0
            n = Vector((0, 1, 0))
        p.y = floor + clearance + rise * width * math.sin(math.pi * t)
        d = (d - d.project(n)).normalized() if (d - d.project(n)).length > 1e-6 else d
    tip = bm.verts.new(g.to_blender(p))
    root_center = bm.verts.new(g.to_blender(start - direction.normalized() * width * 0.1))
    for i in range(LOCK_RINGS - 1):
        for k in range(LOCK_SIDES):
            k2 = (k + 1) % LOCK_SIDES
            bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
            mats_out.append(material_index)
    for k in range(LOCK_SIDES):
        k2 = (k + 1) % LOCK_SIDES
        bm.faces.new((rings[-1][k], rings[-1][k2], tip))
        mats_out.append(material_index)
        bm.faces.new((rings[0][k2], rings[0][k], root_center))
        mats_out.append(material_index)


def build_pile(spec):
    """Builds `spec` as one object named after it, under an empty root of the same name."""
    rng = random.Random(spec.seed)
    base = g.material("HairBase", BASE, roughness=0.75)
    shade = g.material("HairShade", SHADE, roughness=0.8)
    light = g.material("HairLight", LIGHT, roughness=0.7)
    root = g.empty(spec.name)
    bm = bmesh.new()
    face_mats = []
    for _ in range(spec.locks):
        r = 0.95 * math.sqrt(rng.random()) * (0.78 if spec.body else 1.0)
        theta = rng.uniform(0, 2 * math.pi)
        start = point(spec, r, theta) if spec.body else Vector((r * math.cos(theta), 0.0, r * math.sin(theta)))
        normal = normal_at(spec, r, theta) if spec.body else Vector((0, 1, 0))
        outward = Vector((math.cos(theta), 0, math.sin(theta)))
        swirl = Vector((-math.sin(theta), 0, math.cos(theta))) * rng.uniform(-1.2, 1.2)
        tangent = (outward * (0.6 + spec.lie) + swirl)
        tangent = (tangent - tangent.project(normal)).normalized()
        start = start + normal * (spec.lock_width * 0.3)
        height_fraction = start.y / max(spec.height, 1e-6) if spec.body else 0.5
        roll = rng.random()
        index = 2 if roll < 0.12 + 0.25 * height_fraction else (1 if roll > 0.9 - 0.1 * (1 - height_fraction) else 0)
        length = spec.lock_length * rng.uniform(0.75, 1.25)
        lock(bm, rng, spec, start, tangent, normal, length, spec.lock_width * rng.uniform(0.8, 1.2), index, face_mats)
    for _ in range(spec.strays):
        r = rng.uniform(0.85, 1.05)
        theta = rng.uniform(0, 2 * math.pi)
        start = Vector((r * math.cos(theta), spec.lock_width * 0.2, r * math.sin(theta)))
        tangent = Vector((-math.sin(theta), 0, math.cos(theta))) * rng.choice((-1, 1)) + Vector((math.cos(theta), 0, math.sin(theta))) * 0.3
        lock(bm, rng, spec, start, tangent.normalized(), Vector((0, 1, 0)), spec.lock_length * 0.7, spec.lock_width * 0.8, 0, face_mats)
    mesh = bpy.data.meshes.new(spec.name + "Locks")
    bm.to_mesh(mesh)
    bm.free()
    for mat in (base, shade, light):
        mesh.materials.append(mat)
    for poly, index in zip(mesh.polygons, face_mats):
        poly.material_index = index
    locks = bpy.data.objects.new("Pile", mesh)
    bpy.context.scene.collection.objects.link(locks)
    parts = [locks]
    if spec.body:
        body = body_mesh(spec, shade)
        parts.append(body)
    g.activate(parts[0])
    for p in parts[1:]:
        p.select_set(True)
    if len(parts) > 1:
        bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = "Pile"
    obj.data.name = spec.name + "Pile"
    g.fix_normals(obj)
    g.shade_smooth(obj, 180.0)
    obj.parent = root
    print("PILE", spec.name, "triangles", g.triangle_count(obj))
    return root
