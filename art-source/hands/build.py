"""Builds the first-person hands model (docs/specs/25-art-pipeline.md section 4.1).

Run: blender -b --factory-startup --python art-source/hands/build.py [-- --preview <png>]
Writes art-source/hands/Hands.blend and game/Assets/Art/Models/Hands/Hands.fbx.

Hierarchy, in Unity coordinates relative to the HeldTool transform:
  Hands
    RightHand   skin, nails and sleeve; holds the tweezers in a precision grip,
                with the blend shape Pinch (0 open, 100 closed at -2.1 degrees)
    LeftHand    skin, nails and sleeve; relaxed, the back of the hand up
  The tool grips (docs/specs/27-tool-art.md rule 3.3), each with its handle's center at its origin:
    RightPistol a power grip round an upright handle, the index on the trigger; blend shape Trigger pulls it
    RightWand   a power grip round a forward handle, the thumb along it; blend shape Trigger squeezes the index
    LeftWand, LeftPistol   the left hand's grips, mirrored
    RightOpen   an open palm facing forward, for the black hole gauntlet
Each hand is a skeleton of tapered bone segments, joint spheres and palm volumes,
fused by a voxel remesh, smoothed and decimated.
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402

SKIN = 0xE0AC69
NAIL = 0xE9BFA6
SLEEVE = 0x3F5B70

VOXEL = 0.0011
FLESH = 1.30
PALM_SMOOTHING = 9
RIGHT_TRIANGLES = 14000
LEFT_TRIANGLES = 11000

# Tweezers geometry from art-source/tweezers/build.py, in Unity coordinates.
PIVOT_X, PIVOT_Y, PIVOT_Z = 0.006, 0.03, 0.02
OPEN_DEGREES, CLOSED_DEGREES = 3.0, -2.1
BLADE_OUTER = 0.0019
CONTACT = 0.072


def blade_outer_x(local_z, yaw_degrees):
    """World x of the right blade's outer face at `local_z` along the arm."""
    a = math.radians(yaw_degrees)
    return PIVOT_X + BLADE_OUTER * math.cos(a) + local_z * math.sin(a)


# Hand-local axes: L from the pinky side toward the index, F from the wrist
# toward the fingers, D out of the back of the hand.
L = Vector((1.0, 0.0, 0.0))
F = Vector((0.0, 1.0, 0.0))
D = Vector((0.0, 0.0, 1.0))


def rotate(v, axis, degrees):
    return Matrix.Rotation(math.radians(degrees), 3, axis.normalized()) @ v


class Finger:
    """A chain of segments from a base point, bending toward the palm at each joint."""

    def __init__(self, name, base, direction, nail_normal, lengths, radii):
        self.name = name
        self.base = Vector(base)
        self.direction = direction.normalized()
        n = nail_normal - nail_normal.project(self.direction)
        self.normal = n.normalized()
        self.lengths = lengths
        self.radii = tuple(r * FLESH for r in radii)

    def pose(self, flex):
        """Joint points, and the direction and nail normal of each segment."""
        points = [self.base.copy()]
        frames = []
        d, n = self.direction.copy(), self.normal.copy()
        for length, bend in zip(self.lengths, flex):
            axis = d.cross(-n).normalized()
            rot = Matrix.Rotation(math.radians(bend), 3, axis)
            d, n = (rot @ d).normalized(), (rot @ n).normalized()
            points.append(points[-1] + d * length)
            frames.append((d.copy(), n.copy()))
        return points, frames


def fingers(thumb_spread):
    """The five fingers of a right hand in hand-local coordinates."""
    thumb_dir = rotate((F * 0.62 + L * 0.62 - D * 0.48).normalized(), D, thumb_spread)
    return {
        "thumb": Finger("thumb", (0.022, 0.018, -0.012), thumb_dir, L * 0.6 + D * 0.8,
                        (0.044, 0.032, 0.026), (0.0150, 0.0124, 0.0107, 0.0098)),
        "index": Finger("index", (0.031, 0.088, 0.002), rotate(F, D, 4), D,
                        (0.041, 0.024, 0.019), (0.0098, 0.0088, 0.0080, 0.0074)),
        "middle": Finger("middle", (0.010, 0.092, 0.004), F, D,
                         (0.045, 0.028, 0.020), (0.0100, 0.0092, 0.0082, 0.0076)),
        "ring": Finger("ring", (-0.010, 0.087, 0.002), rotate(F, D, -4), D,
                       (0.042, 0.026, 0.019), (0.0094, 0.0086, 0.0078, 0.0072)),
        "pinky": Finger("pinky", (-0.028, 0.078, -0.002), rotate(F, D, -9), D,
                        (0.033, 0.020, 0.017), (0.0084, 0.0076, 0.0070, 0.0064)),
    }


