"""Workshop, root cellar, garden variants, trap line, shade canopy, fishing weir."""
import math

from mathutils import Vector

from hwc_build_lib import Model, clear_scene

D = math.radians


def gb_mod():
    import generate_buildings as gb
    return gb


# ------------------------------------------------------------------ 5. workshop (open lean-to)

def build_workshop():
    gb = gb_mod()
    clear_scene()
    m = Model("Bld_Workshop", seed=21)
    rng = m.rng
    bark = m.part("PineBark")
    timber = m.part("DarkTimber")
    planks = m.part("WeatheredPlanks")
    cabin = m.part("CabinPlanks")
    metal = m.part("MetalTool")
    x0, x1 = -2.1, 2.1
    yb, yf = 1.5, -1.5  # back (+Y) high, front (-Y) low, open
    back_h, front_h = 2.75, 2.15
    # posts: back tall, front shorter
    for x in (x0, 0.0, x1):
        bark.cylinder((x, yb, 0), (x, yb, back_h + 0.05), 0.1, 0.09, segments=8)
    for x in (x0, x1):
        bark.cylinder((x, yf, 0), (x, yf, front_h + 0.05), 0.1, 0.09, segments=8)
    # back wall planks (vertical boards) up to roof
    n = 20
    for i in range(n):
        x = x0 + (x1 - x0) * (i + 0.5) / n
        planks.box((x, yb + 0.1, back_h / 2), ((x1 - x0) / n - 0.012, 0.04, back_h + rng.uniform(-0.03, 0.03)), uv_rot=D(90))
    # side walls half height at back half only (open front)
    for sx in (-1, 1):
        yy = yb
        z = 0.0
        k = 0
        while z < 1.3:
            h = 0.2
            timber.box((sx * (x1 + 0.1), (yb + 0.1) / 2 + 0.0, z + h / 2), (0.04, yb - 0.1, h - 0.012))
            z += h
            k += 1
    # beams
    timber.box((0, yb, back_h - 0.05), (x1 - x0 + 0.3, 0.12, 0.14))
    timber.box((0, yf, front_h - 0.05), (x1 - x0 + 0.3, 0.12, 0.14))
    for sx in (-1, 1):
        L = math.hypot(yb - yf, back_h - front_h)
        ang = math.atan2(back_h - front_h, yb - yf)
        timber.box((sx * x1, (yb + yf) / 2, (back_h + front_h) / 2 - 0.06), (0.1, L, 0.12), rot=(ang, 0, 0))
    gb.shed_roof(m, x0 - 0.05, x1 + 0.05, yb + 0.25, yf - 0.3, front_h + 0.02, back_h + 0.12, rng, overhang=0.2, snow_depth=0.07)
    # workbench against back wall
    bx0, bx1 = -1.8, 0.9
    by = yb - 0.45
    top_z = 0.9
    for x in (bx0 + 0.1, bx1 - 0.1):
        for y in (by - 0.28, by + 0.28):
            timber.box((x, y, top_z / 2), (0.08, 0.08, top_z), uv_rot=D(90))
    for i in range(3):
        cabin.box(((bx0 + bx1) / 2, by - 0.3 + i * 0.3, top_z + 0.025), (bx1 - bx0, 0.29, 0.05))
    timber.box(((bx0 + bx1) / 2, by + 0.3, 0.3), (bx1 - bx0 - 0.2, 0.04, 0.12))
    # shelf above bench with jars (small cylinders)
    cabin.box(((bx0 + bx1) / 2, yb - 0.02, 1.75), (bx1 - bx0, 0.26, 0.04))
    for i in range(5):
        m.part("RustMetal").cylinder((bx0 + 0.3 + i * 0.45, yb - 0.02, 1.77), (bx0 + 0.3 + i * 0.45, yb - 0.02, 1.95), 0.06, segments=8)
    # tools on back wall: saw, axe
    metal.box((-1.3, yb - 0.0, 1.35), (0.55, 0.015, 0.12), rot=(0, D(-8), 0))
    timber.box((-1.62, yb - 0.01, 1.38), (0.14, 0.03, 0.05))
    # axe: handle + head hanging
    bark.cylinder((0.2, yb - 0.02, 1.2), (0.35, yb - 0.02, 1.62), 0.018, segments=6)
    metal.box((0.37, yb - 0.02, 1.64), (0.16, 0.03, 0.1))
    # chopping block with axe
    cx, cy = 1.35, -0.35
    bark.cylinder((cx, cy, 0), (cx, cy, 0.55), 0.32, 0.3, segments=12)
    bark.cylinder((cx, cy, 0.55), (cx, cy, 0.57), 0.28, segments=12)
    bark.cylinder((cx + 0.02, cy, 0.56), (cx - 0.05, cy + 0.02, 1.12), 0.02, 0.017, segments=6)
    metal.box((cx - 0.06, cy + 0.02, 1.1), (0.07, 0.16, 0.14))
    # firewood pieces beside block
    for i in range(4):
        bark.cylinder((cx + 0.45, cy - 0.3 + i * 0.18, 0.08), (cx + 0.95, cy - 0.3 + i * 0.18, 0.08), 0.07, segments=7)
    return m.finish()


