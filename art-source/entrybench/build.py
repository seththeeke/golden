"""Builds the EntryBench model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/entrybench/build.py
Writes art-source/entrybench/EntryBench.blend and game/Assets/Art/Models/EntryBench/EntryBench.fbx.
Frame: the Bench prefab's, origin on the floor, 1.219 by 0.457 by 0.406 m, its length along x.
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

    oak = g.material("BenchOak", 0xB98A5A, roughness=0.45)
    sage = g.material("BenchCushion", 0x7A8B76, roughness=0.95)
    seat = s.box((0, 0.425, 0), (1.219, 0.045, 0.406), oak, bevel=0.01)
    ends = [s.box((x, 0.2, 0), (0.05, 0.4, 0.38), oak, bevel=0.008) for x in (-0.57, 0.57)]
    shelf = s.box((0, 0.12, 0), (1.09, 0.025, 0.33), oak, bevel=0.005)
    cushion = s.box((0, 0.473, 0), (1.1, 0.05, 0.36), sage, bevel=0.02, segments=3)
    basket = s.box((0.32, 0.2, 0), (0.34, 0.14, 0.26), g.material("Basket", 0xC9A777, roughness=0.95), bevel=0.02)
    bench = s.part("EntryBench", [seat, shelf, cushion, basket] + ends)
    s.model("EntryBench", [bench], HERE)

build()
