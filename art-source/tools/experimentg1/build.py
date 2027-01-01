"""Builds the Experiment G1 suction cannon viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/experimentg1/build.py [-- --preview <png>]
Writes art-source/tools/experimentg1/ExperimentG1.blend and game/Assets/Art/Models/Tools/ExperimentG1/ExperimentG1.fbx.

A garage-built cannon of mismatched parts. Hierarchy (HeldToolView's Model frame), matching SuctionCannonRig:
  ExperimentG1
    Pivot             origin (0, 0, 0); the rig recoils it
      Frame           the riveted body, grip, taped battery, wires and dented brass bell muzzle
      Coils           copper windings round the barrel (glow material, shared with Core)
      Chamber         the glass chamber and its cap
      Core            the glowing core inside the chamber
      Gauge           the pressure gauge facing the player
        Needle        pivot at the dial's center; the rig swings it about Z
      Panel           a loose side plate, pivot at its top screw; the rig rattles it
      ModelTip        the muzzle (0, 0.04, 0.285)
"""

import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

GAUGE = (-0.022, 0.085, -0.032)


def build():
    g.reset_scene()
    rng = random.Random(6)
    steel = g.material("G1Steel", 0x6E757C, roughness=0.45, metallic=0.9)
    olive = g.material("G1Olive", 0x6B7040, roughness=0.6)
    tape = g.material("DuctTape", 0xA8ABAE, roughness=0.55)
    rubber = g.material("G1Rubber", 0x27282B, roughness=0.8)
    brass = g.material("G1Brass", 0xC49A45, roughness=0.3, metallic=1.0)
    copper = g.material("CoilGlow", 0xD9743A, roughness=0.3, metallic=0.8)
    glass = g.material("ChamberGlass", 0xCFE6EE, roughness=0.05)
    red = g.material("WireRed", 0xC0392B, roughness=0.5)
    black = g.material("WireBlack", 0x1E1E20, roughness=0.5)
    dial = g.material("GaugeFace", 0xF2EEDF, roughness=0.4)
    danger = g.material("GaugeRed", 0xD23A2A, roughness=0.4)

    root = g.empty("ExperimentG1")
    pivot = t.node("Pivot", (0, 0, 0), root)
    frame = [s.box((0, -0.035, -0.01), (0.03, 0.09, 0.04), rubber, bevel=0.01, segments=3, pitch=15),
             s.box((0, -0.012, 0.028), (0.006, 0.022, 0.032), steel, bevel=0.002),
             s.box((0, 0.04, 0.05), (0.08, 0.07, 0.16), steel, bevel=0.008, segments=2),
             s.box((0, 0.04, 0.02), (0.084, 0.074, 0.018), tape, bevel=0.003),
             s.box((0.05, 0.06, 0.01), (0.03, 0.05, 0.07), olive, bevel=0.005, roll=8),
             s.cylinder((-0.05, 0.03, 0.03), 0.016, 0.08, olive, axis="z", segments=20, bevel=0.002),
             s.cylinder((-0.05, 0.03, 0.03), 0.0168, 0.016, tape, axis="z", segments=20),
             s.cylinder((0, 0.04, 0.2), 0.02, 0.14, steel, axis="z", segments=28, bevel=0.002)]
    for x in (-0.037, 0.037):
        for y in (0.012, 0.068):
            for z in (-0.02, 0.05, 0.12):
                frame.append(s.sphere((x * 1.03, y, z), (0.0035, 0.0035, 0.0035), brass, detail=1))
    bell = []
    for k in range(6):
        bell.append((0.021 + 0.001 * k + 0.02 * (k / 5) ** 2, 0.26 + 0.005 * k))
    frame.append(t.lathe([(0.0, 0.255)] + [(r + rng.uniform(-0.0008, 0.0008), z) for r, z in bell] + [(0.041, 0.288), (0.035, 0.29), (0.0, 0.29)], brass, axis="z", center=(0, 0.04, 0), segments=30))
    frame.append(s.tube([(-0.05, 0.047, 0.07), (-0.03, 0.08, 0.11), (-0.01, 0.07, 0.15)], 0.0022, red, segments=6))
    frame.append(s.tube([(-0.05, 0.015, 0.07), (-0.035, 0.0, 0.12), (-0.018, 0.02, 0.16)], 0.0022, black, segments=6))
    t.piece("Frame", frame, (0, 0, 0), pivot)
    t.piece("Coils", [t.helix((0, 0.04, 0.2), 0.0245, 0.0032, 0.1, 9, copper, axis="z", segments=8)], (0, 0.04, 0.2), pivot)
    chamber = [t.lathe([(0.0, 0.074), (0.024, 0.074), (0.025, 0.1), (0.024, 0.124), (0.0, 0.124)], glass, axis="y", center=(0, 0, 0.03), segments=28),
               t.lathe([(0.0, 0.123), (0.028, 0.123), (0.028, 0.131), (0.012, 0.136), (0.0, 0.136)], steel, axis="y", center=(0, 0, 0.03), segments=28)]
    t.piece("Chamber", chamber, (0, 0.1, 0.03), pivot)
    bubbles = [s.sphere((rng.uniform(-0.012, 0.012), rng.uniform(0.08, 0.118), 0.03 + rng.uniform(-0.012, 0.012)), (0.002, 0.002, 0.002), copper, detail=1) for _ in range(7)]
    t.piece("Core", [s.sphere((0, 0.098, 0.03), (0.011, 0.011, 0.011), copper, detail=3)] + bubbles, (0, 0.098, 0.03), pivot)
    gauge = t.node("Gauge", GAUGE, pivot)
    gx, gy, gz = GAUGE
    body = t.lathe([(0.0, gz), (0.016, gz), (0.017, gz - 0.004), (0.016, gz - 0.009), (0.0, gz - 0.009)], brass, axis="z", center=(gx, gy, 0), segments=28)
    face = s.cylinder((gx, gy, gz - 0.0095), 0.0135, 0.001, dial, axis="z", segments=28)
    zone = s.box((gx + 0.008, gy + 0.005, gz - 0.0102), (0.007, 0.004, 0.0004), danger, roll=-35)
    stem = s.cylinder((gx, gy - 0.016, gz + 0.004), 0.004, 0.012, brass, axis="y", segments=12)
    t.piece("Dial", [body, face, zone, stem], GAUGE, gauge)
    needle = s.box((gx, gy + 0.005, gz - 0.0108), (0.0012, 0.011, 0.0006), danger)
    t.piece("Needle", [needle, s.cylinder((gx, gy, gz - 0.0108), 0.0018, 0.0008, black, axis="z", segments=10)], (gx, gy, gz - 0.0105), gauge)
    plate = s.box((0.0415, 0.03, 0.08), (0.003, 0.032, 0.05), steel, bevel=0.001, roll=-4)
    screw = s.cylinder((0.0432, 0.044, 0.08), 0.0028, 0.002, brass, axis="x", segments=10)
    t.piece("Panel", [plate, screw], (0.0432, 0.044, 0.08), pivot)
    t.node("ModelTip", (0, 0.04, 0.285), pivot)
    t.export("ExperimentG1", root, HERE, g.argument("preview"), eye=(0.2, 0.15, -0.16), target=(0, 0.04, 0.1))


build()
