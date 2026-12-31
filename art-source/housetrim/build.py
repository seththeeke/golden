"""Builds the white trim profiles (docs/specs/26-house-art.md section 4.2).

Run: blender -b --factory-startup --python art-source/housetrim/build.py
Writes Baseboard and CrownMolding under game/Assets/Art/Models/, each 1 m long along local x
so HouseSkins stretches it along each run, with the graybox run's local frame:
  Baseboard     centered on the run's box: y from -0.0667 to 0.0667 (0.1334 m, 5.25 in),
                back at z -0.0095 on the wall, front up to z 0.0095 on the room side
  CrownMolding  origin at the wall-ceiling corner: down the wall to y -0.1, out along the
                ceiling to z 0.1, an ogee face between
"""

import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
WHITE = 0xF4F2EC


def baseboard(mat):
    back, front = -0.0095, 0.0095
    bottom, top = -0.0667, 0.0667
    pts = [(back, bottom), (front, bottom), (front, 0.035)]
    for i in range(1, 9):
        t = i / 8
        a = math.pi * t
        pts.append((front - 0.004 * (1 - math.cos(a)) * 0.5 - 0.003 * t, 0.035 + 0.012 * t))
    for i in range(1, 9):
        t = i / 8
        pts.append((front - 0.007 - 0.0075 * math.sin(math.pi * 0.5 * t), 0.047 + (top - 0.047) * t))
    pts.append((back, top))
    return s.extrude_profile(pts, 1.0, mat, "Baseboard")


def crown(mat):
    pts = [(0.0, 0.0), (0.0, -0.1), (0.012, -0.1), (0.012, -0.088)]
    for i in range(1, 17):
        t = i / 16
        z = 0.012 + (0.088 - 0.012) * t
        y = -0.088 + (0.076) * (t - 0.18 * math.sin(2 * math.pi * t))
        pts.append((z, y))
    pts += [(0.088, -0.012), (0.1, -0.012), (0.1, 0.0)]
    return s.extrude_profile(pts, 1.0, mat, "CrownMolding")


def build():
    for name, fn in (("Baseboard", baseboard), ("CrownMolding", crown)):
        g.reset_scene()
        mat = g.material("TrimWhite", WHITE, roughness=0.45)
        obj = fn(mat)
        g.shade_smooth(obj, 30.0)
        s.model(name, [obj], HERE)


build()
