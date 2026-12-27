"""Бесшовные текстуры мастерской. blender -b --factory-startup --python Tools/Blender/make_textures.py -- <папка>"""
import bpy, sys, os
import numpy as np

SIZE = 1024
out = sys.argv[sys.argv.index("--") + 1]; os.makedirs(out, exist_ok=True)
rng = np.random.default_rng(7)
ys, xs = np.mgrid[0:SIZE, 0:SIZE] / SIZE


def save(name, rgb, alpha=None):
    a = np.ones((SIZE, SIZE, 4), np.float32); a[..., :3] = rgb if rgb.ndim == 3 else rgb[..., None]
    if alpha is not None: a[..., 3] = alpha
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=True); img.colorspace_settings.name = 'Non-Color'
    img.pixels.foreach_set(np.clip(a, 0, 1)[:, :].ravel()); img.filepath_raw = os.path.join(out, name + ".png"); img.file_format = 'PNG'; img.save()


def noise(freq, seed, stretch=1):
    """Периодический шум: случайная сетка со сглаженной интерполяцией."""
    r = np.random.default_rng(seed); fx, fy = freq, max(1, int(freq / stretch)); g = r.random((fy, fx))
    x, y = xs * fx, ys * fy; x0, y0 = x.astype(int), y.astype(int); tx, ty = x - x0, y - y0
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty); x1, y1 = (x0 + 1) % fx, (y0 + 1) % fy; x0 %= fx; y0 %= fy
    return (g[y0, x0] * (1 - tx) + g[y0, x1] * tx) * (1 - ty) + (g[y1, x0] * (1 - tx) + g[y1, x1] * tx) * ty


def fbm(freq, seed, octaves=4, stretch=1):
    return sum(noise(freq * 2 ** i, seed + i, stretch) * .5 ** i for i in range(octaves)) / sum(.5 ** i for i in range(octaves))


def cells(count, seed):
    """Периодические ячейки Вороного: расстояния до двух ближайших точек (зерно кожи)."""
    r = np.random.default_rng(seed); n = count; jitter = r.random((n, n, 2)) * .85
    gx, gy = xs * n, ys * n; cx, cy = gx.astype(int), gy.astype(int)
    f1 = np.full((SIZE, SIZE), 9.); f2 = f1.copy()
    for dy in range(-1, 2):
        for dx in range(-1, 2):
            jx, jy = cx + dx, cy + dy; p = jitter[jy % n, jx % n]
            d = np.hypot(jx + p[..., 0] - gx, jy + p[..., 1] - gy)
            f2 = np.where(d < f1, f1, np.minimum(f2, d)); f1 = np.minimum(f1, d)
    return f1, f2


def normal(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength; dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.stack([-dx, -dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return n * .5 + .5


# Кожа: мелкое зерно, редкие заломы, лёгкие пятна дубления. Цвет задаёт материал.
f1, f2 = cells(44, 1); g1, g2 = cells(90, 2)
grain = np.clip((f2 - f1) * 3, 0, 1) * .65 + np.clip((g2 - g1) * 3, 0, 1) * .35
crease = np.clip(1 - np.abs(fbm(5, 20, 3) - .5) * 26, 0, 1) * np.clip(fbm(3, 30, 2) * 2 - .8, 0, 1)
height = grain - crease * .5 + fbm(8, 40, 4) * .6
save("Leather_Normal", normal(height, 1.5))
save("Leather_Color", np.clip(.80 + (fbm(4, 50, 5) - .5) * .32 + (grain - .6) * .10 - crease * .10, 0, 1))
# Замша изнанки
fluff = fbm(64, 60, 4); save("Suede_Normal", normal(fluff, 5)); save("Suede_Color", np.clip(.78 + (fbm(6, 70, 6) - .5) * .5, 0, 1))
# Дерево: шесть досок
plank = (ys * 6).astype(int); tone = np.random.default_rng(3).random(6)[plank]
warp = fbm(3, 80, 3) * .06; rings = np.sin((ys * 6 % 1 + warp * 3 + noise(5, 90, 1) * .25) * 38 + tone * 40)
fibre = np.random.default_rng(5).random((SIZE, SIZE)); fibre = sum(np.roll(fibre, k, 1) for k in range(48)) / 48
fibre = (fibre - fibre.mean()) / fibre.std()
gap = np.clip(1 - np.abs((ys * 6 + .5) % 1 - .5) * 90, 0, 1)
v = .52 + rings * .045 + fibre * .035 + (tone - .5) * .16 - gap * .4
save("Wood_Color", np.clip(np.stack([v * 1.12, v * .74, v * .46], -1), 0, 1)); save("Wood_Normal", normal(rings * .25 + fibre * .2 - gap * 3, 1.0))
# Коврик для резки: сетка через 1/8 и толстая через 1/2
def lines(n, w): return np.clip(1 - np.minimum(np.abs((xs * n + .5) % 1 - .5), np.abs((ys * n + .5) % 1 - .5)) / n * SIZE / w, 0, 1)
m = lines(8, 1.6) * .28 + lines(2, 2.4) * .3; scr = fbm(90, 95, 2) * .05
save("Mat_Color", np.stack([.10 + scr + m * .6, .21 + scr + m * .7, .20 + scr + m * .66], -1))
# Клеймо: круг с рожками и зубастой улыбкой; альфа — вдавленность
cx, cy = xs * 2 - 1, ys * 2 - 1; r = np.hypot(cx, cy)
ring = np.abs(r - .86) < .055; face = np.abs(np.hypot(cx, cy + .06) - .50) < .05
eye = (np.hypot(cx - .19, cy - .06) < .075) | (np.hypot(cx + .19, cy - .06) < .045)
def horn(s): u = (cx * s - .30) / .17; w = (cy - .40) / .30; return (np.abs(u - w * .45) < (1 - w) * .55) & (w > 0) & (w < 1)
sm = (np.abs(cy + .24 - cx * cx * .55) < .042) & (np.abs(cx) < .33)
mark = (ring | face | eye | horn(1) | horn(-1) | sm).astype(float)
def blur(a, k):
    for ax in (0, 1): a = sum(np.roll(a, s, ax) for s in range(-k, k + 1)) / (2 * k + 1)
    return a
soft = blur(mark, 4); save("Stamp_Normal", normal(-blur(mark, 6), 9)); save("Stamp_Color", np.full((SIZE, SIZE, 3), [.16, .09, .05]), soft * .8)
print("textures ok")
