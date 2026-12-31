"""Builds the house's wall art: framed pictures, the mirror frame and the dry-erase board (docs/specs/26-house-art.md section 4.8).

Run: blender -b --factory-startup --python art-source/wallart/build.py [-- --only <Name>]
Writes, per piece, game/Assets/Art/Models/<Name>/<Name>.fbx and art-source/wallart/<Name>.blend,
and each picture's image to game/Assets/Art/Textures/House/Art_<Name>_Albedo.png.

Frame: each piece's graybox root, on the wall's face with the room toward local +z; the
picture is centered on the origin. The mirror's origin is on the floor at the wall, its arch
of radius 1.2192 m centered 3.6576 m up.
"""

import math
import os
import random
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "common"))
import golden_blender as g  # noqa: E402
import golden_shapes as s  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
TEXTURES = os.path.join(g.REPO_ROOT, "game", "Assets", "Art", "Textures", "House")
MARKER_FONT = "/System/Library/Fonts/Supplemental/Bradley Hand Bold.ttf"

# Picture: outer width and height in meters, and the image painter.
PICTURES = {
    "FireplacePainting": (1.8288, 1.3716, "dog_portrait"),
    "PictureWest1": (3.0, 1.8, "hills"),
    "PictureWest2": (2.4, 1.5, "geometric"),
    "PictureEast1": (3.0, 1.8, "seascape"),
    "PictureEast2": (2.0, 1.4, "botanical"),
    "PictureEast3": (2.0, 1.4, "arches"),
}


def rgb(c):
    return np.array([((c >> 16) & 255) / 255, ((c >> 8) & 255) / 255, (c & 255) / 255], dtype=np.float32)


def canvas(w, h, color):
    return np.broadcast_to(rgb(color), (h, w, 3)).copy()


def ellipse(img, cx, cy, rx, ry, color, angle=0.0):
    h, w = img.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx, dy = (xx / w - cx) / rx, (yy / h - cy) / ry
    if angle:
        c, s_ = math.cos(angle), math.sin(angle)
        dx, dy = dx * c - dy * s_, dx * s_ + dy * c
    img[(dx * dx + dy * dy) <= 1.0] = rgb(color)


def rect(img, x0, y0, x1, y1, color):
    h, w = img.shape[:2]
    img[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)] = rgb(color)


def grain(img, seed, amount=0.05):
    rng = np.random.default_rng(seed)
    noise = rng.random(img.shape[:2]).astype(np.float32)
    return img * (1 - amount / 2 + amount * noise[..., None])


def dog_portrait(w, h):
    img = canvas(w, h, 0x6E8B74)
    rect(img, 0, 0, 1, 0.18, 0x5C7663)
    ellipse(img, 0.5, 0.06, 0.42, 0.22, 0xC8914A)
    ellipse(img, 0.5, 0.52, 0.2, 0.26, 0xD9A441)
    ellipse(img, 0.33, 0.55, 0.08, 0.2, 0xB57B35, 0.35)
    ellipse(img, 0.67, 0.55, 0.08, 0.2, 0xB57B35, -0.35)
    ellipse(img, 0.5, 0.36, 0.11, 0.1, 0xEBC67A)
    ellipse(img, 0.5, 0.42, 0.04, 0.03, 0x2A211C)
    ellipse(img, 0.43, 0.58, 0.02, 0.025, 0x2A211C)
    ellipse(img, 0.57, 0.58, 0.02, 0.025, 0x2A211C)
    ellipse(img, 0.5, 0.29, 0.04, 0.05, 0xC0504D)
    return grain(img, 1)


def hills(w, h):
    img = canvas(w, h, 0xF2DDB8)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u, v = xx / w, yy / h
    ellipse(img, 0.72, 0.7, 0.09, 0.15, 0xE8A23E)
    for base, amp, freq, phase, color in ((0.55, 0.06, 2.2, 0.3, 0xC9B07A), (0.42, 0.07, 3.1, 1.2, 0x9BAE7C), (0.3, 0.05, 2.6, 2.0, 0x6E8B5E), (0.16, 0.04, 3.7, 0.7, 0x4E6B4A)):
        img[v < base + amp * np.sin(2 * math.pi * freq * u + phase)] = rgb(color)
    return grain(img, 2)


