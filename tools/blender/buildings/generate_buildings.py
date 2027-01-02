"""
Hard Winter Camp - camp structure generators (Blender 4.2).

  blender -b --python generate_buildings.py            # all models
  blender -b --python generate_buildings.py -- Bld_Smokehouse Bld_WellAndBarrel

Outputs FBX (+ .blend) into <root>/buildings/. See hwc_build_lib.py for conventions.
Front of every building faces Blender -Y (= Unity -Z).
"""
import math
import os
import sys

from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hwc_build_lib import Model, clear_scene, copy_textures, OUT_DIR  # noqa: E402

D = math.radians


# ------------------------------------------------------------------ helpers

def subtract_spans(spans, cuts):
    for (c0, c1) in sorted(cuts):
        new = []
        for (a, b) in spans:
            if c1 <= a or c0 >= b:
                new.append((a, b))
            else:
                if c0 - a > 0.03:
                    new.append((a, c0))
                if b - c1 > 0.03:
                    new.append((c1, b))
        spans = new
    return spans


def horiz_boards(part, axis, face, sign, u0, u1, z0, z1, rng, board_h=0.19, thick=0.035, gaps=(), joints=True):
    """Horizontal boards on a vertical wall.
    axis 'x': wall runs along X at y=face (boards on side sign*Y). gaps: (u0,u1,z0,z1) with u along the wall.
    axis 'y': wall runs along Y at x=face."""
    z = z0
    while z < z1 - 0.02:
        h = min(board_h * rng.uniform(0.92, 1.06), z1 - z)
        zc = z + h / 2.0
        cuts = [(g[0], g[1]) for g in gaps if (z + h > g[2] and z < g[3])]
        spans = subtract_spans([(u0, u1)], cuts)
        for (a, b) in spans:
            n = max(1, int(round((b - a) / rng.uniform(1.3, 1.9)))) if joints else 1
            for k in range(n):
                sa = a + (b - a) * k / n
                sb = a + (b - a) * (k + 1) / n
                t = thick * rng.uniform(0.85, 1.15)
                uc = (sa + sb) / 2.0
                L = sb - sa - (0.006 if n > 1 else 0.0)
                if axis == "x":
                    part.box((uc, face + sign * t / 2.0, zc), (L, t, h - 0.012))
                else:
                    part.box((face + sign * t / 2.0, uc, zc), (t, L, h - 0.012))
        z += h


def plank_door(boards, trim, center, width, height, axis, sign, rng, n=5, thick=0.04):
    """Vertical-plank door. axis 'y': door lies in XZ plane facing +-Y; axis 'x': in YZ plane.
    center = (x, y, bottom_z) on the wall face."""
    cx, cy, cz = center
    pw = width / n
    for i in range(n):
        off = -width / 2 + pw * (i + 0.5)
        t = thick * rng.uniform(0.9, 1.1)
        if axis == "y":
            boards.box((cx + off, cy + sign * t / 2, cz + height / 2), (pw - 0.008, t, height), uv_rot=D(90))
        else:
            boards.box((cx + sign * t / 2, cy + off, cz + height / 2), (t, pw - 0.008, height), uv_rot=D(90))
    for zz in (0.22, height - 0.25):
        if axis == "y":
            trim.box((cx, cy + sign * (thick + 0.015), cz + zz), (width - 0.04, 0.03, 0.11))
        else:
            trim.box((cx + sign * (thick + 0.015), cy, cz + zz), (0.03, width - 0.04, 0.11))
    diag = math.hypot(width - 0.1, height - 0.5)
    ang = math.atan2(height - 0.5, width - 0.1)
    if axis == "y":
        trim.box((cx, cy + sign * (thick + 0.014), cz + height / 2), (diag, 0.028, 0.1), rot=(0, -ang, 0))
        trim.box((cx + width * 0.32, cy + sign * (thick + 0.03), cz + height * 0.52), (0.05, 0.03, 0.16))
    else:
        trim.box((cx + sign * (thick + 0.014), cy, cz + height / 2), (0.028, diag, 0.1), rot=(ang, 0, 0))
        trim.box((cx + sign * (thick + 0.03), cy + width * 0.32, cz + height * 0.52), (0.03, 0.05, 0.16))
    for s in (-1, 1):
        if axis == "y":
            trim.box((cx + s * (width / 2 + 0.05), cy + sign * 0.035, cz + height / 2 + 0.03), (0.1, 0.07, height + 0.1), uv_rot=D(90))
        else:
            trim.box((cx + sign * 0.035, cy + s * (width / 2 + 0.05), cz + height / 2 + 0.03), (0.07, 0.1, height + 0.1), uv_rot=D(90))
    if axis == "y":
        trim.box((cx, cy + sign * 0.035, cz + height + 0.06), (width + 0.2, 0.07, 0.1))
    else:
        trim.box((cx + sign * 0.035, cy, cz + height + 0.06), (0.07, width + 0.2, 0.1))


