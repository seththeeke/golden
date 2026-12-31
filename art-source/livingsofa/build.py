"""Builds the LivingSofa model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/livingsofa/build.py
Writes art-source/livingsofa/LivingSofa.blend and game/Assets/Art/Models/LivingSofa/LivingSofa.fbx.
Frame: the LivingCouch prefab's, origin on the floor, 3.3 by 0.9 by 1.35 m, seat facing -z, back at +z.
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

    fabric = g.material("SofaFabric", 0x8E8A84, roughness=0.95)
    cushion = g.material("SofaCushion", 0xA39E96, roughness=0.95)
    wood = g.material("SofaLegs", 0x4E3424, roughness=0.5)
    mustard = g.material("PillowMustard", 0xD3A03A, roughness=0.9)
    terracotta = g.material("PillowTerracotta", 0xB8633F, roughness=0.9)
    body = [
        s.box((0, 0.27, 0.05), (3.26, 0.22, 1.22), fabric, bevel=0.05),
        s.box((-1.5, 0.45, 0.0), (0.3, 0.56, 1.32), fabric, bevel=0.1, segments=3),
        s.box((1.5, 0.45, 0.0), (0.3, 0.56, 1.32), fabric, bevel=0.1, segments=3),
        s.box((0, 0.6, 0.52), (2.74, 0.6, 0.28), fabric, bevel=0.1, segments=3),
    ]
    cushions = []
    for i in range(3):
        x = -0.9 + 0.9 * i
        cushions.append(s.box((x, 0.46, -0.11), (0.88, 0.17, 1.0), cushion, bevel=0.07, segments=3))
        cushions.append(s.box((x, 0.68, 0.3), (0.86, 0.44, 0.2), cushion, bevel=0.09, segments=3, pitch=-10))
    pillows = [
        s.box((-1.12, 0.66, 0.12), (0.44, 0.42, 0.13), mustard, bevel=0.06, segments=3, yaw=18, pitch=-14),
        s.box((1.12, 0.66, 0.12), (0.44, 0.42, 0.13), terracotta, bevel=0.06, segments=3, yaw=-18, pitch=-14),
    ]
    legs = []
    for x in (-1.52, 0.0, 1.52):
        for z in (-0.52, 0.56):
            legs.append(s.cylinder((x, 0.08, z), 0.03, 0.16, wood, radius_top=0.022, segments=16))
    sofa = s.part("Sofa", body + cushions + pillows + legs, 40.0)
    s.model("LivingSofa", [sofa], HERE)

build()
