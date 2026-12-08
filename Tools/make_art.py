"""Draws the ground tiles and the decorations (own work, made with Pillow).

    python3 Tools/make_art.py

DirtTile (256x128) and GrassTopTile (256x40) keep their size and file,
so every level that uses them gets the new look. Both wrap left/right
(the tile repeats along the ground without a seam).
Bush, Flowers and Rock are 128x128 decorations, standing on the bottom edge.
"""
import math
import random
from PIL import Image, ImageDraw, ImageFilter

ART = "Assets/SimplePlatformerArt/Sprites/"
W = 256


def wrap_ellipse(d, box, fill, outline=None):
    x0, y0, x1, y1 = box
    for dx in (-W, 0, W):   # draw again one tile left/right: seamless
        d.ellipse((x0 + dx, y0, x1 + dx, y1), fill=fill, outline=outline)


def dirt():
    im = Image.new("RGBA", (W, 128))
    px = im.load()
    for y in range(128):
        k = y / 127
        for x in range(W):
            # top light, bottom dark, soft layers that repeat every 256 px
            band = 0.06 * math.sin(x / W * 2 * math.pi * 2 + y * 0.18)
            r = int((205 - 85 * k) * (1 + band))
            g = int((128 - 55 * k) * (1 + band))
            b = int((72 - 30 * k) * (1 + band))
            px[x, y] = (r, g, b, 255)
    d = ImageDraw.Draw(im)
    rnd = random.Random(3)
    # darker soil lines
    for row in (40, 78, 108):
        pts = [(x, row + 5 * math.sin(x / W * 2 * math.pi * 3 + row)) for x in range(0, W + 1, 4)]
        d.line(pts, fill=(120, 68, 38, 255), width=3)
    # pebbles with a light top
    for _ in range(16):
        x = rnd.randrange(W)
        y = rnd.randrange(22, 120)
        w = rnd.randrange(8, 20)
        h = int(w * 0.65)
        wrap_ellipse(d, (x, y, x + w, y + h), (110, 78, 60, 255))
        wrap_ellipse(d, (x + 2, y + 1, x + w - 3, y + h // 2), (160, 120, 96, 255))
    return im


def grass():
    im = Image.new("RGBA", (W, 40), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rnd = random.Random(5)
    # main band with a darker lower part
    for y in range(8, 32):
        k = (y - 8) / 24
        c = (int(120 - 50 * k), int(215 - 60 * k), int(80 - 30 * k), 255)
        d.line([(0, y), (W, y)], fill=c)
    # jagged fringe hanging over the dirt (seamless: period divides 256)
    for x in range(0, W, 8):
        h = 32 + (5 if (x // 8) % 2 == 0 else 2) + rnd.randrange(0, 3)
        d.polygon([(x, 31), (x + 8, 31), (x + 4, h)], fill=(64, 150, 52, 255))
    # blades on top
    for x in range(0, W, 6):
        h = rnd.randrange(1, 8)
        d.polygon([(x, 9), (x + 6, 9), (x + 3, 9 - h)], fill=(130, 222, 90, 255))
    # light highlight line
    d.line([(0, 10), (W, 10)], fill=(175, 240, 130, 255), width=2)
    # a few small flowers
    for x in (30, 102, 170, 228):
        d.ellipse((x - 3, 3, x + 3, 9), fill=(255, 245, 180, 255))
        d.ellipse((x - 1, 5, x + 1, 7), fill=(255, 190, 60, 255))
    return im


def bush():
    im = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    blobs = [(10, 60, 62, 112), (40, 38, 100, 104), (70, 58, 122, 112), (24, 74, 104, 128)]
    for b in blobs:
        d.ellipse(b, fill=(52, 140, 60, 255))
    for x0, y0, x1, y1 in blobs[:3]:
        d.ellipse((x0 + 8, y0 + 4, x1 - 14, y0 + (y1 - y0) // 2), fill=(96, 190, 86, 255))
    for x, y in ((48, 70), (80, 84), (30, 92)):
        d.ellipse((x, y, x + 7, y + 7), fill=(230, 70, 80, 255))   # berries
    return im


def flowers():
    im = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for x, h, col in ((28, 60, (255, 120, 170)), (64, 82, (255, 230, 90)), (98, 54, (160, 140, 255))):
        d.line([(x, 128), (x, 128 - h)], fill=(60, 150, 60, 255), width=4)
        d.ellipse((x - 12, 128 - h - 24, x + 12, 128 - h), fill=col + (255,))
        d.ellipse((x - 5, 128 - h - 17, x + 5, 128 - h - 7), fill=(255, 250, 230, 255))
        d.polygon([(x, 128 - h // 2), (x + 14, 128 - h // 2 - 10), (x + 4, 128 - h // 2 + 4)], fill=(70, 170, 70, 255))
    return im


def rock():
    im = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(10, 128), (22, 84), (58, 66), (98, 74), (120, 106), (118, 128)], fill=(120, 124, 138, 255))
    d.polygon([(26, 88), (58, 72), (94, 80), (70, 92), (40, 100)], fill=(170, 175, 190, 255))
    d.line([(60, 100), (78, 116)], fill=(90, 94, 108, 255), width=3)
    return im


if __name__ == "__main__":
    dirt().save(ART + "DirtTile.png")
    grass().save(ART + "GrassTopTile.png")
    for name, fn in (("Bush", bush), ("Flowers", flowers), ("Rock", rock)):
        fn().filter(ImageFilter.SMOOTH).save(ART + name + ".png")
    print("art done")
