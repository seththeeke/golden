"""Builds the HairTuft hair pile model, shown for up to 10 hair: a few loose locks lying on the floor (docs/specs/22-art-pipeline.md section 4.4).

Run: blender -b --factory-startup --python art-source/hairtuft/build.py [-- --preview <png>]
Writes art-source/hairtuft/HairTuft.blend and game/Assets/Art/Models/HairTuft/HairTuft.fbx.

Hierarchy: HairTuft (root at the pile center on the floor) > Pile (one mesh, footprint radius 1).
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_hair as hair  # noqa: E402

SPEC = hair.PileSpec(
    name="HairTuft",
    seed=11,
    height=0.1,
    locks=7,
    lock_length=0.55,
    lock_width=0.11,
    body=False,
    lobes=[],
    strays=0,
    lie=0.9,
)


def build():
    g.reset_scene()
    root = hair.build_pile(SPEC)
    here = os.path.dirname(os.path.abspath(__file__))
    g.save_blend(os.path.join(here, "HairTuft.blend"))
    print("FBX", g.export_fbx("HairTuft", root))
    shot = g.argument("preview")
    if shot:
        g.preview(shot, (1.7, 1.4, -1.9), (0.0, 0.15, 0.0), 40.0)


build()
