"""Enchanted Forest kit: trees, plants, stones, bridge and distance. Run with:
blender -b --factory-startup --python-exit-code 1 -P build_kit.py [-- pieces]
Vertex color holds sRGB paint. Alpha is wind weight on foliage and paint opacity over the texture elsewhere."""
import bpy, math, sys
import numpy as np
from pathlib import Path

HERE = Path(__file__).resolve().parent
TAU = 2 * math.pi
rng = np.random.default_rng(7)


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def mix(a, b, t):
    t = np.clip(np.asarray(t, float), 0, 1)
    return a + (b - a) * (t[..., None] if t.ndim else t)


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def lumps(p, seed=0, freq=1.0):
    """Cheap smooth noise, roughly -1..1."""
    r = np.random.default_rng(seed)
    out = np.zeros(len(p))
    for k in range(5):
        d = unit(r.normal(size=3)) * freq * (0.8 + 0.5 * k)
        out += np.sin(p @ d + r.uniform(0, TAU)) / (1 + 0.45 * k)
    return out / 2.4


class Piece:
    def __init__(self, name):
        self.name, self.v, self.f, self.n, self.c, self.uv, self.m = name, [], [], [], [], [], []
        self.count, self.slots = 0, []

    def add(self, mat, v, f, c, a=0.0, uv=None, n=None):
        """Append triangles. Missing normals are area weighted from the faces."""
        v, f = np.asarray(v, float), np.asarray(f, int)
        if n is None:
            n = np.zeros_like(v)
            face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
            for k in range(3):
                np.add.at(n, f[:, k], face)
        else:
            # Keep winding and supplied shading normals on the same side.
            n = np.asarray(n, float)
            face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
            back = (face * n[f].sum(1)).sum(1) < 0
            f = np.where(back[:, None], f[:, ::-1], f)
        if mat not in self.slots:
            self.slots.append(mat)
        c = np.broadcast_to(np.asarray(c, float), (len(v), 3))
        a = np.broadcast_to(np.asarray(a, float), (len(v),))
        self.v.append(v); self.f.append(f + self.count); self.n.append(unit(n))
        self.c.append(np.column_stack([np.clip(c, 0, 1), np.clip(a, 0, 1)]))
        self.uv.append(np.zeros((len(v), 2)) if uv is None else np.asarray(uv, float))
        self.m.append(np.full(len(f), self.slots.index(mat)))
        self.count += len(v)

    def build(self):
        v, f, n, c, uv, m = map(np.concatenate, (self.v, self.f, self.n, self.c, self.uv, self.m))
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(v.tolist(), [], f.tolist())
        me.polygons.foreach_set("use_smooth", np.ones(len(f), bool))
        me.polygons.foreach_set("material_index", m.astype(np.int32))
        loops = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", loops)
        me.uv_layers.new(name="UV").data.foreach_set("uv", uv[loops].ravel().astype(np.float32))
        me.color_attributes.new("Paint", "FLOAT_COLOR", "CORNER").data.foreach_set("color", c[loops].ravel().astype(np.float32))
        for slot in self.slots:
            me.materials.append(material(slot))
        me.update()
        me.normals_split_custom_set_from_vertices(n.tolist())
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


# ---- shapes -----------------------------------------------------------------
def ico(level):
    p = (1 + 5 ** 0.5) / 2
    v = [(-1, p, 0), (1, p, 0), (-1, -p, 0), (1, -p, 0), (0, -1, p), (0, 1, p), (0, -1, -p), (0, 1, -p), (p, 0, -1), (p, 0, 1), (-p, 0, -1), (-p, 0, 1)]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    v = [tuple(x) for x in unit(v)]
    for _ in range(level):
        seen, out = {}, []

        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in seen:
                seen[k] = len(v)
                v.append(tuple(unit(np.add(v[a], v[b]))))
            return seen[k]
        for a, b, c in f:
            x, y, z = mid(a, b), mid(b, c), mid(c, a)
            out += [(a, x, z), (b, y, x), (c, z, y), (x, y, z)]
        f = out
    return np.array(v), np.array(f)


def grid(rows, cols, wrap=False):
    f = []
    for i in range(rows - 1):
        for j in range(cols - 1):
            a, b, c, d = i * cols + j, i * cols + j + 1, (i + 1) * cols + j + 1, (i + 1) * cols + j
            f += [(a, b, c), (a, c, d)]
    return np.array(f)


def curve(points, n):
    p = np.asarray(points, float)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for t in np.linspace(0, len(p) - 3 - 1e-6, n):
        i, u = int(t), t % 1
        a, b, c, d = p[i:i + 4]
        out.append(0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3))
    return np.array(out)


def frames(path):
    t = unit(np.gradient(path, axis=0))
    side = unit(np.cross(t[0], [0.13, 1, 0.07]))
    u = [side]
    for k in range(1, len(t)):
        side = unit(side - t[k] * (side @ t[k]))
        u.append(side)
    u = np.array(u)
    return u, np.cross(t, u)


def tube(path, radius, segs, shape=None):
    """Swept tube with a seam for UVs. shape(theta, s) scales the radius."""
    u, w = frames(path)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
    th = np.linspace(0, TAU, segs + 1)
    T, S = np.meshgrid(th, s)
    r = np.asarray(radius)[:, None] * (shape(T, S / s[-1]) if shape else 1)
    v = path[:, None] + r[..., None] * (np.cos(T)[..., None] * u[:, None] + np.sin(T)[..., None] * w[:, None])
    return v.reshape(-1, 3), grid(len(path), segs + 1), T.ravel(), S.ravel(), r.ravel()


def weld(v, f, segs):
    """Normals that agree across a tube's UV seam."""
    n = np.zeros_like(v)
    face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(3):
        np.add.at(n, f[:, k], face)
    n = n.reshape(-1, segs + 1, 3)
    n[:, 0] = n[:, -1] = n[:, 0] + n[:, -1]
    return n.reshape(-1, 3)


# ---- trees ------------------------------------------------------------------
BARK, GROOVE = rgb("FFEBD8"), rgb("8E6A5C")
DEEP, LEAF, SUN = rgb("2F6B2C"), rgb("5F9F38"), rgb("B4D350")
MOSS, MOSSLIT = rgb("5B862B"), rgb("A9BC40")


