"""
Hard Winter Camp - shared helpers for the camp-structure generators (Blender 4.2).

Conventions (same as tools/blender/generate_environment.py):
  - metres, Blender Z-up; FBX exported Y-up / -Z forward with FBX_SCALE_ALL, so
    Blender (x, y, z) -> Unity (x, z, y): Blender -Y is the Unity -Z "front".
  - origin at ground centre of the footprint.
  - one mesh object per material, named <Asset>_<Part>; material names are the
    remap keys Unity matches on (see MATERIAL names below).
  - textures embedded (path_mode COPY) and also copied next to the FBX.
"""
import math
import os
import random
import shutil

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
TEX_SRC = os.path.join(ROOT, "buildings", "textures")
OUT_DIR = os.path.join(ROOT, "buildings")

# material name -> (polyhaven id, tile size in metres, tint rgb or None, roughness multiplier)
MATERIALS = {
    "CabinPlanks":   ("brown_planks_03", 1.0, None, 1.0),
    "DarkTimber":    ("dark_wooden_planks", 2.0, None, 1.0),
    "WeatheredPlanks": ("weathered_plank_siding", 1.57, None, 1.0),
    "LogWall":       ("wood_trunk_wall", 1.25, None, 1.0),
    "PineBark":      ("bark_brown_02", 1.0, None, 1.0),
    "MossWood":      ("moss_wood", 1.0, None, 1.0),
    "BarrelWood":    ("wooden_barrel", 1.29, None, 1.0),
    "Stone":         ("cool_stone", 1.83, None, 1.0),
    "RockFace":      ("rock_face_04", 2.0, None, 1.0),
    "RiverPebbles":  ("dry_river_pebbles", 2.0, None, 1.0),
    "CanvasTent":    ("rough_linen", 0.55, (0.86, 0.78, 0.62), 1.0),
    "Rope":          ("hessian_230", 0.27, (0.62, 0.52, 0.38), 1.0),
    "DarkLeather":   ("brown_leather", 0.4, (0.7, 0.62, 0.55), 1.0),
    "MetalTool":     ("rusty_metal_02", 1.0, (0.55, 0.55, 0.58), 0.8),
    "RustMetal":     ("rusty_metal_02", 1.0, None, 1.0),
    "SnowRoof":      ("snow_02", 2.0, None, 1.0),
    "Soil":          ("farm_soil", 2.0, None, 1.0),
    "EarthBerm":     ("farm_soil", 2.0, (0.85, 0.8, 0.72), 1.0),
    "LeafyPlants":   ("leafy_grass", 0.6, (0.55, 0.95, 0.35), 1.0),
    "ReedThatch":    ("reed_roof_03", 2.5, None, 1.0),
    "StreamWater":   (None, 1.0, (0.10, 0.16, 0.15), 0.45),
    "WeatheredCanopy": ("rough_linen", 1.0, None, 1.0),
    "LeafyDark":     (None, 1.0, (0.055, 0.15, 0.035), 0.9),
    "LeafyLight":    (None, 1.0, (0.19, 0.32, 0.055), 0.9),
    "MarkerCloth":   (None, 1.0, (0.62, 0.12, 0.055), 0.9),
    "StreamRipple":  (None, 1.0, (0.38, 0.43, 0.39), 0.5),
    "StreamIce":     (None, 1.0, (0.62, 0.70, 0.70), 0.5),
    "DarkInside":    (None, 1.0, (0.03, 0.025, 0.02), 1.0),
}

CUSTOM_TEXTURES = {
    "WeatheredCanopy": "tinted/canopy_weathered_diff.png",
    "StreamWater": "tinted/stream_water_diff.png",
}

_mat_cache = {}


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mat_cache.clear()


def _img(path, non_color=False):
    img = bpy.data.images.load(path, check_existing=True)
    if non_color:
        img.colorspace_settings.name = "Non-Color"
    return img


