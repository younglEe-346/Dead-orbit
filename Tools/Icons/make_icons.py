"""Draws the Dead Orbit pictograms (white on transparent) into a 4x4 atlas, 256 px per cell.
Order (row-major) must match DeadOrbit.Icons in Icons.cs:
 0 flashlight 1 hatch 2 power 3 filter/air 4 eye(read code) 5 padlock 6 gun 7 robot arm
 8 window 9 capsule 10 lungs(CO2) 11 battery 12 check 13 map pin 14 warning 15 hand(grab)
python make_icons.py <out.png>"""
import sys, math
from PIL import Image, ImageDraw

S = 256
SS = 4          # supersampling
C = S * SS
W = (255, 255, 255, 255)
atlas = Image.new("RGBA", (S * 4, S * 8), (0, 0, 0, 0))   # 4 columns x 8 rows


def cell(fn):
    im = Image.new("RGBA", (C, C), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    fn(d, lambda v: int(v * C))
    return im.resize((S, S), Image.LANCZOS)


def lw(p):  # line width
    return int(p * C)


def flashlight(d, u):
    d.rounded_rectangle([u(.18), u(.42), u(.62), u(.58)], radius=u(.04), fill=W)
    d.polygon([(u(.62), u(.38)), (u(.76), u(.30)), (u(.76), u(.70)), (u(.62), u(.62))], fill=W)
    for a in (-25, 0, 25):
        r = math.radians(a)
        d.line([(u(.80), u(.5)), (u(.80) + math.cos(r) * u(.14), u(.5) + math.sin(r) * u(.14))], fill=W, width=lw(.035))


def hatch(d, u):
    d.rounded_rectangle([u(.22), u(.12), u(.78), u(.90)], radius=u(.08), outline=W, width=lw(.06))
    d.rounded_rectangle([u(.34), u(.24), u(.66), u(.62)], radius=u(.05), outline=W, width=lw(.04))
    d.ellipse([u(.58), u(.68), u(.70), u(.80)], fill=W)


def power(d, u):
    d.polygon([(u(.56), u(.06)), (u(.22), u(.56)), (u(.46), u(.56)), (u(.38), u(.94)), (u(.78), u(.40)), (u(.53), u(.40))], fill=W)


def air(d, u):
    # three wind lines ending in curls
    for y, l in [(.30, .56), (.50, .70), (.70, .46)]:
        d.line([(u(.10), u(y)), (u(.10 + l), u(y))], fill=W, width=lw(.065))
        cx = .10 + l
        d.arc([u(cx - .09), u(y - .18), u(cx + .09), u(y)], 270, 120, fill=W, width=lw(.065))


def eye(d, u):
    d.ellipse([u(.10), u(.30), u(.90), u(.70)], outline=W, width=lw(.06))
    d.ellipse([u(.38), u(.38), u(.62), u(.62)], fill=W)


def padlock(d, u):
    d.arc([u(.30), u(.12), u(.70), u(.56)], 180, 360, fill=W, width=lw(.08))
    d.line([(u(.30), u(.34)), (u(.30), u(.46))], fill=W, width=lw(.08))
    d.line([(u(.70), u(.34)), (u(.70), u(.46))], fill=W, width=lw(.08))
    d.rounded_rectangle([u(.20), u(.44), u(.80), u(.90)], radius=u(.06), fill=W)


def gun(d, u):
    d.rounded_rectangle([u(.10), u(.32), u(.82), u(.50)], radius=u(.04), fill=W)
    d.rectangle([u(.82), u(.36), u(.92), u(.46)], fill=W)
    d.polygon([(u(.22), u(.50)), (u(.40), u(.50)), (u(.34), u(.84)), (u(.16), u(.84))], fill=W)


def arm(d, u):
    d.line([(u(.15), u(.88)), (u(.35), u(.50)), (u(.70), u(.38))], fill=W, width=lw(.08))
    for p in [(.15, .88), (.35, .50), (.70, .38)]:
        d.ellipse([u(p[0] - .06), u(p[1] - .06), u(p[0] + .06), u(p[1] + .06)], fill=W)
    d.line([(u(.70), u(.38)), (u(.88), u(.22))], fill=W, width=lw(.05))
    d.line([(u(.70), u(.38)), (u(.90), u(.44))], fill=W, width=lw(.05))


def window(d, u):
    d.ellipse([u(.12), u(.12), u(.88), u(.88)], outline=W, width=lw(.07))
    d.ellipse([u(.34), u(.40), u(.64), u(.70)], fill=W)       # planet
    for p in [(.28, .28), (.70, .30), (.72, .62)]:
        d.ellipse([u(p[0] - .025), u(p[1] - .025), u(p[0] + .025), u(p[1] + .025)], fill=W)


def capsule(d, u):
    # crew capsule: cone with a window, heat shield below, three stars
    d.polygon([(u(.38), u(.18)), (u(.62), u(.18)), (u(.82), u(.72)), (u(.18), u(.72))], fill=W)
    d.rounded_rectangle([u(.12), u(.72), u(.88), u(.84)], radius=u(.05), fill=W)
    d.ellipse([u(.42), u(.34), u(.58), u(.50)], fill=(0, 0, 0, 0))
    d.rectangle([u(.46), u(.08), u(.54), u(.18)], fill=W)


def lungs(d, u):
    d.line([(u(.50), u(.10)), (u(.50), u(.42))], fill=W, width=lw(.06))
    d.chord([u(.12), u(.30), u(.48), u(.92)], 90, 270, fill=W)
    d.ellipse([u(.18), u(.30), u(.46), u(.92)], fill=W)
    d.ellipse([u(.54), u(.30), u(.82), u(.92)], fill=W)


def battery(d, u):
    d.rounded_rectangle([u(.10), u(.30), u(.82), u(.70)], radius=u(.06), outline=W, width=lw(.06))
    d.rectangle([u(.82), u(.42), u(.90), u(.58)], fill=W)
    d.rectangle([u(.20), u(.40), u(.56), u(.60)], fill=W)


def check(d, u):
    d.line([(u(.16), u(.54)), (u(.40), u(.78)), (u(.86), u(.24))], fill=W, width=lw(.11))


def pin(d, u):
    d.ellipse([u(.26), u(.08), u(.74), u(.56)], fill=W)
    d.polygon([(u(.30), u(.42)), (u(.70), u(.42)), (u(.50), u(.94))], fill=W)
    d.ellipse([u(.40), u(.22), u(.60), u(.42)], fill=(0, 0, 0, 0))


def warning(d, u):
    d.polygon([(u(.50), u(.08)), (u(.94), u(.88)), (u(.06), u(.88))], outline=W, width=lw(.07))
    d.line([(u(.50), u(.36)), (u(.50), u(.62))], fill=W, width=lw(.08))
    d.ellipse([u(.45), u(.70), u(.55), u(.80)], fill=W)


def hand(d, u):
    d.rounded_rectangle([u(.24), u(.44), u(.74), u(.90)], radius=u(.12), fill=W)
    for i, x in enumerate([.26, .38, .50, .62]):
        top = [.20, .12, .14, .22][i]
        d.rounded_rectangle([u(x), u(top), u(x + .10), u(.56)], radius=u(.05), fill=W)
    d.rounded_rectangle([u(.70), u(.46), u(.84), u(.70)], radius=u(.05), fill=W)


def valve(d, u):
    d.ellipse([u(.14), u(.14), u(.86), u(.86)], outline=W, width=lw(.08))
    for a in range(0, 360, 72):
        r = math.radians(a - 90)
        d.line([(u(.5), u(.5)), (u(.5) + math.cos(r) * u(.34), u(.5) + math.sin(r) * u(.34))], fill=W, width=lw(.06))
    d.ellipse([u(.40), u(.40), u(.60), u(.60)], fill=W)


def medkit(d, u):
    d.rounded_rectangle([u(.10), u(.26), u(.90), u(.86)], radius=u(.08), outline=W, width=lw(.06))
    d.rounded_rectangle([u(.36), u(.12), u(.64), u(.28)], radius=u(.04), outline=W, width=lw(.05))
    d.rectangle([u(.44), u(.38), u(.56), u(.76)], fill=W)
    d.rectangle([u(.31), u(.51), u(.69), u(.63)], fill=W)


def fuse(d, u):
    d.rounded_rectangle([u(.28), u(.30), u(.72), u(.70)], radius=u(.06), outline=W, width=lw(.05))
    d.rectangle([u(.14), u(.36), u(.28), u(.64)], fill=W)
    d.rectangle([u(.72), u(.36), u(.86), u(.64)], fill=W)
    d.line([(u(.30), u(.50)), (u(.40), u(.40)), (u(.50), u(.60)), (u(.60), u(.40)), (u(.70), u(.50))], fill=W, width=lw(.04))


def antenna(d, u):
    d.chord([u(.12), u(.10), u(.72), u(.70)], 135, 315, fill=W)
    d.line([(u(.42), u(.40)), (u(.62), u(.20))], fill=W, width=lw(.05))
    d.line([(u(.40), u(.62)), (u(.40), u(.90))], fill=W, width=lw(.07))
    d.line([(u(.22), u(.90)), (u(.60), u(.90))], fill=W, width=lw(.07))
    for k, rr in enumerate((.12, .22)):
        d.arc([u(.66 - rr), u(.16 - rr), u(.66 + rr), u(.16 + rr)], 280, 350, fill=W, width=lw(.045))


def lever(d, u):
    d.rounded_rectangle([u(.18), u(.70), u(.82), u(.90)], radius=u(.05), fill=W)
    d.line([(u(.50), u(.74)), (u(.34), u(.22))], fill=W, width=lw(.08))
    d.ellipse([u(.22), u(.10), u(.44), u(.32)], fill=W)
    d.polygon([(u(.66), u(.30)), (u(.86), u(.30)), (u(.76), u(.12))], fill=W)


fns = [flashlight, hatch, power, air, eye, padlock, gun, arm, window, capsule, lungs, battery, check, pin, warning, hand,
       valve, medkit, fuse, antenna, lever]
for i, f in enumerate(fns):
    atlas.paste(cell(f), ((i % 4) * S, (i // 4) * S))
atlas.save(sys.argv[1])
print("ok", sys.argv[1])
