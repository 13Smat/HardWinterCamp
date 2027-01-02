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
                    # leafy clump: two crossed cards + a small dome
                    for a in (0, 60, 120):
                        plants.box((x, y, bh + h / 2), (rr * 2, 0.012, h), rot=(0, 0, D(a)))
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
    posts = [(-2.6, 0.2), (-0.9, -0.3), (0.8, 0.25), (2.5, -0.15)]
    for i, (x, y) in enumerate(posts):
        h = rng.uniform(1.05, 1.3)
        bark.cylinder((x, y, 0), (x + 0.03, y, h), 0.05, 0.04, segments=7)
        # snare: small stake pair with a loop near ground beside post
        sx, sy = x + 0.35, y - 0.45
        bark.cylinder((sx, sy, 0), (sx, sy, 0.42), 0.022, segments=5)
        bark.cylinder((sx + 0.3, sy + 0.05, 0), (sx + 0.3, sy + 0.05, 0.42), 0.022, segments=5)
        # loop hanging between the small stakes
        pts = []
        for k in range(13):
            a = 2 * math.pi * k / 12
            pts.append((sx + 0.15 + 0.12 * math.cos(a), sy + 0.02, 0.2 + 0.13 * math.sin(a)))
        rope.tube_path(pts, 0.006, 4)
        rope.cylinder((sx + 0.15, sy, 0.33), (x, y, 0.75), 0.005, segments=4)
    # rope line strung between post tops
    for i in range(len(posts) - 1):
        (x0, y0), (x1, y1) = posts[i], posts[i + 1]
        rope.sag_rope((x0, y0, 1.0), (x1, y1, 1.0), 0.12, radius=0.009, steps=8, segments=4)
    # box trap
    bx, by = 0.0, 1.25
    L, W, Hh = 0.95, 0.42, 0.38
    for i in range(4):
        y = by - W / 2 + (i + 0.5) * W / 4
        planks.box((bx, y, 0.02), (L, W / 4 - 0.01, 0.035))
        planks.box((bx, y, Hh), (L, W / 4 - 0.01, 0.035))
    for sz, in ((0,),):
        pass
    for sy in (-1, 1):
        for i in range(3):
            planks.box((bx, by + sy * W / 2, 0.08 + i * 0.12), (L, 0.03, 0.1))
    # back closed, front open with raised drop door
    planks.box((bx + L / 2, by, Hh / 2), (0.03, W, Hh))
    planks.box((bx - L / 2 - 0.06, by, Hh + 0.2), (0.03, W - 0.02, Hh - 0.02), rot=(0, D(-12), 0))
    # trigger stick
    bark.cylinder((bx - 0.1, by, Hh + 0.02), (bx - L / 2 - 0.1, by, Hh + 0.38), 0.015, segments=5)
    timber.box((bx, by, Hh + 0.035), (0.3, 0.06, 0.02))
    return m.finish()


# ------------------------------------------------------------------ 8. shade canopy

def build_shade_canopy():
    clear_scene()
    m = Model("Bld_ShadeCanopy", seed=61)
    rng = m.rng
    bark = m.part("PineBark")
    canvas = m.part("CanvasTent")
    rope = m.part("Rope")
    timber = m.part("DarkTimber")
    x0, x1 = -1.9, 1.9
    y0, y1 = -1.5, 1.5
    hi, lo = 2.45, 2.05
    corners = [(x0, y0, lo), (x1, y0, lo), (x1, y1, hi), (x0, y1, hi)]
    for (x, y, h) in corners:
        bark.cylinder((x, y, 0), (x, y, h + 0.08), 0.065, 0.055, segments=8)
    # canvas: grid with sag
    nx, ny = 10, 8
    verts = []
    for j in range(ny + 1):
        for i in range(nx + 1):
            u = i / nx
            v = j / ny
            x = x0 - 0.15 + (x1 - x0 + 0.3) * u
            y = y0 - 0.15 + (y1 - y0 + 0.3) * v
            z = lo + (hi - lo) * v
            sag = 0.55 * math.sin(math.pi * u) * math.sin(math.pi * v)
            verts.append(Vector((x, y, z - sag + 0.06)))
    faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    canvas.add_mesh(verts, faces, smooth=True)
    # thickness: second layer slightly below
    canvas.add_mesh([v - Vector((0, 0, 0.015)) for v in verts], [tuple(reversed(f)) for f in faces], smooth=True)
    # hanging hem around the canvas edge so the sag reads from the side
    def hem(edge):
        hv = []
        for (x, y, z) in edge:
            hv.append(Vector((x, y, z)))
            hv.append(Vector((x, y, z - 0.16)))
        hf = []
        for i in range(len(edge) - 1):
            a = 2 * i
            hf.append((a, a + 2, a + 3, a + 1))
        canvas.add_mesh(hv, hf, smooth=False)
        canvas.add_mesh(hv, [tuple(reversed(f)) for f in hf], smooth=False)
    row = nx + 1
    hem([tuple(verts[i]) for i in range(row)])
    hem([tuple(verts[ny * row + i]) for i in range(row)])
    hem([tuple(verts[j * row]) for j in range(ny + 1)])
    hem([tuple(verts[j * row + nx]) for j in range(ny + 1)])
    # guy ropes and stakes
    for (x, y, h) in corners:
        sx = 1 if x > 0 else -1
        sy = 1 if y > 0 else -1
        gx, gy = x + sx * 1.0, y + sy * 0.9
        rope.tube_path([(x, y, h + 0.05), (gx, gy, 0.12)], 0.009, 4)
        timber.cylinder((gx, gy, 0.28), (gx - sx * 0.08, gy - sy * 0.08, -0.05), 0.03, 0.02, segments=6)
    # cistern barrel under canopy
    gb_mod().barrel(m, (1.0, 0.7, 0.0), 0.34, 0.9, lid=True)
    return m.finish()


