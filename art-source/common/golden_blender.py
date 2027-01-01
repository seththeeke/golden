"""Shared conventions for every Golden model built in Blender (docs/specs/25-art-pipeline.md section 3).

Model scripts describe geometry in Unity coordinates: meters, +Y up, +Z forward, +X right.
`to_blender` converts a Unity point to the Blender point that the FBX export below
brings back to the same Unity point, with identity rotation and scale 1.
"""

import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MODELS_DIR = os.path.join(REPO_ROOT, "game", "Assets", "Art", "Models")


def to_blender(point):
    """The Blender location of the Unity point (x, y, z)."""
    x, y, z = point
    return Vector((-x, -z, y))


def reset_scene():
    """An empty scene in meters."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    return scene


def material(name, rgb, roughness=0.5, metallic=0.0):
    """A material whose name matches the Unity material it is remapped to."""
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    color = (*srgb_to_linear(rgb), 1.0)
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    mat.diffuse_color = color
    return mat


def srgb_to_linear(rgb):
    """Linear channels of a 0xRRGGBB color."""
    def channel(c):
        c = c / 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return tuple(channel((rgb >> shift) & 0xFF) for shift in (16, 8, 0))


def empty(name, unity_position=(0.0, 0.0, 0.0), parent=None):
    """An empty at a Unity position, imported by Unity as a plain transform."""
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_size = 0.01
    bpy.context.scene.collection.objects.link(obj)
    obj.location = to_blender(unity_position)
    obj.parent = parent
    return obj


def mesh_object(name, vertices, faces, materials=(), face_materials=None, parent=None, unity_origin=(0.0, 0.0, 0.0)):
    """A mesh from Unity-space vertices, with its origin at `unity_origin`."""
    origin = to_blender(unity_origin)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([to_blender(v) - origin for v in vertices], [], faces)
    mesh.update()
    for mat in materials:
        mesh.materials.append(mat)
    if face_materials is not None:
        for poly, index in zip(mesh.polygons, face_materials):
            poly.material_index = index
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = origin
    obj.parent = parent
    return obj


def activate(obj):
    """Makes `obj` the only selected and active object."""
    for other in bpy.context.scene.objects:
        other.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_modifiers(obj):
    """Applies every modifier on `obj`, in order."""
    activate(obj)
    for modifier in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=modifier.name)


def fix_normals(obj):
    """Points every face of a closed mesh outward."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def shade_smooth(obj, angle_degrees=60.0):
    """Smooth shading with sharp edges kept above `angle_degrees`."""
    activate(obj)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle_degrees), keep_sharp_edges=True)


def triangle_count(obj):
    """Triangles `obj` exports as."""
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def export_fbx(model_name, root, colors="SRGB", folder=None, bake_space=True):
    """Writes `<folder>/<model_name>.fbx` from `root` and its children; `folder` defaults to `game/Assets/Art/Models/<model_name>`.

    `colors` is `LINEAR` for vertex colors that carry data, such as baked occlusion, so their values arrive unchanged.
    """
    folder = folder or os.path.join(MODELS_DIR, model_name)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, model_name + ".fbx")
    for obj in bpy.context.scene.objects:
        obj.select_set(False)
    for obj in [root, *root.children_recursive]:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"EMPTY", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=bake_space,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=False,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="STRIP",
        colors_type=colors,
    )
    return path


def save_blend(path):
    """Saves the scene as the model's editable source file, with no .blend1 backup."""
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)


def preview(path, unity_eye, unity_target, vertical_fov_degrees=75.0, size=(1280, 720)):
    """Renders the scene to a PNG from a Unity-space eye looking at a Unity-space target."""
    scene = bpy.context.scene
    cam_data = bpy.data.cameras.new("PreviewCamera")
    cam_data.sensor_fit = "VERTICAL"
    cam_data.angle = math.radians(vertical_fov_degrees)
    cam_data.clip_start = 0.01
    cam = bpy.data.objects.new("PreviewCamera", cam_data)
    scene.collection.objects.link(cam)
    eye = to_blender(unity_eye)
    cam.location = eye
    direction = to_blender(unity_target) - eye
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    sun_data = bpy.data.lights.new("PreviewSun", "SUN")
    sun_data.energy = 3.0
    sun = bpy.data.objects.new("PreviewSun", sun_data)
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(30))
    scene.collection.objects.link(sun)
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.45, 0.47, 0.5, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6
    scene.world = world
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for obj in (cam, sun):
        bpy.data.objects.remove(obj)


def argument(name, default=None):
    """The value after `--<name>` in the arguments after `--`, or `default`."""
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    flag = "--" + name
    return args[args.index(flag) + 1] if flag in args else default
