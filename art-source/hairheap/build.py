"""Builds the HairHeap hair pile model, shown for up to 250 hair: a lumpy fluffy heap with three lobes (docs/specs/25-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairheap/build.py [-- --preview <png>]
Writes art-source/hairheap/HairHeap.blend and game/Assets/Art/Models/HairHeap/HairHeap.fbx.
Build art-source/hairwispcard first; the preview reads its texture.

Hierarchy: HairHeap (root at the pile center on the floor) > Pile (one mesh, footprint radius 1),
stacked balls of clumped hair, matted below and airy on top.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

SPEC = hair.ClumpSpec(
    name="HairHeap",
    seed=53,
    height=0.66,
    balls=36,
    ball_radius=0.24,
    cards=12,
    flyaways=11,
    strays=6,
)


def build():
    g.reset_scene()
    root = hair.build_clump_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairHeap.blend"))
    print("FBX", g.export_fbx("HairHeap", root, colors="LINEAR"))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.2, 0.0), 40.0)
        g.preview(shot.replace(".png", "_back.png"), (-0.3, 0.5, 2.4), (0.0, 0.3, 0.0), 40.0)


build()
