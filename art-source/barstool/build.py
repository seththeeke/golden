"""Builds the BarStool model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/barstool/build.py
Writes art-source/barstool/BarStool.blend and game/Assets/Art/Models/BarStool/BarStool.fbx.
Frame: the Stool prefab's, origin on the floor, 0.5 by 0.66 by 0.5 m, seat top at 0.66 m.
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

    leather = g.material("Cognac", 0x8A5A34, roughness=0.55)
    black = g.material("BlackMetal", 0x26272A, roughness=0.4, metallic=0.6)
    seat = s.lathe([(0, 0.61), (0.19, 0.61), (0.205, 0.625), (0.21, 0.645), (0.2, 0.66), (0, 0.665)], (0, 0, 0), leather, 40)
    ring = s.torus((0, 0.24, 0), 0.19, 0.011, black, major_segments=40, minor_segments=8)
    legs = []
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        top = (0.13 * math.cos(a), 0.61, 0.13 * math.sin(a))
        foot = (0.225 * math.cos(a), 0.0, 0.225 * math.sin(a))
        legs.append(s.tube([foot, top], 0.013, black, 10))
    plate = s.cylinder((0, 0.6, 0), 0.15, 0.02, black, segments=24)
    stool = s.part("BarStool", [seat, ring, plate] + legs, 45.0)
    s.model("BarStool", [stool], HERE)

build()
