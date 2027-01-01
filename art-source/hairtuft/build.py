"""Builds the HairTuft hair pile model, shown for up to 10 hair: a wisp of a few tufts on two small puffs (docs/specs/25-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairtuft/build.py [-- --preview <png>]
Writes art-source/hairtuft/HairTuft.blend and game/Assets/Art/Models/HairTuft/HairTuft.fbx.
Build art-source/hairwispcard first; the preview reads its texture.

Hierarchy: HairTuft (root at the pile center on the floor) > Pile (one mesh, footprint radius 1),
stacked balls of clumped hair, matted below and airy on top.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

SPEC = hair.ClumpSpec(
    name="HairTuft",
    seed=11,
    height=0.32,
    balls=3,
    ball_radius=0.36,
    cards=10,
    flyaways=3,
    strays=2,
)


def build():
    g.reset_scene()
    root = hair.build_clump_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairTuft.blend"))
    print("FBX", g.export_fbx("HairTuft", root, colors="LINEAR"))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.2, 0.0), 40.0)
        g.preview(shot.replace(".png", "_back.png"), (-0.3, 0.5, 2.4), (0.0, 0.3, 0.0), 40.0)


build()
