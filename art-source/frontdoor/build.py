"""Builds the FrontDoor model (docs/specs/26-house-art.md section 4.6).

Run: blender -b --factory-startup --python art-source/frontdoor/build.py
Writes art-source/frontdoor/FrontDoor.blend and game/Assets/Art/Models/FrontDoor/FrontDoor.fbx.
Frame: one front door leaf's, centered on its 1.219 by 3.048 by 0.08 m box; the meeting edge at +x, the inside face at +z. The east leaf mirrors it in x.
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

    white = g.material("DoorWhite", 0xF4F2EC, roughness=0.4)
    brass = g.material("DoorBrass", 0xB8913E, roughness=0.25, metallic=1.0)
    w, h, t = 1.219, 3.048, 0.08
    parts = [s.box((0, 0, 0), (w, h, t * 0.7), white, bevel=0.004)]
    stile, rail = 0.16, 0.18
    for side in (1, -1):
        parts.append(s.box((side * (w / 2 - stile / 2), 0, 0), (stile, h, t), white, bevel=0.006))
    for y in (-h / 2 + 0.25, -h / 2 + 0.95, h / 2 - 0.55, h / 2 - rail / 2):
        parts.append(s.box((0, y, 0), (w - 2 * stile, rail, t), white, bevel=0.006))
    for y0, y1 in ((-h / 2 + 0.25 + rail / 2, -h / 2 + 0.95 - rail / 2), (-h / 2 + 0.95 + rail / 2, h / 2 - 0.55 - rail / 2), (h / 2 - 0.55 + rail / 2, h / 2 - rail)):
        cy, ph = (y0 + y1) / 2, y1 - y0
        for side in (1, -1):
            parts.append(s.box((0, cy, side * 0.03), (w - 2 * stile - 0.09, ph - 0.09, 0.014), white, bevel=0.02, segments=3))
    parts.append(s.box((0, -h / 2 + 0.11, 0.041), (w - 0.12, 0.2, 0.004), brass, bevel=0.002))
    hx, hy = w / 2 - 0.12, 1.1 - h / 2
    for side in (1, -1):
        z = side * 0.075
        parts.append(s.cylinder((hx, hy, z), 0.014, 0.9, brass, segments=16, bevel=0.0))
        for dy in (-0.38, 0.38):
            parts.append(s.cylinder((hx, hy + dy, side * 0.058), 0.01, 0.035, brass, axis="z", segments=12))
    parts.append(s.box((hx + 0.02, hy + 0.55, 0.041), (0.06, 0.16, 0.006), brass, bevel=0.003))
    door = s.part("FrontDoor", parts)
    s.model("FrontDoor", [door], HERE)

build()
