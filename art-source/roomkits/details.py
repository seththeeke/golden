"""Hand-built designs that replace the default rebuild of a room kit type (docs/specs/26-house-art.md section 4.12).

HOOKS maps (kit, type) to a function(builder, parts); kit "*" matches any kit. A hook must
draw every part it is given, in the part's own frame, so the model still fills the graybox.
"""

from mathutils import Vector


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


HOOKS = {
    ("Doors", "Panel"): pocket_door,
}

for _letter in ("", "B", "C", "D", "E", "F", "G"):
    HOOKS[("GameRoom", "GamePoster" + _letter)] = poster
