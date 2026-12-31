"""Builds one room kit: a model for every piece type of a room (docs/specs/26-house-art.md section 4.12).

Run: blender -b --factory-startup --python art-source/roomkits/build.py -- --kit <Kit> [--only <Type>] [--out <dir>] [--preview <png> --eye x,y,z --target x,y,z]
Reads art-source/roomkits/kits/<Kit>.json (Golden > Art > Export Room Kits).
Writes art-source/roomkits/<Kit>.blend and game/Assets/Art/Models/Rooms/<Kit>/<Type>.fbx.

Each type's parts are the graybox's cubes, cylinders and spheres in the piece's own frame.
Every part is rebuilt at its exact size: rounded edges by material family, round parts with
smooth sides, box-projected UVs at each texture's real size, bottles turned, lamp shades as
open drums, foliage as leafy clusters, paintings mapped edge to edge, and recessed lights
in a white trim ring. details.py replaces the parts of a type with a hand-built design.
Materials keep the graybox material names; Unity remaps them to the shared kit materials.
"""

import json
import math
import os
import random
import sys
import zlib

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
sys.path.insert(0, HERE)
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402
import kitstyle  # noqa: E402
import details  # noqa: E402


def to_unity(v):
    return Vector((-v.x, v.z, -v.y))


def unity_matrix(m):
    return Matrix([[m[c * 4 + r] for c in range(4)] for r in range(4)])


def unit_frame(mesh):
    """Half-extents of each Unity primitive's unit mesh along its local axes."""
    return {"Cube": (0.5, 0.5, 0.5), "Cylinder": (0.5, 1.0, 0.5), "Sphere": (0.5, 0.5, 0.5)}[mesh]


