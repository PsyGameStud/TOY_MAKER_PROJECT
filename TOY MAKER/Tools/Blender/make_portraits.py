"""Портреты клиентов: плоский рисунок из простых фигур, три настроения.
blender -b --factory-startup --python Tools/Blender/make_portraits.py -- <папка>
Координаты: x вправо, y вверх, портрет занимает [-1, 1]. Фигура — расстояние до края: минус внутри, плюс снаружи."""
import sys, os, zlib, struct
import numpy as np

out = sys.argv[sys.argv.index("--") + 1]; os.makedirs(out, exist_ok=True)
SIZE = 640; SS = 2; N = SIZE * SS
X, Y = np.meshgrid((np.arange(N) + .5) / N * 2 - 1, 1 - (np.arange(N) + .5) / N * 2)
PX = 2 / N
INK = "2A1C18"
GRAIN = np.kron(np.random.default_rng(3).normal(0, 1, (N // 4, N // 4)), np.ones((4, 4)))


def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def ell(cx, cy, rx, ry, rot=0):
    c, s = np.cos(rot), np.sin(rot); u = (X - cx) * c + (Y - cy) * s; v = -(X - cx) * s + (Y - cy) * c
    k = np.sqrt((u / rx) ** 2 + (v / ry) ** 2); g = np.sqrt((u / rx ** 2) ** 2 + (v / ry ** 2) ** 2) + 1e-9
    return np.where(k < .15, -min(rx, ry), k * (k - 1) / g)
def seg(a, b, r0, r1=None):
    r1 = r0 if r1 is None else r1; dx, dy = b[0] - a[0], b[1] - a[1]
    t = np.clip(((X - a[0]) * dx + (Y - a[1]) * dy) / (dx * dx + dy * dy + 1e-12), 0, 1)
    return np.hypot(X - a[0] - dx * t, Y - a[1] - dy * t) - (r0 + (r1 - r0) * t)
def line(points, r0, r1=None):
    r1 = r0 if r1 is None else r1; n = len(points) - 1; d = np.full_like(X, 9)
    for i in range(n): d = np.minimum(d, seg(points[i], points[i + 1], r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * (i + 1) / n))
    return d
def curve(a, m, b, r0, r1=None, n=14):
    P = [tuple((1 - t) ** 2 * np.array(a) + 2 * t * (1 - t) * np.array(m) + t * t * np.array(b)) for t in np.linspace(0, 1, n)]
    return line(P, r0, r1)
def poly(points, r=0):
    inside = np.zeros_like(X, bool); d = np.full_like(X, 9); n = len(points)
    for i in range(n):
        (ax, ay), (bx, by) = points[i], points[(i + 1) % n]; d = np.minimum(d, seg((ax, ay), (bx, by), 0))
        if ay != by: inside ^= ((ay > Y) != (by > Y)) & (X < (bx - ax) * (Y - ay) / (by - ay) + ax)
    return np.where(inside, -d, d) - r
def U(*s): return np.minimum.reduce(s)
def I(*s): return np.maximum.reduce(s)


class Art:
    def __init__(self, back):
        self.c = np.zeros((N, N, 3)); self.a = np.zeros((N, N)); disc = ell(0, -.02, .93, .93)
        self.fill(disc, back); self.fill(I(disc, ell(.0, .25, .62, .62)), back, light=.10); self.disc = disc
    def fill(self, d, color, light=0, alpha=1):
        k = np.clip(.5 - d / PX, 0, 1) * alpha; col = np.clip(rgb(color) + light, 0, 1)
        self.c = self.c * (1 - k[..., None]) + col * k[..., None]; self.a = np.maximum(self.a, k)
    def shape(self, d, color, ink=.014, shade=.10, clip=True):
        if clip: d = I(d, np.where(Y < -.1, self.disc, -9))
        self.fill(d - ink, INK); self.fill(d, color)
        if shade: self.fill(I(d, -np.roll(np.roll(d, int(-.05 / PX), 1), int(-.04 / PX), 0) - .0), color, -shade)
    def ink(self, d, color=INK): self.fill(d, color)
    def save(self, name):
        c = np.clip(self.c + GRAIN[..., None] * .012, 0, 1); a = self.a
        px = np.dstack([c * a[..., None], a]).reshape(SIZE, SS, SIZE, SS, 4).mean((1, 3)); al = px[..., 3:]
        px[..., :3] = px[..., :3] / np.maximum(al, 1e-4); raw = (np.clip(px, 0, 1) * 255 + .5).astype(np.uint8)
        data = b"".join(b"\0" + row.tobytes() for row in raw); ch = lambda t, b: struct.pack(">I", len(b)) + t + b + struct.pack(">I", zlib.crc32(t + b))
        with open(os.path.join(out, name + ".png"), "wb") as f:
            f.write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)) + ch(b"IDAT", zlib.compress(data, 9)) + ch(b"IEND", b""))


