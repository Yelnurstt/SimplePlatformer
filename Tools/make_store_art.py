"""Store images for the Play Store page (Assignment 14-15, part C).

    python3 Tools/make_store_art.py

docs/store/icon_512.png         512x512 app icon
docs/store/feature_1024x500.png 1024x500 feature graphic
Built from the game's own sprites (pixel art scaled up without blur).
"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter

S = "Assets/SimplePlatformerArt/Sprites/"
P = "Assets/Sprites/"
OUT = "docs/store/"
FONT = "/System/Library/Fonts/Supplemental/Arial Bold.ttf"
TITLE = "Pixel Portal Run"


def load(path, scale):
    im = Image.open(path).convert("RGBA")
    im = im.crop(im.getbbox())
    return im.resize((int(im.width * scale), int(im.height * scale)), Image.NEAREST)


def background(w, h):
    hills = Image.open(P + "Backgrounds/background_color_hills.png").convert("RGBA")
    k = h / hills.height
    hills = hills.resize((int(hills.width * k), h), Image.NEAREST)
    bg = Image.new("RGBA", (w, h))
    for x in range(0, w, hills.width):
        bg.paste(hills, (x, 0))
    return bg


def ground(im, top):
    dirt = Image.open(S + "DirtTile.png").convert("RGBA")
    grass = Image.open(S + "GrassTopTile.png").convert("RGBA")
    for x in range(0, im.width, dirt.width):
        im.alpha_composite(dirt, (x, top + 20))
        im.alpha_composite(dirt, (x, top + 20 + dirt.height))
    for x in range(0, im.width, grass.width):
        im.alpha_composite(grass, (x, top))


def glow(im, center, radius, color):
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    cx, cy = center
    d.ellipse((cx - radius, cy - radius, cx + radius, cy + radius), fill=color)
    im.alpha_composite(layer.filter(ImageFilter.GaussianBlur(radius / 2.5)))


def put(im, sprite, cx, bottom):
    im.alpha_composite(sprite, (int(cx - sprite.width / 2), int(bottom - sprite.height)))


def text(im, xy, s, size, anchor="mm"):
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(FONT, size)
    d.text(xy, s, font=f, anchor=anchor, fill=(255, 255, 255), stroke_width=max(3, size // 12),
           stroke_fill=(40, 30, 80))


def icon():
    im = background(512, 512)
    ground(im, 400)
    glow(im, (330, 270), 150, (60, 200, 255, 90))
    put(im, load(S + "Portal.png", 1.6), 340, 410)
    put(im, load(P + "Player/character_yellow_jump.png", 2.3), 170, 370)
    put(im, load(S + "Coin.png", 0.8), 400, 140)
    put(im, load(S + "Coin.png", 0.6), 90, 120)
    # full square: Google Play rounds the corners itself
    im.convert("RGB").save(OUT + "icon_512.png")


def feature():
    im = background(1024, 500)
    ground(im, 410)
    glow(im, (880, 300), 170, (60, 200, 255, 90))
    put(im, load(S + "Portal.png", 1.5), 880, 420)
    put(im, load(P + "Player/character_yellow_jump.png", 1.9), 170, 370)
    put(im, load(S + "EnemySlime.png", 0.9), 420, 420)
    put(im, load(S + "BossSlime.png", 1.5), 650, 420)
    for x, y in ((300, 260), (360, 230), (420, 260), (760, 300)):
        put(im, load(S + "Coin.png", 0.45), x, y)
    text(im, (512, 95), TITLE, 86)
    text(im, (512, 170), "Run  ·  Jump  ·  Cast magic  ·  Beat the boss", 32)
    im.convert("RGB").save(OUT + "feature_1024x500.png")


if __name__ == "__main__":
    icon()
    feature()
    print("done")
