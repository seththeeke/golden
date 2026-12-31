"""Builds the hair tuft card texture (docs/specs/22-art-pipeline.md section 4.5).

Run: blender -b --factory-startup --python art-source/hairtuftcard/build.py [-- --preview <png>]
Writes game/Assets/Art/Textures/HairTuftCard.png, 1024 by 1024 RGBA.

A fan of 90 fine, tapered, gently curving strands, 2 to 3.5 pixels wide at the root and 1 at the tip, that rise from a soft root at the bottom
center (v = 0) to wispy tips at the top (v = 1). Alpha cuts the tuft; RGB is a light-to-white
gradient from root to tip that the material's base color tints.
"""

import math
import os
import random
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402

SIZE = 1024
STRANDS = 90
SEED = 5


def build():
    rng = random.Random(SEED)
    alpha = np.zeros((SIZE, SIZE), dtype=np.float32)
    ys, xs = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    for _ in range(STRANDS):
        root_x = 0.5 + rng.uniform(-0.09, 0.09)
        tip_x = 0.5 + rng.uniform(-0.40, 0.40)
        tip_y = rng.uniform(0.70, 0.98)
        bend = rng.uniform(-0.12, 0.12)
        base_width = rng.uniform(0.0020, 0.0034)
        for k in range(420):
            t = k / 419
            x = root_x + (tip_x - root_x) * t + bend * math.sin(math.pi * t)
            y = 0.03 + (tip_y - 0.03) * t
            r = base_width * (1.0 - t) ** 0.6 + 0.0009
            cx, cy, rr = x * SIZE, y * SIZE, r * SIZE
            x0, x1 = int(max(0, cx - rr - 2)), int(min(SIZE, cx + rr + 3))
            y0, y1 = int(max(0, cy - rr - 2)), int(min(SIZE, cy + rr + 3))
            if x1 <= x0 or y1 <= y0:
                continue
            d = np.sqrt((xs[y0:y1, x0:x1] - cx) ** 2 + (ys[y0:y1, x0:x1] - cy) ** 2)
            stamp = np.clip(rr + 1.0 - d, 0.0, 1.0)
            alpha[y0:y1, x0:x1] = np.maximum(alpha[y0:y1, x0:x1], stamp)
    root = np.exp(-(((xs / SIZE - 0.5) / 0.05) ** 2 + ((ys / SIZE - 0.0) / 0.03) ** 2))
    alpha = np.maximum(alpha, np.clip(root * 1.2, 0, 1))
    v = ys / SIZE
    shade = 0.72 + 0.28 * np.clip(v / 0.8, 0, 1)
    rgba = np.stack([shade, shade * 0.98, shade * 0.95, alpha], axis=-1)
    image = bpy.data.images.new("HairTuftCard", SIZE, SIZE, alpha=True)
    image.pixels = rgba.astype(np.float32).ravel()
    folder = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures")
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, "HairTuftCard.png")
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    print("PNG", path, "coverage %.2f" % float((alpha > 0.4).mean()))
    shot = g.argument("preview")
    if shot:
        preview = bpy.data.images.new("Preview", SIZE, SIZE, alpha=False)
        flat = np.stack([0.3 + 0.7 * alpha * shade] * 3 + [np.ones_like(alpha)], axis=-1)
        preview.pixels = flat.astype(np.float32).ravel()
        preview.filepath_raw = shot
        preview.file_format = "PNG"
        preview.save()


build()
