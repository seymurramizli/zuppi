"""Explorer | blender -b --factory-startup --python-exit-code 1 -P build_explorer.py
Optional -- verify | views | wardrobe | motion | compare N | face N | round N
Construction coordinates follow the turnaround in pixels. X right, Y depth,
H down from sheet top. Blender front -Y, anatomical right -X.
"""

import bpy
import bmesh
import sys
import math
import numpy as np
from pathlib import Path
from subprocess import run
from math import pi, sin, cos, exp, radians, sqrt, atan2
from mathutils import Vector as V, Euler
from mathutils.bvhtree import BVHTree

HERE = Path(__file__).resolve().parent
OUT, TEX = HERE / "renders", HERE / "textures"
FBX = HERE / "Explorer.fbx"
for folder in OUT, TEX:
    folder.mkdir(exist_ok=True)
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.context.preferences.filepaths.file_preview_type = "NONE"
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.render.fps = 30
S = 1.31 / 820
styles = ["Curls", "Bun", "Puffs"]
skins = ["78432f", "ab633f", "db905d", "f4ae79", "ffcf9f"]
colors = ["302426", "503332", "a6532d", "e4ab55"]
outfits = [("306673", "bd402d"), ("ac4141", "c94838"), ("f1ac2d", "ffbf39")]
default = (2, 1, 1, 0)


def linear(c):
    return tuple(((int(c[i : i + 2], 16) / 255 + 0.055) / 1.055) ** 2.4 for i in (0, 2, 4)) + (1,)


def world(p):
    return V((p[0], p[1], 910 - p[2])) * S


def clamp(x):
    return max(0, min(1, x))


def ease(x):
    x = clamp(x)
    return x * x * (3 - 2 * x)


def blend(a, b, t):
    return {a: 1 - t, b: t}


def spline(knots, t):
    i = min(int(t), len(knots) - 2)
    a, b, c, d = [np.array(knots[max(0, min(j, len(knots) - 1))]) for j in (i - 1, i, i + 1, i + 2)]
    f = t - i
    return b + 0.5 * f * ((c - a) + f * ((2 * a - 5 * b + 4 * c - d) + f * (3 * (b - c) + d - a)))


def sample(knots, n):
    return [spline(knots, i * (len(knots) - 1) / (n - 1)) for i in range(n)]


# One shared set. Keep the facial field broad enough for tiny freckles.
tiles = dict(
    face=(8, 518, 1008, 498),
    hair=(8, 260, 528, 242),
    eye=(552, 292, 210, 210),
    wool=(778, 260, 238, 242),
    leather=(8, 8, 250, 236),
    fleece=(274, 8, 160, 236),
    navy=(450, 8, 112, 176),
    flap=(578, 8, 266, 188),
    brass=(860, 8, 74, 90),
    sole=(950, 8, 66, 164),
    patch=(860, 188, 156, 56),
    button=(860, 114, 74, 58),
    ink=(450, 200, 42, 44),
    mouth=(508, 200, 54, 44),
    plain=(578, 212, 70, 32),
    knit=(664, 212, 180, 33),
)


def uv(tile, u, v):
    x, y, w, h = tiles[tile]
    return ((x + u * w) / 1024, (y + v * h) / 1024)


