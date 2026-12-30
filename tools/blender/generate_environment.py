"""
Hard Winter Camp - Environment Prop Generator (Blender 4.2)
Generates semi-realistic winter camp environment props:
  - SpruceTree_A.fbx / SpruceTree_B.fbx (tapered bark trunk + layered snow-dusted pine bough fronds + alpha-cutout needle texture)
  - MedicalTent.fbx (canvas A-frame winter medical tent with ridge pole, upright poles, sagging canvas, rolled front flaps, stakes & guy lines)
  - WinterRock.fbx (angular granite mountain boulder with snow-dusted top, replacing orange sandstone blobs)

Run:
  blender -b --python generate_environment.py
"""
import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

OUT_DIR = "/workspace/hwc-3d-models/work/environment"
QA_PNG = "/workspace/hwc-3d-models/work/blender_env_qa.png"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, roughness=0.85, alpha_img=None):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.2
    if alpha_img is not None:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = alpha_img
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        if hasattr(mat, "blend_method"):
            mat.blend_method = "CLIP"
    return mat


def generate_pine_bough_texture(out_path, size=512):
    """Procedurally paint a crisp snow-dusted spruce bough alpha-cutout PNG (512x512)."""
    img = bpy.data.images.new("SpruceBoughTex", width=size, height=size, alpha=True)
    px = [0.0] * (size * size * 4)

    def put_px(x, y, r, g, b, a):
        if 0 <= x < size and 0 <= y < size:
            idx = (y * size + x) * 4
            if a > px[idx + 3]:
                px[idx] = r
                px[idx + 1] = g
                px[idx + 2] = b
                px[idx + 3] = a

    def draw_line(x0, y0, x1, y1, thickness, col):
        steps = max(2, int(math.hypot(x1 - x0, y1 - y0) * 1.4))
        for s in range(steps + 1):
            t = s / float(steps)
            cx = int(x0 + (x1 - x0) * t)
            cy = int(y0 + (y1 - y0) * t)
            r0 = max(1, int(thickness))
            for dx in range(-r0, r0 + 1):
                for dy in range(-r0, r0 + 1):
                    if dx * dx + dy * dy <= r0 * r0:
                        put_px(cx + dx, cy + dy, col[0], col[1], col[2], col[3])

    rng = random.Random(42)
    # Central woody stem (y=0 base -> y=size tip)
    cx = size * 0.5
    draw_line(cx, 12, cx, size - 24, 5, (0.20, 0.14, 0.09, 1.0))

    # Side twigs fanning outward + dense pine needles + snow dusting on upper/outer tips
    num_twigs = 22
    for i in range(num_twigs):
        ty = 28 + (size - 64) * (i / float(num_twigs - 1))
        taper = 1.0 - 0.72 * ((i / float(num_twigs - 1)) ** 1.15)
        twig_len = size * 0.42 * taper
        for side in (-1, 1):
            ang = math.radians(side * (56 - 20 * (i / float(num_twigs))))
            ex = cx + math.sin(ang) * twig_len
            ey = ty + math.cos(ang) * twig_len * 0.68
            draw_line(cx, ty, ex, ey, 2.5, (0.18, 0.13, 0.08, 1.0))
            # Needles along twig
            n_needles = max(8, int(28 * taper))
            for k in range(n_needles):
                u = (k + 0.3) / float(n_needles)
                nx = cx + (ex - cx) * u
                ny = ty + (ey - ty) * u
                for nside in (-1, 1):
                    nang = ang + math.radians(nside * (42 + rng.uniform(-10, 10)))
                    nlen = (18 + rng.uniform(-4, 6)) * (0.55 + 0.45 * taper)
                    # Snow dusting on outer/upper needles
                    snowy = (u > 0.58 and rng.random() < 0.38) or (i > num_twigs * 0.65 and rng.random() < 0.30)
                    if snowy:
                        col = (0.82 + rng.uniform(-0.05, 0.06), 0.86 + rng.uniform(-0.04, 0.05), 0.91, 1.0)
                    else:
                        g = 0.21 + rng.uniform(-0.04, 0.06)
                        col = (0.09 + rng.uniform(-0.02, 0.02), g, 0.11 + rng.uniform(-0.02, 0.03), 1.0)
                    draw_line(nx, ny, nx + math.sin(nang) * nlen, ny + math.cos(nang) * nlen, 2.0, col)

    img.pixels[:] = px
    img.filepath_raw = out_path
    img.file_format = "PNG"
    img.save()
    img.pack()
    print(f"  Generated {out_path}")
    return img