class Pose:
    """A hand pose: flex per finger joint, thumb spread, and the hand's placement."""

    def __init__(self, flex, thumb_spread, rotation, translation, mirror=False):
        self.flex = flex
        self.thumb_spread = thumb_spread
        self.rotation = rotation
        self.translation = Vector(translation)
        self.mirror = mirror

    def to_world(self, p):
        q = Vector(p)
        if self.mirror:
            q.x = -q.x
        return self.rotation @ q + self.translation

    def dir_to_world(self, v):
        q = Vector(v)
        if self.mirror:
            q.x = -q.x
        return (self.rotation @ q).normalized()

    def chains(self):
        result = {}
        for name, finger in fingers(self.thumb_spread).items():
            points, frames = finger.pose(self.flex[name])
            result[name] = (finger, points, frames)
        return result


def base_rotation(yaw, pitch, roll):
    """Hand-local to Unity: L to -X, F to +Z, D to +Y, then yaw, pitch and roll."""
    r0 = Matrix(((-1.0, 0.0, 0.0), (0.0, 0.0, 1.0), (0.0, 1.0, 0.0)))
    ry = Matrix.Rotation(math.radians(yaw), 3, "Y")
    rx = Matrix.Rotation(math.radians(pitch), 3, "X")
    rz = Matrix.Rotation(math.radians(roll), 3, "Z")
    return ry @ rx @ rz @ r0


# ---------------------------------------------------------------- grip solver

def pad(chain, fraction=0.55):
    """The distal segment's axis point at `fraction` and its nail normal."""
    finger, points, frames = chain
    a, b = points[-2], points[-1]
    return a.lerp(b, fraction), frames[-1][1], finger.radii[-1]


GRIP_FLEX = {
    "index": (28.0, 38.0, 14.0),
    "middle": (48.0, 62.0, 26.0),
    "ring": (70.0, 82.0, 36.0),
    "pinky": (82.0, 86.0, 38.0),
}


def grip_pose(params):
    yaw, pitch, roll, tx, ty, tz, t0, t1, t2, spread = params
    flex = dict(GRIP_FLEX)
    flex["thumb"] = (t0, t1, t2)
    return Pose(flex, spread, base_rotation(yaw, pitch, roll), (tx, ty, tz))


def box_depth(p, radius):
    """How far a sphere at `p` sinks into the open tweezers, 0 when outside."""
    half_x = blade_outer_x(p.z - PIVOT_Z, OPEN_DEGREES) + 0.0005
    if p.z < PIVOT_Z - 0.016 or p.z > PIVOT_Z + 0.162:
        return 0.0
    dx = abs(p.x) - half_x
    dy = abs(p.y - PIVOT_Y) - 0.0056
    outside = Vector((max(dx, 0.0), max(dy, 0.0))).length
    inside = min(max(dx, dy), 0.0)
    return max(0.0, radius - (outside + inside))


