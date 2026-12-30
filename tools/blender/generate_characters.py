"""
Hard Winter Camp - Semi-Realistic 3D Character Generator (Blender 4.2 + MPFB2)
Generates David Mercer, Clara Mercer, Milo Mercer, Elias Vance, and Nora Hale
using MakeHuman / MPFB2 CC0 system assets + fitted winter accessories,
rigged to the shared MPFB2 52-bone humanoid skeleton ('mixamo' standard naming)
for native Unity Humanoid Avatar import and shared animation clips.

Run:
  blender -b --python generate_characters.py -- --out /path/to/output
"""
import argparse
import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector

from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.locationservice import LocationService


B_HIPS = "mixamorig:Hips"
B_SPINE2 = "mixamorig:Spine2"
B_NECK = "mixamorig:Neck"
B_HEAD = "mixamorig:Head"
B_SHOULDER_L = "mixamorig:LeftShoulder"
B_SHOULDER_R = "mixamorig:RightShoulder"
B_HAND_L = "mixamorig:LeftHand"
B_HAND_R = "mixamorig:RightHand"


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    else:
        argv = []
    p = argparse.ArgumentParser()
    p.add_argument("--out", default="/workspace/hwc-3d-models/work/characters")
    p.add_argument("--render-lineup", default="/workspace/hwc-3d-models/work/blender_lineup.png")
    return p.parse_args(argv)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_pbr_mat(name, base_color, roughness=0.84, metallic=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.22
    return mat


def tint_image(src_img, tint_rgb, new_name, strength=0.72, max_dim=1024, preserve_alpha=False, boost=1.65):
    img = src_img.copy()
    img.name = new_name
    w, h = img.size
    if w > max_dim or h > max_dim:
        scale = max_dim / float(max(w, h))
        img.scale(max(1, int(w * scale)), max(1, int(h * scale)))
    px = list(img.pixels[:])
    tr, tg, tb = tint_rgb
    inv = 1.0 - strength
    for i in range(0, len(px), 4):
        r, g, b = px[i], px[i + 1], px[i + 2]
        lum = 0.299 * r + 0.587 * g + 0.114 * b
        base_lum = max(lum, 0.28) if boost > 1.7 else lum
        gr = r * 0.25 + base_lum * 0.75
        gg = g * 0.25 + base_lum * 0.75
        gb = b * 0.25 + base_lum * 0.75
        px[i]     = min(1.0, gr * (inv + strength * tr * boost))
        px[i + 1] = min(1.0, gg * (inv + strength * tg * boost))
        px[i + 2] = min(1.0, gb * (inv + strength * tb * boost))
        if not preserve_alpha:
            px[i + 3] = 1.0
    img.pixels[:] = px
    img.pack()
    return img


def apply_tinted_mat(obj, mat_name, base_color, roughness=0.86, has_alpha=False, strength=0.75, boost=1.65, solid_only=False):
    for i, slot in enumerate(obj.material_slots):
        old_mat = slot.material
        img = None
        if not solid_only and old_mat and old_mat.use_nodes:
            for n in old_mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    if "diffuse" in n.name.lower() or "color" in n.name.lower() or img is None:
                        img = n.image
                        if "diffuse" in n.name.lower():
                            break
        new_mat = make_pbr_mat(f"{mat_name}_{i}" if i > 0 else mat_name, base_color, roughness=roughness)
        if img is not None:
            tinted = tint_image(img, base_color, f"{mat_name}_tex_{i}.png", strength=strength, preserve_alpha=has_alpha, boost=boost)
            nt = new_mat.node_tree
            bsdf = nt.nodes.get("Principled BSDF")
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.image = tinted
            nt.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
            if has_alpha:
                nt.links.new(tex_node.outputs["Alpha"], bsdf.inputs["Alpha"])
                if hasattr(new_mat, "blend_method"):
                    new_mat.blend_method = "CLIP"
        slot.material = new_mat


def clean_skin_material(obj, prefix, max_dim=1024):
    for i, slot in enumerate(obj.material_slots):
        old_mat = slot.material
        img = None
        if old_mat and old_mat.use_nodes:
            for n in old_mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    if "diffuse" in n.name.lower() or img is None:
                        img = n.image
                        if "diffuse" in n.name.lower():
                            break
        new_mat = make_pbr_mat(f"{prefix}_Mat_{i}", (0.82, 0.68, 0.58), roughness=0.68)
        if img is not None:
            img_copy = img.copy()
            img_copy.name = f"{prefix}_Tex_{i}.png"
            w, h = img_copy.size
            if w > max_dim or h > max_dim:
                scale = max_dim / float(max(w, h))
                img_copy.scale(max(1, int(w * scale)), max(1, int(h * scale)))
            img_copy.pack()
            nt = new_mat.node_tree
            bsdf = nt.nodes.get("Principled BSDF")
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.image = img_copy
            nt.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
        slot.material = new_mat


def get_bone_world_pos(rig, bone_name, tail=False):
    b = rig.data.bones.get(bone_name)
    if not b:
        return Vector((0, 0, 1.0))
    pt = b.tail_local if tail else b.head_local
    return rig.matrix_world @ pt


def fix_neck_and_upper_spine(rig):
    """MPFB2's mixamo rig places mixamorig:Neck too high on child/short morphs;
    clamp Neck cleanly below Head and Spine2 cleanly below Neck."""
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = rig.data.edit_bones
    head = eb.get(B_HEAD)
    neck = eb.get(B_NECK)
    spine2 = eb.get(B_SPINE2)
    if head and neck:
        head_len = max(0.11, (head.tail - head.head).length)
        if neck.head.z >= head.head.z - 0.02:
            neck.head = head.head + Vector((0.0, 0.015, -head_len * 0.55))
        neck.tail = head.head.copy()
        if spine2 and spine2.tail.z > neck.head.z + 0.02:
            spine2.tail = neck.head.copy()
            if spine2.head.z >= spine2.tail.z - 0.04:
                spine2.head = spine2.tail - Vector((0.0, 0.0, head_len * 0.85))
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()


def add_weighted_accessory(name, bm, rig, bone_weights, material):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    obj.parent = rig
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    for bname, w in bone_weights.items():
        vg = obj.vertex_groups.new(name=bname)
        vg.add(range(len(mesh.vertices)), w, "REPLACE")
    return obj


def make_scarf(rig, name, color, thickness=0.022):
    head = get_bone_world_pos(rig, B_HEAD)
    head_tail = get_bone_world_pos(rig, B_HEAD, tail=True)
    scale = max(0.74, min(1.12, (head_tail.z - head.z) / 0.15))
    # Place scarf snugly at base of neck, well below chin
    center = head + Vector((0, 0.008 * scale, -0.072 * scale))

    bm = bmesh.new()
    segs_u, segs_v = 18, 8
    rx, ry = 0.078 * scale, 0.082 * scale
    r_tube = thickness * scale
    verts_grid = []
    for i in range(segs_u):
        u = 2.0 * math.pi * i / segs_u
        cx, cy = math.cos(u) * rx, math.sin(u) * ry
        cz = math.sin(u * 2.0) * 0.004 * scale
        radial = Vector((math.cos(u), math.sin(u), 0)).normalized()
        row = []
        for j in range(segs_v):
            v = 2.0 * math.pi * j / segs_v
            pt = center + Vector((cx, cy, cz)) + radial * (math.cos(v) * r_tube * 0.85) + Vector((0, 0, math.sin(v) * r_tube * 1.10))
            row.append(bm.verts.new(pt))
        verts_grid.append(row)
    for i in range(segs_u):
        inext = (i + 1) % segs_u
        for j in range(segs_v):
            jnext = (j + 1) % segs_v
            bm.faces.new((verts_grid[i][j], verts_grid[inext][j], verts_grid[inext][jnext], verts_grid[i][jnext]))

    tail_rows = []
    for k in range(5):
        t = k / 4.0
        z = center.z - 0.020 * scale - t * 0.12 * scale
        y = center.y - ry - 0.016 * scale - math.sin(t * 1.3) * 0.010 * scale
        x_off = 0.028 * scale + t * 0.006 * scale
        half_w = (0.032 - 0.005 * t) * scale
        thick = 0.009 * scale
        r0 = [
            bm.verts.new(Vector((x_off - half_w, y - thick, z))),
            bm.verts.new(Vector((x_off + half_w, y - thick, z))),
            bm.verts.new(Vector((x_off + half_w, y + thick, z))),
            bm.verts.new(Vector((x_off - half_w, y + thick, z))),
        ]
        tail_rows.append(r0)
    for k in range(len(tail_rows) - 1):
        a, b = tail_rows[k], tail_rows[k + 1]
        for j in range(4):
            jn = (j + 1) % 4
            bm.faces.new((a[j], a[jn], b[jn], b[j]))
    bm.faces.new(tail_rows[-1])
    bm.faces.new(list(reversed(tail_rows[0])))

    mat = make_pbr_mat(name + "_Mat", color, roughness=0.92)
    return add_weighted_accessory(name, bm, rig, {B_NECK: 0.40, B_SPINE2: 0.60}, mat)


def make_beard(rig, name, color, full=True):
    head = get_bone_world_pos(rig, B_HEAD)
    head_tail = get_bone_world_pos(rig, B_HEAD, tail=True)
    scale = max(0.85, min(1.15, (head_tail.z - head.z) / 0.15))
    # Tucked neatly onto the jaw & chin
    chin = head + Vector((0, -0.062 * scale, -0.012 * scale))

    bm = bmesh.new()
    ret = bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=1.0)
    for v in ret["verts"]:
        x, y, z = v.co.x, v.co.y, v.co.z
        rx = (0.056 if full else 0.048) * scale
        ry = (0.042 if full else 0.036) * scale
        rz = (0.054 if full else 0.044) * scale
        if y > 0:
            y *= 0.35
        if z < 0:
            t = abs(z)
            x *= (1.0 - 0.36 * t)
            y *= (1.0 - 0.26 * t)
        bump = 1.0 + 0.05 * math.sin(x * 12.0 + z * 8.0)
        v.co = chin + Vector((x * rx * bump, y * ry * bump, z * rz))

    must_center = head + Vector((0, -0.088 * scale, 0.016 * scale))
    ret2 = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=1.0)
    for v in ret2["verts"]:
        x, y, z = v.co.x, v.co.y, v.co.z
        v.co = must_center + Vector((x * 0.030 * scale, y * 0.014 * scale, z * 0.010 * scale - abs(x) * 0.006 * scale))

    mat = make_pbr_mat(name + "_Mat", color, roughness=0.90)
    return add_weighted_accessory(name, bm, rig, {B_HEAD: 1.0}, mat)