# ------------------------------------------------------------------ 9. root cellar

def build_root_cellar():
    clear_scene()
    m = Model("Bld_RootCellar", seed=31)
    rng = m.rng
    earth = m.part("EarthBerm")
    snow = m.part("SnowRoof")
    stone = m.part("Stone")
    planks = m.part("WeatheredPlanks")
    timber = m.part("DarkTimber")
    metal = m.part("RustMetal")
    # mound: elongated dome, front face cut flat at y = -1.2
    rx, ry, H = 2.3, 2.0, 1.55
    front = -1.15

    def dome(x, y):
        d = (x / rx) ** 2 + (y / ry) ** 2
        z = H * max(0.0, 1 - d) ** 0.7
        z += 0.05 * math.sin(x * 3.1) * math.cos(y * 2.3)
        return max(z, 0.0)

    # earth mound as heightfield, but only behind the front face: build grid from y=front to back
    earth.heightfield(-rx - 0.3, rx + 0.3, front, ry + 0.3, 26, 18,
                      lambda x, y: max(dome(x, y), 0.003))
    # snow blanket on top of mound (slightly above), only where mound is high
    def snowf(x, y):
        z = dome(x, y)
        return z + 0.06 if z > 0.35 else z + 0.001
    snow.heightfield(-rx - 0.2, rx + 0.2, front + 0.05, ry + 0.2, 26, 18, snowf)
    # stone face wall at the front
    fw = 1.35
    z = 0.0
    row = 0
    while z < 1.45:
        x = -fw
        while x < fw:
            w = rng.uniform(0.3, 0.46)
            if abs(x + w / 2) < 0.5 and z < 1.3:
                x += w
                continue
            stone.rock((x + w / 2, front - 0.08, z + 0.12), (w * 1.05, 0.3, 0.25), rng, rough=0.15)
            x += w
        # sides of door opening get stones too
        for sx in (-1, 1):
            stone.rock((sx * 0.62, front - 0.08, z + 0.12), (0.26, 0.3, 0.25), rng, rough=0.15)
        z += 0.23
        row += 1
    stone.box((0, front - 0.1, 1.42), (1.25, 0.36, 0.16))  # lintel
    # dark doorway recess and plank door
    m.part("DarkInside").box((0, front + 0.05, 0.66), (0.95, 0.05, 1.32))
    gb_mod().plank_door(planks, timber, (0, front - 0.2, 0.0), 0.86, 1.3, "y", -1, rng, n=5)
    # vent pipe on top of mound
    metal.cylinder((0.5, 0.5, H - 0.25), (0.5, 0.5, H + 0.75), 0.07, segments=10)
    metal.cylinder((0.5, 0.5, H + 0.75), (0.5, 0.25, H + 0.75), 0.07, segments=10)
    metal.cylinder((0.5, 0.25, H + 0.75), (0.5, 0.25, H + 0.66), 0.085, 0.085, segments=10)
    return m.finish()


# ------------------------------------------------------------------ 6. garden plot

def _garden_leaf(part, x, y, z, angle, length, height, width):
    """A tapered leaf with a raised midrib; the tip droops slightly outward."""
    ca, sa = math.cos(angle), math.sin(angle)
    verts = []
    # distance along the leaf, upward profile, half-width
    profile = [(0.00, 0.00, 0.00), (0.22, 0.48, 0.62), (0.48, 0.86, 1.00),
               (0.75, 1.00, 0.66), (1.00, 0.82, 0.00)]
    for t, up, w in profile:
        for side in (-1, 0, 1):
            d = length * t
            lateral = side * width * w
            zz = z + height * up - abs(side) * width * w * 0.32
            verts.append(Vector((x + ca * d - sa * lateral, y + sa * d + ca * lateral, zz)))
    faces = []
    for i in range(len(profile) - 1):
        for j in range(2):
            a = i * 3 + j
            # Use separate triangles so tapered ends can be collapsed cleanly later.
            faces.append((a, a + 3, a + 4))
            faces.append((a, a + 4, a + 1))
    clean = []
    for f in faces:
        p0, p1, p2 = (verts[k] for k in f)
        if (p1 - p0).cross(p2 - p0).length > 1e-7:
            clean.append(f)
    part.add_mesh(verts, clean, smooth=False, recalc=False)


