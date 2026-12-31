"""Builds the CoffeeTable model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/coffeetable/build.py
Writes art-source/coffeetable/CoffeeTable.blend and game/Assets/Art/Models/CoffeeTable/CoffeeTable.fbx.
Frame: the SquareCoffeeTable prefab's, origin on the floor, 1.6 by 0.425 by 1.6 m.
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

    walnut = g.material("Walnut", 0x6B4A33, roughness=0.4)
    oak = g.material("PaleOak", 0xC8A57A, roughness=0.5)
    top = s.box((0, 0.395, 0), (1.6, 0.06, 1.6), walnut, bevel=0.02, segments=3)
    shelf = s.box((0, 0.11, 0), (1.36, 0.03, 1.36), oak, bevel=0.008)
    legs = [s.box((x, 0.19, z), (0.09, 0.38, 0.09), walnut, bevel=0.01) for x in (-0.72, 0.72) for z in (-0.72, 0.72)]
    tray = s.box((0.25, 0.44, -0.2), (0.5, 0.025, 0.32), g.material("TrayBlack", 0x2A2A2C, roughness=0.35), bevel=0.008, yaw=10)
    bowl = s.lathe([(0, 0.425), (0.1, 0.425), (0.14, 0.47), (0.15, 0.5), (0.13, 0.5), (0.1, 0.45), (0, 0.45)], (-0.3, 0, 0.25), g.material("BowlClay", 0xC9794F, roughness=0.6), 32)
    books = [s.box((0.3, 0.45 + 0.04 * i, 0.32), (0.36 - 0.03 * i, 0.04, 0.26 - 0.02 * i), g.material(f"Book{i}", c, roughness=0.8), bevel=0.004, yaw=6 - 9 * i) for i, c in enumerate((0x2F4858, 0xD9C7A0, 0x8C3B2E))]
    table = s.part("CoffeeTable", [top, shelf, tray, bowl] + legs + books)
    s.model("CoffeeTable", [table], HERE)

build()