def make_beanie(rig, name, color):
    head = get_bone_world_pos(rig, B_HEAD)
    head_tail = get_bone_world_pos(rig, B_HEAD, tail=True)
    scale = max(0.76, min(1.12, (head_tail.z - head.z) / 0.15))
    crown = head + Vector((0, 0.014 * scale, 0.094 * scale))

    bm = bmesh.new()
    segs_u = 16
    rings = [
        (0.106, 0.118, -0.012),
        (0.110, 0.122, 0.018),
        (0.104, 0.114, 0.054),
        (0.075, 0.082, 0.086),
        (0.046, 0.050, 0.110),
        (0.015, 0.017, 0.122),
    ]
    grid = []
    for rx, ry, dz in rings:
        row = []
        for i in range(segs_u):
            a = 2.0 * math.pi * i / segs_u
            pt = crown + Vector((math.cos(a) * rx * scale, math.sin(a) * ry * scale, dz * scale))
            row.append(bm.verts.new(pt))
        grid.append(row)
    for r in range(len(grid) - 1):
        for i in range(segs_u):
            inext = (i + 1) % segs_u
            bm.faces.new((grid[r][i], grid[r][inext], grid[r + 1][inext], grid[r + 1][i]))
    bm.faces.new(grid[-1])

    cuff_rings = [
        (0.112, 0.124, -0.016),
        (0.116, 0.128, 0.006),
        (0.112, 0.124, 0.028),
    ]
    cgrid = []
    for rx, ry, dz in cuff_rings:
        row = []
        for i in range(segs_u):
            a = 2.0 * math.pi * i / segs_u
            rib = 1.0 + 0.02 * math.cos(a * 16.0)
            pt = crown + Vector((math.cos(a) * rx * rib * scale, math.sin(a) * ry * rib * scale, dz * scale))
            row.append(bm.verts.new(pt))
        cgrid.append(row)
    for r in range(len(cgrid) - 1):
        for i in range(segs_u):
            inext = (i + 1) % segs_u
            bm.faces.new((cgrid[r][i], cgrid[r][inext], cgrid[r + 1][inext], cgrid[r + 1][i]))

    ret = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.026 * scale)
    pom_c = crown + Vector((0, 0.012 * scale, 0.134 * scale))
    for v in ret["verts"]:
        v.co += pom_c

    mat = make_pbr_mat(name + "_Mat", color, roughness=0.92)
    return add_weighted_accessory(name, bm, rig, {B_HEAD: 1.0}, mat)


