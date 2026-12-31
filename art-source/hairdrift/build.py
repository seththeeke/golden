"""Builds the HairDrift hair pile model, shown for more than 250 and up to 500 hair: a towering drift with three lobes and a scatter of strays (docs/specs/22-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairdrift/build.py [-- --preview <png>]
Writes art-source/hairdrift/HairDrift.blend and game/Assets/Art/Models/HairDrift/HairDrift.fbx.

Hierarchy: HairDrift (root at the pile center on the floor) > Pile (one mesh, footprint radius 1).
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

SPEC = hair.PileSpec(
    name="HairDrift",
    seed=71,
    height=0.62,
    locks=250,
    lock_length=0.44,
    lock_width=0.072,
    body=True,
    lobes=[(1.0, 0.3, 0.35), (2.9, 0.45, 0.3), (4.9, 0.4, 0.25)],
    strays=16,
    lie=0.4,
)


def build():
    g.reset_scene()
    root = hair.build_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairDrift.blend"))
    print("FBX", g.export_fbx("HairDrift", root))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.15, 0.0), 40.0)


build()
