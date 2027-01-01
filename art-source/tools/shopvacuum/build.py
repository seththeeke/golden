"""Builds the shop vacuum wand viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/shopvacuum/build.py [-- --preview <png>]
Writes art-source/tools/shopvacuum/ShopVacuum.blend and game/Assets/Art/Models/Tools/ShopVacuum/ShopVacuum.fbx.

Hierarchy, in Unity coordinates (HeldToolView's Model frame), matching ShopVacuumRig's nodes:
  ShopVacuum
    Wand              origin (0, 0, 0); the rig shudders it while collecting
      Grip            the yellow grip with a rubber pad, the cuff, collar and steel tube
      NozzleHead      origin (0, -0.01, 0.32): the wide floor nozzle
        Brush         origin at the mouth's lower edge; the rig flutters it
        ModelTip      the mouth
      HoseMount       the cuff's rear (0, -0.005, -0.082), where the simulated hose is pinned
The hose itself is a corrugated tube mesh the rig draws along its simulated chain.
"""

import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

Y = -0.005
HEAD = (0.0, -0.01, 0.32)


def build():
    g.reset_scene()
    yellow = g.material("WandYellow", 0xE8B21C, roughness=0.35)
    rubber = g.material("WandRubber", 0x232427, roughness=0.8)
    steel = g.material("WandSteel", 0xC5C9CE, roughness=0.2, metallic=1.0)
    bristle = g.material("BrushBristle", 0x3A3A3C, roughness=0.9)
    decal = g.material("WandDecal", 0x1F1F22, roughness=0.5)

    root = g.empty("ShopVacuum")
    wand = t.node("Wand", (0, 0, 0), root)
    profile = [(0.0, -0.07), (0.016, -0.07)]
    for i in range(5):
        z = -0.06 + 0.024 * i
        profile += [(0.017, z), (0.0185, z + 0.008), (0.017, z + 0.016)]
    profile += [(0.018, 0.064), (0.014, 0.072), (0.0, 0.072)]
    grip = t.lathe(profile, yellow, axis="z", center=(0, Y, 0), segments=32)
    pad = s.box((0, Y - 0.017, 0.0), (0.024, 0.006, 0.09), rubber, bevel=0.0025)
    switch = s.box((0, Y + 0.018, 0.035), (0.012, 0.006, 0.018), rubber, bevel=0.002)
    stripe = s.box((0.0182, Y, -0.02), (0.002, 0.008, 0.05), decal, bevel=0.0006)
    cuff = t.lathe([(0.0, -0.088), (0.02, -0.088), (0.022, -0.082), (0.022, -0.068), (0.0, -0.068)], rubber, axis="z", center=(0, Y, 0), segments=32)
    collar = t.lathe([(0.0, 0.07), (0.019, 0.07), (0.02, 0.08), (0.016, 0.085), (0.0, 0.085)], rubber, axis="z", center=(0, Y, 0), segments=32)
    tube = t.lathe([(0.0, 0.08), (0.014, 0.08), (0.014, 0.3), (0.0, 0.3)], steel, axis="z", center=(0, Y, 0), segments=28)
    t.piece("Grip", [grip, pad, switch, stripe, cuff, collar, tube], (0, 0, 0), wand)

    head = t.node("NozzleHead", HEAD, wand)
    hx, hy, hz = HEAD
    neck = t.loft([t.rounded_rect(hu, hv, 0.008, (0, hy + dy, hz + dz), axis="z") for hu, hv, dy, dz in ((0.016, 0.016, 0.004, -0.025), (0.03, 0.016, 0.0, -0.012), (0.05, 0.014, 0.0, 0.0))], yellow)
    body = s.box((0, hy, hz + 0.008), (0.104, 0.028, 0.036), yellow, bevel=0.009, segments=3)
    lip = s.box((0, hy - 0.002, hz + 0.027), (0.108, 0.02, 0.008), rubber, bevel=0.003)
    wheels = [s.cylinder((side * 0.046, hy - 0.012, hz - 0.004), 0.009, 0.008, rubber, axis="x", segments=16) for side in (-1, 1)]
    t.piece("Nozzle", [neck, body, lip] + wheels, HEAD, head)
    tufts = [s.box((x, hy - 0.016, hz + 0.024), (0.006, 0.012, 0.004), bristle, bevel=0.0012, pitch=8) for x in [(-0.045 + 0.0075 * i) for i in range(13)]]
    t.piece("Brush", tufts, (0, hy - 0.011, hz + 0.024), head)
    t.node("ModelTip", (0, hy, hz + 0.035), head)
    t.node("HoseMount", (0, Y, -0.082), wand)
    t.export("ShopVacuum", root, HERE, g.argument("preview"), eye=(0.22, 0.1, -0.1), target=(0, -0.01, 0.15))


build()
