"""Стол, инструменты и украшения. blender -b --factory-startup --python Tools/Blender/build_workshop.py -- <папка>
Единицы: 1 = 10 см. У инструментов рабочая точка — в начале координат, сам инструмент тянется от неё."""
import bpy, bmesh, sys, os, math
from mathutils import Matrix, Vector
out = sys.argv[sys.argv.index("--") + 1]; os.makedirs(out, exist_ok=True)
MATS = {}


def mat(name):
    if name not in MATS: MATS[name] = bpy.data.materials.new(name)
    return MATS[name]


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); MATS.clear()


def add(name, material, build, bevel=0, smooth=True, segments=2):
    bm = bmesh.new(); build(bm); mesh = bpy.data.meshes.new(name); bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh); bpy.context.collection.objects.link(obj); mesh.materials.append(mat(material))
    if bevel:
        m = obj.modifiers.new("b", 'BEVEL'); m.width = bevel; m.segments = segments; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(40)
    if smooth:
        for p in mesh.polygons: p.use_smooth = True
        bpy.context.view_layer.objects.active = obj; obj.select_set(True); bpy.ops.object.shade_auto_smooth(angle=math.radians(40)); obj.select_set(False)
    return obj


def box(size, at): return lambda bm: bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation(at) @ Matrix.Diagonal((*size, 1)))


def lathe(profile, steps=24, at=(0, 0, 0), rot=Matrix()):
    """Тело вращения вокруг Z: [(радиус, z)...]"""
    def build(bm):
        rows = [[bm.verts.new(Matrix.Translation(at) @ rot @ Vector((r * math.cos(a), r * math.sin(a), z))) for a in [i * math.tau / steps for i in range(steps)]] if r > 1e-5
                else [bm.verts.new(Matrix.Translation(at) @ rot @ Vector((0, 0, z)))] for r, z in profile]
        for a, b in zip(rows, rows[1:]):
            for i in range(steps):
                j = (i + 1) % steps
                f = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]; f = list(dict.fromkeys(f))
                if len(f) > 2: bm.faces.new(f)
        for row, flip in ((rows[0], True), (rows[-1], False)):
            if len(row) > 1: bm.faces.new(row[::-1] if flip else row)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return build


def tube(path, radius, sides=8):
    def build(bm):
        pts = [Vector(p) for p in path]; rows = []; side = Vector((0, 0, 1))
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); s = side - d * side.dot(d)
            if s.length < 1e-3: s = Vector((1, 0, 0)) - d * d.x
            s.normalize(); u = d.cross(s); side = s; r = radius(i / (len(pts) - 1)) if callable(radius) else radius
            rows.append([bm.verts.new(p + (s * math.cos(a) + u * math.sin(a)) * r) for a in [k * math.tau / sides for k in range(sides)]])
        for a, b in zip(rows, rows[1:]):
            for i in range(sides): bm.faces.new((a[i], a[(i + 1) % sides], b[(i + 1) % sides], b[i]))
        bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return build