def grip_cost(params):
    t0, t1, t2, spread = params[6:]
    pose = grip_pose(params)
    chains = pose.chains()
    cost = 0.0
    thumb_axis, thumb_n, thumb_r = pad(chains["thumb"])
    index_axis, index_n, index_r = pad(chains["index"])
    thumb_w = pose.to_world(thumb_axis)
    index_w = pose.to_world(index_axis)
    target_x = blade_outer_x(CONTACT, OPEN_DEGREES)
    thumb_target = Vector((-(target_x + thumb_r), PIVOT_Y, PIVOT_Z + CONTACT - 0.004))
    index_target = Vector((target_x + index_r, PIVOT_Y + 0.001, PIVOT_Z + CONTACT + 0.004))
    cost += 4e4 * ((thumb_w - thumb_target).length_squared + (index_w - index_target).length_squared)
    thumb_pad_dir = -pose.dir_to_world(thumb_n)
    index_pad_dir = -pose.dir_to_world(index_n)
    cost += 3.0 * (1.0 - thumb_pad_dir.dot(Vector((1, 0, 0)))) ** 2
    cost += 3.0 * (1.0 - index_pad_dir.dot(Vector((-1, 0, 0)))) ** 2
    dorsal = pose.dir_to_world(D)
    cost += 2.0 * (dorsal - Vector((0.75, 0.62, -0.2)).normalized()).length_squared
    forward = pose.dir_to_world(F)
    cost += 2.0 * (forward - Vector((-0.15, -0.1, 1.0)).normalized()).length_squared
    wrist = pose.to_world(Vector((0, 0, 0)))
    cost += 200.0 * max(0.0, wrist.z + 0.02) ** 2
    for name, (finger, points, frames) in chains.items():
        for s in range(len(points) - 1):
            if name in ("thumb", "index") and s == len(points) - 2:
                continue
            for k in range(5):
                t = k / 4
                p = pose.to_world(points[s].lerp(points[s + 1], t))
                r = finger.radii[s] * (1 - t) + finger.radii[s + 1] * t
                cost += 4e5 * box_depth(p, r) ** 2
    for c in ((0.0, 0.045, -0.003), (0.02, 0.06, -0.006), (-0.015, 0.05, -0.005), (0.022, 0.035, -0.012)):
        cost += 4e5 * box_depth(pose.to_world(Vector(c)), 0.016) ** 2
    ranges = [(t0, -10, 35), (t1, 0, 40), (t2, 0, 40), (spread, -20, 20)]
    for value, low, high in ranges:
        cost += 0.01 * (max(0, low - value) ** 2 + max(0, value - high) ** 2)
    return cost


def nelder_mead(f, x0, step, iterations):
    n = len(x0)
    simplex = [list(x0)]
    for i in range(n):
        x = list(x0)
        x[i] += step[i]
        simplex.append(x)
    values = [f(x) for x in simplex]
    for _ in range(iterations):
        order = sorted(range(n + 1), key=lambda k: values[k])
        simplex = [simplex[k] for k in order]
        values = [values[k] for k in order]
        centroid = [sum(simplex[k][i] for k in range(n)) / n for i in range(n)]
        worst = simplex[-1]
        reflect = [c + (c - w) for c, w in zip(centroid, worst)]
        fr = f(reflect)
        if fr < values[0]:
            expand = [c + 2 * (c - w) for c, w in zip(centroid, worst)]
            fe = f(expand)
            simplex[-1], values[-1] = (expand, fe) if fe < fr else (reflect, fr)
        elif fr < values[-2]:
            simplex[-1], values[-1] = reflect, fr
        else:
            contract = [c + 0.5 * (w - c) for c, w in zip(centroid, worst)]
            fc = f(contract)
            if fc < values[-1]:
                simplex[-1], values[-1] = contract, fc
            else:
                best = simplex[0]
                simplex = [best] + [[b + 0.5 * (x - b) for b, x in zip(best, s)] for s in simplex[1:]]
                values = [values[0]] + [f(s) for s in simplex[1:]]
    k = min(range(n + 1), key=lambda i: values[i])
    return simplex[k], values[k]


def solve_grip():
    x = [-10.0, 0.0, -55.0, 0.05, 0.0, -0.06, 10.0, 15.0, 15.0, 0.0]
    step = [10, 10, 10, 0.015, 0.015, 0.015, 8, 8, 8, 8]
    best = None
    for _ in range(6):
        x, value = nelder_mead(grip_cost, x, step, 900)
        best = (x, value)
        step = [s * 0.5 for s in step]
    print("GRIP cost %.5f params %s" % (best[1], ["%.3f" % v for v in best[0]]))
    return grip_pose(best[0])


def relaxed_left():
    flex = {
        "thumb": (4, 10, 10),
        "index": (12, 20, 8),
        "middle": (16, 26, 10),
        "ring": (22, 32, 12),
        "pinky": (28, 36, 14),
    }
    # The pose mirrors hand-local x once, which makes a left hand; the rotation itself is proper,
    # so the back of the hand faces up, tilted outward 35 degrees, with the fingers angled
    # 15 degrees inward and drooping 18 degrees.
    return Pose(flex, 6.0, base_rotation(15.0, 18.0, 35.0), (-0.55, -0.025, -0.03), mirror=True)