def build_garden(summer):
    clear_scene()
    name = "Bld_GardenPlot_Summer" if summer else "Bld_GardenPlot_Winter"
    m = Model(name, seed=41)
    rng = m.rng
    logs = m.part("PineBark")
    soil = m.part("Soil")
    beds = [(-1.15, 0.0), (1.15, 0.0)]
    bw, bl = 1.7, 3.2  # bed width (x), length (y)
    bh = 0.32
    for (cx, cy) in beds:
        for sx in (-1, 1):
            logs.log((cx + sx * bw / 2, cy - bl / 2 - 0.1, 0.1), (cx + sx * bw / 2, cy + bl / 2 + 0.1, 0.1), 0.1, 8, rng)
            logs.log((cx + sx * bw / 2, cy - bl / 2 - 0.1, 0.27), (cx + sx * bw / 2, cy + bl / 2 + 0.1, 0.27), 0.09, 8, rng)
        for sy in (-1, 1):
            logs.log((cx - bw / 2 - 0.1, cy + sy * bl / 2, 0.1), (cx + bw / 2 + 0.1, cy + sy * bl / 2, 0.1), 0.1, 8, rng)
            logs.log((cx - bw / 2 - 0.1, cy + sy * bl / 2, 0.27), (cx + bw / 2 + 0.1, cy + sy * bl / 2, 0.27), 0.09, 8, rng)
        # corner stakes
        for sx in (-1, 1):
            for sy in (-1, 1):
                logs.cylinder((cx + sx * (bw / 2 + 0.06), cy + sy * (bl / 2 + 0.06), 0), (cx + sx * (bw / 2 + 0.06), cy + sy * (bl / 2 + 0.06), 0.5), 0.045, segments=6)
        rows = 4
        if summer:
            soil.box((cx, cy, bh / 2 - 0.02), (bw - 0.15, bl - 0.15, bh - 0.02))
            plants = m.part("LeafyPlants")
            for r in range(rows):
                x = cx - bw / 2 + 0.3 + r * (bw - 0.6) / (rows - 1)
                soil.box((x, cy, bh - 0.0), (0.22, bl - 0.3, 0.08))
                k = 0
                y = cy - bl / 2 + 0.3
                while y < cy + bl / 2 - 0.25:
                    h = rng.uniform(0.22, 0.36)
                    rr = rng.uniform(0.13, 0.19)
                    # Low-poly rosette of curved, folded leaves.
                    phase = rng.uniform(0, 2 * math.pi)
                    px = x + rng.uniform(-0.035, 0.035)
                    py = y + rng.uniform(-0.035, 0.035)
                    base_z = bh + 0.025
                    kind = (r + k + (1 if cx > 0 else 0)) % 3
                    if kind == 1:
                        h *= 1.55       # taller onion / kale-like plants
                        rr *= 0.85
                    elif kind == 2:
                        h = max(0.12, h * 0.62)  # young seedlings
                        rr *= 0.8
                    count = rng.randint(5, 7)
                    for j in range(count):
                        a = phase + 2 * math.pi * j / count + rng.uniform(-0.18, 0.18)
                        layer = j % 2
                        leaf_h = h * (0.72 if layer == 0 else 1.0) * rng.uniform(0.85, 1.12)
                        length = rr * (1.25 if layer == 0 else 0.85) * rng.uniform(0.85, 1.1)
                        width = rr * (0.30 if kind == 1 else rng.uniform(0.48, 0.68))
                        tone = rng.random()
                        part = m.part("LeafyDark" if tone < 0.28 else ("LeafyLight" if tone > 0.78 else "LeafyPlants"))
                        _garden_leaf(part, px, py, base_z, a, length, leaf_h, width)
                    y += rng.uniform(0.32, 0.42)
                    k += 1
        else:
            snow = m.part("SnowRoof")
            soil.box((cx, cy, bh / 2 - 0.04), (bw - 0.15, bl - 0.15, bh - 0.06))
            snow.heightfield(cx - bw / 2 + 0.08, cx + bw / 2 - 0.08, cy - bl / 2 + 0.08, cy + bl / 2 - 0.08, 8, 14,
                             lambda x, y: bh + 0.06 + 0.04 * math.sin(x * 4.0 + cx) * math.cos(y * 2.5))
            # a few dead stakes / bean poles poking through snow
            for i in range(3):
                logs.cylinder((cx - 0.4 + i * 0.4, cy + 0.9 - i * 0.8, bh), (cx - 0.38 + i * 0.4, cy + 0.92 - i * 0.8, bh + 0.9), 0.018, segments=5)
    return m.finish()


# ------------------------------------------------------------------ 7. trap line