# ------------------------------------------------------------------ 3. fishing weir

def build_fishing_weir():
    clear_scene()
    m = Model("Bld_FishingWeir", seed=71)
    rng = m.rng
    bark = m.part("PineBark")
    stone = m.part("RiverPebbles")
    water = m.part("StreamWater")
    snow = m.part("SnowRoof")
    # Stream along X. The bed is snow-covered ground with a shallow pebble channel,
    # so the model does not read as a rectangular tray sitting on the terrain.
    def bank_h(x, y):
        ay = abs(y)
        ex = max(0.0, 1.0 - (abs(x) / 3.4) ** 3)
        if ay < 0.95:
            z = 0.01
        else:
            t = min((ay - 0.95) / 0.9, 1.0)
            z = 0.01 + t * 0.26
        # fade banks down at the ends
        return 0.002 + (z - 0.002) * (0.35 + 0.65 * ex) + 0.012 * math.sin(x * 1.9 + y * 2.7) * ex
    snow.heightfield(-3.4, 3.4, -2.4, 2.4, 34, 24, bank_h)
    # pebble channel with uneven edges, so it does not read as a rectangle
    peb = m.part("RiverPebbles")
    nx, ny = 32, 6
    verts = []
    for i in range(nx + 1):
        x = -3.35 + 6.7 * i / nx
        lo = -1.02 + 0.10 * math.sin(x * 1.6) + 0.05 * math.sin(x * 3.7 + 1.0)
        hi = 1.02 + 0.10 * math.sin(x * 1.3 + 2.0) + 0.05 * math.cos(x * 4.1)
        for j in range(ny + 1):
            y = lo + (hi - lo) * j / ny
            verts.append(Vector((x, y, bank_h(x, y) + 0.014)))
    faces = []
    for i in range(nx):
        for j in range(ny):
            a = i * (ny + 1) + j
            b = (i + 1) * (ny + 1) + j
            faces.append((a, b, b + 1, a + 1))
    peb.add_mesh(verts, faces, smooth=True)
    # water, narrower than the pebble channel, tapering at the ends
    def water_mesh():
        nx = 24
        verts = []
        for i in range(nx + 1):
            x = -3.2 + 6.4 * i / nx
            taper = max(0.15, 1.0 - (abs(x) / 3.2) ** 6)
            hw = 0.82 * taper
            z = 0.055 + 0.005 * math.sin(x * 2.7)
            verts.append(Vector((x, -hw, z)))
            verts.append(Vector((x, hw, z)))
        faces = []
        for i in range(nx):
            a = 2 * i
            faces.append((a, a + 2, a + 3, a + 1))
        water.add_mesh(verts, faces, smooth=True)
    water_mesh()
    # V-shaped fence of stakes pointing downstream (+X apex)
    arms = [[(-2.2, -1.35), (1.2, 0.0)], [(-2.2, 1.35), (1.2, 0.0)]]
    for arm in arms:
        (ax, ay), (bx, by) = arm
        L = math.hypot(bx - ax, by - ay)
        n = int(L / 0.16)
        for i in range(n + 1):
            t = i / n
            x = ax + (bx - ax) * t
            y = ay + (by - ay) * t
            h = rng.uniform(0.75, 0.95)
            bark.cylinder((x, y, -0.15), (x + rng.uniform(-0.03, 0.03), y + rng.uniform(-0.03, 0.03), h), 0.035, 0.025, segments=6)
        # woven horizontal withes
        for zz in (0.2, 0.5):
            bark.cylinder((ax, ay, zz), (bx, by, zz), 0.022, segments=5)
        # stones piled at the base
        for i in range(int(L / 0.3)):
            t = (i + 0.5) / int(L / 0.3)
            x = ax + (bx - ax) * t
            y = ay + (by - ay) * t
            stone.rock((x + 0.12, y + rng.uniform(-0.1, 0.1), -0.04), (0.3, 0.26, 0.2), rng, rough=0.2)
    # basket trap at apex
    m.part("Rope").lathe([(0.22, 0), (0.26, 0.3), (0.12, 0.55)], segments=10, center=(1.45, 0, -0.05), cap_bottom=True)
    return m.finish()