def make_hair_bun(rig, name, color):
    head = get_bone_world_pos(rig, B_HEAD)
    head_tail = get_bone_world_pos(rig, B_HEAD, tail=True)
    scale = max(0.85, min(1.15, (head_tail.z - head.z) / 0.15))
    bun_pos = head + Vector((0, 0.106 * scale, 0.056 * scale))
    bm = bmesh.new()
    ret = bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.046 * scale)
    for v in ret["verts"]:
        v.co = bun_pos + Vector((v.co.x * 1.05, v.co.y * 0.85, v.co.z * 0.95))
    mat = make_pbr_mat(name + "_Mat", color, roughness=0.82)
    return add_weighted_accessory(name, bm, rig, {B_HEAD: 1.0}, mat)


def make_shawl_or_hood(rig, name, color, style="shawl"):
    head = get_bone_world_pos(rig, B_HEAD)
    head_tail = get_bone_world_pos(rig, B_HEAD, tail=True)
    scale = max(0.82, min(1.15, (head_tail.z - head.z) / 0.15))
    sh_l = get_bone_world_pos(rig, B_SHOULDER_L, tail=True)
    sh_r = get_bone_world_pos(rig, B_SHOULDER_R, tail=True)
    shoulder_w = max(0.16, abs(sh_l.x - sh_r.x) * 0.62)
    # Anchored cleanly below head/chin on the shoulders!
    center = head + Vector((0, 0.012 * scale, -0.135 * scale))

    bm = bmesh.new()
    segs_u = 18
    if style == "shawl":
        rings = [
            (0.088 * scale, 0.088 * scale, 0.052 * scale),
            (shoulder_w * 0.98, 0.128 * scale, 0.012 * scale),
            (shoulder_w * 1.14, 0.146 * scale, -0.055 * scale),
            (shoulder_w * 1.02, 0.134 * scale, -0.130 * scale),
        ]
    else:
        rings = [
            (0.095 * scale, 0.100 * scale, 0.062 * scale),
            (0.140 * scale, 0.140 * scale, 0.028 * scale),
            (0.158 * scale, 0.142 * scale, -0.015 * scale),
            (0.128 * scale, 0.118 * scale, -0.052 * scale),
        ]
    grid = []
    for rx, ry, dz in rings:
        row = []
        for i in range(segs_u):
            a = 2.0 * math.pi * i / segs_u
            y_bias = 0.038 * scale if style == "hood" else 0.0
            z_drape = -0.032 * scale * max(0.0, -math.sin(a)) if style == "shawl" else 0.0
            pt = center + Vector((math.cos(a) * rx, math.sin(a) * ry + y_bias, dz + z_drape))
            row.append(bm.verts.new(pt))
        grid.append(row)
    for r in range(len(grid) - 1):
        for i in range(segs_u):
            inext = (i + 1) % segs_u
            bm.faces.new((grid[r][i], grid[r][inext], grid[r + 1][inext], grid[r + 1][i]))

    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.011)
    mat = make_pbr_mat(name + "_Mat", color, roughness=0.92)
    return add_weighted_accessory(name, bm, rig, {B_SPINE2: 0.75, B_NECK: 0.25}, mat)