def geometric(w, h):
    img = canvas(w, h, 0xEFE6D6)
    rect(img, 0.08, 0.12, 0.48, 0.88, 0x2F4858)
    rect(img, 0.4, 0.3, 0.78, 0.62, 0xD3A03A)
    ellipse(img, 0.68, 0.7, 0.12, 0.19, 0xC26A44)
    rect(img, 0.62, 0.12, 0.92, 0.2, 0x7D8C7A)
    return grain(img, 3)


def seascape(w, h):
    img = canvas(w, h, 0xCFE0E6)
    yy = np.mgrid[0:h, 0:w][0].astype(np.float32) / h
    img[yy < 0.45] = rgb(0x4F7C93)
    for k in range(6):
        y0 = 0.08 + k * 0.06
        img[(yy > y0) & (yy < y0 + 0.012)] = rgb(0xA9C9D6)
    ellipse(img, 0.28, 0.72, 0.07, 0.12, 0xF2E6C9)
    rect(img, 0.6, 0.44, 0.66, 0.6, 0xF4F1EA)
    rect(img, 0.56, 0.42, 0.72, 0.46, 0x8C3B2E)
    return grain(img, 4)


def botanical(w, h):
    img = canvas(w, h, 0xEDE6DA)
    rng = random.Random(5)
    for k in range(9):
        cx, cy = 0.5 + rng.uniform(-0.25, 0.25), 0.2 + 0.07 * k
        ellipse(img, cx, cy, 0.14, 0.04, 0x5E7D55 if k % 2 else 0x7F9C6A, rng.uniform(-0.8, 0.8))
    rect(img, 0.495, 0.08, 0.505, 0.85, 0x4A5F42)
    return grain(img, 5)


def arches(w, h):
    img = canvas(w, h, 0xF1E4D0)
    for i, (cx, color) in enumerate(((0.25, 0xC26A44), (0.5, 0xD3A03A), (0.75, 0x8C9A86))):
        ellipse(img, cx, 0.55, 0.11, 0.17, color)
        rect(img, cx - 0.11, 0.15, cx + 0.11, 0.55, color)
    rect(img, 0.05, 0.12, 0.95, 0.15, 0x3A3A3C)
    return grain(img, 6)


PAINTERS = {f.__name__: f for f in (dog_portrait, hills, geometric, seascape, botanical, arches)}


def save_png(name, img):
    os.makedirs(TEXTURES, exist_ok=True)
    h, w = img.shape[:2]
    rgba = np.concatenate([np.clip(img, 0, 1), np.ones((h, w, 1), dtype=np.float32)], axis=-1)
    image = bpy.data.images.new(name, w, h, alpha=True)
    image.pixels = rgba.astype(np.float32).ravel()
    path = os.path.join(TEXTURES, name + ".png")
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def uv_quad(name, width, height, z, mat):
    """A quad of `width` by `height` facing +z at depth `z`, UVs 0..1; u runs along -x, because Unity mirrors Blender's x."""
    import bmesh
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    corners = [(-width / 2, -height / 2), (width / 2, -height / 2), (width / 2, height / 2), (-width / 2, height / 2)]
    verts = [bm.verts.new(g.to_blender((x, y, z))) for x, y in corners]
    face = bm.faces.new(verts)
    for loop, (x, y) in zip(face.loops, corners):
        loop[uv].uv = (0.5 - x / width, y / height + 0.5)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    mesh.materials.append(mat)
    g.fix_normals(obj)
    if mesh.polygons[0].normal.y > 0:
        mesh.flip_normals()
    return obj


def frame_parts(width, height, bar, depth, mat):
    return [
        s.box((0, height / 2 - bar / 2, depth / 2), (width, bar, depth), mat, bevel=0.006),
        s.box((0, -height / 2 + bar / 2, depth / 2), (width, bar, depth), mat, bevel=0.006),
        s.box((width / 2 - bar / 2, 0, depth / 2), (bar, height - 2 * bar, depth), mat, bevel=0.006),
        s.box((-width / 2 + bar / 2, 0, depth / 2), (bar, height - 2 * bar, depth), mat, bevel=0.006),
    ]


