"""Builds the HairMound hair pile model, shown for up to 100 hair: a rounded fluffy mound (docs/specs/22-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairmound/build.py [-- --preview <png>]
Writes art-source/hairmound/HairMound.blend and game/Assets/Art/Models/HairMound/HairMound.fbx.
Build art-source/hairtuftcard first; the preview reads its texture.

Hierarchy: HairMound (root at the pile center on the floor) > Pile (one mesh, footprint radius 1).
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

SPEC = hair.PileSpec(
    name="HairMound",
    seed=37,
    height=0.45,
    puffs=20,
    puff_radius=0.24,
    tufts=280,
    tuft_length=0.31,
    tuft_width=0.27,
    strays=9,
    droop=0.3,
    lobes=[(2.2, 0.35, 0.2), (4.6, 0.4, 0.15)],
    body_triangles=2500,
)


def build():
    g.reset_scene()
    root = hair.build_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairMound.blend"))
    print("FBX", g.export_fbx("HairMound", root, colors="LINEAR"))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.2, 0.0), 40.0)
        g.preview(shot.replace(".png", "_back.png"), (-0.3, 0.5, 2.4), (0.0, 0.3, 0.0), 40.0)


build()
