"""Hand-built room kit designs: the sports car, the bean bags and the boy's room (docs/specs/26-house-art.md section 4.12.4).

Each function is a details.py hook: (builder, parts). Coordinates are Unity meters in the
piece's frame; the furniture faces -z, so drawer fronts, the bed's foot and a chair's seat
front are at -z.
"""

import math

from mathutils import Vector


def smooth(keys, x):
    """A monotone cubic (Fritsch-Carlson) through [(x, value), ...]: smooth, and never overshooting a key, so a body line has no ripples."""
    xs = [k[0] for k in keys]
    ys = [k[1] for k in keys]
    if x <= xs[0]:
        return ys[0]
    if x >= xs[-1]:
        return ys[-1]
    n = len(keys)
    d = [(ys[i + 1] - ys[i]) / (xs[i + 1] - xs[i]) for i in range(n - 1)]
    m = [d[0]] + [0.0 if d[i - 1] * d[i] <= 0 else (d[i - 1] + d[i]) / 2 for i in range(1, n - 1)] + [d[-1]]
    for i in range(n - 1):
        if d[i] == 0:
            m[i] = m[i + 1] = 0.0
            continue
        a, b = m[i] / d[i], m[i + 1] / d[i]
        h = a * a + b * b
        if h > 9:
            t = 3 / math.sqrt(h)
            m[i], m[i + 1] = t * a * d[i], t * b * d[i]
    for i in range(n - 1):
        if xs[i] <= x <= xs[i + 1]:
            h = xs[i + 1] - xs[i]
            t = (x - xs[i]) / h
            return ((2 * t ** 3 - 3 * t ** 2 + 1) * ys[i] + (t ** 3 - 2 * t ** 2 + t) * h * m[i]
                    + (-2 * t ** 3 + 3 * t ** 2) * ys[i + 1] + (t ** 3 - t ** 2) * h * m[i + 1])
    return ys[-1]


def superellipse(cx, cy, half_w, half_h, power, points, z, top_w=None, start=0.0, end=2 * math.pi, closed=True):
    """Points of a rounded section in the xy plane at depth z; above center it narrows to `top_w`."""
    ring = []
    count = points if closed else points + 1
    for k in range(count):
        a = start + (end - start) * k / points
        c, s = math.cos(a), math.sin(a)
        x = math.copysign(abs(c) ** (2 / power), c)
        y = math.copysign(abs(s) ** (2 / power), s)
        w = half_w if top_w is None or y < 0 else half_w + (top_w - half_w) * y
        ring.append((cx + x * w, cy + y * half_h, z))
    return ring


def plan_slab(b, cx, cz, half_x, half_z, y0, y1, material, power=6.0, points=48):
    """A flat slab whose plan is a rounded rectangle, from height y0 to y1."""
    rings = []
    for y in (y0, y1):
        ring = []
        for k in range(points):
            a = 2 * math.pi * k / points
            c, s = math.cos(a), math.sin(a)
            ring.append((cx + math.copysign(abs(c) ** (2 / power), c) * half_x, y, cz + math.copysign(abs(s) ** (2 / power), s) * half_z))
        rings.append(ring)
    b.loft(rings, material)


def star(b, center, radius, depth, material, facing="z", points=5):
    """A five-point star `depth` thick, facing -z (a wall emblem) or +y (lying flat)."""
    rings = []
    for offset in (0.0, depth):
        ring = []
        for k in range(points * 2):
            a = math.pi / 2 + math.pi * k / points
            r = radius if k % 2 == 0 else radius * 0.42
            u, v = r * math.cos(a), r * math.sin(a)
            if facing == "z":
                ring.append((center[0] + u, center[1] + v, center[2] - offset))
            else:
                ring.append((center[0] + u, center[1] + offset, center[2] + v))
        rings.append(ring)
    b.loft(rings, material)


