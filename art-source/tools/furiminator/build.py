"""Builds the Furiminator suction cannon viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/furiminator/build.py [-- --preview <png>]
Writes art-source/tools/furiminator/Furiminator.blend and game/Assets/Art/Models/Tools/Furiminator/Furiminator.fbx.

A finished pearl and teal cannon. Hierarchy (HeldToolView's Model frame), matching SuctionCannonRig:
  Furiminator
    Pivot             origin (0, 0, 0); the rig recoils it
      Shell           the smooth pearl body, teal grip and accents, swept fins
      Ring            the glowing ring at the muzzle (glow material)
      FinRing         eight vanes round the muzzle, pivot on the barrel axis; the rig spins it
      Light0..Light2  indicator domes along the spine, which the rig blinks
      ModelTip        the muzzle (0, 0.045, 0.28)
"""

import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

AXIS_Y = 0.045


def fin(root_z, tip_z, span, angle, pearl):
    """A swept fin from the body at `angle` around the axis: a thin tapered plate."""
    a = math.radians(angle)
    out = (math.cos(a), math.sin(a))
    base = 0.036
    pts = []
    for z, r in ((root_z, base), (root_z + 0.05, base), (tip_z + 0.02, base + span), (tip_z, base + span * 0.9)):
        pts.append((out[0] * r, AXIS_Y + out[1] * r, z))
    thick = 0.0022
    side = (-out[1] * thick, out[0] * thick)
    rings = [[(x + side[0] * k, y + side[1] * k, z) for x, y, z in pts] for k in (-1, 1)]
    return t.loft(rings, pearl)


def build():
    g.reset_scene()
    pearl = g.material("Pearl", 0xF3F0EA, roughness=0.18, metallic=0.1)
    teal = g.material("Teal", 0x1F8E8C, roughness=0.3)
    dark = g.material("FuriDark", 0x24303A, roughness=0.4, metallic=0.5)
    glow = g.material("RingGlow", 0x7FE9FF, roughness=0.2)
    lamp = g.material("IndicatorLight", 0x5CF08A, roughness=0.2)

    root = g.empty("Furiminator")
    pivot = t.node("Pivot", (0, 0, 0), root)
    body = t.lathe([(0.0, 0.0), (0.02, 0.004), (0.033, 0.02), (0.039, 0.05), (0.04, 0.09), (0.036, 0.13), (0.028, 0.16), (0.026, 0.2), (0.027, 0.25), (0.03, 0.262), (0.0, 0.262)], pearl, axis="z", center=(0, AXIS_Y, 0), segments=48)
    stripe = t.lathe([(0.0395, 0.07), (0.0408, 0.07), (0.0408, 0.078), (0.0395, 0.078)], teal, axis="z", center=(0, AXIS_Y, 0), segments=48, closed=True)
    neck = t.lathe([(0.027, 0.16), (0.0292, 0.16), (0.0292, 0.17), (0.027, 0.17)], teal, axis="z", center=(0, AXIS_Y, 0), segments=40, closed=True)
    grip = s.box((0, -0.035, -0.0), (0.026, 0.085, 0.036), teal, bevel=0.012, segments=3, pitch=-12)
    guard = s.box((0, -0.006, 0.03), (0.008, 0.02, 0.03), dark, bevel=0.003)
    trigger = s.box((0, -0.012, 0.022), (0.007, 0.016, 0.006), pearl, bevel=0.002, pitch=-10)
    fins = [fin(0.0, 0.09, 0.028, 90, pearl), fin(0.01, 0.08, 0.022, -30, pearl), fin(0.01, 0.08, 0.022, 210, pearl)]
    t.piece("Shell", [body, stripe, neck, grip, guard, trigger] + fins, (0, 0, 0), pivot)
    ring = t.lathe([(0.03, 0.262), (0.037, 0.262), (0.039, 0.27), (0.037, 0.278), (0.03, 0.278), (0.028, 0.27)], glow, axis="z", center=(0, AXIS_Y, 0), segments=48, closed=True)
    t.piece("Ring", [ring], (0, AXIS_Y, 0.27), pivot)
    vanes = []
    for k in range(8):
        a = 2 * math.pi * k / 8
        cx, cy = 0.044 * math.cos(a), AXIS_Y + 0.044 * math.sin(a)
        vanes.append(s.box((cx, cy, 0.245), (0.004, 0.016, 0.026), dark, bevel=0.0012, roll=-math.degrees(a) + 90 + 25))
    hoop = t.lathe([(0.05, 0.236), (0.053, 0.236), (0.053, 0.254), (0.05, 0.254)], teal, axis="z", center=(0, AXIS_Y, 0), segments=48, closed=True)
    t.piece("FinRing", vanes + [hoop], (0, AXIS_Y, 0.245), pivot)
    for i in range(3):
        z = 0.06 + 0.025 * i
        dome = t.lathe([(0.0, 0.0), (0.005, 0.0), (0.0045, 0.002), (0.0025, 0.0038), (0.0, 0.0042)], lamp, axis="y", center=(0, 0.083, z), segments=16)
        bezel = s.cylinder((0, 0.0828, z), 0.0062, 0.0016, dark, axis="y", segments=16)
        t.piece(f"Light{i}", [dome, bezel], (0, 0.083, z), pivot)
    t.node("ModelTip", (0, AXIS_Y, 0.28), pivot)
    t.export("Furiminator", root, HERE, g.argument("preview"), eye=(0.2, 0.15, -0.14), target=(0, 0.045, 0.12))


build()