def picture(name, width, height, painter):
    g.reset_scene()
    px = 1024
    img = PAINTERS[painter](px, int(px * height / width))
    save_png(f"Art_{name}_Albedo", img)
    frame = g.material("GalleryOak", 0xB98A5A, roughness=0.5)
    mat_board = g.material("MatBoard", 0xF4F1EA, roughness=0.9)
    art = g.material(f"Art_{name}", 0xFFFFFF, roughness=0.8)
    bar, depth = 0.06, 0.045
    parts = frame_parts(width, height, bar, depth, frame)
    parts.append(s.box((0, 0, 0.012), (width - 2 * bar, height - 2 * bar, 0.024), mat_board))
    canvas_obj = uv_quad("Canvas", width - 2 * bar - 0.12, height - 2 * bar - 0.12, 0.0245, art)
    framed = s.part(name, parts, 30.0)
    s.model(name, [framed, canvas_obj], HERE)


def mirror_frame():
    """An antique brass frame swept along the mirror's sides, bottom and arch."""
    import bmesh
    g.reset_scene()
    brass = g.material("MirrorBrass", 0xB89A5E, roughness=0.35, metallic=0.85)
    half, radius, spring, bottom = 1.2192, 1.2192, 3.6576, 0.15
    path = [(half, bottom), (half, spring)]
    for i in range(1, 48):
        a = math.pi * i / 48
        path.append((radius * math.cos(a), spring + radius * math.sin(a)))
    path += [(-half, spring), (-half, bottom)]
    profile = [(-0.045, 0.0), (0.045, 0.0), (0.045, 0.03), (0.03, 0.05), (0.0, 0.058), (-0.03, 0.05), (-0.045, 0.03)]
    bm = bmesh.new()
    rings = []
    n = len(path)
    for i, (x, y) in enumerate(path):
        nx, ny = path[(i + 1) % n][0] - path[i - 1][0], path[(i + 1) % n][1] - path[i - 1][1]
        if i == 0:
            nx, ny = path[1][0] - x, path[1][1] - y
        if i == n - 1:
            nx, ny = x - path[i - 1][0], y - path[i - 1][1]
        length = math.hypot(nx, ny)
        ox, oy = ny / length, -nx / length
        rings.append([bm.verts.new(g.to_blender((x + ox * o, y + oy * o, d))) for o, d in profile])
    for i in range(len(rings) - 1):
        for k in range(len(profile)):
            k2 = (k + 1) % len(profile)
            bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
    sill = s.box((0, bottom, 0.03), (2 * half + 0.09, 0.09, 0.06), brass, bevel=0.012)
    mesh = bpy.data.meshes.new("Frame")
    bm.to_mesh(mesh)
    bm.free()
    frame = bpy.data.objects.new("Frame", mesh)
    bpy.context.scene.collection.objects.link(frame)
    mesh.materials.append(brass)
    g.fix_normals(frame)
    framed = s.part("MirrorFrame", [frame, sill], 40.0)
    s.model("MirrorFrame", [framed], HERE)