def build_trap_line():
    clear_scene()
    m = Model("Bld_TrapLine", seed=51)
    rng = m.rng
    bark = m.part("PineBark")
    rope = m.part("Rope")
    timber = m.part("DarkTimber")
    planks = m.part("WeatheredPlanks")
    cloth = m.part("MarkerCloth")
    posts = [(-2.65, 0.25), (-0.9, 0.05), (0.9, 0.25), (2.65, 0.05)]
    heights = [1.65, 1.45, 1.50, 1.70]

    for i, (x, y) in enumerate(posts):
        h = heights[i]
        topx = x + 0.03
        bark.cylinder((x, y, -0.08), (topx, y, h), 0.125, 0.095, segments=9)
        # Pale cut top and a few supporting stones.
        timber.cylinder((topx, y, h - 0.015), (topx, y, h + 0.025), 0.098, 0.075, segments=9)
        for j in range(3):
            a = j * 2.1 + i
            m.part("Stone").rock((x + 0.20 * math.cos(a), y + 0.18 * math.sin(a), 0.035),
                                 (0.25, 0.20, 0.15), rng, rough=0.2)
        # Cross arm keeps each marker cloth stretched out and visible.
        arm_dir = -1 if i == 3 else 1
        arm_z = h - 0.10
        bark.cylinder((x - arm_dir * 0.16, y, arm_z), (x + arm_dir * 0.68, y, arm_z + 0.03), 0.035, 0.028, segments=6)
        for k in range(3):
            rope.cylinder((x, y, arm_z - 0.09 + k * 0.045), (x, y, arm_z - 0.065 + k * 0.045), 0.125, segments=9)
        # A faded red cloth flag with a split, waving end.
        verts = []
        nu, nv = 6, 3
        for u_i in range(nu + 1):
            u = u_i / nu
            for v_i in range(nv + 1):
                v = v_i / nv
                fx = x + arm_dir * (0.12 + 0.56 * u)
                fy = y - 0.035 + 0.075 * math.sin(u * math.pi * 1.6 + i) * u
                fz = arm_z - 0.02 - v * (0.34 - 0.07 * u) - 0.04 * u
                if u_i == nu and v_i in (1, 2):
                    fx -= arm_dir * 0.10
                verts.append(Vector((fx, fy, fz)))
        faces = []
        for u_i in range(nu):
            for v_i in range(nv):
                a = u_i * (nv + 1) + v_i
                b = a + nv + 1
                faces.append((a, b, b + 1, a + 1))
        cloth.add_mesh(verts, faces, smooth=True)

    # Thicker lines strung between the posts, with small hanging cloth ties.
    for i in range(len(posts) - 1):
        (x0, y0), (x1, y1) = posts[i], posts[i + 1]
        rope.sag_rope((x0, y0, 1.12), (x1, y1, 1.12), 0.12, radius=0.022, steps=10, segments=5)
        rope.sag_rope((x0, y0, 0.62), (x1, y1, 0.62), 0.08, radius=0.016, steps=10, segments=5)
        mx, my = (x0 + x1) / 2, (y0 + y1) / 2
        cloth.add_mesh(
            [Vector((mx - 0.07, my - 0.02, 1.01)), Vector((mx + 0.07, my - 0.02, 1.01)),
             Vector((mx + 0.10, my - 0.06, 0.73)), Vector((mx + 0.01, my - 0.07, 0.78)),
             Vector((mx - 0.05, my - 0.06, 0.70))],
            [(0, 2, 1), (0, 3, 2), (0, 4, 3)], recalc=False)

    def snare(sx, sy):
        # Upright rope snare held by a bent branch, facing the front (-Y).
        bark.cylinder((sx - 0.34, sy, -0.05), (sx - 0.34, sy, 0.72), 0.055, 0.045, segments=7)
        bark.cylinder((sx + 0.34, sy, -0.05), (sx + 0.34, sy, 0.72), 0.055, 0.045, segments=7)
        bark.tube_path([(sx - 0.34, sy, 0.68), (sx - 0.18, sy, 0.82), (sx, sy, 0.87),
                        (sx + 0.18, sy, 0.82), (sx + 0.34, sy, 0.68)], 0.038, 6)
        pts = []
        for k in range(21):
            a = 2 * math.pi * k / 20
            pts.append((sx + 0.25 * math.cos(a), sy - 0.025, 0.43 + 0.28 * math.sin(a)))
        m.part("WeatheredPlanks").tube_path(pts, 0.033, 6)
        rope.tube_path([(sx, sy - 0.025, 0.71), (sx, sy, 0.86), (sx + 0.05, sy + 0.25, 1.02)], 0.020, 5)
        # Low guide sticks funneling toward the loop.
        for side in (-1, 1):
            timber.log((sx + side * 0.32, sy + 0.04, 0.06), (sx + side * 0.52, sy - 0.38, 0.05), 0.045, 6, rng)

    def box_trap(bx, by):
        # Open slatted crate trap, raised at the front so the dark entrance reads clearly.
        L, W, H = 1.15, 0.70, 0.58
        timber.box((bx, by, 0.035), (L, W, 0.07))
        for sx in (-1, 1):
            for sy in (-1, 1):
                timber.box((bx + sx * (L / 2 - 0.04), by + sy * (W / 2 - 0.04), H / 2), (0.085, 0.085, H))
        # The entrance faces -Y. Side walls are slats; the back is solid.
        for sx in (-1, 1):
            for k in range(3):
                planks.box((bx + sx * (L / 2 - 0.04), by, 0.14 + k * 0.17), (0.045, W, 0.105))
        planks.box((bx, by + W / 2 - 0.04, H / 2), (L - 0.08, 0.045, H))
        m.part("DarkInside").box((bx, by + W / 2 - 0.07, H / 2), (L - 0.16, 0.015, H - 0.12))
        for k in range(4):
            yy = by - W / 2 + (k + 0.5) * W / 4
            planks.box((bx, yy, H + 0.025), (L + 0.06, W / 4 - 0.025, 0.05))
        # Raised drop door above the entrance.
        for sx in (-1, 1):
            timber.box((bx + sx * (L / 2 - 0.04), by - W / 2 - 0.015, 0.47), (0.065, 0.065, 0.94))
        planks.box((bx, by - W / 2 - 0.055, 0.75), (L - 0.04, 0.045, 0.34))
        timber.box((bx, by - W / 2 - 0.08, 0.75), (L - 0.04, 0.025, 0.045))
        rope.tube_path([(bx, by - W / 2 - 0.055, 0.92), (bx, by - W / 2, 1.02),
                        (bx, by + 0.05, 0.70)], 0.016, 5)
        # Trigger stick and treadle inside.
        bark.cylinder((bx - 0.25, by - 0.12, 0.09), (bx + 0.25, by + 0.10, 0.12), 0.025, segments=5)

    snare(-2.05, -0.30)
    box_trap(-0.30, -0.65)
    snare(1.25, -0.38)
    snare(2.25, -0.32)
    return m.finish()


