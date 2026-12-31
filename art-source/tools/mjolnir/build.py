"""Builds the Mjolnir viewmodel (docs/specs/27-tool-art.md section 4), an original design.

Run: blender -b --factory-startup --python art-source/tools/mjolnir/build.py [-- --preview <png>]
Writes art-source/tools/mjolnir/Mjolnir.blend and game/Assets/Art/Models/Tools/Mjolnir/Mjolnir.fbx.

Coordinates are in the frame of HeldToolView's Mjolnir root (the code places and pitches it):
  Mjolnir
    Grip              the spiral-wrapped leather grip, bronze collar and pommel
    StrapLeft, StrapRight, StrapBottom   the wrist strap loop
    Head              pivot at (0, 0.14, 0): the rune-carved steel head
      BandFrontWide, BandBackWide        the knotwork bands
      Runes           the carved runes on its side faces
      ModelTip        the front strike face's center
"""

import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402
import golden_tools as t  # noqa: E402

HEAD = (0.0, 0.14, 0.0)
HALF_LENGTH = 0.09
WIDTH = 0.11


def octagon(z, half, y=HEAD[1]):
    """An octagon around the head's long axis at z, flat faces up, down and to the sides."""
    return t.polygon(8, half / math.cos(math.pi / 8), (0.0, y, z), axis="z", phase=math.pi / 8)


def build():
    g.reset_scene()
    steel = g.material("HammerSteel", 0x9AA3AB, roughness=0.28, metallic=1.0)
    dark = g.material("HammerDark", 0x50565C, roughness=0.4, metallic=1.0)
    leather = g.material("HammerLeather", 0x5C3A21, roughness=0.75)
    bronze = g.material("HammerBronze", 0xA07C3E, roughness=0.32, metallic=1.0)

    root = g.empty("Mjolnir")
    grip_core = t.lathe([(0.0, -0.05), (0.012, -0.05), (0.013, 0.0), (0.0125, 0.085), (0.0, 0.085)], leather, axis="y", segments=28)
    wrap = t.helix((0, 0.017, 0), 0.0132, 0.0026, 0.13, 7.5, leather, axis="y", segments=8)
    collar = t.lathe([(0.0, 0.084), (0.017, 0.084), (0.019, 0.09), (0.017, 0.098), (0.0, 0.098)], bronze, axis="y", segments=32)
    pommel = t.loft([t.polygon(8, r, (0, y, 0), axis="y", phase=math.pi / 8) for r, y in ((0.012, -0.05), (0.02, -0.056), (0.021, -0.066), (0.014, -0.074), (0.006, -0.077))], bronze)
    t.piece("Grip", [grip_core, wrap, collar, pommel], (0, 0, 0), root)
    for name, side in (("StrapLeft", -1), ("StrapRight", 1)):
        strap = s.tube([(side * 0.006, -0.075, 0), (side * 0.013, -0.095, 0.002), (side * 0.018, -0.118, 0.0), (side * 0.016, -0.13, 0.0)], 0.0028, leather, segments=8)
        t.piece(name, [strap], (side * 0.01, -0.1, 0), root)
    bottom = s.tube([(-0.016, -0.13, 0), (-0.01, -0.137, 0), (0.0, -0.139, 0), (0.01, -0.137, 0), (0.016, -0.13, 0)], 0.0028, leather, segments=8)
    t.piece("StrapBottom", [bottom], (0, -0.136, 0), root)

    head = t.node("Head", HEAD, root)
    # The block: an octagonal prism whose ends step in to bevelled strike faces.
    rings = []
    for z, half in ((-HALF_LENGTH - 0.006, 0.036), (-HALF_LENGTH, 0.046), (-HALF_LENGTH + 0.008, 0.055), (HALF_LENGTH - 0.008, 0.055), (HALF_LENGTH, 0.046), (HALF_LENGTH + 0.006, 0.036)):
        rings.append(octagon(z, half))
    block = t.loft(rings, steel)
    faces = [t.loft([octagon(sign * (HALF_LENGTH + 0.006), 0.036), octagon(sign * (HALF_LENGTH + 0.009), 0.03)], dark) for sign in (-1, 1)]
    t.piece("Block", [block] + faces, HEAD, head)
    for name, z in (("BandFrontWide", 0.055), ("BandBackWide", -0.055)):
        band = t.loft([octagon(z - 0.008, 0.058), octagon(z - 0.006, 0.06), octagon(z + 0.006, 0.06), octagon(z + 0.008, 0.058)], bronze)
        knots = []
        for side in (-1, 1):
            for lean in (-35, 35):
                knots.append(s.box((side * 0.06, HEAD[1], z), (0.003, 0.004, 0.026), bronze, bevel=0.001, pitch=lean))
        t.piece(name, [band] + knots, (0, HEAD[1], z), head)
    # Carved runes, raised a hair, on both side faces and the top: simple original glyphs of straight strokes.
    glyphs = [[(0, -1, 0, 1), (0, 0.3, 0.6, 1)], [(0, -1, 0, 1), (0, 1, 0.6, 0.3), (0.6, 0.3, 0, -0.2)], [(-0.5, -1, 0.5, 1), (0.5, -1, -0.5, 1)], [(0, -1, 0, 1), (0, 0, 0.6, -0.6), (0, 0, 0.6, 0.6)]]
    strokes = []
    for face_x in (-1, 1):
        for gi, glyph in enumerate(glyphs):
            zc = -0.03 + 0.02 * gi
            for x0, y0, x1, y1 in glyph:
                za, ya = zc + 0.006 * x0, HEAD[1] + 0.012 * y0
                zb, yb = zc + 0.006 * x1, HEAD[1] + 0.012 * y1
                length = math.hypot(zb - za, yb - ya)
                angle = math.degrees(math.atan2(yb - ya, zb - za))
                strokes.append(s.box((face_x * 0.0555, (ya + yb) / 2, (za + zb) / 2), (0.0012, 0.0018, length), bronze, pitch=-angle))
    t.piece("Runes", strokes, HEAD, head)
    t.node("ModelTip", (0.0, HEAD[1], HALF_LENGTH + 0.014), head)
    t.export("Mjolnir", root, HERE, g.argument("preview"), eye=(0.28, 0.2, 0.25), target=(0, 0.06, 0))


build()
