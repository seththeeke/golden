"""Builds the DiningChair model (docs/specs/26-house-art.md section 4.3).

Run: blender -b --factory-startup --python art-source/diningchair/build.py
Writes art-source/diningchair/DiningChair.blend and game/Assets/Art/Models/DiningChair/DiningChair.fbx.
Frame: the DiningChair prefab's, origin on the floor, 0.45 by 0.95 by 0.45 m, seat facing -z, back at +z.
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

    oak = g.material("ChairOak", 0xB98A5A, roughness=0.45)
    seatfab = g.material("ChairSeat", 0x5B6673, roughness=0.9)
    seat = s.box((0, 0.45, -0.01), (0.44, 0.06, 0.42), seatfab, bevel=0.025, segments=3)
    frame = s.box((0, 0.41, 0), (0.44, 0.03, 0.44), oak, bevel=0.006)
    legs = []
    for x in (-0.195, 0.195):
        legs.append(s.cylinder((x, 0.2, -0.195), 0.014, 0.4, oak, radius_top=0.02, segments=14))
        legs.append(s.tube([(x, 0.0, 0.2), (x, 0.42, 0.205), (x, 0.93, 0.225)], 0.017, oak, 12))
    rest = s.box((0, 0.84, 0.222), (0.42, 0.13, 0.025), oak, bevel=0.008, pitch=-8)
    slats = [s.box((x, 0.66, 0.214), (0.035, 0.3, 0.018), oak, bevel=0.004, pitch=-6) for x in (-0.08, 0.0, 0.08)]
    chair = s.part("DiningChair", [seat, frame, rest] + legs + slats)
    s.model("DiningChair", [chair], HERE)

build()
