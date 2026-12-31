"""Builds the WallSconce model (docs/specs/26-house-art.md section 4.7).

Run: blender -b --factory-startup --python art-source/wallsconce/build.py
Writes art-source/wallsconce/WallSconce.blend and game/Assets/Art/Models/WallSconce/WallSconce.fbx.
Frame: a chimney wall light's root, the wall at local z 0.1; a brass up-and-down cylinder on a wall plate, its glowing disc at local y -0.155.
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

    brass = g.material("SconceBrass", 0xB8913E, roughness=0.3, metallic=1.0)
    black = g.material("SconceBlack", 0x242426, roughness=0.5)
    glow = g.material("SconceGlow", 0xFFE2B8, roughness=0.2)
    plate = s.box((0, 0, 0.092), (0.08, 0.2, 0.016), black, bevel=0.005)
    arm = s.cylinder((0, 0, 0.06), 0.012, 0.06, brass, axis="z", segments=12)
    shade = s.lathe([(0.0, -0.15), (0.062, -0.15), (0.065, -0.145), (0.065, 0.145), (0.062, 0.15), (0.0, 0.15)], (0, 0, 0), brass, 40)
    disc = s.cylinder((0, -0.152, 0), 0.055, 0.004, glow, segments=32)
    top = s.cylinder((0, 0.152, 0), 0.055, 0.004, glow, segments=32)
    sconce = s.part("WallSconce", [plate, arm, shade, disc, top], 50.0)
    s.model("WallSconce", [sconce], HERE)

build()