# ---------------------------------------------------------------- tool grips (docs/specs/27-tool-art.md rule 3.3)

# The handle a grip closes round, in hand-local coordinates: across the palm, in front of it.
HANDLE_CENTER = Vector((0.004, 0.066, -0.036))
HANDLE_RADIUS = 0.016

POWER_FLEX = {
    "thumb": (38.0, 22.0, 18.0),
    "index": (24.0, 30.0, 14.0),
    "middle": (62.0, 92.0, 52.0),
    "ring": (66.0, 94.0, 52.0),
    "pinky": (72.0, 92.0, 48.0),
}

# The trigger pull: the index finger curls round the trigger and back toward the grip.
TRIGGER_FLEX = dict(POWER_FLEX, index=(46.0, 62.0, 36.0))

# Where each grip's frame puts hand-local L (the handle's axis), F (the fingers) and D (the back of the hand).
GRIP_FRAMES = {
    # A pistol grip: the handle upright, the fingers wrapping its front, the back of the hand to the right.
    "pistol": ((0, 1, 0), (0, 0, 1), (1, 0, 0)),
    # A wand, broom or flashlight grip: the handle forward, the thumb along it, the fingers wrapping from below.
    "wand": ((0, 0, 1), (0, -1, 0), (1, 0, 0)),
    # The left hand's wand grip: a mirrored hand, so the back of the hand faces left.
    "wand_left": ((0, 0, 1), (0, -1, 0), (-1, 0, 0)),
    "pistol_left": ((0, 1, 0), (0, 0, 1), (-1, 0, 0)),
}


def frame_matrix(name):
    l, f, d = (Vector(v) for v in GRIP_FRAMES[name])
    return Matrix((l, f, d)).transposed()


def grip_frame_pose(flex, frame, mirror=False):
    """A pose whose handle center sits at the Unity origin of its grip frame."""
    rotation = frame_matrix(frame)
    center = Vector(HANDLE_CENTER)
    if mirror:
        center.x = -center.x
    return Pose(dict(flex), 20.0, rotation, -(rotation @ center), mirror=mirror)


def open_pose():
    """An open right palm facing forward, the fingers up, for the black hole gauntlet; the palm's center at the origin."""
    flex = {"thumb": (6, 8, 6), "index": (8, 10, 6), "middle": (8, 10, 6), "ring": (10, 12, 8), "pinky": (12, 14, 8)}
    # L to -X, F to +Y, D to -Z: the palm faces +Z.
    rotation = Matrix(((-1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, -1.0))).transposed()
    palm = Vector((0.0, 0.045, -0.012))
    return Pose(flex, 26.0, rotation, -(rotation @ palm))


def add_flex_key(obj, rest, target, key_name, moving=("index",)):
    """A shape key that re-bends the `moving` fingers from `rest` to `target`: each vertex near one of their
    segments keeps its place in that segment's frame as the segment turns."""
    if obj.data.shape_keys is None:
        obj.shape_key_add(name="Basis", from_mix=False)
    key = obj.shape_key_add(name=key_name, from_mix=False)
    rest_chains, target_chains = rest.chains(), target.chains()
    segments = []
    for name, (finger, points, frames) in rest_chains.items():
        _, tpoints, tframes = target_chains[name]
        for s in range(len(points) - 1):
            a, b = rest.to_world(points[s]), rest.to_world(points[s + 1])
            ra = Matrix((rest.dir_to_world(frames[s][0]), rest.dir_to_world(frames[s][1]), rest.dir_to_world(frames[s][0].cross(frames[s][1])))).transposed()
            rb = Matrix((target.dir_to_world(tframes[s][0]), target.dir_to_world(tframes[s][1]), target.dir_to_world(tframes[s][0].cross(tframes[s][1])))).transposed()
            segments.append((name, a, b, finger.radii[s], ra, rb, target.to_world(tpoints[s])))
    sigma = 0.004
    for i, v in enumerate(obj.data.vertices):
        p = unity_point(obj.matrix_world @ v.co)
        scored = []
        for name, a, b, r, ra, rb, ta in segments:
            ab = b - a
            t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
            scored.append((max(0.0, (p - a.lerp(b, t)).length - r), name, a, ra, rb, ta))
        scored.sort(key=lambda e: e[0])
        total, moved = 0.0, Vector((0, 0, 0))
        for dist, name, a, ra, rb, ta in scored[:3]:
            w = math.exp(-(dist / sigma) ** 2)
            total += w
            if name in moving:
                moved += ((rb @ (ra.transposed() @ (p - a)) + ta) - p) * w
        if total > 1e-5:
            key.data[i].co = v.co + g.to_blender(moved / total) - g.to_blender(Vector((0, 0, 0)))
    obj.data.update()