def pillow(b, center, size, material, pitch=0.0, yaw=0.0):
    """A plump pillow: a rounded square cushion pinched thin at its seams."""
    sx, sy, sz = size[0] / 2, size[1] / 2, size[2] / 2
    cp, sp = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    cyw, syw = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))

    def shape(d):
        x = math.copysign(abs(d.x) ** 0.6, d.x)
        y = math.copysign(abs(d.y) ** 0.6, d.y)
        edge = max(abs(x), abs(y))
        z = d.z * (1 - 0.75 * edge ** 4)
        px, py, pz = x * sx, y * sy, z * sz
        py, pz = py * cp - pz * sp, py * sp + pz * cp
        px, pz = px * cyw + pz * syw, -px * syw + pz * cyw
        return (center[0] + px, center[1] + py, center[2] + pz)

    b.blob(shape, material)


def knob(b, x, y, z, material="Steel", radius=0.018):
    b.cylinder((x, y, z - 0.012), radius, 0.024, material, axis="z", bevel=0.004)


def drawer(b, cx, cy, z, w, h, material, knobs=1):
    """A shaker drawer front on the face at z: a slab, a raised center panel and round knobs."""
    b.box((cx, cy, z - 0.01), (w, h, 0.02), material, bevel=0.004)
    b.box((cx, cy, z - 0.022), (w - 0.07, h - 0.07, 0.008), material, bevel=0.003)
    for k in range(knobs):
        kx = cx if knobs == 1 else cx + (k - (knobs - 1) / 2) * w * 0.5
        knob(b, kx, cy, z - 0.026)


def tapered_leg(b, x, z, y0, y1, material, r0=0.022, r1=0.014):
    b.lathe((x, 0.0, z), [(0.0, y0), (r1, y0), (r0, y1), (0.0, y1)], material, segments=16)


# ---------------------------------------------------------------- the sports car

WHEEL_Z = (1.35, -1.35)
WHEEL_R = 0.34


def car_body_section(z, points=48, start=0.0, end=2 * math.pi, closed=True):
    """The body's cross-section at z: a rounded box whose fenders rise above a lower hood between them, cut from below by a round arch at each wheel."""
    width = [(-2.2, 0.86), (-1.9, 0.95), (-1.35, 0.99), (-0.7, 0.955), (0.6, 0.95), (1.35, 0.985), (1.9, 0.9), (2.22, 0.72)]
    fender = [(-2.2, 0.72), (-1.9, 0.82), (-1.35, 0.88), (-0.8, 0.84), (0.0, 0.8), (0.8, 0.79), (1.35, 0.8), (1.8, 0.66), (2.08, 0.52), (2.22, 0.42)]
    dip = [(-2.2, 0.0), (-1.6, 0.04), (-1.0, 0.03), (0.9, 0.04), (1.4, 0.08), (2.22, 0.05)]
    base = [(-2.2, 0.3), (-1.95, 0.2), (1.9, 0.2), (2.22, 0.29)]
    bottom = smooth(base, z)
    arch = WHEEL_R + 0.06
    for wz in WHEEL_Z:
        d = abs(z - wz)
        if d < arch:
            bottom = max(bottom, WHEEL_R + math.sqrt(arch * arch - d * d) * 0.98)
    top = smooth(fender, z)
    bottom = min(bottom, top - 0.1)
    half_w, sink = smooth(width, z), smooth(dip, z)
    ring = []
    for x, y, zz in superellipse(0.0, (bottom + top) / 2, half_w, (top - bottom) / 2, 3.6, points, z, start=start, end=end, closed=closed):
        if y > (bottom + top) / 2:
            y -= sink * max(0.0, 1 - (x / half_w) ** 2) * ((y - (bottom + top) / 2) / ((top - bottom) / 2))
        ring.append((x, y, zz))
    return ring