def limb(p, points, radii, rings, segs, twist=2.2, flare=0.0, moss=0.0, seed=0):
    path = curve(points, rings)
    at = np.linspace(0, 1, rings)
    rad = np.interp(at, np.linspace(0, 1, len(radii)), radii)

    def ridges(T, S):
        a = 0.085 * np.sin(5 * T + twist * TAU * S * 0.5 + seed) + 0.05 * np.sin(9 * T - twist * 3 * S + 2 * seed)
        root = flare * np.exp(-S * 9) * (0.55 + 0.45 * np.cos(5 * T + seed))
        return 1 + a + root
    v, f, T, S, r = tube(path, rad, segs, ridges)
    n = weld(v, f, segs)
    ridge = (ridges(T, S / S[-1]) - 1 - flare * np.exp(-S / S[-1] * 9) * 0.55) / 0.13
    c = mix(GROOVE, BARK, 0.62 + 0.5 * ridge)
    m = moss * smooth((unit(n)[:, 2] + 0.15) * 1.5) + moss * 0.95 * smooth(1 - v[:, 2] / 0.55) * (lumps(v, seed, 5) > -0.35)
    m = smooth((m - 0.32) * 3.2)
    c = mix(c, mix(MOSS, MOSSLIT, 0.5 + 0.5 * lumps(v, 3, 7)), m)
    around = max(1, round(TAU * max(radii) / 1.1))
    p.add("Bark", v, f, c, m, np.column_stack([T / TAU * around, S / 1.6]), n)
    return path


def blob(p, center, radii, level, low, high, bump=0.1, freq=3.0, seed=0, wind=0.25, mat="Leaf"):
    d, f = ico(level)
    q = d * (1 + bump * lumps(d, seed, freq))[:, None]
    v = np.asarray(center) + q * radii
    n = unit(d / np.asarray(radii) + 0)
    fn = np.zeros_like(v)
    face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(3):
        np.add.at(fn, f[:, k], face)
    n = unit(0.45 * n + 0.55 * unit(fn))
    t = 0.5 + 0.42 * d[:, 2] + 0.25 * lumps(d, seed, freq)
    p.add(mat, v, f, mix(low, high, t), wind, None, n)


def leaves(p, blobs, count, size, low=DEEP, high=SUN, mid=LEAF, wind=0.6):
    """Overlapping rounded leaves laid like shingles over the crown volumes."""
    for i, (center, radii) in enumerate(blobs):
        center, radii = np.asarray(center, float), np.asarray(radii, float)
        k = np.arange(count) + 0.5
        z = 1 - 1.72 * k / count
        a = k * math.pi * (3 - 5 ** 0.5) + i
        d = np.column_stack([np.sqrt(1 - z * z) * np.cos(a), np.sqrt(1 - z * z) * np.sin(a), z])
        d = unit(d + rng.normal(0, 0.05, d.shape))
        at = center + d * radii * rng.uniform(0.93, 1.05, (count, 1))
        keep = np.ones(count, bool)
        for j, (c2, r2) in enumerate(blobs):
            if j != i:
                keep &= np.linalg.norm((at - c2) / r2, axis=1) > 0.86
        for o, q in zip(d[keep], at[keep]):
            out = unit(o / radii)
            face = unit(out + [0, 0, 0.42] + rng.normal(0, 0.17, 3))
            down = unit(np.array([0, 0, -1.0]) - face * -face[2] + rng.normal(0, 0.3, 3))
            down = unit(down - face * (down @ face))
            side = np.cross(face, down)
            s = size * rng.uniform(0.78, 1.2)
            ang = np.linspace(0, TAU, 9)[:-1]
            wide = np.where(np.cos(ang) > 0.9, 1.12, 1.0)
            rim = q + s * wide[:, None] * (np.cos(ang)[:, None] * down + 0.92 * np.sin(ang)[:, None] * side) - face * s * 0.2
            rim += out * (0.16 * s * np.cos(ang))[:, None]
            v = np.vstack([q + face * s * 0.1, rim])
            f = [(0, 1 + (b + 1) % 8, 1 + b) for b in range(8)]
            fn = np.cross(v[f[0][1]] - v[0], v[f[0][2]] - v[0])
            if fn @ face < 0:
                f = [(x, z_, y) for x, y, z_ in f]
            n = unit(np.vstack([out + 0.5 * face] + [out * 0.9 + 0.35 * face + 0.45 * unit(r - q) for r in rim]))
            t = 0.5 + 0.44 * out[2] + rng.normal(0, 0.09)
            base = mix(low, mid, t * 1.7) if t < 0.58 else mix(mid, high, (t - 0.58) * 1.9)
            c = np.vstack([base * 0.84] + [np.clip(base * (1.0 + 0.13 * math.cos(b)), 0, 1) for b in ang])
            p.add("Leaf", v, f, c, wind, None, n)


def crown(p, blobs, count, size, level=1, **kw):
    for i, (c, r) in enumerate(blobs):
        blob(p, c, np.asarray(r) * 0.9, level, rgb("1F4F27"), rgb("3F7D2E"), 0.06, 2.5, i)
    leaves(p, blobs, count, size, **kw)


def mound(p, radius, height, seed=0, level=2):
    d, f = ico(level)
    keep = d[:, 2] > -0.3
    v = d * [radius, radius, height] * (1 + 0.13 * lumps(d, seed, 4))[:, None]
    f = f[keep[f].all(axis=1)]
    used = np.unique(f)
    index = np.full(len(d), -1); index[used] = np.arange(len(used))
    t = 0.35 + 0.5 * d[used, 2] + 0.3 * lumps(d[used], seed + 4, 7)
    p.add("Bark", v[used], index[f], mix(MOSS, MOSSLIT, t), 1)


def hero(name, lean, seed):
    p = Piece(name)
    top = np.array([lean * 0.75, 0.1, 4.7])
    limb(p, [(0, 0, -0.15), (-0.06 * lean, 0.05, 1.1), (0.12 * lean, -0.05, 2.5), (0.5 * lean, 0.03, 3.8), top], [0.7, 0.52, 0.45, 0.4, 0.27], 20, 24, 2.4, 0.85, 0.55, seed)
    limb(p, [(0.3 * lean, 0, 2.9), (0.75 * lean + 0.35, 0.3, 3.7), (1.5 * lean, 0.75, 4.6)], [0.23, 0.17, 0.1], 8, 12, 1.4, 0, 0.35, seed + 1)
    limb(p, [(0.35 * lean, 0, 3.2), (-0.5 * lean, -0.35, 3.9), (-1.25 * lean, -0.7, 4.8)], [0.22, 0.16, 0.09], 8, 12, 1.4, 0, 0.35, seed + 2)
    mound(p, 1.02, 0.3, seed)
    blobs = [((lean * 0.4, 0, 6.1), (2.2, 2.1, 1.35)), ((lean * 1.75, 0.55, 5.2), (1.55, 1.5, 0.98)), ((-lean * 1.55, -0.6, 5.35), (1.6, 1.5, 1.0)), ((lean * 0.3, -1.45, 5.2), (1.35, 1.15, 0.85)), ((0.1, 1.4, 5.35), (1.45, 1.2, 0.9))]
    crown(p, blobs, 84, 0.43)
    return p