def export_fbx(objs, filepath):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        path_mode="COPY",
        embed_textures=True,
    )
    tris = sum(sum(max(1, len(p.vertices) - 2) for p in o.data.polygons) for o in objs if o.type == "MESH")
    print(f"  Saved {filepath} ({tris} tris, {os.path.getsize(filepath)//1024} KB)")
    return tris


def build_spruce_tree(name, seed, height, base_radius, bough_png):
    clear_scene()
    bough_img = bpy.data.images.load(bough_png)
    rng = random.Random(seed)
    bark_mat = make_mat("SpruceBark", (0.24, 0.17, 0.12), roughness=0.92)
    bough_mat = make_mat("SpruceBoughs", (1.0, 1.0, 1.0), roughness=0.88, alpha_img=bough_img)

    # 1. Tapered slightly organic trunk with root flare
    bm_t = bmesh.new()
    segs = 8
    rings = 9
    grid = []
    for r in range(rings):
        t = r / float(rings - 1)
        z = t * height * 0.94
        rad = base_radius * ((1.0 - 0.88 * t) ** 1.15)
        if r == 0:
            rad *= 1.35  # root flare
        ox = math.sin(t * 2.4 + seed) * 0.06
        oy = math.cos(t * 2.1 + seed) * 0.05
        row = []
        for s in range(segs):
            a = 2.0 * math.pi * s / segs
            row.append(bm_t.verts.new(Vector((ox + math.cos(a) * rad, oy + math.sin(a) * rad, z))))
        grid.append(row)
    uv_t = bm_t.loops.layers.uv.new("UVMap")
    for r in range(rings - 1):
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm_t.faces.new((grid[r][s], grid[r][sn], grid[r + 1][sn], grid[r + 1][s]))
            for loop in f.loops:
                loop[uv_t].uv = (loop.vert.co.x * 0.8, loop.vert.co.z * 0.4)
    bm_t.faces.new(grid[-1])
    bm_t.normal_update()
    m_t = bpy.data.meshes.new(name + "_Trunk")
    bm_t.to_mesh(m_t)
    bm_t.free()
    for p in m_t.polygons:
        p.use_smooth = True
    trunk = bpy.data.objects.new(name + "_Trunk", m_t)
    bpy.context.collection.objects.link(trunk)
    trunk.data.materials.append(bark_mat)

    # 2. Layered drooping bough cards (crossed/arched cards per bough so it reads lush from ANY orbit angle!)
    bm_b = bmesh.new()
    uv_b = bm_b.loops.layers.uv.new("UVMap")
    tiers = 9
    for tier in range(tiers):
        u = tier / float(tiers - 1)  # 0 bottom -> 1 crown
        z = height * (0.20 + 0.77 * u)
        taper = (1.0 - u) ** 0.78
        n_boughs = max(4, int(9 - 4 * u))
        bough_len = (2.15 * taper + 0.35) * (height / 7.5)
        bough_w = (1.15 * taper + 0.25) * (height / 7.5)
        for j in range(n_boughs):
            ang = (2.0 * math.pi * j / n_boughs) + tier * 0.65 + rng.uniform(-0.22, 0.22)
            droop = -0.34 * (1.0 - 0.55 * u) + rng.uniform(-0.08, 0.08)
            fwd = Vector((math.cos(ang), math.sin(ang), droop)).normalized()
            side = Vector((-math.sin(ang), math.cos(ang), 0.0)).normalized()
            up_n = side.cross(fwd).normalized()
            base_pt = Vector((math.cos(ang) * base_radius * 0.4, math.sin(ang) * base_radius * 0.4, z))

            # Arched 2-segment bough card (gentle natural snow-weight droop!)
            p0 = base_pt
            p1 = base_pt + fwd * (bough_len * 0.52) + up_n * (0.08 * bough_len)
            p2 = base_pt + fwd * bough_len - Vector((0, 0, 0.14 * bough_len))

            # Horizontal card
            hw0, hw1, hw2 = bough_w * 0.38, bough_w * 0.56, bough_w * 0.18
            v0l = bm_b.verts.new(p0 - side * hw0)
            v0r = bm_b.verts.new(p0 + side * hw0)
            v1l = bm_b.verts.new(p1 - side * hw1)
            v1r = bm_b.verts.new(p1 + side * hw1)
            v2l = bm_b.verts.new(p2 - side * hw2)
            v2r = bm_b.verts.new(p2 + side * hw2)
            for quad, uvs in [
                ((v0l, v0r, v1r, v1l), [(0, 0), (1, 0), (1, 0.5), (0, 0.5)]),
                ((v1l, v1r, v2r, v2l), [(0, 0.5), (1, 0.5), (1, 1), (0, 1)]),
            ]:
                f = bm_b.faces.new(quad)
                for lp, uv in zip(f.loops, uvs):
                    lp[uv_b].uv = uv

            # Crossed angled fin card (gives rich 3D volume from low/side camera angles!)
            tilt_s = (side * 0.45 + up_n * 0.89).normalized()
            c0l = bm_b.verts.new(p0 - tilt_s * (hw0 * 0.65))
            c0r = bm_b.verts.new(p0 + tilt_s * (hw0 * 0.65))
            c1l = bm_b.verts.new(p1 - tilt_s * (hw1 * 0.65))
            c1r = bm_b.verts.new(p1 + tilt_s * (hw1 * 0.65))
            c2l = bm_b.verts.new(p2 - tilt_s * (hw2 * 0.65))
            c2r = bm_b.verts.new(p2 + tilt_s * (hw2 * 0.65))
            for quad, uvs in [
                ((c0l, c0r, c1r, c1l), [(0, 0), (1, 0), (1, 0.5), (0, 0.5)]),
                ((c1l, c1r, c2r, c2l), [(0, 0.5), (1, 0.5), (1, 1), (0, 1)]),
            ]:
                f = bm_b.faces.new(quad)
                for lp, uv in zip(f.loops, uvs):
                    lp[uv_b].uv = uv

    # Crown spire tuft
    for k in range(3):
        a = k * math.pi / 3.0
        s = Vector((math.cos(a), math.sin(a), 0)) * 0.32
        z0, z1 = height * 0.88, height * 1.04
        f = bm_b.faces.new((
            bm_b.verts.new(Vector((-s.x, -s.y, z0))),
            bm_b.verts.new(Vector((s.x, s.y, z0))),
            bm_b.verts.new(Vector((s.x * 0.15, s.y * 0.15, z1))),
            bm_b.verts.new(Vector((-s.x * 0.15, -s.y * 0.15, z1))),
        ))
        for lp, uv in zip(f.loops, [(0, 0), (1, 0), (1, 1), (0, 1)]):
            lp[uv_b].uv = uv

    bm_b.normal_update()
    m_b = bpy.data.meshes.new(name + "_Boughs")
    bm_b.to_mesh(m_b)
    bm_b.free()
    boughs = bpy.data.objects.new(name + "_Boughs", m_b)
    bpy.context.collection.objects.link(boughs)
    boughs.data.materials.append(bough_mat)

    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_DIR, f"{name}.blend"))
    return export_fbx([trunk, boughs], os.path.join(OUT_DIR, f"{name}.fbx"))


