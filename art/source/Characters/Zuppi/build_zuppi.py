"""Zuppi | blender -b --factory-startup --python build_zuppi.py [-- render | export | verify | motion | compare]
Measurements in the sculpt functions are millimetres. Front is -Y, anatomical right is -X.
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


# Rectangles in the 1k atlas, origin at lower left. A gutter goes around each island.
tiles = dict(
    coat=(10, 450, 1004, 564),
    sun=(10, 10, 538, 198),
    sail=(10, 232, 538, 198),
    curl=(570, 10, 444, 136),
    paw=(570, 166, 235, 132),
    boot=(570, 318, 175, 110),
    iris=(825, 166, 126, 126),
    seed=(765, 318, 95, 108),
    nose=(880, 322, 44, 64),
    smile=(946, 321, 30, 45),
    gleam=(982, 375, 22, 46),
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
        field = noise(1, 6) + 0.58 * noise(2, 13)
        k = np.floor(shift).astype(int)
        fur = np.take_along_axis(field, (i + k + 7) % field.shape[1], 1) * (
            1 - shift + k
        ) + np.take_along_axis(field, (i + k + 8) % field.shape[1], 1) * (shift - k)
        velvet = 0.075 * fur + 0.014 * flow + 0.034 * grain
        height = 0.215 * fur + 0.068 * grain
        a = np.abs((u - 0.5) * 2 * pi)
        z = v * 550
        if name == "coat":
            # Heart lobes merge into a narrow bib and widen into the low tummy.
            edge = 1.15 * fur + 0.58 * flow + 0.33 * grain
            lobe = (1 - ((a - 0.57) / 0.74) ** 2 - ((z - 425) / 85) ** 2) * 44
            chin = (1 - (a / 0.96) ** 2 - ((z - 389) / 68) ** 2) * 32
            bib = (
                np.interp(
                    z, [0, 55, 160, 235, 300, 365, 416], [1.26, 1.29, 1.09, 0.79, 0.56, 0.58, 0.15]
                )
                - a
            ) * 119
            dist = np.maximum(np.maximum(lobe, chin), np.minimum(425 - z, bib))
            green = mix([20, 49, 49], [36, 76, 74], np.maximum(v, 0) ** 1.25)
            cream = mix([230, 191, 139], [255, 226, 185], smooth(v * 1.25))
            color = mix(green, cream, smooth((dist + edge + 2) / 4))
            socket = np.sqrt(((a - 0.479) * 144) ** 2 + (z - 418) ** 2)
            occlusion = 0.38 * np.exp(-((socket / 43) ** 4))
            occlusion += 0.18 * np.exp(-(((a - 0.78) / 0.28) ** 2) - ((z - 240) / 70) ** 2)
            occlusion += 0.13 * np.exp(-(((z - 320) / 23) ** 2)) * np.exp(-((a / 0.67) ** 2))
            color *= (1 - occlusion + velvet * (1.37 - 0.845 * smooth(dist / 5)))[..., None]
        elif name in ("sun", "sail"):
            # Flowing primary and secondary veins from the reinforced leading edge
            t = np.clip(1 - v, 0, 1)
            phase = (
                u
                - 0.22 * t**2 * (1 - u * 0.85)
                - (0.53 if name == "sun" else 0.195) * t * (1 - 0.57 * u)
                + 0.003 * flow
            )

            def line(p, b):
                return np.exp(-((np.sin(pi * p) / b) ** 2))

            primary = line(phase * 12, 0.2)
            # Side veins sprout in pairs and sweep back into the membrane.
            branch = phase * 24 + 2.35 * t**1.65 + 0.055 * flow
            fork = line(branch, 0.21) + 0.57 * line(branch * 1.78 - 1.8 * t**2, 0.235)
            rib = np.exp(-(((t - 0.072) / 0.028) ** 2))
            rim = np.exp(-((np.minimum(t, 1 - t) / 0.021) ** 2))
            light = 0.027 * flow + 0.068 * grain + 0.103 * line(phase * 12 + 0.08, 0.16)
            light += (
                0.23 * rim
                + 0.24 * rib
                - 0.231 * primary
                - 0.135 * fork
                - 0.25 * np.exp(-((t / 0.205) ** 2))
            )
            color = mix([120, 67, 12], [251, 177, 57], smooth(0.045 + 1.64 * u + 0.39 * t))
            color *= (1 + light)[..., None]
            height = 0.46 * primary + 0.24 * fork + rib + 0.11 * grain
        elif name == "iris":
            r = np.hypot(2 * u - 1, 2 * v - 1)
            theta = np.arctan2(2 * v - 1, 2 * u - 1)
            amber = smooth(0.95 - v + 0.08 * np.sin(theta * 44) + 0.05 * grain)
            color = mix([45, 19, 10], [178, 90, 29], amber)
            color = mix(color, [20, 11, 8], smooth((r - 0.76) / 0.07))
            color = mix(color, [14, 9, 8], smooth((0.655 - r) / 0.04))
            color = mix(
                color, [241, 202, 154], smooth((r - 0.82 - 0.115 * np.abs(np.sin(theta))) / 0.032)
            )
            color = mix(color, [58, 30, 16], smooth((r - 0.951) / 0.045))
            height *= 0
        elif name == "seed":
            stripe = np.exp(-(((u - 0.5) * 32) ** 2))
            color = mix([222, 171, 98], [255, 232, 174], v)
            color *= (1 + 0.52 * velvet - 0.12 * stripe)[..., None]
            height += 0.3 * stripe
        else:
            c = dict(
                curl=[113, 119, 39],
                paw=[35, 73, 71],
                boot=[101, 65, 43],
                smile=[92, 44, 23],
                nose=[112, 63, 36],
                gleam=[255, 251, 235],
            )[name]
            if name == "curl":
                velvet = (
                    0.11 * noise(1, 2)
                    + 0.08 * grain
                    + 0.04 * flow
                    + 0.17 * u
                    - 0.35 * np.exp(-(((u - 0.735) / 0.069) ** 2))
                    + 0.12 * smooth((u - 0.8) * 8)
                )
                height = 0.46 * noise(1, 2) + 0.15 * grain
            if name in ("smile", "gleam"):
                height *= 0
                velvet *= 0
            color = np.array(c) * (1 + velvet)[..., None]
        region = np.s_[y - 7 : y + h + 7, x - 7 : x + w + 7, :3]
        albedo[region] = np.clip(color / 255, 0, 1)
        dy, dx = np.gradient(height)
        n = np.stack((-dx, -dy, np.ones_like(dx)), axis=2)
        normal[region] = 0.5 + 0.5 * n / np.linalg.norm(n, axis=2, keepdims=True)
    maps = []
    for name, data in [("BaseColor", albedo), ("Normal", normal)]:
        im = bpy.data.images.new("Zuppi_" + name, 1024, 1024, alpha=False, is_data=True)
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
    bs.inputs["Roughness"].default_value = 0.2 if eye else 0.74
    bs.inputs["Specular IOR Level"].default_value = 0.38 if eye else 0.16
    if not eye:
        bs.inputs["Sheen Weight"].default_value = 0.156
        bs.inputs["Sheen Roughness"].default_value = 0.58
    for j, im in enumerate(maps[:1] if eye else maps):
        node = tree.nodes.new("ShaderNodeTexImage")
        node.location = (-680, 290 - 345 * j)
        node.image = im
        if j:
            nm = tree.nodes.new("ShaderNodeNormalMap")
            nm.location = (-320, -60)
            nm.inputs["Strength"].default_value = 0.72
            tree.links.new(node.outputs[0], nm.inputs["Color"])
            tree.links.new(nm.outputs[0], bs.inputs["Normal"])
        else:
            tree.links.new(node.outputs[0], bs.inputs["Base Color"])
    return mat


verts, weights, faces, coords, slots = [], [], [], [], []


def point(p, w):
    verts.append(tuple(V(p) * 0.001))
    weights.append({w: 1} if isinstance(w, str) else w)
    return len(verts) - 1


def face(ids, uvs, slot=0):
    faces.append(ids)
    coords.extend(uvs)
    slots.append(slot)


def strip(rows, tile, closed=True, cap=True, slot=0):
    """Each entry is (index, u, v). Ring seams are split only in UV space."""
    size = len(rows[0])
    for row, nxt in zip(rows, rows[1:]):
        for a in range(size if closed else size - 1):
            b = (a + 1) % size
            quad = [row[a], row[b], nxt[b], nxt[a]]
            face(
                [p[0] for p in quad],
                [uv(tile, 1 if b == 0 and k in (1, 2) else u, v) for k, (_, u, v) in enumerate(quad)],
                slot,
            )
    if cap:
        for row in (rows[0][::-1], rows[-1]):
            face(
                [p[0] for p in row],
                [
                    uv(tile, 0.48 + 0.01 * cos(2 * pi * u), v * 0.975 + 0.01 + 0.01 * sin(2 * pi * u))
                    for _, u, v in row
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


def torso(z, a):
    # The nape follows the spine. Keep the facial rings rigid and flex the bib.
    nape = ease((abs(a) - 0.78) / 2.2)
    return blend("Body", "Head", ease((z - 265 - 108 * nape) / (92 + 48 * nape)))


# Cross section armature of the high-resolution sculpt. Rounding the full
# volume before resurfacing preserves a continuous forehead, cheek and neck.
profiles = [
    (12, 1, 1, 1, 12),
    (15, 65, 50, 55, 12),
    (27, 118, 92, 100, 12),
    (54, 166, 126, 144, 14),
    (97, 207, 158, 181, 16),
    (156, 226, 180, 195, 13),
    (211, 219, 175, 184, 10),
    (260, 187, 153, 158, 7),
    (300, 157, 133, 132, 1),
    (335, 143, 131, 125, -12),
    (365, 151, 146, 133, -24),
    (411, 159, 156, 140, -34),
    (452, 151, 146, 137, -35),
    (492, 130, 120, 116, -32),
    (522, 91, 87, 88, -26),
    (541, 52, 52, 50, -20),
    (550, 2, 2, 2, -19),
]


def volume(t, a):
    z, w, f, b, y = spline(profiles, t)
    c = cos(a)
    socket = exp(-(((abs(a) - 0.479) * 147) ** 2 + (z - 418) ** 2) / 1100)
    cheek = exp(-(((z - 387) / 35) ** 2))
    return (w * sin(a), y - (f if c > 0 else b) * c + 14 * socket - 11 * cheek * max(0, c) ** 4, z)


def sculpt():
    n = 96
    rings = 97
    high = [
        volume(16 * i / (rings - 1), 2 * pi * (j / n - 0.5)) for i in range(rings) for j in range(n)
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
    mesh.remesh_voxel_size = 4
    bpy.ops.object.voxel_remesh()
    sm = ob.modifiers.new("Polish", "SMOOTH")
    sm.factor = 0.85
    sm.iterations = 6
    bpy.ops.object.modifier_apply(modifier=sm.name)
    tree = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    bpy.data.objects.remove(ob, do_unlink=True)
    bpy.data.meshes.remove(mesh)
    return tree


def surface(a, z):
    origin = V((0, np.interp(z, [p[0] for p in profiles], [p[4] for p in profiles]), z))
    return tree.ray_cast(origin, V((sin(a), -cos(a), 0)))[0]


def body():
    rings = []
    zs = [
        14,
        17,
        23,
        32,
        45,
        61,
        79,
        98,
        118,
        140,
        164,
        186,
        207,
        228,
        249,
        268,
        285,
        301,
        314,
        326,
        337,
        348,
        360,
        372,
        383,
        393,
        402,
        410,
        418,
        426,
        434,
        443,
        453,
        464,
        475,
        486,
        497,
        507,
        516,
        524,
        531,
        537,
        542,
        546,
        548,
    ]
    for z in zs:
        ring = []
        for i in range(56):
            t = i / 56 - 0.5
            u = 0.5 + t - 0.047 * sin(2 * pi * t)
            ring.append(
                (point(surface((u - 0.5) * 2 * pi, z), torso(z, (u - 0.5) * 2 * pi)), u, z / 550)
            )
        rings.append(ring)
    strip(rings, "coat")


def tube(samples, segments, tile, frame=V((1, 0, 0)), along=False):
    # Parallel transport the cross section along the palm or fern spine.
    rows = []
    for i, (p, w, h, bones) in enumerate(samples):
        tangent = (samples[min(i + 1, len(samples) - 1)][0] - samples[max(0, i - 1)][0]).normalized()
        if along:
            # The fiddlehead has a plush ridge along the inner turn.
            frame = V((0.95, 0.79, 0))
        across = tangent.cross(frame).normalized()
        frame = across.cross(tangent).normalized()
        row = []
        for j in range(segments):
            a = 2 * pi * j / segments
            q = p + frame * (w * cos(a)) + across * (h * sin(a))
            row.append((point(q, bones), j / segments, i / (len(samples) - 1)))
        rows.append(row)
    start = len(coords)
    strip(rows, tile)
    if along:
        x, y, w, h = tiles[tile]
        for k in range(start, len(coords)):
            u, v = coords[k]
            coords[k] = uv(tile, (1024 * v - y) / h, (1024 * u - x) / w)


def paws(s, side):
    arm = [
        (106, -46, 302, 15, 17),
        (122, -66, 284, 38, 35),
        (130, -98, 260, 45, 42),
        (114, -139, 228, 46, 47),
        (83, -167, 208, 42, 41),
        (62, -172, 205, 29, 27),
        (51, -174, 204, 9, 9),
    ]
    path = []
    for i in range(15):
        x, y, z, w, h = spline(arm, i * 6 / 14)
        path.append((V((s * x, y, z)), w, h, blend("Body", "Arm." + side, ease(i / 6))))
    tube(path, 16, "paw", V((0, 1, 0)))
    rows = []
    for z, w, d, y in [
        (0, 31, 36, -28),
        (4, 40, 46, -31),
        (12, 42, 49, -30),
        (22, 38, 45, -26),
        (32, 30, 36, -19),
        (41, 22, 26, -12),
        (47, 9, 12, -7),
    ]:
        row = []
        for j in range(16):
            a = 2 * pi * j / 16
            q = (s * (84 + 6 * cos(a)) + w * sin(a), y - d * cos(a), z)
            row.append((point(q, "Foot." + side), j / 16, z / 47))
        rows.append(row)
    strip(rows, "boot")


def eye(s):
    # Upper lid, tear line, warm sclera, foreshortened iris and bulging cornea.
    def pos(x, z, d):
        a = s * 0.479 + x / 145
        return surface(a, 418 + z) + V((sin(a) * 0.72, -cos(a) * 0.83, 0.04)) * d

    rings = []
    for r, d, painted in [
        (38, -4, 1),
        (34, -0.65, 0.992),
        (32, 0.64, 0.965),
        (30, 1.8, 0.95),
        (29, 4, 0.914),
        (26, 8, 0.82),
        (23, 11, 0.73),
        (18, 13, 0.56),
        (11, 14, 0.34),
        (4, 15, 0.12),
    ]:
        row = []
        for j in range(28):
            a = 2 * pi * j / 28
            x, z = cos(a), sin(a)
            p = pos(
                r * x * 1.068 - s * 2 * (1 - painted),
                r * z * 0.955 + 1,
                d + (2 * max(0, z) if r >= 30 else 0),
            )
            row.append((point(p, "Head"), 0.5 + 0.5 * x * painted, 0.5 + 0.5 * z * painted))
        rings.append(row)
    for a, b in zip(rings, rings[1:]):
        for j in range(28):
            quad = [a[j - 1], a[j], b[j], b[j - 1]]
            face([p[0] for p in quad], [uv("iris", u, v) for _, u, v in quad], 1)
    face([p[0] for p in rings[-1]], [uv("iris", u, v) for _, u, v in rings[-1]], 1)
    rows = []
    for r, d in [(5.8, 13), (4.9, 15), (2.1, 16)]:
        row = []
        for j in range(10):
            a = 2 * pi * j / 10
            row.append((point(pos(7 + r * cos(a), 11 + r * sin(a), d), "Head"), j / 10, r / 6))
        rows.append(row)
    strip(rows, "gleam", slot=1)


def expression():
    rows = []
    for depth, r in [(-5, 0.72), (1, 1), (6, 0.89), (9, 0.58), (10, 0.24)]:
        row = []
        for j in range(14):
            a = j * 2 * pi / 14
            x, z = 14 * r * cos(a) * (1 + 0.42 * sin(a)), 397 + 8 * r * sin(a)
            p = surface(x / 146, z) + V((0, -depth, 0))
            row.append((point(p, "Head"), j / 14, depth / 16 + 0.33))
        rows.append(row)
    strip(rows, "nose")
    path = []
    for i in range(21):
        t = i * 0.1 - 1
        r = 1.36 * (1 - 0.74 * t**6)
        p = surface(0.295 * t, 365 + 8 * t * t + 3 * t**6) + V((0, -0.95, 0))
        path.append((p, r, r, "Head"))
    tube(path, 7, "smile", V((0, 0, 1)))


def marks():
    for s in [-1, 0, 1]:
        rows = []
        for z, w, d in [
            (-17, 1, 1),
            (-12, 7, 3),
            (-5, 12, 5),
            (3, 13, 6),
            (10, 11, 5),
            (15, 7, 3),
            (17, 2, 1),
        ]:
            row = []
            for j in range(12):
                a = 2 * pi * j / 12
                t = s * 1.22
                x = s * 34 + sin(t) * z * 1.26 + cos(t) * w * 1.23 * sin(a)
                h = (407 if s == 0 else 375) + cos(t) * z * 1.26 - sin(t) * w * 1.23 * sin(a)
                p = surface(pi - x / 141, h) + V((0, 1 + d * cos(a) * 1.34, 0))
                row.append((point(p, torso(h, pi - x / 141)), j / 12, (z + 17) / 34))
            rows.append(row)
        strip(rows, "seed")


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


# Opposing outlines of each samara, ordered from its stem to the rounded tip.
wing_curves = {
    "R": [
        (-5, 533, 39, 522, -25),
        (12, 567, 53, 555, -23),
        (31, 593, 100, 581, -20),
        (21, 653, 128, 639, 10),
        (0, 732, 122, 705, -4),
        (-7, 794, 94, 778, -36),
        (-2, 829, 65, 819, -50),
        (22, 841, 30, 841, -56),
    ],
    "L": [
        (-6, 531, 31, 513, -19),
        (22, 576, 53, 544, -34),
        (96, 623, 113, 550, -66),
        (188, 652, 200, 522, -102),
        (278, 645, 288, 481, -144),
        (344, 606, 344, 476, -162),
        (379, 558, 378, 494, -180),
        (388, 529, 388, 524, -184),
    ],
}


def wing(side):
    rows = []
    for i in range(26):
        u = i / 25
        x1, z1, x2, z2, y = spline(wing_curves[side], 7 * u)
        row = []
        for j in range(20):
            a = 2 * pi * j / 20
            v = (cos(a) + 1) * 0.5
            x = (x2 + (x1 - x2) * v) * (-1 if side == "R" else 0.9)
            z = z2 + (z1 - z2) * v
            chord = math.hypot(x2 - x1, z2 - z1)
            thickness = (3 + 17 * exp(-(((u - 0.105) / 0.15) ** 2)) + 4 * v**3) * min(1, chord / 18)
            depth = (
                y
                + chord * (0.0011 * chord * sin(v * pi) + (-0.54 if side == "R" else 0.015) * (v - 0.5))
                - sin(a) * thickness
            )
            row.append(
                (
                    point((x, depth, z), blend("Wing." + side, "Tip." + side, ease((u - 0.32) / 0.39))),
                    u,
                    v,
                )
            )
        rows.append(row)
    # Both sides share the same translucent-looking vein pattern.
    for a, b in zip(rows, rows[1:]):
        for j in range(20):
            quad = [a[j - 1], a[j], b[j], b[j - 1]]
            face([p[0] for p in quad], [uv("sun" if side == "R" else "sail", u, v) for _, u, v in quad])
    for row in (rows[0][::-1], rows[-1]):
        face(
            [p[0] for p in row],
            [
                uv("sun", 0.1 + 0.01 * cos(i * pi / 10), 0.9 + 0.01 * sin(i * pi / 10))
                for i in range(20)
            ],
        )


def fern():
    # The coil rises in an oblique plane so the spiral reads in profile and behind.
    path = [V((0, 108, 67)), V((-6, 188, 81)), V((-40, 350, 137)), V((-62, 417, 194))]
    radii = [30, 48, 54, 54]
    for i in range(13):
        t = i / 12
        a = 0.07 + t * 2.35 * pi
        r = 77 * (1 - t) ** 1.28 + 4
        path.append(V((-0.79 * r * cos(a), 361 + 0.95 * r * cos(a), 233 + 1.06 * r * sin(a))))
        radii.append(54 - 34 * t**1.50)
    path.append(path[-1] + V((0, -3, 2)))
    radii.append(5)
    return path, radii


tailpath, radii = fern()


def fern_mesh():
    path = []
    for i in range(61):
        f = i / 60
        p = spline(tailpath, f * 17)
        r = spline([(a, 0) for a in radii], f * 17).x
        t = min(3.999, max(0, f * 17 / 3 - 0.48))
        k = int(t)
        bones = blend("Tail" + str(k + 1), "Tail" + str(k + 2), ease(t - k))
        bulge = 1 + 1.14 * ease((f - 0.71) / 0.208)
        path.append((p, r * bulge, r, bones))
    tube(path, 16, "curl", V((0.8, 1, 0)), True)
    for i in range(355):
        j = random.randint(5, 48)
        p, _, r, bones = path[j]
        tangent = (path[j + 1][0] - path[j - 1][0]).normalized()
        a = 2 * pi * random.random()
        v = tangent.orthogonal().normalized()
        n = v * cos(a) + tangent.cross(v) * sin(a)
        tuft(p + n * (r - 3), n * random.uniform(5, 10) + tangent * 7, 2.4, "curl", bones)


def active(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def skeleton():
    data = bpy.data.armatures.new("Zuppi")
    rig = bpy.data.objects.new("Zuppi", data)
    scene.collection.objects.link(rig)
    active(rig)
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, a, b, parent=None):
        e = data.edit_bones.new(name)
        e.head = V(a) * 0.001
        e.tail = V(b) * 0.001
        if parent:
            e.parent = data.edit_bones[parent]

    bone("Root", (0, 0, 0), (0, 0, 75))
    bone("Body", (0, 0, 75), (0, -12, 319), "Root")
    bone("Head", (0, -12, 319), (0, -22, 543), "Body")
    for s, side in [(-1, "R"), (1, "L")]:
        bone("Arm." + side, (113 * s, -59, 293), (64 * s, -160, 203), "Body")
        bone("Foot." + side, (84 * s, 0, 29), (87 * s, -65, 18), "Root")
        mid = (-70, 10, 667) if s < 0 else (172, -102, 590)
        end = (-26, -56, 841) if s < 0 else (349, -184, 525)
        bone("Wing." + side, (s * 24, -22, 538), mid, "Head")
        bone("Tip." + side, mid, end, "Wing." + side)
    for i, (a, b) in enumerate(zip([0, 3, 6, 9, 12], [3, 6, 9, 12, 16])):
        bone("Tail" + str(i + 1), tailpath[a], tailpath[b], "Body" if i == 0 else "Tail" + str(i))
    bpy.ops.object.mode_set(mode="OBJECT")
    data.display_type = "STICK"
    return rig


def assemble(rig, maps):
    mesh = bpy.data.meshes.new("Pear • retopology")
    mesh.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new("Seed glider", mesh)
    scene.collection.objects.link(obj)
    for eye, name in enumerate(["Zuppi Velvet", "Zuppi Eyes"]):
        mesh.materials.append(material(name, maps, eye))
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
    mod = obj.modifiers.new("Waddle", "ARMATURE")
    mod.object = rig
    mesh.update()
    print(
        "Sculpt",
        len(mesh.vertices),
        "verts",
        sum(len(p.vertices) - 2 for p in mesh.polygons),
        "triangles",
    )
    return obj


def animate(rig):
    rig.animation_data_create()
    bones = rig.pose.bones

    def key(name, pitch=0, lean=0, yaw=0, loc=(0, 0, 0), scale=(1, 1, 1)):
        from mathutils import Euler

        b = bones[name]
        axes = b.bone.matrix_local.to_3x3()
        q = Euler(tuple(map(radians, (pitch, lean, yaw)))).to_quaternion()
        b.rotation_quaternion = axes.inverted().to_quaternion() @ q @ axes.to_quaternion()
        b.location = axes.inverted() @ V(loc) * 0.001
        b.scale = scale
        for prop in ("location", "rotation_quaternion", "scale"):
            b.keyframe_insert(data_path=prop, frame=frame, group=name)

    for name, period in [("Idle", 90), ("Walk", 30)]:
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        rig.animation_data.action = action
        walk = name == "Walk"
        for frame in range(1, period + 2):
            t = (frame - 1) / period * 2 * pi
            f = sin(t)
            lift = sin(t) ** 2
            key("Root")
            if walk:
                key("Body", 2, 3 * f, 4 * cos(t), (-11 * f, 0, 9 * lift))
                key("Head", -3 + 1.5 * cos(2 * t), -2 * f, -2 * cos(t))
            else:
                key("Body", 0, 0.65 * f, 0, (0, 0, 1 + f), (1 + 0.01 * f, 1 + 0.013 * f, 1 + 0.01 * f))
                key("Head", -1 + 1.5 * f, -2 + 1.7 * f, 2 * sin(t))
            for s, side in [(-1, "R"), (1, "L")]:
                flap = sin(t * (2 if walk else 1) - 0.52 + s * 0.3)
                key("Wing." + side, 1.7 * flap, s * flap * (4 if walk else 2))
                key("Tip." + side, 0, 2.8 * s * sin(t * (2 if walk else 1) - 1))
                key("Arm." + side, s * 6 * cos(t) if walk else f)
                key(
                    "Foot." + side,
                    0,
                    0,
                    0,
                    (0, s * 38 * cos(t), 30 * max(0, f * s) ** 2) if walk else (0, 0, 0),
                )
            for j in range(5):
                key(
                    "Tail" + str(j + 1),
                    1.4 * sin(t - 0.48 * j),
                    0,
                    (4 if walk else 1.5) * sin(t - 0.53 * j),
                )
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
    world.node_tree.nodes["Background"].inputs[0].default_value = (1, 0.805, 0.58, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.27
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
    bs.inputs["Emission Color"].default_value = (1, 0.805, 0.58, 1)
    ray = nodes.new("ShaderNodeLightPath")
    mask = nodes.new("ShaderNodeMath")
    mask.operation = "MULTIPLY"
    links.new(ray.outputs["Is Camera Ray"], mask.inputs[0])
    links.new(ramp.outputs[0], mask.inputs[1])
    links.new(mask.outputs[0], bs.inputs["Emission Strength"])
    floor.data.materials.append(mat)

    def lamp(name, loc, watts, size, color):
        bpy.ops.object.light_add(type="AREA", location=loc)
        ob = bpy.context.object
        ob.name = name
        ob.data.shape = "DISK"
        ob.data.size = size
        ob.data.energy = watts
        ob.data.color = color
        ob.rotation_euler = (V((0, 0, 0.32)) - ob.location).to_track_quat("-Z", "Y").to_euler()

    lamp("Softbox", (1, -1.2, 1.6), 39, 1.15, (1, 0.86, 0.73))
    lamp("Bounce", (-1.25, -0.7, 0.96), 18, 1.25, (0.89, 0.94, 1))
    lamp("Rim", (0.3, 0.93, 1.38), 39, 0.81, (1, 0.93, 0.75))
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    scene.camera.data.clip_start = 0.01
    scene.camera.data.clip_end = 150


def view(label, az, el, span, off, z):
    scene.camera.data.ortho_scale = span
    direction = V(
        (sin(radians(az)) * cos(radians(el)), -cos(radians(az)) * cos(radians(el)), sin(radians(el)))
    )
    center = V((off * cos(radians(az)), off * sin(radians(az)), z))
    scene.camera.location = center + direction * 3
    scene.camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = str(OUT / (label + ".png"))


views = [
    ("portrait", -47, 4, 0.954, -0.018, 0.398),
    ("profile", -105, 3, 0.96, -0.114, 0.403),
    ("rear", 180, 3, 0.96, -0.072, 0.41),
    ("trail", 165, 10, 1.01, -0.064, 0.405),
]


def render(rig):
    for i, pose in enumerate(views):
        rig.animation_data.action = bpy.data.actions["Walk" if i == 3 else "Idle"]
        scene.frame_set(3 if i == 3 else 1)
        if i in (0, 1):
            rig.animation_data.action = None
            from mathutils import Quaternion

            def pose_bone(bone, axis, degrees):
                b = rig.pose.bones[bone]
                ax = b.bone.matrix_local.to_3x3().inverted() @ V(axis)
                b.rotation_quaternion = Quaternion(ax, radians(degrees)) @ b.rotation_quaternion

            pose_bone("Head", (0, 0, 1), -23 if i == 0 else -27)
            if i == 0:
                pose_bone("Head", (0, 1, 0), -12)
                pose_bone("Head", (1, 0, 0), -4)
                pose_bone("Tail1", (0, 0, 1), 36)
                pose_bone("Tail1", (1, 0, 0), 23)
                pose_bone("Tail2", (1, 0, 0), -23)
            else:
                pose_bone("Tail1", (0, 0, 1), -18)
                pose_bone("Tail1", (1, 0, 0), 17)
                pose_bone("Tail2", (1, 0, 0), -15)
            for side in ("L", "R"):
                pose_bone("Wing." + side, (0, 1, 0), 7 if i == 0 else 0)
                if i == 1:
                    pose_bone("Wing." + side, (0, 0, 1), -3)
        if i == 3:
            bpy.data.objects["Rim"].data.energy = 21
            bpy.data.objects["Softbox"].data.energy = 110
            bpy.data.objects["Softbox"].data.color = (1, 0.73, 0.35)
            bpy.data.objects["Softbox"].data.size = 0.48
        view(*pose)
        bpy.ops.render.render(write_still=True)
    bpy.data.objects["Rim"].data.energy = 39
    bpy.data.objects["Softbox"].data.energy = 39
    bpy.data.objects["Softbox"].data.color = (1, 0.86, 0.73)
    bpy.data.objects["Softbox"].data.size = 1.15
    rig.animation_data.action = bpy.data.actions["Idle"]
    scene.frame_set(1)
    view(*views[0])


def build():
    global tree
    maps = paint()
    tree = sculpt()
    body()
    for s, side in [(-1, "R"), (1, "L")]:
        eye(s)
        wing(side)
        paws(s, side)
    marks()
    expression()
    fern_mesh()
    for i in range(24):
        a = random.random() * 2 * pi
        p = surface(a, random.uniform(537, 546))
        tuft(p - V((0, 0, 4)), V((sin(a) * 6, cos(a) * 3, random.uniform(6, 11))), 4, "paw", "Head")
    rig = skeleton()
    obj = assemble(rig, maps)
    animate(rig)
    studio()
    view(*views[0])
    return rig, obj


FBX = HERE / "Zuppi.fbx"


def export(rig, obj):
    active(rig)
    obj.select_set(True)
    scene.frame_set(1)
    scene.render.filepath = "//renders/"
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.overlay.show_overlays = False
            space.shading.color_type = "TEXTURE"
            space.region_3d.view_distance = 1.38
            space.region_3d.view_location = V((0, 0, 0.41))
            space.region_3d.view_rotation = scene.camera.rotation_euler.to_quaternion()
    for im in bpy.data.images:
        if im.name.startswith("Zuppi_"):
            im.filepath = "//textures/" + im.name + ".png"
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "Zuppi.blend"), relative_remap=False)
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
    (rig,) = [o for o in scene.objects if o.type == "ARMATURE"]
    (obj,) = [o for o in scene.objects if o.type == "MESH"]
    mesh = obj.data
    print(
        "Imported",
        obj.name,
        "vertices",
        len(mesh.vertices),
        "triangles",
        sum(len(p.vertices) - 2 for p in mesh.polygons),
    )
    print("Slots", [m.name for m in mesh.materials])
    print("Maps", [(m.name, tuple(m.size)) for m in bpy.data.images if m.source == "FILE"])
    print("Bones", len(rig.data.bones), list(rig.data.bones.keys()))
    print("Actions", [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
    assert obj.find_armature() == rig and len(mesh.uv_layers) == 1
    print("Max influences", max(len(v.groups) for v in mesh.vertices))
    assert all(abs(sum(g.weight for g in v.groups) - 1) < 0.0001 for v in mesh.vertices)

    def positions():
        ob = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        xyz = np.empty(len(ob.data.vertices) * 3, np.float32)
        ob.data.vertices.foreach_get("co", xyz)
        m = np.array(ob.matrix_world)
        return xyz.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]

    rig.data.pose_position = "REST"
    bpy.context.view_layer.update()
    pts = positions()
    print("Rest bounds (m)", pts.min(0), pts.max(0))
    # Only the continuous body uses the upper half of the atlas.
    coat = {
        loop.vertex_index
        for loop in mesh.loops
        if mesh.uv_layers.active.uv[loop.index].vector.y > 0.435
    }
    neighbors = {k: set() for k in coat}
    from collections import Counter

    edge_counts = Counter()
    for poly in mesh.polygons:
        if poly.vertices[0] in coat:
            for j, k in poly.edge_keys:
                neighbors[j].add(k)
                neighbors[k].add(j)
                edge_counts[(j, k)] += 1
    unseen = coat.copy()
    queue = [unseen.pop()]
    while queue:
        fresh = neighbors[queue.pop()] & unseen
        queue.extend(fresh)
        unseen.difference_update(fresh)
    assert not unseen and set(edge_counts.values()) == {2}
    print("One closed body, vertices", len(coat))
    crown = pts[list(coat), 2].max()
    print("Body crown (m)", crown)
    assert 0.54 < crown < 0.56 and 0.82 < pts[:, 2].max() < 0.86
    assert len(rig.data.bones) == 16 and len(mesh.materials) == 2
    assert len(mesh.polygons) <= 15000 and all(len(p.vertices) == 3 for p in mesh.polygons)
    assert {a.name.split("|")[-1] for a in bpy.data.actions} == {"Idle", "Walk"}
    for side in ["R", "L"]:
        b = rig.data.bones["Tip." + side]
        print("Wing", side, "tip", tuple(rig.matrix_world @ b.tail_local))
    rig.data.pose_position = "POSE"
    feet = [obj.vertex_groups["Foot." + s].index for s in ("R", "L")]
    sole = [v.index for v in mesh.vertices if any(g.group in feet for g in v.groups)]
    assert sole and abs(pts[sole, 2].min()) < 0.00001
    for a in bpy.data.actions:
        rig.animation_data.action = a
        lo, hi = map(round, a.frame_range)
        snapshots = []
        for frame in range(lo, hi + 1):
            scene.frame_set(frame)
            snapshots.append(positions())
        samples = np.array(snapshots)
        contact = samples[:, sole, 2].min(1)
        assert samples[:, :, 2].min() > -0.00001
        delta = np.abs(samples[0] - samples[-1]).max()
        travel = np.ptp(samples, axis=0).max()
        print(
            a.name,
            "max loop error",
            delta,
            "max travel",
            travel,
            "contact range",
            contact.min(),
            contact.max(),
        )
        assert delta < 0.0001 and travel > 0.002 and np.abs(contact).max() < 0.0001


def compare():
    # Optional contact sheet only. Keep references out of the model and atlas.
    from subprocess import run

    art = HERE.parents[3] / "docs" / "art"
    sheet = str(art / "zuppi-seed-glider-v1.png")
    trail = str(art / "concepts-v1" / "forest-a.png")

    def pair(source, crop, extent, name):
        return [
            "(",
            source,
            "-gravity",
            "northwest",
            "-crop",
            crop,
            "+repage",
            "-gravity",
            "center",
            "-extent",
            extent,
            "-resize",
            "400x400",
            ")",
            "(",
            name + ".png",
            "-resize",
            "400x400",
            ")",
        ]

    run(
        [
            "magick",
            "-background",
            "#ffe3bc",
            "(",
            *pair(sheet, "784x941+0+0", "960x960", "portrait"),
            *pair(sheet, "490x640+700+225", "640x640", "profile"),
            "+append",
            ")",
            "(",
            *pair(sheet, "487x646+1185+220", "646x646", "rear"),
            *pair(trail, "400x400+592+445", "400x400", "trail"),
            "+append",
            ")",
            "-append",
            "round-08.png",
        ],
        check=True,
        cwd=OUT,
    )


def motion(rig):
    # Quarter-cycle samples of the actual clips, including the unposed front.
    scene.render.resolution_percentage = 60
    scene.cycles.samples = 6
    for clip, frames, angle in [("Idle", [1, 23, 46, 68], 0), ("Walk", [1, 8, 16, 23], -52)]:
        rig.animation_data.action = bpy.data.actions[clip]
        for frame in frames:
            scene.frame_set(frame)
            view(f"{clip}-{frame:02}", angle, 5, 1.015, 0.08 if angle == 0 else -0.04, 0.406)
            bpy.ops.render.render(write_still=True)
    from subprocess import run

    stills = [sorted(OUT.glob(label + "-??.png")) for label in ("Idle", "Walk")]
    run(
        [
            "magick",
            "(",
            *stills[0],
            "+append",
            ")",
            "(",
            *stills[1],
            "+append",
            ")",
            "-append",
            OUT / "motion.png",
        ],
        check=True,
    )
    for clip, frames in [("Idle", [1, 23, 46, 68]), ("Walk", [1, 8, 16, 23])]:
        for frame in frames:
            (OUT / f"{clip}-{frame:02}.png").unlink()


if __name__ == "__main__":
    if args == ["compare"]:
        compare()
    elif args == ["verify"]:
        verify()
    else:
        rig, obj = build()
        if args == ["motion"]:
            motion(rig)
        if not args or args[0] == "render":
            render(rig)
        if not args or args[0] == "export":
            export(rig, obj)