def rounded_ends(rings, length):
    """Closes a loft's two ends with a rounded nose: rings shrinking toward each end's center over `length` meters."""
    def shrink(ring, k, dz):
        cx = sum(p[0] for p in ring) / len(ring)
        cy = sum(p[1] for p in ring) / len(ring)
        return [(cx + (p[0] - cx) * k, cy + (p[1] - cy) * k, p[2] + dz) for p in ring]

    steps = [(math.sin(math.radians(a)), length * (1 - math.cos(math.radians(a)))) for a in (20, 40, 60, 75, 88)]
    front = [shrink(rings[-1], math.cos(math.asin(s)) ** 0.5, dz) for s, dz in steps]
    back = [shrink(rings[0], math.cos(math.asin(s)) ** 0.5, -dz) for s, dz in steps]
    return list(reversed(back)) + rings + front


def surface_patch(z0, z1, a0, a1, lift, steps=10, points=8):
    """A strip of the body surface between z0 and z1 and section angles a0 to a1 (degrees), lifted `lift` off it."""
    rings = []
    for i in range(steps + 1):
        z = z0 + (z1 - z0) * i / steps
        section = car_body_section(z, points=points, start=math.radians(a0), end=math.radians(a1), closed=False)
        full = car_body_section(z)
        cy = sum(p[1] for p in full) / len(full)
        ring = []
        for x, y, zz in section:
            dx, dy = x, y - cy
            n = math.hypot(dx, dy) or 1.0
            ring.append((x + dx / n * lift, y + dy / n * lift, zz + lift * 0.5))
        rings.append(ring)
    return rings


def sports_car(b, parts):
    """A hand-built low sports car in the graybox's 4.4 by 1.94 m footprint: a body lofted through 96 monotone-curve sections with fenders rising over round wheel arches, a tinted glass cabin under a painted roof, flush wraparound lights, a slim rear wing, mirrors, and rounded tires on open five-spoke rims."""
    steps = 96
    rings = [car_body_section(-2.2 + 4.42 * i / steps) for i in range(steps + 1)]
    b.loft(rounded_ends(rings, 0.1), "CarPaint")
    # Headlights and tail lights are patches of the body's own surface, 4 mm proud, so they sit flush.
    b.loft(surface_patch(1.9, 2.15, 14, 42, 0.004), "HouseEmissive", cap=False, closed=False)
    b.loft(surface_patch(1.9, 2.15, 138, 166, 0.004), "HouseEmissive", cap=False, closed=False)
    b.loft(surface_patch(-2.19, -2.0, 18, 162, 0.004, points=24), "TailLight", cap=False, closed=False)
    cabin_top = [(-1.35, 0.76), (-0.95, 0.97), (-0.35, 1.08), (0.15, 1.07), (0.55, 0.94), (1.0, 0.74)]
    base_y = 0.7
    cabin = []
    for i in range(41):
        z = -1.35 + 2.35 * i / 40
        h = smooth(cabin_top, z)
        cabin.append(superellipse(0.0, base_y + (h - base_y) / 2, 0.8, (h - base_y) / 2, 3.0, 40, z, top_w=0.58))
    b.loft(cabin, "CarGlass")
    roof = []
    for i in range(21):
        z = -0.85 + 1.2 * i / 20
        h = smooth(cabin_top, z)
        half = (h - base_y) / 2
        outer = superellipse(0.0, base_y + half, 0.806, half + 0.006, 3.0, 20, z, top_w=0.586, start=math.radians(32), end=math.radians(148), closed=False)
        inner = superellipse(0.0, base_y + half, 0.79, half - 0.006, 3.0, 20, z, top_w=0.57, start=math.radians(32), end=math.radians(148), closed=False)
        roof.append(outer + list(reversed(inner)))
    b.loft(roof, "CarPaint")
    for side in (-1, 1):
        b.box((side * 0.88, 0.86, 0.78), (0.04, 0.07, 0.15), "CarPaint", bevel=0.018)
        b.box((side * 0.84, 0.83, 0.8), (0.07, 0.022, 0.04), "Soot", bevel=0.006)
        b.cylinder((side * 0.32, 0.25, -2.15), 0.045, 0.12, "Steel", axis="z", bevel=0.006)
    b.box((0, 0.29, 2.1), (1.0, 0.09, 0.12), "Soot", bevel=0.035)
    b.box((0, 0.24, -2.07), (1.3, 0.09, 0.18), "Soot", bevel=0.035)
    b.box((0, 0.95, -1.98), (1.5, 0.022, 0.24), "CarPaint", bevel=0.01, pitch=-5)
    for side in (-1, 1):
        b.box((side * 0.5, 0.86, -1.96), (0.028, 0.14, 0.08), "Soot", bevel=0.008)
        b.box((side * 0.75, 0.95, -1.98), (0.018, 0.08, 0.28), "Soot", bevel=0.006)
    for x in (-0.835, 0.835):
        side = 1 if x > 0 else -1
        for z in WHEEL_Z:
            tire = [(0.24, -0.13), (0.29, -0.145), (0.325, -0.125), (WHEEL_R, -0.065), (WHEEL_R, 0.065), (0.325, 0.125), (0.29, 0.145), (0.24, 0.13)]
            around = []
            for k in range(48):
                a = 2 * math.pi * k / 48
                around.append([(x + w, 0.34 + r * math.sin(a), z + r * math.cos(a)) for r, w in tire])
            b.loft([list(r) for r in zip(*around)], "Soot", cap=False)
            rim = [(0.2, -0.05), (0.24, -0.05), (0.24, 0.12), (0.2, 0.12)]
            ring = []
            for k in range(40):
                a = 2 * math.pi * k / 40
                ring.append([(x + side * w, 0.34 + r * math.sin(a), z + r * math.cos(a)) for r, w in rim])
            b.loft([list(r) for r in zip(*ring)] + [[ring[k][0] for k in range(40)]], "Steel", cap=False)
            b.cylinder((x + side * 0.04, 0.34, z), 0.2, 0.02, "Soot", axis="x")
            for k in range(5):
                a = 2 * math.pi * k / 5
                b.box((x + side * 0.115, 0.34 + 0.115 * math.sin(a), z + 0.115 * math.cos(a)), (0.022, 0.04, 0.17), "Steel", bevel=0.008, pitch=-math.degrees(a))
            b.cylinder((x + side * 0.12, 0.34, z), 0.045, 0.03, "Steel", axis="x", bevel=0.008)