def build_medical_tent():
    """Canvas A-frame winter medical tent with ridge pole, upright poles, sagging canvas,
    rolled-back front door flaps, wooden stakes, and taut guy lines."""
    clear_scene()
    canvas_mat = make_mat("TentCanvas", (0.76, 0.72, 0.64), roughness=0.92)
    wood_mat = make_mat("TentPoles", (0.28, 0.20, 0.13), roughness=0.88)
    rope_mat = make_mat("TentRopes", (0.48, 0.42, 0.34), roughness=0.94)
    interior_mat = make_mat("TentInterior", (0.14, 0.11, 0.09), roughness=0.95)
    cross_mat = make_mat("MedicalCross", (0.58, 0.15, 0.13), roughness=0.85)

    # Tent dimensions: 3.4m wide (X), 3.8m deep (Y), 2.35m ridge height (Z)
    half_w = 1.65
    half_l = 1.85
    wall_h = 0.72
    ridge_h = 2.35

    # 1. Sagging canvas shell (left wall+slope, right wall+slope, back gable)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    ny = 8
    nx_slope = 6

    def make_side(sign_x):
        grid = []
        for iy in range(ny + 1):
            ty = iy / float(ny)
            y = -half_l + 2.0 * half_l * ty
            # Gentle catenary sag between front/back poles
            sag_y = math.sin(ty * math.pi)
            row = []
            # Base at ground -> eave at wall_h -> ridge at ridge_h
            pts = [
                (sign_x * (half_w + 0.04 * sag_y), y, 0.0),
                (sign_x * (half_w - 0.03 * sag_y), y, wall_h),
            ]
            for ix in range(1, nx_slope + 1):
                tx = ix / float(nx_slope)
                x = sign_x * half_w * (1.0 - tx)
                z = wall_h + (ridge_h - wall_h) * tx
                # Realistic canvas sag inward/downward on mid-slope
                sag = math.sin(tx * math.pi) * (0.04 + 0.07 * sag_y)
                pts.append((x, y, z - sag))
            for p in pts:
                row.append(bm.verts.new(Vector(p)))
            grid.append(row)
        for iy in range(ny):
            for ic in range(len(grid[0]) - 1):
                a, b, c, d = grid[iy][ic], grid[iy + 1][ic], grid[iy + 1][ic + 1], grid[iy][ic + 1]
                f = bm.faces.new((a, b, c, d) if sign_x > 0 else (d, c, b, a))
                for lp in f.loops:
                    lp[uv].uv = (lp.vert.co.y * 0.45 + 0.5, lp.vert.co.z * 0.5)

    make_side(1.0)
    make_side(-1.0)

    # Back gable panel (at +Y = half_l)
    back_pts = [
        Vector((-half_w, half_l, 0.0)),
        Vector((half_w, half_l, 0.0)),
        Vector((half_w, half_l, wall_h)),
        Vector((0.0, half_l, ridge_h)),
        Vector((-half_w, half_l, wall_h)),
    ]
    bf = bm.faces.new([bm.verts.new(p) for p in back_pts])
    for lp in bf.loops:
        lp[uv].uv = (lp.vert.co.x * 0.3 + 0.5, lp.vert.co.z * 0.4)

    # Front rolled-back doorway flaps (at -Y = -half_l) leaving warm/dark center entrance!
    for sx in (-1.0, 1.0):
        door_x = sx * 0.62
        flap = [
            Vector((sx * half_w, -half_l, 0.0)),
            Vector((door_x, -half_l - 0.14, 0.0)),
            Vector((door_x * 0.72, -half_l - 0.10, 1.65)),
            Vector((0.0, -half_l, ridge_h)),
            Vector((sx * half_w, -half_l, wall_h)),
        ]
        f = bm.faces.new([bm.verts.new(p) for p in (flap if sx < 0 else list(reversed(flap)))])
        for lp in f.loops:
            lp[uv].uv = (lp.vert.co.x * 0.3 + 0.5, lp.vert.co.z * 0.4)

    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.025)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.normal_update()
    m_canvas = bpy.data.meshes.new("MedicalTent_Canvas")
    bm.to_mesh(m_canvas)
    bm.free()
    for p in m_canvas.polygons:
        p.use_smooth = True
    canvas_obj = bpy.data.objects.new("MedicalTent_Canvas", m_canvas)
    bpy.context.collection.objects.link(canvas_obj)
    canvas_obj.data.materials.append(canvas_mat)

    # 2. Dark interior doorway backdrop + floor
    bm_in = bmesh.new()
    bm_in.faces.new([
        bm_in.verts.new(Vector((-0.65, -half_l + 0.15, 0.0))),
        bm_in.verts.new(Vector((0.65, -half_l + 0.15, 0.0))),
        bm_in.verts.new(Vector((0.48, -half_l + 0.15, 1.68))),
        bm_in.verts.new(Vector((-0.48, -half_l + 0.15, 1.68))),
    ])
    m_in = bpy.data.meshes.new("MedicalTent_Interior")
    bm_in.to_mesh(m_in)
    bm_in.free()
    in_obj = bpy.data.objects.new("MedicalTent_Interior", m_in)
    bpy.context.collection.objects.link(in_obj)
    in_obj.data.materials.append(interior_mat)

    # 3. Wooden ridge pole, upright front/back poles, eave poles, and ground stakes
    bm_w = bmesh.new()
    def add_cyl(p0, p1, rad, segs=8):
        vec = p1 - p0
        length = vec.length
        if length < 1e-4:
            return
        mid = (p0 + p1) * 0.5
        rot = Vector((0, 0, 1)).rotation_difference(vec.normalized()).to_matrix().to_4x4()
        mat = Matrix.Translation(mid) @ rot
        bmesh.ops.create_cone(bm_w, cap_ends=True, cap_tris=False, segments=segs, radius1=rad, radius2=rad, depth=length, matrix=mat)

    # Ridge pole protruding slightly past front/back
    add_cyl(Vector((0, -half_l - 0.25, ridge_h + 0.02)), Vector((0, half_l + 0.25, ridge_h + 0.02)), 0.048)
    # Front & back upright poles
    add_cyl(Vector((0, -half_l - 0.12, 0.0)), Vector((0, -half_l - 0.12, ridge_h + 0.14)), 0.045)
    add_cyl(Vector((0, half_l + 0.12, 0.0)), Vector((0, half_l + 0.12, ridge_h + 0.14)), 0.045)
    # Corner eave poles & stakes
    stake_pts = []
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 0.0, 1.0):
            y = sy * (half_l - 0.05)
            add_cyl(Vector((sx * half_w, y, 0.0)), Vector((sx * half_w, y, wall_h + 0.05)), 0.030, segs=6)
            st_base = Vector((sx * (half_w + 0.78), y, -0.02))
            st_top = Vector((sx * (half_w + 0.86), y, 0.24))
            add_cyl(st_base, st_top, 0.024, segs=6)
            stake_pts.append((Vector((sx * half_w, y, wall_h)), st_top - Vector((0, 0, 0.04))))

    m_w = bpy.data.meshes.new("MedicalTent_Poles")
    bm_w.to_mesh(m_w)
    bm_w.free()
    poles_obj = bpy.data.objects.new("MedicalTent_Poles", m_w)
    bpy.context.collection.objects.link(poles_obj)
    poles_obj.data.materials.append(wood_mat)

    # 4. Taut guy lines from eaves & ridge to stakes
    bm_r = bmesh.new()
    def add_rope(p0, p1):
        vec = p1 - p0
        length = vec.length
        mid = (p0 + p1) * 0.5
        rot = Vector((0, 0, 1)).rotation_difference(vec.normalized()).to_matrix().to_4x4()
        bmesh.ops.create_cone(bm_r, cap_ends=False, segments=5, radius1=0.011, radius2=0.011, depth=length, matrix=Matrix.Translation(mid) @ rot)

    for p0, p1 in stake_pts:
        add_rope(p0, p1)
    # Front & back ridge guy lines
    add_rope(Vector((0, -half_l - 0.12, ridge_h)), Vector((0, -half_l - 1.15, 0.12)))
    add_rope(Vector((0, half_l + 0.12, ridge_h)), Vector((0, half_l + 1.15, 0.12)))

    m_r = bpy.data.meshes.new("MedicalTent_Ropes")
    bm_r.to_mesh(m_r)
    bm_r.free()
    ropes_obj = bpy.data.objects.new("MedicalTent_Ropes", m_r)
    bpy.context.collection.objects.link(ropes_obj)
    ropes_obj.data.materials.append(rope_mat)

    # 5. Subtle weathered red medical cross emblem on both roof slopes
    bm_c = bmesh.new()
    for sx in (-1.0, 1.0):
        mid_x = sx * (half_w * 0.52)
        mid_z = wall_h + (ridge_h - wall_h) * 0.48 + 0.015
        slope_ang = math.atan2(ridge_h - wall_h, half_w) * (sx)
        rot = Euler((0, slope_ang, 0), "XYZ").to_matrix().to_4x4()
        # Horizontal & vertical bars of cross
        bmesh.ops.create_cube(bm_c, size=1.0, matrix=Matrix.Translation((mid_x, 0, mid_z)) @ rot @ Matrix.Diagonal((0.46, 0.14, 0.02, 1.0)))
        bmesh.ops.create_cube(bm_c, size=1.0, matrix=Matrix.Translation((mid_x, 0, mid_z)) @ rot @ Matrix.Diagonal((0.14, 0.46, 0.02, 1.0)))
    m_c = bpy.data.meshes.new("MedicalTent_Cross")
    bm_c.to_mesh(m_c)
    bm_c.free()
    cross_obj = bpy.data.objects.new("MedicalTent_Cross", m_c)
    bpy.context.collection.objects.link(cross_obj)
    cross_obj.data.materials.append(cross_mat)

    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_DIR, "MedicalTent.blend"))
    return export_fbx([canvas_obj, in_obj, poles_obj, ropes_obj, cross_obj], os.path.join(OUT_DIR, "MedicalTent.fbx"))


