"""
Собирает монстрика и его выкройки.

Запуск:  blender --background --factory-startup --python Tools/Blender/build_monster.py -- <папка для FBX>

Каждая часть — две половины (Front и Back) с общим краем. Половина строится из силуэта: внутри него решается
уравнение Пуассона, степень решения даёт округлый «надутый» объём. Плоская выкройка — UV-развёртка половины
(минимальное растяжение), приведённая к настоящему размеру и совмещённая с силуэтом.
Единицы: 1 = 10 см. Blender: X — вправо, Z — вверх, лицо смотрит в -Y.

Свою модель можно сделать и руками: достаточно объектов «Часть_Front» / «Часть_Back» с совпадающим краем,
собранных под пустышкой «Часть»,
пустышки «Часть_JointTo_Основа» в месте, где часть пришита, и UV в тех же единицах. См. build_part().
"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt

SPACING = 0.085       # шаг сетки
MAX_STRETCH = 0.25    # предупреждать, если 95% рёбер искажены сильнее

# Силуэты: опорные точки против часовой стрелки, (x, z). mirror — достроить левую половину.
PARTS = {
    "Body": dict(mirror=True, front=0.57, back=0.46, at=(0, 0, 0), points=[
        (0, -0.80), (0.42, -0.79), (0.76, -0.55), (0.80, -0.12), (0.62, 0.34), (0.42, 0.66), (0, 0.76)]),
    "Head": dict(mirror=True, front=0.62, back=0.56, at=(0, -0.02, 1.30), joint=("Body", (0, 0, 0.64), 0), points=[
        (0, -0.70), (0.50, -0.68), (0.95, -0.38), (1.02, 0.05), (0.78, 0.48), (0.38, 0.66), (0, 0.68)]),
    "Arm": dict(front=0.27, back=0.25, twin=True, at=(0.80, 0, 0.12), joint=("Body", (0.66, 0, 0.24), 142), tilt=38, points=[
        (0, 0.20), (-0.21, 0.02), (-0.22, -0.40), (-0.31, -0.78), (-0.16, -1.06), (0.12, -1.06), (0.31, -0.80),
        (0.21, -0.40), (0.20, 0.02)]),
    "Leg": dict(front=0.33, back=0.26, twin=True, at=(0.42, -0.02, -0.70), joint=("Body", (0.38, 0, -0.62), 174), tilt=6, points=[
        (0, 0.22), (-0.28, 0.06), (-0.30, -0.36), (-0.36, -0.66), (-0.10, -0.80), (0.24, -0.80), (0.44, -0.62),
        (0.30, -0.30), (0.27, 0.06)]),
    "Horn": dict(front=0.19, back=0.18, twin=True, at=(0.60, 0, 1.80), joint=("Head", (0.56, 0, 1.72), 24), tilt=-24, points=[
        (0, -0.18), (0.22, -0.10), (0.26, 0.14), (0.22, 0.40), (0.05, 0.68), (-0.03, 0.62), (-0.08, 0.36), (-0.20, 0.12), (-0.21, -0.10)]),
}


def smooth_loop(points, spacing):
    """Замкнутый центростремительный Catmull-Rom, пересчитанный на равный шаг."""
    p = np.array(points, float); n = len(p); dense = []
    for i in range(n):
        p0, p1, p2, p3 = p[i - 1], p[i], p[(i + 1) % n], p[(i + 2) % n]
        t0 = 0.0; t1 = t0 + np.linalg.norm(p1 - p0) ** .5; t2 = t1 + np.linalg.norm(p2 - p1) ** .5; t3 = t2 + np.linalg.norm(p3 - p2) ** .5
        for t in np.linspace(t1, t2, 40, endpoint=False):
            a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1
            a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2
            a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3
            b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2
            b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3
            dense.append((t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2)
    dense = np.array(dense); closed = np.vstack([dense, dense[:1]])
    length = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(closed, axis=0), axis=1))])
    count = max(12, int(round(length[-1] / spacing)))
    at = np.linspace(0, length[-1], count, endpoint=False)
    return np.stack([np.interp(at, length, closed[:, k]) for k in range(2)], 1)


def triangulate(loop, spacing):
    lo, hi = loop.min(0), loop.max(0); grid = []
    a, b = loop, np.roll(loop, -1, 0)
    row = 0; y = lo[1]
    while y < hi[1]:
        for x in np.arange(lo[0] + (spacing / 2 if row % 2 else 0), hi[0], spacing):
            q = np.array([x, y]); d = b - a
            t = np.clip(((q - a) * d).sum(1) / (d * d).sum(1), 0, 1)
            near = np.linalg.norm(a + d * t[:, None] - q, axis=1).min()
            cross = ((a[:, 1] > y) != (b[:, 1] > y)) & (x < (b[:, 0] - a[:, 0]) * (y - a[:, 1]) / (b[:, 1] - a[:, 1] + 1e-12) + a[:, 0])
            if cross.sum() % 2 and near > spacing * 0.62: grid.append(q)
        y += spacing * .866; row += 1
    pts = [Vector(p) for p in loop] + [Vector(p) for p in grid]
    n = len(loop)
    verts, _, faces, *_ = delaunay_2d_cdt(pts, [], [list(range(n))], 1, 1e-6)
    assert len(verts) == len(pts), "триангуляция добавила вершины"
    return np.array([tuple(v) for v in verts]), [tuple(f) for f in faces], n


def inflate(v, faces, n):
    """Решение ∇²h = -1 с нулём на крае; sqrt(h), нормированный к 1."""
    m = len(v); L = np.zeros((m, m)); area = np.zeros(m)
    for f in faces:
        p = v[list(f)]
        s = abs((p[1][0] - p[0][0]) * (p[2][1] - p[0][1]) - (p[1][1] - p[0][1]) * (p[2][0] - p[0][0])) / 2
        for k in range(3):
            i, j, o = f[k], f[(k + 1) % 3], f[(k + 2) % 3]
            e1, e2 = v[i] - v[o], v[j] - v[o]
            w = .5 * (e1 @ e2) / (abs(e1[0] * e2[1] - e1[1] * e2[0]) + 1e-12)
            L[i, j] -= w; L[j, i] -= w; L[i, i] += w; L[j, j] += w; area[f[k]] += s / 3
    h = np.zeros(m); h[n:] = np.linalg.solve(L[n:, n:], area[n:])
    h = np.maximum(h, 0) ** 0.62  # 0.5 — отвесный край, больше — мягче складка шва и меньше искажение
    return h / h.max()


def make_half(name, v, faces, height, side):
    """side = -1: лицо (к -Y), +1: спинка."""
    mesh = bpy.data.meshes.new(name)
    co = [(p[0], side * h, p[1]) for p, h in zip(v, height)]
    mesh.from_pydata(co, [], [f if side < 0 else f[::-1] for f in faces]); mesh.validate(); mesh.update()
    obj = bpy.data.objects.new(name, mesh); bpy.context.collection.objects.link(obj)
    mesh.uv_layers.new(name="Pattern")
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True); bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.unwrap(method='MINIMUM_STRETCH', iterations=200, margin=0)
    bpy.ops.object.mode_set(mode='OBJECT')
    for poly in mesh.polygons: poly.use_smooth = True
    fit_pattern(obj, v); return obj


def fit_pattern(obj, silhouette):
    mesh = obj.data; uv = np.zeros((len(mesh.vertices), 2)); layer = mesh.uv_layers[0].data
    for loop in mesh.loops: uv[loop.vertex_index] = layer[loop.index].uv
    co = np.array([tuple(p.co) for p in mesh.vertices]); edges = np.array([tuple(e.vertices) for e in mesh.edges])
    # Поворот (и отражение) к силуэту, масштаб — по длине рёбер.
    a = uv - uv.mean(0); b = silhouette - silhouette.mean(0)
    u, _, vt = np.linalg.svd(a.T @ b); uv = a @ (u @ vt)
    real = np.linalg.norm(co[edges[:, 0]] - co[edges[:, 1]], axis=1)
    flat = np.linalg.norm(uv[edges[:, 0]] - uv[edges[:, 1]], axis=1)
    k = real.sum() / flat.sum(); uv = uv * k + silhouette.mean(0); ratio = flat * k / real
    s = np.sort(np.abs(ratio - 1)); p95 = s[int(len(s) * .95)]
    print(f"[pattern] {obj.name}: вершин {len(co)}, искажение среднее {s.mean():.1%}, 95% рёбер до {p95:.1%}, худшее {s[-1]:.1%}"
          + ("   <-- СЛИШКОМ МНОГО" if p95 > MAX_STRETCH else ""))
    for loop in mesh.loops: layer[loop.index].uv = uv[loop.vertex_index]


def build_part(name, points, front, back, at, tilt=0, mirror=False, twin=False, joint=None):
    if mirror: points = points + [(-x, z) for x, z in points[-2:0:-1]]
    loop = smooth_loop(points, SPACING)
    if (loop[:, 0] * np.roll(loop[:, 1], -1) - loop[:, 1] * np.roll(loop[:, 0], -1)).sum() < 0: loop = loop[::-1]
    v, faces, n = triangulate(loop, SPACING); h = inflate(v, faces, n)
    for suffix, sx in ([("_R", 1), ("_L", -1)] if twin else [("", 1)]):
        root = bpy.data.objects.new(name + suffix, None); bpy.context.collection.objects.link(root)
        root.location = (at[0] * sx, at[1], at[2]); root.rotation_euler = (0, math.radians(-tilt * sx), 0)
        if joint:  # где и куда пришита: пустышка «Часть_JointTo_Основа», её верх — направление от основы к части
            to, (jx, jy, jz), angle = joint
            mark = bpy.data.objects.new(f"{name}{suffix}_JointTo_{to}", None); bpy.context.collection.objects.link(mark)
            mark.location = (jx * sx, jy, jz); mark.rotation_euler = (0, math.radians(angle * sx), 0)
        w, f = (v, faces) if sx > 0 else (v * [-1, 1], [t[::-1] for t in faces])
        for half, depth, side in (("Front", front, -1), ("Back", back, 1)):
            make_half(f"{name}{suffix}_{half}", w, f, h * depth, side).parent = root


def main(out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name, spec in PARTS.items(): build_part(name, **spec)
    os.makedirs(out, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, "Monster.fbx"), object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)


main(sys.argv[sys.argv.index("--") + 1])
