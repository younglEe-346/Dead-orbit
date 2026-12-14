"""Builds the four tutorial cards (2x2 atlas, 1024 px per cell) and the soft halo that sits behind them.
Uses renders of Meta's Quest 3 Touch Plus controllers (ctrl_<side>_<top|side>.png, made in the Unity editor
from com.meta.xr.sdk.core). Cells row-major: walk (left stick), turn (right stick), grab (grip), light (trigger).
python make_tutorial.py <out_atlas.png> <out_halo.png>"""
import os, sys, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
S = 1024
WHITE, AMBER, CYAN, MUTED = (243, 245, 250), (255, 194, 61), (86, 216, 242), (154, 163, 184)
BOLD = ImageFont.truetype("arialbd.ttf", 150)
STEP = ImageFont.truetype("arialbd.ttf", 40)


def layer():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def background(seed):
    """Deep space: vertical gradient, stars, a planet rim along the bottom."""
    bg = Image.new("RGBA", (S, S))
    d = ImageDraw.Draw(bg)
    for y in range(S):
        t = y / S
        d.line([(0, y), (S, y)], fill=(int(10 + 8 * t), int(16 + 18 * t), int(34 + 40 * t), 245))
    rnd = random.Random(seed)
    for _ in range(170):
        x, y, r = rnd.uniform(0, S), rnd.uniform(0, S * .8), rnd.choice((1, 1, 1, 2, 3))
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, rnd.randint(60, 220)))
    rim = layer()
    ImageDraw.Draw(rim).ellipse([-500, 900, S + 500, 2500], outline=CYAN + (255,), width=14)
    bg.alpha_composite(rim.filter(ImageFilter.GaussianBlur(28)))
    ImageDraw.Draw(bg).ellipse([-500, 904, S + 500, 2500], fill=(6, 10, 22, 255), outline=(150, 225, 245, 255), width=3)
    return bg


def controller(name):
    im = Image.open(os.path.join(HERE, name + ".png")).convert("RGBA")
    a = im.getchannel("A")
    rgb = ImageEnhance.Color(im.convert("RGB")).enhance(0.15)   # neutral white, like the real one
    rgb.putalpha(a)
    return rgb


def glow(card, cx, cy, r):
    g = layer()
    d = ImageDraw.Draw(g)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=AMBER + (150,))
    card.alpha_composite(g.filter(ImageFilter.GaussianBlur(r * .45)))
    d = ImageDraw.Draw(card)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=AMBER + (255,), width=10)


def arrow(d, x0, y0, x1, y1):
    d.line([(x0, y0), (x1, y1)], fill=AMBER, width=18)
    a = math.atan2(y1 - y0, x1 - x0)
    for q in (a + 2.5, a - 2.5):
        d.line([(x1, y1), (x1 + math.cos(q) * 40, y1 + math.sin(q) * 40)], fill=AMBER, width=18)


def card(i, word, view, active, spots, stick=None):
    """active: 'left', 'right' or 'both'. spots: {side: (x, y, r)} in render pixels. stick: arrow style."""
    out = background(11 + i)
    scale, size = 0.56, int(1024 * 0.56)
    for side, ox in (("left", 36), ("right", S - size - 36)):
        im = controller(f"ctrl_{side}_{view}")
        on = active in (side, "both")
        sprite = layer()
        sprite.alpha_composite(im.resize((size, size), Image.LANCZOS), (ox, 120))
        if not on:
            a = sprite.getchannel("A").point(lambda v: int(v * .28))
            sprite.putalpha(a)
        out.alpha_composite(sprite)
        if on and side in spots:
            x, y, r = spots[side]
            cx, cy = ox + x * scale, 120 + y * scale
            glow(out, cx, cy, r)
            d = ImageDraw.Draw(out)
            n, f = r + 16, r + 76
            if stick == "walk":
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    arrow(d, cx + dx * n, cy + dy * n, cx + dx * f, cy + dy * f)
            elif stick == "turn":
                for dx in (1, -1):
                    arrow(d, cx + dx * n, cy, cx + dx * (f + 20), cy)
    d = ImageDraw.Draw(out)
    d.text((S / 2, 760), word, font=BOLD, fill=WHITE, anchor="mm")
    d.text((S / 2, 90), f"{i + 1} / 4", font=STEP, fill=MUTED, anchor="mm")
    # rounded card with a glowing edge
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([18, 18, S - 18, S - 18], radius=70, fill=255)
    final = layer()
    final.paste(out, (0, 0), mask)
    edge = layer()
    ImageDraw.Draw(edge).rounded_rectangle([18, 18, S - 18, S - 18], radius=70, outline=CYAN + (255,), width=8)
    final.alpha_composite(edge.filter(ImageFilter.GaussianBlur(12)))
    final.alpha_composite(edge)
    return final


atlas = Image.new("RGBA", (S * 2, S * 2), (0, 0, 0, 0))
cards = [
    card(0, "WALK", "top", "left", {"left": (332, 425, 52)}, "walk"),
    card(1, "TURN", "top", "right", {"right": (692, 423, 52)}, "turn"),
    card(2, "GRAB", "side", "both", {"left": (462, 496, 74), "right": (562, 496, 74)}),
    card(3, "LIGHT", "side", "both", {"left": (740, 455, 74), "right": (284, 455, 74)}),
]
for i, c in enumerate(cards):
    atlas.paste(c, ((i % 2) * S, (i // 2) * S))
atlas.save(sys.argv[1])

halo = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
px = halo.load()
for y in range(512):
    for x in range(512):
        r = math.hypot(x - 255.5, y - 255.5) / 256
        k = max(0.0, 1 - r)
        px[x, y] = (int(10 + 40 * k), int(24 + 110 * k), int(50 + 150 * k), int(235 * min(1.0, k * 1.9)))
halo.save(sys.argv[2])
print("ok")