def build_winter_rock():
    """Angular mountain granite boulder with flat-faceted ridges and snow-dusted top."""
    clear_scene()
    rock_mat = make_mat("WinterGranite", (0.24, 0.26, 0.29), roughness=0.92)
    snow_mat = make_mat("RockSnowCap", (0.86, 0.90, 0.94), roughness=0.84)

    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1.0)
    rng = random.Random(101)
    # Sculpt angular mountain granite strata
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Flatten bottom so it sits firmly in snow
        if z < -0.35:
            z = -0.35 + (z + 0.35) * 0.25
        # Multi-frequency rocky crags
        n1 = 0.16 * math.sin(x * 3.1 + y * 2.3) * math.cos(z * 2.7)
        n2 = 0.09 * math.sin(x * 6.5 - z * 5.2 + 1.1)
        n3 = 0.05 * math.cos(y * 8.0 + x * 4.5)
        r_mult = 1.0 + n1 + n2 + n3
        v.co = Vector((x * 1.25 * r_mult, y * 1.05 * r_mult, (z + 0.35) * 0.85 * r_mult))

    uv = bm.loops.layers.uv.new("UVMap")
    bm.normal_update()
    for f in bm.faces:
        # Assign snow cap material to upward-facing upper facets!
        c = f.calc_center_median()
        if f.normal.z > 0.62 and c.z > 0.42:
            f.material_index = 1
        else:
            f.material_index = 0
        for lp in f.loops:
            lp[uv].uv = (lp.vert.co.x * 0.5 + 0.5, lp.vert.co.y * 0.5 + lp.vert.co.z * 0.5)

    m = bpy.data.meshes.new("WinterRock_Mesh")
    bm.to_mesh(m)
    bm.free()
    for p in m.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new("WinterRock", m)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(rock_mat)
    obj.data.materials.append(snow_mat)

    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_DIR, "WinterRock.blend"))
    return export_fbx([obj], os.path.join(OUT_DIR, "WinterRock.fbx"))