def face(p, mood, y=.12, dx=.19, eye=.034, mouth=-.17, wide=.13, brow=.13, browc=INK, brows=True, blush=None):
    """Глаза, брови и рот по настроению: neutral, happy, sad."""
    for s in (-1, 1):
        if mood == "happy": p.ink(curve((s * dx - .06, y - .015), (s * dx, y + .075), (s * dx + .06, y - .015), .014))
        else: p.ink(ell(s * dx, y, eye, eye * 1.25)); p.ink(ell(s * dx + .012, y + .016, .010, .010), "FFFFFF")
        if brows:
            inner, outer = {"neutral": (0, 0), "happy": (.035, .02), "sad": (.05, -.035)}[mood]
            p.ink(curve((s * (dx - .07), y + brow + inner), (s * dx, y + brow + .035), (s * (dx + .08), y + brow + outer), .017, .010), browc)
        if blush: p.fill(ell(s * (dx + .10), y - .13, .07, .045), blush, alpha=.55 if mood != "sad" else .25)
    bend = {"neutral": -.025, "happy": -.11, "sad": .07}[mood]
    p.ink(curve((-wide, mouth - bend * .4), (0, mouth + bend), (wide, mouth - bend * .4), .014))


def agatha(m):  # почтальонша: огромные круглые очки, седой пучок, форменная фуражка
    p = Art("C9A66B"); p.shape(U(ell(0, -.92, .62, .44)), "2F4A63"); p.shape(poly([(-.16, -.52), (.16, -.52), (.05, -.74), (-.05, -.74)], .02), "F0E6D2")
    p.shape(line([(-.55, -.62), (.45, -1.0)], .055), "7A4B2A"); p.shape(U(ell(0, .22, .50, .46), ell(.0, .74, .22, .18)), "D9D6D0")
    p.shape(U(ell(-.41, .04, .08, .11), ell(.41, .04, .08, .11)), "E9BE9C", shade=0); p.shape(ell(0, .02, .40, .46), "F0C8A6")
    p.shape(poly([(-.40, .36), (.40, .36), (.46, .66), (.0, .78), (-.46, .66)], .03), "2F4A63"); p.shape(ell(0, .35, .42, .07), "1F3142"); p.shape(ell(0, .56, .085, .085), "D8A33A")
    face(p, m, y=.09, dx=.19, mouth=-.24, brows=False, blush="E58B78")
    for s in (-1, 1): p.fill(ell(s * .19, .09, .155, .155), "DDF0F2", alpha=.28); p.ink(np.abs(ell(s * .19, .09, .16, .16)) - .018, "7A2E22")
    p.ink(curve((-.035, .10), (0, .13), (.035, .10), .016), "7A2E22"); p.ink(curve((-.03, -.07), (.03, -.10), (.05, -.05), .011))
    for s in (-1, 1): p.ink(curve((s * .24, -.12), (s * .28, -.18), (s * .25, -.24), .007), "B98768")
    return p


def bruno(m):  # смотритель маяка: рыжая борода, вязаная шапка, свитер
    p = Art("5F8791"); p.shape(ell(0, -.98, .80, .56), "D8CBB0"); p.shape(ell(0, -.52, .34, .15), "C4B595")
    for i in range(-3, 4): p.ink(I(curve((i * .17 - .03, -.70), (i * .20, -.80), (i * .20 - .02, -.95), .008), p.disc, ell(0, -.98, .80, .56)), "A8987A")
    p.shape(ell(0, .06, .42, .48), "E3AE88")
    beard = [(-.44, .08), (-.36, -.06), (-.17, -.10), (0, -.07), (.17, -.10), (.36, -.06), (.44, .08), (.50, -.22), (.38, -.50), (.17, -.66), (0, -.72), (-.17, -.66), (-.38, -.50), (-.50, -.22)]
    p.shape(poly(beard, .035), "B4562A"); 
    for x0, x1 in ((-.30, -.24), (-.12, -.10), (.10, .10), (.28, .24)): p.ink(curve((x0, -.32), (x0 * 1.1, -.44), (x1, -.56), .009), "8E3F1C")
    p.shape(U(ell(0, .50, .43, .32)), "34546B"); p.shape(poly([(-.44, .32), (.44, .32), (.44, .46), (-.44, .46)], .04), "2A4356"); p.shape(ell(0, .84, .10, .10), "D8CBB0")
    for i in range(-4, 5): p.ink(seg((i * .10, .30), (i * .10, .47), .007), "1D3140")
    p.shape(ell(0, .00, .085, .075), "D6936C"); face(p, m, y=.13, dx=.18, mouth=-.24, wide=.11, browc="8E3F1C", brow=.10)
    return p


