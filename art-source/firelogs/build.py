"""Builds the FireLogs model (docs/specs/26-house-art.md section 4.4).

Run: blender -b --factory-startup --python art-source/firelogs/build.py
Frame: origin on the firebox floor at the opening's center; three split oak logs on an iron grate,
inside 1.8 by 0.5 by 0.35 m.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))


def build():
    g.reset_scene()
    iron = g.material("GrateIron", 0x232325, roughness=0.6, metallic=0.7)
    bark = g.material("LogBark", 0x5A3E2B, roughness=0.95)
    cut = g.material("LogCut", 0xC9A27A, roughness=0.9)
    parts = [s.box((0, 0.06, 0), (1.1, 0.025, 0.035), iron, bevel=0.005), s.box((0, 0.06, 0.18), (1.1, 0.025, 0.035), iron, bevel=0.005)]
    for x in (-0.5, -0.17, 0.17, 0.5):
        parts.append(s.box((x, 0.04, 0.09), (0.03, 0.08, 0.3), iron, bevel=0.005))
    for x, y, z, r, yaw in ((-0.18, 0.15, 0.08, 0.065, 4), (0.2, 0.15, 0.1, 0.06, -6), (0.0, 0.26, 0.09, 0.055, 2)):
        parts.append(s.cylinder((x, y, z), r, 0.9, bark, axis="x", segments=14, yaw=yaw))
        for end in (-0.45, 0.45):
            parts.append(s.cylinder((x + end, y, z), r * 0.92, 0.01, cut, axis="x", segments=14, yaw=yaw))
    logs = s.part("FireLogs", parts, 50.0)
    s.model("FireLogs", [logs], HERE)


build()