def gable_roof(model, a0, a1, b0, b1, eave_z, pitch_deg, rng, ridge="x", roof_mat="DarkTimber", snow=True,
               overhang_ridge=0.25, overhang_eave=0.3, board_w=0.2, snow_depth=0.14, thickness=0.05):
    """Gable roof. ridge='x': ridge runs along X, a = x range, b = y range (eaves at +-Y).
    ridge='y': ridge runs along Y, a = y range, b = x range (eaves at +-X).
    Returns ridge height."""
    roof = model.part(roof_mat)
    pitch = D(pitch_deg)
    cb = (b0 + b1) / 2.0
    half_wall = (b1 - b0) / 2.0
    half = half_wall + overhang_eave
    slope = half / math.cos(pitch)
    ridge_z = eave_z + half_wall * math.tan(pitch)
    eave_outer = eave_z - overhang_eave * math.tan(pitch)
    ra, rb = a0 - overhang_ridge, a1 + overhang_ridge
    n = int(math.ceil((rb - ra) / board_w))
    bw = (rb - ra) / n

    def put(part, along, across, z, size_along, size_across, size_z, side, rot_extra=0.0):
        if ridge == "x":
            part.box((along, across, z), (size_along, size_across, size_z), rot=(-side * pitch + rot_extra, 0, 0), uv_rot=D(90))
        else:
            part.box((across, along, z), (size_across, size_along, size_z), rot=(0, side * pitch - rot_extra, 0), uv_rot=D(90))

    for side in (-1, 1):
        for i in range(n):
            ac = ra + bw * (i + 0.5)
            mid_b = cb + side * half / 2.0
            mid_z = (ridge_z + eave_outer) / 2.0 + thickness / 2.0
            put(roof, ac, mid_b, mid_z + rng.uniform(-0.004, 0.004), bw - 0.012, slope, thickness, side)
        # fascia
        if ridge == "x":
            roof.box(((ra + rb) / 2.0, cb + side * (half - 0.01), eave_outer - 0.03), (rb - ra, 0.035, 0.14))
        else:
            roof.box((cb + side * (half - 0.01), (ra + rb) / 2.0, eave_outer - 0.03), (0.035, rb - ra, 0.14))
    if ridge == "x":
        roof.box(((ra + rb) / 2.0, cb, ridge_z + 0.06), (rb - ra + 0.04, 0.26, 0.06))
    else:
        roof.box((cb, (ra + rb) / 2.0, ridge_z + 0.06), (0.26, rb - ra + 0.04, 0.06))
    deck = model.part(roof_mat)
    for side in (-1, 1):
        mid_b = cb + side * half / 2.0
        mid_z = (ridge_z + eave_outer) / 2.0 - 0.012
        if ridge == "x":
            deck.box(((ra + rb) / 2.0, mid_b, mid_z), (rb - ra - 0.02, slope, 0.025), rot=(-side * pitch, 0, 0))
        else:
            deck.box((mid_b, (ra + rb) / 2.0, mid_z), (slope, rb - ra - 0.02, 0.025), rot=(0, side * pitch, 0))
    if snow:
        sn = model.part("SnowRoof")
        for side in (-1, 1):
            mid_b = cb + side * (half / 2.0 - 0.02)
            mid_z = (ridge_z + eave_outer) / 2.0 + thickness + snow_depth / 2.0 - 0.01
            if ridge == "x":
                sn.box(((ra + rb) / 2.0, mid_b, mid_z), (rb - ra + 0.06, slope - 0.06, snow_depth), rot=(-side * pitch, 0, 0))
            else:
                sn.box((mid_b, (ra + rb) / 2.0, mid_z), (slope - 0.06, rb - ra + 0.06, snow_depth), rot=(0, side * pitch, 0))
        if ridge == "x":
            sn.box(((ra + rb) / 2.0, cb, ridge_z + 0.1 + snow_depth * 0.4), (rb - ra + 0.08, 0.34, snow_depth * 0.9))
        else:
            sn.box((cb, (ra + rb) / 2.0, ridge_z + 0.1 + snow_depth * 0.4), (0.34, rb - ra + 0.08, snow_depth * 0.9))
    return ridge_z