# ---------------------------------------------------------------- geometry

class Parts:
    """Primitive volumes in Unity coordinates, joined into one mesh."""

    def __init__(self, name):
        self.bm = bmesh.new()
        self.name = name

    def ellipsoid(self, center, axes, radii, detail=4):
        m = Matrix.Identity(4)
        for col, (axis, radius) in enumerate(zip(axes, radii)):
            a = g.to_blender(axis) * radius
            for row in range(3):
                m[row][col] = a[row]
        if m.to_3x3().determinant() < 0:
            for row in range(3):
                m[row][2] = -m[row][2]
        loc = g.to_blender(center)
        for row in range(3):
            m[row][3] = loc[row]
        bmesh.ops.create_icosphere(self.bm, subdivisions=detail, radius=1.0, matrix=m)

    def ball(self, center, radius):
        self.ellipsoid(center, (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))), (radius,) * 3, detail=3)

    def cone(self, a, b, ra, rb):
        a, b = Vector(a), Vector(b)
        axis = b - a
        if axis.length < 1e-6:
            return
        ba, bb = g.to_blender(a), g.to_blender(b)
        direction = (bb - ba)
        rot = direction.to_track_quat("Z", "Y").to_matrix().to_4x4()
        mid = (ba + bb) / 2
        mat = Matrix.Translation(mid) @ rot
        bmesh.ops.create_cone(self.bm, cap_ends=True, segments=28, radius1=ra, radius2=rb,
                              depth=direction.length, matrix=mat)

    def tube(self, start, direction, side, up, length, radii_at, rings=24, segments=32):
        """A closed tube along `direction` with elliptical sections `radii_at(t)`."""
        verts = []
        for i in range(rings):
            t = i / (rings - 1)
            rx, ry = radii_at(t)
            center = start + direction * (length * t)
            for j in range(segments):
                phi = 2 * math.pi * j / segments
                verts.append(self.bm.verts.new(g.to_blender(center + side * (rx * math.cos(phi)) + up * (ry * math.sin(phi)))))
        for i in range(rings - 1):
            for j in range(segments):
                j2 = (j + 1) % segments
                self.bm.faces.new((verts[i * segments + j], verts[i * segments + j2],
                                   verts[(i + 1) * segments + j2], verts[(i + 1) * segments + j]))
        self.bm.faces.new([verts[j] for j in range(segments)])
        self.bm.faces.new([verts[(rings - 1) * segments + j] for j in range(segments)])

    def to_object(self):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def build_volume(name, pose, forearm_toward):
    parts = Parts(name)
    chains = pose.chains()
    tw = pose.to_world
    axes = (pose.dir_to_world(L), pose.dir_to_world(F), pose.dir_to_world(D))
    parts.ellipsoid(tw((0, 0.0, 0)), axes, (0.031, 0.022, 0.0215))
    parts.ellipsoid(tw((0.002, 0.022, -0.002)), axes, (0.038, 0.026, 0.0215))
    parts.ellipsoid(tw((0.002, 0.056, -0.002)), axes, (0.046, 0.044, 0.0205))
    parts.ellipsoid(tw((-0.025, 0.046, -0.006)), axes, (0.017, 0.034, 0.017))
    for name_, (finger, points, frames) in chains.items():
        if name_ == "thumb":
            continue
        carpal = Vector((finger.base.x * 0.55, 0.022, 0.0))
        parts.cone(tw(carpal), tw(finger.base), 0.011, finger.radii[0] + 0.0008)
        parts.ball(tw(finger.base), finger.radii[0] + 0.0006)
    thumb, tpoints, tframes = chains["thumb"]
    thenar_mid = tpoints[0].lerp(tpoints[1], 0.45) - tframes[0][1] * 0.006
    parts.ellipsoid(tw(thenar_mid), (pose.dir_to_world(tframes[0][0]), pose.dir_to_world(tframes[0][1]),
                                      pose.dir_to_world(tframes[0][0].cross(tframes[0][1]))),
                    (0.028, 0.0155, 0.0185))
    parts.cone(tw(Vector((0.012, 0.012, -0.004))), tw(tpoints[1]), 0.0185, 0.0145)
    for finger, points, frames in chains.values():
        for s in range(len(points) - 1):
            parts.cone(tw(points[s]), tw(points[s + 1]), finger.radii[s], finger.radii[s + 1])
            parts.ball(tw(points[s]), finger.radii[s])
        tip_d, tip_n = frames[-1]
        parts.ball(tw(points[-1] - tip_d * finger.radii[-1] * 0.35), finger.radii[-1])
        pad_point = points[-2].lerp(points[-1], 0.6) - tip_n * 0.0022
        parts.ball(tw(pad_point), finger.radii[-1] * 0.82)
    wrist = tw((0, 0, 0))
    forearm = (Vector(forearm_toward) - wrist).normalized()
    side = pose.dir_to_world(L)
    side = (side - side.project(forearm)).normalized()
    up = forearm.cross(side).normalized()
    def forearm_radii(t):
        ramp = 0.84 + 0.16 * min(1.0, t / 0.08)
        return ((0.031 + 0.011 * t ** 0.8) * ramp, (0.0215 + 0.0125 * t ** 0.8) * ramp)

    parts.tube(wrist, forearm, side, up, 0.30, forearm_radii, rings=40)
    obj = parts.to_object()
    remesh = obj.modifiers.new("Remesh", "REMESH")
    remesh.mode = "VOXEL"
    remesh.voxel_size = VOXEL
    smooth = obj.modifiers.new("Smooth", "SMOOTH")
    smooth.factor = 0.5
    smooth.iterations = PALM_SMOOTHING
    g.apply_modifiers(obj)
    return obj, chains, (wrist, forearm, side, up)


