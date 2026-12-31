"""Hand-built designs that replace the default rebuild of a room kit type (docs/specs/26-house-art.md section 4.12).

HOOKS maps (kit, type) to a function(builder, parts); kit "*" matches any kit. A hook must
draw every part it is given, in the part's own frame, so the model still fills the graybox.
"""

import math

from mathutils import Matrix, Vector

import handmade


def part_size(part):
    m = part["m"]
    return [Vector((m[c * 4], m[c * 4 + 1], m[c * 4 + 2])).length for c in range(3)], (m[12], m[13], m[14])


def pocket_door(b, parts):
    """A shaker pocket door: a slab with raised stiles and rails on both faces and round brass edge pulls."""
    (w, h, t), (cx, cy, cz) = part_size(parts[0])
    b.box((cx, cy, cz), (w, h, t), "Door", bevel=0.003)
    stile, top, middle, bottom, rise = 0.11, 0.11, 0.15, 0.2, 0.006
    for side in (-1, 1):
        z = cz + side * (t / 2 + rise / 2)
        for x in (-1, 1):
            b.box((cx + x * (w / 2 - stile / 2), cy, z), (stile, h, rise), "Door", bevel=0.002)
        inner = w - 2 * stile
        for y, height in ((h / 2 - top / 2, top), (-h / 2 + bottom / 2, bottom), (-h * 0.04, middle)):
            b.box((cx, cy + y, z), (inner, height, rise), "Door", bevel=0.002)
        for x in (-1, 1):
            b.cylinder((cx + x * (w / 2 - 0.06), cy - h * 0.02, cz + side * (t / 2 + 0.002)), 0.03, 0.004, "Bronze", axis="z")


def poster(b, parts):
    """A framed poster: the graybox's flat colored sheet becomes a kit painting."""
    for part in parts:
        if part["mat"] != "Frame":
            part = dict(part, mat="Canvas")
        b.part(part)


def _lerp_table(table, z):
    """Piecewise-linear value at `z` from [(z, value), ...] sorted by z."""
    for (z0, v0), (z1, v1) in zip(table, table[1:]):
        if z0 <= z <= z1:
            t = (z - z0) / (z1 - z0)
            t = t * t * (3 - 2 * t)
            return v0 + (v1 - v0) * t
    return table[0][1] if z < table[0][0] else table[-1][1]


def _section(z, half_width, bottom, top, points=28, power=4.0, top_width=None):
    """A rounded-box cross-section of the car at `z` (a superellipse), narrowing to `top_width` at the top."""
    ring = []
    mid = (bottom + top) / 2
    half = (top - bottom) / 2
    for k in range(points):
        a = 2 * math.pi * k / points
        c, s = math.cos(a), math.sin(a)
        x = math.copysign(abs(c) ** (2 / power), c)
        y = math.copysign(abs(s) ** (2 / power), s)
        w = half_width if top_width is None or y < 0 else half_width + (top_width - half_width) * y
        ring.append((x * w, mid + y * half, z))
    return ring


def sports_car(b, parts):
    """A low, curved sports car over the graybox's: a lofted body with wheel arches, a glass canopy and roof, five-spoke wheels; its lights, wing, splitter and exhausts keep the graybox's parts."""
    wheels_z = (1.35, -1.35)
    width = [(-2.2, 0.9), (-1.8, 0.96), (1.6, 0.96), (2.2, 0.84)]
    top = [(-2.21, 0.7), (-1.6, 0.8), (-1.0, 0.8), (0.9, 0.72), (1.4, 0.64), (2.0, 0.5), (2.21, 0.42)]
    rings = []
    steps = 48
    for i in range(steps + 1):
        z = -2.2 + 4.4 * i / steps
        bottom = 0.14
        for wz in wheels_z:
            d = abs(z - wz)
            if d < 0.42:
                bottom = max(bottom, 0.14 + 0.5 * math.sqrt(max(0.0, 1 - (d / 0.42) ** 2)))
        rings.append(_section(z, _lerp_table(width, z), bottom, _lerp_table(top, z)))
    b.loft(rings, "CarPaint")
    canopy_top = [(-1.7, 0.78), (-1.2, 0.98), (-0.5, 1.1), (0.2, 1.08), (0.9, 0.73)]
    canopy = []
    for i in range(25):
        z = -1.7 + 2.6 * i / 24
        canopy.append(_section(z, 0.76, 0.62, _lerp_table(canopy_top, z), points=24, power=3.0, top_width=0.56))
    b.loft(canopy, "Glass")
    for x in (-0.835, 0.835):
        for z in wheels_z:
            side = 1 if x > 0 else -1
            b.cylinder((x, 0.34, z), 0.34, 0.28, "Soot", axis="x", bevel=0.05)
            b.cylinder((x + side * 0.135, 0.34, z), 0.23, 0.02, "Steel", axis="x", bevel=0.004)
            b.cylinder((x + side * 0.15, 0.34, z), 0.05, 0.02, "Steel", axis="x")
            for k in range(5):
                a = 2 * math.pi * k / 5
                b.box((x + side * 0.15, 0.34 + 0.12 * math.sin(a), z + 0.12 * math.cos(a)), (0.02, 0.04, 0.22), "Steel", bevel=0.005, pitch=-math.degrees(a))
    for part in parts:
        mesh, mat = part["mesh"], part["mat"]
        if mat in ("CarPaint", "Glass") or (mesh == "Cylinder" and mat == "Soot"):
            continue
        if mesh == "Cylinder" and mat == "Steel" and abs(part["m"][13] - 0.34) < 0.01:
            continue
        (sx, _, _), (px, _, _) = part_size(part)
        if mesh == "Cube" and sx < 0.03 and abs(px) > 0.9:
            continue
        b.part(part)