def slab(points, thickness, plane='XZ'):
    """Плоская фигура с толщиной; XZ: толщина по Y, симметрично."""
    def build(bm):
        f = lambda p, t: (p[0], t, p[1]) if plane == 'XZ' else (p[0], p[1], t)
        a = [bm.verts.new(f(p, -thickness / 2)) for p in points]; b = [bm.verts.new(f(p, thickness / 2)) for p in points]
        bm.faces.new(a); bm.faces.new(b[::-1])
        for i in range(len(points)): j = (i + 1) % len(points); bm.faces.new((a[i], b[i], b[j], a[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return build


def group(name, objs, at=(0, 0, 0)):
    root = bpy.data.objects.new(name, None); bpy.context.collection.objects.link(root); root.location = at
    for o in objs: o.parent = root
    return root


def box_uv(scale):
    """Развёртка кубом в единицах мира — под бесшовные текстуры."""
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        uv = o.data.uv_layers.new(name="UV") if not o.data.uv_layers else o.data.uv_layers[0]
        for p in o.data.polygons:
            ax = max(range(3), key=lambda k: abs(p.normal[k])); u, v = [(1, 2), (0, 2), (0, 1)][ax]
            for li in p.loop_indices: c = o.data.vertices[o.data.loops[li].vertex_index].co; uv.data[li].uv = (c[u] * scale, c[v] * scale)


def export(name):
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)


# ---------------------------------------------------------------- мастерская: стол сверху на z=0, стена позади (+Y)
reset()
add("Table", "Wood", box((17, 9.5, .5), (0, .6, -.29)), .06)
add("Mat", "Mat", box((11.6, 6.0, .04), (.5, 0, -.02)), .015)
add("Wall", "Wall", box((44, .3, 24), (0, 7.2, 4)), 0, False)
add("ShelfTop", "Wood", box((12, 1.3, .16), (-.5, 6.4, 5.0)), .03); add("ShelfLow", "Wood", box((12, 1.3, .16), (-.5, 6.4, 2.7)), .03)
import random; random.seed(4)
def spool(i, x, y, z, m, s=1):
    add(f"SpoolWood{i}", "WoodPlain", lathe([(.24*s, 0), (.24*s, .05*s), (.13*s, .07*s), (.13*s, .5*s), (.24*s, .52*s), (.24*s, .57*s)], 20, (x, y, z)))
    add(f"SpoolThread{i}", m, lathe([(.14*s, .07*s), (.205*s, .09*s), (.215*s, .28*s), (.205*s, .48*s), (.14*s, .5*s)], 20, (x, y, z)))
for i, (x, m) in enumerate([(-5.6, "ThreadA"), (-5.0, "ThreadB"), (-4.4, "ThreadC"), (-3.8, "ThreadA"), (-3.2, "ThreadB")]): spool(i, x, 6.3, 2.78, m, 1.25)
spool(20, -6.3, 2.9, 0, "ThreadB", 1.5); spool(21, -5.4, 3.3, 0, "ThreadC", 1.5)
for i in range(7):  # рулоны кожи на верхней полке, торцом к нам
    x = -5.2 + i * .74; r = .30 + .05 * random.random()
    add(f"Roll{i}", ["LeatherA", "LeatherB", "LeatherC"][i % 3], lathe([(r*.35, 0), (r, 0), (r, 1.2), (r*.35, 1.2)], 22, (x, 5.75, 5.08 + r), Matrix.Rotation(-math.pi/2, 4, 'X')))
for i, (x, h, r) in enumerate([(-1.4, .85, .22), (-.8, .7, .26), (-.15, 1.0, .19), (.5, .75, .24)]):
    add(f"Bottle{i}", ["GlassA", "GlassB"][i % 2], lathe([(0, 0), (r, .02), (r, h*.62), (r*.4, h*.76), (r*.4, h)], 18, (x, 6.3, 2.78))); add(f"Cork{i}", "WoodPlain", lathe([(r*.36, 0), (r*.42, .14), (0, .14)], 14, (x, 6.3, 2.78 + h - .04)))
for i in range(5): add(f"Book{i}", ["LeatherC", "LeatherB", "LeatherA"][i % 3], box((.2, .9, 1.15 + .12 * (i % 2)), (1.7 + i * .24, 6.3, 3.38)), .02)
add("Pot", "Clay", lathe([(0, 0), (.34, 0), (.46, .7), (.5, .7), (.5, .82), (.40, .82), (.36, .7), (0, .68)], 24, (4.1, 6.3, 2.78)))
for i in range(15):
    a = i * 2.4; l = .7 + .5 * random.random(); up = .5 + .7 * random.random(); base = Vector((4.1, 6.3, 3.45)); d = Vector((math.cos(a), math.sin(a) * .6, 0))
    path = [base + d * l * t + Vector((0, 0, up * math.sin(t * 2.2))) for t in [k / 7 for k in range(8)]]
    def leaf(bm, path=path, d=d):
        s = Vector((-d.y, d.x, 0)).normalized(); prev = None
        for k, p in enumerate(path):
            w = .16 * math.sin(math.pi * min(1, .06 + k / 7)) + .006; row = [bm.verts.new(p + s * w), bm.verts.new(p - Vector((0, 0, w * .35))), bm.verts.new(p - s * w)]
            if prev: bm.faces.new((prev[0], prev[1], row[1], row[0])); bm.faces.new((prev[1], prev[2], row[2], row[1]))
            prev = row
    o = add(f"Leaf{i}", "Leaf", leaf); o.modifiers.new("s", 'SOLIDIFY').thickness = .015
# лампа
add("LampBase", "Metal", lathe([(0, 0), (.62, 0), (.62, .1), (.12, .18), (0, .18)], 28, (6.6, 3.2, 0)))
add("LampArm", "Metal", tube([(6.6, 3.2, .1), (6.75, 3.3, 1.6), (6.7, 3.3, 3.1), (6.2, 3.0, 3.9), (5.6, 2.6, 4.1)], .06))
add("LampShade", "Shade", lathe([(.16, .5), (.22, .45), (.78, -.15), (.74, -.15), (.18, .42)], 28, (5.45, 2.5, 3.9), Matrix.Rotation(math.radians(24), 4, 'Y')))
add("LampBulb", "Bulb", lathe([(0, -.12), (.14, -.05), (.18, .1), (.1, .28), (0, .3)], 16, (5.45, 2.5, 3.9)))
# мелочи на краю стола
add("Scissors1", "Steel", slab([(-.05, 0), (.06, 0), (.10, 1.1), (.0, 1.25)], .05, 'XY')); add("Scissors2", "Steel", slab([(-.06, 0), (.05, 0), (0, 1.25), (-.10, 1.1)], .05, 'XY'))
for s, n in ((1, "a"), (-1, "b")): add("Handle" + n, "HandleRed", tube([(s*.2 + .2*math.cos(t), -.32 + .3*math.sin(t), 0) for t in [k*math.tau/18 for k in range(19)]], .055))
sc = group("Scissors", [bpy.data.objects[n] for n in ("Scissors1", "Scissors2", "Handlea", "Handleb")], (-6.6, .4, .05)); sc.rotation_euler = (0, 0, math.radians(28))
add("Ruler", "Steel", box((.42, 4.2, .03), (7.2, -.4, .02)), .01)
add("ShelfToys", "Wood", box((12, 1.3, .16), (-.5, 6.4, 7.3)), .03)  # готовые игрушки
box_uv(.25); export("Workshop")

# ---------------------------------------------------------------- инструменты: рабочая точка в 0, тело вдоль -Y Blender => +Z Unity
reset(); back = Matrix.Rotation(math.pi/2, 4, 'X')
group("Needle", [add("NeedleBody", "Steel", lathe([(0, 0), (.016, .12), (.021, .5), (.021, .92), (.012, 1.0), (0, 1.02)], 12, rot=back))])
# Нож и пробойник стоят вертикально (+Z Blender = +Y Unity), лезвие смотрит в +Z Unity (-Y Blender)
def blade(bm): slab([(0, 0), (.16, .34), (.16, .8), (-.10, .8), (-.10, .28)], .025)(bm); bmesh.ops.rotate(bm, verts=bm.verts, matrix=Matrix.Rotation(-math.pi/2, 3, 'Z'))
k = [add("KnifeBlade", "Steel", blade), add("KnifeGrip", "WoodPlain", lathe([(.07, .74), (.12, .82), (.13, 1.1), (.10, 1.5), (.14, 2.0), (.09, 2.12), (0, 2.14)], 18)), add("KnifeRing", "Brass", lathe([(.115, .72), (.125, .74), (.125, .84), (.115, .86)], 18))]
for o in k: o.data.transform(Matrix.Rotation(math.radians(-24), 4, 'X'))
group("Knife", k)
p = [add(f"Tooth{i}", "Steel", lathe([(.0, 0), (.022, .02), (.03, .4), (.03, .5)], 10, ((i - 2) * .16, 0, 0))) for i in range(5)]
p += [add("PunchBar", "Steel", box((.86, .16, .2), (0, 0, .55)), .03), add("PunchBody", "Steel", lathe([(.10, .6), (.10, 1.9), (.15, 1.95), (.15, 2.1), (0, 2.1)], 16)), add("PunchGrip", "HandleRed", lathe([(.105, 1.0), (.14, 1.05), (.14, 1.7), (.105, 1.75)], 16))]
group("Punch", p)
group("Brush", [add("BrushHair", "Hair", lathe([(0, 0), (.05, .06), (.085, .22), (.07, .4), (0, .4)], 14, rot=back)), add("BrushFerrule", "Brass", lathe([(.072, .36), (.075, .6), (.055, .64)], 14, rot=back)), add("BrushGrip", "WoodPlain", lathe([(.05, .62), (.085, .95), (.05, 1.9), (0, 1.95)], 14, rot=back))])
group("Stamp", [add("StampHead", "Brass", lathe([(0, 0), (.24, 0), (.26, .03), (.26, .2), (.1, .3), (0, .3)], 28, rot=back)), add("StampGrip", "WoodPlain", lathe([(.09, .28), (.09, .6), (.2, .95), (.2, 1.15), (.1, 1.3), (0, 1.32)], 20, rot=back))])
add("Marker", "Marker", lambda bm: [bm.faces.new(f) for f in [[a, b, c, d] for a, b, c, d in (lambda R: [(R[i][0], R[(i+1)%40][0], R[(i+1)%40][1], R[i][1]) for i in range(40)])([[bm.verts.new((r*math.cos(i*math.tau/40), r*math.sin(i*math.tau/40), 0)) for r in (.15, .19)] for i in range(40)])]], smooth=False)
box_uv(1); export("Tools")

# ---------------------------------------------------------------- украшения: на коже в 0, наружу -Y Blender => +Z Unity, верх +Z => +Y
reset()
def disc(prof, at=(0, 0, 0), steps=26): return lathe(prof, steps, at, back)
def hole(x, z, i): return add(f"H{i}", "Dark", disc([(0, .066), (.022, .066), (.022, .07), (0, .07)], (x, 0, z), 10))
group("ButtonEye", [add("Btn", "ButtonDark", disc([(0, 0), (.15, 0), (.17, .03), (.165, .07), (.135, .075), (.125, .062), (0, .062)]))] + [hole(x, z, i) for i, (x, z) in enumerate([(.04, .04), (-.04, .04), (.04, -.04), (-.04, -.04)])] + [add("BtnThread1", "ThreadA", tube([(-.045, -.07, -.045), (0, -.088, 0), (.045, -.07, .045)], .013, 6)), add("BtnThread2", "ThreadA", tube([(-.045, -.07, .045), (0, -.092, 0), (.045, -.07, -.045)], .013, 6))])
dome = lambda r, h: [(r * math.cos(t), h * math.sin(t)) for t in [k * math.pi / 16 for k in range(8)]] + [(0, h)]
group("BigEye", [add("White", "EyeWhite", disc([(0, 0)] + dome(.27, .17))), add("Iris", "EyeIris", disc([(0, .158)] + [(r, h + .152) for r, h in dome(.13, .026)], (.02, 0, -.02))), add("Pupil", "Dark", disc([(0, .175)] + [(r, h + .172) for r, h in dome(.065, .014)], (.02, 0, -.02))), add("Lid", "LeatherB", lambda bm: (lathe([(.285*math.cos(t), .185*math.sin(t)) for t in [k*math.pi/16 for k in range(9)]][:-1] + [(0, .185)], 26, rot=back)(bm), bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().z < .085], context='FACES')))])
mouth = [(x / 10 * .42, -.10 + (x / 10) ** 2 * .10) for x in range(-10, 11)]
teeth = [add("Mouth", "Dark", slab([(x, z - .055) for x, z in mouth] + [(x, z + .055) for x, z in mouth[::-1]], .03))]
for i, x in enumerate([-.30, -.17, -.04, .09, .22]):
    z = -.10 + (x / .42) ** 2 * .10 + .05; w = .055; h = .13 + .03 * (i % 2)
    teeth.append(add(f"Tooth{i}", "Tooth", slab([(x - w, z), (x + w, z), (x + w * .25, z - h), (x - w * .1, z - h * .97)], .055), .012))