# ---------------------------------------------------------------- the bean bag

def bean_bag(b, parts):
    """A slumped fabric sack: wide at its base, a seat sagging into its front, its back pushed up, soft wrinkles round its sides."""
    material = parts[0]["mat"]
    height, half_w = 0.7, 0.5

    def shape(d):
        t = (d.y + 1) / 2
        lift = t if t > 0.22 else 0.22 * (t / 0.22) ** 2
        spread = 1 + 0.18 * (1 - t) ** 2
        angle = math.atan2(d.z, d.x)
        wrinkle = 1 + 0.03 * math.sin(7 * angle + 5 * d.y) * (1 - abs(d.y))
        x = d.x * half_w * spread * wrinkle
        z = d.z * half_w * spread * wrinkle + 0.04
        y = lift * height
        y -= 0.2 * max(0.0, d.y) * math.exp(-((d.x ** 2) + (d.z + 0.25) ** 2) / 0.25)
        y += 0.12 * max(0.0, d.z) * max(0.0, d.y)
        return (x, max(y, 0.0), z)

    b.blob(shape, material)


# ---------------------------------------------------------------- the boy's room (and the girl's, which shares its build)

def kids_bed(b, parts):
    """A kid's bed: an oak frame on short legs, a mattress, a thick duvet draped over it with a folded-back sheet, two plump pillows and an accent cushion against a tall channel-tufted headboard with a star."""
    frame, accent, duvet, cushion = parts[1]["mat"], parts[4]["mat"], parts[5]["mat"], parts[9]["mat"]
    headboard = parts[3]["mat"]
    b.box((0, 0.24, -0.04), (1.7, 0.2, 2.15), frame, bevel=0.02)
    for x in (-0.78, 0.78):
        for z in (-1.04, 0.96):
            tapered_leg(b, x, z, 0.0, 0.14, "DarkWood", 0.03, 0.022)
    b.box((0, 0.44, -0.02), (1.56, 0.2, 2.02), "CurtainFabric", bevel=0.06, segments=3)
    rings = []
    for i in range(41):
        z = -1.1 + 1.68 * i / 40
        end = min(1.0, (z + 1.1) / 0.08, (0.58 - z) / 0.06)
        end = max(end, 0.25)
        top = 0.62 + 0.012 * math.sin(z * 6.5) + 0.03 * end
        rings.append(superellipse(0.0, (0.36 + top) / 2, 0.84 * (0.94 + 0.06 * end), (top - 0.36) / 2 * (0.6 + 0.4 * end), 5.0, 36, z))
    b.loft(rings, duvet)
    b.box((0, 0.66, 0.46), (1.7, 0.05, 0.22), "CurtainFabric", bevel=0.024, segments=3)
    for x in (-0.38, 0.38):
        pillow(b, (x, 0.8, 0.84), (0.7, 0.44, 0.17), "CurtainFabric", pitch=-14)
    pillow(b, (0, 0.76, 0.68), (0.44, 0.32, 0.13), cushion, pitch=-10)
    b.box((0, 0.66, 1.08), (1.84, 1.3, 0.07), frame, bevel=0.02)
    for k in range(6):
        x = -0.7 + 0.28 * k
        b.box((x, 0.88, 1.03), (0.27, 0.78, 0.07), headboard, bevel=0.03, segments=3)
    star(b, (0, 1.12, 0.995), 0.13, 0.02, accent)


