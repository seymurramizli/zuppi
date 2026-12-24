"""Draws the work board, countable planks and bridge patch. Run: python3 build_interface.py"""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).parent
OUT = HERE / "sprites"
WOOD = Image.open(HERE.parent / "Forest/Kit/textures/Timber.png").convert("RGB")
CREAM, INK, TEAL, GOLD = (255, 244, 216), (23, 59, 60), (31, 115, 118), (255, 189, 87)
X = 4  # Draw large, then shrink for smooth edges.


def mask(size, box, radius):
    m = Image.new("L", (size[0] * X, size[1] * X), 0)
    ImageDraw.Draw(m).rounded_rectangle([v * X for v in box], radius * X, fill=255)
    return m.resize(size, Image.LANCZOS)


def wood(size, turn=False, at=(0, 0), tone=1.0):
    """A clean stretch of one plank from the timber texture."""
    a = np.asarray(WOOD).astype(float)
    line = a.mean((1, 2))
    cut = np.where(line < line.mean() - 2.2 * line.std())[0]
    edges = [int(g.mean()) for g in np.split(cut, np.where(np.diff(cut) > 12)[0] + 1)]
    bands = [(p + 12, q - 12) for p, q in zip(edges, edges[1:]) if q - p > 60]
    lo, hi = bands[at[1] % len(bands)]
    strip = Image.fromarray(np.roll(a, -at[0], 1)[lo:hi].astype(np.uint8))
    long, short = (size[1], size[0]) if turn else size
    strip = strip.resize((max(long, int(strip.width * short / strip.height)), short), Image.LANCZOS).crop((0, 0, long, short))
    if turn:
        strip = strip.transpose(Image.ROTATE_90)
    return Image.fromarray(np.clip(np.asarray(strip) * tone, 0, 255).astype(np.uint8))


def plank():
    size = (96, 288)
    face = np.asarray(wood(size, True, (120, 1), 1.16)).astype(float)
    inner = np.asarray(mask(size, (9, 9, 87, 279), 9).filter(ImageFilter.GaussianBlur(4))).astype(float)[..., None] / 255
    face = face * (0.72 + 0.28 * inner)
    image = Image.fromarray(np.clip(face, 0, 255).astype(np.uint8)).convert("RGBA")
    edge = Image.new("RGBA", size, (92, 54, 28, 255))
    edge.paste(image, (0, 0), mask(size, (4, 4, 92, 284), 11))
    edge.putalpha(mask(size, (1, 1, 95, 287), 14))
    edge.save(OUT / "Plank.png")


def band():
    size = (64, 32)
    y, x = np.mgrid[0:32, 0:64]
    weave = 1 + 0.1 * np.sin((x + y) * 0.9) * np.sin((x - y) * 0.9)
    face = np.clip(np.array(TEAL)[None, None] * weave[..., None] * (1.15 - 0.3 * (y / 31))[..., None], 0, 255).astype(np.uint8)
    image = Image.fromarray(face).convert("RGBA")
    image.putalpha(mask(size, (0, 1, 64, 31), 5))
    image.save(OUT / "Band.png")


def outline():
    size = (96, 96)
    ring = np.asarray(mask(size, (2, 2, 94, 94), 22)).astype(int) - np.asarray(mask(size, (12, 12, 84, 84), 14)).astype(int)
    image = Image.new("RGBA", size, (255, 255, 255, 255))
    image.putalpha(Image.fromarray(np.clip(ring, 0, 255).astype(np.uint8)))
    image.save(OUT / "Outline.png")


