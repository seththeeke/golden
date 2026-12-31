"""Fluffy cartoon hair piles for the hair pile models (docs/specs/22-art-pipeline.md section 4.4).

A pile model is normalized: its footprint radius is 1 and it sits on y = 0, centered on the
origin. HairPileVisual scales it evenly to the zone it shows. A pile is a puffy body (round
puffs fused by a voxel remesh) with crossed tuft cards growing out of it. The cards use the
`HairTuftCard` texture, whose alpha cuts the strands, so the silhouette is soft and light
passes through. Each vertex carries color R = baked occlusion (1 open, 0 buried) and
G = thinness (1 lets light through), read by the `Golden/CartoonFur` shader.
"""

import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import golden_blender as g

BODY = 0x9A6526
FUR = 0xD9A441
FUR_LIGHT = 0xF2C96A
AO_RAYS = 20
AO_DISTANCE = 0.35
TUFT_TEXTURE = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "HairTuftCard.png")


class PileSpec:
    """The parameters of one pile model."""

    def __init__(self, name, seed, height, puffs, puff_radius, tufts, tuft_length, tuft_width, strays, droop, lobes, body_triangles):
        self.name = name
        self.seed = seed
        self.height = height
        self.puffs = puffs
        self.puff_radius = puff_radius
        self.tufts = tufts
        self.tuft_length = tuft_length
        self.tuft_width = tuft_width
        self.strays = strays
        self.droop = droop
        self.lobes = lobes
        self.body_triangles = body_triangles


def surface(spec, r, theta):
    """Height of the pile's rough shape at polar (r, theta), for r from 0 to 1."""
    if r >= 1.0:
        return 0.0
    lobes = 1.0
    for angle, offset, amount in spec.lobes:
        lobes += amount * math.exp(-((r - offset) / 0.35) ** 2) * (0.5 + 0.5 * math.cos(theta - angle))
    return spec.height * (1.0 - r * r) ** 0.85 * lobes


def unity(v):
    """The Unity point of a Blender point."""
    return Vector((-v.x, v.z, -v.y))


def blender_dir(v):
    """The Blender direction of a Unity direction."""
    return Vector((-v.x, -v.z, v.y))


def fur_material(name, rgb, textured):
    """A material named for its Unity counterpart; previews show baked occlusion and the tuft alpha."""
    mat = g.material(name, rgb, roughness=0.8)
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    attr = nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Fur"
    sep = nodes.new("ShaderNodeSeparateColor")
    links.new(attr.outputs["Color"], sep.inputs["Color"])
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    mix.inputs[6].default_value = bsdf.inputs["Base Color"].default_value
    links.new(sep.outputs["Red"], mix.inputs[7])
    links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    if textured and os.path.exists(TUFT_TEXTURE):
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(TUFT_TEXTURE, check_existing=True)
        links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        mat.surface_render_method = "DITHERED"
    return mat


def puff_body(spec, rng):
    """Round puffs over the rough shape, fused, smoothed, flattened at the floor and decimated."""
    bm = bmesh.new()
    centers = []
    for _ in range(spec.puffs):
        r = 0.85 * math.sqrt(rng.random())
        theta = rng.uniform(0, 2 * math.pi)
        radius = spec.puff_radius * rng.uniform(0.75, 1.2) * (1.0 - 0.3 * r)
        h = surface(spec, r, theta)
        centers.append((Vector((r * math.cos(theta), max(radius * 0.3, h - radius * 0.6), r * math.sin(theta))), radius))
    mounded = spec.height >= 0.2
    ring = max(6, spec.puffs // 3) if mounded else 0
    for k in range(ring):
        theta = 2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / ring
        radius = spec.puff_radius * rng.uniform(0.7, 1.0)
        r = 1.0 - radius * 0.9
        centers.append((Vector((r * math.cos(theta), radius * 0.45, r * math.sin(theta))), radius))
    for c, radius in centers:
        m = Matrix.Translation(g.to_blender(c)) @ Matrix.Diagonal((radius, radius, radius * 0.92, 1.0))
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0, matrix=m)
    if mounded:
        core = Matrix.Diagonal((0.86, 0.86, spec.height * 0.82, 1.0))
        bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1.0, matrix=core)
    mesh = bpy.data.meshes.new("Body")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Body", mesh)
    bpy.context.scene.collection.objects.link(obj)
    remesh = obj.modifiers.new("Remesh", "REMESH")
    remesh.mode = "VOXEL"
    remesh.voxel_size = spec.puff_radius * 0.10
    smooth = obj.modifiers.new("Smooth", "SMOOTH")
    smooth.factor = 0.6
    smooth.iterations = 8
    g.apply_modifiers(obj)
    for v in obj.data.vertices:
        if v.co.z < 0.0:
            v.co.z = 0.0
    obj.data.update()
    dec = obj.modifiers.new("Decimate", "DECIMATE")
    dec.ratio = min(1.0, spec.body_triangles / max(1, g.triangle_count(obj)))
    g.apply_modifiers(obj)
    g.fix_normals(obj)
    return obj


