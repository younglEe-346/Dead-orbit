"""Draws the four tutorial pictures (Quest 2 / Quest 3 controllers share one layout) into a 2x2 atlas, 512 px per cell.
Cells (row-major from the top-left): 0 walk (left stick), 1 turn (right stick), 2 grab (grip), 3 light (trigger).
python make_tutorial.py <out.png>"""
import sys, math
from PIL import Image, ImageDraw, ImageFont

S = 512
W = (255, 255, 255, 255)
GREY = (150, 156, 170, 255)
DARK = (60, 64, 76, 255)
AMBER = (255, 190, 50, 255)
atlas = Image.new("RGBA", (S * 2, S * 2), (0, 0, 0, 0))
try:
    FONT = ImageFont.truetype("arialbd.ttf", 64)
    SMALL = ImageFont.truetype("arialbd.ttf", 34)
except Exception:
    FONT = SMALL = ImageFont.load_default()


def controller(d, cx, cy, side, hot):
    """Top view of one controller. side -1 left, +1 right. hot: 'stick' 'grip' 'trigger' or None."""
    # body
    d.rounded_rectangle([cx - 62, cy - 40, cx + 62, cy + 150], radius=55, fill=DARK, outline=GREY, width=5)
    # tracking ring
    d.ellipse([cx - 78, cy - 150, cx + 78, cy - 28], outline=GREY, width=7)
    # thumbstick
    c = AMBER if hot == "stick" else GREY
    d.ellipse([cx - 28, cy + 6, cx + 28, cy + 62], fill=c, outline=W, width=3)
    # face buttons
    for dx, dy in ((20 * side, 85), (-20 * side, 112)):
        d.ellipse([cx + dx - 11, cy + dy - 11, cx + dx + 11, cy + dy + 11], fill=GREY)
    # grip: the strip on the inner edge
    c = AMBER if hot == "grip" else GREY
    gx = cx + 62 * (-side)
    d.rounded_rectangle([gx - 9 if side > 0 else gx - 3, cy + 20, gx + 3 if side > 0 else gx + 9, cy + 135], radius=6, fill=c)
    # trigger: the bar at the front (bottom)
    c = AMBER if hot == "trigger" else GREY
    d.rounded_rectangle([cx - 36, cy + 148, cx + 36, cy + 168], radius=9, fill=c)


def arrows(d, cx, cy, kind):
    if kind == "walk":
        for a in (0, 90, 180, 270):
            r = math.radians(a)
            x, y = cx + math.cos(r) * 70, cy + 34 + math.sin(r) * 70
            tip = (cx + math.cos(r) * 100, cy + 34 + math.sin(r) * 100)
            d.line([(x, y), tip], fill=AMBER, width=9)
            p = math.radians(a + 150), math.radians(a - 150)
            for q in p:
                d.line([tip, (tip[0] + math.cos(q) * 22, tip[1] + math.sin(q) * 22)], fill=AMBER, width=9)
    elif kind == "turn":
        for sgn in (-1, 1):
            tip = (cx + sgn * 105, cy + 34)
            d.line([(cx + sgn * 62, cy + 34), tip], fill=AMBER, width=9)
            for dy in (-22, 22):
                d.line([tip, (tip[0] - sgn * 22, tip[1] + dy)], fill=AMBER, width=9)


def cell(i, hot, side, label, kind=None):
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for sd, x in ((-1, 150), (1, 362)):
        controller(d, x, 150, sd, hot if (sd == side or side == 0) else None)
    if kind:
        arrows(d, 150 if side < 0 else 362, 150, kind)
    tw = d.textlength(label, font=FONT)
    d.text(((S - tw) / 2, 380), label, font=FONT, fill=W)
    sub = "QUEST 2 / 3"
    sw = d.textlength(sub, font=SMALL)
    d.text(((S - sw) / 2, 455), sub, font=SMALL, fill=GREY)
    atlas.paste(im, ((i % 2) * S, (i // 2) * S))


cell(0, "stick", -1, "WALK", "walk")
cell(1, "stick", 1, "TURN", "turn")
cell(2, "grip", 0, "GRAB")
cell(3, "trigger", 0, "LIGHT")
atlas.save(sys.argv[1])
print("ok", sys.argv[1])