def clean_and_trim_basemesh(basemesh, rig):
    for m in list(basemesh.modifiers):
        if m.type == "MASK":
            basemesh.modifiers.remove(m)

    if basemesh.data.shape_keys:
        bpy.ops.object.select_all(action="DESELECT")
        basemesh.select_set(True)
        bpy.context.view_layer.objects.active = basemesh
        bpy.ops.object.shape_key_remove(all=True, apply_mix=True)

    body_vg = basemesh.vertex_groups.get("body")
    body_vert_indices = set()
    if body_vg is not None:
        vg_idx = body_vg.index
        for v in basemesh.data.vertices:
            for g in v.groups:
                if g.group == vg_idx and g.weight > 0.01:
                    body_vert_indices.add(v.index)
                    break

    head_z = get_bone_world_pos(rig, B_HEAD).z
    hand_l = get_bone_world_pos(rig, B_HAND_L)
    hand_r = get_bone_world_pos(rig, B_HAND_R)
    wrist_thresh_x = max(abs(hand_l.x), abs(hand_r.x)) * 0.55
    keep_neck_z = head_z - 0.14

    bm = bmesh.new()
    bm.from_mesh(basemesh.data)
    bm.verts.ensure_lookup_table()
    mw = basemesh.matrix_world

    if body_vert_indices:
        helper_verts = [v for v in bm.verts if v.index not in body_vert_indices]
        if helper_verts:
            bmesh.ops.delete(bm, geom=helper_verts, context="VERTS")

    hidden_faces = []
    for f in bm.faces:
        c = mw @ f.calc_center_median()
        if c.z >= keep_neck_z:
            continue
        if abs(c.x) >= wrist_thresh_x:
            continue
        hidden_faces.append(f)
    if hidden_faces:
        bmesh.ops.delete(bm, geom=hidden_faces, context="FACES")

    bm.to_mesh(basemesh.data)
    bm.free()
    basemesh.data.update()


