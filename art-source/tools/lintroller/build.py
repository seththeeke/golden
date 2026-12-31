"""Builds the lint roller viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/lintroller/build.py [-- --preview <png>]
Writes art-source/tools/lintroller/LintRoller.blend and game/Assets/Art/Models/Tools/LintRoller/LintRoller.fbx.

Hierarchy, in Unity coordinates (HeldToolView's Model frame):
  LintRoller          root
    Handle            the mint grip, its ferrule and the bent chrome wire frame
    Drum              pivot on the axle at (0, 0.08, 0.15); HeldToolView turns it about local X
      Roll            the adhesive sheet (material RollSheet, tinted by buildup), its seam and peel tab
      Caps            the two end caps
"""

import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

AXLE = (0.0, 0.08, 0.15)
RADIUS = 0.03
HALF = 0.06


def build():
    g.reset_scene()
    mint = g.material("GripMint", 0x7FD3C0, roughness=0.45)
    rubber = g.material("GripRubber", 0x3E8F7E, roughness=0.8)
    chrome = g.material("Chrome", 0xD8DCE0, roughness=0.15, metallic=1.0)
    sheet = g.material("RollSheet", 0xF4F1E8, roughness=0.35)
    seam = g.material("RollSeam", 0xD9D4C6, roughness=0.5)
    cap = g.material("CapPlastic", 0x5FBFAC, roughness=0.4)

    root = g.empty("LintRoller")
    # An hourglass grip with four finger ridges, a rubber thumb pad, a flared butt with a hang hole.
    profile = [(0.0, -0.035), (0.012, -0.035), (0.017, -0.03), (0.0175, -0.02)]
    for i in range(4):
        z = -0.01 + 0.022 * i
        profile += [(0.0165, z), (0.0185, z + 0.008), (0.0165, z + 0.016)]
    profile += [(0.0155, 0.08), (0.012, 0.095), (0.0, 0.095)]
    grip = t.lathe(profile, mint, axis="z", segments=36)
    pad = s.box((0, 0.016, 0.03), (0.012, 0.004, 0.06), rubber, bevel=0.0018)
    hole = s.torus((0, 0, -0.03), 0.006, 0.0022, cap, axis="y", major_segments=24, minor_segments=8)
    ferrule = t.lathe([(0.0, 0.092), (0.0125, 0.092), (0.0125, 0.104), (0.008, 0.11), (0.0, 0.11)], chrome, axis="z", segments=28)
    wire = s.tube([(0, 0.0, 0.105), (0, 0.012, 0.118), (0, 0.04, 0.128), (0.025, 0.07, 0.138), (0.055, 0.08, 0.146), (HALF + 0.008, 0.08, 0.15)], 0.0032, chrome, segments=10)
    hub = s.cylinder((HALF + 0.006, 0.08, 0.15), 0.006, 0.006, chrome, axis="x", segments=20)
    t.piece("Handle", [grip, pad, hole, ferrule, wire, hub], (0, 0, 0), root)

    drum = t.node("Drum", AXLE, root)
    roll = t.lathe([(0.0, -HALF + 0.003), (RADIUS - 0.002, -HALF + 0.003), (RADIUS, -HALF + 0.006), (RADIUS, HALF - 0.006), (RADIUS - 0.002, HALF - 0.003), (0.0, HALF - 0.003)], sheet, axis="x", center=AXLE, segments=48)
    # The sheet's start, lifting a little off the drum as a peel tab.
    tab = s.box((0, AXLE[1] + RADIUS + 0.0012, AXLE[2] - 0.004), (2 * HALF - 0.014, 0.0012, 0.012), sheet, bevel=0.0004, pitch=-12)
    line = s.box((0, AXLE[1] + RADIUS * math.cos(0.6), AXLE[2] + RADIUS * math.sin(0.6)), (2 * HALF - 0.012, 0.0006, 0.0012), seam, pitch=math.degrees(0.6))
    t.piece("Roll", [roll, tab, line], AXLE, drum)
    caps = []
    for side in (-1, 1):
        caps.append(t.lathe([(0.0, side * HALF), (RADIUS + 0.0015, side * HALF), (RADIUS + 0.0015, side * (HALF + 0.003)), (RADIUS - 0.006, side * (HALF + 0.0045)), (0.0, side * (HALF + 0.0045))], cap, axis="x", center=AXLE, segments=40))
    t.piece("Caps", caps, AXLE, drum)

    g.empty("ModelTip", AXLE, root).location = g.to_blender(AXLE)
    t.export("LintRoller", root, HERE, g.argument("preview"))


build()