for o in teeth: o.data.transform(Matrix.Translation((0, -.02, .06)))
group("Teeth", teeth)
def loop(s):
    def build(bm):
        slab([(0, .03)] + [(s*(.08 + .30*math.sin(t*math.pi/2)), .03 + .17*math.sin(t*math.pi*.62)) for t in [k/6 for k in range(1, 7)]] + [(s*.38, -.10), (s*.28, -.16), (s*.12, -.08), (0, -.03)], .07)(bm); bmesh.ops.translate(bm, verts=bm.verts, vec=(0, -.05, 0))
    return build
group("Bow", [add("LoopR", "BowRed", loop(1), .025, segments=3), add("LoopL", "BowRed", loop(-1), .025, segments=3), add("Knot", "BowRed", disc([(0, 0)] + dome(.085, .13), steps=18))])
def bell(bm): lathe([(0, -.17), (.09, -.15), (.155, -.05), (.165, .03), (.12, .12), (.05, .17), (0, .175)], 24, (0, -.16, -.12))(bm)
group("Bell", [add("BellBody", "Brass", bell), add("BellSlot", "Dark", box((.03, .335, .13), (0, -.16, -.24)), .012), add("BellRing", "Brass", tube([(.055*math.cos(t), -.10 + .055*math.sin(t) - .04, .075) for t in [k*math.tau/16 for k in range(17)]], .016)), add("BellThread", "ThreadA", tube([(0, .0, .09), (0, -.1, .10), (0, -.12, .06)], .014, 6))])
sq = [(-.21, -.19), (.0, -.21), (.20, -.20), (.21, .0), (.20, .19), (-.01, .21), (-.20, .20), (-.21, .0)]
patch = [add("PatchBody", "LeatherC", slab(sq, .05), .015)]
for i in range(12):
    a = i * math.tau / 12; r = .20 / max(abs(math.cos(a)), abs(math.sin(a))); c, s = math.cos(a), math.sin(a)
    patch.append(add(f"PatchStitch{i}", "ThreadA", tube([(c*(r-.06), -.028, s*(r-.06)), (c*r, -.045, s*r), (c*(r+.045), -.0, s*(r+.045))], .013, 6)))
