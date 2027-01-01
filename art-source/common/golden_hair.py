"""Fluffy cartoon hair piles for the hair pile models (docs/specs/25-art-pipeline.md section 4.4).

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

BODY = 0x6E4518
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
    inset = spec.tuft_length * 0.5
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


# ---------------------------------------------------------------- clumped hair balls

CORE = 0xA0692C
WISP_TEXTURE = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "HairWispCard.png")


class ClumpSpec:
    """The parameters of one pile model built from stacked hair balls."""

    def __init__(self, name, seed, height, balls, ball_radius, cards, flyaways, strays):
        self.name = name
        self.seed = seed
        self.height = height
        self.balls = balls
        self.ball_radius = ball_radius
        self.cards = cards
        self.flyaways = flyaways
        self.strays = strays


def dome(spec, r):
    """The pile's outline height at radius `r` of its unit footprint."""
    return spec.height * max(0.0, 1.0 - r * r) ** 0.7


def stack_balls(spec, rng):
    """Drops balls onto the floor and each other inside the dome, lowest first.

    Each ball is (center, radius, squash); squash flattens a ball under the weight above it.
    """
    placed = []
    tries = 0
    while len(placed) < spec.balls and tries < spec.balls * 60:
        tries += 1
        r = 0.88 * math.sqrt(rng.random())
        theta = rng.uniform(0, 2 * math.pi)
        x, z = r * math.cos(theta), r * math.sin(theta)
        radius = spec.ball_radius * rng.uniform(0.7, 1.25) * (1.0 - 0.25 * r)
        y = radius * 0.7
        for c, cr, _ in placed:
            reach = (cr + radius) * 0.72
            dxz = math.hypot(c.x - x, c.z - z)
            if dxz < reach:
                y = max(y, c.y + math.sqrt(reach * reach - dxz * dxz))
        if y + radius * 0.5 > dome(spec, r) + radius * 0.6 and placed:
            continue
        placed.append((Vector((x, y, z)), radius, 1.0))
    top = max(c.y for c, _, _ in placed)
    result = []
    for c, radius, _ in placed:
        h = c.y / max(top, 1e-6)
        result.append((c, radius, 0.62 + 0.38 * h, h))
    return sorted(result, key=lambda b: b[0].y)


def random_unit(rng):
    z = rng.uniform(-1, 1)
    a = rng.uniform(0, 2 * math.pi)
    s = math.sqrt(1 - z * z)
    return Vector((s * math.cos(a), z, s * math.sin(a)))


def wisp_card(bm, uv_layer, center, normal_axis, size, stretch, records, ball_center, h, sway_tip=None):
    """One square card of the wisp texture through `center`, facing `normal_axis`, as a 2 by 2 grid."""
    n = normal_axis.normalized()
    helper = Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((1, 0, 0))
    a = n.cross(helper).normalized()
    b = n.cross(a).normalized()
    grid = []
    for i in range(3):
        row = []
        for j in range(3):
            u, v = j / 2, i / 2
            p = center + a * ((u - 0.5) * size * stretch) + b * ((v - 0.5) * size)
            vert = bm.verts.new(g.to_blender(p))
            records["ball"][vert] = (ball_center, h, size)
            if sway_tip is not None:
                records["sway"][vert] = sway_tip * v
            row.append((vert, (u, v)))
        grid.append(row)
    for i in range(2):
        for j in range(2):
            quad = (grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j])
            face = bm.faces.new([q[0] for q in quad])
            for loop, q in zip(face.loops, quad):
                loop[uv_layer].uv = q[1]
            records["faces"].append(face)
    return records["faces"][-4:]