def kids_nightstand(b, parts):
    """A nightstand on tapered legs: an oak case, an overhanging top and two shaker drawers with knobs."""
    wood = parts[0]["mat"]
    b.box((0, 0.33, 0.01), (0.53, 0.46, 0.42), wood, bevel=0.012)
    b.box((0, 0.58, 0.0), (0.58, 0.035, 0.46), wood, bevel=0.01)
    for x in (-0.23, 0.23):
        for z in (-0.17, 0.17):
            tapered_leg(b, x, z, 0.0, 0.1, "DarkWood")
    for y in (0.46, 0.22):
        drawer(b, 0, y, -0.2, 0.47, 0.2, "DarkWood")


def kids_dresser(b, parts):
    """A six-drawer dresser on tapered legs, its top row in the room's color."""
    wood = parts[0]["mat"]
    top_row = parts[10]["mat"]
    b.box((0, 0.5, 0.01), (1.58, 0.82, 0.47), wood, bevel=0.012)
    b.box((0, 0.93, 0.0), (1.64, 0.04, 0.52), wood, bevel=0.012)
    for x in (-0.72, 0.72):
        for z in (-0.19, 0.19):
            tapered_leg(b, x, z, 0.0, 0.1, "DarkWood", 0.026, 0.016)
    for row, y in enumerate((0.23, 0.495, 0.765)):
        for x in (-0.39, 0.39):
            drawer(b, x, y, -0.225, 0.74, 0.24, top_row if row == 2 else "DarkWood", knobs=2)


def kids_desk(b, parts):
    """A writing desk: an oak top on tapered legs, a drawer box under it with a colored front."""
    top, front = parts[0]["mat"], parts[6]["mat"]
    b.box((0, 0.74, 0), (1.4, 0.04, 0.65), top, bevel=0.01)
    for x in (-0.64, 0.64):
        for z in (-0.27, 0.27):
            tapered_leg(b, x, z, 0.0, 0.72, "DarkWood", 0.026, 0.018)
    b.box((0, 0.67, 0.01), (0.6, 0.1, 0.55), top, bevel=0.008)
    drawer(b, 0, 0.665, -0.27, 0.56, 0.09, front)