def decimate(obj, triangles):
    ratio = min(1.0, triangles / max(1, g.triangle_count(obj)))
    modifier = obj.modifiers.new("Decimate", "DECIMATE")
    modifier.ratio = ratio
    g.apply_modifiers(obj)


def nail(pose, chain, target):
    """A fingernail shell wrapped onto the distal segment and shrink-wrapped onto `target`."""
    finger, points, frames = chain
    d, n = frames[-1]
    side = d.cross(n).normalized()
    a, b = points[-2], points[-1]
    r = finger.radii[-1]
    rows, cols = 12, 13
    verts, faces = [], []
    for i in range(rows):
        u = 0.45 + 0.43 * i / (rows - 1)
        limit = 40.0 * (1.0 - max(0.0, (u - 0.76) / 0.10) ** 2 * 0.45)
        for j in range(cols):
            phi = math.radians(-limit + 2 * limit * j / (cols - 1))
            p = a.lerp(b, u) + (n * math.cos(phi) + side * math.sin(phi)) * (r + 0.0004)
            verts.append(pose.to_world(p))
    for i in range(rows - 1):
        for j in range(cols - 1):
            q = [i * cols + j, i * cols + j + 1, (i + 1) * cols + j + 1, (i + 1) * cols + j]
            faces.append(q if not pose.mirror else list(reversed(q)))
    obj = g.mesh_object("Nail", verts, faces)
    wrap = obj.modifiers.new("Wrap", "SHRINKWRAP")
    wrap.target = target
    wrap.wrap_method = "NEAREST_SURFACEPOINT"
    wrap.offset = 0.0009
    smooth = obj.modifiers.new("Smooth", "SMOOTH")
    smooth.factor = 0.5
    smooth.iterations = 4
    rewrap = obj.modifiers.new("Rewrap", "SHRINKWRAP")
    rewrap.target = target
    rewrap.wrap_method = "NEAREST_SURFACEPOINT"
    rewrap.offset = 0.0009
    solid = obj.modifiers.new("Solid", "SOLIDIFY")
    solid.thickness = 0.0005
    solid.offset = 0.0
    g.apply_modifiers(obj)
    g.fix_normals(obj)
    return obj


