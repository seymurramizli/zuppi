"""Keeper. Run in Blender 5.3 with --factory-startup. See ASSET.md.
Sculpt in turnaround pixels (right, back, down), convert once at mesh and rig creation.
Shared resurfacing, atlas, skin, stage and export helpers adapted from build_zuppi.py.
"""

import bpy
import bmesh
import numpy as np
import sys
import math
import random
from math import pi, sin, cos, exp, radians
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from pathlib import Path

HERE = Path(__file__).resolve().parent
TEX, OUT = HERE / "textures", HERE / "renders"
for folder in (TEX, OUT):
    folder.mkdir(exist_ok=True)
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
rng = np.random.default_rng(832)
random.seed(22)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.context.preferences.filepaths.file_preview_type = "NONE"
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.render.fps = 30


def clamp(x):
    return max(0, min(1, x))


def ease(x):
    x = clamp(x)
    return x * x * (3 - 2 * x)


unit = 1.15 / 648


def world(p):
    return V((p[0], p[1], 687 - p[2])) * unit


tiles = dict(
    coat=(9, 430, 1006, 585),
    bib=(9, 9, 395, 400),
    pocket=(424, 9, 260, 152),
    strap=(424, 181, 400, 47),
    limb=(424, 248, 214, 160),
    tail=(658, 249, 352, 159),
    iris=(704, 9, 144, 144),
    nose=(867, 9, 141, 80),
    cream=(867, 105, 60, 50),
    brass=(947, 105, 60, 50),
    smile=(845, 177, 40, 52),
    tongue=(903, 177, 46, 52),
    dark=(966, 177, 40, 52),
)


def uv(name, u, v):
    x, y, w, h = tiles[name]
    return ((x + w * u) / 1024, (y + h * v) / 1024)