def tinted_diffuse(tex_id, tint):
    out_dir = os.path.join(OUT_DIR, "textures", "tinted")
    os.makedirs(out_dir, exist_ok=True)
    tag = "_".join(str(int(round(c * 100))) for c in tint)
    out = os.path.join(out_dir, f"{tex_id}_tint{tag}_diff_1k.png")
    if not os.path.exists(out):
        src = bpy.data.images.load(os.path.join(TEX_SRC, tex_id, f"{tex_id}_diff_1k.jpg"))
        w, h = src.size
        px = list(src.pixels)
        for i in range(0, len(px), 4):
            px[i] = min(1.0, px[i] * tint[0])
            px[i + 1] = min(1.0, px[i + 1] * tint[1])
            px[i + 2] = min(1.0, px[i + 2] * tint[2])
        img = bpy.data.images.new(os.path.basename(out), w, h, alpha=False)
        img.pixels[:] = px
        img.filepath_raw = out
        img.file_format = "PNG"
        img.save()
        bpy.data.images.remove(img)
        bpy.data.images.remove(src)
    return out


def get_material(name):
    if name in _mat_cache:
        return _mat_cache[name]
    tex_id, _tile, tint, rmul = MATERIALS[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.85
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.3
    if name in CUSTOM_TEXTURES:
        import polish_textures
        path = os.path.join(OUT_DIR, "textures", CUSTOM_TEXTURES[name])
        if not os.path.exists(path):
            polish_textures.make(name, path, TEX_SRC)
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = _img(path)
        nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    elif tex_id is None:
        bsdf.inputs["Base Color"].default_value = (*tint, 1.0)
    else:
        d = os.path.join(TEX_SRC, tex_id)
        t = nt.nodes.new("ShaderNodeTexImage")
        # FBX export only follows a direct image -> Base Color link, so tints are baked into a PNG copy.
        t.image = _img(tinted_diffuse(tex_id, tint) if tint is not None else os.path.join(d, f"{tex_id}_diff_1k.jpg"))
        nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
        rp = os.path.join(d, f"{tex_id}_rough_1k.jpg")
        if os.path.exists(rp):
            r = nt.nodes.new("ShaderNodeTexImage")
            r.image = _img(rp, True)
            if rmul != 1.0:
                m2 = nt.nodes.new("ShaderNodeMath")
                m2.operation = "MULTIPLY"
                m2.inputs[1].default_value = rmul
                nt.links.new(r.outputs["Color"], m2.inputs[0])
                nt.links.new(m2.outputs[0], bsdf.inputs["Roughness"])
            else:
                nt.links.new(r.outputs["Color"], bsdf.inputs["Roughness"])
        npth = os.path.join(d, f"{tex_id}_nor_gl_1k.jpg")
        if os.path.exists(npth):
            n = nt.nodes.new("ShaderNodeTexImage")
            n.image = _img(npth, True)
            nm = nt.nodes.new("ShaderNodeNormalMap")
            nm.inputs["Strength"].default_value = 0.8
            nt.links.new(n.outputs["Color"], nm.inputs["Color"])
            nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    _mat_cache[name] = mat
    return mat


def tile_of(matname):
    return MATERIALS[matname][1]


# ---------------------------------------------------------------- mesh parts

class Part:
    """Accumulates geometry for one material."""

    def __init__(self, matname):
        self.matname = matname
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.smooth_faces = set()

    # -- low level
    def _face(self, verts, uvs=None, smooth=False):
        try:
            f = self.bm.faces.new(verts)
        except ValueError:
            return None
        if uvs is not None:
            for lp, uv in zip(f.loops, uvs):
                lp[self.uv].uv = uv
        f.smooth = smooth
        return f

    def add_mesh(self, verts, faces, smooth=False, uv_rot=0.0, uv_off=(0.0, 0.0), uv_scale=1.0, recalc=True):
        """verts: list of Vectors (world). faces: list of index lists."""
        bv = [self.bm.verts.new(v) for v in verts]
        new_faces = []
        for fidx in faces:
            f = self._face([bv[i] for i in fidx], smooth=smooth)
            if f is not None:
                new_faces.append(f)
        if recalc:
            bmesh.ops.recalc_face_normals(self.bm, faces=new_faces)
        self.bm.normal_update()
        tile = tile_of(self.matname) / uv_scale
        for f in new_faces:
            self._box_uv(f, tile, uv_rot, uv_off)
        return new_faces

    def _box_uv(self, f, tile, uv_rot=0.0, uv_off=(0.0, 0.0)):
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        c, s = math.cos(uv_rot), math.sin(uv_rot)
        for lp in f.loops:
            co = lp.vert.co
            if ax == 2:
                u, v = co.x, co.y
            elif ax == 1:
                u, v = co.x, co.z
            else:
                u, v = co.y, co.z
            u, v = u * c - v * s, u * s + v * c
            lp[self.uv].uv = (u / tile + uv_off[0], v / tile + uv_off[1])

    # -- primitives
    def box(self, center, size, rot=(0, 0, 0), uv_rot=0.0, uv_off=(0.0, 0.0), taper_top=None):
        """Axis box, optionally rotated by Euler rot (radians) about its centre.
        taper_top: (sx, sy) scale of the top face relative to bottom (for tapered posts)."""
        cx, cy, cz = center
        sx, sy, sz = size
        hx, hy, hz = sx / 2, sy / 2, sz / 2
        tx, ty = taper_top if taper_top else (1.0, 1.0)
        local = [
            (-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
            (-hx * tx, -hy * ty, hz), (hx * tx, -hy * ty, hz), (hx * tx, hy * ty, hz), (-hx * tx, hy * ty, hz),
        ]
        m = Euler(rot, "XYZ").to_matrix()
        c = Vector(center)
        verts = [c + m @ Vector(p) for p in local]
        faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self.add_mesh(verts, faces, uv_rot=uv_rot, uv_off=uv_off)

    def prism(self, profile, a0, a1, axis="x", uv_rot=0.0):
        """Extrude a closed 2D profile (list of (u,v)) from a0 to a1 along axis.
        axis x: profile in (y,z); axis y: profile in (x,z)."""
        verts = []
        n = len(profile)
        for a in (a0, a1):
            for (u, v) in profile:
                if axis == "x":
                    verts.append(Vector((a, u, v)))
                else:
                    verts.append(Vector((u, a, v)))
        faces = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
        for i in range(n):
            j = (i + 1) % n
            faces.append((i, j, n + j, n + i))
        return self.add_mesh(verts, faces, uv_rot=uv_rot)

    def cylinder(self, p0, p1, r0, r1=None, segments=10, caps=True, smooth=True, uv_rot=0.0):
        p0 = Vector(p0)
        p1 = Vector(p1)
        r1 = r0 if r1 is None else r1
        axis = p1 - p0
        L = axis.length
        if L < 1e-6:
            return []
        z = axis.normalized()
        helper = Vector((0, 0, 1)) if abs(z.z) < 0.9 else Vector((1, 0, 0))
        x = z.cross(helper).normalized()
        y = z.cross(x).normalized()
        verts = []
        for (p, r) in ((p0, r0), (p1, r1)):
            for i in range(segments):
                a = 2 * math.pi * i / segments
                verts.append(p + x * (math.cos(a) * r) + y * (math.sin(a) * r))
        faces = []
        for i in range(segments):
            j = (i + 1) % segments
            faces.append((i, j, segments + j, segments + i))
        if caps:
            faces.append(tuple(range(segments - 1, -1, -1)))
            faces.append(tuple(range(segments, 2 * segments)))
        bv = [self.bm.verts.new(v) for v in verts]
        new_faces = []
        for k, fidx in enumerate(faces):
            side = k < segments
            f = self._face([bv[i] for i in fidx], smooth=smooth and side)
            if f is not None:
                new_faces.append((f, side, k))
        bmesh.ops.recalc_face_normals(self.bm, faces=[f for f, _, _ in new_faces])
        self.bm.normal_update()
        tile = tile_of(self.matname)
        circ = 2 * math.pi * max(r0, r1)
        for f, side, k in new_faces:
            if side:
                i = k
                j = (i + 1) % segments
                u0 = circ * i / segments / tile
                u1 = circ * (i + 1) / segments / tile
                coords = [(u0, 0), (u1, 0), (u1, L / tile), (u0, L / tile)]
                for lp, uv in zip(f.loops, coords):
                    lp[self.uv].uv = uv
            else:
                self._box_uv(f, tile)
        return [f for f, _, _ in new_faces]

    def log(self, p0, p1, r, segments=9, rng=None, wobble=0.06):
        """Log / pole with slightly uneven radius."""
        return self.cylinder(p0, p1, r, r * (1.0 - (rng.uniform(0, wobble) if rng else 0)), segments)

    def tube_path(self, points, radius, segments=5):
        """Rope / pipe following a polyline."""
        pts = [Vector(p) for p in points]
        rings = []
        for i, p in enumerate(pts):
            if i == 0:
                t = (pts[1] - pts[0]).normalized()
            elif i == len(pts) - 1:
                t = (pts[-1] - pts[-2]).normalized()
            else:
                t = (pts[i + 1] - pts[i - 1]).normalized()
            helper = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
            x = t.cross(helper).normalized()
            y = t.cross(x).normalized()
            ring = []
            for k in range(segments):
                a = 2 * math.pi * k / segments
                ring.append(p + x * (math.cos(a) * radius) + y * (math.sin(a) * radius))
            rings.append(ring)
        verts = [v for ring in rings for v in ring]
        faces = []
        n = len(rings)
        for i in range(n - 1):
            for k in range(segments):
                j = (k + 1) % segments
                faces.append((i * segments + k, i * segments + j, (i + 1) * segments + j, (i + 1) * segments + k))
        faces.append(tuple(range(segments - 1, -1, -1)))
        faces.append(tuple(range((n - 1) * segments, n * segments)))
        return self.add_mesh(verts, faces, smooth=True)

    def sag_rope(self, a, b, sag, radius=0.012, steps=8, segments=5):
        a = Vector(a)
        b = Vector(b)
        pts = []
        for i in range(steps + 1):
            t = i / steps
            p = a.lerp(b, t)
            p.z -= sag * 4 * t * (1 - t)
            pts.append(p)
        return self.tube_path(pts, radius, segments)

    def rock(self, center, size, rng, subdiv=1, rough=0.28, flatten_bottom=True, rot_z=0.0):
        """Irregular stone: icosphere displaced by noise, scaled to size."""
        tmp = bmesh.new()
        bmesh.ops.create_icosphere(tmp, subdivisions=subdiv, radius=1.0)
        c = Vector(center)
        sx, sy, sz = size
        verts = []
        for v in tmp.verts:
            d = v.co.normalized()
            k = 1.0 + rng.uniform(-rough, rough)
            p = Vector((d.x * k * sx / 2, d.y * k * sy / 2, d.z * k * sz / 2))
            if flatten_bottom and p.z < -sz * 0.32:
                p.z = -sz * 0.32 - (p.z + sz * 0.32) * 0.2
            if rot_z:
                cz, sz_ = math.cos(rot_z), math.sin(rot_z)
                p = Vector((p.x * cz - p.y * sz_, p.x * sz_ + p.y * cz, p.z))
            verts.append(c + p)
        faces = [[v.index for v in f.verts] for f in tmp.faces]
        tmp.free()
        return self.add_mesh(verts, faces, smooth=False)

    def heightfield(self, x0, x1, y0, y1, nx, ny, fn, bottom=None, smooth=True):
        """Grid surface z = fn(x, y). If bottom is not None, close it into a solid down to z=bottom."""
        verts = []
        for j in range(ny + 1):
            for i in range(nx + 1):
                x = x0 + (x1 - x0) * i / nx
                y = y0 + (y1 - y0) * j / ny
                verts.append(Vector((x, y, fn(x, y))))
        def idx(i, j):
            return j * (nx + 1) + i
        faces = []
        for j in range(ny):
            for i in range(nx):
                faces.append((idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1)))
        if bottom is not None:
            base = len(verts)
            for j in range(ny + 1):
                for i in range(nx + 1):
                    x = x0 + (x1 - x0) * i / nx
                    y = y0 + (y1 - y0) * j / ny
                    verts.append(Vector((x, y, bottom)))
            for j in range(ny):
                for i in range(nx):
                    faces.append(tuple(base + k for k in (idx(i, j), idx(i, j + 1), idx(i + 1, j + 1), idx(i + 1, j))))
            # sides
            border = []
            for i in range(nx):
                border.append((idx(i, 0), idx(i + 1, 0)))
                border.append((idx(i + 1, ny), idx(i, ny)))
            for j in range(ny):
                border.append((idx(nx, j), idx(nx, j + 1)))
                border.append((idx(0, j + 1), idx(0, j)))
            for a, b in border:
                faces.append((a, b, base + b, base + a))
        return self.add_mesh(verts, faces, smooth=smooth)

    def lathe(self, profile, segments=16, center=(0, 0, 0), smooth=True, cap_bottom=True, cap_top=False):
        """Revolve a profile [(r, z), ...] around Z. Profile goes bottom -> top."""
        cx, cy, cz = center
        verts = []
        n = len(profile)
        for i in range(segments):
            a = 2 * math.pi * i / segments
            for (r, z) in profile:
                verts.append(Vector((cx + r * math.cos(a), cy + r * math.sin(a), cz + z)))
        faces = []
        for i in range(segments):
            j = (i + 1) % segments
            for k in range(n - 1):
                faces.append((i * n + k, j * n + k, j * n + k + 1, i * n + k + 1))
        if cap_bottom:
            faces.append(tuple(i * n for i in range(segments - 1, -1, -1)))
        if cap_top:
            faces.append(tuple(i * n + n - 1 for i in range(segments)))
        return self.add_mesh(verts, faces, smooth=smooth)


class Model:
    def __init__(self, name, seed=1):
        self.name = name
        self.parts = {}
        self.rng = random.Random(seed)

    def part(self, matname):
        if matname not in self.parts:
            self.parts[matname] = Part(matname)
        return self.parts[matname]

    def finish(self, out_dir=OUT_DIR, recenter=True):
        os.makedirs(out_dir, exist_ok=True)
        objs = []
        for matname, part in self.parts.items():
            bm = part.bm
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
            me = bpy.data.meshes.new(f"{self.name}_{matname}")
            bm.to_mesh(me)
            bm.free()
            me.materials.append(get_material(matname))
            ob = bpy.data.objects.new(f"{self.name}_{matname}", me)
            bpy.context.scene.collection.objects.link(ob)
            objs.append(ob)
        if recenter and objs:
            xs, ys = [], []
            for ob in objs:
                for v in ob.data.vertices:
                    xs.append(v.co.x)
                    ys.append(v.co.y)
            cx = (min(xs) + max(xs)) / 2
            cy = (min(ys) + max(ys)) / 2
            for ob in objs:
                for v in ob.data.vertices:
                    v.co.x -= cx
                    v.co.y -= cy
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out_dir, f"{self.name}.blend"))
        tris = export_fbx(objs, os.path.join(out_dir, f"{self.name}.fbx"))
        return objs, tris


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


def copy_textures(out_dir=OUT_DIR):
    dst = os.path.join(out_dir, "textures")
    os.makedirs(dst, exist_ok=True)
    used = sorted({v[0] for v in MATERIALS.values() if v[0]})
    for t in used:
        os.makedirs(os.path.join(dst, t), exist_ok=True)
        for m in ("diff", "nor_gl", "rough"):
            src = os.path.join(TEX_SRC, t, f"{t}_{m}_1k.jpg")
            if os.path.exists(src) and os.path.abspath(src) != os.path.abspath(os.path.join(dst, t, f"{t}_{m}_1k.jpg")):
                shutil.copy2(src, os.path.join(dst, t, f"{t}_{m}_1k.jpg"))
    return used
