"""Generate the weathered canopy canvas and stream water textures inside Blender."""
import os
import bpy
import numpy as np


def _noise(rng, n, cells):
    grid = rng.random((cells, cells)).astype(np.float32)
    t = np.arange(n, dtype=np.float32) * cells / n
    i = np.floor(t).astype(int)
    f = t - i
    f = f * f * (3 - 2 * f)
    i1 = (i + 1) % cells
    a = grid[i[:, None], i[None, :]]
    b = grid[i[:, None], i1[None, :]]
    c = grid[i1[:, None], i[None, :]]
    d = grid[i1[:, None], i1[None, :]]
    fx = f[None, :]
    fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def _save(path, rgb):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    n = rgb.shape[0]
    img = bpy.data.images.new(os.path.basename(path), n, n, alpha=False)
    px = np.ones((n, n, 4), dtype=np.float32)
    px[:, :, :3] = np.clip(rgb, 0, 1)
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def make(kind, path, tex_src):
    n = 1024
    rng = np.random.default_rng(18 if kind == "WeatheredCanopy" else 29)
    v, u = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
    broad = _noise(rng, n, 4) * 0.55 + _noise(rng, n, 9) * 0.30 + _noise(rng, n, 23) * 0.15
    fine = _noise(rng, n, 128)

    if kind == "WeatheredCanopy":
        # Faded olive-green canvas sewn from alternating strips.
        strip = np.minimum((u * 5).astype(int), 4)
        palette = np.array([
            [0.36, 0.43, 0.36],
            [0.43, 0.47, 0.36],
            [0.32, 0.40, 0.36],
            [0.46, 0.45, 0.34],
            [0.35, 0.43, 0.37],
        ], dtype=np.float32)
        rgb = palette[strip].copy()
        linen = bpy.data.images.load(os.path.join(tex_src, "rough_linen", "rough_linen_diff_1k.jpg"))
        w, h = linen.size
        lp = np.empty(w * h * 4, dtype=np.float32)
        linen.pixels.foreach_get(lp)
        lp = lp.reshape(h, w, 4)
        ys = (np.arange(n) * 4 * h // n) % h
        xs = (np.arange(n) * 4 * w // n) % w
        lum = lp[ys[:, None], xs[None, :], :3].mean(axis=2)
        bpy.data.images.remove(linen)
        detail = np.clip(lum / max(float(lum.mean()), 0.01), 0.65, 1.35)
        rgb *= (0.72 + 0.28 * detail)[:, :, None]
        rgb *= (0.82 + 0.30 * broad)[:, :, None]

        # Seams and stitch marks between strips.
        for k in range(1, 5):
            d = np.abs(u - k / 5)
            seam = np.exp(-(d / 0.0035) ** 2)
            stitch = np.exp(-((d - 0.010) / 0.0018) ** 2) * ((v * 110).astype(int) % 2)
            rgb *= (1 - 0.48 * seam)[:, :, None]
            rgb += (stitch * 0.09)[:, :, None]

        # Sewn repair patches.
        patches = [
            (0.12, 0.20, 0.25, 0.36, [0.48, 0.32, 0.23]),
            (0.62, 0.57, 0.75, 0.75, [0.55, 0.50, 0.38]),
            (0.43, 0.10, 0.53, 0.22, [0.30, 0.36, 0.40]),
            (0.82, 0.30, 0.91, 0.43, [0.43, 0.31, 0.24]),
        ]
        for u0, v0, u1, v1, col in patches:
            inside = (u >= u0) & (u <= u1) & (v >= v0) & (v <= v1)
            edge = inside & ((u - u0 < 0.006) | (u1 - u < 0.006) | (v - v0 < 0.006) | (v1 - v < 0.006))
            rgb[inside] = np.array(col) * (0.78 + 0.22 * detail[inside])[:, None]
            rgb[edge] *= 0.55

        # Water stains, darker rings and grime along the edges.
        stains = [(0.30, 0.68, .10, .13), (0.52, 0.43, .13, .09), (0.86, 0.80, .09, .12),
                  (0.08, 0.55, .07, .10), (0.70, 0.20, .08, .11), (0.24, 0.88, .12, .07),
                  (0.57, 0.88, .08, .06), (0.40, 0.20, .05, .07)]
        warp = (_noise(rng, n, 14) - 0.5) * 0.65
        for cu, cv, ru, rv in stains:
            d = np.sqrt(((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2) + warp
            fill = np.clip((1.05 - d) / 0.25, 0, 1)
            ring = np.exp(-((d - 1.0) / 0.09) ** 2)
            amount = np.clip(0.30 * fill + 0.22 * ring, 0, 0.6) * (0.7 + 0.3 * fine)
            brown = np.array([0.22, 0.16, 0.10], dtype=np.float32)
            rgb = rgb * (1 - amount[:, :, None]) + brown * amount[:, :, None]
        edge_d = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))
        grime = np.clip(1 - edge_d / 0.07, 0, 1) * (0.25 + 0.25 * broad)
        rgb *= (1 - grime)[:, :, None]
        speckle = np.clip((fine - 0.72) * 0.7, 0, 0.2)
        rgb *= (1 - speckle)[:, :, None]
    else:
        # Muted brown-green stream water with soft current streaks running along U.
        base = np.array([0.13, 0.19, 0.17], dtype=np.float32)
        light = np.array([0.25, 0.31, 0.27], dtype=np.float32)
        rgb = base + (light - base) * broad[:, :, None]
        streak = np.sin(2 * np.pi * (v * 13 + 0.35 * np.sin(2 * np.pi * (u * 2 + v * 3)) + broad * 1.4))
        streak = np.clip((streak - 0.72) / 0.28, 0, 1) * np.clip(( _noise(rng, n, 7) - 0.25) * 1.5, 0, 1)
        rgb += streak[:, :, None] * np.array([0.13, 0.14, 0.13])
        rgb *= (0.92 + 0.12 * fine)[:, :, None]
    _save(path, rgb)