class TypeBuilder:
    """Collects one piece type's geometry into a single mesh with one material slot per material."""

    def __init__(self, kit, name):
        self.kit = kit
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.bm.loops.layers.float_color.new("Fur")
        self.materials = []
        self.rng = random.Random(zlib.crc32(f"{kit}/{name}".encode()))
        self.blockers = []

    # ------------------------------------------------------------ materials
    def slot(self, material):
        if material == "Canvas":
            material = "KitArt%d" % (zlib.crc32(self.name.encode()) % kitstyle.PAINTINGS)
        if material not in self.materials:
            self.materials.append(material)
        return self.materials.index(material)

    # ------------------------------------------------------------ geometry
    def _commit(self, bm, material, uv_mode, matrix=None):
        """Normals out, UVs, material, then appends `bm` to the type's mesh; `keep` keeps a card's own UVs, normals and fur colors."""
        if uv_mode != "keep":
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
        fur = bm.loops.layers.float_color.get("Fur")
        if fur is None:
            # Vertex color is the fur shader's data (R occlusion, G thinness, B sway); a solid part is open and thick.
            fur = bm.loops.layers.float_color.new("Fur")
            for face in bm.faces:
                for loop in face.loops:
                    loop[fur] = (1.0, 0.15, 0.0, 1.0)
        family, texture = kitstyle.style(material)
        size = kitstyle.meters(texture)
        inverse = matrix.inverted_safe() if matrix is not None else None
        axes = None
        if uv_mode == "fit" and matrix is not None:
            lengths = [Vector((matrix[0][i], matrix[1][i], matrix[2][i])).length for i in range(3)]
            axes = sorted(range(3), key=lambda i: -lengths[i])[:2]
            axes.sort()
        index = self.slot(material)
        for face in bm.faces:
            face.material_index = index
            face.smooth = True
            if uv_mode == "keep":
                continue
            n = to_unity(face.normal)
            for loop in face.loops:
                p = to_unity(loop.vert.co)
                if axes is not None:
                    local = inverse @ p
                    loop[uv].uv = (0.5 - local[axes[0]], local[axes[1]] + 0.5)
                    continue
                ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
                if ay >= ax and ay >= az:
                    u, v = p.x, p.z
                elif ax >= az:
                    u, v = p.z, p.y
                else:
                    u, v = p.x, p.y
                loop[uv].uv = (u / size, v / size)
        mesh = bpy.data.meshes.new("part")
        bm.to_mesh(mesh)
        bm.free()
        self.bm.from_mesh(mesh)
        bpy.data.meshes.remove(mesh)

    @staticmethod
    def _bevel(bm, width, segments, only_sharp=False):
        if width <= 0.0005:
            return
        edges = [e for e in bm.edges if len(e.link_faces) == 2 and (not only_sharp or e.calc_face_angle(0) > math.radians(40))]
        if edges:
            bmesh.ops.bevel(bm, geom=edges, offset=width, offset_type="OFFSET", segments=segments, profile=0.5, affect="EDGES", clamp_overlap=True)

    def primitive(self, mesh, matrix, material, bevel=None, segments=None):
        """A Unity unit primitive (`Cube`, `Cylinder`, `Sphere`) under the Unity `matrix`."""
        bm = bmesh.new()
        cols = [Vector((matrix[0][i], matrix[1][i], matrix[2][i])).length for i in range(3)]
        half = unit_frame(mesh)
        dims = [2 * cols[i] * half[i] for i in range(3)]
        family, _ = kitstyle.style(material)
        if mesh == "Cube":
            corners = {}
            for sx in (-0.5, 0.5):
                for sy in (-0.5, 0.5):
                    for sz in (-0.5, 0.5):
                        corners[(sx, sy, sz)] = bm.verts.new(g.to_blender(matrix @ Vector((sx, sy, sz))))
            c = corners
            for quad in (((-.5, -.5, -.5), (-.5, .5, -.5), (.5, .5, -.5), (.5, -.5, -.5)),
                         ((-.5, -.5, .5), (.5, -.5, .5), (.5, .5, .5), (-.5, .5, .5)),
                         ((-.5, -.5, -.5), (-.5, -.5, .5), (-.5, .5, .5), (-.5, .5, -.5)),
                         ((.5, -.5, -.5), (.5, .5, -.5), (.5, .5, .5), (.5, -.5, .5)),
                         ((-.5, -.5, -.5), (.5, -.5, -.5), (.5, -.5, .5), (-.5, -.5, .5)),
                         ((-.5, .5, -.5), (-.5, .5, .5), (.5, .5, .5), (.5, .5, -.5))):
                bm.faces.new([c[q] for q in quad])
            radius = None
        elif mesh == "Cylinder":
            radius = max(dims[0], dims[2]) / 2
            n = max(12, min(48, int(radius * 220)))
            rings = []
            for y in (-1.0, 1.0):
                rings.append([bm.verts.new(g.to_blender(matrix @ Vector((0.5 * math.cos(2 * math.pi * k / n), y, 0.5 * math.sin(2 * math.pi * k / n))))) for k in range(n)])
            for k in range(n):
                k2 = (k + 1) % n
                bm.faces.new((rings[0][k], rings[0][k2], rings[1][k2], rings[1][k]))
            bm.faces.new(rings[0])
            bm.faces.new(list(reversed(rings[1])))
        else:
            radius = max(dims) / 2
            seg = 32 if radius > 0.1 else 16
            bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=0.5)
            for v in bm.verts:
                v.co = g.to_blender(matrix @ Vector((v.co.x, v.co.z, v.co.y)))
        smallest = min(d for d in dims if d > 1e-5) if any(d > 1e-5 for d in dims) else 0.0
        if bevel is None:
            if family == "soft":
                bevel, segments = min(0.35 * smallest, 0.06), 3
            elif family == "flat":
                bevel = 0.0
            elif dims[1] > 2.0 or max(dims) > 3.0:
                bevel = min(0.1 * smallest, 0.004)
            else:
                bevel = min(0.15 * smallest, 0.008)
        if mesh != "Sphere":
            self._bevel(bm, bevel, segments or 2, only_sharp=(mesh == "Cylinder"))
        self._commit(bm, material, "fit" if material == "Canvas" else "box", matrix)

    def revolve(self, profile, matrix, material, closed=True, segments=None):
        """A closed (r, y) cross-section turned about the unit primitive's local Y, under `matrix`."""
        bm = bmesh.new()
        cols = [Vector((matrix[0][i], matrix[1][i], matrix[2][i])).length for i in range(3)]
        radius = max(cols[0], cols[2]) * 0.5
        n = segments or (8 if radius < 0.05 else max(12, min(40, int(radius * 220))))
        rings = []
        for k in range(n):
            t = 2 * math.pi * k / n
            rings.append([bm.verts.new(g.to_blender(matrix @ Vector((r * math.cos(t), y, r * math.sin(t))))) for r, y in profile])
        count = len(profile)
        for k in range(n):
            a, b = rings[k], rings[(k + 1) % n]
            for i in range(count if closed else count - 1):
                i2 = (i + 1) % count
                if a[i] is a[i2]:
                    continue
                bm.faces.new((a[i], a[i2], b[i2], b[i]))
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-7)
        self._commit(bm, material, "box", matrix)

    def leaves(self, mesh, matrix, material):
        """A leafy cluster of lumpy balls filling the part's volume."""
        cols = [Vector((matrix[0][i], matrix[1][i], matrix[2][i])).length for i in range(3)]
        half = unit_frame(mesh)
        dims = [2 * cols[i] * half[i] for i in range(3)]
        area = 2 * (dims[0] * dims[1] + dims[1] * dims[2] + dims[0] * dims[2])
        count = max(5, min(260, int(area / 0.12)))
        ball = max(0.06, min(0.32, 0.55 * min(dims)))
        for _ in range(count):
            # A point near the surface of the part's unit volume, so the cluster's outline follows it.
            p = Vector((self.rng.uniform(-1, 1), self.rng.uniform(-1, 1), self.rng.uniform(-1, 1)))
            axis = self.rng.randrange(3)
            p[axis] = math.copysign(self.rng.uniform(0.6, 1.0), p[axis] or 1.0)
            if mesh != "Cube":
                p = p.normalized() * self.rng.uniform(0.7, 1.0)
            local = Vector((p.x * half[0], p.y * half[1], p.z * half[2]))
            center = matrix @ local
            r = ball * self.rng.uniform(0.6, 1.0)
            bm = bmesh.new()
            bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
            for v in bm.verts:
                d = v.co.normalized()
                lump = 1.0 + 0.18 * math.sin(7.0 * d.x + 3.0 * d.y + self.rng.random()) * math.sin(5.0 * d.z + 2.0 * d.x)
                inset = Vector((min(r, dims[0] / 2), min(r, dims[1] / 2), min(r, dims[2] / 2)))
                pu = center + Vector((d.x * inset.x, d.y * inset.y, d.z * inset.z)) * lump
                v.co = g.to_blender(pu)
            self._commit(bm, material, "box")

    def hedge(self, mesh, matrix):
        """A clipped hedge or topiary: a dark leafy body inset 6 cm, covered in crossed leaf cards that glow in the sun like the bushes."""
        cols = [Vector((matrix[0][i], matrix[1][i], matrix[2][i])).length for i in range(3)]
        half = unit_frame(mesh)
        dims = [2 * cols[i] * half[i] for i in range(3)]
        inset = Matrix.Diagonal((max(0.3, 1 - 0.12 / max(dims[0], 1e-3)), max(0.3, 1 - 0.12 / max(dims[1], 1e-3)), max(0.3, 1 - 0.12 / max(dims[2], 1e-3)), 1.0))
        self.primitive(mesh, matrix @ inset, "HedgeBody", bevel=min(0.3 * min(dims), 0.12), segments=3)
        faces = []
        if mesh == "Cube":
            for axis in range(3):
                for sign in (-1, 1):
                    if axis == 1 and sign < 0:
                        continue
                    others = [i for i in range(3) if i != axis]
                    faces.append((dims[others[0]] * dims[others[1]], axis, sign))
        area = sum(f[0] for f in faces) if faces else math.pi * max(dims) ** 2
        count = max(60, min(14000, int(area * 90)))
        bottom = (matrix @ Vector((0, -half[1], 0))).y
        top = (matrix @ Vector((0, half[1], 0))).y
        placed = 0
        lo = matrix @ Vector((-half[0], -half[1], -half[2]))
        hi = matrix @ Vector((half[0], half[1], half[2]))
        reach = [(min(lo[i], hi[i]) - 0.7, max(lo[i], hi[i]) + 0.7) for i in range(3)]
        near = [bl for bl in self.blockers if all(bl["c"][i] - bl["s"][i] / 2 < reach[i][1] and bl["c"][i] + bl["s"][i] / 2 > reach[i][0] for i in range(3))]
        for attempt in range(count * 3):
            if placed >= count:
                break
            if faces:
                _, axis, sign = self.rng.choices(faces, weights=[f[0] for f in faces])[0]
                local = Vector((self.rng.uniform(-0.5, 0.5), self.rng.uniform(-0.5, 0.5), self.rng.uniform(-0.5, 0.5)))
                local[axis] = 0.5 * sign
                n_local = Vector((0, 0, 0))
                n_local[axis] = sign
            elif mesh == "Cylinder":
                a = self.rng.uniform(0, 2 * math.pi)
                if self.rng.random() < 0.6:
                    local = Vector((0.5 * math.cos(a), self.rng.uniform(-1, 1), 0.5 * math.sin(a)))
                    n_local = Vector((math.cos(a), 0, math.sin(a)))
                else:
                    r = 0.5 * math.sqrt(self.rng.random())
                    local = Vector((r * math.cos(a), 1.0, r * math.sin(a)))
                    n_local = Vector((0, 1, 0))
            else:
                d = Vector((self.rng.gauss(0, 1), self.rng.gauss(0, 1), self.rng.gauss(0, 1))).normalized()
                local, n_local = d * 0.5, d
            p = matrix @ local
            n = (matrix.to_3x3().inverted_safe().transposed() @ n_local).normalized()
            # Cards lie back over the surface, so they overlap like clipped leaves rather than bristle out.
            tangent = n.cross(Vector((self.rng.uniform(-1, 1), self.rng.uniform(-1, 1), self.rng.uniform(-1, 1)))).normalized()
            d = (n * 0.9 + tangent * 0.8 + Vector((0, 0.15, 0))).normalized()
            bm = bmesh.new()
            uv = bm.loops.layers.uv.new("UVMap")
            records = {"faces": [], "tip": {}, "normal": {}}
            hair.tuft_card(bm, uv, p - n * 0.08, d, n, self.rng.uniform(0.24, 0.34), self.rng.uniform(0.3, 0.42), 0.06, self.rng.uniform(0, math.pi), records)
            points = [to_unity(v.co) for v in bm.verts]
            # Sample along each card so one that steps across a thin wall is caught too.
            points += [points[i].lerp(points[j], t) for i in range(len(points)) for j in range(i + 1, len(points)) if (i % 2) == (j % 2) for t in (0.33, 0.66)]
            if any(self._blocked(q, near) for q in points):
                bm.free()
                continue
            placed += 1
            fur = bm.loops.layers.float_color.new("Fur")
            rise = (p.y - bottom) / max(top - bottom, 1e-3)
            for face in bm.faces:
                for loop in face.loops:
                    t = records["tip"].get(loop.vert, 0.0)
                    loop[fur] = (min(1.0, 0.5 + 0.35 * t + 0.15 * rise), 0.4 + 0.6 * t, 0.0, 1.0)
            self._commit(bm, "HedgeLeaves", "keep")

    def _blocked(self, p, blockers, margin=0.03):
        """True when the Unity point `p` lies inside one of `blockers`, the walls, doors and benches near the piece."""
        for b in blockers:
            c, size = b["c"], b["s"]
            if all(abs(p[i] - c[i]) < size[i] / 2 + margin for i in range(3)):
                return True
        return False

    def part(self, part):
        """The default rebuild of one exported part."""
        matrix = unity_matrix(part["m"])
        mesh, material = part["mesh"], part["mat"]
        family, _ = kitstyle.style(material)
        if material == "Hedge":
            self.hedge(mesh, matrix)
        elif family == "leaf":
            self.leaves(mesh, matrix, material)
        elif family == "bottle" and mesh == "Cylinder":
            self.revolve([(0.0, -1.0), (0.5, -1.0), (0.5, 0.28), (0.42, 0.46), (0.2, 0.62), (0.17, 0.66), (0.17, 0.96), (0.2, 1.0), (0.0, 1.0)], matrix, material)
        elif family == "shade" and mesh == "Cylinder":
            self.revolve([(0.47, -1.0), (0.5, -1.0), (0.36, 1.0), (0.33, 1.0)], matrix, material)
        elif material == "HouseEmissive" and mesh == "Cylinder" and self._thin_disc(matrix):
            self.primitive(mesh, matrix, material, bevel=0.0)
            self.revolve([(0.5, -1.2), (0.64, -1.2), (0.6, 1.4), (0.5, 1.4)], matrix, "Frame")
        else:
            self.primitive(mesh, matrix, material)

    @staticmethod
    def _thin_disc(matrix):
        cols = [Vector((matrix[0][i], matrix[1][i], matrix[2][i])).length for i in range(3)]
        return cols[1] * 2 < 0.12 and cols[0] > cols[1] * 2

    # ------------------------------------------------- helpers for details.py
    def loft(self, rings, material, cap=True, closed=True):
        """A surface through rings of Unity points, each ring the same length; closed rings, capped at both ends unless `cap` is off."""
        bm = bmesh.new()
        verts = [[bm.verts.new(g.to_blender(p)) for p in ring] for ring in rings]
        n = len(rings[0])
        for a, b in zip(verts, verts[1:]):
            for k in range(n if closed else n - 1):
                k2 = (k + 1) % n
                bm.faces.new((a[k], a[k2], b[k2], b[k]))
        if cap:
            bm.faces.new(verts[0])
            bm.faces.new(list(reversed(verts[-1])))
        self._commit(bm, material, "box")

    def box(self, center, size, material, bevel=None, yaw=0.0, pitch=0.0, roll=0.0, segments=None):
        self.primitive("Cube", trs(center, size, yaw, pitch, roll), material, bevel, segments)

    def cylinder(self, center, radius, height, material, axis="y", bevel=None, yaw=0.0):
        turn = {"y": (0, 0, 0), "x": (0, 0, 90), "z": (90, 0, 0)}[axis]
        self.primitive("Cylinder", trs(center, (2 * radius, height / 2, 2 * radius), yaw, turn[0], turn[2]), material, bevel)

    def blob(self, function, material, subdivisions=5):
        """A closed smooth shape: each point of a unit sphere's direction mapped to a Unity point by `function(d)`."""
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=1.0)
        for v in bm.verts:
            d = Vector((v.co.x, v.co.z, v.co.y)).normalized()
            v.co = g.to_blender(Vector(function(d)))
        self._commit(bm, material, "box")

    def lathe(self, center, profile, material, closed=True, segments=None):
        """A closed (radius, height) profile in meters turned about +Y at `center`."""
        self.revolve(profile, Matrix.Translation(Vector(center)), material, closed=closed, segments=segments)

    def finish(self):
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for m in self.materials:
            mesh.materials.append(bpy.data.materials.get(m) or g.material(m, PREVIEW.get(m, 0xB0B0B0), roughness=0.35 if m in ("CarPaint", "CarGlass") else 0.6, metallic=0.8 if m == "Steel" else 0.0))
        obj = bpy.data.objects.new(self.name + "Mesh", mesh)
        bpy.context.scene.collection.objects.link(obj)
        g.shade_smooth(obj, 35.0)
        return obj


