"""Builds the EntryChandelier model (docs/specs/26-house-art.md section 4.7).

Run: blender -b --factory-startup --python art-source/entrychandelier/build.py
Writes art-source/entrychandelier/EntryChandelier.blend and game/Assets/Art/Models/EntryChandelier/EntryChandelier.fbx.
Frame: the entry chandelier's root at the ceiling; a rod down 1.2 m, a hub, eight curved arms to a 0.9 m lower ring, a 0.6 m upper ring 0.2 m above it, eight candles and a ceiling canopy. No light and no glow.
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

    brass = g.material("ChandelierBrass", 0xB8913E, roughness=0.3, metallic=1.0)
    candle = g.material("CandleWhite", 0xF3EEE2, roughness=0.6)
    parts = [s.cylinder((0, -0.02, 0), 0.08, 0.04, brass, segments=32), s.cylinder((0, -0.6, 0), 0.012, 1.15, brass, segments=12),
             s.sphere((0, -0.6, 0), (0.05, 0.07, 0.05), brass, 3), s.torus((0, -1.2, 0), 0.45, 0.014, brass, major_segments=64, minor_segments=10),
             s.torus((0, -1.0, 0), 0.3, 0.012, brass, major_segments=56, minor_segments=10), s.sphere((0, -1.2, 0), (0.06, 0.05, 0.06), brass, 3)]
    for k in range(8):
        a = 2 * math.pi * k / 8
        c, sn = math.cos(a), math.sin(a)
        pts = [(0.03 * c, -0.62, 0.03 * sn), (0.2 * c, -0.66, 0.2 * sn), (0.36 * c, -0.85, 0.36 * sn), (0.45 * c, -1.08, 0.45 * sn), (0.45 * c, -1.19, 0.45 * sn)]
        parts.append(s.tube(pts, 0.009, brass, 8))
        parts.append(s.cylinder((0.45 * c, -1.17, 0.45 * sn), 0.028, 0.03, brass, segments=16, radius_top=0.035))
        parts.append(s.cylinder((0.45 * c, -1.1, 0.45 * sn), 0.016, 0.13, candle, segments=12))
    chandelier = s.part("EntryChandelier", parts, 50.0)
    s.model("EntryChandelier", [chandelier], HERE)

build()