# ------------------------------------------------------------------ 8. shade canopy

def _planar_uv(part, faces, x0, x1, y0, y1):
    for f in faces:
        for lp in f.loops:
            co = lp.vert.co
            lp[part.uv].uv = ((co.x - x0) / (x1 - x0), (co.y - y0) / (y1 - y0))


def build_shade_canopy():
    clear_scene()
    m = Model("Bld_ShadeCanopy", seed=61)
    bark = m.part("PineBark")
    canvas = m.part("WeatheredCanopy")
    rope = m.part("Rope")
    timber = m.part("DarkTimber")
    x0, x1 = -1.9, 1.9
    y0, y1 = -1.5, 1.5
    cx0, cx1 = x0 - 0.15, x1 + 0.15
    cy0, cy1 = y0 - 0.15, y1 + 0.15
    hi, lo = 2.62, 2.22
    corners = [(x0, y0, lo), (x1, y0, lo - 0.08), (x1, y1, hi), (x0, y1, hi - 0.05)]
    for (x, y, h) in corners:
        bark.cylinder((x, y, -0.05), (x, y, h + 0.10), 0.070, 0.058, segments=8)

    def surface(u, v):
        # Slightly inset the middle of each edge, as tensioned cloth pulls inward.
        x = cx0 + (cx1 - cx0) * u
        y = cy0 + (cy1 - cy0) * v
        x += (0.5 - u) * 0.22 * math.sin(math.pi * v)
        y += (0.5 - v) * 0.18 * math.sin(math.pi * u)
        base = (corners[0][2] * (1 - u) * (1 - v) + corners[1][2] * u * (1 - v)
                + corners[2][2] * u * v + corners[3][2] * (1 - u) * v)
        su, sv = math.sin(math.pi * u), math.sin(math.pi * v)
        sag = 0.40 * su ** 0.85 + 0.30 * sv ** 0.85
        sag *= 0.55 + 0.45 * max(su, sv)
        # Pull the corner values back to zero.
        corner_weight = (1 - (2 * u - 1) ** 2) + (1 - (2 * v - 1) ** 2)
        sag = (0.32 * su ** 1.1 + 0.26 * sv ** 1.1
               + 0.20 * (su * sv) ** 1.2)
        folds = 0.045 * math.sin(u * math.pi * 10 + v * 2.0) * su * sv
        folds += 0.035 * math.sin((u + v) * math.pi * 6) * su * sv
        return Vector((x, y, base - sag + folds + 0.045))

    nx, ny = 24, 20
    verts = [surface(i / nx, j / ny) for j in range(ny + 1) for i in range(nx + 1)]
    faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    top = canvas.add_mesh(verts, faces, smooth=True, recalc=False)
    bottom = canvas.add_mesh([v - Vector((0, 0, 0.018)) for v in verts],
                             [tuple(reversed(f)) for f in faces], smooth=True, recalc=False)
    _planar_uv(canvas, top + bottom, cx0, cx1, cy0, cy1)

    # Loose, uneven hanging hem.
    def hem(edge):
        hv = []
        for i, v in enumerate(edge):
            t = i / (len(edge) - 1)
            drop = 0.13 + 0.10 * math.sin(math.pi * t) + 0.025 * math.sin(t * math.pi * 9)
            hv.extend([v.copy(), v + Vector((0, 0, -drop))])
        hf = []
        for i in range(len(edge) - 1):
            a = 2 * i
            hf.append((a, a + 2, a + 3, a + 1))
        made = canvas.add_mesh(hv, hf, smooth=False, recalc=False)
        _planar_uv(canvas, made, cx0, cx1, cy0, cy1)
    row = nx + 1
    hem([verts[i] for i in range(row)])
    hem(list(reversed([verts[ny * row + i] for i in range(row)])))
    hem(list(reversed([verts[j * row] for j in range(ny + 1)])))
    hem([verts[j * row + nx] for j in range(ny + 1)])

    # Ties around each post and guy ropes to ground stakes.
    for idx, (x, y, h) in enumerate(corners):
        sx = 1 if x > 0 else -1
        sy = 1 if y > 0 else -1
        ci = [0, nx, len(verts) - 1, ny * row][idx]
        c = verts[ci]
        rope.tube_path([tuple(c), (x, y, h + 0.02)], 0.018, 5)
        for k in range(2):
            rope.cylinder((x, y, h - 0.04 + k * 0.045), (x, y, h - 0.015 + k * 0.045), 0.076, segments=8)
        gx, gy = x + sx * 1.0, y + sy * 0.9
        rope.sag_rope((x, y, h + 0.05), (gx, gy, 0.12), 0.035, radius=0.012, steps=6, segments=4)
        timber.cylinder((gx, gy, 0.28), (gx - sx * 0.08, gy - sy * 0.08, -0.05), 0.03, 0.02, segments=6)

    gb_mod().barrel(m, (1.0, 0.7, 0.0), 0.34, 0.9, lid=True)
    return m.finish()