def shed_roof(model, x0, x1, y_high, y_low, z_high, z_low, rng, roof_mat="DarkTimber", snow=True,
              overhang=0.25, board_w=0.2, snow_depth=0.12, thickness=0.05):
    """Single-slope roof: high edge at y=y_high (z_high), low edge at y=y_low (z_low)."""
    roof = model.part(roof_mat)
    dy = y_low - y_high
    dz = z_low - z_high
    pitch = math.atan2(-dz, abs(dy))
    sgn = 1 if dy > 0 else -1
    L = math.hypot(dy, dz)
    ext = overhang / L
    ya, za = y_high - dy * ext, z_high - dz * ext
    yb, zb = y_low + dy * ext, z_low + dz * ext
    slope = math.hypot(yb - ya, zb - za)
    xa, xb = x0 - overhang, x1 + overhang
    n = int(math.ceil((xb - xa) / board_w))
    bw = (xb - xa) / n
    # rotation about X: a board along Y tilted; positive rot.x lowers +Y end
    rx = math.atan2(za - zb, yb - ya) if yb > ya else -math.atan2(zb - za, ya - yb)
    rx = -math.atan2(zb - za, yb - ya)
    for i in range(n):
        xc = xa + bw * (i + 0.5)
        roof.box((xc, (ya + yb) / 2.0, (za + zb) / 2.0 + thickness / 2.0), (bw - 0.012, slope, thickness), rot=(rx, 0, 0), uv_rot=D(90))
    if snow:
        sn = model.part("SnowRoof")
        sn.box(((xa + xb) / 2.0, (ya + yb) / 2.0, (za + zb) / 2.0 + thickness + snow_depth / 2.0 - 0.01),
               (xb - xa + 0.06, slope - 0.04, snow_depth), rot=(rx, 0, 0))
    return rx


def gable_fill(part, axis, face, sign, c, half, z_base, pitch_deg, rng, board_h=0.17, thick=0.05, gaps=()):
    """Boards filling the gable triangle. axis 'x': gable wall runs along X at y=face; 'y': along Y at x=face.
    c = centre coordinate along the wall, half = half width."""
    top = z_base + half * math.tan(D(pitch_deg))
    z = z_base
    while z < top - 0.03:
        h = min(board_h, top - z)
        w = half * (1 - (z + h - z_base) / (top - z_base))
        if w < 0.05:
            break
        cuts = [(g[0], g[1]) for g in gaps if (z + h > g[2] and z < g[3])]
        for (a, b) in subtract_spans([(c - w, c + w)], cuts):
            if b - a < 0.04:
                continue
            t = thick * rng.uniform(0.9, 1.1)
            if axis == "x":
                part.box(((a + b) / 2.0, face + sign * t / 2.0, z + h / 2.0), (b - a, t, h - 0.01))
            else:
                part.box((face + sign * t / 2.0, (a + b) / 2.0, z + h / 2.0), (t, b - a, h - 0.01))
        z += h