def render_env_qa():
    clear_scene()
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 1500
    scene.render.resolution_y = 720
    scene.render.filepath = QA_PNG

    world = bpy.data.worlds.new("EnvWorld")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.64, 0.74, 0.86, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.80

    bpy.ops.mesh.primitive_plane_add(size=36, location=(0, 0, 0))
    bpy.context.active_object.data.materials.append(make_mat("Snow", (0.86, 0.90, 0.94), 0.85))
    bpy.ops.object.light_add(type="SUN", location=(5, -8, 10), rotation=(math.radians(52), math.radians(12), math.radians(28)))
    bpy.context.active_object.data.energy = 3.2

    items = [
        ("SpruceTree_A.fbx", (-4.8, 1.5, 0)),
        ("SpruceTree_B.fbx", (-2.2, 3.0, 0)),
        ("MedicalTent.fbx", (1.2, 0.0, 0)),
        ("WinterRock.fbx", (4.5, -0.8, 0)),
    ]
    for fn, loc in items:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(OUT_DIR, fn))
        for o in bpy.data.objects:
            if o not in before and o.parent is None:
                o.location = loc

    bpy.ops.object.camera_add(location=(0.5, -13.5, 4.2), rotation=(math.radians(76), 0, 0))
    cam = bpy.context.active_object
    cam.data.lens = 38
    scene.camera = cam
    bpy.ops.render.render(write_still=True)
    print(f"Rendered environment QA to {QA_PNG}")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    bough_png = os.path.join(OUT_DIR, "spruce_bough_albedo.png")
    clear_scene()
    bough_img = generate_pine_bough_texture(bough_png, size=512)
    # Reload image inside each tree build
    t1 = build_spruce_tree("SpruceTree_A", seed=17, height=8.2, base_radius=0.26, bough_png=bough_png)
    t2 = build_spruce_tree("SpruceTree_B", seed=43, height=6.8, base_radius=0.22, bough_png=bough_png)
    t3 = build_medical_tent()
    t4 = build_winter_rock()
    print(f"=== ENV SUMMARY: SpruceA={t1}, SpruceB={t2}, MedicalTent={t3}, WinterRock={t4} tris ===")
    render_env_qa()


if __name__ == "__main__":
    main()
