"""Builds the pocket black hole gauntlet viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/blackholegauntlet/build.py [-- --preview <png>]
Writes art-source/tools/blackholegauntlet/BlackHoleGauntlet.blend and game/Assets/Art/Models/Tools/BlackHoleGauntlet/BlackHoleGauntlet.fbx.

Hierarchy (HeldToolView's Model frame), matching BlackHoleLauncherRig:
  BlackHoleGauntlet
    Bracer            overlapping dark plates with gold trim, straps, glowing conduits and the palm emitter
    Node0..Node3      the four node lights round the palm, which the rig pulses
    InnerRing         pivot (0, 0, 0.095): a notched gold ring the rig spins one way
    OuterRing         pivot (0, 0, 0.088): a finned dark ring the rig spins the other way
    Orb               pivot (0, 0, 0.115), modelled 1 m across; the rig scales it to 0.035 m
      Core            the black sphere
      Rim             the slightly larger shell the rig lights from behind
    ModelTip          the orb's center
"""

import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402


def octagon_band(inner, outer, z0, z1, mat):
    """A band round the octagonal bracer, its faces parallel to the plates'."""
    ring = lambda r, z: t.polygon(8, r / math.cos(math.pi / 8), (0, 0, z), axis="z", phase=math.pi / 8)
    return t.loft([ring(inner, z0), ring(outer, z0), ring(outer, z1), ring(inner, z1)], mat, cap=False)


def build():
    g.reset_scene()
    plate = g.material("GauntletPlate", 0x23242C, roughness=0.25, metallic=0.9)
    trim = g.material("GauntletGold", 0xC9A14A, roughness=0.25, metallic=1.0)
    strap = g.material("GauntletStrap", 0x3A2A22, roughness=0.7)
    conduit = g.material("ConduitGlow", 0xFFA94A, roughness=0.3)
    node = g.material("NodeGlow", 0xFFB35C, roughness=0.3)
    ring_gold = g.material("RingGold", 0xD9A441, roughness=0.2, metallic=1.0)
    core = g.material("OrbCore", 0x000000, roughness=1.0)
    rim = g.material("OrbRim", 0xFFB35C, roughness=1.0)

    root = g.empty("BlackHoleGauntlet")
    parts = []
    # Three overlapping octagonal plates step out toward the palm, each with a gold lip.
    for k, (z0, z1, r0, r1) in enumerate(((-0.035, 0.0, 0.03, 0.032), (-0.004, 0.034, 0.0325, 0.0345), (0.03, 0.07, 0.035, 0.037))):
        parts.append(t.loft([t.polygon(8, r0 / math.cos(math.pi / 8), (0, 0, z0), axis="z", phase=math.pi / 8), t.polygon(8, r1 / math.cos(math.pi / 8), (0, 0, z1), axis="z", phase=math.pi / 8)], plate))
        parts.append(octagon_band(r1 - 0.0005, r1 + 0.0016, z1 - 0.003, z1, trim))
    for z in (-0.02, 0.018):
        parts.append(octagon_band(0.033, 0.0362, z - 0.004, z + 0.004, strap))
        parts.append(s.box((0.0372, 0.0, z), (0.003, 0.01, 0.012), trim, bevel=0.001))
    for a in (90, 210, 330):
        rad = math.radians(a)
        x, y = math.cos(rad), math.sin(rad)
        parts.append(s.tube([(x * 0.0355, y * 0.0355, -0.03), (x * 0.037, y * 0.037, 0.02), (x * 0.0385, y * 0.0385, 0.068)], 0.0016, conduit, segments=6))
    parts.append(t.lathe([(0.0, 0.07), (0.037, 0.07), (0.037, 0.08), (0.03, 0.086), (0.0, 0.086)], plate, axis="z", segments=40))
    parts.append(t.lathe([(0.012, 0.0855), (0.02, 0.0855), (0.02, 0.0885), (0.012, 0.0885)], trim, axis="z", segments=32, closed=True))
    parts.append(s.cylinder((0, 0, 0.088), 0.011, 0.002, conduit, axis="z", segments=24))
    t.piece("Bracer", parts, (0, 0, 0), root)
    for i in range(4):
        a = math.radians(45 + 90 * i)
        p = (math.cos(a) * 0.03, math.sin(a) * 0.03, 0.09)
        t.piece(f"Node{i}", [s.sphere(p, (0.0045, 0.0045, 0.0045), node, detail=2), s.cylinder((p[0], p[1], 0.087), 0.0055, 0.002, trim, axis="z", segments=12)], p, root)
    inner = [t.lathe([(0.0375, -0.0025), (0.0425, -0.0025), (0.0425, 0.0025), (0.0375, 0.0025)], ring_gold, axis="z", center=(0, 0, 0.095), segments=48, closed=True)]
    for k in range(6):
        a = math.radians(60 * k)
        inner.append(s.box((math.cos(a) * 0.044, math.sin(a) * 0.044, 0.095), (0.004, 0.006, 0.006), conduit, bevel=0.001, roll=-60 * k))
    t.piece("InnerRing", inner, (0, 0, 0.095), root)
    outer = [t.lathe([(0.05, -0.002), (0.054, -0.002), (0.054, 0.002), (0.05, 0.002)], plate, axis="z", center=(0, 0, 0.088), segments=56, closed=True)]
    for k in range(3):
        a = math.radians(120 * k + 30)
        outer.append(s.box((math.cos(a) * 0.058, math.sin(a) * 0.058, 0.088), (0.012, 0.004, 0.008), trim, bevel=0.0012, roll=-120 * k - 30))
    t.piece("OuterRing", outer, (0, 0, 0.088), root)
    orb = t.node("Orb", (0, 0, 0.115), root)
    t.piece("Core", [s.sphere((0, 0, 0.115), (0.5, 0.5, 0.5), core, detail=3)], (0, 0, 0.115), orb)
    t.piece("Rim", [s.sphere((0, 0, 0.115), (0.59, 0.59, 0.59), rim, detail=3)], (0, 0, 0.115), orb)
    t.node("ModelTip", (0, 0, 0.115), root)
    t.export("BlackHoleGauntlet", root, HERE)
    if g.argument("preview"):
        orb.scale = (0.035, 0.035, 0.035)
        g.preview(g.argument("preview"), (0.12, 0.1, -0.14), (0, 0, 0.05), vertical_fov_degrees=40.0)


build()