def pool_basin(b, parts):
    """The pool's walls and floors in pale aqua pool tile."""
    for part in parts:
        b.part(dict(part, mat="PoolTile") if part["mat"] == "Tile" else part)


def _water_curtain(b, radius_top, radius_bottom, y_top, y_bottom):
    """An open falling sheet of water from a bowl's lip, flaring as it falls; its UVs run down it, so the water shader's flow falls."""
    rings = []
    steps = 6
    for i in range(steps + 1):
        t = i / steps
        y = y_top + (y_bottom - y_top) * t
        r = radius_top + (radius_bottom - radius_top) * (t ** 0.6)
        ring = []
        for k in range(40):
            a = 2 * math.pi * k / 40
            ring.append((r * math.cos(a), y, r * math.sin(a)))
        rings.append(ring)
    b.loft(rings, "FountainWater", cap=False)


def fountain(b, parts):
    """The tiered fountain with flowing water: the basin, both bowls brimming, water falling from each bowl's lip and a jet over the finial."""
    for part in parts:
        b.part(dict(part, mat="FountainWater") if part["mat"] == "PoolWater" else part)
    b.cylinder((0, 1.43, 0), 0.95, 0.01, "FountainWater", bevel=0.0)
    b.cylinder((0, 2.1, 0), 0.52, 0.01, "FountainWater", bevel=0.0)
    _water_curtain(b, 1.0, 1.12, 1.42, 0.47)
    _water_curtain(b, 0.56, 0.66, 2.09, 1.44)
    _water_curtain(b, 0.03, 0.14, 2.95, 2.62)
    b.cylinder((0, 2.78, 0), 0.025, 0.36, "FountainWater", bevel=0.0)


HOOKS = {
    ("Doors", "Panel"): pocket_door,
    ("Garage", "SportsCar"): handmade.sports_car,
    ("Garden", "Fountain"): fountain,
}

for _letter in ("", "B", "C", "D", "E", "F", "G"):
    HOOKS[("GameRoom", "GamePoster" + _letter)] = poster

for _basin in ("BasinSouth", "BasinWest", "BasinFloorDeep", "BasinFloorShallow", "BasinFloorSlope"):
    HOOKS[("Pool", _basin)] = pool_basin

for _letter in ("", "B", "C", "D"):
    HOOKS[("GameRoom", "BeanBag" + _letter)] = handmade.bean_bag
for _kid in ("Boy", "Girl"):
    HOOKS[("KidsWing", _kid + "Bed")] = handmade.kids_bed
    HOOKS[("KidsWing", _kid + "Nightstand")] = handmade.kids_nightstand
    HOOKS[("KidsWing", _kid + "Dresser")] = handmade.kids_dresser
    HOOKS[("KidsWing", _kid + "Desk")] = handmade.kids_desk
    HOOKS[("KidsWing", _kid + "DeskChair")] = handmade.kids_chair
    HOOKS[("KidsWing", _kid + "Lamp")] = handmade.kids_lamp
    HOOKS[("KidsWing", _kid + "Rug")] = handmade.kids_rug
HOOKS[("KidsWing", "BoyCloset")] = handmade.boy_closet