def decimate_if_needed(obj, max_tris):
    tris = sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)
    if tris <= max_tris:
        return
    ratio = max(0.35, max_tris / float(tris))
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    if obj.data.shape_keys:
        bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.ratio = ratio
    while obj.modifiers[0] != mod:
        bpy.ops.object.modifier_move_up(modifier=mod.name)
    bpy.ops.object.modifier_apply(modifier=mod.name)


def count_tris(objs):
    total = 0
    for o in objs:
        if o.type == "MESH":
            for p in o.data.polygons:
                total += max(1, len(p.vertices) - 2)
    return total


CHARACTERS = [
    {
        "id": "David",
        "macro": {
            "gender": 1.0, "age": 0.58, "muscle": 0.72, "weight": 0.58,
            "proportions": 0.55, "height": 0.56, "cupsize": 0.5, "firmness": 0.5,
            "race": {"caucasian": 1.0, "asian": 0.0, "african": 0.0},
        },
        "skin": "skins/middleage_caucasian_male/middleage_caucasian_male.mhmat",
        "eye_mat": "eyes/materials/brown.mhmat",
        "eyebrow": "eyebrows/eyebrow002/eyebrow002.mhclo",
        "hair": ("hair/short02/short02.mhclo", (0.24, 0.15, 0.09), 1.5),
        "suit": ("clothes/male_casualsuit05/male_casualsuit05.mhclo", (0.22, 0.30, 0.21)),
        "shoes": ("clothes/shoes03/shoes03.mhclo", (0.18, 0.12, 0.09)),
        "hat": ("clothes/jujube_newsboy_cap/jujube_newsboy_cap.mhclo", (0.12, 0.09, 0.07), True),
        "beard": (True, (0.20, 0.13, 0.08)),
        "scarf": (0.36, 0.10, 0.09),
    },
    {
        "id": "Clara",
        "macro": {
            "gender": 0.0, "age": 0.54, "muscle": 0.48, "weight": 0.46,
            "proportions": 0.50, "height": 0.48, "cupsize": 0.5, "firmness": 0.5,
            "race": {"caucasian": 1.0, "asian": 0.0, "african": 0.0},
        },
        "skin": "skins/middleage_caucasian_female/middleage_caucasian_female.mhmat",
        "eye_mat": "eyes/materials/bluegreen.mhmat",
        "eyebrow": "eyebrows/eyebrow005/eyebrow005.mhclo",
        "hair": ("hair/bob02/bob02.mhclo", (0.30, 0.19, 0.11), 1.6),
        "suit": ("clothes/male_casualsuit05/male_casualsuit05.mhclo", (0.66, 0.15, 0.24)),
        "suit_strength": 0.90,
        "suit_boost": 2.05,
        "shoes": ("clothes/shoes02/shoes02.mhclo", (0.16, 0.11, 0.09)),
        "bun": (0.26, 0.16, 0.10),
        "shawl": (0.86, 0.80, 0.68),
        "scarf": (0.84, 0.77, 0.65),
    },
    {
        "id": "Milo",
        "macro": {
            "gender": 0.85, "age": 0.30, "muscle": 0.42, "weight": 0.44,
            "proportions": 0.48, "height": 0.36, "cupsize": 0.5, "firmness": 0.5,
            "race": {"caucasian": 1.0, "asian": 0.0, "african": 0.0},
        },
        "skin": "skins/young_caucasian_male/young_caucasian_male.mhmat",
        "eye_mat": "eyes/materials/brownlight.mhmat",
        "eyebrow": "eyebrows/eyebrow001/eyebrow001.mhclo",
        "hair": ("hair/short01/short01.mhclo", (0.32, 0.21, 0.12), 1.6),
        "suit": ("clothes/male_casualsuit05/male_casualsuit05.mhclo", (0.64, 0.37, 0.14)),
        "shoes": ("clothes/shoes01/shoes01.mhclo", (0.17, 0.13, 0.10)),
        "beanie": (0.19, 0.27, 0.42),
        "scarf": (0.70, 0.57, 0.35),
    },
    {
        "id": "Elias",
        "macro": {
            "gender": 1.0, "age": 0.84, "muscle": 0.56, "weight": 0.48,
            "proportions": 0.52, "height": 0.53, "cupsize": 0.5, "firmness": 0.5,
            "race": {"caucasian": 1.0, "asian": 0.0, "african": 0.0},
        },
        "skin": "skins/old_caucasian_male/old_caucasian_male.mhmat",
        "eye_mat": "eyes/materials/grey.mhmat",
        "eyebrow": "eyebrows/eyebrow003/eyebrow003.mhclo",
        "hair": ("hair/short04/short04.mhclo", (0.72, 0.72, 0.74), 2.1),
        "suit": ("clothes/male_casualsuit05/male_casualsuit05.mhclo", (0.42, 0.36, 0.28)),
        "shoes": ("clothes/shoes04/shoes04.mhclo", (0.17, 0.12, 0.09)),
        "hat": ("clothes/fedora01/fedora01.mhclo", (0.24, 0.20, 0.17), False),
        "beard": (True, (0.66, 0.66, 0.68)),
        "scarf": (0.24, 0.30, 0.37),
    },
    {
        "id": "Nora",
        "macro": {
            "gender": 0.0, "age": 0.44, "muscle": 0.56, "weight": 0.44,
            "proportions": 0.50, "height": 0.54, "cupsize": 0.5, "firmness": 0.5,
            "race": {"caucasian": 1.0, "asian": 0.0, "african": 0.0},
        },
        "skin": "skins/young_caucasian_female/young_caucasian_female.mhmat",
        "eye_mat": "eyes/materials/green.mhmat",
        "eyebrow": "eyebrows/eyebrow006/eyebrow006.mhclo",
        "hair": ("hair/braid01/braid01.mhclo", (0.16, 0.12, 0.09), 1.5),
        "suit": ("clothes/male_casualsuit05/male_casualsuit05.mhclo", (0.18, 0.31, 0.26)),
        "shoes": ("clothes/shoes05/shoes05.mhclo", (0.15, 0.11, 0.08)),
        "hood": (0.34, 0.28, 0.22),
        "scarf": (0.29, 0.24, 0.19),
    },
]


