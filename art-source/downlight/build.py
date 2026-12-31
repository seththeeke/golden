"""Builds the Downlight model (docs/specs/26-house-art.md section 4.7).

Run: blender -b --factory-startup --python art-source/downlight/build.py
Writes art-source/downlight/Downlight.blend and game/Assets/Art/Models/Downlight/Downlight.fbx.
Frame: a recessed downlight fixture's root, 0.02 m below the ceiling; a white bezel flush with the ceiling at local y 0.02 and a recessed lens at y 0.012.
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

    white = g.material("BezelWhite", 0xF6F5F1, roughness=0.35)
    lens = g.material("DownlightLens", 0xFFE2B8, roughness=0.2)
    bezel = s.lathe([(0.0, 0.02), (0.112, 0.02), (0.112, 0.014), (0.104, 0.009), (0.088, 0.009), (0.08, 0.016), (0.0, 0.016)], (0, 0, 0), white, 40)
    glow = s.cylinder((0, 0.0125, 0), 0.078, 0.003, lens, segments=40)
    light = s.part("Downlight", [bezel, glow], 50.0)
    s.model("Downlight", [light], HERE)

build()
