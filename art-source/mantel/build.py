"""Builds the Mantel model (docs/specs/26-house-art.md section 4.4).

Run: blender -b --factory-startup --python art-source/mantel/build.py
Frame: the graybox Fireplace/Mantel's, centered on its 5.06 by 0.076 by 0.7 m box; the room is
toward -z and the brick base's face lies at z -0.259. A white painted shelf with a rounded
front edge, and a cove molding under it along the base's face and returns.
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
    white = g.material("MantelWhite", 0xF4F2EC, roughness=0.45)
    shelf = s.box((0, 0, 0), (5.06, 0.076, 0.7), white, bevel=0.018, segments=3)
    cove = []
    pts = [(0.0, 0.0), (0.0, -0.07)]
    for i in range(1, 9):
        t = i / 8
        pts.append((-0.06 * math.sin(math.pi * 0.5 * t), -0.07 + 0.07 * (1 - math.cos(math.pi * 0.5 * t))))
    pts.append((-0.06, 0.0))
    profile = [(a - 0.259, b - 0.038) for a, b in pts]
    cove.append(s.extrude_profile(profile, 4.82, white, "CoveFront"))
    mantel = s.part("Mantel", [shelf] + cove, 40.0)
    s.model("Mantel", [mantel], HERE)


build()