def paint():
    rng = np.random.default_rng(294)
    albedo = np.ones((1024, 1024, 4), np.float32)
    normal = albedo.copy()
    normal[:, :, :2] = 0.5

    def smooth(t):
        t = np.clip(t, 0, 1)
        return t * t * (3 - 2 * t)

    def mix(a, b, t):
        return np.array(a) + (np.array(b) - a) * t[..., None]

    for name, (x, y, w, h) in tiles.items():
        j, i = np.mgrid[-7 : h + 7, -7 : w + 7]
        u, v = (i + 0.5) / w, (j + 0.5) / h

        def noise(a, b):
            grid = rng.normal(size=(h // b + 22, w // a + 22))
            col, m = np.floor(i / a).astype(int), np.floor(j / b).astype(int)
            p, q = smooth(i / a - col), smooth(j / b - m)
            return ((1 - p) * grid[m, col] + p * grid[m, col + 1]) * (1 - q) + (
                (1 - p) * grid[m + 1, col] + p * grid[m + 1, col + 1]
            ) * q

        grain = noise(1, 1)
        flow = noise(8, 12)
        ht = grain * 0.04
        lum = 1 + 0.028 * grain + 0.024 * flow
        if name == "face":
            X = abs(u - 0.5) * 2 * pi * 100
            H = 355 - v * 260

            def spot(a, b, c, d):
                return np.exp(-(((X - a) / c) ** 2) - ((H - b) / d) ** 2)

            flush = spot(69, 294, 32, 19) + 0.76 * spot(0, 285, 16, 9)
            color = mix([255, 250, 246], [255, 195, 180], flush)
            lum = (
                0.997
                - 0.231 * spot(51, 243, 33, 20)
                - 0.08 * spot(33, 259, 7, 18)
                - 0.07 * spot(47, 279, 22, 3)
                - 0.115 * spot(0, 294, 14, 2)
                + 0.085 * spot(14, 289, 3, 4)
                - 0.015 * spot(0, 282, 17, 10)
                - 0.042 * spot(0, 290, 17, 5)
                + 0.21 * spot(1, 281, 8, 3.2)
                - 0.18 * spot(36, 304, 5, 4)
            )
            lum -= (
                0.095 * spot(0, 315, 27, 3.1)
                + 0.12 * spot(0, 346, 92, 13)
                + 0.05 * spot(88, 308, 26, 30)
                + 0.12 * spot(100, 202, 23, 83)
            )
            lum += 0.009 * grain + 0.006 * flow
            for a, b, r in [
                (54, 287, 0.96),
                (62, 291, 1.25),
                (77, 287, 1.15),
                (86, 290, 0.8),
                (71, 294, 0.82),
                (69, 285, 0.85),
                (49, 291, 0.7),
                (80, 294, 0.65),
            ]:
                lum -= 0.265 * spot(a, b, r, r)
            ht = grain * 0.009
        elif name == "eye":
            X, Z = 2 * u - 1, 2 * v - 1
            r = np.hypot((X + 0.13) * 1.63, (Z + 0.06) * 1.22)
            angle = np.arctan2(Z, X + 0.15)
            amber = smooth(0.56 - Z * 0.86 + 0.046 * np.sin(angle * 53) + 0.034 * grain)
            color = mix([54, 23, 13], [132, 69, 32], amber)
            color = mix(color, [24, 11, 9], smooth((r - 0.83) / 0.15))
            color = mix(color, [14, 9, 8], smooth((0.72 - r) / 0.055))
            color = mix(color, [255, 243, 225], smooth((r - 0.985) / 0.025))
            lum = 1 - 0.42 * smooth((Z - 0.3) / 0.65) - 0.24 * smooth((np.hypot(X, Z) - 0.83) / 0.17)
            ht *= 0
        elif name == "hair":
            a = 2 * np.sin(2 * pi * u + v * 5) + 1.4 * flow
            warp = u * 77 + 0.19 * a
            fur = (
                0.52 * noise(2, 32)
                + 0.27 * noise(1, 12)
                + 0.38 * np.sin(2 * pi * warp)
                + 0.28 * np.sin(15 * warp)
            )
            color = np.array([248, 248, 248])
            lum = 0.97 + 0.141 * fur + 0.032 * grain + 0.04 * flow - 0.13 * np.sin(2 * pi * u * 5) ** 8
            ht = 0.39 * fur
        elif name in ["wool", "navy", "knit", "fleece", "patch"]:
            fiber = noise(1, 3) + 0.6 * noise(3, 2)
            knit = np.cos(i * 1.48 + np.sin(j * 0.86 + flow * 2)) * 0.44
            fur = 0.48 * grain + 0.64 * fiber + 0.48 * flow + knit
            color = np.array(dict(navy=[61, 62, 79], fleece=[255, 231, 191]).get(name, [244, 244, 244]))
            lum = 0.985 + 0.094 * fur
            ht = 0.39 * fur
            if name == "fleece":
                ht += noise(5, 5) * 0.85
                lum += ht * 0.055
            if name == "patch":
                radius = (abs(u - 0.5) ** 4 + abs(v - 0.5) ** 4) ** 0.25
                seam = np.exp(-(((radius - 0.401) * 46) ** 2))
                dash = smooth(0.6 + np.cos(31 * np.arctan2(v - 0.5, u - 0.5)))
                lum += seam * (0.29 * dash - 0.18)
                ht += seam * (1.4 * dash - 0.6)
        elif name in ["leather", "flap"]:
            color = np.array([129, 70, 42] if name == "leather" else [150, 82, 49])
            ht = 0.1 * grain + 0.09 * flow
            a, b = abs(u - 0.5) * w, abs(v - 0.5) * h
            dist = np.abs(((a / w) ** 3.72 + (b / h) ** 3.72) ** (1 / 3.72) - 0.407) * h
            along = np.arctan2(v - 0.5, u - 0.5) * 95
            seam = np.exp(-((dist / 2.12) ** 2)) * smooth(0.84 + 1.7 * np.cos(along * 0.54))
            if name != "leather":
                color = mix(color, [248, 184, 112], seam * 0.98)
                ht += seam
                lum -= 0.15 * np.exp(-((dist / 4) ** 2))
        else:
            color = np.array(
                dict(
                    brass=[252, 178, 64],
                    button=[255, 194, 91],
                    ink=[39, 18, 15],
                    mouth=[62, 21, 17],
                    sole=[133, 77, 43],
                    plain=[255, 255, 255],
                )[name]
            )
            if name in ("plain", "ink", "mouth"):
                lum = 1 + grain * 0
                ht *= 0
            if name == "brass":
                radius = np.hypot(u - 0.5, v - 0.5)
                lum += 0.41 * np.exp(-((u - 0.38) ** 2 + (v - 0.64) ** 2) / 0.035) - 0.26 * smooth(
                    (radius - 0.34) * 12
                )
                lum += 0.25 * np.exp(-(((radius - 0.431) / 0.019) ** 2))
            if name == "button":
                r = np.hypot(u - 0.5, v - 0.5)
                holes = np.hypot(abs(u - 0.5) - 0.105, v - 0.5)
                lum -= 0.75 * smooth((0.067 - holes) * 120) + 0.25 * np.exp(
                    -(((r - 0.34) / 0.035) ** 2)
                )
                ht -= 2 * smooth((0.067 - holes) * 110)
        region = np.s_[y - 7 : y + h + 7, x - 7 : x + w + 7, :3]
        albedo[region] = np.clip(color * lum[..., None] / 255, 0, 1)
        dy, dx = np.gradient(ht)
        n = np.stack((-dx, -dy, np.ones_like(dx)), axis=2)
        normal[region] = 0.5 + 0.5 * n / np.linalg.norm(n, axis=2, keepdims=True)
    maps = []
    for name, data in [("BaseColor", albedo), ("Normal", normal)]:
        im = bpy.data.images.new("Explorer_" + name, 1024, 1024, alpha=False, is_data=True)
        im.colorspace_settings.name = "Non-Color"
        im.pixels.foreach_set(data.ravel())
        im.filepath_raw = str(TEX / (im.name + ".png"))
        im.file_format = "PNG"
        im.save()
        if name == "BaseColor":
            im.colorspace_settings.name = "sRGB"
        maps.append(im)
    return maps


mats = {}
objects = {}


def materials():
    maps = paint()
    for name, rough in zip(
        ["Skin", "Hair", "Jacket", "Scarf", "Trail", "Eyes"], [0.63, 0.66, 0.84, 0.81, 0.54, 0.24]
    ):
        mat = bpy.data.materials.new("Explorer " + name)
        mats[name] = mat
        mat.use_nodes = True
        tree = mat.node_tree
        bs = tree.nodes.get("Principled BSDF")
        bs.inputs["Roughness"].default_value = rough
        bs.inputs["Specular IOR Level"].default_value = (
            0.095 if name == "Hair" else (0.145 if name != "Eyes" else 0.065)
        )
        if name in ["Jacket", "Scarf", "Hair"]:
            bs.inputs["Sheen Weight"].default_value = 0.012 if name == "Hair" else 0.09
        for j, im in enumerate(maps):
            node = tree.nodes.new("ShaderNodeTexImage")
            node.location = (-710, 315 - 370 * j)
            node.image = im
            if j:
                nm = tree.nodes.new("ShaderNodeNormalMap")
                nm.location = (-300, -70)
                nm.inputs["Strength"].default_value = 0.63
                tree.links.new(node.outputs[0], nm.inputs["Color"])
                tree.links.new(nm.outputs[0], bs.inputs["Normal"])
            else:
                node.name = "Atlas"
                output = node.outputs[0]
                if name not in ["Trail", "Eyes"]:
                    tint = tree.nodes.new("ShaderNodeMixRGB")
                    tint.name = "Tint"
                    tint.label = "Base color × light detail"
                    tint.blend_type = "MULTIPLY"
                    tint.inputs[0].default_value = 1
                    tint.location = (-320, 320)
                    tree.links.new(output, tint.inputs[1])
                    output = tint.outputs[0]
                tree.links.new(output, bs.inputs["Base Color"])


def look(skin, style, color, outfit):
    for name, c in zip(
        ["Skin", "Hair", "Jacket", "Scarf"], [skins[skin], colors[color], *outfits[outfit]]
    ):
        mat = mats[name]
        mat.diffuse_color = linear(c)
        mat.node_tree.nodes["Tint"].inputs[2].default_value = linear(c)
        mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = linear(c)
    for name in styles:
        if name in objects:
            ob = objects[name]
            ob.hide_viewport = ob.hide_render = name != styles[style]


verts, weights, faces, coords = [], [], [], []


def point(p, w, u, v):
    verts.append(tuple(world(p)))
    weights.append({w: 1} if isinstance(w, str) else w)
    return (len(verts) - 1, u, v)


def poly(row, tile):
    faces.append([p[0] for p in row])
    coords.extend(uv(tile, u, v) for _, u, v in row)


def strip(rows, tile, wrap=True, cap=True):
    size = len(rows[0])
    for row, nxt in zip(rows, rows[1:]):
        for j in range(size):
            b = (j + 1) % size
            quad = [row[j], row[b], nxt[b], nxt[j]]
            if b == 0 and wrap:
                for k in (1, 2):
                    quad[k] = (quad[k][0], 1, quad[k][2])
            poly(quad, tile)
    if cap:
        for row in (rows[0][::-1], rows[-1]):
            if wrap:
                row = [
                    (i, 0.49 + 0.01 * cos(2 * pi * u), 0.49 + 0.01 * sin(2 * pi * u)) for i, u, v in row
                ]
            poly(row, tile)


def finish(name, material=None):
    mesh = bpy.data.meshes.new(name + " topology")
    mesh.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    objects[name] = obj
    mesh.materials.append(mats[material or name])
    layer = mesh.uv_layers.new(name="Atlas")
    layer.uv.foreach_set("vector", np.asarray(coords, dtype=np.float32).ravel())
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = True
    obj.parent = rig
    for i, wt in enumerate(weights):
        for bone, value in wt.items():
            if value > 0:
                group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
                group.add([i], value, "REPLACE")
    mod = obj.modifiers.new("Explorer rig", "ARMATURE")
    mod.object = rig
    mesh.update()
    print(name, len(verts), "vertices", sum(len(p.vertices) - 2 for p in mesh.polygons), "triangles")
    for arr in (verts, weights, faces, coords):
        arr.clear()
    return obj


def sweep(knots, n, m, tile, bone, frame=(1, 0, 0), ridge=0):
    path = sample(knots, n) if n else knots
    axis = V(frame)
    rows = []
    for i, (x, y, h, w, d) in enumerate(path):
        tangent = (V(path[min(i + 1, len(path) - 1)][:3]) - V(path[max(i - 1, 0)][:3])).normalized()
        across = tangent.cross(axis).normalized()
        axis = across.cross(tangent).normalized()
        row = []
        t = i / (len(path) - 1)
        for j in range(m):
            a = 2 * pi * j / m
            f = 1 + ridge * cos(4 * a + t)
            p = V((x, y, h)) + (axis * (w * cos(a)) + across * (d * sin(a))) * f
            wt = bone(p) if callable(bone) else bone
            row.append(point(p, wt, j / m, t))
        rows.append(row)
    strip(rows, tile)


def signpow(a, p):
    return math.copysign(abs(a) ** p, a)


def loft(profile, n, tile, bone, power=1, shape=None):
    rows = []
    for i, (h, x, y, w, d) in enumerate(profile):
        row = []
        for j in range(n):
            u = j / n
            a = 2 * pi * (u - 0.5)
            p = V((x + w * signpow(sin(a), power), y - d * signpow(cos(a), power), h))
            if shape:
                p = shape(p, a, i)
            wt = bone(p) if callable(bone) else bone
            row.append(point(p, wt, u, 1 - i / (len(profile) - 1)))
        rows.append(row)
    strip(rows, tile)


# High resolution head sections: H, half breadth, front depth, rear depth.
profiles = [
    (96, 2, 22, 24),
    (110, 54, -33, 77),
    (139, 85, -72, 100),
    (180, 98, -95, 111),
    (220, 100, -102, 114),
    (250, 98, -98, 110),
    (280, 98, -99, 104),
    (301, 96, -101, 94),
    (316, 89, -99, 81),
    (333, 71, -92, 55),
    (345, 48, -82, 20),
    (352, 26, -74, -29),
    (354, 3, -58, -54),
]


def volume(section, a):
    h, w, f, b = section
    x = w * sin(a)
    y = (b + f) * 0.5 - (b - f) * 0.5 * signpow(cos(a), 0.79)
    if cos(a) > 0:

        def g(cx, cy, rx, ry):
            return exp(-(((abs(x) - cx) / rx) ** 2) - ((h - cy) / ry) ** 2)

        y += 6 * g(47, 255, 27, 23) - 9 * g(60, 292, 30, 24) - 3 * g(41, 225, 34, 20)
        y -= 3 * g(0, 277, 9, 18)
        # Rounded button nose with a shallow groove under each wing.
        radius = (x / 17.1) ** 2 + ((h - 285.2) / 10.6) ** 2
        y -= 14.8 * max(0, 1 - radius) ** 0.53 + 2.2 * g(11, 288, 6, 5)
        y += 2.6 * g(9, 292, 4, 2.6) + 2 * g(36, 303, 5, 5)
        y -= 2 * g(0, 318, 25, 5)
    return (x, y, h)


def sculpt():
    n = 144
    high = [volume(section, 2 * pi * j / n) for section in sample(profiles, 158) for j in range(n)]
    quads = [
        (i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j)
        for i in range(157)
        for j in range(n)
    ]
    quads.extend([tuple(reversed(range(n))), tuple(range(len(high) - n, len(high)))])
    mesh = bpy.data.meshes.new("Sculpt")
    mesh.from_pydata(high, [], quads)
    ob = bpy.data.objects.new("Sculpt", mesh)
    scene.collection.objects.link(ob)
    active(ob)
    mesh.remesh_voxel_size = 1.55
    bpy.ops.object.voxel_remesh()
    sm = ob.modifiers.new("Polish", "SMOOTH")
    sm.factor = 0.8
    sm.iterations = 5
    bpy.ops.object.modifier_apply(modifier=sm.name)
    tree = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    bpy.data.objects.remove(ob, do_unlink=True)
    bpy.data.meshes.remove(mesh)
    return tree


def head():
    global skin_tree
    tree = sculpt()
    rows = []
    heights = [
        98,
        103,
        113,
        126,
        144,
        165,
        184,
        202,
        216,
        227,
        237,
        246,
        254,
        261,
        267,
        272,
        275,
        278,
        281,
        283,
        285,
        288,
        290,
        292,
        294,
        296,
        299,
        303,
        308,
        313,
        318,
        325,
        332,
        338,
        343,
        348,
        351,
        353,
    ]
    n = 56
    for h in heights:
        row = []
        center = np.interp(h, [p[0] for p in profiles], [(p[2] + p[3]) / 2 for p in profiles])
        for j in range(n):
            t = j / n - 0.5
            a = (
                t * 2 * pi
                - 0.61 * sin(2 * pi * t)
                - (0.064 + 0.041 * exp(-(((h - 286) / 21) ** 2))) * sin(4 * pi * t)
            )
            p = tree.ray_cast(V((0, center, h)), V((sin(a), -cos(a), 0)))[0]
            if p is None:
                raise ValueError((h, a))
            row.append(point(p, "Head", 0.5 + a / (2 * pi), (355 - h) / 260))
        rows.append(row)
    strip(rows, "face")
    skin_tree = BVHTree.FromPolygons([(x / S, y / S, 910 - z / S) for x, y, z in verts], faces)
    for s in [-1, 1]:
        rows = []
        for r, offset in [
            (0.13, 12),
            (0.74, 8),
            (1, 0),
            (0.94, -11),
            (0.76, -18),
            (0.56, -18),
            (0.42, -12),
            (0.21, -7),
        ]:
            row = []
            for j in range(16):
                a = 2 * pi * j / 16
                x = 102 + r * (22 * cos(a) + 4 * sin(a)) - offset * 0.57
                h = 286 - 32 * r * sin(a)
                y = 16 + r * 20 * cos(a) + offset * 0.74
                row.append(point((s * x, y, h), "Head", j / 16, r))
            rows.append(row)
        strip(rows, "plain")
        # Narrow rolled upper lids seated underneath the dark lash line.
        arc = []
        for i in range(15):
            a = 0.02 + 3.1 * i / 14
            w = 0.24 + 1.85 * sin(a)
            arc.append((*project(s * (50 + 25.5 * cos(a)), 257 - 25.6 * sin(a), -0.31), w, w * 0.84))
        sweep(arc, 0, 6, "plain", "Head", (0, 1, 0))
    loft(
        [(322, 0, 0, 35, 40), (351, 0, 0, 32, 36), (394, 0, 0, 40, 43)],
        16,
        "plain",
        lambda p: blend("Head", "Chest", ease((p.z - 337) / 39)),
    )


def project(x, h, d=0):
    q = skin_tree.ray_cast(V((x, -220, h)), V((0, 1, 0)))[0]
    return q - V((0, d, 0))


def eyes():
    for s in (-1, 1):

        def eye_point(a, r, d):
            x = 50 + 25 * r * cos(a)
            h = 258 - 22 * r * sin(a) * (1.03 + 0.08 * cos(a)) - 2.4 * max(0, -sin(a)) ** 6
            return project(s * x, h, d)

        rows = []
        for r, d in [
            (1.08, -5),
            (1.015, -0.35),
            (0.956, 2.1),
            (0.82, 5.7),
            (0.59, 9.1),
            (0.33, 11.1),
            (0.09, 11.9),
        ]:
            row = []
            for j in range(24):
                a = 2 * pi * j / 24
                row.append(
                    point(eye_point(a, r, d), "Head", 0.5 + 0.46 * r * cos(a), 0.5 + 0.46 * r * sin(a))
                )
            rows.append(row)
        strip(rows, "eye", False)
        for x, h, r in [(-6, -6, 2.68), (7, -5, 1.94)]:
            dx = x - 3 * s
            d = 12 - 10 * ((dx / 24) ** 2 + (h / 22) ** 2)
            p = project(s * 50 + dx, 257 + h, d)
            sweep(
                [
                    (*list(p + V((0, a, 0))), r * k, r * k)
                    for a, k in [(1.6, 0.82), (-0.45, 1), (-1.12, 0.52)]
                ],
                0,
                9,
                "plain",
                "Head",
            )
    finish("Eyes")
    for s in (-1, 1):
        lid = []
        for i in range(17):
            a = -0.42 + 3.81 * i / 16
            p = eye_point(a, 1, 1.4)
            w = (1.08 + 2.5 * max(0, sin(a)) ** 0.6) * (0.25 + 0.75 * sin(pi * i / 16) ** 0.44)
            lid.append((*p, w, w))
        sweep(lid, 0, 7, "ink", "Head", (0, 1, 0))
        for i in range(3):
            p = eye_point(0.33 + i * 0.17, 1, 1)
            sweep(
                [(*p, 1.65, 1.65), (*list(p + V((s * (4 - i * 0.4), 1, -2 - i))), 0.24, 0.24)],
                0,
                5,
                "ink",
                "Head",
                (0, 1, 0),
            )
        brow = []
        for i in range(12):
            t = i / 11
            x = 28 + 49 * t
            h = 204 - 7 * sin(t * pi) + 14 * t**2
            w = 6.2 * (1 - t**2) * (0.26 + 0.74 * ease(t * 12)) + 0.38
            brow.append((*project(s * x, h, 0.9), w, w * 0.51))
        sweep(brow, 0, 8, "ink", "Head", (0, 0, 1))
    smile = []
    for j in range(21):
        t = j / 10 - 1
        p = project(t * 36, 314 - 6 * t * t - 5 * t**4, 0.06)
        r = 1.02 + 0.58 * t**6
        smile.append((*p, r, r))
    sweep(smile, 0, 6, "mouth", "Head", (0, 0, 1))
    for s in [-1, 1]:
        sweep(
            [
                (*project(s * x, h, 0.32), w, w)
                for x, h, w in [(6, 293, 0.12), (9, 291.6, 0.69), (12, 292, 0.18)]
            ],
            0,
            5,
            "mouth",
            "Head",
            (0, 0, 1),
        )


def active(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


sides = [(-1, "R"), (1, "L")]


def skeleton():
    data = bpy.data.armatures.new("Explorer")
    rig = bpy.data.objects.new("Explorer", data)
    scene.collection.objects.link(rig)
    active(rig)
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, a, b, parent=None):
        e = data.edit_bones.new(name)
        e.head = world(a)
        e.tail = world(b)
        if parent:
            e.parent = data.edit_bones[parent]

    # A vertical root is reconstructed up to the Hips joint by the FBX
    # importer. A forward root keeps the independent hip translations.
    bone("Root", (0, 0, 910), (0, -53, 910))
    bone("Hips", (0, 0, 586), (0, 0, 540), "Root")
    bone("Spine", (0, 0, 540), (0, 0, 465), "Hips")
    bone("Chest", (0, 0, 465), (0, 0, 390), "Spine")
    bone("Neck", (0, 0, 390), (0, 0, 340), "Chest")
    bone("Head", (0, 0, 340), (0, 0, 122), "Neck")
    for s, side in sides:
        shoulder = (89 * s, 1, 440)
        elbow = (144 * s, 4, 495)
        wrist = (193 * s, -4, 548)
        knee = (55 * s, -5, 711)
        ankle = (64 * s, 4, 845)
        bone("Shoulder." + side, (31 * s, 0, 420), shoulder, "Chest")
        bone("UpperArm." + side, shoulder, elbow, "Shoulder." + side)
        bone("Forearm." + side, elbow, wrist, "UpperArm." + side)
        bone("Hand." + side, wrist, (237 * s, -10, 611), "Forearm." + side)
        bone("Thigh." + side, (46 * s, 0, 586), knee, "Hips")
        bone("Shin." + side, knee, ankle, "Thigh." + side)
        bone("Foot." + side, ankle, (66 * s, -78, 887), "Shin." + side)
    bpy.ops.object.mode_set(mode="OBJECT")
    data.display_type = "STICK"
    return rig


# A fluted sweep from the hairline to the tie, with an offset part.
def roots():
    rows = []
    n = 64
    for k, t in enumerate([-0.06, 0, 0.09, 0.21, 0.34, 0.48, 0.61, 0.74, 0.86, 0.94, 0.99]):
        row = []
        for j in range(n):
            u = j / n
            a = 2 * pi * (u - 0.5)
            start = np.interp(
                abs(a),
                [0, 0.36, 0.7, 0.95, 1.25, 1.54, 1.89, 2.4, pi],
                [157, 155, 178, 208, 258, 240, 307, 325, 328],
            )
            lat = math.asin((start - 216) / 131)
            p = V((sin(a) * cos(lat), -cos(a) * cos(lat), sin(lat)))
            pole = V((0, 0.72, -0.694))
            angle = math.acos(max(-1, min(1, p.dot(pole))))
            q = (p * sin((1 - t) * angle) + pole * sin(t * angle)) / sin(angle)
            amp = 1 + (
                0.018 * cos(16 * a + 0.7 * sin(3 * a) + 2 * t) + 0.007 * cos(29 * a - 1.3 * t)
            ) * (0.4 + 0.6 * ease(t * 6))
            amp *= 0.69 if k == 0 else 1
            if q.y > 0 and q.z > 0.2:
                amp *= 1 + 0.015 * ease((q.z - 0.2) / 0.38)
            row.append(
                point(
                    (
                        122 * q.x * amp,
                        20 + 135 * q.y * amp,
                        215 + (131 if q.z > 0 else 125) * q.z * amp,
                    ),
                    "Head",
                    u,
                    k / 10,
                )
            )
        rows.append(row)
    strip(rows, "hair")


def bangs():
    for s in [-1, 1]:
        sweep(
            [
                (s * 72, -48, 180, 15, 11),
                (s * 90, -35, 217, 22, 16),
                (s * 93, -22, 254, 14, 10),
                (s * 94, -14, 279, 3, 2),
            ],
            9,
            8,
            "hair",
            "Head",
            (1, 0, 0),
            0.07,
        )
        sweep(
            [
                (s * 69, -50, 164, 14, 14),
                (s * 96, -38, 187, 30, 28),
                (s * 101, 6, 213, 33, 26),
                (s * 92, 61, 207, 32, 26),
                (s * 56, 112, 177, 11, 12),
            ],
            12,
            10,
            "hair",
            "Head",
            (0, 0, 1),
            0.085,
        )
    sweep(
        [
            (30, -78, 154, 14, 12),
            (13, -87, 128, 24, 22),
            (-34, -76, 127, 33, 29),
            (-82, -44, 155, 27, 26),
            (-98, -3, 160, 20, 17),
            (-74, 57, 123, 7, 8),
        ],
        14,
        10,
        "hair",
        "Head",
        (0, 1, 0),
        0.08,
    )
    sweep(
        [
            (32, -90, 155, 8, 8),
            (19, -96, 142, 21, 19),
            (-12, -100, 148, 28, 24),
            (-49, -93, 171, 23, 22),
            (-86, -66, 174, 21, 19),
            (-104, -25, 153, 10, 9),
            (-92, 2, 140, 2, 2),
        ],
        18,
        12,
        "hair",
        "Head",
        (0, 0, 1),
        0.065,
    )
    sweep(
        [
            (29, -91, 156, 4, 4),
            (53, -94, 157, 21, 16),
            (82, -72, 173, 26, 22),
            (105, -37, 200, 27, 23),
            (102, 12, 199, 25, 22),
            (92, 63, 174, 4, 5),
        ],
        15,
        10,
        "hair",
        "Head",
        (0, 0, 1),
        0.068,
    )


def coil(center, radius, axis, n=32, m=11, twist=1.14):
    rows = []
    axis = V(axis).normalized()
    right = axis.orthogonal().normalized()
    up = right.cross(axis)
    for i in range(m):
        t = i / (m - 1)
        b = (t - 0.5) * 3.01
        row = []
        for j in range(n):
            a = 2 * pi * j / n
            theta = a + twist * t
            r = radius * (1 + 0.022 * cos(a * 8) + 0.013 * sin(5 * a + b) + 0.03 * sin(3 * a + b * 2))
            p = (
                V(center)
                + axis * (sin(b) * radius * 0.91)
                + (right * cos(theta) + up * sin(theta)) * cos(b) * r
            )
            row.append(point(p, "Head", j / n, t))
        rows.append(row)
    strip(rows, "hair")


def hair(style):
    roots()
    if style == "Curls":
        for j in range(10):
            a = 2 * pi * j / 10
            coil(
                (87 * sin(a), 15 - 85 * cos(a), 162 - 23 * cos(a) + 7 * sin(3 * a)),
                39 + 4 * sin(5 * a + 1),
                (sin(a), -cos(a), -0.38),
                16,
                7,
                2.12,
            )
        for j in range(5):
            a = 2 * pi * j / 5 + 0.47
            coil((48 * sin(a), 24 - 46 * cos(a), 123), 39, (0.2, -1, -0.8), 14, 6, 2)
    else:
        bangs()
        if style == "Bun":
            coil((-2, 117, 96), 76, (0.02, 0.86, -0.68), 40, 13)
        else:
            for s in [-1, 1]:
                coil((111 * s, 78, 133), 58, (s, 0.6, -0.7), 28, 10)
    # Put the crown at H=90. Leave tied hair free above it.
    count = len(verts) - dict(Bun=520, Puffs=560, Curls=0)[style]
    crown = max(z for x, y, z in verts[:count])
    for i, (x, y, z) in enumerate(verts[:count]):
        verts[i] = (x, y, z + (1.31 - crown) * ease((z - 1.16) / (crown - 1.16)))
    finish(style, "Hair")


def studio():
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 12
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.view_settings.look = "None"
    world = bpy.data.worlds.new("Parchment")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (1, 0.935, 0.85, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.46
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
    bs.inputs["Emission Color"].default_value = (1, 0.935, 0.85, 1)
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
        ob.rotation_euler = (V((0, 0, 1.35)) - ob.location).to_track_quat("-Z", "Y").to_euler()

    lamp("Softbox", (-0.86, -1.38, 2.19), 56, 1.25, (1, 0.86, 0.73))
    lamp("Bounce", (1.25, -0.95, 1.47), 22, 1.45, (0.89, 0.94, 1))
    lamp("Rim", (0 - 0.64, 0.94, 2.06), 46, 1.05, (1, 0.93, 0.75))
    # Separate the backdrop from ambient illumination.
    nt = world.node_tree
    bg = nt.nodes["Background"]
    bg.inputs[1].default_value = 0.32
    rays = nt.nodes.new("ShaderNodeLightPath")
    strength = nt.nodes.new("ShaderNodeMath")
    strength.operation = "MULTIPLY_ADD"
    strength.inputs[1].default_value = 0.71
    strength.inputs[2].default_value = 0.32
    nt.links.new(rays.outputs["Is Camera Ray"], strength.inputs[0])
    nt.links.new(strength.outputs[0], bg.inputs[1])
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


def capture(name, az, el, width, height, offset=0, center=467):
    scene.render.resolution_x = round(512 * width / max(width, height))
    scene.render.resolution_y = round(512 * height / max(width, height))
    view(name, az, el, S * max(width, height), S * offset, (910 - center) * S)
    bpy.ops.render.render(write_still=True)


def compare(number, face_only=False):
    art = HERE.parents[3] / "docs/art/concepts-v1"
    sheet = HERE / "reference/Explorer_Turnaround.png"

    def pair(source, crop, label, h=480):
        return [
            "(",
            str(source),
            "-crop",
            crop,
            "+repage",
            "-resize",
            f"x{h}",
            ")",
            "(",
            label + ".png",
            "-resize",
            f"x{h}",
            ")",
        ]

    if face_only:
        cmd = [
            "(",
            *pair(sheet, "312x312+189+73", "face", 420),
            "+append",
            ")",
            "(",
            *pair(art / "wardrobe.png", "292x292+284+89", "portrait", 420),
            "+append",
            ")",
            "-append",
        ]
    else:
        cmd = [
            "(",
            *pair(sheet, "550x940+68+0", "front"),
            *pair(sheet, "412x940+648+0", "side"),
            *pair(sheet, "550x940+1058+0", "back"),
            "+append",
            ")",
            "(",
            *pair(sheet, "312x312+189+73", "face", 380),
            *pair(art / "forest-a.png", "355x530+337+331", "trail", 380),
            "+append",
            ")",
            "-gravity",
            "center",
            "-background",
            "#fff7eb",
            "-append",
        ]
    run(["magick", *cmd, f"round-{int(number):02}.png"], cwd=OUT, check=True)


def portraits():
    capture("face", 0, 0, 312, 312, 0, 229)
    capture("portrait", -16, 2, 321, 321, 0, 231)


def build():
    global rig
    materials()
    rig = skeleton()
    head()
    for s, side in sides:
        hand(s, side)
    finish("Skin")
    eyes()
    for s, side in sides:
        legs(s, side)
    backpack()
    finish("Trail")
    jacket()
    scarf()
    for style in styles:
        hair(style)
    animate()

    look(*default)
    studio()


def spine(p):
    if p.z < 472:
        return blend("Chest", "Spine", ease((p.z - 419) / 53))
    return blend("Spine", "Hips", ease((p.z - 472) / 79))


def hand(s, side):
    bone = "Hand." + side
    # Sweep the palm down to the fingertips. Roll the four pads into
    # the contour, including a scalloped distal edge and shallow grooves.
    rows = []
    for t, (x, y, h, w, d) in enumerate(
        [
            (186, -7, 540, 14, 23),
            (198, -9, 555, 18, 30),
            (211, -10, 570, 19, 34),
            (224, -10, 583, 16, 33),
            (232, -9, 597, 12, 31),
            (238, -8, 611, 10, 29),
            (240, -8, 618, 7, 25),
            (240, -8, 621, 3, 20),
        ]
    ):
        row = []
        for j in range(24):
            a = 2 * pi * j / 24
            across = signpow(sin(a), 0.88)
            groove = (0.5 + 0.5 * cos(4 * pi * across)) ** 3 * ease((t - 2) / 3)
            dx = w * signpow(cos(a), 0.8) * (1 - 0.39 * groove)
            p = (
                s * (x + dx * 0.85),
                y + across * d,
                h - dx * 0.46 - (7 * across**2 + 5.2 * groove) * ease((t - 3) / 3),
            )
            row.append(point(p, bone, j / 24, t / 7))
        rows.append(row)
    strip(rows, "plain")
    sweep(
        [
            (s * x, y, h, w, w * 0.95)
            for x, y, h, w in [
                (203, -20, 561, 10),
                (202, -31, 574, 13),
                (197, -40, 587, 11),
                (197, -43, 595, 7.8),
                (197, -43, 599, 3),
            ]
        ],
        6,
        9,
        "plain",
        bone,
        (0, 0, 1),
    )


def armweight(side):
    def weights(p):
        x = abs(p.x)
        t = (x - 89 + p.z - 440) * 0.5
        if t < 29:
            return blend("Chest", "UpperArm." + side, ease((t + 22) / 48))
        return blend("UpperArm." + side, "Forearm." + side, ease((t - 29) / 52))

    return weights


# Contour loft in the XH plane for shaped patch pockets, hardware and bag.
def panel(x, y, h, w, d, height, tile, bone, profile=None, n=16, power=0.51, shape=None, front=-1):
    rows = []
    if profile is None:
        profile = [(0.7, -1), (0.96, -0.55), (1, 0.08), (0.94, 0.73), (0.76, 0.96), (0.36, 1)]
    for r, depth in profile:
        row = []
        for j in range(n):
            a = j * 2 * pi / n
            ax = r * signpow(cos(a), power)
            ah = r * signpow(sin(a), power)
            p = V((x + w * ax, y + front * d * depth, h - height * ah))
            if shape:
                p = shape(p, ax, ah)
            row.append(point(p, bone(p) if callable(bone) else bone, 0.5 + 0.49 * ax, 0.5 + 0.49 * ah))
        rows.append(row)
    strip(rows, tile, False)


coat = [
    (382, 0, 1, 54, 51),
    (392, 0, 1, 73, 66),
    (410, 0, 0, 89, 77),
    (437, 0, -1, 94, 81),
    (465, 0, -3, 88, 83),
    (507, 0, -5, 89, 87),
    (550, 0, -5, 102, 94),
    (583, 0, -5, 112, 100),
    (597, 0, -5, 111, 99),
    (605, 0, -5, 107, 95),
    (609, 0, -5, 98, 89),
    (610, 0, -5, 80, 74),
]


def jacket():
    def closure(p, a, i):
        p.y += 3 * exp(-(((p.x - 19) / 3.5) ** 2)) if cos(a) > 0.5 else 0
        p.z -= 5 * sin(a) ** 2 * ease((i - 5) / 3)
        return p

    def hem(p):
        if p.z < 548:
            return spine(p)
        loading = 0.42 * ease((p.z - 548) / 58) * ease(abs(p.x) / 45)
        return blend("Hips", "Thigh." + ("L" if p.x > 0 else "R"), loading)

    loft(coat, 32, "wool", hem, 0.86, closure)
    for s, side in sides:
        arm = [
            (61, -1, 420, 21, 24),
            (80, 0, 428, 33, 37),
            (100, 1, 443, 38, 43),
            (124, 3, 467, 37, 41),
            (145, 3, 491, 35, 40),
            (159, 0, 506, 36, 42),
            (173, -2, 521, 38, 44),
            (181, -3, 529, 36, 39),
            (185, -4, 534, 30, 33),
        ]
        sweep(
            [(s * x, y, h, w, d) for x, y, h, w, d in arm], 0, 16, "wool", armweight(side), (s, 0, -1)
        )

        def pocket(p, a, b):
            p.y += 0.00435 * p.x**2 - 0.135 * (p.z - 550)
            p.x += s * (3 - 4 * b)
            return p

        panel(s * 65, -100, 551, 28, 12, 30, "patch", hem, n=16, power=0.48, shape=pocket)
    finish("Jacket")


def scarf():
    # Two loose, overlapping turns and one rounded, flared end.
    for turn in (0, 1):

        def fold(p, a, i):
            p.z += (
                max(-cos(a), 0) ** 2 * 7
                + max(cos(a), 0) ** 3 * 16
                + sin(a) * (7 if turn else -7)
                + 3 * sin(3 * a + 0.6)
            )
            return p

        h = 351 + 23 * turn
        profile = [
            (h + dh, 0, -4, w + 9 * turn, d + 7 * turn)
            for dh, w, d in [
                (-17, 51, 56),
                (-16, 67, 69),
                (-10, 76, 76),
                (0, 81, 81),
                (11, 78, 79),
                (17, 67, 73),
                (18, 48, 59),
            ]
        ]
        loft(
            profile,
            28,
            "knit",
            lambda p: blend("Chest", "Head", 0.36 * ease((385 - p.z) / 41)),
            0.98,
            fold,
        )
    loft(
        [
            (389, 0, -81, 26, 13),
            (414, 0, -86, 32, 14),
            (449, -1, -95, 35, 16),
            (469, 0, -98, 40, 16),
            (478, 1, -98, 37, 14),
            (483, 1, -97, 29, 12),
        ],
        20,
        "knit",
        spine,
        0.56,
    )
    finish("Scarf")


def legs(s, side):
    hip, shin, foot = "Thigh." + side, "Shin." + side, "Foot." + side

    def legweight(p):
        if p.z < 646:
            return blend("Hips", hip, ease((p.z - 577) / 91))
        return blend(hip, shin, ease((p.z - 670) / 81))

    loft(
        [
            (h, x * s, y, w, d)
            for h, x, y, w, d in [
                (549, 43, 0, 43, 53),
                (586, 45, 0, 48, 71),
                (614, 46, 1, 47, 61),
                (650, 49, 1, 46, 56),
                (687, 53, -3, 44, 57),
                (710, 55, -5, 44, 54),
                (729, 58, -2, 43, 54),
                (750, 60, 1, 44, 55),
                (764, 61, 2, 41, 51),
                (780, 62, 2, 36, 44),
            ]
        ],
        18,
        "navy",
        legweight,
        0.89,
    )

    def fluff(p, a, i):
        p.z += sin(7 * a + i * 0.5) * 1.62
        p.y += sin(8 * a + i) * 1.25
        return p

    loft(
        [
            (h, s * 63, 3, w, d)
            for h, w, d in [
                (762, 40, 46),
                (765, 48, 54),
                (770, 51, 59),
                (783, 52, 60),
                (799, 51, 58),
                (806, 47, 54),
                (808, 39, 49),
            ]
        ],
        20,
        "fleece",
        shin,
        0.85,
        fluff,
    )

    # The toe projects forward well past the ankle. The heel stays vertical.
    def bootweight(p):
        return blend(shin, foot, ease((p.z - 807) / 43))

    loft(
        [
            (h, s * x, y, w, d)
            for h, x, y, w, d in [
                (789, 63, 4, 39, 46),
                (813, 64, 4, 39, 47),
                (839, 65, 2, 40, 50),
                (848, 66, -7, 41, 59),
                (855, 67, -16, 43, 68),
                (862, 68, -20, 45, 73),
                (870, 68, -22, 46, 78),
                (880, 69, -22, 46, 79),
                (889, 69, -21, 45, 76),
                (895, 69, -21, 42, 71),
            ]
        ],
        18,
        "leather",
        bootweight,
        0.79,
    )
    loft(
        [
            (h, 69 * s, -21, w, d)
            for h, w, d in [
                (886, 43, 73),
                (889, 47, 80),
                (894, 48, 81),
                (905, 48, 81),
                (906, 46, 79),
                (907, 42, 75),
            ]
        ],
        16,
        "sole",
        foot,
        0.74,
    )
    for i in range(5):
        y = -73 + i * 25
        loft([(905, 69 * s, y, 36, 7), (910, 69 * s, y, 34, 5)], 8, "sole", foot, 0.55)
    sweep(
        [
            (s * x, y, h, w, d)
            for x, y, h, w, d in [
                (171, -3, 518, 33, 40),
                (174, -3, 522, 39, 45),
                (180, -4, 528, 41, 46),
                (189, -4, 537, 40, 44),
                (194, -4, 542, 36, 41),
                (196, -5, 544, 28, 34),
            ]
        ],
        0,
        16,
        "fleece",
        "Forearm." + side,
        (s, 0, -1),
    )


def backpack():
    def shape(p, a, b):
        p.y -= 10 * b + 9 * a * a
        p.x *= 1 - 0.09 * b
        return p

    panel(0, 103, 484, 87, 36, 83, "leather", "Chest", n=20, shape=shape, front=1)
    panel(0, 134, 496, 73, 10, 53, "flap", "Chest", n=20, shape=shape, front=1)

    def flap(p, a, b):
        p.z -= 10 * a * a * max(0, -b) + 4 * a * a
        p.y -= 14 * b + 12 * a * a
        return p

    panel(0, 130, 444, 72, 16, 42, "flap", "Chest", n=20, power=0.56, shape=flap, front=1)
    panel(0, 147, 491, 15, 8, 23, "leather", "Chest", n=12, front=1)
    panel(0, 155, 468, 13, 9, 13, "brass", "Chest", n=18, power=1, front=1)
    handle = [(32 * cos(a), 91 - 6 * sin(a), 412 - 41 * sin(a), 6, 8) for a in np.linspace(0, pi, 12)]
    sweep(handle, 0, 8, "leather", "Chest", (0, 1, 0))
    for s, side in sides:
        path = [
            (69, 95, 425),
            (69, 69, 405),
            (68, 39, 391),
            (67, 8, 385),
            (66, -28, 389),
            (66, -55, 401),
            (67, -70, 425),
            (69, -72, 449),
            (76, -67, 478),
            (84, -55, 501),
            (91, -32, 516),
            (95, 1, 521),
            (92, 38, 514),
            (84, 77, 490),
        ]
        # Frame turns from X on the shoulder to vertical under the arm.
        rows = []
        for i, (x, y, h) in enumerate(path):
            row = []
            theta = ease((i - 7) / 4) * pi / 2
            tangent = (V(path[min(i + 1, len(path) - 1)]) - V(path[max(i - 1, 0)])).normalized()
            normal = tangent.cross(V((cos(theta), 0, -sin(theta)))).normalized()
            across = normal.cross(tangent)
            for j in range(8):
                a = pi * j / 4
                p = (
                    V((x, y, h))
                    + across * (13 * signpow(cos(a), 0.5))
                    + normal * (6 * signpow(sin(a), 0.55))
                )
                p.x *= s
                row.append(point(p, "Chest", j / 8, i / (len(path) - 1)))
            rows.append(row)
        strip(rows, "leather")
        knots = [
            (
                s * (70 + 15 * signpow(cos(a), 0.44) + 2 * sin(a)),
                -80 + 2 * s * cos(a),
                445 + 12 * signpow(sin(a), 0.44),
                3.3,
                3.3,
            )
            for a in np.linspace(0, 2 * pi, 17)
        ]
        sweep(knots, 0, 6, "brass", "Chest", (0, 1, 0))
    for h, y in [(513, -94), (563, -103)]:
        panel(
            3,
            y,
            h,
            16,
            6,
            16,
            "button",
            spine,
            [(0.8, -1), (1, 0), (0.93, 0.8), (0.76, 1), (0.65, 0.75), (0.26, 0.7)],
            16,
            1,
        )


def animate():
    rig.animation_data_create()
    bones = rig.pose.bones

    def key(name, pitch=0, lean=0, yaw=0, loc=(0, 0, 0)):
        b = bones[name]
        axes = b.bone.matrix_local.to_3x3()
        q = Euler(tuple(map(radians, (pitch, lean, yaw)))).to_quaternion()
        b.rotation_quaternion = axes.inverted().to_quaternion() @ q @ axes.to_quaternion()
        b.location = axes.inverted() @ V(loc) * S
        for prop in ("location", "rotation_quaternion"):
            b.keyframe_insert(data_path=prop, frame=frame, group=name)

    soles = np.array(
        [((v.co.y / S) - 4, v.co.z / S - 65) for v in objects["Trail"].data.vertices if v.co.z < 28 * S]
    )
    thigh_len, shin_len = math.hypot(125, 5), math.hypot(134, 9)
    for name, period in [("Idle", 90), ("Walk", 30), ("Run", 20), ("Wave", 72)]:
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        rig.animation_data.action = action
        for frame in range(1, period + 2):
            u = ((frame - 1) % period) / period
            t = u * 2 * pi
            f = sin(t)
            wave = ease(u * 4) * ease((1 - u) * 4) if name == "Wave" else 0
            moving = name in ("Walk", "Run")
            run = name == "Run"
            key("Root")
            key("Neck")
            if moving:
                # Solve two-link legs from ankle targets. Sole support changes as
                # the foot rolls. The pelvis follows the more extended leg.
                goal = {}
                rise = 100
                for s, side in sides:
                    phase = (u + (0.5 if s < 0 else 0)) % 1
                    stance = 0.36 if run else 0.55
                    length = 93 if run else 72
                    swing = clamp((phase - stance) / (1 - stance))
                    lift = sin(pi * swing) ** 2
                    offset = (
                        length * (2 * phase / stance - 1)
                        if phase < stance
                        else length * cos(pi * swing)
                    )
                    pitch = -9 * (1 - ease(phase / 0.12)) + (27 if run else 19) * ease(
                        (phase - stance + 0.12) / 0.12
                    )
                    if phase >= stance:
                        pitch += (35 if run else 47) * sin(pi * swing) ** 2 * (
                            1.18 - swing
                        ) - 36 * ease(swing)
                        if not run:
                            pitch += 8 * ease(swing)
                    a = radians(pitch)
                    z = -min(soles[:, 0] * sin(a) + soles[:, 1] * cos(a)) - 65
                    z += (52 if run else 29) * lift
                    y = offset + 4
                    goal[side] = (y, z, pitch)
                    reach = sqrt((thigh_len + shin_len) ** 2 - y * y) + z - 259
                    rise = min(rise, reach)
                rise = min(rise - 2, (-12 + 31 * ease((abs(cos(t + 0.4)) - 0.5) * 2)) if run else 3)
                key("Hips", loc=(5 * f, 0, rise))
                key("Spine", 8 if run else 3, 1.5 * f, 4 * cos(t))
                key("Chest", 0, 0, 3 * cos(t))
                key("Head", (-6 if run else -2) + 1.5 * cos(2 * t), -1.2 * f, -4 * cos(t) + 10 * f)
            else:
                key("Hips")
                key("Spine", 0.55 * f, 1.1 * f, 1.1 * f)
                key("Chest", 0.6 * f)
                key("Head", 1.5 * f, 1.6 * f - 5 * wave, -2 * f - 6 * wave)
            for s, side in sides:
                key("Shoulder." + side)
                if moving:
                    y, z, pitch = goal[side]
                    h = 259 + rise - z
                    r = math.hypot(y, h)
                    thigh = atan2(y, h) - math.acos(
                        min(1, (r * r + thigh_len**2 - shin_len**2) / (2 * r * thigh_len))
                    )
                    shin = atan2(y - thigh_len * sin(thigh), h - thigh_len * cos(thigh))
                    upper = math.degrees(thigh - atan2(-5, 125))
                    lower = math.degrees(shin - atan2(9, 134))
                    key("Thigh." + side, upper)
                    key("Shin." + side, lower - upper)
                    key("Foot." + side, pitch - lower)
                    arm = s * (49 if run else 39) * cos(t - 0.54)
                    key("UpperArm." + side, arm + (12 if run else 6), s * 13)
                    key("Forearm." + side, -56 if run else -41, s * 3)
                    key("Hand." + side, -6)
                else:
                    for part in ["Thigh", "Shin", "Foot"]:
                        key(part + "." + side)
                    up = wave if s < 0 else 0
                    # Relax the modeling A-pose so the hands rest beside the coat.
                    rest = 1 - up
                    key("UpperArm." + side, f * 2 - 16 * up, s * (24 * rest + 2 * f - 54 * up))
                    key("Forearm." + side, -12 * rest - 2 * f - 7 * up, up * (59 + 10 * sin(5 * t)))
                    key("Hand." + side, 0, up * (10 + 12 * sin(5 * t - 0.35)), up * 66)
    pose("Idle", 1)
    scene.frame_start = 1
    scene.frame_end = 91


def pose(name, frame):
    rig.animation_data.action = bpy.data.actions[name]
    scene.frame_set(frame)


def views():
    pose("Idle", 1)
    portraits()
    capture("front", 0, 0, 550, 940, 0, 470)
    capture("side", 90, 0, 412, 940, 35, 470)
    capture("back", 180, 0, 550, 940, 0, 470)
    pose("Walk", 25)
    rim = bpy.data.objects["Softbox"].data
    lamp = bpy.data.objects["Softbox"]
    lamp.location.x = 0.96
    lamp.rotation_euler = (V((0, 0, 1.14)) - lamp.location).to_track_quat("-Z", "Y").to_euler()
    rim.energy = 165
    rim.color = (1, 0.68, 0.34)
    rim.size = 0.54
    capture("trail", 192, 10, 650, 970)
    lamp.location.x = -0.86
    lamp.rotation_euler = (V((0, 0, 1.35)) - lamp.location).to_track_quat("-Z", "Y").to_euler()
    rim.energy = 56
    rim.color = (1, 0.86, 0.73)
    rim.size = 1.25
    pose("Idle", 1)


def sheet(name, rows):
    cmd = ["magick"]
    files = []
    for row in rows:
        paths = [OUT / (label + ".png") for label in row]
        files.extend(paths)
        cmd.extend(["(", *paths, "+append", ")"])
    run([*cmd, "-append", OUT / (name + ".png")], check=True)
    for path in files:
        path.unlink()


def wardrobe():
    pose("Idle", 1)
    rows = []
    for style in range(3):
        row = []
        for skin in range(5):
            color = (skin + style + 2) % 4
            outfit = (skin + style) % 3
            look(skin, style, color, outfit)
            label = f"choice-{skin}-{style}"
            capture(label, [-22, 0, 17, -32, 5][skin], 3, 587, 966, 0, 466)
            row.append(label)
        rows.append(row)
    sheet("wardrobe", rows)
    look(*default)


def motion():
    rows = []
    for name, frames, angle in [
        ("Idle", [1, 23, 46, 68], -22),
        ("Walk", [1, 8, 16, 23], 64),
        ("Run", [1, 6, 11, 16], -64),
        ("Wave", [1, 19, 36, 51], 0),
    ]:
        row = []
        for frame in frames:
            pose(name, frame)
            label = f"{name}-{frame:02}"
            capture(label, angle, 4, 680, 1000)
            row.append(label)
        rows.append(row)
    sheet("motion", rows)
    pose("Idle", 1)


def export():
    pose("Idle", 1)
    look(*default)
    active(rig)
    view("front", -13, 4, 1.53, 0, 0.708)
    scene.render.filepath = "//renders/"
    scene.render.resolution_x = scene.render.resolution_y = 512
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.overlay.show_overlays = False
            space.shading.type = "MATERIAL"
            space.region_3d.view_distance = 2.18
            space.region_3d.view_location = V((0, 0, 0.704))
            space.region_3d.view_rotation = scene.camera.rotation_euler.to_quaternion()
    for im in bpy.data.images:
        if im.name.startswith("Explorer_"):
            im.filepath = "//textures/" + im.name + ".png"
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "Explorer.blend"), relative_remap=False)
    # Selection skips hidden alternatives. Isolate only the character in
    # the disposable export scene so FBX can carry its Visibility flags.
    for ob in list(scene.objects):
        if ob != rig and ob not in objects.values():
            bpy.data.objects.remove(ob, do_unlink=True)
    for mat in mats.values():
        tree = mat.node_tree
        if tree.nodes.get("Tint"):
            tree.links.new(
                tree.nodes["Atlas"].outputs[0], tree.nodes["Principled BSDF"].inputs["Base Color"]
            )
    bpy.ops.export_scene.fbx(
        filepath=str(FBX),
        use_selection=False,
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
    (arm,) = [o for o in scene.objects if o.type == "ARMATURE"]
    meshes = {o.name: o for o in scene.objects if o.type == "MESH"}
    print("Imported meshes", list(meshes))
    assert set(meshes) == set(styles + ["Jacket", "Skin", "Scarf", "Trail", "Eyes"])
    visible = [k for k in styles if not meshes[k].hide_viewport]
    print("Visible hair", visible)
    assert visible == ["Bun"]
    materials = set()
    for name, ob in meshes.items():
        ob.hide_viewport = False
        me = ob.data
        assert len(me.materials) == 1 and ob.find_armature() == arm and len(me.uv_layers) == 1
        assert all(len(p.vertices) == 3 for p in me.polygons)
        materials.add(me.materials[0].name)
        assert all(abs(sum(g.weight for g in v.groups) - 1) < 0.0001 for v in me.vertices)
    print("Materials", sorted(materials))
    print("Influences", max(len(v.groups) for o in meshes.values() for v in o.data.vertices))
    print("Bones", len(arm.data.bones), list(arm.data.bones.keys()))
    maps = {Path(im.filepath).name: tuple(im.size) for im in bpy.data.images if im.source == "FILE"}
    print("Maps", maps)
    assert len(maps) == 2 and set(maps.values()) == {(1024, 1024)}
    assert len(materials) == 6 and len(arm.data.bones) == 20

    def positions(ob):
        obj = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        xyz = np.empty(3 * len(obj.data.vertices), np.float32)
        obj.data.vertices.foreach_get("co", xyz)
        m = np.array(obj.matrix_world)
        return xyz.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]

    arm.data.pose_position = "REST"
    bpy.context.view_layer.update()
    rest = {k: positions(o) for k, o in meshes.items()}
    assert abs(min(p[:, 2].min() for p in rest.values())) < 1e-5
    for style in styles:
        active = [k for k in meshes if k not in styles or k == style]
        pts = np.vstack([rest[k] for k in active])
        tris = sum(len(meshes[k].data.polygons) for k in active)
        print(
            style, len(pts), "vertices", tris, "triangles, ground/top", pts[:, 2].min(), pts[:, 2].max()
        )
        assert 18000 <= tris <= 22000
    # Identify the knot by mesh connectivity, independent of FBX index ordering.
    from collections import defaultdict

    neighbors = defaultdict(set)
    for e in meshes["Bun"].data.edges:
        a, b = e.vertices
        neighbors[a].add(b)
        neighbors[b].add(a)
    knot = {int(rest["Bun"][:, 2].argmax())}
    todo = list(knot)
    while todo:
        more = neighbors[todo.pop()] - knot
        todo.extend(more)
        knot.update(more)
    crown = np.delete(rest["Bun"], list(knot), axis=0)[:, 2].max()
    print("Knot vertices", len(knot), "crown", crown)
    assert abs(crown - 1.31) < 0.0001
    arm.data.pose_position = "POSE"
    actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}
    print("Actions", [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
    assert set(actions) == {"Idle", "Walk", "Run", "Wave"} and len(bpy.data.actions) == 4
    # Limit contact tests to pairs that should stay entirely clear.
    # Fixed clothing seams and hidden mounting surfaces nest deliberately.
    bounds = {}
    for name, xyz in rest.items():
        if name in styles or name == "Scarf":
            keep = np.ones(len(xyz), dtype=bool)
        elif name == "Skin":
            keep = xyz[:, 2] < 0.66
        elif name == "Trail":
            keep = (xyz[:, 1] > 0.06) & (xyz[:, 2] > 0.52) & (xyz[:, 2] < 0.91)
        elif name == "Jacket":
            keep = abs(xyz[:, 0]) < 0.19
        else:
            continue
        bounds[name] = [
            tuple(p.vertices) for p in meshes[name].data.polygons if all(keep[j] for j in p.vertices)
        ]
        assert bounds[name]
    pairs = [(hair, part) for hair in styles for part in ("Scarf", "Trail")] + [("Skin", "Jacket")]
    for k, action in actions.items():
        clashes = {pair: [] for pair in pairs}
        arm.animation_data.action = action
        lo, hi = map(round, action.frame_range)
        assert hi - lo == dict(Idle=90, Walk=30, Run=20, Wave=72)[k]
        contact = []
        travel = 0
        for frame in range(lo, hi + 1):
            scene.frame_set(frame)
            frame_xyz = {n: positions(o) for n, o in meshes.items()}
            pts = np.vstack(list(frame_xyz.values()))
            trees = {
                n: BVHTree.FromPolygons(frame_xyz[n].tolist(), triangles, all_triangles=True)
                for n, triangles in bounds.items()
            }
            for a, b in pairs:
                if trees[a].overlap(trees[b]):
                    clashes[a, b].append(frame)
            assert np.isfinite(pts).all()
            if frame == lo:
                first = pts
            contact.append(pts[:, 2].min())

            travel = max(travel, np.abs(pts - first).max())
            assert (arm.matrix_world @ arm.pose.bones["Root"].head).length < 0.0001
        print(k, "overlap frames", {key: value for key, value in clashes.items() if value})
        error = np.abs(pts - first).max()
        print(k, "loop", error, "excursion", travel, "lowest point", min(contact), max(contact))
        assert error < 0.0001 and travel > 0.002 and min(contact) > -0.0001
        if k != "Run":
            assert max(contact) < 0.0001
        assert not any(clashes.values())


if __name__ == "__main__":
    mode = args[0] if args else "all"
    if mode not in (
        "verify",
        "compare",
        "all",
        "views",
        "round",
        "face",
        "motion",
        "wardrobe",
        "export",
    ):
        raise ValueError(mode)
    if mode == "verify":
        verify()
    elif mode == "compare":
        compare(args[1])
    else:
        build()
        if mode in ["all", "views", "round"]:
            views()
        if mode == "round":
            compare(args[1])
        if mode == "face":
            portraits()
            compare(args[1], True)
        if mode in ["all", "wardrobe"]:
            wardrobe()
        if mode in ["all", "motion"]:
            motion()
        if mode in ["all", "export"]:
            export()