def mid(name="MidTree", seed=0):
    p = Piece(name)
    limb(p, [(0, 0, -0.1), (0.15, 0, 1.4), (-0.05, 0.1, 2.8), (0.1, 0, 4.2)], [0.42, 0.28, 0.25, 0.16], 8, 12, 1.5, 0.6, 0.3, seed)
    limb(p, [(0.05, 0, 2.2), (0.9, 0.2, 3.1), (1.7, 0.3, 3.9)], [0.17, 0.13, 0.08], 5, 8, 1, 0, 0, seed)
    limb(p, [(0, 0, 2.3), (-0.9, -0.2, 3.2), (-1.7, -0.2, 4.0)], [0.17, 0.13, 0.08], 5, 8, 1, 0, 0, seed)
    low, high = rgb("2F6E3A"), rgb("A3CC4C")
    for i, (c, r) in enumerate([((0, 0, 5.6), (1.9, 1.8, 1.0)), ((1.9, 0.3, 4.6), (1.4, 1.35, 0.72)), ((-1.9, -0.2, 4.7), (1.45, 1.35, 0.76)), ((0.4, 1.4, 4.8), (1.35, 1.1, 0.7)), ((-0.3, -1.4, 4.75), (1.4, 1.1, 0.72))]):
        blob(p, c, r, 2, low, high, 0.13, 6.5, seed + i, 0.35)
    return p


def far():
    p = Piece("FarTree")
    path = np.array([(0, 0, -0.2), (0.1, 0, 4.7)])
    v, f, *_ = tube(path, [0.36, 0.2], 6)
    p.add("Bark", v, f, rgb("B49A8C"), 0)
    for i, (c, r) in enumerate([((0, 0, 5.2), (1.9, 1.8, 1.15)), ((1.5, 0.2, 4.3), (1.3, 1.2, 0.8)), ((-1.5, -0.1, 4.4), (1.35, 1.2, 0.8))]):
        blob(p, c, r, 1, rgb("35784A"), rgb("9CC958"), 0.12, 5, i, 0.2)
    return p


def arch():
    p = Piece("ArchTree")
    limb(p, [(-2.0, 0, -0.2), (-2.25, 0.05, 1.3), (-1.75, 0, 2.7), (-0.3, -0.05, 3.55), (1.2, 0, 3.05), (1.95, 0.05, 1.7), (2.05, 0, -0.2)], [0.62, 0.5, 0.5, 0.46, 0.4, 0.36, 0.42], 30, 20, 4, 0.35, 0.8, 3)
    limb(p, [(-1.6, 0, 2.8), (-2.2, 0.2, 3.9), (-2.1, 0.4, 5.0)], [0.32, 0.24, 0.13], 8, 12, 1.2, 0, 0.3, 5)
    crown(p, [((-2.0, 0.3, 5.6), (1.9, 1.7, 1.15)), ((-0.6, 0.5, 5.0), (1.35, 1.2, 0.85)), ((-3.3, 0, 5.0), (1.3, 1.2, 0.85))], 84, 0.42)
    return p


def bush(name, seed):
    p = Piece(name)
    r = np.random.default_rng(seed)
    blobs = [((0, 0, 0.55), (1.25, 1.1, 0.95)), ((1.15, 0.2, 0.35), (0.95, 0.9, 0.72)), ((-1.1, -0.15, 0.4), (1.0, 0.9, 0.8))]
    crown(p, blobs, 58, 0.31, low=rgb("23602E"), mid=rgb("4C9035"), high=rgb("98C544"), wind=0.4)
    return p


# ---- plants -----------------------------------------------------------------
def fern(name, length, fronds, pairs, seed):
    p = Piece(name)
    r = np.random.default_rng(seed)
    for i in range(fronds):
        a = i * TAU / fronds + r.normal(0, 0.16)
        L = length * r.uniform(0.8, 1.12)
        out = np.array([math.cos(a), math.sin(a), 0])
        side = np.array([-out[1], out[0], 0])
        t = np.linspace(0, 1, pairs + 2)
        spine = np.outer(np.sin(t * 1.65) * L * 0.92, out) + np.outer(np.sin(t * 2.45) * L * 0.62, [0, 0, 1])
        tan = unit(np.gradient(spine, axis=0))
        up = unit(np.cross(side, tan))
        up *= np.sign(up[:, 2:3] + 1e-6)
        tone = r.uniform(-0.1, 0.12)
        for k in range(1, pairs + 2):
            w = L * 0.3 * math.sin(math.pi * min(1, 0.16 + 0.86 * (1 - t[k])) ** 0.8) + 0.012
            h = L / pairs * 0.62
            c0, c1 = mix(rgb("3C7A2A"), rgb("9CC93C"), t[k] + tone), mix(rgb("5E9E30"), rgb("CDE25A"), t[k] + tone)
            for s in (-1, 1):
                root = spine[k]
                tip = root + side * s * w + tan[k] * w * 0.42 - up[k] * w * 0.2
                m = (root + tip) / 2 + up[k] * w * 0.1
                v = [root - tan[k] * h * 0.25, m - tan[k] * h * 0.62, tip, m + tan[k] * h * 0.62, m]
                f = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)] if s > 0 else [(1, 0, 4), (2, 1, 4), (3, 2, 4), (0, 3, 4)]
                n = unit(np.array([up[k] - side * s * 0.25] * 5) + [0, 0, 0.5])
                p.add("Leaf", v, f, [c0, c0, c1, c1, (c0 + c1) / 2], t[k] ** 1.5, None, n)
        w = 0.014 * (1.2 - t)[:, None]
        v = np.vstack([spine - side * w, spine + side * w])
        m = len(t)
        f = [q for k in range(m - 1) for q in ((k, m + k, m + k + 1), (k, m + k + 1, k + 1))]
        p.add("Leaf", v, f, rgb("7DA33A"), np.tile(t ** 1.5, 2), None, np.vstack([up, up]))
    return p