def tuft_card(bm, uv_layer, root, direction, normal, length, width, droop, roll, records):
    """Two crossed strips from `root` along `direction`, drooping, with u across and v from root to tip."""
    d = direction.normalized()
    helper = Vector((0, 1, 0)) if abs(d.y) < 0.9 else Vector((1, 0, 0))
    side_a = d.cross(helper).normalized()
    side_a = (side_a * math.cos(roll) + d.cross(side_a) * math.sin(roll)).normalized()
    side_b = d.cross(side_a).normalized()
    rows = 3
    for side in (side_a, side_b):
        verts = []
        for i in range(rows):
            t = i / (rows - 1)
            p = root + d * (length * t) + Vector((0, -1, 0)) * (droop * length * t * t)
            w = width * (0.55 + 0.45 * t)
            for s in (-1, 1):
                v = bm.verts.new(g.to_blender(p + side * (s * w * 0.5)))
                verts.append((v, (0.5 + 0.5 * s, t), t))
        for i in range(rows - 1):
            a0, a1 = verts[2 * i], verts[2 * i + 1]
            b0, b1 = verts[2 * i + 2], verts[2 * i + 3]
            face = bm.faces.new((a0[0], a1[0], b1[0], b0[0]))
            for loop, src in zip(face.loops, (a0, a1, b1, b0)):
                loop[uv_layer].uv = src[1]
            records["faces"].append(face)
        for v, _, t in verts:
            records["tip"][v] = t
            records["normal"][v] = normal


def bake_occlusion(bm, normals):
    """Per vertex, the open fraction of a hemisphere of rays against the pile and the floor."""
    occluder = BVHTree.FromBMesh(bm)
    directions = []
    for k in range(AO_RAYS):
        z = (k + 0.5) / AO_RAYS
        phi = k * 2.399963
        rr = math.sqrt(1 - z * z)
        directions.append((rr * math.cos(phi), rr * math.sin(phi), z))
    result = {}
    for v in bm.verts:
        n = normals[v]
        helper = Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((1, 0, 0))
        tx = n.cross(helper).normalized()
        ty = n.cross(tx).normalized()
        origin = unity(v.co) + n * 0.01
        blocked = 0
        for dx, dy, dz in directions:
            ray = (tx * dx + ty * dy + n * dz).normalized()
            if ray.y < -1e-4 and origin.y / -ray.y < AO_DISTANCE:
                blocked += 1
                continue
            if occluder.ray_cast(g.to_blender(origin), blender_dir(ray), AO_DISTANCE)[0] is not None:
                blocked += 1
        result[v] = 1.0 - 0.9 * blocked / AO_RAYS
    return result