group("Patch", patch)
def heart(k): return [(k*.0205*16*math.sin(t)**3, k*.0205*(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))) for t in [i*math.tau/36 for i in range(36)]]
def lift(o, y): o.data.transform(Matrix.Translation((0, y, 0))); return o
group("Heart", [lift(add("HeartBody", "BowRed", slab(heart(.75), .09), .035, segments=3), -.045), add("HeartStitch", "ThreadA", tube([(x, -.092, z) for x, z in heart(.52) + heart(.52)[:1]], .011, 6))])
star = [((.24 if i % 2 == 0 else .11) * math.sin(i*math.pi/5), (.24 if i % 2 == 0 else .11) * math.cos(i*math.pi/5)) for i in range(10)]
group("Star", [lift(add("StarBody", "Brass", slab(star, .07), .02), -.035)])
group("Nose", [add("NoseBody", "ButtonDark", lambda bm: (disc([(0, 0)] + dome(.17, .15))(bm), bmesh.ops.scale(bm, verts=bm.verts, vec=(1.15, 1, .8))))])
petals = []
for i in range(6):
    a = i*math.tau/6
    def petal(bm, a=a): disc([(0, 0)] + dome(.10, .045))(bm); bmesh.ops.translate(bm, verts=bm.verts, vec=(.13*math.cos(a), -.01, .13*math.sin(a)))
    petals.append(add(f"Petal{i}", "Petal", petal))