def blade(p, base, out, length, width, rise, droop, low, high, rows=5, wind=1.0, fold=0.22):
    t = np.linspace(0, 1, rows)
    out = unit(out); side = np.array([-out[1], out[0], 0])
    spine = np.asarray(base) + np.outer(t * length * (0.6 + 0.4 * t), out) + np.outer(rise * np.sin(t * 2.2) - droop * t ** 3, [0, 0, 1])
    w = width * np.sin(math.pi * np.clip(t * 0.93 + 0.07, 0, 1)) ** 0.75
    tan = unit(np.gradient(spine, axis=0)); up = unit(np.cross(tan, side)); up *= np.sign(up[:, 2:3] + 1e-6)
    v = np.stack([spine - side * w[:, None] + up * (w * fold)[:, None], spine, spine + side * w[:, None] + up * (w * fold)[:, None]], 1).reshape(-1, 3)
    n = np.stack([up + side * 0.3, up, up - side * 0.3], 1).reshape(-1, 3)
    c = np.repeat(mix(low, high, t), 3, 0)
    c[1::3] = np.clip(c[1::3] * 1.12, 0, 1)
    p.add("Leaf", v, grid(rows, 3), c, np.repeat(t ** 1.6, 3) * wind, None, n)


def broad():
    p = Piece("BroadPlant")
    for i in range(9):
        a = i * 2.4
        inner = i >= 6
        blade(p, (0, 0, 0), (math.cos(a), math.sin(a), 0), 0.5 if inner else 0.8, 0.17, 0.62 if inner else 0.42, 0.05 if inner else 0.3, rgb("2C6B30"), rgb("6FB03C"), 6)
    return p


def flowers(name, petal, inner, seed):
    p = Piece(name)
    r = np.random.default_rng(seed)
    for i in range(7):
        a = r.uniform(0, TAU)
        blade(p, (0, 0, 0), (math.cos(a), math.sin(a), 0), 0.24, 0.05, 0.16, 0.06, rgb("35752F"), rgb("7DB63E"), 4)
    for i in range(4):
        a = i * TAU / 4 + r.uniform(-0.3, 0.3)
        foot = np.array([math.cos(a), math.sin(a), 0]) * 0.05
        head = np.array([math.cos(a) * r.uniform(0.12, 0.24), math.sin(a) * r.uniform(0.12, 0.24), r.uniform(0.24, 0.42)])
        v, f, *_ = tube(curve([foot, (foot + head) / 2 + [0, 0, 0.05], head], 4), [0.009] * 4, 4)
        p.add("Leaf", v, f, rgb("5F9A35"), v[:, 2] * 2)
        face = unit(np.array([math.cos(a) * 0.45, math.sin(a) * 0.45 - 0.35, 1]))
        x = unit(np.cross(face, [0.2, 1, 0])); y = np.cross(face, x)
        s = r.uniform(0.075, 0.1)
        for k in range(5):
            b = k * TAU / 5 + i
            d = math.cos(b) * x + math.sin(b) * y; e = np.cross(face, d)
            v = [head, head + d * s * 0.55 - e * s * 0.42 + face * s * 0.1, head + d * s * 1.02 - e * s * 0.24 + face * s * 0.02, head + d * s * 1.02 + e * s * 0.24 + face * s * 0.02, head + d * s * 0.55 + e * s * 0.42 + face * s * 0.1]
            c = [inner, petal, np.clip(petal * 1.06, 0, 1), np.clip(petal * 1.06, 0, 1), petal]
            p.add("Leaf", v, [(0, 1, 2), (0, 2, 3), (0, 3, 4)], c, 0.8, None, [face + d * 0.15] * 5)
        d, f = ico(0)
        p.add("Leaf", head + face * s * 0.12 + d * s * 0.24, f, rgb("F5B92E"), 0.8)
    return p


def grass():
    p = Piece("GrassPatch")
    r = np.random.default_rng(11)
    for i in range(16):
        at = np.append(r.uniform(-0.55, 0.55, 2), 0)
        for k in range(6):
            a = r.uniform(0, TAU); d = np.array([math.cos(a), math.sin(a), 0]); e = np.array([-d[1], d[0], 0])
            h, w = r.uniform(0.08, 0.19), 0.017
            b = at + d * 0.03
            v = [b - e * w, b + e * w, b + d * h * 0.35 - e * w * 0.6 + [0, 0, h * 0.7], b + d * h * 0.35 + e * w * 0.6 + [0, 0, h * 0.7], b + d * h * 0.75 + [0, 0, h]]
            tint = r.uniform(-0.12, 0.12)
            c = mix(rgb("5FA02F"), rgb("B9D94A"), np.array([0, 0, 0.6, 0.6, 1]) + tint)
            p.add("Leaf", v, [(0, 1, 3), (0, 3, 2), (2, 3, 4)], c, [0, 0, 0.5, 0.5, 1], None, [[0, 0, 1] + d * 0.25] * 5)
    return p


def rock(name, radii, seed, moss=0.55):
    p = Piece(name)
    d, f = ico(2)
    cut = d + 0.0
    r = np.random.default_rng(seed)
    for _ in range(7):
        q = unit(r.normal(size=3)); over = np.maximum(cut @ q - r.uniform(0.68, 0.86), 0)
        cut -= np.outer(over * 0.85, q)
    v = cut * (1 + 0.06 * lumps(d, seed, 3))[:, None] * radii + [0, 0, radii[2] * 0.42]
    c = mix(rgb("9A9590"), rgb("D8D2C6"), 0.5 + 0.35 * d[:, 2] + 0.3 * lumps(d, seed, 5))
    m = smooth((d[:, 2] - 1 + moss + 0.22 * lumps(d, seed + 2, 5)) * 5)
    p.add("Stone", v, f, mix(c, mix(MOSS, MOSSLIT, d[:, 2] + 0.2 * lumps(d, 5, 8)), m), m, v[:, :2] * 0.6 + v[:, 2:] * 0.5)
    return p


# ---- bridge -----------------------------------------------------------------
BANDS = [(0.0, 1.0)]