def board():
    """Parchment in a wooden frame, 1200 x 690 layout units."""
    w, h, t = 1200, 690, 28
    image = Image.new("RGBA", (w, h))
    for box, piece in (((0, 0), wood((w, t + 14), False, (0, 0), 1.08)), ((0, h - t - 14), wood((w, t + 14), False, (300, 2), 0.98)),
                       ((0, 0), None), ((w - t - 14, 0), None)):
        if piece:
            image.paste(piece, box)
    for x, seed in ((0, 3), (w - t - 14, 1)):
        side = wood((t + 14, h), True, (200 * seed, seed), 1.03)
        bevel = Image.new("L", side.size, 255)
        # Mitre the corners so the grain turns with the frame.
        d = ImageDraw.Draw(bevel)
        c = t + 14
        if x == 0:
            d.polygon([(0, 0), (c, 0), (c, c)], fill=0); d.polygon([(0, h), (c, h), (c, h - c)], fill=0)
        else:
            d.polygon([(0, 0), (c, 0), (0, c)], fill=0); d.polygon([(0, h), (c, h), (0, h - c)], fill=0)
        image.paste(side, (x, 0), bevel)
    shade = mask((w, h), (t - 5, t - 5, w - t + 5, h - t + 5), 30)
    image.paste(Image.new("RGB", (w, h), (110, 66, 34)), (0, 0), shade)
    rng = np.random.default_rng(4)
    grain = Image.fromarray((rng.normal(128, 26, (h // 6, w // 6)).clip(0, 255)).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    paper = np.array(CREAM)[None, None] + (np.asarray(grain).astype(float)[..., None] - 128) * 0.05
    y, x = np.mgrid[0:h, 0:w]
    paper -= (np.hypot((x - w / 2) / w, (y - h / 2) / h)[..., None] ** 3) * np.array([22, 34, 52])
    image.paste(Image.fromarray(np.clip(paper, 0, 255).astype(np.uint8)), (0, 0), mask((w, h), (t, t, w - t, h - t), 26))
    image.putalpha(mask((w, h), (0, 0, w, h), 46))
    image.save(OUT / "Board.png")


def patch():
    """A gold arch over a dark river stripe, with a stitched edge."""
    n = 256
    s = n * X
    image = Image.new("RGBA", (s, s))
    d = ImageDraw.Draw(image)
    d.ellipse((6 * X, 6 * X, s - 6 * X, s - 6 * X), fill=(214, 151, 62))
    d.ellipse((18 * X, 18 * X, s - 18 * X, s - 18 * X), fill=CREAM)
    clip = Image.new("L", (s, s)); ImageDraw.Draw(clip).ellipse((30 * X, 30 * X, s - 30 * X, s - 30 * X), fill=255)
    scene = Image.new("RGBA", (s, s), (*CREAM, 255)); q = ImageDraw.Draw(scene)
    top = [(px * X, (176 + 5 * math.sin(px / 13)) * X) for px in range(0, n + 1, 2)]
    q.polygon(top + [(s, s), (0, s)], fill=INK)
    q.line([(px * X, (199 + 4 * math.sin(px / 13 + 1)) * X) for px in range(0, n + 1, 2)], fill=TEAL, width=6 * X)
    q.arc((52 * X, 84 * X, 204 * X, 252 * X), 180, 360, fill=(120, 74, 24), width=33 * X)
    q.arc((55 * X, 87 * X, 201 * X, 249 * X), 180, 360, fill=GOLD, width=26 * X)
    for a in range(196, 350, 22):
        r = math.radians(a)
        q.line([(128 + math.cos(r) * 48) * X, (168 + math.sin(r) * 55) * X, (128 + math.cos(r) * 72) * X, (168 + math.sin(r) * 80) * X], fill=(120, 74, 24), width=3 * X)
    image.paste(scene, (0, 0), clip)
    for i in range(30):
        a, b = math.tau * i / 30, math.tau * (i + 0.55) / 30
        r = 111 * X
        d.line([(s / 2 + math.cos(k) * r, s / 2 + math.sin(k) * r) for k in (a, b)], fill=INK, width=7 * X)
    image.resize((n, n), Image.LANCZOS).save(OUT / "BridgePatch.png")


for draw in (plank, band, outline, board, patch):
    draw()