group("Flower", petals + [add("FlowerCore", "EyeIris", disc([(0, 0)] + dome(.085, .10)))])
def ring(x, z, r, w): return tube([(x + r*math.cos(t), -.16, z + r*math.sin(t)) for t in [k*math.tau/20 for k in range(21)]], w)
group("Key", [add("KeyStem", "Brass", disc([(0, 0), (.055, 0), (.055, .03), (.035, .04), (.035, .20), (0, .20)])), add("KeyRingR", "Brass", ring(.12, 0, .09, .032)), add("KeyRingL", "Brass", ring(-.12, 0, .09, .032))])
box_uv(1); export("Accessories")

# ---------------------------------------------------------------- украшения мастерской: у каждого своё начало координат
reset(); wall = Matrix.Rotation(math.pi/2, 4, "X")
wire = [(x, -.05, -.55*abs(math.sin((x + 5)*math.pi/2.5))) for x in [-5 + i*.125 for i in range(81)]]
bulbs = []
for i in range(6, 80, 7):
    x, y, z = wire[i]; bulbs.append(add(f"Cap{i}", "Metal", lathe([(0, 0), (.05, 0), (.05, -.09), (0, -.09)], 10, (x, y, z)))); bulbs.append(add(f"Light{i}", "Bulb", lathe([(0, -.32), (.07, -.27), (.09, -.18), (.045, -.08), (0, -.08)], 12, (x, y, z))))