def board(p, x0, x1, y0, y1, z0, z1, seed, ragged=0, tone=1.0):
    """A worn plank along X with rounded edges. ragged pushes one long edge about in Y."""
    r = np.random.default_rng(seed)
    n = 13
    x = np.linspace(x0, x1, n)
    h, d, b = z1 - z0, y1 - y0, min(z1 - z0, y1 - y0) * 0.2
    ring = np.array([(0, b), (b * 0.3, b * 0.3), (b, 0), (d - b, 0), (d - b * 0.3, b * 0.3), (d, b), (d, h - b), (d - b * 0.3, h - b * 0.3), (d - b, h), (b, h), (b * 0.3, h - b * 0.3), (0, h - b), (0, b)])
    wob = np.interp(x, np.linspace(x0, x1, 6), r.normal(0, 0.008, 6))
    low, high = BANDS[seed % len(BANDS)]
    rows = []
    for i in range(n):
        e = min(i, n - 1 - i)
        sq = 1 if e else 0.86
        y = (ring[:, 0] - d / 2) * sq + d / 2 + y0 + wob[i]
        z = (ring[:, 1] - h / 2) * sq + h / 2 + z0
        rows.append(np.column_stack([np.full(len(ring), x[i]), y, z]))
    v = np.array(rows)
    if ragged:
        far = (ring[:, 0] > d / 2)
        v[:, far, 1] += (np.interp(x, np.linspace(x0, x1, 9), r.uniform(-0.25, 1, 9)) * ragged)[:, None]
    around = np.cumsum(np.concatenate([[0], np.linalg.norm(np.diff(ring, axis=0), axis=1)]))
    vv = low + (high - low) * (0.08 + 0.84 * np.abs(((around / 0.34) % 2) - 1))
    uv = np.stack([np.repeat((x - x0)[:, None] / 1.9 + seed * 0.37, len(ring), 1), np.repeat(vv[None], n, 0)], -1)
    m = len(ring)
    f = grid(n, m)
    v, uv = v.reshape(-1, 3), uv.reshape(-1, 2)
    c = np.full((len(v), 3), tone * r.uniform(0.86, 1.05)) * [1, 0.98, 0.95]
    edge = np.tile(np.isin(np.arange(m), [0, 1, 2, 3, 4, 5, 12]), n)
    c[edge] *= 0.72
    f = f[:, ::-1]
    p.add("Timber", v, f, c, 0, uv)
    for end, i in ((-1, 0), (1, n - 1)):
        w = v[i * m:(i + 1) * m - 1]
        cv = np.vstack([w.mean(0) + [end * 0.012, 0, 0], w])
        cf = [(0, 1 + k, 1 + (k + 1) % (m - 1)) if end > 0 else (0, 1 + (k + 1) % (m - 1), 1 + k) for k in range(m - 1)]
        p.add("Timber", cv, cf, rgb("F2D2A0") * tone, 0.45, np.tile([[0.3, (low + high) / 2]], (len(cv), 1)), np.tile([end, 0, 0.15], (len(cv), 1)))


def rope(p, points, radius=0.028, segs=6, n=None):
    path = np.asarray(points, float) if n is None else curve(points, n)
    v, f, T, S, _ = tube(path, [radius] * len(path), segs, lambda T, S: 1 + 0.0 * T)
    strand = 0.5 + 0.5 * np.sin(T * 1 + S * 95)
    p.add("Timber", v, f, mix(rgb("9C6F3B"), rgb("E9C27F"), strand), 1, None, weld(v, f, segs))


def post(p, x, y, z0, z1, radius, seed):
    path = np.linspace((x, y, z0), (x + 0.02, y - 0.01, z1), 9)
    rad = radius * np.array([1.06, 1.03, 1, 0.99, 1, 0.98, 1, 1.0, 0.9])
    path[-2, 2] = z1 - 0.045
    v, f, T, S, _ = tube(path, rad, 14, lambda T, S: 1 + 0.03 * np.sin(5 * T + seed) + 0.018 * np.sin(11 * T))
    low, high = BANDS[seed % len(BANDS)]
    uv = np.column_stack([S / 1.9 + seed * 0.21, low + (high - low) * (0.06 + 0.88 * np.abs((T / TAU * 4) % 2 - 1))])
    p.add("Timber", v, f, np.array([0.8, 0.74, 0.7]), 0, uv, weld(v, f, 14))
    top = v[-15:-1]
    p.add("Timber", np.vstack([top.mean(0) + [0, 0, 0.022], top]), [(0, 1 + k, 1 + (k + 1) % 14) for k in range(14)], [rgb("F6DBAE")] + [rgb("D6A768")] * 14, 0.9, None, np.tile([0, 0, 1.0], (15, 1)))
    a = np.linspace(0, TAU * 4, 45)
    h = z1 - 0.34
    rope(p, np.column_stack([x + np.cos(a) * (radius + 0.018), y + np.sin(a) * (radius + 0.018), h + a / TAU * 0.05]), 0.03, 5)


def deck(name, sign):
    """Pivot at the deck's center line. Local +Y in Blender points to Unity -Z, so the broken side is flipped by sign."""
    p = Piece(name)
    s = -sign
    rows = [(-0.54, -0.28), (-0.27, 0.0), (0.01, 0.27)]
    for i, (a, b) in enumerate(rows):
        lo, hi = sorted((a * s, b * s))
        board(p, -1.65, 1.65, lo, hi, -0.13, 0.02, 3 * i + (sign > 0), 0, 1)
    # Three snapped boards leave a window onto the water between them.
    r = np.random.default_rng(5 + sign)
    for i, (x0, x1, reach) in enumerate([(-1.65, -0.72, 0.62), (-0.76, 0.42, 0.44), (0.36, 1.65, 0.7)]):
        lo, hi = sorted((0.28 * s, (reach - 0.14) * s))
        q = Piece("tmp")
        board(q, x0, x1, 0, reach - 0.4, -0.13, 0.018, 9 + i + (sign > 0), 0.13, 0.94)
        for v, f, n, c, uv in zip(q.v, q.f, q.n, q.c, q.uv):
            w, m = v.copy(), n.copy()
            w[:, 1] = (w[:, 1] + 0.28) * s; m[:, 1] *= s
            g = f - f.min() if False else f
            base = g.min()
            p.add("Timber", w, (g - base) if s > 0 else (g - base)[:, ::-1], c[:, :3], c[:, 3], uv, m)
    for x in (-1.2, 0.05, 1.25):
        lo, hi = sorted((-0.54 * s, 0.62 * s))
        path = np.array([(x, lo, -0.23), (x, (lo + hi) / 2, -0.22), (x, hi, -0.24)])
        v, f, T, S, _ = tube(path, [0.09, 0.1, 0.085], 8)
        p.add("Timber", v, f, [0.55, 0.5, 0.48], 0, np.column_stack([S / 1.9, 0.1 + 0.05 * np.sin(T)]), weld(v, f, 8))
    for x in (-1.49, 1.49):
        post(p, x, 0.0, -0.9, 1.08, 0.125, 2 + int(x > 0))
        post(p, x, -0.62 * s, -0.4, 0.95, 0.1, 5 + int(x > 0))
        rope(p, [(x, 0, 0.8), (x, -0.31 * s, 0.67), (x, -0.62 * s, 0.68)], 0.028, 6, 9)
        rope(p, [(x, 0, 0.8), (x * 0.99, 0.16 * s, 0.6), (x * 0.985, 0.2 * s, 0.32)], 0.025, 6, 7)
    return p


def stack():
    p = Piece("PlankStack")
    for j in range(3):
        for i in range(3):
            board(p, -0.9, 0.9, -0.55 + i * 0.37, -0.2 + i * 0.37, 0.05 + j * 0.17, 0.2 + j * 0.17, i + 3 * j, 0, 1)
    # The same teal ties appear on the work board and the repaired deck.
    for x in (-0.5, 0.5):
        strap(p, [(x, -0.57, 0.04), (x, -0.57, 0.555), (x, 0.56, 0.555), (x, 0.56, 0.04)], 0.13)
    return p