def paint():
    albedo = np.zeros((1024, 1024, 4), np.float32)
    normal = np.ones_like(albedo)
    normal[:, :, :2] = 0.5
    albedo[:, :, 3] = 1

    def smooth(k):
        k = np.clip(k, 0, 1)
        return k * k * (3 - 2 * k)

    def mix(a, b, t):
        return np.array(a) + (np.array(b) - a) * t[..., None]

    for name, (x, y, w, h) in tiles.items():
        j, i = np.mgrid[-7 : h + 7, -7 : w + 7]
        u, v = (i + 0.5) / w, (j + 0.5) / h

        def noise(a, b):
            # Bilinear interpolation on a jitter field
            grid = rng.normal(size=(h // b + 32, w // a + 32))
            col, m = np.floor(i / a).astype(int), np.floor(j / b).astype(int)
            p, q = smooth(i / a - col), smooth(j / b - m)
            return ((1 - p) * grid[m, col] + p * grid[m, col + 1]) * (1 - q) + (
                (1 - p) * grid[m + 1, col] + p * grid[m + 1, col + 1]
            ) * q

        grain = noise(1, 1)
        flow = noise(12, 19)
        shift = flow * 1.6 + noise(6, 9) * 0.48
        field = noise(1, 4) + 0.48 * noise(2, 8)
        k = np.floor(shift).astype(int)
        fur = np.take_along_axis(field, (i + k + 7) % field.shape[1], 1) * (
            1 - shift + k
        ) + np.take_along_axis(field, (i + k + 8) % field.shape[1], 1) * (shift - k)
        velvet = 0.084 * fur + 0.014 * flow + 0.043 * grain
        height = 0.38 * fur + 0.068 * grain
        a = np.abs((u - 0.5) * 2 * pi)
        if name == "coat":
            z = 687 - 648 * v
            rad = a * 148
            # Cheek bib rises toward both temples. Feather the boundary into the guard hairs.
            edge = 0.55 * fur + 0.5 * flow + 0.3 * grain
            line = 161 - 26 * np.exp(-((rad / 45) ** 2)) - 13 * np.exp(-(((rad - 113) / 43) ** 2))
            cheek = 1 - ((rad - 89) / 124) ** 2 - ((z - 214) / 74) ** 2
            dist = np.minimum(
                z - line, np.maximum(cheek * 45, np.minimum(296 - z - 0.002 * rad**2, 110 - rad))
            )
            base = mix([114, 65, 38], [152, 93, 60], smooth(v))
            cream = mix([225, 177, 122], [255, 228, 188], smooth((280 - z) / 85))
            color = mix(base, cream, smooth((dist + edge + 3) / 6))
            socket = np.exp(-(((rad - 70) / 34) ** 2) - ((z - 133) / 33) ** 2)
            ao = (
                0.46 * socket
                + 0.22 * np.exp(-(((z - 287) / 22) ** 2))
                + 0.19 * np.exp(-(((z - 643) / 20) ** 2))
            )
            pad = np.hypot((rad - 30) / 45, (z - 173) / 36)
            ao += 0.12 * np.exp(-(((pad - 1) / 0.12) ** 2)) * smooth((z - 172) / 25)
            ao += 0.12 * np.exp(-(((rad - 65) / 12) ** 2) - ((z - 192) / 12) ** 2)
            color *= (1 - ao + velvet * (1.24 - 0.76 * smooth(dist / 6)))[..., None]
        elif name in ("bib", "pocket", "strap"):
            # Woven canvas with an inset row of running stitches around the hem.
            U, Vv = u * w, v * h
            weave = np.sin(U * 2.5 + Vv * 0.55) * np.cos(Vv * 2.6 - U * 0.48)
            d = np.minimum(np.minimum(U, w - U), np.minimum(Vv, h - Vv))
            phase = np.where(np.minimum(U, w - U) < np.minimum(Vv, h - Vv), Vv, U)
            k = 5 if name == "strap" else 11
            stitch = smooth((1.8 - np.abs(d - k))) * smooth(2 + 4 * np.sin(phase * 0.41))
            ridge = np.exp(-(((d - k - 2) / 1.8) ** 2))
            color = mix([138, 36, 26], [171, 48, 38], 0.32 + 0.54 * v)
            color *= (
                1
                + 0.096 * grain
                + 0.018 * flow
                + 0.11 * weave
                - 0.17 * ridge
                - 0.17 * np.exp(-d.clip(0) / 3)
            )[..., None]
            color = mix(color, [250, 147, 106], 0.81 * stitch)
            height = 0.33 * grain + 0.33 * weave + 0.76 * stitch - 0.47 * ridge
        elif name == "iris":
            X, Y = 2 * u - 1, 2 * v - 1
            r = np.hypot(X + 0.153, Y + 0.186)
            theta = np.arctan2(Y, X)
            color = mix([43, 18, 11], [123, 62, 32], smooth(0.5 - Y + 0.06 * np.sin(theta * 53)))
            color = mix(color, [17, 10, 8], smooth((0.59 - r) / 0.035))
            color = mix(color, [26, 12, 10], smooth((r - 0.706) / 0.045))
            color = mix(color, [255, 245, 229], smooth((r - 0.778) / 0.037))
            color = mix(color, [53, 22, 12], smooth((np.hypot(X, Y) - 0.945 + 0.027 * Y) / 0.055))
            height *= 0
        elif name == "nose":
            X, Y = 2 * u - 1, 2 * v - 1
            hole = np.exp(
                -(((np.abs(X) - 0.52 + 0.16 * Y) / 0.099) ** 2) - ((Y + 0.24) / 0.24) ** 2
            )
            color = mix([45, 21, 15], [87, 51, 41], smooth(v))
            color *= (1 - 0.81 * hole + 0.04 * grain)[..., None]
            height = 0.11 * grain - 0.8 * hole
        else:
            c = dict(
                tail=[124, 71, 41],
                limb=[132, 75, 43],
                dark=[94, 49, 30],
                smile=[59, 12, 10],
                tongue=[255, 151, 136],
                brass=[245, 178, 63],
                cream=[255, 231, 190],
            )[name]
            if name == "limb":
                c = mix(c, [91, 52, 36], smooth((v - 0.57) * 16))
            if name == "tail":
                velvet += 0.12 * v - 0.23 * np.exp(-((v / 0.19) ** 2))
            if name in ("brass", "cream", "smile", "tongue"):
                height *= 0.08
                velvet *= 0.1
            color = np.array(c) * (1 + velvet)[..., None]
        region = np.s_[y - 7 : y + h + 7, x - 7 : x + w + 7, :3]
        albedo[region] = np.clip(color / 255, 0, 1)
        dy, dx = np.gradient(height)
        n = np.stack((-dx, -dy, np.ones_like(dx)), axis=2)
        normal[region] = 0.5 + 0.5 * n / np.linalg.norm(n, axis=2, keepdims=True)
    maps = []
    for name, data in [("BaseColor", albedo), ("Normal", normal)]:
        im = bpy.data.images.new("Keeper_" + name, 1024, 1024, alpha=False, is_data=True)
        im.colorspace_settings.name = "Non-Color"
        im.pixels.foreach_set(data.ravel())
        im.filepath_raw = str(TEX / (im.name + ".png"))
        im.file_format = "PNG"
        im.save()
        if name == "BaseColor":
            im.colorspace_settings.name = "sRGB"
        maps.append(im)
    return maps


def material(name, maps, eye):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    tree = mat.node_tree
    bs = tree.nodes.get("Principled BSDF")
    bs.inputs["Roughness"].default_value = 0.22 if eye == 1 else 0.44 if eye else 0.78
    bs.inputs["Specular IOR Level"].default_value = 0.055 if eye else 0.21
    if eye == 2:
        bs.inputs["Metallic"].default_value = 0.55
    if not eye:
        bs.inputs["Sheen Weight"].default_value = 0.114
        bs.inputs["Sheen Roughness"].default_value = 0.58
    for j, im in enumerate(maps[:1] if eye else maps):
        node = tree.nodes.new("ShaderNodeTexImage")
        node.location = (-680, 290 - 345 * j)
        node.image = im
        if j:
            nm = tree.nodes.new("ShaderNodeNormalMap")
            nm.location = (-320, -60)
            nm.inputs["Strength"].default_value = 1.0
            tree.links.new(node.outputs[0], nm.inputs["Color"])
            tree.links.new(nm.outputs[0], bs.inputs["Normal"])
        else:
            tree.links.new(node.outputs[0], bs.inputs["Base Color"])
    return mat


verts, weights, faces, coords, slots = [], [], [], [], []


def point(p, w):
    verts.append(tuple(world(p)))
    weights.append({w: 1} if isinstance(w, str) else w)
    return len(verts) - 1


def face(ids, uvs, slot=0):
    faces.append(ids)
    coords.extend(uvs)
    slots.append(slot)


def strip(rows, tile, closed=True, slot=0):
    """Each entry is (index, u, v). Ring seams are split only in UV space."""
    size = len(rows[0])
    for row, nxt in zip(rows, rows[1:]):
        for a in range(size if closed else size - 1):
            b = (a + 1) % size
            quad = [row[a], row[b], nxt[b], nxt[a]]
            face(
                [p[0] for p in quad],
                [
                    uv(tile, 1 if b == 0 and k in (1, 2) else u, v)
                    for k, (_, u, v) in enumerate(quad)
                ],
                slot,
            )


def spline(knots, t):
    i = min(int(t), len(knots) - 2)
    a, b, c, d = [V(knots[max(0, min(j, len(knots) - 1))]) for j in (i - 1, i, i + 1, i + 2)]
    f = t - i
    return b + 0.5 * f * ((c - a) + f * ((2 * a - 5 * b + 4 * c - d) + f * (3 * (b - c) + d - a)))


def blend(a, b, t):
    return {a: 1 - t, b: t}


# Down, half-width, front and rear radii, depth of the spine.
profiles = [
    (38, 2, 2, 2, 6),
    (42, 38, 37, 37, 6),
    (57, 79, 73, 78, 8),
    (82, 112, 102, 106, 9),
    (112, 133, 119, 126, 10),
    (149, 153, 128, 141, 10),
    (190, 161, 136, 145, 9),
    (224, 152, 137, 134, 8),
    (253, 129, 134, 116, 6),
    (274, 104, 119, 101, 3),
    (289, 102, 96, 101, 0),
    (326, 123, 106, 111, 0),
    (388, 135, 133, 126, 1),
    (439, 150, 149, 141, 1),
    (509, 178, 158, 149, 0),
    (553, 182, 156, 150, 1),
    (589, 175, 146, 139, 4),
    (613, 160, 128, 117, 4),
    (633, 130, 89, 92, 4),
    (646, 15, 18, 25, 4),
]


def volume(t, a):
    z, w, f, b, y = spline(profiles, t)
    c = cos(a)
    x = w * sin(a)
    d = y - (f if c > 0 else b) * c
    if c > 0:

        def fall(cx, cz, rx, rz):
            return exp(-(((abs(x) - cx) / rx) ** 2) - ((z - cz) / rz) ** 2)

        d += c**2 * (
            -7 * fall(62, 110, 46, 33)
            + 17 * fall(63, 142, 44, 20)
            - 18 * fall(91, 183, 63, 37)
            + 22 * fall(0, 218, 127, 24)
            - 20 * fall(0, 171, 64, 28)
            - 34 * fall(31, 177, 34, 26)
            + 4 * fall(0, 192, 5, 19)
            - 12 * fall(0, 261, 78, 23)
        )
    return x, d, z


def sculpt():
    n = 160
    rings = 153
    high = [
        volume(19 * i / (rings - 1), 2 * pi * (j / n - 0.5)) for i in range(rings) for j in range(n)
    ]
    quads = [
        (i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j)
        for i in range(rings - 1)
        for j in range(n)
    ]
    quads.extend([tuple(reversed(range(n))), tuple(range(len(high) - n, len(high)))])
    mesh = bpy.data.meshes.new("Volume")
    mesh.from_pydata(high, [], quads)
    ob = bpy.data.objects.new("Volume", mesh)
    scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    mesh.remesh_voxel_size = 2.6
    bpy.ops.object.voxel_remesh()
    sm = ob.modifiers.new("Polish", "SMOOTH")
    sm.factor = 0.85
    sm.iterations = 6
    bpy.ops.object.modifier_apply(modifier=sm.name)
    tree = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    bpy.data.objects.remove(ob, do_unlink=True)
    bpy.data.meshes.remove(mesh)
    return tree


def front(x, z):
    return tree.ray_cast(V((x, -350, z)), V((0, 1, 0)))[0].y


def surface(a, z):
    origin = V((0, np.interp(z, [p[0] for p in profiles], [p[4] for p in profiles]), z))
    return tree.ray_cast(origin, V((sin(a), -cos(a), 0)))[0]


def skin(z):
    return blend("Body", "Head", ease((310 - z) / 48))


def cap(row, tile, v=0.5, slot=0):
    face(
        row,
        [
            uv(
                tile,
                0.5 + 0.035 * cos(2 * pi * i / len(row)),
                v + 0.035 * sin(2 * pi * i / len(row)),
            )
            for i in range(len(row))
        ],
        slot,
    )


def bridge(rows, tile, values=None, slot=0):
    if values is None:
        values = np.linspace(0.06, 0.94, len(rows))
    strip(
        [[(p, j / len(row), v) for j, p in enumerate(row)] for row, v in zip(rows, values)],
        tile,
        slot=slot,
    )


def sweep(path, seg, tile, frame=(1, 0, 0), slot=0):
    rows = []
    frame = V(frame)
    for i, (p, w, h, bones) in enumerate(path):
        tangent = (path[min(i + 1, len(path) - 1)][0] - path[max(0, i - 1)][0]).normalized()
        across = tangent.cross(frame).normalized()
        frame = across.cross(tangent).normalized()
        rows.append(
            [point(p + frame * (w * cos(a)) + across * (h * sin(a)), bones) for a in angles(seg)]
        )
    bridge(rows, tile, slot=slot)
    cap(rows[0], tile, slot=slot)
    cap(rows[-1], tile, slot=slot)


def angles(n):
    return [2 * pi * i / n for i in range(n)]


# Open four windows in the loft for the oral cavity, left/right shoulders and tail.
half = [
    0,
    0.06,
    0.12,
    0.18,
    0.24,
    0.30,
    0.36,
    0.425,
    0.50,
    0.59,
    0.69,
    0.81,
    0.94,
    1.07,
    1.20,
    1.33,
    1.45,
    pi / 2,
    1.70,
    1.84,
    1.98,
    2.12,
    2.26,
    2.40,
    2.53,
    2.65,
    2.76,
    2.86,
    2.96,
    3.05,
    pi,
]
levels = [
    40,
    44,
    52,
    64,
    78,
    93,
    108,
    120,
    132,
    144,
    154,
    163,
    172,
    181,
    192,
    205,
    219,
    235,
    247,
    257,
    268,
    278,
    286,
    297,
    313,
    334,
    358,
    380,
    400,
    423,
    448,
    476,
    505,
    529,
    553,
    574,
    593,
    608,
]


def body():
    holes = [(-6, 6, 192, 257), (-21, -13, 297, 400), (13, 21, 297, 400), (25, 35, 505, 593)]
    grid = {}

    def idx(j, z):
        j = (j + 30) % 60 - 30
        if (j, z) not in grid:
            a = math.copysign(half[abs(j)], j)
            p = surface(a, z)
            if abs(j) in range(6, 14) and 181 < z < 268:
                # Keep cheek topology outside the rolled edges of the mouth.
                q = ease((z - 181) / 18) * ease((268 - z) / 20)
                x = max(abs(p.x), [60, 68, 76, 84, 92, 100, 108, 116][abs(j) - 6])
                p = p.lerp(V((math.copysign(x, j), front(x, z), z)), q)
            grid[j, z] = point(p, skin(z))
        return grid[j, z]

    for z, h in zip(levels, levels[1:]):
        for j in range(-30, 30):
            if any(
                top <= z < bottom and (left <= j < right or left <= j % 60 < right)
                for left, right, top, bottom in holes
            ):
                continue
            corners = [(j, z), (j + 1, z), (j + 1, h), (j, h)]
            face(
                [idx(*p) for p in corners],
                [
                    uv("coat", 0.5 + math.copysign(half[abs(k)], k) / (2 * pi), (687 - y) / 648)
                    for k, y in corners
                ],
            )
    cap([idx(j, 40) for j in range(-30, 30)], "coat", 0.96)

    def window(bounds):
        left, right, t, b = bounds
        zs = levels[levels.index(t) : levels.index(b) + 1]
        return (
            [idx(j, t) for j in range(left, right)]
            + [idx(right, z) for z in zs[:-1]]
            + [idx(j, b) for j in range(right, left, -1)]
            + [idx(left, z) for z in zs[:0:-1]]
        )

    mouth(window(holes[0]))
    tail(window(holes[3]))
    # Split into haunches across a shared saddle under the pelvis.
    saddle = [point((0, y, 644 - 28 * (y / 115) ** 4), "Body") for y in range(100, -111, -20)]
    for s, side in [(-1, "R"), (1, "L")]:
        ring = [idx(s * j, 608) for j in range(31)] + saddle
        haunch = [ring]
        for z, c, w, d in [
            (623, 80, 79, 108),
            (638, 89, 61, 85),
            (650, 95, 49, 59),
            (657, 96, 38, 42),
        ]:
            row = []
            for j in range(len(ring)):
                a = 2 * pi * (j / len(ring) - 0.116)
                row.append(
                    point(
                        (s * (c + w * sin(a)), 4 - d * cos(a), z),
                        blend("Body", "Foot." + side, ease((z - 608) / 39)),
                    )
                )
            haunch.append(row)
        relax(set(ring[:31] + haunch[1]), haunch, 2)
        bridge(haunch, "coat", [79 / 648, 64 / 648, 49 / 648, 37 / 648, 30 / 648])
        cap(row, "limb", 0.4)
        arm(window(holes[1 if s < 0 else 2]), s, side)
        foot(s, side)


def mouth(edge):
    # Top boundary runs over two full whisker pads. Roll it back into a recessed smile.
    contour = [
        (0, -148, 200),
        (9, -152, 204),
        (18, -151, 207),
        (27, -148, 208),
        (35, -141, 207),
        (42, -127, 204),
        (47, -112, 200),
        (49, -101, 196),
        (47, -101, 205),
        (44, -103, 214),
        (40, -103, 223),
        (36, -106, 231),
        (31, -110, 238),
        (26, -114, 243),
        (20, -119, 246),
        (14, -122, 248),
        (7, -124, 249),
        (0, -125, 249.5),
    ]

    def lip(r, depth):
        row = []
        for j in range(-6, 28):
            i = (j + 17) % 34 - 17
            x, d, z = contour[abs(i)]
            p = (math.copysign(x * r, i), d + depth, 222 + (z - 222) * r)
            row.append(point(p, "Head"))
        return row

    outer = lip(1.14, -6)
    inner = lip(1, 0)
    # Continue the cheek UV into the mouth, even at the lip corners.
    loops = []
    for row in (edge, outer, inner):
        corners = []
        for k in row:
            x, d, h = V(verts[k]) / unit
            corners.append((k, 0.5 + math.atan2(x, 9 - d) / (2 * pi), h / 648))
        loops.append(corners)
    for r, b in zip(loops, loops[1:]):
        for i in range(len(r)):
            q = [r[i - 1], r[i], b[i], b[i - 1]]
            face([v[0] for v in q], [uv("coat", *v[1:]) for v in q])
    rows = [inner, lip(0.95, 6), lip(0.83, 19), lip(0.48, 32)]
    bridge(rows, "smile")
    cap(rows[-1], "smile")
    rows = []
    for r, d in [(0.7, -94), (1, -111), (0.94, -118), (0.67, -122), (0.24, -125)]:
        rows.append(
            [
                point(
                    (
                        28 * r * cos(a),
                        d - 1 * sin(a) * r + 2 * exp(-((cos(a) * r / 0.13) ** 2)),
                        233
                        - 16 * r * sin(a)
                        + 2 * exp(-((cos(a) * r / 0.14) ** 2)) * max(0, sin(a)),
                    ),
                    "Head",
                )
                for a in angles(16)
            ]
        )
    bridge(rows, "tongue")
    for row in (rows[0], rows[-1]):
        cap(row, "tongue")


def relax(ids, rows, passes):
    adj = {i: set() for i in ids}
    for r in faces + [
        [a[j - 1], a[j], b[j], b[j - 1]] for a, b in zip(rows, rows[1:]) for j in range(len(a))
    ]:
        for j, k in enumerate(r):
            if k in adj:
                adj[k].update((r[j - 1], r[(j + 1) % len(r)]))
    for _ in range(passes):
        src = list(verts)
        for k, ns in adj.items():
            verts[k] = tuple(V(src[k]).lerp(sum((V(src[j]) for j in ns), V()) / len(ns), 0.64))


def tail(edge):
    rows = [edge]
    for i, (d, z, w, h) in enumerate(
        [
            (146, 578, 74, 58),
            (163, 607, 72, 60),
            (210, 624, 69, 56),
            (270, 642, 63, 45),
            (305, 646, 57, 41),
            (339, 644, 51, 38),
            (361, 641, 40, 32),
            (375, 637, 24, 22),
            (381, 635, 9, 10),
        ]
    ):
        row = []
        for j in range(len(edge)):
            a = (j - 5) * 2 * pi / len(edge)
            row.append(
                point(
                    (-w * sin(a), d + [26, 25, 22, 14, 5, 0, 0, 0, 0][i] * cos(a), z - h * cos(a)),
                    blend("Body", "Tail", ease((d - 146) / 118))
                    if d < 265
                    else blend("Tail", "Tip", ease((d - 270) / 69)),
                )
            )
        rows.append(row)
    # Relax the attachment across the full boundary, preserving the grounded tip.
    relax(set(edge + rows[1] + rows[2] + rows[3]), rows, 6)
    bridge(rows, "tail")
    cap(rows[-1], "tail")


def arm(edge, s, side):
    if s < 0:
        edge = [edge[(8 - j) % len(edge)] for j in range(len(edge))]
    rows = [edge]
    for x, d, z, w, h in [
        (130, -3, 348, 53, 48),
        (153, -5, 365, 49, 46),
        (175, -6, 385, 46, 42),
        (197, -7, 404, 41, 37),
        (211, -9, 418, 37, 34),
        (222, -11, 429, 38, 34),
        (231, -12, 439, 34, 31),
        (235, -13, 444, 31, 27),
        (238, -14, 448, 25, 23),
        (240, -14, 450, 23, 19),
        (242, -14, 453, 12, 10),
    ]:
        row = []
        for j in range(len(edge)):
            a = (j - 4) * 2 * pi / len(edge)
            b = blend("Arm." + side, "Hand." + side, ease((x - 161) / 57))
            if x <= 153:
                b = blend("Body", "Arm." + side, 0.31 if x < 153 else 0.73)
            row.append(
                point((s * (x + 0.69 * h * cos(a)), d + w * sin(a), z - 0.724 * h * cos(a)), b)
            )
        rows.append(row)
    relax(set(edge + rows[1] + rows[2] + rows[3]), rows, 6)
    bridge(rows, "limb", [0, 0.09, 0.21, 0.34, 0.48, 0.59, 0.66, 0.74, 0.81, 0.88, 0.94, 1])
    cap(row, "dark")
    # Rounded digits from a webbed palm
    for start, end, radius in [
        ((212, -25, 427), (203, -37, 472), 15),
        ((221, -22, 443), (237, -31, 484), 15),
        ((232, -9, 441), (259, -4, 482), 15),
        ((235, 3, 429), (275, 18, 460), 14),
    ]:
        path = []
        for f, r in [(0, 0.6), (0.34, 1), (0.64, 1), (0.83, 0.86), (0.95, 0.57), (1, 0.25)]:
            x, y, z = V(start).lerp(V(end), f)
            path.append((V((s * x, y, z)), radius * r * 1.09, radius * r * 1.06, "Hand." + side))
        sweep(path, 9, "dark", (0, 1, 0))


def foot(s, side):
    rows = []
    for z, w, h, d in [
        (637, 35, 38, 0),
        (644, 49, 59, -8),
        (652, 56, 70, -13),
        (663, 59, 75, -17),
        (677, 58, 75, -17),
        (684, 54, 71, -17),
        (687, 48, 65, -16),
    ]:
        row = []
        for a in angles(20):
            split = exp(-(((abs(sin(a)) - 0.43) / 0.09) ** 2)) * max(0, cos(a)) ** 3
            row.append(
                point(
                    (
                        s * (101 + 6 * cos(a)) + w * sin(a),
                        d - h * cos(a) + 8 * split,
                        z + split * max(0, (676 - z) * 0.22),
                    ),
                    "Foot." + side,
                )
            )
        rows.append(row)
    bridge(rows, "dark")
    for row in (rows[0], rows[-1]):
        cap(row, "dark")
    for j in [-1, 0, 1]:
        path = []
        for d, r in [(-46, 14), (-66, 21), (-86, 19), (-94, 13), (-98, 6)]:
            path.append(
                (V((s * 107 + 34 * j, d + abs(j) * 10, 667)), r * 1.03, min(r, 19), "Foot." + side)
            )
        sweep(path, 9, "dark")


def disk(rings, tile, slot=0):
    for row, nxt in zip(rings, rings[1:]):
        for j in range(len(row)):
            q = [row[j - 1], row[j], nxt[j], nxt[j - 1]]
            face([p[0] for p in q], [uv(tile, *p[1:]) for p in q], slot)
    for row in (rings[0], rings[-1]):
        face([p[0] for p in row], [uv(tile, *p[1:]) for p in row], slot)


def face_detail(s):
    # Place the eyes in the remeshed orbital recesses and bias both irises inwards.
    center = front(s * 64, 132)

    def eye_pos(x, y, d):
        z = 134 + y
        base = front(s * 64 + x, z)
        sphere = center + 0.49 * s * x - 0.12 * y - 0.92 * d
        return V(
            (
                s * 64 + x,
                min(base - d * 0.6, base * (1 - ease((d + 1) / 9)) + sphere * ease((d + 1) / 9)),
                z,
            )
        )

    rings = []
    for r, d, c in [
        (26, -17, 1),
        (25, 0, 1),
        (23.5, 3, 0.98),
        (22, 6, 0.94),
        (20, 9, 0.85),
        (16, 12, 0.68),
        (10, 14, 0.43),
        (4, 15, 0.17),
    ]:
        row = []
        for a in angles(24):
            x, y = cos(a), sin(a)
            p = eye_pos(r * x * 0.97, r * y, d)
            if d < 0:
                p.y = center + 0.49 * s * r * x - 0.35 * r * y + 37
            row.append((point(p, "Head"), 0.5 + 0.5 * s * x * c, 0.5 - 0.5 * y * c))
        rings.append(row)
    disk(rings, "iris", 1)
    for x, y, r in [(6 - s * 3, -4, 3.4), (-4 - s * 3, -9, 1.15)]:
        path = [
            (eye_pos(x, y, d), r * f, r * f, "Head")
            for d, f in [(11, 0.6), (14.5, 1), (15.6, 0.58)]
        ]
        sweep(path, 8, "cream", slot=1)
    path = []
    for i in range(13):
        t = i / 12
        x = s * (43 + 48 * t)
        z = 77 - 11 * t + 29 * t * t
        r = 6.4 * (1 - 0.89 * t**2) * min(1, 0.24 + 7 * t)
        path.append((V((x, front(x, z) - 2, z)), r, r, "Head"))
    sweep(path, 8, "dark", (0, 1, 0))
    # Concha with a rolled rim, recessed center and softly swept back.
    rows = []
    for r, d in [
        (0.29, 25),
        (0.76, 19),
        (1, 5),
        (0.99, -8),
        (0.84, -19),
        (0.64, -23),
        (0.5, -18),
        (0.38, -9),
        (0.15, -5),
    ]:
        row = []
        for a in angles(16):
            x = 32 * r * cos(a)
            row.append(
                point(
                    (
                        s * (121 + 0.71 * x - 0.70 * d),
                        47 + 0.70 * x + 0.71 * d,
                        98 + 35 * r * sin(a) + 0.13 * x,
                    ),
                    "Head",
                )
            )
        rows.append(row)
    bridge(rows, "limb", [0, 0.1, 0.18, 0.24, 0.33, 0.42, 0.56, 0.73, 0.92])
    for row in [rows[0], rows[-1]]:
        cap(row, "dark")
    for k in range(3):
        path = []
        for i in range(10):
            t = i / 9
            x = 44 + (162 - 19 * (k == 2)) * t
            z = 175 + 4 * k + (-47 + 32 * k) * t + (45 + 5 * k) * t * t
            d = -158 + 101 * t + 13 * t * t
            r = 3.24 - 2.36 * t**1.6
            path.append((V((s * x, d, z)), r, r, "Head"))
        sweep(path, 5, "cream", (0, 0, 1))


def nose():
    rings = []
    for d, r in [(-146, 0.55), (-157, 0.94), (-165, 1), (-175, 0.84), (-181, 0.53), (-183, 0.23)]:
        row = []
        for a in angles(24):
            x, y = r * cos(a), r * sin(a)
            p = (33 * x * (1 + 0.32 * y), d + 5 * x * x, 163 - 22 * y - 4 * x * x)
            row.append((point(p, "Head"), 0.5 + 0.5 * x, 0.5 + 0.5 * y))
        rings.append(row)
    disk(rings, "nose")
    sweep(
        [(V((0, -157 + 4 * t, 180 + 22 * t)), 1.36, 1.36, "Head") for t in np.linspace(0, 1, 6)],
        6,
        "dark",
    )


# Fitted canvas, built as closed layers. The pattern coordinates stay square for stitching.
def panel(tile, us, vs, layout):
    layers = []
    for inset in (0, 5):
        rows = []
        for v in vs:
            row = []
            for u in us:
                p = layout(2 * u - 1, v)
                p.y += inset
                row.append((point(p, "Body"), u, v))
            rows.append(row)
        strip(rows, tile, False)
        layers.append(rows)

    def border(rows):
        return (
            rows[0][:-1]
            + [r[-1] for r in rows[:-1]]
            + rows[-1][:0:-1]
            + [r[0] for r in rows[:0:-1]]
        )

    a, b = map(border, layers)
    for j in range(len(a)):
        q = [a[j - 1], a[j], b[j], b[j - 1]]
        face([p[0] for p in q], [uv(tile, 0.01 + 0.98 * u, 0.01 + 0.98 * v) for _, u, v in q])


def apron():
    def cloth(x, z):
        # The hanging lower hem no longer follows the inward curve of the legs.
        h = min(z, 555)
        return V((x, front(x, h) - 13 + max(0, z - 548) * (0.06 - 0.18 * (x / 148) ** 2), z))

    def bib(t, v):
        w = np.interp(v, [0, 0.23, 0.48, 0.72, 1], [146, 146, 136, 111, 95])
        z = 615 - 286 * v - 26 * t**6 * max(0, 1 - 6 * v) ** 2 - 4 * v * t * t
        return cloth(t * (w - 24 * max(0, 1 - v * 6) ** 3 - 7 * max(0, v * 12 - 11) ** 3), z)

    def pocket(t, v):
        w = 90 - 35 * max(0, 1 - v * 2.4) ** 3
        z = 554 - 106 * v - 21 * t**4 * max(0, 1 - v * 2.7) ** 2 - 4 * t * t
        return cloth(w * t, z) + V((0, -10 - 5 * v * (1 - t * t), 0))

    panel(
        "bib",
        np.linspace(0, 1, 17),
        [0, 0.025, 0.067, 0.15, 0.24, 0.34, 0.44, 0.54, 0.64, 0.74, 0.84, 0.92, 0.98, 1],
        bib,
    )
    panel("pocket", np.linspace(0, 1, 13), [0, 0.08, 0.18, 0.33, 0.55, 0.8, 0.95, 1], pocket)
    belt = []
    for a in np.linspace(0.90, 2 * pi - 0.90, 37):
        radial = V((sin(a), -cos(a), 0))
        row = []
        for k in angles(8):
            p = surface(a, 439 + 12 * cos(k)) + radial * (7 + 3.4 * sin(k))
            row.append(point(p, "Body"))
        belt.append(row)
    bridge(belt, "strap")
    for row in (belt[0], belt[-1]):
        cap(row, "strap")
    loop = []
    for a in np.linspace(0.65, 2 * pi - 0.65, 41):
        b = min(a, 2 * pi - a)
        z = 284 + 55 * (1 - ease((b - 0.59) / 0.70))
        rad = V((sin(a), -cos(a), 0))
        p = surface(a, z) + rad * (6 + 2 * ease((1.2 - b) / 0.56))
        loop.append((p, rad))
    rows = []
    for i, (p, rad) in enumerate(loop):
        tangent = (loop[min(i + 1, 40)][0] - loop[max(0, i - 1)][0]).normalized()
        across = rad.cross(tangent).normalized()
        row = []
        for a in angles(8):
            q = p + across * (12 * cos(a))
            angle = math.atan2(q.x, -q.y)
            radial = V((sin(angle), -cos(angle), 0))
            margin = (
                9
                + 5 * exp(-(((abs(angle) - 1.11) / 0.25) ** 2))
                + 10 * exp(-(((abs(angle) - 1.57) / 0.32) ** 2))
            )
            z = q.z
            q = surface(angle, z) + radial * (margin + 3.6 * sin(a))
            # Smooth the collar over the nape, tapering in toward the head.
            q = q.lerp(
                radial * (119 + 3.7 * sin(a) + 0.24 * (z - 284)) + V((0, 0, z)),
                ease((abs(angle) - 1.21) / 0.31) * (1 - ease((abs(angle) - 1.64) / 0.43)),
            )
            row.append(point(q, skin(q.z)))
        rows.append(row)
    bridge(rows, "strap")
    for row in (rows[0], rows[-1]):
        cap(row, "strap")
    for s in [-1, 1]:
        rows = []
        for r, d in [(14, -5), (18, 1), (17, 6), (15, 7), (13, 2), (12, 8), (6, 11)]:
            row = []
            for a in angles(16):
                x = 75 * s + r * cos(a)
                z = 341 + r * sin(a)
                p = cloth(75 * s, 341)
                row.append(
                    point((x, p.y + 0.59 * s * r * cos(a) - 0.47 * r * sin(a) - d - 3, z), "Body")
                )
            rows.append(row)
        bridge(rows, "brass", slot=1)
        for row in [rows[0], rows[-1]]:
            cap(row, "brass", slot=1)
        for knots in [
            [
                (6, 151, 435),
                (41, 145, 421),
                (56, 140, 429),
                (55, 142, 447),
                (38, 149, 451),
                (6, 152, 437),
            ],
            [(4, 150, 440), (19, 149, 457), (30, 151, 478), (37, 157, 502)],
        ]:
            path = []
            for i in range(14):
                x, d, z = spline(knots, i * (len(knots) - 1) / 13)
                path.append((V((s * x, d + 10, z)), 11, 6, "Body"))
            sweep(path, 7, "strap", (0, 1, 0))
    sweep(
        [
            (V((x, 157, 437)), r * 0.76, r, "Body")
            for x, r in [(-12, 11), (-8, 16), (8, 16), (12, 11)]
        ],
        10,
        "strap",
        (0, 1, 0),
    )


def tuft(p, d, w, tile, bones):
    side = d.orthogonal().normalized() * w
    other = side.cross(d).normalized() * w
    ps = [p + side, p - side * 0.5 + other * 0.86, p - side * 0.5 - other * 0.86, p + d]
    ids = [point(q, bones) for q in ps]
    for j in range(3):
        face(
            [ids[j], ids[(j + 1) % 3], ids[3]],
            [uv(tile, 0.4, 0.43), uv(tile, 0.47, 0.43), uv(tile, 0.46, 0.54)],
        )
    face(ids[2::-1], [uv(tile, 0.4, 0.43), uv(tile, 0.47, 0.43), uv(tile, 0.46, 0.54)])


def active(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def skeleton():
    data = bpy.data.armatures.new("Keeper")
    rig = bpy.data.objects.new("Keeper", data)
    scene.collection.objects.link(rig)
    active(rig)
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, a, b, parent=None):
        e = data.edit_bones.new(name)
        e.head = world(a)
        e.tail = world(b)
        if parent:
            e.parent = data.edit_bones[parent]

    bone("Root", (0, 0, 687), (0, 0, 609))
    bone("Body", (0, 0, 609), (0, 0, 282), "Root")
    bone("Head", (0, 0, 282), (0, 0, 46), "Body")
    for s, side in [(-1, "R"), (1, "L")]:
        bone("Arm." + side, (117 * s, -20, 331), (182 * s, -7, 392), "Body")
        bone("Hand." + side, (182 * s, -7, 392), (255 * s, -14, 471), "Arm." + side)
        bone("Foot." + side, (100 * s, 0, 641), (102 * s, -78, 666), "Root")
    bone("Tail", (0, 180, 602), (0, 270, 642), "Root")
    bone("Tip", (0, 270, 642), (0, 376, 634), "Tail")
    bpy.ops.object.mode_set(mode="OBJECT")
    data.display_type = "STICK"
    return rig


def assemble(rig, materials, name):
    mesh = bpy.data.meshes.new(name + " • retopology")
    mesh.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    for mat in materials:
        mesh.materials.append(mat)
    mesh.polygons.foreach_set("material_index", slots)
    layer = mesh.uv_layers.new(name="Atlas")
    layer.uv.foreach_set("vector", np.asarray(coords, dtype=np.float32).ravel())
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    for poly in mesh.polygons:
        poly.use_smooth = True
    obj.parent = rig
    for b in rig.data.bones:
        group = obj.vertex_groups.new(name=b.name)
        for i, wt in enumerate(weights):
            if wt.get(b.name, 0) > 0:
                group.add([i], wt[b.name], "REPLACE")
    mod = obj.modifiers.new("Skin", "ARMATURE")
    mod.object = rig
    mesh.update()
    print(
        "Sculpt",
        len(mesh.vertices),
        "verts",
        sum(len(p.vertices) - 2 for p in mesh.polygons),
        "triangles",
    )
    for items in (verts, weights, faces, coords, slots):
        items.clear()
    return obj


def animate(rig):
    rig.animation_data_create()
    bones = rig.pose.bones

    def key(name, pitch=0, lean=0, yaw=0, loc=(0, 0, 0), scale=(1, 1, 1), twist=0):
        from mathutils import Euler, Quaternion

        b = bones[name]
        axes = b.bone.matrix_local.to_3x3()
        q = Euler(tuple(map(radians, (pitch, lean, yaw)))).to_quaternion()
        b.rotation_quaternion = (
            axes.inverted().to_quaternion()
            @ q
            @ axes.to_quaternion()
            @ Quaternion((0, 1, 0), radians(twist))
        )
        b.location = axes.inverted() @ V(loc) * 0.001
        b.scale = scale
        for prop in ("location", "rotation_quaternion", "scale"):
            b.keyframe_insert(data_path=prop, frame=frame, group=name)

    for name, period in [("Idle", 90), ("Wave", 72)]:
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        rig.animation_data.action = action
        wave = name == "Wave"
        for frame in range(1, period + 2):
            t = (frame - 1) / period * 2 * pi
            f = sin(t)
            key("Root")
            key("Body", 0, 0.45 * f, 0, (0, 0, 2 * f))
            key("Head", 1.7 * f - 3 * wave, -2 * f - 4 * wave, 2 * f - 11 * wave)
            key("Arm.L", 0, -56 * wave + f * 2, 0, twist=9 * wave)
            key("Hand.L", wave, (-18 + 25 * sin(t * 2)) * wave, -12 * wave, twist=19 * wave)
            key("Arm.R", 0, 2 * f + 5 * wave, 39 * wave)
            key("Hand.R", -38 * wave, 0, 7 * wave)
            key("Foot.L")
            key("Foot.R")
            key("Tail", 0, 0, 4 * f + 33 * wave)
            key("Tip", 16 * wave, 0, 5 * f + 30 * wave)
    rig.animation_data.action = bpy.data.actions["Idle"]
    scene.frame_start = 1
    scene.frame_end = 91
    scene.frame_set(1)


def studio():
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 16
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.view_settings.look = "None"
    world = bpy.data.worlds.new("Parchment")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (1, 0.89, 0.76, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.27
    sky = world.node_tree
    bg = sky.nodes["Background"]
    ray = sky.nodes.new("ShaderNodeLightPath")
    exposure = sky.nodes.new("ShaderNodeMath")
    exposure.operation = "MULTIPLY_ADD"
    exposure.inputs[1].default_value = 1.58
    exposure.inputs[2].default_value = 0.27
    sky.links.new(ray.outputs["Is Camera Ray"], exposure.inputs[0])
    sky.links.new(exposure.outputs[0], bg.inputs[1])
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -0.0002))
    floor = bpy.context.object
    floor.name = "Studio sweep"
    mat = bpy.data.materials.new("Studio • apricot")
    mat.diffuse_color = (0.86, 0.65, 0.46, 1)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bs = nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = (0.74, 0.59, 0.47, 1)
    bs.inputs["Specular IOR Level"].default_value = 0
    geo = nodes.new("ShaderNodeNewGeometry")
    length = nodes.new("ShaderNodeVectorMath")
    length.operation = "LENGTH"
    links.new(geo.outputs["Position"], length.inputs[0])
    ramp = nodes.new("ShaderNodeMapRange")
    ramp.inputs["From Min"].default_value = 0.24
    ramp.inputs["From Max"].default_value = 1.35
    ramp.inputs["To Max"].default_value = 0.81
    links.new(length.outputs["Value"], ramp.inputs[0])
    bs.inputs["Emission Color"].default_value = (1, 0.89, 0.76, 1)
    ray = nodes.new("ShaderNodeLightPath")
    mask = nodes.new("ShaderNodeMath")
    mask.operation = "MULTIPLY"
    links.new(ray.outputs["Is Camera Ray"], mask.inputs[0])
    links.new(ramp.outputs[0], mask.inputs[1])
    links.new(mask.outputs[0], bs.inputs["Emission Strength"])
    floor.data.materials.append(mat)

    def lamp(name, loc, watts, size, color):
        bpy.ops.object.light_add(type="AREA", location=V(loc) * 1.8)
        ob = bpy.context.object
        ob.name = name
        ob.data.shape = "DISK"
        ob.data.size = size * 1.8
        ob.data.energy = watts * 3.24
        ob.data.color = color
        ob.rotation_euler = (V((0, 0, 0.58)) - ob.location).to_track_quat("-Z", "Y").to_euler()

    lamp("Softbox", (1, -1.2, 1.6), 39, 1.15, (1, 0.90, 0.81))
    lamp("Bounce", (-1.25, -0.7, 0.96), 18, 1.25, (0.89, 0.94, 1))
    lamp("Rim", (-0.5, 0.93, 1.38), 52, 0.81, (1, 0.93, 0.75))
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    scene.camera.data.clip_start = 0.01
    scene.camera.data.clip_end = 150


def view(label, az, el, span, off, z):
    scene.camera.data.ortho_scale = span
    direction = V(
        (
            sin(radians(az)) * cos(radians(el)),
            -cos(radians(az)) * cos(radians(el)),
            sin(radians(el)),
        )
    )
    center = V((off * cos(radians(az)), off * sin(radians(az)), z))
    scene.camera.location = center + direction * 3
    scene.camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = str(OUT / (label + ".png"))


views = [
    ("front", 0, 0, 724 * unit, 0, 0.575),
    ("side", 90, 0, 724 * unit, 105 * unit, 0.575),
    ("back", 180, 0, 724 * unit, 0, 0.575),
    ("face", 0, 0, 444 * unit, 0, 465 * unit),
    ("wave", -29, 6, 1.38, -0.06, 0.57),
]


def render(rig):
    for i, pose in enumerate(views):
        rig.animation_data.action = bpy.data.actions["Wave" if i == 4 else "Idle"]
        scene.frame_set(1)
        if i == 4:
            rim = bpy.data.objects["Rim"].data
            rim.energy = 265
            rim.color = (1, 0.56, 0.17)
            rim.size = 1.24
            bpy.data.objects["Softbox"].data.energy = 94
        view(*pose)
        bpy.ops.render.render(write_still=True)
    rig.animation_data.action = bpy.data.actions["Idle"]
    scene.frame_set(1)
    rim.energy = 52 * 3.24
    rim.color = (1, 0.93, 0.75)
    rim.size = 0.81 * 1.8
    bpy.data.objects["Softbox"].data.energy = 39 * 3.24
    view(*views[0])


def build():
    global tree
    maps = paint()
    tree = sculpt()
    body()
    for s in (-1, 1):
        face_detail(s)
    nose()
    for i in range(28):
        a = random.uniform(-pi, pi)
        p = surface(a, random.uniform(40, 46))
        tuft(p + V((0, 0, 2)), V((5, 1, -random.uniform(3, 4.5))), 1.35, "limb", "Head")
    rig = skeleton()
    velvet = material("Keeper Velvet", maps, 0)
    obj = assemble(rig, [velvet, material("Keeper Eyes", maps, 1)], "Otter")
    apron()
    assemble(rig, [velvet, material("Keeper Brass", maps, 2)], "Apron")

    animate(rig)
    studio()
    view(*views[0])
    return rig, obj


FBX = HERE / "Keeper.fbx"


def export(rig, obj):
    active(rig)
    obj.select_set(True)
    bpy.data.objects["Apron"].select_set(True)
    scene.frame_set(1)
    scene.render.filepath = "//renders/"
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.overlay.show_overlays = False
            space.shading.color_type = "TEXTURE"
            space.region_3d.view_distance = 2.0
            space.region_3d.view_location = V((0, 0, 0.575))
            space.region_3d.view_rotation = scene.camera.rotation_euler.to_quaternion()
    for im in bpy.data.images:
        if im.name.startswith("Keeper_"):
            im.filepath = "//textures/" + im.name + ".png"
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "Keeper.blend"), relative_remap=False)
    bpy.ops.export_scene.fbx(
        filepath=str(FBX),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        global_scale=1,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0,
        bake_anim_step=1,
        path_mode="RELATIVE",
        use_triangles=True,
        embed_textures=False,
    )