def tilda(m):  # девочка девяти лет: два пучка, веснушки, жёлтый дождевик
    p = Art("8FA876"); p.shape(U(ell(-.44, .52, .20, .20), ell(.44, .52, .20, .20), ell(0, .16, .50, .50)), "4A2E22")
    p.shape(ell(0, -.90, .56, .42), "E3B23C"); p.shape(U(seg((-.20, -.50), (0, -.62), .07), seg((.20, -.50), (0, -.62), .07)), "C8962A"); p.ink(ell(0, -.76, .03, .03)); p.ink(ell(0, -.90, .03, .03))
    p.shape(ell(0, .02, .43, .42), "F2CDB0"); fringe = [(-.44, .14), (-.30, .12), (-.22, .24), (-.10, .20), (.02, .28), (.14, .20), (.26, .24), (.33, .12), (.44, .14), (.40, .40), (.18, .54), (-.18, .54), (-.40, .40)]
    p.shape(poly(fringe, .02), "4A2E22"); p.shape(U(ell(-.34, .40, .05, .05), ell(.34, .40, .05, .05)), "B7323A", shade=0)
    face(p, m, y=.02, dx=.18, eye=.046, mouth=-.22, wide=.10, brow=.115, browc="4A2E22", blush="EE9A84")
    for x, y in ((-.22, -.10), (-.17, -.13), (-.27, -.13), (.22, -.10), (.17, -.13), (.27, -.13)): p.ink(ell(x, y, .011, .011), "C08763")
    p.ink(curve((-.02, -.09), (.01, -.11), (.03, -.08), .010), "B97F60")
    return p


def wenzel(m):  # птичий доктор: маска-клюв, шляпа, белый воротник
    p = Art("8A7FA0"); p.shape(ell(0, -1.0, .70, .56), "33303B"); p.shape(poly([(-.30, -.48), (0, -.60), (.30, -.48), (.20, -.74), (0, -.66), (-.20, -.74)], .02), "F0EBDD")
    p.shape(ell(0, .06, .38, .44), "EDE3CC"); p.ink(curve((0, .50), (.02, .3), (0, .16), .008), "B9A98A")
    p.shape(poly([(-.13, .06), (.13, .06), (.10, -.20), (.02, -.52), (-.04, -.50), (-.10, -.20)], .03), "D8C59C")
    p.ink(curve((-.09, -.05), (0, -.09), (.09, -.05), .009), "8F7B55"); p.ink(U(ell(-.045, -.16, .012, .022), ell(.045, -.16, .012, .022)))
    for s in (-1, 1):
        p.shape(ell(s * .19, .14, .125, .125), "B98A3C", shade=0); p.fill(ell(s * .19, .14, .09, .09), "1C2A2C"); look = {"neutral": 0, "happy": .02, "sad": -.03}[m]
        if m == "happy": p.ink(curve((s * .19 - .05, .125), (s * .19, .19), (s * .19 + .05, .125), .013), "F4E7B5")
        else: p.ink(ell(s * .19, .14 + look, .034, .034), "F4E7B5")
        if m == "sad": p.fill(I(ell(s * .19, .14, .09, .09), -(Y - .17 + s * (X - s * .19) * .5)), "B98A3C")
    p.shape(ell(0, .44, .66, .10), "26232C"); p.shape(poly([(-.33, .46), (.33, .46), (.29, .84), (-.29, .84)], .03), "26232C"); p.shape(poly([(-.335, .49), (.335, .49), (.33, .57), (-.33, .57)], .01), "7B2F3A", shade=0)
    p.shape(curve((.30, .54), (.52, .72), (.44, .95), .035, .008), "D8D2C4"); return p