def strap(p, corners, width, tone="1F7376"):
    """A flat woven band folded around square corners in the YZ plane."""
    pts = np.array(corners, float)
    rows = []
    for q in pts:
        out = np.array([0, np.sign(q[1]) * 0.012, 0.012 if q[2] > 0.1 else 0])
        for dx in (-width / 2, width / 2):
            rows.append(q + out + [dx, 0, 0])
    v = np.array(rows)
    f = []
    for i in range(len(pts) - 1):
        a, b, c, d = 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 3
        f += [(a, b, d), (a, d, c), (a, d, b), (a, c, d)][:2]
    p.add("Timber", v, f, rgb(tone), 1)


def cover():
    p = Piece("PlankCover")
    v, uvw = [], []
    th = np.linspace(0, 1, 15); xs = np.linspace(-0.62, 0.66, 11)
    prof = curve([(-0.67, 0.12), (-0.64, 0.42), (-0.52, 0.64), (0, 0.68), (0.5, 0.64), (0.62, 0.42), (0.65, 0.14)], 15)
    for x in xs:
        for k, (y, z) in enumerate(prof):
            v.append((x + 0.05 * math.sin(k * 0.9), y, z + 0.018 * math.sin(x * 9 + k)))
    v = np.array(v)
    f = grid(len(xs), 15)[:, ::-1]
    c = mix(rgb("1F6A6C"), rgb("3F9A94"), 0.5 + 0.5 * lumps(v, 2, 6))
    p.add("Timber", v, f, c, 1)
    for x in (-0.36, 0.36):
        loop = [(x, y * 1.03, z + 0.025) for y, z in prof]
        rope(p, loop, 0.026, 6)
    return p


def deck_plank(name, depth, seed):
    """One countable plank across the walkway. Its top is the walking surface."""
    p = Piece(name)
    board(p, -1.36, 1.36, -depth / 2, depth / 2, -0.12, 0.015, seed, 0, 1.12)
    return p


def deck_band():
    """1 m of teal tie, stretched along each group of planks."""
    p = Piece("DeckBand")
    x = np.array([-0.075, -0.07, 0.07, 0.075]); z = np.array([0.012, 0.03, 0.03, 0.012])
    v = np.array([(a, y, h) for y in (-0.5, 0.5) for a, h in zip(x, z)])
    p.add("Timber", v, grid(2, 4), rgb("1F7376"), 1)
    return p


def beams():
    """Fresh logs under the repaired span."""
    p = Piece("DeckBeams")
    for i, x in enumerate((-0.95, 0.95)):
        path = np.array([(x, -2.3, -0.24), (x + 0.02, 0, -0.22), (x, 2.3, -0.24)])
        v, f, T, S, _ = tube(path, [0.1, 0.11, 0.1], 10)
        p.add("Timber", v, f, [0.62, 0.56, 0.52], 0, np.column_stack([S / 1.9, 0.1 + 0.05 * np.sin(T)]), weld(v, f, 10))
    return p


def sign():
    p = Piece("WorkBoard")
    for i, x in enumerate((-0.6, 0.6)):
        path = np.linspace((x * 1.06, 0.06, -0.1), (x, 0.06, 1.42), 6)
        v, f, T, S, _ = tube(path, [0.075, 0.07, 0.068, 0.068, 0.066, 0.055], 10, lambda T, S: 1 + 0.05 * np.sin(4 * T + i))
        low, high = BANDS[i % len(BANDS)]
        p.add("Timber", v, f, [0.72, 0.66, 0.62], 0, np.column_stack([S / 1.9, low + (high - low) * (0.1 + 0.8 * np.abs(T / math.pi - 1))]), weld(v, f, 10))
    board(p, -0.8, 0.8, -0.05, 0.03, 0.52, 0.65, 1)
    board(p, -0.8, 0.8, -0.05, 0.03, 1.27, 1.4, 2)
    for i, x in enumerate((-0.74, 0.74)):
        q = Piece("tmp"); board(q, 0.6, 1.32, -0.045, 0.025, -0.06, 0.06, 4 + i)
        base = 0
        for v, f, n, c, uv in zip(q.v, q.f, q.n, q.c, q.uv):
            w = np.column_stack([x + v[:, 2], v[:, 1], v[:, 0]]); m = np.column_stack([n[:, 2], n[:, 1], n[:, 0]])
            p.add("Timber", w, (f - f.min())[:, ::-1], c[:, :3], c[:, 3], uv, m)
    v = np.array([(-0.7, -0.012, 0.62), (0.7, -0.012, 0.62), (0.7, -0.012, 1.3), (-0.7, -0.012, 1.3)])
    p.add("Timber", v, [(0, 1, 2), (0, 2, 3)], rgb("F4E6C4"), 1)
    p.add("Timber", v + [0, 0.03, 0], [(0, 2, 1), (0, 3, 2)], rgb("C9A873"), 1)
    return p


def example():
    p = Piece("BoardExample")
    for i in range(3):
        board(p, -0.52, 0.52, -0.06, -0.02, 0.76 + i * 0.145, 0.885 + i * 0.145, i, 0, 1)
    for x in (-0.27, 0.27):
        v = np.array([(x - 0.045, -0.068, 0.73), (x + 0.045, -0.068, 0.73), (x + 0.045, -0.068, 1.21), (x - 0.045, -0.068, 1.21)])
        p.add("Timber", v, [(0, 1, 2), (0, 2, 3)], rgb("1F7376"), 1)
    return p


def basket():
    p = Piece("Basket")
    n = 22
    z = np.linspace(0, 0.3, 10)
    path = np.column_stack([z * 0, z * 0, z])
    v, f, T, S, _ = tube(path, 0.2 + 0.06 * np.sin(z / 0.3 * 1.7), n, lambda T, S: 1 + 0.035 * np.sin(T * 11) * np.sign(np.sin(S * 28)))
    t = 0.5 + 0.5 * np.sin(T * 11) * np.sign(np.sin(S / 0.3 * 28))
    p.add("Timber", v, f, mix(rgb("A9743A"), rgb("E8BD74"), t), 1, None, weld(v, f, n))
    p.add("Timber", v, f[:, ::-1], rgb("6B4526"), 1, None, -weld(v, f, n))
    a = np.linspace(0, TAU, 19)
    rope(p, np.column_stack([np.cos(a) * 0.26, np.sin(a) * 0.26, a * 0 + 0.3]), 0.028, 6)
    a = np.linspace(0, math.pi, 13)
    rope(p, np.column_stack([np.cos(a) * 0.25, a * 0, 0.3 + np.sin(a) * 0.28]), 0.02, 6)
    return p