def stone_footing(part, x0, x1, y0, y1, height, rng, stone=0.34, depth=0.3, skip=None):
    def course(z, r):
        pts = []
        x = x0
        while x < x1:
            pts.append((x, y0))
            pts.append((x, y1))
            x += stone * rng.uniform(0.85, 1.1)
        y = y0 + stone * 0.5
        while y < y1 - stone * 0.3:
            pts.append((x0, y))
            pts.append((x1, y))
            y += stone * rng.uniform(0.85, 1.1)
        for (px, py) in pts:
            if skip and skip(px, py):
                continue
            part.rock((px + rng.uniform(-0.03, 0.03), py + rng.uniform(-0.03, 0.03), z),
                      (stone * rng.uniform(1.0, 1.35), depth * rng.uniform(0.9, 1.15), r * rng.uniform(0.9, 1.1)), rng)
    n = max(1, int(round(height / (stone * 0.55))))
    rh = height / n
    for k in range(n):
        course(rh * (k + 0.5), rh * 1.25)


def barrel(model, center, radius=0.32, height=0.9, lid=True):
    wood = model.part("BarrelWood")
    metal = model.part("MetalTool")
    cx, cy, cz = center
    prof = []
    steps = 6
    for i in range(steps + 1):
        t = i / steps
        r = radius * (0.86 + 0.14 * math.sin(math.pi * t))
        prof.append((r, height * t))
    wood.lathe(prof, segments=18, center=(cx, cy, cz), cap_bottom=True, cap_top=False)
    if lid:
        wood.cylinder((cx, cy, cz + height - 0.04), (cx, cy, cz + height - 0.005), radius * 0.84, segments=18)
    for t in (0.12, 0.86):
        r = radius * (0.86 + 0.14 * math.sin(math.pi * t)) + 0.012
        metal.cylinder((cx, cy, cz + height * t - 0.025), (cx, cy, cz + height * t + 0.025), r, segments=18, caps=False)


def stake(part, x, y, z0, z1, r, rng, lean=(0, 0)):
    part.cylinder((x, y, z0), (x + lean[0], y + lean[1], z1), r, r * 0.8, segments=7)
    part.cylinder((x + lean[0], y + lean[1], z1), (x + lean[0] * 1.08, y + lean[1] * 1.08, z1 + r * 1.2), r * 0.8, 0.004, segments=7)


# ------------------------------------------------------------------ 1. smokehouse