group("Garland", [add("Wire", "Dark", tube(wire, .02, 6))] + bulbs)
hand = lambda n, l, w, a: add(n, "Dark", lambda bm: (slab([(-w, -.08), (w, -.08), (w*.4, l), (-w*.4, l)], .03)(bm), bmesh.ops.rotate(bm, verts=bm.verts, matrix=Matrix.Rotation(a, 3, "Y")), bmesh.ops.translate(bm, verts=bm.verts, vec=(0, -.17, 0))))
group("Clock", [add("ClockRim", "WoodPlain", lathe([(0, 0), (.86, 0), (.86, .2), (.74, .22), (.72, .06), (0, .06)], 40, rot=wall)), add("ClockFace", "Paper", lathe([(0, .10), (.73, .10), (.73, .14), (0, .14)], 40, rot=wall), smooth=False), hand("HandHour", .38, .045, 1.9), hand("HandMinute", .58, .03, -.7)]
      + [add(f"Tick{i}", "Dark", box((.04, .02, .12), (0, 0, 0))) for i in range(12)])
for i in range(12): o = bpy.data.objects[f"Tick{i}"]; o.data.transform(Matrix.Translation((0, -.15, 0)) @ Matrix.Rotation(i*math.tau/12, 4, "Y") @ Matrix.Translation((0, 0, .62)))
sun = [(.34*math.cos(t), .34*math.sin(t)) for t in [k*math.tau/30 for k in range(30)]]
hill = lambda h, p, y: slab([(-.82, -.62), (.82, -.62)] + [(.82 - i*.082, h + .16*math.sin(i*.33 + p)) for i in range(21)], .03)
group("Painting", [add("FrameBack", "GlassA", box((1.7, .06, 1.3), (0, -.05, 0))), lift(add("PaintSun", "EyeIris", slab(sun, .03)), -.09), lift(add("Hill1", "Leaf", hill(-.10, 0, 0)), -.11), lift(add("Hill2", "GlassA", hill(-.34, 2, 0)), -.13)]
      + [add(f"Frame{i}", "Brass", box(s, p), .03) for i, (s, p) in enumerate([((1.96, .16, .16), (0, -.08, .70)), ((1.96, .16, .16), (0, -.08, -.70)), ((.16, .16, 1.5), (.90, -.08, 0)), ((.16, .16, 1.5), (-.90, -.08, 0))])])
def ribbed(r, h, z0):
    def build(bm):
        lathe([(r*.8, z0), (r, z0 + h*.35), (r*.92, z0 + h*.75), (r*.5, z0 + h*.97), (0, z0 + h)], 32)(bm)
        for v in bm.verts:
            k = 1 + .09*math.cos(8*math.atan2(v.co.y, v.co.x)); v.co.x *= k; v.co.y *= k
    return build
group("Cactus", [add("CactusPot", "Clay", lathe([(0, 0), (.36, 0), (.46, .55), (.52, .55), (.52, .68), (.42, .68), (.40, .58), (0, .56)], 26)), add("CactusBody", "Leaf", ribbed(.36, 1.15, .5)), add("CactusArm", "Leaf", tube([(.25, 0, 1.0), (.55, 0, 1.0), (.66, 0, 1.12), (.66, 0, 1.5)], lambda t: .13 if t < 1 else .07, 12)), add("CactusFlower", "Petal", lathe([(0, 1.62), (.10, 1.66), (.17, 1.8), (0, 1.72)], 10))])
posts = [add(f"Post{i}", "Metal", box((.05, .05, 1.0), (x, y, .62)), .01) for i, (x, y) in enumerate([(.32, .32), (-.32, .32), (.32, -.32), (-.32, -.32)])]
group("Lantern", posts + [add("LanternBase", "Metal", box((.82, .82, .12), (0, 0, .06)), .03), add("LanternRoof", "Metal", lathe([(.62, 1.1), (.60, 1.16), (.16, 1.5), (.10, 1.56), (0, 1.56)], 4, rot=Matrix.Rotation(math.pi/4, 4, "Z")), smooth=False), add("Candle", "EyeWhite", lathe([(0, .12), (.15, .12), (.15, .58), (0, .56)], 16)), add("Flame", "Bulb", lathe([(0, .60), (.055, .68), (.03, .80), (0, .92)], 10)), add("LanternRing", "Metal", tube([(.14*math.cos(t), 0, 1.68 + .14*math.sin(t)) for t in [k*math.tau/18 for k in range(19)]], .025))])
box_uv(.5); export("Decor")
print("workshop ok")