def sleeve(frame, mirror):
    """A knit sleeve with a ribbed cuff around the forearm, from 0.15 m past the wrist."""
    wrist, forearm, side, up = frame
    rings, segments = 22, 40
    start, end = 0.15, 0.34
    verts, faces = [], []
    for i in range(rings):
        t = i / (rings - 1)
        dist = start + (end - start) * t
        grow = (dist / 0.30)
        rx = 0.031 + 0.011 * min(grow, 1.0) + 0.0055
        ry = 0.0215 + 0.0125 * min(grow, 1.0) + 0.0055
        for j in range(segments):
            phi = 2 * math.pi * j / segments
            rib = 0.0011 * math.cos(16 * phi) if dist < start + 0.05 else 0.0004 * math.cos(16 * phi)
            fold = 0.0018 * math.sin(3 * phi + 9 * t) * min(1.0, (dist - start) / 0.06)
            radial = side * math.cos(phi) * (rx + rib + fold) + up * math.sin(phi) * (ry + rib + fold)
            verts.append(wrist + forearm * dist + radial)
    for i in range(rings - 1):
        for j in range(segments):
            j2 = (j + 1) % segments
            q = [i * segments + j, i * segments + j2, (i + 1) * segments + j2, (i + 1) * segments + j]
            faces.append(list(reversed(q)) if not mirror else q)
    obj = g.mesh_object("Sleeve", verts, faces)
    solid = obj.modifiers.new("Solid", "SOLIDIFY")
    solid.thickness = 0.003
    solid.offset = 0.0
    solid.use_rim = True
    g.apply_modifiers(obj)
    g.fix_normals(obj)
    return obj


def join(parts, name):
    g.activate(parts[0])
    for p in parts[1:]:
        p.select_set(True)
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    obj.data.name = name
    return obj


