"""Builds the cordless hand vacuum viewmodel (docs/specs/27-tool-art.md section 4).

Run: blender -b --factory-startup --python art-source/tools/handvacuum/build.py [-- --preview <png>]
Writes art-source/tools/handvacuum/HandVacuum.blend and game/Assets/Art/Models/Tools/HandVacuum/HandVacuum.fbx.

Hierarchy, in Unity coordinates (HeldToolView's Model frame), matching HandVacuumRig's nodes:
  HandVacuum
    Body              origin (0, 0, 0); the rig jitters it while collecting
      Shell           white motor housing, orange accents, vent slots, grip, battery, nozzle
      Trigger         pivot at its hinge (0, -0.004, 0.006); the rig squeezes it
      Fan             pivot (0, 0.02, -0.06) behind the rear grille; the rig spins it about Z
      DustCup         the clear cyclone cup, its cone and band
      CupFill         a unit cylinder along Z (1 m across, 2 m long) the rig scales and places
      Bar0..Bar3      the battery's four charge bars, which the rig lights
      ModelTip        the nozzle's mouth
"""

import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

CUP_Y = 0.02
CUP_Z = 0.1
CUP_R = 0.028
CUP_LEN = 0.09


def build():
    g.reset_scene()
    white = g.material("ShellWhite", 0xF1F1EE, roughness=0.3)
    orange = g.material("AccentOrange", 0xF07A2A, roughness=0.35)
    rubber = g.material("GripRubber", 0x2B2D31, roughness=0.8)
    grille = g.material("Grille", 0x45484E, roughness=0.5, metallic=0.6)
    clear = g.material("CupClear", 0xDDEBF2, roughness=0.05)
    cone = g.material("CycloneGrey", 0xB9C0C6, roughness=0.3)
    fill = g.material("CupHair", 0xD9A441, roughness=0.9)
    bar = g.material("ChargeBar", 0x58E07A, roughness=0.3)
    fan_mat = g.material("FanBlade", 0x8C9096, roughness=0.3, metallic=0.8)

    root = g.empty("HandVacuum")
    body = t.node("Body", (0, 0, 0), root)
    # The motor housing: a rounded drum behind the cup, an orange ring where the cup docks.
    motor = t.lathe([(0.0, -0.064), (0.024, -0.064), (0.032, -0.056), (0.035, -0.04), (0.035, 0.03), (0.031, 0.045), (0.0, 0.045)], white, axis="z", center=(0, CUP_Y, 0), segments=40)
    dock = t.lathe([(0.03, 0.045), (0.034, 0.045), (0.034, 0.056), (0.03, 0.056)], orange, axis="z", center=(0, CUP_Y, 0), segments=40, closed=True)
    vents = [s.box((side * 0.0345, CUP_Y + dy, -0.02), (0.003, 0.003, 0.05), grille, bevel=0.001) for side in (-1, 1) for dy in (-0.012, -0.004, 0.004, 0.012)]
    rear = t.lathe([(0.017, -0.066), (0.025, -0.066), (0.025, -0.063), (0.017, -0.063)], grille, axis="z", center=(0, CUP_Y, 0), segments=32, closed=True)
    spokes = [s.box((0, CUP_Y, -0.067), (0.05, 0.002, 0.002), white, yaw=0, roll=a) for a in (0, 45, 90, 135)]
    # The pistol grip, raked back 18 degrees, with an orange spine and a rubber overmold.
    grip = s.box((0, -0.04, -0.025), (0.028, 0.085, 0.034), rubber, bevel=0.012, segments=3, pitch=-18)
    spine = s.box((0, -0.035, -0.041), (0.012, 0.08, 0.006), orange, bevel=0.003, pitch=-18)
    battery = s.box((0, -0.088, -0.045), (0.042, 0.024, 0.064), white, bevel=0.008, segments=3, pitch=-18)
    window = s.box((0, -0.076, -0.072), (0.03, 0.006, 0.008), grille, bevel=0.002, pitch=-18)
    # The crevice nozzle, tapering from the cup to a flat rubber mouth.
    nozzle = t.loft([t.rounded_rect(hu, hv, 0.006, (0, y, z), axis="z") for hu, hv, y, z in ((0.03, 0.028, CUP_Y, 0.145), (0.028, 0.02, 0.016, 0.17), (0.024, 0.011, 0.009, 0.2))], white)
    mouth = t.loft([t.rounded_rect(0.025, 0.012, 0.005, (0, 0.007, z), axis="z") for z in (0.199, 0.212)], rubber)
    t.piece("Shell", [motor, dock, rear] + vents + spokes + [grip, spine, battery, window, nozzle, mouth], (0, 0, 0), body)

    trigger = s.box((0, -0.012, 0.0), (0.012, 0.022, 0.012), orange, bevel=0.004, pitch=-18)
    t.piece("Trigger", [trigger], (0, -0.004, 0.006), body)
    blades = [s.box((0, CUP_Y, -0.06), (0.044, 0.007, 0.002), fan_mat, bevel=0.0008, roll=60 * i, yaw=12) for i in range(6)]
    hub = s.cylinder((0, CUP_Y, -0.06), 0.008, 0.004, white, axis="z", segments=16)
    t.piece("Fan", blades + [hub], (0, CUP_Y, -0.06), body)

    cup = t.lathe([(0.0, CUP_Z - CUP_LEN / 2), (CUP_R, CUP_Z - CUP_LEN / 2), (CUP_R + 0.001, CUP_Z), (CUP_R, CUP_Z + CUP_LEN / 2), (0.0, CUP_Z + CUP_LEN / 2)], clear, axis="z", center=(0, CUP_Y, 0), segments=40)
    inner = t.lathe([(0.0, CUP_Z - 0.044), (0.016, CUP_Z - 0.044), (0.006, CUP_Z + 0.02), (0.0, CUP_Z + 0.02)], cone, axis="z", center=(0, CUP_Y, 0), segments=24)
    band = t.lathe([(CUP_R, CUP_Z + CUP_LEN / 2 - 0.004), (CUP_R + 0.003, CUP_Z + CUP_LEN / 2 - 0.004), (CUP_R + 0.003, CUP_Z + CUP_LEN / 2 + 0.002), (CUP_R, CUP_Z + CUP_LEN / 2 + 0.002)], orange, axis="z", center=(0, CUP_Y, 0), segments=40, closed=True)
    release = s.box((0, CUP_Y + CUP_R + 0.003, CUP_Z + 0.03), (0.012, 0.006, 0.014), orange, bevel=0.002)
    t.piece("DustCup", [cup, inner, band, release], (0, CUP_Y, CUP_Z), body)
    unit = t.lathe([(0.0, -1.0), (0.5, -1.0), (0.5, 1.0), (0.0, 1.0)], fill, axis="z", segments=24)
    t.piece("CupFill", [unit], (0, 0, 0), body)
    for i in range(4):
        b = s.box((-0.009 + 0.006 * i, -0.0738, -0.0733), (0.0045, 0.004, 0.005), bar, bevel=0.0006, pitch=-18)
        t.piece(f"Bar{i}", [b], (-0.009 + 0.006 * i, -0.0738, -0.0733), body)
    t.node("ModelTip", (0, 0.006, 0.215), body)
    t.export("HandVacuum", root, HERE)
    if g.argument("preview"):
        bpy_fill = [o for o in root.children_recursive if o.name == "CupFill"][0]
        bpy_fill.scale = (0.03, 0.03, 0.02)
        bpy_fill.location = g.to_blender((0, CUP_Y - 0.01, CUP_Z))
        g.preview(g.argument("preview"), (0.22, 0.08, -0.12), (0, 0.0, 0.07), vertical_fov_degrees=40.0)


build()