def kids_chair(b, parts):
    """A desk chair: a cushioned seat, turned legs, round back posts and a curved backrest."""
    seat = parts[4]["mat"]
    b.box((0, 0.425, 0), (0.44, 0.03, 0.44), "DarkWood", bevel=0.008)
    b.box((0, 0.46, -0.01), (0.42, 0.05, 0.42), seat, bevel=0.022, segments=3)
    for x in (-0.19, 0.19):
        for z in (-0.19, 0.19):
            tapered_leg(b, x, z, 0.0, 0.41, "DarkWood", 0.02, 0.014)
        b.cylinder((x, 0.66, 0.2), 0.016, 0.48, "DarkWood", bevel=0.004)
    arc = []
    for i in range(13):
        a = math.radians(-24 + 48 * i / 12)
        arc.append((0.55 * math.sin(a), 0.0, 0.2 + 0.55 * (1 - math.cos(a)) * 0.5))
    rings = []
    for y in (0.66, 0.86):
        outer = [(x, y, z + 0.015) for x, _, z in arc]
        inner = [(x, y, z - 0.015) for x, _, z in reversed(arc)]
        rings.append(outer + inner)
    b.loft(rings, seat)


def kids_lamp(b, parts):
    """A bedside lamp: a turned ceramic base, a brass stem and a tapered linen drum shade."""
    b.lathe((0, 0, 0), [(0.0, 0.0), (0.09, 0.0), (0.09, 0.02), (0.075, 0.05), (0.085, 0.14), (0.065, 0.25), (0.03, 0.3), (0.0, 0.3)], "Frame")
    b.cylinder((0, 0.33, 0), 0.012, 0.08, "Steel", bevel=0.002)
    b.lathe((0, 0, 0), [(0.18, 0.34), (0.19, 0.34), (0.14, 0.6), (0.13, 0.6)], "LampShade")


def boy_closet(b, parts):
    """The boy's wardrobe: the graybox's case, rod and base, with three bypass shaker doors in hero blue, white rails and long brass-free steel bar pulls."""
    for part in parts:
        if part["mat"] in ("Wood", "Soot", "DarkWood") or (part["mat"] == "Steel" and part["m"][0] > 1.0):
            b.part(part)
    for x, z in ((-1.313, -0.27), (0.0, -0.235), (1.313, -0.27)):
        b.box((x, 1.205, z), (1.32, 2.24, 0.025), "HeroBlue", bevel=0.004)
        face = z - 0.0125
        for sx in (-1, 1):
            b.box((x + sx * 0.6, 1.205, face - 0.006), (0.1, 2.24, 0.012), "Frame", bevel=0.003)
        for y, h in ((2.27, 0.1), (0.14, 0.16), (1.25, 0.1)):
            b.box((x, y, face - 0.006), (1.1, h, 0.012), "Frame", bevel=0.003)
        b.box((x + 0.5, 1.05, face - 0.03), (0.02, 0.4, 0.02), "Steel", bevel=0.006)
        for y in (0.86, 1.24):
            b.box((x + 0.5, y, face - 0.018), (0.02, 0.02, 0.03), "Steel", bevel=0.004)


def kids_rug(b, parts):
    """A soft rounded rug: a cozy border, a field in the room's color, an inner band and a star in its middle."""
    field = parts[1]["mat"]
    plan_slab(b, 0, 0, 1.6, 1.3, 0.0, 0.016, "Carpet")
    plan_slab(b, 0, 0, 1.42, 1.12, 0.016, 0.02, field)
    plan_slab(b, 0, 0, 1.0, 0.72, 0.02, 0.022, "CurtainFabric")
    plan_slab(b, 0, 0, 0.92, 0.64, 0.022, 0.024, field)
    star(b, (0, 0.024, 0), 0.42, 0.003, "HeroGold" if field == "HeroBlue" else "SplashYellow", facing="y")
