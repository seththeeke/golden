"""Builds the EndTable model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/endtable/build.py
Writes art-source/endtable/EndTable.blend and game/Assets/Art/Models/EndTable/EndTable.fbx.
Frame: the EndTable prefab's, origin on the floor, 0.9 by 0.55 by 0.9 m.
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

    walnut = g.material("Walnut", 0x6B4A33, roughness=0.45)
    black = g.material("BlackMetal", 0x26272A, roughness=0.4, metallic=0.6)
    oak = g.material("PaleOak", 0xC8A57A, roughness=0.5)
    top = s.box((0, 0.53, 0), (0.9, 0.04, 0.9), walnut, bevel=0.012)
    shelf = s.box((0, 0.16, 0), (0.78, 0.025, 0.78), oak, bevel=0.006)
    legs = []
    for x in (-0.41, 0.41):
        for z in (-0.41, 0.41):
            legs.append(s.box((x, 0.255, z), (0.032, 0.51, 0.032), black, bevel=0.004))
    rails = [s.box((0, 0.48, z), (0.82, 0.03, 0.02), black) for z in (-0.41, 0.41)] + [s.box((x, 0.48, 0), (0.02, 0.03, 0.82), black) for x in (-0.41, 0.41)]
    books = [s.box((0.12, 0.19, 0.05), (0.34, 0.045, 0.24), g.material("BookBlue", 0x3E5A78, roughness=0.8), bevel=0.004, yaw=8),
             s.box((0.1, 0.23, 0.04), (0.3, 0.04, 0.22), g.material("BookCream", 0xE8DFCC, roughness=0.8), bevel=0.004, yaw=-5)]
    table = s.part("EndTable", [top, shelf] + legs + rails + books)
    s.model("EndTable", [table], HERE)

build()
