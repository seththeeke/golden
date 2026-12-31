"""Builds the HairClump hair pile model, shown for up to 50 hair: a small puffy clump (docs/specs/22-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairclump/build.py [-- --preview <png>]
Writes art-source/hairclump/HairClump.blend and game/Assets/Art/Models/HairClump/HairClump.fbx.
Build art-source/hairtuftcard first; the preview reads its texture.

Hierarchy: HairClump (root at the pile center on the floor) > Pile (one mesh, footprint radius 1).
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

SPEC = hair.PileSpec(
    name="HairClump",
    seed=23,
    height=0.3,
    puffs=12,
    puff_radius=0.24,
    tufts=320,
    tuft_length=0.34,
    tuft_width=0.3,
    strays=6,
    droop=0.3,
    lobes=[(0.8, 0.3, 0.25)],
    body_triangles=1200,
)


def build():
    g.reset_scene()
    root = hair.build_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairClump.blend"))
    print("FBX", g.export_fbx("HairClump", root, colors="LINEAR"))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.2, 0.0), 40.0)
        g.preview(shot.replace(".png", "_back.png"), (-0.3, 0.5, 2.4), (0.0, 0.3, 0.0), 40.0)


build()