def assign(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def unity_point(v):
    return Vector((-v.x, v.z, -v.y))


def add_pinch(obj, chains, pose, frame):
    """The Pinch shape key: the thumb and index pads follow the blades from open to closed."""
    obj.shape_key_add(name="Basis", from_mix=False)
    key = obj.shape_key_add(name="Pinch", from_mix=False)
    delta = blade_outer_x(CONTACT, OPEN_DEGREES) - blade_outer_x(CONTACT, CLOSED_DEGREES)
    segments = []
    for name, (finger, points, frames) in chains.items():
        for s in range(len(points) - 1):
            segments.append((name, s, pose.to_world(points[s]), pose.to_world(points[s + 1]),
                             finger.radii[s], len(points) - 1))
    wrist, forearm, _, _ = frame
    for finger in (c[0] for c in chains.values()):
        if finger.name != "thumb":
            segments.append(("palm", 0, wrist, pose.to_world(finger.base), 0.012, 1))
    segments.append(("palm", 0, wrist, pose.to_world(Vector((0.002, 0.056, -0.002))), 0.014, 1))
    segments.append(("palm", 0, wrist, wrist + forearm * 0.34, 0.03, 1))
    weights = {"thumb": (0.05, 0.45, 1.15), "index": (0.2, 0.7, 1.15)}
    direction = {"thumb": Vector((1, 0, 0)), "index": Vector((-1, 0, 0))}
    sigma = 0.0035
    for i, v in enumerate(obj.data.vertices):
        p = unity_point(obj.matrix_world @ v.co)
        best = []
        for name, s, a, b, r, count in segments:
            ab = b - a
            t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
            dist = max(0.0, (p - a.lerp(b, t)).length - r)
            best.append((dist, name, s, t))
        best.sort(key=lambda e: e[0])
        total, move = 0.0, Vector((0, 0, 0))
        for dist, name, s, t in best[:4]:
            w = math.exp(-(dist / sigma) ** 2)
            total += w
            if name in weights:
                ramp = weights[name]
                lo = ramp[s - 1] if s > 0 else 0.0
                amount = lo + (ramp[s] - lo) * t
                move += direction[name] * delta * amount * w
        if total > 1e-4:
            move /= total
            key.data[i].co = v.co + g.to_blender(move) - g.to_blender(Vector((0, 0, 0)))
    obj.data.update()


def build_hand(name, pose, forearm_toward, skin, nail_mat, sleeve_mat, triangles, pinch, keys=()):
    volume, chains, frame = build_volume(name, pose, forearm_toward)
    decimate(volume, triangles)
    g.fix_normals(volume)
    assign(volume, skin)
    g.shade_smooth(volume, 180.0)
    pieces = [volume]
    for chain in chains.values():
        nail_obj = nail(pose, chain, volume)
        assign(nail_obj, nail_mat)
        g.shade_smooth(nail_obj, 60.0)
        pieces.append(nail_obj)
    sleeve_obj = sleeve(frame, pose.mirror)
    assign(sleeve_obj, sleeve_mat)
    g.shade_smooth(sleeve_obj, 60.0)
    pieces.append(sleeve_obj)
    obj = join(pieces, name)
    if pinch:
        add_pinch(obj, chains, pose, frame)
    for key_name, target, moving in keys:
        add_flex_key(obj, pose, target, key_name, moving)
    print("HAND", name, "triangles", g.triangle_count(obj))
    return obj


def build():
    g.reset_scene()
    skin = g.material("Skin", SKIN, roughness=0.65)
    nail_mat = g.material("Nail", NAIL, roughness=0.35)
    sleeve_mat = g.material("Sleeve", SLEEVE, roughness=0.9)
    root = g.empty("Hands")
    right = build_hand("RightHand", solve_grip(), (0.20, -0.33, -0.40), skin, nail_mat, sleeve_mat,
                       RIGHT_TRIANGLES, True)
    left = build_hand("LeftHand", relaxed_left(), (-0.72, -0.34, -0.38), skin, nail_mat, sleeve_mat,
                      LEFT_TRIANGLES, False)
    # The tool grips, each in its own grip frame; HeldToolView moves them onto each tool's grip points.
    pistol = grip_frame_pose(POWER_FLEX, "pistol")
    grips = [
        build_hand("RightPistol", pistol, (0.09, -0.22, -0.34), skin, nail_mat, sleeve_mat, RIGHT_TRIANGLES, False,
                   keys=[("Trigger", grip_frame_pose(TRIGGER_FLEX, "pistol"), ("index",))]),
        build_hand("RightWand", grip_frame_pose(POWER_FLEX, "wand"), (0.12, -0.16, -0.36), skin, nail_mat, sleeve_mat, RIGHT_TRIANGLES, False,
                   keys=[("Trigger", grip_frame_pose(TRIGGER_FLEX, "wand"), ("index",))]),
        build_hand("LeftWand", grip_frame_pose(POWER_FLEX, "wand_left", mirror=True), (-0.12, -0.16, -0.36), skin, nail_mat, sleeve_mat, LEFT_TRIANGLES, False),
        build_hand("LeftPistol", grip_frame_pose(POWER_FLEX, "pistol_left", mirror=True), (-0.09, -0.22, -0.34), skin, nail_mat, sleeve_mat, LEFT_TRIANGLES, False),
        build_hand("RightOpen", open_pose(), (0.06, -0.2, -0.36), skin, nail_mat, sleeve_mat, RIGHT_TRIANGLES, False),
    ]
    for obj in (right, left, *grips):
        obj.parent = root
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "Hands.blend"))
    print("FBX", g.export_fbx("Hands", root))
    shot = g.argument("preview")
    if shot:
        tweezers = argument_tweezers()
        g.preview(shot, (-0.28, 0.30, -0.50), (-0.28, 0.30, 0.50))
        g.preview(shot.replace(".png", "_zoom.png"), (-0.28, 0.30, -0.50), (0.02, 0.01, 0.06), 18.0)
        g.preview(shot.replace(".png", "_close.png"), (0.12, 0.14, -0.04), (0.01, 0.02, 0.07), 40.0)
        g.preview(shot.replace(".png", "_under.png"), (-0.10, -0.12, 0.10), (0.01, 0.02, 0.06), 40.0)
        if tweezers:
            for obj in tweezers:
                bpy.data.objects.remove(obj)


def argument_tweezers():
    """Appends the tweezers model for previews only, after the hands are saved and exported."""
    path = os.path.join(os.path.dirname(__file__), "..", "tweezers", "Tweezers.blend")
    if not os.path.exists(path):
        return []
    with bpy.data.libraries.load(path) as (src, dst):
        dst.objects = [n for n in src.objects]
    linked = []
    for obj in dst.objects:
        if obj is not None:
            bpy.context.scene.collection.objects.link(obj)
            linked.append(obj)
    return linked


build()