def build_clump_pile(spec):
    """Builds `spec` as one mesh `Pile` of stacked hair balls under an empty root named after the model.

    Materials: `HairBody` (the matted cores of the lower balls), `HairFur` and `HairFurLight`
    (wisp cards). Vertex color R is occlusion, G thinness and B wind sway, all from a vertex's
    height in the pile and its distance from its ball's center.
    """
    rng = random.Random(spec.seed)
    body_mat = fur_material("HairBody", CORE, False)
    fur_mat = fur_material("HairFur", FUR, True)
    light_mat = fur_material("HairFurLight", FUR_LIGHT, True)
    for mat in (fur_mat, light_mat):
        tex = next((n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE"), None)
        if tex is not None and os.path.exists(WISP_TEXTURE):
            tex.image = bpy.data.images.load(WISP_TEXTURE, check_existing=True)
    root = g.empty(spec.name)
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    records = {"faces": [], "ball": {}, "sway": {}}
    core_faces, light_faces = [], set()
    balls = stack_balls(spec, rng)
    top = max(c.y + r for c, r, _, _ in balls)

    for center, radius, squash, h in balls:
        # A dense matted core under the lower two thirds of the pile, so stacks read as thick.
        if h < 0.6:
            core = radius * 0.48
            m = (Matrix.Translation(g.to_blender(center))
                 @ Matrix.Diagonal((core, core, core * squash, 1.0)))
            before = set(bm.faces)
            bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0, matrix=m)
            for f in bm.faces:
                if f not in before:
                    core_faces.append(f)
                    for loop in f.loops:
                        loop[uv_layer].uv = (0.5, 0.5)
                    for v in f.verts:
                        records["ball"][v] = (center, h, radius * 2)
        # Wisp cards: many small ones packed tight low down, fewer and larger ones loose up top.
        count = max(5, round(spec.cards * 1.4 * (1.35 - 0.6 * h)))
        size = radius * 2.0 * (0.8 + 0.4 * h)
        light = rng.random() < 0.15 + 0.6 * h
        for _ in range(count):
            offset = random_unit(rng) * radius * rng.uniform(0.15, 0.5)
            offset.y *= squash
            axis = random_unit(rng)
            faces = wisp_card(bm, uv_layer, center + offset, axis, size * rng.uniform(0.85, 1.15), 1.0, records, center, h)
            if light:
                light_faces.update(faces)
    # Flyaway wisps: small loose clumps lifting off the top balls, free to blow away.
    tops = [b for b in balls if b[3] > 0.6] or balls[-3:]
    for k in range(spec.flyaways):
        center, radius, _, h = tops[k % len(tops)]
        out = (random_unit(rng) + Vector((0, 1.6, 0))).normalized()
        lift = center + out * radius * rng.uniform(0.9, 1.5)
        size = radius * rng.uniform(0.7, 1.1)
        for _ in range(3):
            faces = wisp_card(bm, uv_layer, lift + random_unit(rng) * size * 0.1, random_unit(rng), size,
                              1.0, records, lift, 1.0, sway_tip=None)
            light_faces.update(faces)
            for f in faces:
                for v in f.verts:
                    records["sway"][v] = 1.0
    # Strays: small loose balls on the floor around the rim.
    for _ in range(spec.strays):
        r = rng.uniform(0.95, 1.12)
        theta = rng.uniform(0, 2 * math.pi)
        radius = spec.ball_radius * rng.uniform(0.3, 0.5)
        center = Vector((r * math.cos(theta), radius * 0.8, r * math.sin(theta)))
        for _ in range(max(3, spec.cards // 3)):
            faces = wisp_card(bm, uv_layer, center + random_unit(rng) * radius * 0.2, random_unit(rng),
                              radius * 2.2, 1.0, records, center, 0.8)
            light_faces.update(faces)

    for f in core_faces:
        f.material_index = 0
    for f in records["faces"]:
        f.material_index = 2 if f in light_faces else 1

    bm.normal_update()
    pile_center = Vector((0, spec.height * 0.3, 0))
    normals, colors = {}, {}
    for v in bm.verts:
        p = unity(v.co)
        ball_center, h, size = records["ball"].get(v, (pile_center, 0.5, 1.0))
        from_ball = p - ball_center
        outer = min(1.0, from_ball.length / max(size * 0.5, 1e-6))
        from_pile = (p - pile_center).normalized()
        normals[v] = (from_pile * 0.6 + from_ball.normalized() * 0.4).normalized() if from_ball.length > 1e-6 else from_pile
        height = max(0.0, min(1.0, p.y / max(top, 1e-6)))
        occlusion = (0.6 + 0.4 * height ** 0.8) * (0.8 + 0.2 * outer)
        thin = 0.3 + 0.6 * height * (0.5 + 0.5 * outer)
        sway = records["sway"].get(v)
        if sway is None:
            sway = max(0.0, h - 0.35) / 0.65 * outer ** 1.5 * 0.55
        colors[v] = (min(1.0, occlusion), min(1.0, thin), min(1.0, sway))
    color_layer = bm.loops.layers.float_color.new("Fur")
    for f in bm.faces:
        for loop in f.loops:
            r, gg, b = colors[loop.vert]
            if f.material_index == 0:
                gg, b = 0.12, 0.0
            loop[color_layer] = (r, gg, b, 1.0)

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
    obj.parent = root
    print("PILE", spec.name, "balls", len(balls), "triangles", g.triangle_count(obj))
    shell = build_shell(spec, balls, top)
    shell.parent = root
    return root


SHELL_TRIANGLES = 1800


def build_shell(spec, balls, top):
    """The pile's outer envelope for shell fur (docs/specs/28-hair-at-scale.md rule 3.2): the balls fused by a
    voxel remesh, smoothed and decimated; vertex color R is occlusion, darker low and in the creases."""
    shell_mat = g.material("HairShell", 0xC98F45, roughness=0.9)
    bm = bmesh.new()
    for center, radius, squash, h in balls:
        r = radius * 1.12
        m = Matrix.Translation(g.to_blender(center)) @ Matrix.Diagonal((r, r, r * squash, 1.0))
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0, matrix=m)
    mesh = bpy.data.meshes.new(spec.name + "Shell")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Shell", mesh)
    bpy.context.scene.collection.objects.link(obj)
    smallest = min(r for _, r, _, _ in balls)
    remesh = obj.modifiers.new("Remesh", "REMESH")
    remesh.mode = "VOXEL"
    remesh.voxel_size = max(0.012, smallest * 0.18)
    smooth = obj.modifiers.new("Smooth", "SMOOTH")
    smooth.factor = 0.8
    smooth.iterations = 18
    g.apply_modifiers(obj)
    ratio = min(1.0, SHELL_TRIANGLES / max(1, g.triangle_count(obj)))
    dec = obj.modifiers.new("Decimate", "DECIMATE")
    dec.ratio = ratio
    g.apply_modifiers(obj)
    g.fix_normals(obj)
    mesh = obj.data
    mesh.materials.append(shell_mat)
    colors = mesh.color_attributes.new("Fur", "FLOAT_COLOR", "CORNER")
    for poly in mesh.polygons:
        poly.use_smooth = True
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index]
            p = unity(v.co)
            height = max(0.0, min(1.0, p.y / max(top, 1e-6)))
            up = max(0.0, unity(v.normal).y)
            occlusion = (0.35 + 0.65 * height ** 0.7) * (0.75 + 0.25 * up)
            colors.data[li].color = (min(1.0, occlusion), 0.5 + 0.5 * height, height, 1.0)
    mesh.color_attributes.active_color = colors
    print("SHELL", spec.name, "triangles", g.triangle_count(obj))
    return obj