# ------------------------------------------------------------------ 3. fishing weir

def build_fishing_weir():
    clear_scene()
    m = Model("Bld_FishingWeir", seed=71)
    rng = m.rng
    bark = m.part("PineBark")
    pebbles = m.part("RiverPebbles")
    water = m.part("StreamWater")
    snow = m.part("SnowRoof")
    earth = m.part("EarthBerm")
    stone = m.part("Stone")
    ice = m.part("StreamIce")

    half_len = 4.15
    water_z = 0.105

    def center(x):
        return 0.38 * math.sin(x * 0.62 + 0.25) - 0.38 * math.sin(0.25)

    def width(x):
        return 0.98 + 0.13 * math.sin(x * 1.15 + 0.8) + 0.07 * math.cos(x * 2.3)

    def smooth(t):
        t = max(0.0, min(1.0, t))
        return t * t * (3 - 2 * t)

    def strip(part, xs, rows, point, smooth_shade=True):
        verts = []
        for x in xs:
            for j in range(rows + 1):
                verts.append(Vector(point(x, j / rows)))
        faces = []
        for i in range(len(xs) - 1):
            for j in range(rows):
                a = i * (rows + 1) + j
                b = a + rows + 1
                faces.append((a, b, b + 1, a + 1))
        made = part.add_mesh(verts, faces, smooth=smooth_shade, recalc=False)
        # Keep every ground surface facing upward regardless of the cross-section direction.
        for f in made:
            f.normal_update()
            if f.normal.z < 0:
                f.normal_flip()
        return made

    xs = [-half_len + 2 * half_len * i / 48 for i in range(49)]

    # Continuous winding channel. The ends run underneath snow and shelf ice,
    # suggesting that the stream continues beyond the fishing spot.
    strip(pebbles, xs, 8, lambda x, t: (
        x, center(x) + (2 * t - 1) * (width(x) + 0.30), 0.045 - 0.30 * smooth((abs(x) - 3.15) / 0.65)))

    def water_point(x, t):
        y = center(x) + (2 * t - 1) * (width(x) + 0.10)
        z = water_z + 0.006 * math.sin(x * 3.1 + t * 4.0) * math.sin(math.pi * t)
        return (x, y, z - 0.40 * smooth((abs(x) - 3.05) / 0.70))
    wm = strip(water, xs, 8, water_point)
    for f in wm:
        for lp in f.loops:
            co = lp.vert.co
            lp[water.uv].uv = (co.x / 3.0, (co.y - center(co.x)) / 2.0 + 0.5)

    def end_fade(x):
        return 1.0 - smooth((abs(x) - 3.35) / 0.80)

    # Earth banks rise directly from the water; snow blankets their outer slopes.
    for side in (-1, 1):
        def bank_inner(x):
            return width(x) - 0.04 + 0.06 * math.sin(x * 2.7 + side * 1.7)

        def earth_point(x, t, side=side):
            outer = 0.55 + 0.10 * math.sin(x * 1.8 + side)
            off = bank_inner(x) + outer * t
            crest = 0.27 + 0.045 * math.sin(x * 1.4 + side * 2.0)
            z = (water_z - 0.025) + (crest - water_z + 0.025) * smooth(t / 0.65)
            if t > 0.65:
                z = crest - 0.03 * (t - 0.65) / 0.35
            z = -0.04 + (z + 0.04) * end_fade(x)
            return (x, center(x) + side * off, z)
        strip(earth, xs, 5, earth_point)

        def snow_point(x, t, side=side):
            start = bank_inner(x) + 0.25 + 0.10 * math.sin(x * 2.1 + side * 0.9) + 0.06 * math.sin(x * 4.3)
            extent = 0.80 + 0.16 * math.sin(x * 1.3 + side) 
            off = start + extent * t
            crest = 0.30 + 0.045 * math.sin(x * 1.4 + side * 2.0)
            if t < 0.22:
                z = crest - 0.06 + 0.10 * smooth(t / 0.22)
            else:
                z = -0.05 + (crest + 0.09) * (1 - smooth((t - 0.22) / 0.78))
            z += 0.018 * math.sin(x * 2.4 + t * 5 + side) * math.sin(math.pi * t)
            # At both ends the snow spreads across the channel.
            spread = smooth((abs(x) - 2.85) / 1.05)
            central = center(x)
            target_off = 0.0 if side > 0 else 0.0
            off = off * (1 - spread) + (t * (width(x) + extent) ) * spread
            cap_z = 0.30 - 0.35 * smooth((t - 0.55) / 0.45)
            z = z * (1 - spread) + cap_z * spread
            fade = end_fade(x)
            # Sink the banks only after the end drifts have covered the channel.
            boundary = smooth((half_len - abs(x)) / 0.55)
            z = -0.08 + (z + 0.08) * boundary
            yy = central + side * off
            return (x, yy, z)
        strip(snow, xs, 10, snow_point)

    # Irregular ice shelves at the ends, where open water meets the snow.
    for side in (-1, 1):
        for j in range(7):
            t = -0.85 + 1.70 * j / 6
            x = side * (2.85 + rng.uniform(-0.18, 0.25) + 0.15 * abs(t))
            y = center(x) + t * width(x)
            n = rng.randint(5, 7)
            rx, ry = rng.uniform(0.28, 0.48), rng.uniform(0.22, 0.38)
            verts = [Vector((x, y, water_z + 0.025))]
            for k in range(n):
                a = 2 * math.pi * k / n
                q = rng.uniform(0.78, 1.15)
                verts.append(Vector((x + math.cos(a) * rx * q, y + math.sin(a) * ry * q, water_z + 0.018)))
            ice.add_mesh(verts, [(0, 1 + k, 1 + (k + 1) % n) for k in range(n)], recalc=False)

    # Rounded snow drifts cover both ends of the visible stream.
    for side in (-1, 1):
        ex = side * 3.55
        ey = center(ex)
        rings, segs = 7, 32
        verts = [Vector((ex, ey, 0.30))]
        for ring in range(1, rings + 1):
            t = ring / rings
            for k in range(segs):
                a = 2 * math.pi * k / segs
                wobble = 1 + 0.10 * math.sin(3 * a + side) + 0.06 * math.cos(5 * a + 0.7)
                x = ex + math.cos(a) * 0.72 * t * wobble
                y = ey + math.sin(a) * 1.85 * t * wobble
                z = 0.30 - 0.38 * smooth((t - 0.35) / 0.65)
                verts.append(Vector((x, y, z)))
        faces = []
        for k in range(segs):
            faces.append((0, 1 + k, 1 + (k + 1) % segs))
        for ring in range(1, rings):
            a0 = 1 + (ring - 1) * segs
            b0 = 1 + ring * segs
            for k in range(segs):
                k1 = (k + 1) % segs
                faces.append((a0 + k, b0 + k, b0 + k1, a0 + k1))
        snow.add_mesh(verts, faces, smooth=True, recalc=False)

    # Rocks along the banks and a few current-breaking stones in the water.
    for side in (-1, 1):
        x = -3.35
        while x < 3.35:
            off = width(x) + rng.uniform(-0.08, 0.30)
            y = center(x) + side * off
            sz = rng.uniform(0.20, 0.48)
            part = stone if rng.random() < 0.65 else pebbles
            part.rock((x, y, rng.uniform(0.08, 0.15)), (sz * 1.3, sz, sz * 0.75), rng,
                      rough=0.22, rot_z=rng.uniform(0, math.pi))
            if rng.random() < 0.28:
                snow.rock((x, y, 0.12 + sz * 0.27), (sz * 0.9, sz * 0.7, 0.08), rng, rough=0.15)
            x += rng.uniform(0.32, 0.65)

        # Dry reeds on the far bank.
        x = -2.8 + (0.4 if side > 0 else 1.3)
        while x < 3.0:
            if side > 0 or rng.random() < 0.35:
                cy = center(x) + side * (width(x) + 0.42)
                for k in range(rng.randint(4, 7)):
                    rx = x + rng.uniform(-0.14, 0.14)
                    ry = cy + rng.uniform(-0.12, 0.12)
                    h = rng.uniform(0.38, 0.78)
                    tip = (rx + rng.uniform(-0.12, 0.12), ry + rng.uniform(-0.12, 0.12), 0.22 + h)
                    m.part("ReedThatch").cylinder((rx, ry, 0.18), tip, 0.018, 0.005, segments=4)
                    if k % 3 == 0:
                        m.part("DarkLeather").cylinder((tip[0], tip[1], tip[2] - 0.16),
                                                       (tip[0], tip[1], tip[2] - 0.03), 0.028, 0.024, segments=5)
            x += rng.uniform(0.85, 1.35)

    def ripple(cx, cy, rx, ry, start, end, thickness=0.025):
        verts = []
        n = 10
        for k in range(n + 1):
            t = k / n
            a = start + (end - start) * t
            w = thickness * math.sin(math.pi * t) + 0.003
            verts.append(Vector((cx + (rx - w) * math.cos(a), cy + (ry - w) * math.sin(a), water_z + 0.012)))
            verts.append(Vector((cx + (rx + w) * math.cos(a), cy + (ry + w) * math.sin(a), water_z + 0.012)))
        faces = [(2 * k, 2 * k + 2, 2 * k + 3, 2 * k + 1) for k in range(n)]
        made = m.part("StreamRipple").add_mesh(verts, faces, recalc=False)
        for f in made:
            f.normal_update()
            if f.normal.z < 0:
                f.normal_flip()

    for x, off, sz in [(-2.45, 0.35, 0.42), (-1.15, -0.30, 0.34), (2.25, 0.28, 0.46), (0.15, 0.48, 0.27)]:
        y = center(x) + off
        stone.rock((x, y, 0.08), (sz * 1.35, sz, sz * 0.85), rng, rough=0.2, rot_z=rng.uniform(0, 3))
        ripple(x, y, sz * 0.95, sz * 0.75, -1.1, 1.1)
        ripple(x + 0.10, y, sz * 1.45, sz * 1.05, -0.8, 0.8, 0.018)

    for i in range(16):
        x = rng.uniform(-2.7, 2.7)
        y = center(x) + rng.uniform(-0.65, 0.65) * width(x)
        ripple(x, y, rng.uniform(0.15, 0.32), rng.uniform(0.08, 0.16), 1.9, 4.2, 0.012)

    # V-shaped stake fence pointing downstream (+X), following the curve of the stream.
    apex = (1.20, center(1.20))
    arms = [[(-1.95, center(-1.95) - width(-1.95) - 0.18), apex],
            [(-1.95, center(-1.95) + width(-1.95) + 0.18), apex]]
    for (ax, ay), (bx, by) in arms:
        L = math.hypot(bx - ax, by - ay)
        n = int(L / 0.16)
        for i in range(n + 1):
            t = i / n
            x = ax + (bx - ax) * t
            y = ay + (by - ay) * t
            h = rng.uniform(0.78, 0.98)
            bark.cylinder((x, y, -0.10), (x + rng.uniform(-0.03, 0.03), y + rng.uniform(-0.03, 0.03), h),
                          0.035, 0.025, segments=6)
        for zz in (0.28, 0.55):
            bark.cylinder((ax, ay, zz), (bx, by, zz), 0.022, segments=5)
        for i in range(int(L / 0.4)):
            t = (i + 0.5) / int(L / 0.4)
            x = ax + (bx - ax) * t
            y = ay + (by - ay) * t
            pebbles.rock((x + 0.10, y + rng.uniform(-0.08, 0.08), 0.04), (0.25, 0.22, 0.18), rng, rough=0.2)

    # Woven fish basket lying along the current at the apex.
    basket_x = 1.48
    basket_y = center(basket_x)
    rope = m.part("Rope")
    rings = []
    length = 0.85
    for i in range(6):
        t = i / 5
        radius = 0.30 * (1 - t) + 0.12 * t
        x = basket_x + length * t
        ring = []
        for k in range(13):
            a = 2 * math.pi * k / 12
            ring.append((x, center(x) + (basket_y - center(basket_x)) + math.cos(a) * radius,
                         0.30 + math.sin(a) * radius * 0.85))
        rings.append(ring)
        rope.tube_path(ring, 0.018, 4)
    for k in range(0, 12, 2):
        bark.tube_path([rings[i][k] for i in range(6)], 0.016, 4)
    return m.finish()
