"""Builds the TableLamp model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/tablelamp/build.py
Writes art-source/tablelamp/TableLamp.blend and game/Assets/Art/Models/TableLamp/TableLamp.fbx.
Frame: the Lamp prefab's, origin at the bottom center, 0.45 by 0.975 by 0.45 m.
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

    ceramic = g.material("LampCeramic", 0x9BAE9C, roughness=0.3)
    brass = g.material("LampBrass", 0xB8913E, roughness=0.3, metallic=1.0)
    linen = g.material("LampLinen", 0xEDE3CC, roughness=0.9)
    base = s.lathe([(0.0, 0.0), (0.1, 0.0), (0.13, 0.04), (0.145, 0.12), (0.13, 0.22), (0.07, 0.3), (0.03, 0.33), (0.0, 0.33)], (0, 0, 0), ceramic, 40)
    stem = s.cylinder((0, 0.49, 0), 0.009, 0.32, brass, segments=16)
    harp = s.torus((0, 0.64, 0), 0.05, 0.005, brass, axis="z", major_segments=24, minor_segments=6)
    shade = s.lathe([(0.0, 0.63), (0.004, 0.63), (0.225, 0.63), (0.225, 0.632), (0.215, 0.632), (0.19, 0.97), (0.2, 0.97), (0.2, 0.975), (0.0, 0.975)], (0, 0, 0), linen, 48)
    finial = s.sphere((0, 0.985, 0), (0.014, 0.014, 0.014), brass, 2)
    lamp = s.part("TableLamp", [base, stem, harp, shade, finial], 50.0)
    s.model("TableLamp", [lamp], HERE)

build()