def olivia(m):  # шляпница: огромная шляпа с пером, острые скулы, помада
    p = Art("B5656A"); p.shape(U(ell(0, .08, .46, .50), ell(-.36, -.25, .16, .28), ell(.36, -.25, .16, .28)), "241B22"); p.shape(U(ell(0, -1.0, .58, .48)), "4C2B52"); p.shape(poly([(-.10, -.30), (.10, -.30), (.13, -.60), (-.13, -.60)], .02), "DDB396")
    for i in range(-3, 4): p.shape(ell(i * .075, -.60 - .02 * (3 - abs(i)), .042, .042), "F2EBDD", ink=.009, shade=0)
    p.shape(poly([(-.33, .32), (.33, .32), (.35, .05), (.22, -.24), (.06, -.38), (-.06, -.38), (-.22, -.24), (-.35, .05)], .04), "EBC3A6")
    face(p, m, y=.06, dx=.17, eye=.032, mouth=-.22, wide=.001, brow=.12, browc="241B22")
    for s in (-1, 1): p.ink(curve((s * .11, .085), (s * .18, .13), (s * .27, .11), .014, .008))
    bend = {"neutral": 0, "happy": .035, "sad": -.035}[m]; p.shape(poly([(-.10, -.21 + bend), (-.03, -.185), (0, -.195), (.03, -.185), (.10, -.21 + bend), (.03, -.255), (-.03, -.255)], .006), "A62639", ink=.006, shade=0); p.ink(curve((-.09, -.21 + bend), (0, -.225), (.09, -.21 + bend), .006))
    p.ink(ell(.17, -.13, .013, .013)); p.ink(curve((.0, .02), (.05, -.08), (.01, -.09), .009), "B98468")
    p.shape(ell(0, .36, .82, .15, .10), "4C2B52"); p.shape(U(ell(.02, .56, .38, .24, .10)), "4C2B52"); p.shape(I(ell(.02, .52, .40, .25, .10), np.abs(Y - .42 - X * .1) - .05), "D8A33A", shade=0)
    for k in (0, .09, .18): p.shape(curve((-.30, .46), (-.66 + k, .74 + k), (-.42 + k * 1.6, .94), .05, .012), "6FA39A", ink=.010)
    return p


def pim(m):  # ночной сторож: длинное бледное лицо, капюшон, фонарь, без тени
    p = Art("3E4A66"); p.shape(U(ell(0, .16, .47, .62), ell(0, -.95, .60, .50)), "2A3145"); p.shape(ell(0, .10, .32, .50), "161A28", shade=0)
    p.shape(ell(0, .05, .27, .45), "D5DDE0"); 
    for s in (-1, 1): p.fill(ell(s * .125, .15, .085, .10), "A9B6C2")
    face(p, m, y=.15, dx=.125, eye=.040, mouth=-.18, wide=.08, brow=.13, browc="6E7C8C"); p.ink(curve((-.005, .06), (.025, -.03), (-.01, -.05), .009), "8E9CA8")
    p.shape(poly([(-.20, -.52), (.20, -.52), (.13, -.66), (-.13, -.66)], .03), "1E2434")
    p.fill(ell(.50, -.50, .30, .30), "FFD98A", alpha=.20); p.fill(ell(.50, -.50, .20, .20), "FFD98A", alpha=.30); p.shape(poly([(.40, -.64), (.60, -.64), (.57, -.36), (.43, -.36)], .02), "FFE3A0", shade=0); p.ink(ell(.50, -.52, .03, .06), "E0913A")
    p.shape(U(poly([(.38, -.36), (.62, -.36), (.50, -.26)], .015), poly([(.38, -.68), (.62, -.68), (.62, -.64), (.38, -.64)], .01)), "26232C", shade=0); p.ink(np.abs(ell(.50, -.18, .055, .06)) - .012, "26232C"); return p


def letter(m):  # письмо без подписи
    p = Art("4B5B50"); body = poly([(-.60, -.40), (.60, -.40), (.60, .38), (-.60, .38)], .03); p.shape(body, "E9DDBF"); p.ink(U(seg((-.60, -.40), (-.10, .02), .008), seg((.60, -.40), (.10, .02), .008)), "B8A680")
    p.shape(poly([(-.60, .38), (.60, .38), (.04, -.08), (-.04, -.08)], .025), "F3EAD2"); p.shape(U(ell(0, -.06, .15, .15), ell(.10, -.12, .07, .06), ell(-.09, -.13, .06, .07)), "A3262B")
    p.ink(np.abs(ell(0, -.06, .095, .095)) - .009, "6E1418"); p.ink(U(ell(-.033, -.04, .012, .012), ell(.033, -.04, .012, .012), curve((-.045, -.08), (0, -.115), (.045, -.08), .008)), "6E1418")
    p.ink(U(curve((-.06, .02), (-.09, .06), (-.075, .085), .010), curve((.06, .02), (.09, .06), (.075, .085), .010)), "6E1418"); return p


for who in (agatha, bruno, tilda, wenzel, olivia, pim):
    for mood in ("neutral", "happy", "sad"): who(mood).save(f"{who.__name__.capitalize()}_{mood.capitalize()}")
letter("neutral").save("Letter")
print("portraits ok")
