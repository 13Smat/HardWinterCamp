"""Render each building FBX with soft snowy HDRI lighting and a 1.8 m human silhouette."""
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "buildings")
RENDERS = os.path.join(OUT, "renders")
HDRI = os.path.join(OUT, "textures", "passendorf_snow_1k.hdr")

VIEWS = {
    # name: (azimuth deg from -Y toward +X, elevation deg)
    "default": (32, 24),
}


def tex(name, m):
    p = os.path.join(OUT, "textures", name, f"{name}_{m}_1k.jpg")
    return p


def ground_material(summer=False):
    mat = bpy.data.materials.new("Ground")
    mat.use_nodes = True
    nt = mat.node_tree
    b = nt.nodes["Principled BSDF"]
    name = "snow_02"
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(tex(name, "diff"))
    mp = nt.nodes.new("ShaderNodeMapping")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp.inputs["Scale"].default_value = (0.25, 0.25, 0.25)
    nt.links.new(tc.outputs["Generated"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.8
    return mat


def silhouette_material():
    mat = bpy.data.materials.new("ScaleSilhouette")
    mat.use_nodes = True
    b = mat.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.05, 0.06, 0.08, 1)
    b.inputs["Roughness"].default_value = 0.9
    return mat


def add_person(x, y, mat):
    """Simple 1.8 m human silhouette: legs, torso, arms, head."""
    parts = []
    def cyl(p0, p1, r0, r1):
        import mathutils
        p0 = Vector(p0); p1 = Vector(p1)
        d = p1 - p0
        bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=r0, radius2=r1, depth=d.length, location=(p0 + p1) / 2)
        o = bpy.context.active_object
        o.rotation_mode = 'QUATERNION'
        o.rotation_quaternion = d.to_track_quat('Z', 'Y')
        parts.append(o)
    for sx in (-1, 1):
        cyl((x + sx * 0.1, y, 0.0), (x + sx * 0.1, y, 0.86), 0.065, 0.08)
        cyl((x + sx * 0.25, y, 1.4), (x + sx * 0.29, y, 0.8), 0.055, 0.045)
    cyl((x, y, 0.84), (x, y, 1.46), 0.19, 0.21)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=0.115, location=(x, y, 1.66))
    parts.append(bpy.context.active_object)
    for o in parts:
        o.data.materials.append(mat)
        o.name = "ScalePerson_1m8"
    return parts


def setup_world(scene):
    world = bpy.data.worlds.new("SnowWorld")
    scene.world = world
    world.use_nodes = True
    nt = world.node_tree
    bg = nt.nodes["Background"]
    env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(HDRI)
    nt.links.new(env.outputs["Color"], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = 1.0


def bounds(objs):
    mn = Vector((1e9, 1e9, 1e9)); mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    return mn, mx


def render_one(fbx, png, azim=32, elev=24, res=(1280, 960)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 48
    try:
        scene.eevee.use_raytracing = True
        scene.eevee.use_shadows = True
    except Exception:
        pass
    scene.render.resolution_x, scene.render.resolution_y = res
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    setup_world(scene)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx)
    objs = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    mn, mx = bounds(objs)
    size = mx - mn
    # ground
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, -0.005))
    bpy.context.active_object.data.materials.append(ground_material())
    # person to the left-front
    px = mn.x - 0.75
    py = mn.y - 0.35
    add_person(px, py, silhouette_material())
    # sun
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), math.radians(8), math.radians(-35)))
    sun = bpy.context.active_object
    sun.data.energy = 2.6
    sun.data.angle = math.radians(6)
    sun.data.color = (1.0, 0.96, 0.9)
    # camera
    mn2 = Vector((min(mn.x, px - 0.3), min(mn.y, py - 0.3), min(mn.z, 0)))
    mx2 = Vector((mx.x, mx.y, max(mx.z, 1.8)))
    center = (mn2 + mx2) / 2
    radius = (mx2 - mn2).length / 2
    a = math.radians(azim); e = math.radians(elev)
    dist = radius / math.tan(math.radians(18)) * 1.02
    cam_dir = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    bpy.ops.object.camera_add(location=center + cam_dir * dist)
    cam = bpy.context.active_object
    cam.data.lens = 50
    cam.data.clip_end = 500
    look = center - cam.location
    cam.rotation_euler = look.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    scene.render.filepath = png
    bpy.ops.render.render(write_still=True)
    print("RENDERED", png, "bounds", tuple(round(v, 2) for v in mn), tuple(round(v, 2) for v in mx))


def main():
    os.makedirs(RENDERS, exist_ok=True)
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = argv or sorted(f[:-4] for f in os.listdir(OUT) if f.startswith("Bld_") and f.endswith(".fbx"))
    for n in names:
        az, el = 32, 24
        if n.endswith("_Back"):
            continue
        render_one(os.path.join(OUT, n + ".fbx"), os.path.join(RENDERS, n + ".png"), az, el)


if __name__ == "__main__":
    main()