def verify():
    assert not scene.objects
    bpy.ops.import_scene.fbx(filepath=str(FBX), use_anim=True, anim_offset=0)
    rig = bpy.data.objects["Keeper"]
    objs = [bpy.data.objects[n] for n in ("Otter", "Apron")]
    assert set(scene.objects) == set(objs + [rig])
    triangles = []
    for obj in objs:
        mesh = obj.data
        print(
            obj.name,
            len(mesh.vertices),
            "verts",
            len(mesh.polygons),
            "triangles",
            list(mesh.materials.keys()),
        )
        triangles.append([tuple(p.vertices) for p in mesh.polygons])
        assert all(len(t) == 3 for t in triangles[-1])
        assert obj.find_armature() == rig and len(mesh.uv_layers) == 1
        assert all(
            len(v.groups) <= 2 and abs(sum(g.weight for g in v.groups) - 1) < 1e-5
            for v in mesh.vertices
        )
        from collections import Counter

        if obj == objs[0]:
            adjacency = {v.index: set() for v in mesh.vertices}
            for a, b in mesh.edge_keys:
                adjacency[a].add(b)
                adjacency[b].add(a)
            parts = {}
            for v in adjacency:
                if v in parts:
                    continue
                stack = [v]
                while stack:
                    a = stack.pop()
                    parts[a] = v
                    stack.extend(n for n in adjacency[a] if n not in parts)
            labels = [parts[t[0]] for t in triangles[0]]
            print("Connected components", Counter(parts.values()).most_common(8))

        assert set(Counter(e for p in mesh.polygons for e in p.edge_keys).values()) == {2}
    count = sum(map(len, triangles))
    mats = set(m.name for o in objs for m in o.data.materials)
    maps = {m.name: tuple(m.size) for m in bpy.data.images if m.source == "FILE"}
    print(count, "triangles", mats, maps)
    print(len(rig.data.bones), "bones", list(rig.data.bones.keys()))
    print("Actions", [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
    assert len(mats) == 3 and 12000 <= count <= 16000 and len(rig.data.bones) == 11
    assert len(maps) == 2 and set(maps.values()) == {(1024, 1024)}
    assert {a.name.split("|")[-1] for a in bpy.data.actions} == {"Idle", "Wave"}

    def positions(obj):
        ob = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        xyz = np.empty(len(ob.data.vertices) * 3, np.float32)
        ob.data.vertices.foreach_get("co", xyz)
        m = np.array(ob.matrix_world)
        return xyz.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]

    rig.data.pose_position = "REST"
    bpy.context.view_layer.update()
    pts = positions(objs[0])
    print("Rest bounds", pts.min(0), pts.max(0))
    assert abs(pts[:, 2].max() - 1.15) < 0.01
    feet = [objs[0].vertex_groups["Foot." + s].index for s in ("R", "L")]
    soles = [
        [v.index for v in objs[0].data.vertices if any(g.group == k for g in v.groups)]
        for k in feet
    ]
    rig.data.pose_position = "POSE"
    tail_groups = {objs[0].vertex_groups[k].index for k in ("Tail", "Tip")}
    paddle = [
        v.index for v in objs[0].data.vertices if any(g.group in tail_groups for g in v.groups)
    ]
    assert max(abs(pts[s, 2].min()) for s in soles + [paddle]) < 1e-5
    for action in bpy.data.actions:
        rig.animation_data.action = action
        first, last = map(round, action.frame_range)
        states = []
        hit_frames = 0
        assert (first, last) == (0, 90 if action.name.endswith("Idle") else 72)
        roots = []
        for half in range(2 * first, 2 * last + 1):
            frame = half / 2
            scene.frame_set(half // 2, subframe=frame % 1)
            roots.append(np.array(rig.matrix_world @ rig.pose.bones["Root"].matrix))
            xyz = list(map(positions, objs))
            states.append(np.concatenate(xyz))
            # Test the complete solid garment, including underside, pocket, ties and buttons.
            body, cloth = [
                BVHTree.FromPolygons(p, t, all_triangles=True) for p, t in zip(xyz, triangles)
            ]
            # Test nonadjacent faces in each connected component for fold-through.
            own = [
                (a, b)
                for a, b in body.overlap(body)
                if a < b
                and labels[a] == labels[b]
                and not set(triangles[0][a]).intersection(triangles[0][b])
            ]
            assert not own, (action.name, frame, own[:3])
            hits = cloth.overlap(body)
            if hits:
                hit_frames += 1
                if hit_frames == 1:
                    cross = xyz[1][[triangles[1][i] for i, _ in hits]].reshape(-1, 3) / unit
                    cross[:, 2] = 687 - cross[:, 2]
                    print(
                        "First contact",
                        frame,
                        len(hits),
                        cross.min(0),
                        cross.max(0),
                        cross[:: max(1, len(cross) // 6)].round(1),
                    )
        states = np.asarray(states)
        root_motion = np.ptp(roots, axis=0).max()
        tail_error = np.abs(states[:, paddle, 2].min(1)).max()
        print("Maximum tail contact error", tail_error, "root change", root_motion)
        assert root_motion < 1e-5 and tail_error < 1e-5
        error = np.abs(states[0] - states[-1]).max()
        travel = np.ptp(states, axis=0).max()
        contact = max(np.abs(states[:, s, 2].min(1)).max() for s in soles)
        print(
            action.name,
            len(states),
            "samples, loop error",
            error,
            "travel",
            travel,
            "foot error",
            contact,
            "low",
            states[:, :, 2].min(),
            "cloth hits",
            hit_frames,
        )
        assert error < 1e-5 and travel > 0.002 and contact < 1e-5
        assert states[:, :, 2].min() > -1e-5 and hit_frames == 0


def motion(rig):
    """Quarter turns of the breath and both extremes of the two-beat wave."""
    from subprocess import run

    scene.render.resolution_percentage = 62
    scene.cycles.samples = 8
    strips = []
    for action, frames, az in [("Idle", [1, 23, 46, 68], 22), ("Wave", [1, 10, 19, 28], -29)]:
        rig.animation_data.action = bpy.data.actions[action]
        paths = []
        for frame in frames:
            scene.frame_set(frame)
            label = f"{action}-{frame}"
            view(label, az, 5, 1.39, 0 if az > 0 else -0.06, 0.57)
            bpy.ops.render.render(write_still=True)
            paths.append(OUT / (label + ".png"))
        strips.append(paths)
    run(
        [
            "magick",
            "(",
            *strips[0],
            "+append",
            ")",
            "(",
            *strips[1],
            "+append",
            ")",
            "-append",
            OUT / "motion.png",
        ],
        check=True,
    )
    for paths in strips:
        for path in paths:
            path.unlink()


def compare(label):
    from subprocess import run

    sheet = HERE / "reference" / "Keeper_Turnaround.png"
    forest = HERE.parents[3] / "docs/art/concepts-v1/forest-a.png"

    def pair(name, rect):
        return [
            "(",
            forest if name == "wave" else sheet,
            "-crop",
            rect,
            "+repage",
            "-resize",
            "350x350",
            ")",
            "(",
            name + ".png",
            "-resize",
            "350x350",
            ")",
            "+append",
        ]

    run(
        [
            "magick",
            "(",
            "(",
            *pair("front", "724x724+23+0"),
            ")",
            "(",
            *pair("side", "724x724+743+0"),
            ")",
            "+append",
            ")",
            "(",
            "(",
            *pair("back", "724x724+1430+0"),
            ")",
            "(",
            *pair("wave", "192x192+725+254"),
            ")",
            "+append",
            ")",
            "(",
            *pair("face", "444x444+163+0"),
            "-resize",
            "1400x700",
            ")",
            "-append",
            label + ".png",
        ],
        cwd=OUT,
        check=True,
    )


if __name__ == "__main__":
    if args == ["verify"]:
        verify()
    elif len(args) == 2 and args[0] == "compare" and args[1].isidentifier():
        compare(args[1])
    elif args not in ([], ["render"], ["motion"], ["export"]) and not (
        len(args) == 2 and args[0] == "round" and args[1].isdigit()
    ):
        raise ValueError("Use render, export, verify, motion, compare NAME or round NUMBER")
    else:
        rig, obj = build()
        if args == ["motion"]:
            motion(rig)
        elif args != ["export"]:
            render(rig)
        if not args or args == ["export"]:
            export(rig, obj)
        if args and args[0] == "round":
            compare("round-" + args[1])
