"""Builds the ConsoleTable model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/consoletable/build.py
Writes art-source/consoletable/ConsoleTable.blend and game/Assets/Art/Models/ConsoleTable/ConsoleTable.fbx.
Frame: the LongTable prefab's, origin on the floor, 3.3 by 0.914 by 0.6 m.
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

    walnut = g.material("DarkWalnut", 0x4A3324, roughness=0.4)
    black = g.material("BlackMetal", 0x26272A, roughness=0.4, metallic=0.6)
    top = s.box((0, 0.894, 0), (3.3, 0.04, 0.6), walnut, bevel=0.012)
    frames = []
    for x in (-1.55, 1.55):
        frames.append(s.box((x, 0.44, -0.26), (0.04, 0.85, 0.04), black, bevel=0.004))
        frames.append(s.box((x, 0.44, 0.26), (0.04, 0.85, 0.04), black, bevel=0.004))
        frames.append(s.box((x, 0.86, 0), (0.04, 0.04, 0.56), black, bevel=0.004))
        frames.append(s.box((x, 0.02, 0), (0.04, 0.04, 0.56), black, bevel=0.004))
    frames.append(s.box((0, 0.25, 0.0), (3.1, 0.035, 0.035), black, bevel=0.004))
    vase = s.lathe([(0, 0.914), (0.06, 0.914), (0.09, 1.0), (0.05, 1.12), (0.04, 1.18), (0, 1.18)], (-1.1, 0, 0.05), g.material("VaseWhite", 0xEFEDE6, roughness=0.3), 32)
    table = s.part("ConsoleTable", [top, vase] + frames)
    s.model("ConsoleTable", [table], HERE)

build()