def dry_erase_board(width=3.0, height=1.5):
    """An aluminum-framed whiteboard with marker instructions, a tray, two markers and an eraser."""
    g.reset_scene()
    render_board_texture(width, height)
    alu = g.material("BoardAluminum", 0xC4C8CC, roughness=0.35, metallic=0.9)
    board = g.material("Art_DryEraseBoard", 0xFFFFFF, roughness=0.15)
    blue = g.material("MarkerBlue", 0x2F5FA8, roughness=0.4)
    red = g.material("MarkerRed", 0xC0392B, roughness=0.4)
    felt = g.material("EraserFelt", 0x3A3A3C, roughness=0.95)
    bar, depth = 0.04, 0.035
    parts = frame_parts(width, height, bar, depth, alu)
    parts.append(s.box((0, 0, 0.008), (width - 2 * bar, height - 2 * bar, 0.016), alu))
    parts.append(s.box((0, -height / 2 - 0.02, 0.05), (width * 0.7, 0.02, 0.1), alu, bevel=0.005))
    parts.append(s.box((0, -height / 2 - 0.005, 0.098), (width * 0.7, 0.03, 0.006), alu))
    parts.append(s.cylinder((-0.5, -height / 2 + 0.006, 0.06), 0.009, 0.14, blue, axis="x", segments=12))
    parts.append(s.cylinder((-0.32, -height / 2 + 0.006, 0.06), 0.009, 0.14, red, axis="x", segments=12))
    parts.append(s.box((0.45, -height / 2 + 0.012, 0.055), (0.15, 0.04, 0.06), felt, bevel=0.006))
    face = uv_quad("Board", width - 2 * bar, height - 2 * bar, 0.0165, board)
    framed = s.part("DryEraseBoard", parts, 30.0)
    s.model("DryEraseBoard", [framed, face], HERE)


def render_board_texture(width, height):
    """Renders the board's writing with a marker-like hand font onto white, to Art_DryEraseBoard_Albedo.png."""
    scene = bpy.context.scene
    font = bpy.data.fonts.load(MARKER_FONT) if os.path.exists(MARKER_FONT) else None
    lines = [
        ("Welcome home!", 0x2F5FA8, 0.17, 0.34),
        ("1.  Clean up the fur", 0x2F5FA8, 0.115, 0.12),
        ("2.  Make sure to throw it away  ->  bin", 0xC0392B, 0.115, -0.06),
        ("3.  There are more tools in the pantry", 0x2E7D4F, 0.115, -0.24),
        ("- the management (not the dog)", 0x555555, 0.075, -0.4),
    ]
    for text, color, size, y in lines:
        curve = bpy.data.curves.new("Line", "FONT")
        curve.body = text
        curve.size = size
        curve.align_x = "LEFT"
        if font is not None:
            curve.font = font
        obj = bpy.data.objects.new("Line", curve)
        scene.collection.objects.link(obj)
        obj.location = (-1.32, y, 0.0)
        mat = bpy.data.materials.new("Ink")
        mat.diffuse_color = (*g.srgb_to_linear(color), 1)
        curve.materials.append(mat)
    heart = bpy.data.curves.new("Heart", "FONT")
    heart.body = "<3"
    heart.size = 0.14
    if font is not None:
        heart.font = font
    hobj = bpy.data.objects.new("Heart", heart)
    scene.collection.objects.link(hobj)
    hobj.location = (1.0, 0.3, 0)
    hmat = bpy.data.materials.new("HeartInk")
    hmat.diffuse_color = (*g.srgb_to_linear(0xC0392B), 1)
    heart.materials.append(hmat)
    cam_data = bpy.data.cameras.new("BoardCamera")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = width - 0.08
    cam = bpy.data.objects.new("BoardCamera", cam_data)
    scene.collection.objects.link(cam)
    cam.location = (0, 0, 5)
    scene.camera = cam
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "FLAT"
    scene.display.shading.color_type = "MATERIAL"
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("White")
    scene.world = world
    world.color = (1, 1, 1)
    scene.display.shading.background_type = "WORLD"
    scene.render.resolution_x = 2048
    scene.render.resolution_y = int(2048 * (height - 0.08) / (width - 0.08))
    scene.render.film_transparent = False
    scene.render.filepath = os.path.join(TEXTURES, "Art_DryEraseBoard_Albedo.png")
    bpy.ops.render.render(write_still=True)
    for o in list(scene.objects):
        bpy.data.objects.remove(o)
    print("PNG", scene.render.filepath)


def build():
    only = g.argument("only")
    for name, (w, h, painter) in PICTURES.items():
        if not only or only == name:
            picture(name, w, h, painter)
    if not only or only == "MirrorFrame":
        mirror_frame()
    if not only or only == "DryEraseBoard":
        dry_erase_board()


build()