# ---- river and distance -----------------------------------------------------
def bank(name, seed):
    """4 m strip. Local Y = 0 is the grass edge and the water side faces Blender -Y."""
    p = Piece(name)
    r = np.random.default_rng(seed)
    x = np.linspace(-2, 2, 21); t = np.linspace(0, 1, 7)
    prof = np.array([(0.35, 0.0), (0.12, 0.015), (-0.03, -0.03), (-0.13, -0.16), (-0.12, -0.36), (-0.06, -0.58), (0, -0.85)])
    v = np.array([(a, y + 0.05 * math.sin(a * math.pi) * (k > 0) + 0.035 * math.sin(a * TAU + k), z) for k, (y, z) in enumerate(prof) for a in x])
    k = np.repeat(np.arange(7), 21)
    c = mix(rgb("86B93C"), rgb("7A5A3E"), smooth((k - 2.2) / 1.6))
    c = mix(c, MOSSLIT, (k == 2) * 0.35)
    f = grid(7, 21)[:, ::-1]
    p.add("Stone", v, f if True else f, c, 1)
    face = np.cross(v[f[0][1]] - v[f[0][0]], v[f[0][2]] - v[f[0][0]])
    if face[2] < 0:
        p.f[-1] = p.f[-1][:, ::-1]; p.n[-1] = -p.n[-1]
    for i in range(5):
        a = -1.6 + i * 0.8 + r.uniform(-0.2, 0.2)
        q = rock("tmp", np.array([r.uniform(0.28, 0.5), r.uniform(0.22, 0.32), r.uniform(0.22, 0.4)]), seed * 10 + i, 0.4)
        for v, f, n, c, uv in zip(q.v, q.f, q.n, q.c, q.uv):
            p.add("Stone", v + [a, -0.2 - r.uniform(0, 0.12), -0.52], f - f.min(), c[:, :3], c[:, 3], uv, n)
    return p


def ridge(name, width, height, seed, low, high):
    p = Piece(name)
    r = np.random.default_rng(seed)
    n = int(width / 2.1)
    for row in range(3):
        for i in range(n):
            x = -width / 2 + (i + 0.5 * (row % 2)) * width / n
            top = height * (0.55 + 0.45 * math.sin(x * 0.17 + seed) * math.cos(x * 0.07)) * (0.55 + 0.23 * row)
            s = r.uniform(1.5, 2.3)
            blob(p, (x, row * 2.2, top), (s * 1.15, s, s * 0.8), 1, low, high, 0.13, 5, seed + i + 9 * row, 0)
    x = np.linspace(-width / 2 - 1, width / 2 + 1, 14)
    top = height * 0.8 * (0.55 + 0.45 * np.sin(x * 0.17 + seed) * np.cos(x * 0.07))
    v = np.vstack([np.column_stack([x, x * 0 + 1, x * 0 - 1]), np.column_stack([x, x * 0 + 2.5, top])])
    p.add("Leaf", v, grid(2, 14), low, 0)
    return p


def cliff():
    p = Piece("WaterfallCliff")
    x = np.linspace(-9, 9, 37); z = np.linspace(-1, 12, 20)
    X, Z = np.meshgrid(x, z)
    q = np.column_stack([X.ravel(), Z.ravel(), Z.ravel() * 0])
    gap = np.exp(-(X / 1.35) ** 2)
    Y = 1.6 * np.abs(X) ** 1.25 * 0.18 - 2.2 * (1 - gap) + Z * 0.14 + 0.55 * lumps(q, 4, 1.1).reshape(X.shape) + 0.35 * np.sin(X * 2.1 + 0.4 * Z)
    edge = np.clip((np.abs(X) - 6) / 3, 0, 1)
    H = Z * (1 - 0.55 * edge ** 2) + 0.5 * np.sin(X * 0.9) * (Z / 12)
    v = np.column_stack([X.ravel(), Y.ravel(), H.ravel()])
    c = mix(rgb("6E8E96"), rgb("A9BDB6"), 0.5 + 0.5 * lumps(v, 8, 1.6))
    c = mix(c, rgb("6FA857"), smooth((lumps(v, 12, 0.9) + (Z.ravel() / 12) * 0.9 - 0.35) * 2.2))
    f = grid(20, 37)
    p.add("Stone", v, f, c, 1)
    if p.n[-1][:, 1].mean() > 0:
        p.f[-1] = p.f[-1][:, ::-1]; p.n[-1] = -p.n[-1]
    for i, a in enumerate(np.linspace(-8, 8, 11)):
        if abs(a) > 1.4:
            e = max(0, (abs(a) - 6) / 3)
            blob(p, (a, 1.0, 12.2 * (1 - 0.55 * e * e)), (1.7, 1.5, 1.15), 1, rgb("3B7F55"), rgb("9CCB62"), 0.12, 5, i, 0)
    return p


def fall():
    p = Piece("Waterfall")
    t = np.linspace(0, 1, 14); x = np.linspace(-1, 1, 7)
    v = np.array([(a * (0.85 + 0.35 * k), 0.5 - 1.7 * min(1, k * 3) ** 0.6 - 0.35 * k - 0.12 * (1 - a * a), 11.8 - 12.6 * k + 0.0 * a) for k in t for a in x])
    uv = np.array([((a + 1) / 2, 1 - k) for k in t for a in x])
    f = grid(14, 7)
    p.add("Water", v, f, 1, 1, uv)
    if p.n[-1][:, 1].mean() > 0:
        p.f[-1] = p.f[-1][:, ::-1]; p.n[-1] = -p.n[-1]
    return p


# ---- Blender scene ----------------------------------------------------------
TEX = {"Bark": "Bark.png", "Stone": "Stone.png", "Timber": "Timber.png"}


