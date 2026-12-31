"""Builds the garden: four grass patches and three bushes (docs/specs/26-house-art.md section 4.11).

Run: blender -b --factory-startup --python art-source/garden/build.py [-- --preview <dir>]
Writes GrassPatchA to GrassPatchD and BushA to BushC under game/Assets/Art/Models/, and their .blend here.

GrassPatch: a 4 by 4 m square of grass clumps centered on its origin on the ground, each clump two
crossed GrassCard quads 0.18 to 0.32 m tall; HouseSkins tiles patches over the lawn.
Bush: about 1.2 m wide and 1 m tall on its origin; a dark puffy body under LeafCard tufts.
Both use Golden/CartoonFur, so light glows through blades and leaves from behind, with baked
occlusion in vertex color R and thinness in G.
"""

import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
GRASS = 0x7FA651
LEAF = 0x5E8E45
BUSH_BODY = 0x2F4A26
LEAF_TEXTURE = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "House", "LeafCard_Albedo.png")
GRASS_TEXTURE = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "House", "GrassCard_Albedo.png")


def card_material(name, rgb, texture):
    mat = hair.fur_material(name, rgb, False)
    if os.path.exists(texture):
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(texture, check_existing=True)
        links.new(tex.outputs["Alpha"], nodes.get("Principled BSDF").inputs["Alpha"])
        mat.surface_render_method = "DITHERED"
    return mat


def finish(name, bm, records, mats, body_verts=frozenset()):
    bm.normal_update()
    normals = {v: records["normal"].get(v) or hair.unity(v.normal).normalized() for v in bm.verts}
    occlusion = hair.bake_occlusion(bm, normals)
    layer = bm.loops.layers.float_color.new("Fur")
    for f in bm.faces:
        for loop in f.loops:
            v = loop.vert
            thin = 0.15 if v in body_verts else 0.4 + 0.6 * records["tip"].get(v, 0.0)
            loop[layer] = (occlusion[v], thin, 0.0, 1.0)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    custom = [hair.blender_dir(normals[v]).normalized() for v in bm.verts]
    bm.free()
    for m in mats:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    mesh.color_attributes.active_color = mesh.color_attributes["Fur"]
    mesh.normals_split_custom_set_from_vertices(custom)
    return obj


def grass_patch(name, seed):
    g.reset_scene()
    rng = random.Random(seed)
    mat = card_material("GrassBlades", GRASS, GRASS_TEXTURE)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    records = {"faces": [], "tip": {}, "normal": {}}
    for _ in range(420):
        p = Vector((rng.uniform(-2, 2), 0.0, rng.uniform(-2, 2)))
        lean = Vector((rng.uniform(-0.25, 0.25), 1.0, rng.uniform(-0.25, 0.25))).normalized()
        hair.tuft_card(bm, uv, p, lean, Vector((0, 1, 0)), rng.uniform(0.18, 0.32), rng.uniform(0.22, 0.34), 0.15, rng.uniform(0, math.pi), records)
    root = g.empty(name)
    obj = finish("Grass", bm, records, [mat])
    obj.parent = root
    print("MODEL", name, "triangles", g.triangle_count(obj))
    g.save_blend(os.path.join(HERE, name + ".blend"))
    print("FBX", g.export_fbx(name, root, colors="LINEAR"))
    return root


def bush(name, seed, preview):
    g.reset_scene()
    rng = random.Random(seed)
    spec = hair.PileSpec(name=name, seed=seed, height=0.95, puffs=14, puff_radius=0.28, tufts=0, tuft_length=0.4,
                         tuft_width=0.42, strays=0, droop=0.0, lobes=[(rng.uniform(0, 6.28), 0.3, 0.3), (rng.uniform(0, 6.28), 0.4, 0.2)],
                         body_triangles=1600)
    body = hair.puff_body(spec, rng)
    for v in body.data.vertices:
        p = hair.unity(v.co)
        p.x *= 0.6
        p.z *= 0.6
        p.y = p.y * 1.05 + 0.02
        v.co = g.to_blender(p)
    body.data.update()
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.normal_update()
    body_verts = set(bm.verts)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.material_index = 0
        for loop in f.loops:
            loop[uv].uv = (0.5, 0.5)
    records = {"faces": [], "tip": {}, "normal": {}}
    faces = [f for f in bm.faces if f.calc_center_median().z > 0.05]
    areas = [f.calc_area() for f in faces]
    center = Vector((0, 0.45, 0))
    for _ in range(260):
        f = rng.choices(faces, weights=areas)[0]
        a, b, c = (hair.unity(v.co) for v in f.verts[:3])
        u1, u2 = rng.random(), rng.random()
        if u1 + u2 > 1:
            u1, u2 = 1 - u1, 1 - u2
        p = a + (b - a) * u1 + (c - a) * u2
        n = hair.unity(f.normal).normalized()
        out = (p - center).normalized()
        d = (n + out + Vector((rng.uniform(-0.4, 0.4), 0.2, rng.uniform(-0.4, 0.4)))).normalized()
        hair.tuft_card(bm, uv, p - d * 0.05, d, (n + out).normalized(), rng.uniform(0.28, 0.4), rng.uniform(0.3, 0.42), 0.1, rng.uniform(0, math.pi), records)
    for f in records["faces"]:
        f.material_index = 1
    bpy.data.objects.remove(body)
    root = g.empty(name)
    obj = finish("Bush", bm, records, [hair.fur_material("BushBody", BUSH_BODY, False), card_material("BushLeaves", LEAF, LEAF_TEXTURE)], body_verts)
    obj.parent = root
    print("MODEL", name, "triangles", g.triangle_count(obj))
    g.save_blend(os.path.join(HERE, name + ".blend"))
    print("FBX", g.export_fbx(name, root, colors="LINEAR"))
    if preview:
        g.preview(os.path.join(preview, name + ".png"), (1.8, 1.4, -1.8), (0, 0.5, 0), 40.0)


def build():
    preview = g.argument("preview")
    for i, seed in enumerate((101, 202, 303, 404)):
        grass_patch("GrassPatch" + "ABCD"[i], seed)
    for i, seed in enumerate((11, 22, 33)):
        bush("Bush" + "ABC"[i], seed, preview)


build()
