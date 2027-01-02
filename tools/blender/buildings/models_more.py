"""Additional camp structures for Hard Winter Camp (imported by generate_buildings.py)."""
import math

from mathutils import Vector

from hwc_build_lib import Model, clear_scene

D = math.radians


def _gb():
    import generate_buildings as gb
    return gb


# ------------------------------------------------------------------ 2. insulated cabin overlay
# Main cabin (Unity, local): walls 5.2 (X) x 4.0 (Z), foundation 0.36 high, wall top 3.01,
# front (-Z) has door (x 0, width 1.02, up to 2.24) and windows at x = +-1.56 (0.78 x 0.76 at z 1.65).
# Blender -Y == Unity -Z, so the overlay is authored in cabin-local coordinates and must NOT be recentred.

CAB_HX, CAB_HY = 2.6, 2.0
CAB_BASE, CAB_TOP = 0.36, 3.01


def build_cabin_insulation():
    gb = _gb()
    clear_scene()
    m = Model("Bld_CabinInsulation", seed=5)
    rng = m.rng
    boards = m.part("WeatheredPlanks")
    moss = m.part("MossWood")
    batt = m.part("PineBark")
    earth = m.part("EarthBerm")
    snow = m.part("SnowRoof")
    out = 0.0  # boards start at the wall face
    top = CAB_TOP - 0.04
    # back wall (+Y)
    gb.horiz_boards(boards, "x", CAB_HY + out, 1, -CAB_HX - 0.02, CAB_HX + 0.02, CAB_BASE + 0.02, top, rng, board_h=0.2, thick=0.045)
    # side walls
    for sx in (-1, 1):
        gb.horiz_boards(boards, "y", sx * (CAB_HX + out), sx, -CAB_HY - 0.02, CAB_HY + 0.02, CAB_BASE + 0.02, top, rng, board_h=0.2, thick=0.045)
    # front wall (-Y): gaps for door and two windows
    gaps = [(-0.56, 0.56, 0.0, 2.3),
            (-1.56 - 0.43, -1.56 + 0.43, 1.65 - 0.42, 1.65 + 0.42),
            (1.56 - 0.43, 1.56 + 0.43, 1.65 - 0.42, 1.65 + 0.42)]
    gb.horiz_boards(boards, "x", -CAB_HY - out, -1, -CAB_HX - 0.02, CAB_HX + 0.02, CAB_BASE + 0.02, top, rng, board_h=0.2, thick=0.045, gaps=gaps)
    # moss / earth chinking strips peeking between every other board course (thin, slightly recessed look)
    z = CAB_BASE + 0.2
    while z < top - 0.1:
        moss.box((0, CAB_HY + 0.012, z), (2 * CAB_HX, 0.024, 0.035))
        for sx in (-1, 1):
            moss.box((sx * (CAB_HX + 0.012), 0, z), (0.024, 2 * CAB_HY, 0.035))
        z += 0.4
    # vertical battens holding the new boards, and corner boards
    for x in (-2.0, -0.7, 0.7, 2.0):
        batt.box((x, CAB_HY + 0.075, (CAB_BASE + top) / 2), (0.09, 0.05, top - CAB_BASE), uv_rot=D(90))
    for sx in (-1, 1):
        for y in (-1.3, 0.0, 1.3):
            batt.box((sx * (CAB_HX + 0.075), y, (CAB_BASE + top) / 2), (0.05, 0.09, top - CAB_BASE), uv_rot=D(90))
        batt.box((sx * (CAB_HX + 0.06), CAB_HY + 0.06, (CAB_BASE + top) / 2), (0.16, 0.16, top - CAB_BASE), uv_rot=D(90))
        batt.box((sx * (CAB_HX + 0.06), -CAB_HY - 0.06, (CAB_BASE + top) / 2), (0.16, 0.16, top - CAB_BASE), uv_rot=D(90))
    for x in (-0.95, 0.95, -2.2, 2.2):
        batt.box((x, -CAB_HY - 0.075, (CAB_BASE + top) / 2), (0.09, 0.05, top - CAB_BASE), uv_rot=D(90))

    # banked earth + snow skirt around the base, open at the front door / porch step.
    # One continuous sloped berm per side, built as a strip mesh.
    def strip(part, axis, face, sign, u0, u1, profile, steps=28):
        """profile: list of (outward distance, z) from inner to outer. Swept along the wall."""
        verts = []
        np_ = len(profile)
        for i in range(steps + 1):
            u = u0 + (u1 - u0) * i / steps
            wob = 1.0 + 0.015 * math.sin(i * 0.7 + face)
            for (d, z) in profile:
                dd = d * (wob if d > 0.05 else 1.0)
                zz = z * (0.98 + 0.02 * math.sin(i * 0.6 + 0.5)) if z > 0.05 else z
                if axis == "x":
                    verts.append(Vector((u, face + sign * dd, zz)))
                else:
                    verts.append(Vector((face + sign * dd, u, zz)))
        faces = []
        for i in range(steps):
            for k in range(np_ - 1):
                a = i * np_ + k
                b = (i + 1) * np_ + k
                faces.append((a, a + 1, b + 1, b))
        # end caps: close profile down to ground
        for i in (0, steps):
            base = i * np_
            ring = [base + k for k in range(np_)]
            faces.append(tuple(ring))
        part.add_mesh(verts, faces, smooth=True)

    earth_prof = [(0.0, 0.50), (0.22, 0.36), (0.48, 0.16), (0.78, 0.0)]
    snow_prof = [(-0.01, 0.56), (0.20, 0.42), (0.46, 0.22), (0.74, 0.05), (0.86, 0.0)]
    sides = [
        ("x", CAB_HY + 0.04, 1, -CAB_HX - 0.6, CAB_HX + 0.6),
        ("y", -(CAB_HX + 0.04), -1, -CAB_HY - 0.55, CAB_HY + 0.55),
        ("y", CAB_HX + 0.04, 1, -CAB_HY - 0.55, CAB_HY + 0.55),
        ("x", -CAB_HY - 0.04, -1, -CAB_HX - 0.6, -1.15),
        ("x", -CAB_HY - 0.04, -1, 1.15, CAB_HX + 0.6),
    ]
    for (axis, face, sign, u0, u1) in sides:
        strip(earth, axis, face, sign, u0, u1, earth_prof)
        strip(snow, axis, face, sign, u0, u1, snow_prof)
    return m.finish(recenter=False)