# Blender-only colors, so preview renders read; Unity's kit materials set the real look.
PREVIEW = {"CarPaint": 0xE3A21A, "CarGlass": 0x1C232B, "Soot": 0x232326, "Steel": 0xC4C8CC, "HouseEmissive": 0xFFE2B8, "TailLight": 0xC8102E,
           "HeroBlue": 0x1F4FB5, "HeroRed": 0xC8102E, "HeroGold": 0xE0B020, "Wood": 0xC8A57A, "DarkWood": 0x6B4A33, "CurtainFabric": 0xEFE6D8,
           "Frame": 0xF4F2EC, "Carpet": 0x7A5C4A, "GameRed": 0xB23A3A, "LampShade": 0xE8DCC0}


def trs(center, size, yaw=0.0, pitch=0.0, roll=0.0):
    """A Unity matrix: translate, rotate (Unity Euler: Z, then X, then Y), scale."""
    rot = Matrix.Rotation(math.radians(yaw), 4, "Y") @ Matrix.Rotation(math.radians(pitch), 4, "X") @ Matrix.Rotation(math.radians(roll), 4, "Z")
    return Matrix.Translation(Vector(center)) @ rot @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))


def build_type(kit, piece_type):
    b = TypeBuilder(kit, piece_type["name"])
    b.blockers = piece_type.get("blockers", [])
    hook = details.HOOKS.get((kit, piece_type["name"])) or details.HOOKS.get(("*", piece_type["name"]))
    if hook is not None:
        hook(b, piece_type["parts"])
    else:
        for part in piece_type["parts"]:
            b.part(part)
    obj = b.finish()
    root = g.empty(piece_type["name"])
    obj.parent = root
    return root, g.triangle_count(obj)


def build():
    kit_name = g.argument("kit")
    only = g.argument("only")
    data = json.load(open(os.path.join(HERE, "kits", kit_name + ".json")))
    g.reset_scene()
    staging = g.argument("out")
    folder = staging or os.path.join(g.MODELS_DIR, "Rooms", kit_name)
    total = 0
    for piece_type in data["types"]:
        if only and piece_type["name"] != only:
            continue
        root, tris = build_type(kit_name, piece_type)
        total += tris
        print("MODEL", kit_name, piece_type["name"], "triangles", tris)
        g.export_fbx(piece_type["name"], root, colors="LINEAR", folder=folder)
    print("KIT", kit_name, "types", len(data["types"]), "triangles", total)
    if not only and not staging:
        g.save_blend(os.path.join(HERE, kit_name + ".blend"))
    shot = g.argument("preview")
    if shot:
        eye = [float(x) for x in g.argument("eye", "2,1.6,-2").split(",")]
        target = [float(x) for x in g.argument("target", "0,0.6,0").split(",")]
        g.preview(shot, eye, target)


build()
