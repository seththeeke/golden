"""Builds the Particle Obliterator suction cannon viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/particleobliterator/build.py [-- --preview <png>]
Writes art-source/tools/particleobliterator/ParticleObliterator.blend and game/Assets/Art/Models/Tools/ParticleObliterator/ParticleObliterator.fbx.

A heavy gunmetal cannon. Hierarchy (HeldToolView's Model frame), matching SuctionCannonRig:
  ParticleObliterator
    Pivot             origin (0, 0, 0); the rig recoils it
      Frame           the chamfered body, grips, barrel with heat-sink rings, the muzzle and its dark bore
      VentsLeft, VentsRight   the cooling slats, which glow hot while firing
      Window          the glass dome over the core
      Core            a dark sphere ringed by orbits, pivot at its center; the rig turns it
      CoreRim         the glowing ring round the window (glow material)
      PulseBand       a glowing ring round the barrel that the rig runs from muzzle to body
      ModelTip        the muzzle (0, 0.05, 0.33)
"""

import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

BARREL_Y = 0.05
CORE = (0.0, 0.104, 0.03)


def build():
    g.reset_scene()
    gun = g.material("Gunmetal", 0x3C4248, roughness=0.35, metallic=1.0)
    black = g.material("ObliteratorBlack", 0x141518, roughness=0.5)
    steel = g.material("ObliteratorSteel", 0x8A9299, roughness=0.25, metallic=1.0)
    vent = g.material("VentHeat", 0x2B2E33, roughness=0.4, metallic=0.7)
    window = g.material("CoreWindow", 0xB8CBD6, roughness=0.05)
    rim = g.material("CoreRimGlow", 0xFF6A2A, roughness=0.2)
    band = g.material("PulseGlow", 0xFF8A3A, roughness=0.2)
    hazard = g.material("Hazard", 0xE8B21C, roughness=0.4)

    root = g.empty("ParticleObliterator")
    pivot = t.node("Pivot", (0, 0, 0), root)
    hull = t.loft([t.rounded_rect(0.055, 0.05, 0.016, (0, 0.05, z), axis="z") for z in (-0.05, 0.17)], gun)
    top = s.box((0, 0.1, 0.03), (0.08, 0.012, 0.11), gun, bevel=0.005)
    strip = s.box((0.0565, 0.08, 0.1), (0.002, 0.012, 0.08), hazard, bevel=0.0005)
    strip2 = s.box((-0.0565, 0.08, 0.1), (0.002, 0.012, 0.08), hazard, bevel=0.0005)
    grip = s.box((0, -0.04, -0.02), (0.032, 0.09, 0.042), black, bevel=0.013, segments=3, pitch=-12)
    fore = s.box((0, -0.018, 0.1), (0.026, 0.05, 0.032), black, bevel=0.01, segments=3)
    guard = s.box((0, -0.008, 0.012), (0.008, 0.02, 0.034), gun, bevel=0.003)
    barrel = t.lathe([(0.0, 0.168), (0.036, 0.168), (0.036, 0.3), (0.0, 0.3)], gun, axis="z", center=(0, BARREL_Y, 0), segments=40)
    sinks = [t.lathe([(0.036, z), (0.042, z + 0.002), (0.042, z + 0.008), (0.036, z + 0.01)], steel, axis="z", center=(0, BARREL_Y, 0), segments=40, closed=True) for z in (0.19, 0.215, 0.24, 0.265)]
    muzzle = t.lathe([(0.036, 0.296), (0.05, 0.302), (0.056, 0.315), (0.056, 0.322), (0.044, 0.324), (0.04, 0.31), (0.036, 0.305)], gun, axis="z", center=(0, BARREL_Y, 0), segments=48, closed=True)
    bore = t.lathe([(0.0, 0.3), (0.04, 0.3), (0.04, 0.31), (0.0, 0.31)], black, axis="z", center=(0, BARREL_Y, 0), segments=40)
    t.piece("Frame", [hull, top, strip, strip2, grip, fore, guard, barrel, muzzle, bore] + sinks, (0, 0, 0), pivot)
    for name, side in (("VentsLeft", -1), ("VentsRight", 1)):
        slats = [s.box((side * 0.0565, 0.05, -0.03 + 0.022 * i), (0.006, 0.066, 0.008), vent, bevel=0.0015, yaw=side * 20) for i in range(6)]
        t.piece(name, slats, (side * 0.0565, 0.05, 0.025), pivot)
    dome = t.lathe([(0.0, 0.0), (0.03, 0.0), (0.028, 0.008), (0.02, 0.016), (0.0, 0.02)], window, axis="y", center=(CORE[0], 0.102, CORE[2]), segments=32)
    t.piece("Window", [dome], CORE, pivot)
    orbits = [s.torus(CORE, 0.016, 0.0012, rim, axis=a, major_segments=32, minor_segments=6) for a in ("x", "z")]
    t.piece("Core", [s.sphere(CORE, (0.011, 0.011, 0.011), black, detail=3)] + orbits, CORE, pivot)
    t.piece("CoreRim", [t.lathe([(0.03, 0.1), (0.034, 0.1), (0.034, 0.104), (0.03, 0.104)], rim, axis="y", center=(CORE[0], 0, CORE[2]), segments=40, closed=True)], CORE, pivot)
    t.piece("PulseBand", [t.lathe([(0.037, -0.003), (0.041, -0.003), (0.041, 0.003), (0.037, 0.003)], band, axis="z", center=(0, BARREL_Y, 0.31), segments=40, closed=True)], (0, BARREL_Y, 0.31), pivot)
    t.node("ModelTip", (0, BARREL_Y, 0.33), pivot)
    t.export("ParticleObliterator", root, HERE, g.argument("preview"), eye=(0.22, 0.17, -0.16), target=(0, 0.05, 0.12))


build()