# ------------------------------------------------------------------ 4. well and barrel

def build_well_and_barrel():
    clear_scene()
    m = Model("Bld_WellAndBarrel", seed=7)
    rng = m.rng
    stone = m.part("Stone")
    bark = m.part("PineBark")
    timber = m.part("DarkTimber")
    planks = m.part("WeatheredPlanks")
    rope = m.part("Rope")
    metal = m.part("MetalTool")
    snow = m.part("SnowRoof")
    wx = -0.55
    R_in, R_out = 0.52, 0.8
    # stone ring: 3 courses of stones around a circle, staggered
    courses = 3
    ch = 0.27
    for c in range(courses):
        n = 11
        for i in range(n):
            a = 2 * math.pi * (i + 0.5 * (c % 2)) / n
            rr = (R_in + R_out) / 2
            stone.rock((wx + rr * math.cos(a), rr * math.sin(a), ch * (c + 0.5)),
                       (0.46, 0.32, ch * 1.05), rng, subdiv=2, rough=0.12, rot_z=a + math.pi / 2)
    # inner dark shaft
    m.part("DarkInside").cylinder((wx, 0, 0.0), (wx, 0, ch * courses - 0.25), R_in - 0.02, segments=20)
    rim = ch * courses
    # coping stones on top
    for i in range(12):
        a = 2 * math.pi * i / 12 + 0.2
        rr = (R_in + R_out) / 2
        stone.box((wx + rr * math.cos(a), rr * math.sin(a), rim + 0.04), (0.34, 0.42, 0.08), rot=(0, 0, a + math.pi / 2))
    # posts and little gable roof over the well
    post_h = 2.25
    for sy in (-1, 1):
        bark.cylinder((wx, sy * 0.78, rim - 0.1), (wx, sy * 0.78, post_h), 0.075, 0.065, segments=8)
    # crank drum between posts
    drum_z = 1.55
    timber.cylinder((wx, -0.74, drum_z), (wx, 0.74, drum_z), 0.07, segments=10)
    # crank handle on -Y side
    metal.cylinder((wx, -0.78, drum_z), (wx, -0.98, drum_z), 0.02, segments=6)
    metal.cylinder((wx, -0.98, drum_z), (wx + 0.22, -0.98, drum_z), 0.02, segments=6)
    timber.cylinder((wx + 0.22, -1.06, drum_z), (wx + 0.22, -0.9, drum_z), 0.03, segments=6)
    # rope down to bucket
    rope.cylinder((wx, 0.0, drum_z - 0.06), (wx, 0.0, 1.02), 0.012, segments=5)
    # bucket hanging
    bw = m.part("BarrelWood")
    bw.lathe([(0.13, 0), (0.16, 0.3)], segments=12, center=(wx, 0, 0.7), cap_bottom=True)
    metal.cylinder((wx, 0, 0.93), (wx, 0, 0.96), 0.165, segments=12, caps=False)
    rope.tube_path([(wx - 0.15, 0, 0.98), (wx - 0.1, 0, 1.12), (wx, 0, 1.17), (wx + 0.1, 0, 1.12), (wx + 0.15, 0, 0.98)], 0.01, 4)
    # gable roof over well, ridge along Y
    gb = _gb()
    gb.gable_roof(m, -1.05, 1.05, wx - 0.75, wx + 0.75, post_h, 32, rng, ridge="y", roof_mat="DarkTimber",
                  overhang_ridge=0.15, overhang_eave=0.15, board_w=0.18, snow_depth=0.08)
    # rain barrel to the right
    bx = 1.05
    barrel_r, barrel_h = 0.36, 0.95
    _gb().barrel(m, (bx, -0.05, 0.08), barrel_r, barrel_h, lid=False)
    # barrel stand stones
    for a in (0.5, 2.6, 4.5):
        stone.rock((bx + 0.22 * math.cos(a), -0.05 + 0.22 * math.sin(a), 0.05), (0.2, 0.2, 0.12), rng)
    # water surface inside barrel
    m.part("StreamWater").cylinder((bx, -0.05, barrel_h - 0.02), (bx, -0.05, barrel_h + 0.07), barrel_r * 0.84, segments=18)
    # downspout? small wooden lid leaning on barrel
    planks.box((bx + 0.42, 0.25, 0.45), (0.04, 0.62, 0.86), rot=(0, D(-14), D(10)), uv_rot=D(90))
    return m.finish()