def material(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 0.85
    paint = nt.nodes.new("ShaderNodeVertexColor"); paint.layer_name = "Paint"
    gamma = nt.nodes.new("ShaderNodeGamma"); gamma.inputs[1].default_value = 2.2
    nt.links.new(paint.outputs[0], gamma.inputs[0])
    if name in TEX:
        im = nt.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(str(HERE / "textures" / TEX[name]), check_existing=True)
        mul = nt.nodes.new("ShaderNodeMixRGB"); mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
        nt.links.new(im.outputs[0], mul.inputs[1]); nt.links.new(gamma.outputs[0], mul.inputs[2])
        cover = nt.nodes.new("ShaderNodeMixRGB")
        nt.links.new(paint.outputs[1], cover.inputs[0]); nt.links.new(mul.outputs[0], cover.inputs[1]); nt.links.new(gamma.outputs[0], cover.inputs[2])
        nt.links.new(cover.outputs[0], b.inputs["Base Color"])
    else:
        nt.links.new(gamma.outputs[0], b.inputs["Base Color"])
    return m


def textures():
    """Correct the shared prototypes toward Forest A and record each plank's row in the atlas."""
    global BANDS
    shared = HERE.parents[1] / "Shared" / "textures"

    def load(n):
        im = bpy.data.images.load(str(shared / n)); w, h = im.size
        a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a)
        return a.reshape(h, w, 4)

    def save(a, n):
        h, w = a.shape[:2]
        im = bpy.data.images.new(n, w, h); im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel())
        im.filepath_raw = str(HERE / "textures" / n); im.file_format = "PNG"; im.save()

    def tune(a, mean, contrast, sat):
        c = a[..., :3]; g = c.mean(-1, keepdims=True)
        c = g + (c - g) * sat
        a[..., :3] = (c - c.mean((0, 1))) * contrast + rgb(mean)
        return a
    planks = load("WornBridgePlanks_BaseColor.png")
    line = planks[..., :3].mean((1, 2)); cut = np.where(line < line.mean() - 2.2 * line.std())[0]
    edges = [int(g.mean()) for g in np.split(cut, np.where(np.diff(cut) > 12)[0] + 1)]
    BANDS = [((a + 12) / 1024, (b - 12) / 1024) for a, b in zip(edges, edges[1:]) if b - a > 60] or BANDS
    save(tune(planks, "B98350", 1.0, 0.62), "Timber.png")
    save(tune(load("TwistingBark_BaseColor.png"), "94603F", 1.05, 0.78), "Bark.png")
    save(tune(load("GreyRiverStone_BaseColor.png"), "A9A6A0", 1.5, 0.8), "Stone.png")
    save(tune(load("SandyPath_BaseColor.png"), "DDAE80", 1.35, 0.72), "Path.png")
    save(tune(load("ShortGrass_BaseColor.png"), "74A83E", 0.8, 0.85), "Grass.png")
    print("BANDS", len(BANDS))


def everything():
    return [hero("HeroTreeA", 1.0, 1), hero("HeroTreeB", -0.8, 4), arch(), mid(), far(), bush("BushA", 1), bush("BushB", 2),
            fern("FernLarge", 0.95, 9, 9, 1), fern("FernSmall", 0.55, 7, 7, 2), broad(),
            flowers("FlowersCoral", rgb("F2705A"), rgb("D9503F"), 1), flowers("FlowersCream", rgb("FFF4DC"), rgb("F2DDA8"), 2), grass(),
            rock("RockLarge", np.array([0.75, 0.6, 0.5]), 1), rock("RockMedium", np.array([0.45, 0.4, 0.32]), 2), rock("RockSmall", np.array([0.2, 0.17, 0.11]), 3, 0.2),
            deck("NearDeck", 1), deck("FarDeck", -1), stack(), cover(), deck_plank("DeckPlankBroad", 0.6, 1), deck_plank("DeckPlankNarrow", 0.29, 4), deck_band(), beams(), sign(), example(), basket(), bank("BankA", 1), bank("BankB", 2),
            ridge("RidgeNear", 46, 9, 2, rgb("3C7F5C"), rgb("93C56E")), ridge("RidgeFar", 60, 13, 5, rgb("5B9A94"), rgb("9BCBB0")), cliff(), fall()]


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    textures()
    print(f"{'piece':16}{'tris':>7}  size (m)")
    for p in everything():
        ob = p.build()
        print(f"{p.name:16}{len(ob.data.polygons):7}  {tuple(round(x, 2) for x in ob.dimensions)} {p.slots}")
        bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=str(HERE / "fbx" / (p.name + ".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                                 apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", colors_type="LINEAR", bake_anim=False, path_mode="RELATIVE")
    preview()
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "Kit.blend"))


def preview():
    sc = bpy.context.scene
    x, row, y = 0, 0, 0
    small = {"FernLarge", "FernSmall", "BroadPlant", "FlowersCoral", "FlowersCream", "GrassPatch", "RockLarge", "RockMedium", "RockSmall", "NearDeck", "FarDeck", "PlankStack", "PlankCover", "DeckPlankBroad", "DeckPlankNarrow", "DeckBand", "DeckBeams", "WorkBoard", "BoardExample", "Basket", "BankA", "BankB"}
    groups = {"trees": ["HeroTreeA", "HeroTreeB", "ArchTree", "MidTree", "FarTree", "BushA"], "plants": ["FernLarge", "FernSmall", "BroadPlant", "FlowersCoral", "FlowersCream", "GrassPatch", "RockLarge", "RockMedium", "RockSmall"], "bridge": ["NearDeck", "FarDeck", "PlankStack", "PlankCover", "DeckPlankBroad", "DeckPlankNarrow", "WorkBoard", "BoardExample", "Basket", "BankA"], "distance": ["RidgeNear", "RidgeFar", "WaterfallCliff", "Waterfall"]}
    sun = bpy.data.lights.new("Sun", "SUN"); sun.energy = 4.2; sun.angle = 0.1; sun.color = (1, 0.88, 0.7)
    so = bpy.data.objects.new("Sun", sun); so.rotation_euler = (0.8, -0.35, -0.4); sc.collection.objects.link(so)
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.75, 0.9, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.75
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = "CYCLES"; sc.cycles.samples = 12; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 1100, 420
    cam.data.type = "ORTHO"
    objs = [o for o in sc.objects if o.type == "MESH"]
    for name, items in groups.items():
        for o in objs:
            o.hide_render = o.name not in items
        x = 0; gap = 0.35 if name in ("plants", "bridge") else 0.6
        if name == "distance":
            for i in items:
                bpy.data.objects[i].location = ({"RidgeNear": -34, "RidgeFar": 24, "WaterfallCliff": -1, "Waterfall": -1}[i], 0, 0)
            x, tall = 95, 15
        else:
            tall = 0
            for i in items:
                o = bpy.data.objects[i]; b = np.array(o.bound_box)
                o.location = (x - b[:, 0].min(), 0, 0); x += b[:, 0].max() - b[:, 0].min() + gap; tall = max(tall, b[:, 2].max())
        mid_x = 0 if name == "distance" else x / 2
        cam.data.ortho_scale = max(x + 0.3, (tall + 0.8) * 1100 / 420)
        cam.rotation_euler = (math.radians(74), 0, 0)
        cam.location = (mid_x, -40, tall / 2 + 11.4)
        cam.data.clip_end = 200
        sc.render.filepath = str(HERE / "renders" / (name + ".png")); bpy.ops.render.render(write_still=True)
    for o in objs:
        o.hide_render = False


main()
