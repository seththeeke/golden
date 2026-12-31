"""Builds the HairDrift hair pile model, shown for more than 250 hair: a towering fluffy drift with three lobes (docs/specs/25-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairdrift/build.py [-- --preview <png>]
Writes art-source/hairdrift/HairDrift.blend and game/Assets/Art/Models/HairDrift/HairDrift.fbx.
Build art-source/hairwispcard first; the preview reads its texture.

Hierarchy: HairDrift (root at the pile center on the floor) > Pile (one mesh, footprint radius 1),
stacked balls of clumped hair, matted below and airy on top.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

SPEC = hair.ClumpSpec(
    name="HairDrift",
    seed=71,
    height=0.74,
    balls=56,
    ball_radius=0.22,
    cards=12,
    flyaways=14,
    strays=8,
)


def build():
    g.reset_scene()
    root = hair.build_clump_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairDrift.blend"))
    print("FBX", g.export_fbx("HairDrift", root, colors="LINEAR"))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.2, 0.0), 40.0)
        g.preview(shot.replace(".png", "_back.png"), (-0.3, 0.5, 2.4), (0.0, 0.3, 0.0), 40.0)


build()
