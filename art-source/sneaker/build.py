"""Builds the Sneaker model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/sneaker/build.py
Writes art-source/sneaker/Sneaker.blend and game/Assets/Art/Models/Sneaker/Sneaker.fbx.
Frame: the Shoe prefab's, origin on the floor, 0.28 by 0.1 by 0.1 m, toe toward +x.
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

    sole = g.material("SneakerSole", 0xF1EEE6, roughness=0.7)
    upper = g.material("SneakerUpper", 0x35506E, roughness=0.8)
    lace = g.material("SneakerLace", 0xF7F5F0, roughness=0.8)
    parts = [
        s.box((0, 0.014, 0), (0.28, 0.028, 0.098), sole, bevel=0.012, segments=3),
        s.box((-0.035, 0.055, 0), (0.19, 0.06, 0.088), upper, bevel=0.025, segments=3),
        s.sphere((0.085, 0.045, 0), (0.06, 0.035, 0.044), upper, 2),
        s.box((0.03, 0.088, 0), (0.09, 0.008, 0.05), lace, bevel=0.003),
        s.box((-0.11, 0.075, 0), (0.05, 0.05, 0.082), upper, bevel=0.018),
    ]
    shoe = s.part("Sneaker", parts, 50.0)
    s.model("Sneaker", [shoe], HERE)

build()
