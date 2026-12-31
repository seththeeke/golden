"""Builds the DiningTable model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/diningtable/build.py
Writes art-source/diningtable/DiningTable.blend and game/Assets/Art/Models/DiningTable/DiningTable.fbx.
Frame: the DiningTable prefab's, origin on the floor, 1.1 by 0.76 by 2.7 m, its length along z.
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

    oak = g.material("TableOak", 0xB98A5A, roughness=0.45)
    top = s.box((0, 0.735, 0), (1.1, 0.05, 2.7), oak, bevel=0.018, segments=3)
    apron = [s.box((x, 0.67, 0), (0.025, 0.08, 2.4), oak) for x in (-0.47, 0.47)] + [s.box((0, 0.67, z), (0.92, 0.08, 0.025), oak) for z in (-1.22, 1.22)]
    legs = []
    for x in (-0.47, 0.47):
        for z in (-1.22, 1.22):
            legs.append(s.cylinder((x, 0.355, z), 0.022, 0.71, oak, radius_top=0.038, segments=20))
    runner = s.box((0, 0.762, 0), (0.36, 0.004, 2.1), g.material("Runner", 0xE6DDCB, roughness=0.95))
    vases = [s.lathe([(0, 0.764), (0.05, 0.764), (0.07, 0.82), (0.04, 0.92), (0.03, 0.97), (0, 0.97)], (0, 0, z), g.material(f"Vase{i}", c, roughness=0.35), 28) for i, (z, c) in enumerate(((-0.35, 0x9BAE9C), (0.0, 0xD3A03A), (0.35, 0xEFEDE6)))]
    table = s.part("DiningTable", [top, runner] + apron + legs + vases)
    s.model("DiningTable", [table], HERE)

build()