def build_character(spec, out_dir):
    clear_scene()
    ud = LocationService.get_user_data()
    cid = spec["id"]
    print(f"=== Building {cid} ===")

    basemesh = HumanService.create_human(
        mask_helpers=True,
        detailed_helpers=False,
        extra_vertex_groups=False,
        feet_on_ground=True,
        scale=0.1,
        macro_detail_dict=spec["macro"],
    )
    basemesh.name = f"{cid}_Body"

    skin_path = os.path.join(ud, spec["skin"])
    HumanService.set_character_skin(skin_path, basemesh, skin_type="MAKESKIN")
    clean_skin_material(basemesh, f"{cid}_Skin", max_dim=1024)

    rig = HumanService.add_builtin_rig(basemesh, "mixamo", import_weights=True)
    rig.name = f"{cid}_Rig"
    fix_neck_and_upper_spine(rig)
    bpy.context.view_layer.update()

    head_bone_z = get_bone_world_pos(rig, B_HEAD).z
    head_top = get_bone_world_pos(rig, B_HEAD, tail=True).z + 0.06
    equipped = [basemesh]

    # Eyes
    eyes = HumanService.add_mhclo_asset(
        os.path.join(ud, "eyes/low-poly/low-poly.mhclo"), basemesh,
        asset_type="Eyes", subdiv_levels=0, material_type="MAKESKIN",
        alternative_materials=os.path.join(ud, spec["eye_mat"]),
        set_up_rigging=True, interpolate_weights=True,
    )
    if eyes:
        eyes.name = f"{cid}_Eyes"
        clean_skin_material(eyes, f"{cid}_Eyes", max_dim=512)
        equipped.append(eyes)

    # Eyebrows
    eb = HumanService.add_mhclo_asset(
        os.path.join(ud, spec["eyebrow"]), basemesh,
        asset_type="Eyebrows", subdiv_levels=0, material_type="MAKESKIN",
        set_up_rigging=True, interpolate_weights=True,
    )
    if eb:
        eb.name = f"{cid}_Eyebrows"
        apply_tinted_mat(eb, f"{cid}_EyebrowMat", spec["hair"][1], roughness=0.85, has_alpha=True, strength=0.75, boost=spec["hair"][2])
        equipped.append(eb)

    # Hair
    hair_rel, hair_col, hair_boost = spec["hair"]
    hair = HumanService.add_mhclo_asset(
        os.path.join(ud, hair_rel), basemesh,
        asset_type="Hair", subdiv_levels=0, material_type="MAKESKIN",
        set_up_rigging=True, interpolate_weights=True,
    )
    if hair:
        hair.name = f"{cid}_Hair"
        apply_tinted_mat(hair, f"{cid}_HairMat", hair_col, roughness=0.82, has_alpha=True, strength=0.75, boost=hair_boost)
        equipped.append(hair)

    # Winter suit
    suit_rel, suit_col = spec["suit"]
    suit = HumanService.add_mhclo_asset(
        os.path.join(ud, suit_rel), basemesh,
        asset_type="Clothes", subdiv_levels=0, material_type="MAKESKIN",
        set_up_rigging=True, interpolate_weights=True,
    )
    if suit:
        suit.name = f"{cid}_Suit"
        apply_tinted_mat(suit, f"{cid}_CoatMat", suit_col, roughness=0.88, has_alpha=False, strength=spec.get("suit_strength", 0.76), boost=spec.get("suit_boost", 1.65))
        decimate_if_needed(suit, 6500)
        equipped.append(suit)

    # Boots
    shoe_rel, shoe_col = spec["shoes"]
    shoes = HumanService.add_mhclo_asset(
        os.path.join(ud, shoe_rel), basemesh,
        asset_type="Clothes", subdiv_levels=0, material_type="MAKESKIN",
        set_up_rigging=True, interpolate_weights=True,
    )
    if shoes:
        shoes.name = f"{cid}_Boots"
        apply_tinted_mat(shoes, f"{cid}_BootMat", shoe_col, roughness=0.76, has_alpha=False, strength=0.82)
        decimate_if_needed(shoes, 2200)
        equipped.append(shoes)

    # Hat (MHCLO)
    if "hat" in spec:
        hat_rel, hat_col, solid_only = spec["hat"]
        hat = HumanService.add_mhclo_asset(
            os.path.join(ud, hat_rel), basemesh,
            asset_type="Clothes", subdiv_levels=0, material_type="MAKESKIN",
            set_up_rigging=True, interpolate_weights=True,
        )
        if hat:
            hat.name = f"{cid}_Hat"
            apply_tinted_mat(hat, f"{cid}_HatMat", hat_col, roughness=0.90, has_alpha=False, strength=0.85, solid_only=solid_only)
            decimate_if_needed(hat, 1500)
            equipped.append(hat)

    # Custom sculpted winter accessories
    if "beard" in spec:
        full, bcol = spec["beard"]
        equipped.append(make_beard(rig, f"{cid}_Beard", bcol, full=full))
    if "scarf" in spec:
        equipped.append(make_scarf(rig, f"{cid}_Scarf", spec["scarf"]))
    if "beanie" in spec:
        equipped.append(make_beanie(rig, f"{cid}_Beanie", spec["beanie"]))
    if "bun" in spec:
        equipped.append(make_hair_bun(rig, f"{cid}_Bun", spec["bun"]))
    if "shawl" in spec:
        equipped.append(make_shawl_or_hood(rig, f"{cid}_Shawl", spec["shawl"], style="shawl"))
    if "hood" in spec:
        equipped.append(make_shawl_or_hood(rig, f"{cid}_Hood", spec["hood"], style="hood"))

    clean_and_trim_basemesh(basemesh, rig)
    decimate_if_needed(basemesh, 5000)

    tris = count_tris(equipped)
    print(f"  {cid}: height~{head_top:.2f}m, head_bone_z={head_bone_z:.2f}m, tris={tris}, parts={len(equipped)}")

    os.makedirs(out_dir, exist_ok=True)
    blend_path = os.path.join(out_dir, f"{cid}.blend")
    fbx_path = os.path.join(out_dir, f"{cid}.fbx")

    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)

    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for o in equipped:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="COPY",
        embed_textures=True,
    )
    print(f"  Saved {fbx_path} ({os.path.getsize(fbx_path) // 1024} KB)")
    return {"id": cid, "height": round(head_top, 2), "tris": tris, "fbx": fbx_path, "blend": blend_path}


