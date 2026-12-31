"""Builds the FireplaceTools model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/fireplacetools/build.py
Writes art-source/fireplacetools/FireplaceTools.blend and game/Assets/Art/Models/FireplaceTools/FireplaceTools.fbx.
Frame: the FireplaceTools graybox piece's, origin on the floor at the stand's center, 0.3 by 0.8 by 0.3 m.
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

    iron = g.material("Iron", 0x2B2B2D, roughness=0.5, metallic=0.8)
    brass = g.material("ToolBrass", 0xB8913E, roughness=0.3, metallic=1.0)
    bristle = g.material("Bristle", 0x3A2E24, roughness=0.95)
    parts = [s.cylinder((0, 0.01, 0), 0.13, 0.02, iron, segments=32, bevel=0.004), s.cylinder((0, 0.36, 0), 0.012, 0.7, iron, segments=12),
             s.torus((0, 0.72, 0), 0.11, 0.008, iron, major_segments=32, minor_segments=8), s.sphere((0, 0.78, 0), (0.03, 0.03, 0.03), brass, 2)]
    for k, kind in enumerate(("poker", "shovel", "brush", "tongs")):
        a = math.pi * 0.25 + k * math.pi * 0.5
        x, z = 0.11 * math.cos(a), 0.11 * math.sin(a)
        parts.append(s.cylinder((x, 0.42, z), 0.007, 0.56, iron, segments=10))
        parts.append(s.cylinder((x, 0.71, z), 0.013, 0.08, brass, segments=12))
        if kind == "poker":
            parts.append(s.tube([(x, 0.14, z), (x, 0.08, z), (x + 0.03 * math.cos(a), 0.06, z + 0.03 * math.sin(a))], 0.007, iron, 8))
        elif kind == "shovel":
            parts.append(s.box((x, 0.1, z), (0.1, 0.1, 0.01), iron, bevel=0.004, yaw=-math.degrees(a) + 90))
        elif kind == "brush":
            parts.append(s.cylinder((x, 0.1, z), 0.035, 0.1, bristle, segments=14, radius_top=0.02))
        else:
            parts.append(s.cylinder((x + 0.012, 0.12, z), 0.006, 0.12, iron, segments=8))
    tools = s.part("FireplaceTools", parts)
    s.model("FireplaceTools", [tools], HERE)

build()
