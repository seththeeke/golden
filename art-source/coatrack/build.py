"""Builds the CoatRack model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/coatrack/build.py
Writes art-source/coatrack/CoatRack.blend and game/Assets/Art/Models/CoatRack/CoatRack.fbx.
Frame: the CoatRack prefab's, origin at the board's back center on the wall, its front toward +z; a coat, a scarf, a leash and a cap hang below the board.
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

    walnut = g.material("RackWalnut", 0x5A3D2A, roughness=0.45)
    brass = g.material("RackBrass", 0xB8913E, roughness=0.3, metallic=1.0)
    navy = g.material("CoatNavy", 0x2F3E55, roughness=0.9)
    mustard = g.material("ScarfMustard", 0xD3A03A, roughness=0.95)
    red = g.material("LeashRed", 0xB23A30, roughness=0.6)
    green = g.material("CapGreen", 0x4E6B4A, roughness=0.9)
    board = s.box((0, 0, 0.0125), (0.914, 0.14, 0.025), walnut, bevel=0.006)
    hooks = []
    for x in (-0.343, -0.114, 0.114, 0.343):
        hooks.append(s.tube([(x, 0.01, 0.025), (x, 0.0, 0.07), (x, 0.025, 0.1)], 0.007, brass, 8))
        hooks.append(s.sphere((x, 0.03, 0.102), (0.011, 0.011, 0.011), brass, 2))
    coat = [s.box((-0.343, -0.42, 0.08), (0.36, 0.8, 0.12), navy, bevel=0.05, segments=3),
            s.box((-0.343, -0.04, 0.085), (0.2, 0.08, 0.1), navy, bevel=0.03, segments=2)]
    scarf = [s.box((0.114, -0.28, 0.07), (0.1, 0.56, 0.03), mustard, bevel=0.012, roll=4),
             s.box((0.08, -0.24, 0.085), (0.09, 0.48, 0.03), mustard, bevel=0.012, roll=-6)]
    leash = [s.tube([(0.343, 0.0, 0.1), (0.36, -0.15, 0.1), (0.34, -0.35, 0.095), (0.31, -0.42, 0.09)], 0.008, red, 8),
             s.torus((0.31, -0.46, 0.09), 0.04, 0.008, red, axis="z", major_segments=20, minor_segments=6)]
    cap = [s.sphere((-0.114, -0.06, 0.1), (0.09, 0.07, 0.08), green, 2), s.box((-0.114, -0.12, 0.17), (0.12, 0.012, 0.08), green, bevel=0.004)]
    rack = s.part("CoatRack", [board] + hooks + coat + scarf + leash + cap)
    s.model("CoatRack", [rack], HERE)

build()