def render_lineup(results, out_png):
    clear_scene()
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 28
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 760
    scene.render.filepath = out_png

    world = bpy.data.worlds.new("LineupWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.68, 0.76, 0.86, 1.0)
        bg.inputs["Strength"].default_value = 0.80

    bpy.ops.mesh.primitive_plane_add(size=16, location=(0, 0, 0))
    ground = bpy.context.active_object
    ground.data.materials.append(make_pbr_mat("SnowFloor", (0.86, 0.90, 0.94), roughness=0.85))

    bpy.ops.object.light_add(type="SUN", location=(3, -5, 6), rotation=(math.radians(52), math.radians(10), math.radians(24)))
    bpy.context.active_object.data.energy = 3.2
    bpy.ops.object.light_add(type="AREA", location=(-4, -4, 3), rotation=(math.radians(65), 0, math.radians(-38)))
    bpy.context.active_object.data.energy = 140.0
    bpy.context.active_object.data.size = 3.0

    xs = [-2.2, -1.1, 0.0, 1.1, 2.2]
    for x, info in zip(xs, results):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=info["fbx"])
        added = [o for o in bpy.data.objects if o not in before]
        roots = [o for o in added if o.parent is None]
        for r in roots:
            r.location.x += x

    bpy.ops.object.camera_add(location=(0.0, -6.2, 1.05), rotation=(math.radians(87), 0, 0))
    cam = bpy.context.active_object
    cam.data.lens = 42
    scene.camera = cam

    bpy.ops.render.render(write_still=True)
    print(f"Rendered lineup to {out_png}")


def main():
    args = parse_args()
    results = []
    for spec in CHARACTERS:
        results.append(build_character(spec, args.out))
    print("=== SUMMARY ===")
    for r in results:
        print(f"  {r['id']:6s}: {r['tris']:6d} tris | {r['height']:.2f}m | {os.path.getsize(r['fbx'])//1024} KB")
    if args.render_lineup:
        render_lineup(results, args.render_lineup)


if __name__ == "__main__":
    main()
