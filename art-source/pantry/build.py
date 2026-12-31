"""Builds the Pantry model (docs/specs/26-house-art.md section 4.9).

Run: blender -b --factory-startup --python art-source/pantry/build.py
Frame: the Pantry prefab root's, origin on the floor, 1.2 by 2.0 by 0.6 m, its doors facing +z.
Two objects, one material each, because InteractableHighlight tints one color per renderer:
  Body     the sage shaker cabinet: carcass, toe kick, crown cap and two tall recessed-panel doors
  Handles  two brass bar pulls and a brass name plate
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))


def build():
    g.reset_scene()
    sage = g.material("PantrySage", 0x8FA593, roughness=0.5)
    brass = g.material("PantryBrass", 0xB8913E, roughness=0.25, metallic=1.0)
    w, h, d = 1.2, 2.0, 0.6
    body = [
        s.box((0, 0.05, -0.02), (w - 0.06, 0.1, d - 0.08), sage, bevel=0.004),
        s.box((0, 1.02, -0.01), (w, 1.86, d - 0.02), sage, bevel=0.006),
        s.box((0, 1.965, 0.0), (w, 0.07, d), sage, bevel=0.012, segments=3),
        s.box((0, 1.93, 0.01), (w - 0.02, 0.02, d - 0.02), sage, bevel=0.006),
    ]
    door_w, door_h, door_y = 0.585, 1.78, 1.03
    for side in (-1, 1):
        x = side * (door_w / 2 + 0.0075)
        body.append(s.box((x, door_y, 0.28), (door_w, door_h, 0.024), sage, bevel=0.006))
        for y, ph in ((door_y + 0.42, 0.78), (door_y - 0.46, 0.7)):
            body.append(s.box((x, y, 0.293), (door_w - 0.16, ph, 0.006), sage, bevel=0.012, segments=3))
    handles = []
    for side in (-1, 1):
        x = side * 0.06
        handles.append(s.cylinder((x, 1.05, 0.33), 0.011, 0.36, brass, segments=16))
        for dy in (-0.15, 0.15):
            handles.append(s.cylinder((x, 1.05 + dy, 0.308), 0.008, 0.03, brass, axis="z", segments=12))
    handles.append(s.box((0, 1.82, 0.296), (0.3, 0.07, 0.006), brass, bevel=0.003))
    s.model("Pantry", [s.part("Body", body), s.part("Handles", handles)], HERE)


build()
