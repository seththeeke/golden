"""Builds the RingChandelier model (docs/specs/26-house-art.md section 4.7).

Run: blender -b --factory-startup --python art-source/ringchandelier/build.py
Writes art-source/ringchandelier/RingChandelier.blend and game/Assets/Art/Models/RingChandelier/RingChandelier.fbx.
Frame: a ring chandelier's root at the ceiling; a 1.8 m radius ring 2.4 m below on three cables from canopies, 24 glowing bulbs hanging just below it on sockets.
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

    black = g.material("RingBlack", 0x2A2A2C, roughness=0.35, metallic=0.7)
    brass = g.material("RingBrass", 0xB8913E, roughness=0.3, metallic=1.0)
    glow = g.material("BulbGlow", 0xFFE2B8, roughness=0.2)
    parts = [s.torus((0, -2.4, 0), 1.8, 0.03, black, major_segments=128, minor_segments=12)]
    for k in range(3):
        a = math.pi / 2 + k * 2 * math.pi / 3
        x, z = 1.8 * math.cos(a), 1.8 * math.sin(a)
        parts.append(s.cylinder((x, -1.2, z), 0.004, 2.37, black, segments=8))
        parts.append(s.cylinder((x, -0.012, z), 0.06, 0.024, black, segments=24))
    for k in range(24):
        a = 2 * math.pi * (k + 0.5) / 24
        x, z = 1.8 * math.cos(a), 1.8 * math.sin(a)
        parts.append(s.cylinder((x, -2.44, z), 0.016, 0.04, brass, segments=14))
        parts.append(s.sphere((x, -2.49, z), (0.036, 0.042, 0.036), glow, 2))
    ring = s.part("RingChandelier", parts, 50.0)
    s.model("RingChandelier", [ring], HERE)

build()
