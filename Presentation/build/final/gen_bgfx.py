"""Live background layer: a seamless looping transparent GIF with twinkling stars, drifting dust
and one faint shooting star per loop. Laid over the static background on every slide."""
import os, math, random
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "gen", "bgfx.gif")
W, H = 1920, 1080
FR, MS = 160, 100                      # 160 frames x 100 ms = 16 s loop
rnd = random.Random(11)

# palette: 0 transparent, 1..63 cool white ramp, 64..95 amber ramp, 96..127 red ramp
pal = [0, 0, 0]
for i in range(63):
    v = (i + 1) / 63
    pal += [int(12 + 220 * v), int(16 + 226 * v), int(28 + 227 * v)]
for i in range(32):
    v = (i + 1) / 32
    pal += [int(20 + 235 * v), int(14 + 180 * v), int(6 + 55 * v)]
for i in range(32):
    v = (i + 1) / 32
    pal += [int(22 + 233 * v), int(10 + 88 * v), int(12 + 77 * v)]
pal += [0, 0, 0] * (256 - len(pal) // 3)


def idx(kind, v):
    v = max(0.0, min(1.0, v))
    if v < .18: return 0
    if kind == "w": return 1 + round(v * 62)
    if kind == "a": return 64 + round(v * 31)
    return 96 + round(v * 31)


stars = [(rnd.randrange(W), rnd.randrange(H), rnd.uniform(.35, 1.0), rnd.randint(1, 3), rnd.random() * 6.283,
          2 if rnd.random() < .12 else 1) for _ in range(260)]
motes = [(rnd.randrange(W), rnd.randrange(H), rnd.uniform(0, 6.283), rnd.uniform(70, 170), rnd.random(),
          rnd.choice("wwwwar"), rnd.choice([1, 1, 2])) for _ in range(55)]
shoot = (rnd.randrange(300, 1400), rnd.randrange(60, 380))

frames = []
for f in range(FR):
    t = f / FR
    im = Image.new("P", (W, H), 0)
    im.putpalette(pal)
    px = im.load()

    def put(x, y, i, s=1):
        x, y = int(x), int(y)
        for dx in range(s):
            for dy in range(s):
                if 0 <= x + dx < W and 0 <= y + dy < H and i:
                    px[x + dx, y + dy] = i

    for x, y, b, k, ph, s in stars:                       # twinkle (integer cycles = seamless)
        v = b * (.55 + .45 * math.sin(6.283 * k * t + ph))
        put(x, y, idx("w", v), s)
    for x, y, ang, ln, ph, kind, s in motes:               # dust: drift and fade in/out
        u = (t + ph) % 1.0
        a = math.sin(math.pi * u)
        put(x + math.cos(ang) * ln * u, y + math.sin(ang) * ln * u, idx(kind, .9 * a), s)
    u = (t - .45) / .06                                    # shooting star during 6% of the loop
    if 0 <= u <= 1:
        hx, hy = shoot[0] + 520 * u, shoot[1] + 190 * u
        for j in range(70):
            q = j / 70
            v = (1 - q) * math.sin(math.pi * u) * .95
            put(hx - 520 * .25 * q, hy - 190 * .25 * q, idx("w", v), 2 if j < 6 else 1)
    frames.append(im)

frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=MS, loop=0,
               transparency=0, disposal=2, optimize=False)
print("bgfx", round(os.path.getsize(OUT) / 1e6, 2), "MB")
