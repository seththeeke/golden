"""Builds the lint roller viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/lintroller/build.py [-- --preview <png>]
Writes art-source/tools/lintroller/LintRoller.blend and game/Assets/Art/Models/Tools/LintRoller/LintRoller.fbx.

Hierarchy, in Unity coordinates (HeldToolView's Model frame):
  LintRoller          root
    Handle            the mint grip, raised up and forward like a wand, its ferrule and the bent chrome frame
    Drum              pivot on the upright axle at (0, 0.095, 0.19); HeldToolView rolls it about local Y
      Roll            the adhesive sheet (material RollSheet, tinted by buildup), its seam and peel tab
      Caps            the two end caps
The drum stands upright, so a stroke across the hair, side to side, rolls it.
"""

from mathutils import Matrix, Vector

import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

AXLE = (0.0, 0.095, 0.19)
RADIUS = 0.03
HALF = 0.06
RAISE = 32.0  # degrees the handle rises from level


def raised(obj):
    """Turns a handle part built along +Z about the grip's butt so it rises RAISE degrees, like a wand held up."""
    import golden_blender as gb
    pivot = gb.to_blender((0.0, -0.03, -0.03))
    turn = Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(-RAISE), 4, "X") @ Matrix.Translation(-pivot)
    obj.data.transform(turn)
    return obj


def build():
    g.reset_scene()
    mint = g.material("GripMint", 0x7FD3C0, roughness=0.45)
    rubber = g.material("GripRubber", 0x3E8F7E, roughness=0.8)
    chrome = g.material("Chrome", 0xD8DCE0, roughness=0.15, metallic=1.0)
    sheet = g.material("RollSheet", 0xF4F1E8, roughness=0.35)
    seam = g.material("RollSeam", 0xD9D4C6, roughness=0.5)
    cap = g.material("CapPlastic", 0x5FBFAC, roughness=0.4)

    root = g.empty("LintRoller")
    # An hourglass grip with four finger ridges, a rubber thumb pad, a flared butt with a hang hole, built along +Z and then raised.
    profile = [(0.0, -0.035), (0.012, -0.035), (0.017, -0.03), (0.0175, -0.02)]
    for i in range(4):
        z = -0.01 + 0.022 * i
        profile += [(0.0165, z), (0.0185, z + 0.008), (0.0165, z + 0.016)]
    profile += [(0.0155, 0.08), (0.012, 0.095), (0.0, 0.095)]
    shift = (0.0, -0.03, 0.0)
    grip = raised(t.lathe(profile, mint, axis="z", center=shift, segments=36))
    pad = raised(s.box((0, -0.03 + 0.016, 0.03), (0.012, 0.004, 0.06), rubber, bevel=0.0018))
    hole = raised(s.torus((0, -0.03, -0.03), 0.006, 0.0022, cap, axis="y", major_segments=24, minor_segments=8))
    ferrule = raised(t.lathe([(0.0, 0.092), (0.0125, 0.092), (0.0125, 0.104), (0.008, 0.11), (0.0, 0.11)], chrome, axis="z", center=shift, segments=28))
    # The neck of the grip after raising, then a chrome frame curving up and forward to the drum's top axle.
    a = math.radians(RAISE)
    neck = (0.0, -0.03 + 0.14 * math.sin(a), -0.03 + 0.14 * math.cos(a))
    top = AXLE[1] + HALF + 0.012
    wire = s.tube([neck, (0, neck[1] + 0.03, neck[2] + 0.02), (0, top, AXLE[2] - 0.045), (0, top + 0.004, AXLE[2] - 0.01), (0, top, AXLE[2])], 0.0032, chrome, segments=10)
    hub = s.cylinder((0, top - 0.004, AXLE[2]), 0.006, 0.008, chrome, axis="y", segments=20)
    t.piece("Handle", [grip, pad, hole, ferrule, wire, hub], (0, 0, 0), root)

    drum = t.node("Drum", AXLE, root)
    roll = t.lathe([(0.0, -HALF + 0.003), (RADIUS - 0.002, -HALF + 0.003), (RADIUS, -HALF + 0.006), (RADIUS, HALF - 0.006), (RADIUS - 0.002, HALF - 0.003), (0.0, HALF - 0.003)], sheet, axis="y", center=AXLE, segments=48)
    # The sheet's start, lifting a little off the drum as a peel tab, and a seam down its length.
    tab = s.box((AXLE[0] - 0.004, AXLE[1], AXLE[2] - RADIUS - 0.0012), (0.012, 2 * HALF - 0.014, 0.0012), sheet, bevel=0.0004, yaw=12)
    line = s.box((AXLE[0] + RADIUS * math.sin(0.6), AXLE[1], AXLE[2] - RADIUS * math.cos(0.6)), (0.0012, 2 * HALF - 0.012, 0.0006), seam, yaw=-math.degrees(0.6))
    t.piece("Roll", [roll, tab, line], AXLE, drum)
    caps = []
    for side in (-1, 1):
        caps.append(t.lathe([(0.0, side * HALF), (RADIUS + 0.0015, side * HALF), (RADIUS + 0.0015, side * (HALF + 0.003)), (RADIUS - 0.006, side * (HALF + 0.0045)), (0.0, side * (HALF + 0.0045))], cap, axis="y", center=AXLE, segments=40))
    t.piece("Caps", caps, AXLE, drum)

    t.node("ModelTip", AXLE, root)
    t.export("LintRoller", root, HERE, g.argument("preview"), eye=(0.25, 0.15, -0.2), target=(0, 0.05, 0.1))


build()
