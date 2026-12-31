"""Builds the InteriorDoor model (docs/specs/26-house-art.md section 4.6).

Run: blender -b --factory-startup --python art-source/interiordoor/build.py
Writes art-source/interiordoor/InteriorDoor.blend and game/Assets/Art/Models/InteriorDoor/InteriorDoor.fbx.
Frame: a side-wall door's root, origin on the floor at the wall's center; the opening's width along z, the room side at +x. A door on the east wall mirrors it in x. The leaf, the lever and the casing on the room side.
"""

import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))


def build():
    g.reset_scene()

    white = g.material("DoorWhite", 0xF4F2EC, roughness=0.42)
    nickel = g.material("Nickel", 0xB9BCC0, roughness=0.3, metallic=1.0)
    w, h, t = 0.9144, 2.4384, 0.045
    parts = [s.box((0, h / 2, 0), (t * 0.7, h, w - 0.006), white, bevel=0.003)]
    stile = 0.12
    for side in (1, -1):
        parts.append(s.box((0, h / 2, side * (w / 2 - stile / 2 - 0.003)), (t, h, stile), white, bevel=0.004))
    for y in (0.12, 1.05, h - 0.1):
        parts.append(s.box((0, y, 0), (t, 0.16 if y > 0.2 else 0.24, w - 2 * stile), white, bevel=0.004))
    hz = 0.337
    for side in (1, -1):
        parts.append(s.cylinder((side * 0.035, 1.0, hz), 0.028, 0.012, nickel, axis="x", segments=20))
        parts.append(s.cylinder((side * 0.05, 1.0, hz), 0.009, 0.03, nickel, axis="x", segments=12))
        parts.append(s.box((side * 0.064, 1.0, hz - 0.055), (0.018, 0.018, 0.12), nickel, bevel=0.006))
    cx = 0.11
    parts.append(s.box((cx, h / 2, -0.497), (0.02, h, 0.08), white, bevel=0.004))
    parts.append(s.box((cx, h / 2, 0.497), (0.02, h, 0.08), white, bevel=0.004))
    parts.append(s.box((cx, h + 0.04, 0), (0.024, 0.09, 1.09), white, bevel=0.004))
    door = s.part("InteriorDoor", parts)
    s.model("InteriorDoor", [door], HERE)

build()