def build_smokehouse():
    clear_scene()
    m = Model("Bld_Smokehouse", seed=11)
    rng = m.rng
    hx, hy = 1.25, 1.15
    base_h = 0.42
    logs = m.part("LogWall")
    stone = m.part("Stone")
    door_w, door_h = 0.82, 1.72
    stone_footing(stone, -hx - 0.08, hx + 0.08, -hy - 0.08, hy + 0.08, base_h, rng, stone=0.36, depth=0.34)
    stone.box((0, 0, base_h / 2 - 0.02), (2 * hx + 0.02, 2 * hy + 0.02, base_h - 0.04))
    r = 0.105
    z = base_h + r
    course = 0
    top = 2.25
    while z < top:
        rr = r * rng.uniform(0.95, 1.05)
        if course % 2 == 0:
            for sy in (-1, 1):
                yy = sy * hy
                if sy < 0 and z < base_h + door_h:
                    logs.log((-hx - 0.18, yy, z), (-door_w / 2 + 0.02, yy, z), rr, 9, rng)
                    logs.log((door_w / 2 - 0.02, yy, z), (hx + 0.18, yy, z), rr, 9, rng)
                else:
                    logs.log((-hx - 0.18, yy, z), (hx + 0.18, yy, z), rr, 9, rng)
        else:
            for sx in (-1, 1):
                logs.log((sx * hx, -hy - 0.18, z), (sx * hx, hy + 0.18, z), rr, 9, rng)
        z += r * 0.98
        course += 1
    wall_top = z - r * 0.98 + r
    # chinking
    chink = m.part("MossWood")
    zz = base_h + r * 0.98
    c = 1
    while zz < top - r:
        zc = zz - r * 0.49
        if c % 2 == 1:
            for sy in (-1, 1):
                if sy < 0 and zc < base_h + door_h:
                    for (a, b) in ((-hx, -door_w / 2), (door_w / 2, hx)):
                        chink.box(((a + b) / 2, sy * (hy - r * 0.5), zc), (b - a, 0.06, 0.06))
                else:
                    chink.box((0, sy * (hy - r * 0.5), zc), (2 * hx, 0.06, 0.06))
        else:
            for sx in (-1, 1):
                chink.box((sx * (hx - r * 0.5), 0, zc), (0.06, 2 * hy, 0.06))
        zz += r * 0.98
        c += 1
    plank_door(m.part("WeatheredPlanks"), m.part("DarkTimber"), (0, -hy - r * 0.9, base_h), door_w, door_h, "y", -1, rng)
    # threshold stone
    stone.box((0, -hy - 0.38, base_h * 0.45), (1.1, 0.45, base_h * 0.9))
    pitch = 34
    vent_w, vent_h = 0.5, 0.26
    vz0 = wall_top + 0.2
    gf = m.part("WeatheredPlanks")
    gable_fill(gf, "x", -hy + 0.02, -1, 0, hx - 0.02, wall_top - 0.02, pitch, rng, gaps=[(-vent_w / 2, vent_w / 2, vz0, vz0 + vent_h)])
    gable_fill(gf, "x", hy - 0.02, 1, 0, hx - 0.02, wall_top - 0.02, pitch, rng)
    m.part("DarkInside").box((0, -hy + 0.06, vz0 + vent_h / 2), (vent_w, 0.03, vent_h))
    louv = m.part("DarkTimber")
    for i in range(3):
        louv.box((0, -hy - 0.035, vz0 + 0.05 + i * 0.085), (vent_w + 0.04, 0.07, 0.018), rot=(D(-35), 0, 0))
    louv.box((0, -hy - 0.03, vz0 + vent_h + 0.03), (vent_w + 0.12, 0.06, 0.05))
    ridge_z = gable_roof(m, -hy - 0.02, hy + 0.02, -hx - 0.02, hx + 0.02, wall_top, pitch, rng, ridge="y",
                         roof_mat="DarkTimber", overhang_ridge=0.3, overhang_eave=0.28)
    # stone chimney at back right
    chx, chy = hx - 0.42, hy - 0.25
    zc = 0.0
    stone.box((chx, chy, (ridge_z + 0.72) / 2.0), (0.46, 0.46, ridge_z + 0.72))
    row = 0
    while zc < ridge_z + 0.7:
        for k in range(2):
            for sxx in (-1, 1):
                off = -0.13 + 0.26 * k + (0.06 if row % 2 else -0.02)
                stone.rock((chx + sxx * 0.25, chy + off, zc + 0.1), (0.16, 0.27, 0.2), rng, rough=0.14)
                stone.rock((chx + off, chy + sxx * 0.25, zc + 0.1), (0.27, 0.16, 0.2), rng, rough=0.14)
        zc += 0.19
        row += 1
    stone.box((chx, chy, ridge_z + 0.76), (0.68, 0.68, 0.08))
    m.part("DarkInside").box((chx, chy, ridge_z + 0.805), (0.3, 0.3, 0.01))
    return m.finish()


import models_more  # noqa: E402
import models_rest  # noqa: E402

BUILDERS = {
    "Bld_Smokehouse": build_smokehouse,
    "Bld_CabinInsulation": models_more.build_cabin_insulation,
    "Bld_WellAndBarrel": models_more.build_well_and_barrel,
    "Bld_Workshop": models_rest.build_workshop,
    "Bld_RootCellar": models_rest.build_root_cellar,
    "Bld_GardenPlot_Winter": lambda: models_rest.build_garden(False),
    "Bld_GardenPlot_Summer": lambda: models_rest.build_garden(True),
    "Bld_TrapLine": models_rest.build_trap_line,
    "Bld_ShadeCanopy": models_rest.build_shade_canopy,
    "Bld_FishingWeir": models_rest.build_fishing_weir,
}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = argv or list(BUILDERS)
    copy_textures()
    summary = {}
    for n in names:
        objs, tris = BUILDERS[n]()
        summary[n] = tris
    print("=== BUILDINGS SUMMARY ===")
    for k, v in summary.items():
        print(f"  {k}: {v} tris")


if __name__ == "__main__":
    main()
