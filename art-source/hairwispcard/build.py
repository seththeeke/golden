"""Builds the hair wisp card texture (docs/specs/25-art-pipeline.md section 4.5).

Run: blender -b --factory-startup --python art-source/hairwispcard/build.py [-- --preview <png>]
Writes game/Assets/Art/Textures/HairWispCard.png, 1024 by 1024 RGBA.

A ball of tangled hair seen from any side: 700 fine strands that curl around the card's
center, 0.5 to 1.3 pixels wide, pulled gently inward so they crowd the middle and thin out
toward a lumpy edge, the very middle thinned to 0.65, with a few loose ends reaching past it; no solid fill, so crossing cards never show an edge. Alpha cuts the strands; RGB runs from a darker middle to
light tips, and the material's base color tints it.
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
STRANDS = 700
STEPS = 360
EDGE = 0.43
SEED = 9


def stamp(alpha, xs, ys, cx, cy, rr, tone=None, value=1.0):
    x0, x1 = int(max(0, cx - rr - 2)), int(min(SIZE, cx + rr + 3))
    y0, y1 = int(max(0, cy - rr - 2)), int(min(SIZE, cy + rr + 3))
    if x1 <= x0 or y1 <= y0:
        return
    d = np.sqrt((xs[y0:y1, x0:x1] - cx) ** 2 + (ys[y0:y1, x0:x1] - cy) ** 2)
    cover = np.clip(rr + 1.0 - d, 0.0, 1.0)
    if tone is not None:
        tone[y0:y1, x0:x1] = np.where(cover > alpha[y0:y1, x0:x1], value, tone[y0:y1, x0:x1])
    alpha[y0:y1, x0:x1] = np.maximum(alpha[y0:y1, x0:x1], cover)


def build():
    rng = random.Random(SEED)
    alpha = np.zeros((SIZE, SIZE), dtype=np.float32)
    tone = np.ones((SIZE, SIZE), dtype=np.float32)
    ys, xs = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    lumps = [(rng.uniform(0, 2 * math.pi), rng.uniform(0.06, 0.14)) for _ in range(5)]

    def edge(angle):
        """The clump's lumpy outline radius at `angle`."""
        return EDGE * (0.78 + sum(a * math.cos(angle - c) ** 8 for c, a in lumps))

    for k in range(STRANDS):
        loose = k % 9 == 0
        a0 = rng.uniform(0, 2 * math.pi)
        orbit = edge(a0) * (0.45 + 0.55 * rng.random() ** 0.5)
        r0 = orbit * rng.uniform(0.3, 1.0)
        x, y = 0.5 + r0 * math.cos(a0), 0.5 + r0 * math.sin(a0)
        heading = a0 + math.pi / 2 * (1 if rng.random() < 0.5 else -1) + rng.uniform(-0.8, 0.8)
        curl = rng.uniform(4.0, 10.0) * (1 if rng.random() < 0.5 else -1)
        length = rng.uniform(0.3, 0.75) * (1.5 if loose else 1.0)
        width = rng.uniform(0.0005, 0.0012) * (0.8 if loose else 1.0)
        step = length / STEPS
        shade_k = rng.uniform(0.82, 1.12)
        for i in range(STEPS):
            t = i / (STEPS - 1)
            heading += curl * step * (0.5 + 0.9 * math.sin(6.0 * t + k))
            dx, dy = x - 0.5, y - 0.5
            r = math.hypot(dx, dy)
            reach = orbit * (1.35 if loose and t > 0.55 else 1.0)
            if r > 1e-4:
                inward = math.atan2(-dy, -dx)
                turn = (inward - heading + math.pi) % (2 * math.pi) - math.pi
                heading += turn * step * 14.0 * (r / reach) ** 3
            x += math.cos(heading) * step
            y += math.sin(heading) * step
            taper = min(1.0, t / 0.1, (1.0 - t) / 0.3)
            stamp(alpha, xs, ys, x * SIZE, y * SIZE, (width * (0.35 + 0.65 * taper) + 0.0004) * SIZE, tone, shade_k * (0.9 + 0.1 * t))
    u, v = xs / SIZE - 0.5, ys / SIZE - 0.5
    dist = np.sqrt(u * u + v * v)
    alpha *= np.clip((0.56 - dist) / 0.06, 0.0, 1.0)
    # Thin the middle, where every strand's orbit crosses, so a card never reads as a solid plane.
    alpha *= 0.65 + 0.35 * np.clip(dist / 0.14, 0.0, 1.0)
    shade = (0.62 + 0.38 * np.clip(dist / EDGE, 0.0, 1.0)) * tone
    rgba = np.stack([shade, shade * 0.98, shade * 0.94, alpha], axis=-1)
    image = bpy.data.images.new("HairWispCard", SIZE, SIZE, alpha=True)
    image.pixels = rgba.astype(np.float32).ravel()
    folder = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures")
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, "HairWispCard.png")
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    print("PNG", path, "coverage %.2f" % float((alpha > 0.4).mean()))
    shot = g.argument("preview")
    if shot:
        preview = bpy.data.images.new("Preview", SIZE, SIZE, alpha=False)
        flat = np.stack([0.15 + 0.85 * alpha * shade] * 3 + [np.ones_like(alpha)], axis=-1)
        preview.pixels = flat.astype(np.float32).ravel()
        preview.filepath_raw = shot
        preview.file_format = "PNG"
        preview.save()


build()