def build_pile(spec):
    """Builds `spec` as one mesh `Pile` under an empty root named after the model."""
    rng = random.Random(spec.seed)
    body_mat = fur_material("HairBody", BODY, False)
    fur_mat = fur_material("HairFur", FUR, True)
    light_mat = fur_material("HairFurLight", FUR_LIGHT, True)
    root = g.empty(spec.name)
    body = puff_body(spec, rng)

    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.normal_update()
    inset = spec.tuft_length * 0.3
    for v in bm.verts:
        v.co -= v.normal * inset
        if v.co.z < 0.0:
            v.co.z = 0.0
    bm.normal_update()
    body_verts = set(bm.verts)
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.material_index = 0
        for loop in f.loops:
            loop[uv_layer].uv = (0.5, 0.5)
    records = {"faces": [], "tip": {}, "normal": {}}
    light_faces = set()

    faces = [f for f in bm.faces if unity(f.normal).y > -0.6 and unity(f.calc_center_median()).y > 0.005]
    areas = [f.calc_area() for f in faces]
    for _ in range(spec.tufts):
        f = rng.choices(faces, weights=areas)[0]
        a, b, c = (unity(v.co) for v in f.verts[:3])
        u1, u2 = rng.random(), rng.random()
        if u1 + u2 > 1.0:
            u1, u2 = 1.0 - u1, 1.0 - u2
        p = a + (b - a) * u1 + (c - a) * u2
        n = unity(f.normal).normalized()
        theta = math.atan2(p.z, p.x)
        outward = Vector((math.cos(theta), 0.0, math.sin(theta)))
        jitter = Vector((rng.uniform(-1, 1), rng.uniform(-0.3, 1), rng.uniform(-1, 1))) * 0.35
        d = (n + outward * 0.25 + Vector((0, 0.2, 0)) + jitter).normalized()
        outer = rng.random() < 0.4
        length = spec.tuft_length * rng.uniform(0.75, 1.25) * (1.25 if outer else 0.85)
        lift = inset * (0.9 if outer else 0.2)
        before = len(records["faces"])
        radial = (p - Vector((0, spec.height * 0.35, 0))).normalized()
        tuft_card(bm, uv_layer, p + n * lift - d * (length * 0.1), d, (n + radial).normalized(), length,
                  spec.tuft_width * rng.uniform(0.8, 1.2) * (1.1 if outer else 0.9), spec.droop, rng.uniform(0, math.pi), records)
        if rng.random() < 0.18 + 0.35 * p.y / max(spec.height, 1e-6):
            light_faces.update(records["faces"][before:])
    for _ in range(spec.strays):
        r = rng.uniform(0.9, 1.08)
        theta = rng.uniform(0, 2 * math.pi)
        p = Vector((r * math.cos(theta), 0.004, r * math.sin(theta)))
        d = (Vector((math.cos(theta), 0.0, math.sin(theta))) * 0.6
             + Vector((-math.sin(theta), 0, math.cos(theta))) * rng.uniform(-0.6, 0.6) + Vector((0, 0.35, 0))).normalized()
        tuft_card(bm, uv_layer, p, d, Vector((0, 1, 0)), spec.tuft_length * 0.7, spec.tuft_width * 0.8,
                  spec.droop * 0.5, rng.uniform(0, math.pi), records)
    for f in records["faces"]:
        f.material_index = 2 if f in light_faces else 1

    bm.normal_update()
    normals = {v: records["normal"].get(v) or unity(v.normal).normalized() for v in bm.verts}
    occlusion = bake_occlusion(bm, normals)
    color_layer = bm.loops.layers.float_color.new("Fur")
    for f in bm.faces:
        for loop in f.loops:
            v = loop.vert
            thin = 0.15 if v in body_verts else 0.45 + 0.55 * records["tip"].get(v, 0.0)
            loop[color_layer] = (occlusion[v], thin, 0.0, 1.0)

    mesh = bpy.data.meshes.new(spec.name + "Pile")
    bm.to_mesh(mesh)
    custom = [blender_dir(normals[v]).normalized() for v in bm.verts]
    bm.free()
    for mat in (body_mat, fur_mat, light_mat):
        mesh.materials.append(mat)
    mesh.color_attributes.active_color = mesh.color_attributes["Fur"]
    obj = bpy.data.objects.new("Pile", mesh)
    bpy.context.scene.collection.objects.link(obj)
    mesh.normals_split_custom_set_from_vertices(custom)
    bpy.data.objects.remove(body)
    obj.parent = root
    print("PILE", spec.name, "triangles", g.triangle_count(obj))
    return root
