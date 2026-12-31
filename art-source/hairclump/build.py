"""Builds the HairClump hair pile model, shown for up to 50 hair: a small clump of locks on a low body (docs/specs/22-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairclump/build.py [-- --preview <png>]
Writes art-source/hairclump/HairClump.blend and game/Assets/Art/Models/HairClump/HairClump.fbx.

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
    locks=55,
    lock_length=0.5,
    lock_width=0.1,
    body=True,
    lobes=[(0.8, 0.3, 0.25)],
    strays=3,
    lie=0.6,
)


def build():
    g.reset_scene()
    root = hair.build_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairClump.blend"))
    print("FBX", g.export_fbx("HairClump", root))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.15, 0.0), 40.0)


build()
