"""Edit the filmed trailer shots (Recordings/trailer/) into a vertical story reel with its own score.
usage: python make_trailer.py [out.mp4]      (run from anywhere; needs numpy, Pillow, ffmpeg)"""
import os, sys, glob, wave, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SHOTS = os.path.join(ROOT, "Recordings", "trailer")
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Recordings", "DeadOrbit_Reel.mp4")
W, H, FPS, R = 1080, 1920, 30, 44100
BOLD = "C:/Windows/Fonts/bahnschrift.ttf"

# Edited like a trailer: hard cuts on the beat (0.6 s), black only between acts, two long dissolves.
# shot, in-point s, length s, framing from -> to, transition INTO this clip (kind, seconds)
CUT = ("cut", 0.0)
TIMELINE = [
    ("01_corridor", 0.0, 3.6, 1.00, 1.04, ("fadein", 1.6)),
    ("02_hatch",    0.6, 1.8, 1.02, 1.06, CUT),
    ("01_corridor", 3.6, 1.2, 1.12, 1.18, CUT),
    ("03_cells",    0.0, 2.4, 1.00, 1.05, CUT),
    ("04_power",    0.0, 3.0, 1.00, 1.03, CUT),
    ("05_far",      0.0, 2.4, 1.00, 1.04, ("black", 0.7)),
    ("05_far",      2.4, 1.2, 1.38, 1.46, CUT),
    ("06_rush",     0.0, 1.8, 1.00, 1.10, CUT),
    ("black",       0.0, 0.6, 1.00, 1.00, CUT),
    ("07_leak",     0.0, 1.8, 1.00, 1.05, CUT),
    ("07_leak",     1.8, 0.6, 1.35, 1.40, CUT),
    ("08_comms",    0.0, 1.8, 1.04, 1.10, CUT),
    ("09_shutters", 0.0, 4.2, 1.00, 1.06, CUT),
    ("10_run",      0.0, 1.2, 1.00, 1.03, CUT),
    ("10_run",      1.2, 1.2, 1.20, 1.28, CUT),
    ("11_undock",   0.6, 0.6, 1.00, 1.02, CUT),
    ("11_undock",   1.2, 0.6, 1.14, 1.16, CUT),
    ("11_undock",   1.8, 0.6, 1.28, 1.30, CUT),
    ("11_undock",   2.8, 1.8, 1.02, 1.10, CUT),
    ("12_orbit",    0.0, 6.0, 1.00, 1.04, ("black", 1.4)),
    ("13_fire",     0.6, 1.8, 1.00, 1.04, CUT),
    ("13_fire",     2.4, 2.4, 1.18, 1.28, CUT),
    ("14_sea",      0.0, 3.0, 1.04, 1.00, CUT),
    ("end",         0.0, 4.2, 1.00, 1.00, ("dissolve", 1.4)),
]
# caption, first clip index it sits on, how many clips it lasts
CAPTIONS = [("THE STATION WENT DARK", 0, 2), ("SOMETHING WOKE UP", 5, 1), ("THE AIR IS RUNNING OUT", 9, 2),
            ("CALL HOME", 11, 1), ("GET OUT", 13, 2), ("ONE QUIET ORBIT", 19, 1)]
HITS = [3, 4, 12, 20, 22]       # clips that start with a camera jolt

files = {n: sorted(glob.glob(os.path.join(SHOTS, n, "*.jpg"))) for n, *_ in TIMELINE if n not in ("end", "black")}
missing = [n for n, f in files.items() if not f]
if missing:
    sys.exit("missing shots: " + ", ".join(missing))
starts, t = [], 0.0
for c in TIMELINE:
    starts.append(t); t += c[2]
TOTAL = t
_cache = {}


def font(size):
    f = ImageFont.truetype(BOLD, size)
    try:
        f.set_variation_by_name("Bold")
    except Exception:
        pass
    return f


def raw(i, local):
    """Clip i at local time (may run a little past either end, for transitions)."""
    name, tin, dur, z0, z1 = TIMELINE[i][:5]
    if name == "end":
        return end_card(local)
    if name == "black":
        return np.zeros((H, W, 3), np.float32)
    f = files[name]
    k = min(len(f) - 1, max(0, int((tin + local) * FPS)))
    if f[k] not in _cache:
        if len(_cache) > 40:
            _cache.clear()
        _cache[f[k]] = np.asarray(Image.open(f[k]).convert("RGB"), np.float32)
    z = z0 + (z1 - z0) * min(1.0, max(0.0, local / dur))
    return zoomed(_cache[f[k]], z)


def zoomed(a, z):
    if z <= 1.001:
        return a
    w, h = int(W / z), int(H / z)
    im = Image.fromarray(a.astype(np.uint8)).crop(((W - w) // 2, (H - h) // 2, (W + w) // 2, (H + h) // 2))
    return np.asarray(im.resize((W, H), Image.BICUBIC), np.float32)


def ease(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)


def index_at(t):
    return max(k for k in range(len(TIMELINE)) if starts[k] <= t + 1e-9)


def picture(t):
    i = index_at(t)
    for j in (i, i + 1):                              # a transition is centred on its cut
        if j >= len(TIMELINE):
            continue
        kind, d = TIMELINE[j][5]
        if kind == "cut":
            continue
        a0 = starts[j] - (d / 2 if j else 0)
        if a0 <= t < a0 + d:
            p = (t - a0) / d
            if kind == "fadein":
                return raw(j, t - starts[j]) * ease(p)
            if kind == "dissolve":
                e = ease(p)
                return raw(j - 1, t - starts[j - 1]) * (1 - e) + raw(j, t - starts[j]) * e
            if kind == "black":                       # fade out, a breath of black, fade in
                if p < 0.45:
                    return raw(j - 1, t - starts[j - 1]) * (1 - ease(p / 0.4))
                return raw(j, t - starts[j]) * ease((p - 0.55) / 0.45)
    return raw(i, t - starts[i])


def text_layer(text, size, y, color=(255, 255, 255), spacing=8, glow=(0, 0, 0)):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    f = font(size)
    while True:
        widths = [f.getlength(c) for c in text]
        total = sum(widths) + spacing * (len(text) - 1)
        if total <= W - 90 or size <= 30:
            break
        size -= 4; f = font(size)
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for layer, col in ((ImageDraw.Draw(sh), glow + (255,)), (ImageDraw.Draw(im), color + (255,))):
        x = (W - total) / 2
        for c, w in zip(text, widths):
            layer.text((x, y), c, font=f, fill=col); x += w + spacing
    sh = sh.filter(ImageFilter.GaussianBlur(14))
    sh.alpha_composite(sh.copy())
    sh.alpha_composite(im)
    return sh


captions = [text_layer(c, 46, 1500, color=(232, 236, 242), spacing=13) for c, _, _ in CAPTIONS]


def blend(frame, layer, alpha, dy=0):
    if alpha <= 0.01:
        return frame
    box = layer.getbbox()
    crop = np.asarray(layer.crop(box), np.float32)
    x0, y0, x1, y1 = box
    y0 += dy; y1 += dy
    a = crop[..., 3:] / 255 * alpha
    frame[y0:y1, x0:x1] = frame[y0:y1, x0:x1] * (1 - a) + crop[..., :3] * a
    return frame


title = text_layer("DEAD ORBIT", 150, 800, spacing=14, glow=(40, 150, 255))
sub = text_layer("A  VR  SURVIVAL  HORROR", 46, 1000, color=(150, 205, 255), spacing=4)
_stars = None


def end_card(local):
    global _stars
    if _stars is None:
        rng = np.random.default_rng(3)
        bg = np.zeros((H, W, 3), np.float32) + np.array([3, 5, 12], np.float32)
        for _ in range(700):
            x, y = rng.integers(2, W - 2), rng.integers(2, H - 2)
            bg[y:y + 2, x:x + 2] = rng.uniform(60, 230)
        _stars = bg
    a = zoomed(_stars, 1.0 + max(0, local) * 0.02).copy()
    a = blend(a, title, ease((local - 0.2) / 0.8), int(30 * (1 - ease((local - 0.2) / 1.2))))
    return blend(a, sub, ease((local - 1.1) / 0.8))


yy, xx = np.mgrid[0:H, 0:W]
vignette = (1 - 0.55 * np.clip((((xx - W / 2) / (W * 0.75)) ** 2 + ((yy - H / 2) / (H * 0.7)) ** 2), 0, 1))[..., None].astype(np.float32)
grain_rng = np.random.default_rng(9)
grain = [np.repeat(np.repeat(grain_rng.normal(0, 3.2, (H // 2, W // 2)), 2, 0), 2, 1)[..., None].astype(np.float32) for _ in range(6)]


def halation(a):
    """Soft glow round the bright parts, like light through a film lens."""
    small = Image.fromarray(np.clip((a - 165) * 2.2, 0, 255).astype(np.uint8)).resize((W // 8, H // 8), Image.BILINEAR)
    small = small.filter(ImageFilter.GaussianBlur(5)).resize((W, H), Image.BILINEAR)
    g = np.asarray(small, np.float32) * 0.45
    return 255 - (255 - a) * (255 - g) / 255


def jolt(a, i, local):
    if i not in HITS or local > 0.4:
        return a
    amp = 16 * (1 - local / 0.4) ** 2
    a = zoomed(a, 1.04)
    return np.roll(a, (int(amp * np.sin(local * 95)), int(amp * 0.6 * np.cos(local * 71))), axis=(0, 1))


def frame(n):
    t = n / FPS
    i = index_at(t)
    a = picture(t)
    local = t - starts[i]
    if TIMELINE[i][0] not in ("end", "black"):
        a = jolt(a, i, local)
        x = a / 255.0
        x = x * 0.72 + (x * x * (3 - 2 * x)) * 0.28           # gentle S curve: depth without crushing the dark rooms
        a = x * 255
        lum = a.mean(axis=2, keepdims=True)
        a = lum + (a - lum) * 0.88                            # calmer colour
        lum = lum / 255
        a = a + (1 - lum) * np.array([-5, 2, 8], np.float32) + lum * np.array([7, 2, -6], np.float32)
        a = halation(np.clip(a, 0, 255)) * vignette
    for k, (_, first, count) in enumerate(CAPTIONS):
        a0 = starts[first] + 0.3
        a1 = starts[first + count - 1] + TIMELINE[first + count - 1][2] - 0.15
        if a0 <= t < a1:
            al = min(ease((t - a0) / 0.5), ease((a1 - t) / 0.3))
            a = blend(a.copy(), captions[k], al)
    a = a + grain[n % 6]
    return np.clip(a, 0, 255).astype(np.uint8)


# ------------------------------------------------------------------ score (made here, no rights issues)
N = int(TOTAL * R)
mix = np.zeros((N, 2), np.float32)
rng = np.random.default_rng(1)
BEAT = 0.6


def add(sig, at, gain=1.0, pan=0.0):
    i = int(at * R)
    if i >= N or i < 0:
        return
    sig = sig[:N - i] * gain
    mix[i:i + len(sig), 0] += sig * (1 - max(0, pan))
    mix[i:i + len(sig), 1] += sig * (1 + min(0, pan))


def tt(d):
    return np.arange(int(d * R)) / R


def env(x, att, rel):
    n = len(x)
    t = np.arange(n) / R
    return x * np.minimum(1, t / max(att, 1e-4)) * np.minimum(1, (n / R - t) / max(rel, 1e-4))


def note(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def pad(midis, d, att=1.0, rel=1.2, bright=4):
    t = tt(d); s = 0
    for m in midis:
        for det in (-0.12, 0.0, 0.11):
            f = note(m + det)
            for h in range(1, bright + 1):
                s = s + np.sin(2 * np.pi * f * h * t + det * 9 + h) / h ** 1.6
    return env(s / (len(midis) * 3), att, rel)


def boom(d=2.2, f0=90, f1=32):
    t = tt(d)
    f = f1 + (f0 - f1) * np.exp(-t * 7)
    s = np.sin(2 * np.pi * np.cumsum(f) / R) * np.exp(-t * 2.2)
    noise = lowpass(rng.standard_normal(len(t)), 500) * np.exp(-t * 9) * 2.5
    return np.tanh((s + noise) * 1.6)


def lowpass(x, fc):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / R)
    return np.fft.irfft(X / (1 + (f / fc) ** 4), len(x))


def riser(d, lo=200, hi=5000):
    t = tt(d)
    n = rng.standard_normal(len(t))
    s = lowpass(n, lo) + (lowpass(n, hi) - lowpass(n, lo)) * (t / d) ** 2
    s += 0.4 * np.sin(2 * np.pi * np.cumsum(60 + 500 * (t / d) ** 3) / R)
    return env(s * (t / d) ** 2, 0.05, 0.02)


def whoosh(d=0.45):
    t = tt(d)
    return lowpass(rng.standard_normal(len(t)), 2500) * np.sin(np.pi * t / d) ** 3


def pluck(m, d=0.5):
    t = tt(d)
    f = note(m)
    return env((np.sin(2 * np.pi * f * t) + 0.35 * np.sin(4 * np.pi * f * t)) * np.exp(-t * 7), 0.004, 0.05)


def heart(at, g):
    for off, k in ((0, 1.0), (0.22, 0.7)):
        t = tt(0.3)
        add(np.sin(2 * np.pi * 52 * t) * np.exp(-t * 16), at + off, g * k)


def kick(at, g):
    add(boom(0.45, 120, 45), at, g)


def hat(at, g, pan=0.3):
    t = tt(0.07)
    n = rng.standard_normal(len(t))
    add((n - lowpass(n, 6000)) * np.exp(-t * 70), at, g, pan)


S = {}
for k, c in enumerate(TIMELINE):
    S.setdefault(c[0], starts[k])
# act 1: the dead station
add(pad([33, 40], 10.4, 2.0, 0.8, 3), 0, 0.55)
add(lowpass(rng.standard_normal(int(9.6 * R)), 160), 0, 0.5)
for k in range(5):
    heart(1.2 + k * 1.8, 0.55)
for k, m in enumerate([69, 72, 71, 64]):
    add(pluck(m, 1.6), 2.4 + k * 1.8, 0.16, (-1) ** k * 0.4)
add(riser(2.4), S["04_power"] - 2.4, 0.35)
# power returns
add(boom(2.6), S["04_power"], 0.9)
add(pad([45, 52, 57, 60], 3.4, 0.05, 1.0, 6), S["04_power"], 0.45)
# act 2: it woke up
add(pad([33, 34, 39], 4.0, 0.4, 0.3, 7), S["05_far"], 0.55)
for k in range(6):
    heart(S["05_far"] + k * 0.6, 0.45 + 0.08 * k)
add(riser(2.6, 400, 7000), S["07_leak"] - 3.0, 0.75)
add(pad([70, 71, 76, 77], 1.8, 0.9, 0.02, 5), S["06_rush"], 0.35)
add(boom(1.6, 160, 30), S["black"], 1.0)
# act 3: the fight for air, a pulse on every beat
t0, t1 = S["07_leak"], S["09_shutters"]
for k in range(int((t1 - t0) / BEAT)):
    kick(t0 + k * BEAT, 0.5)
    hat(t0 + k * BEAT + 0.3, 0.14)
    add(pluck([45, 45, 48, 45, 50, 45, 52, 48][k % 8], 0.4), t0 + k * BEAT, 0.34)
add(pad([45, 52], t1 - t0 + 0.4, 0.6, 0.5, 4), t0, 0.3)
add(riser(1.8), t1 - 1.8, 0.3)
# the Earth: the first major chord
add(pad([41, 53, 57, 60, 64, 69], 4.6, 0.7, 1.0, 5), t1, 0.62)
add(boom(2.0, 70, 40), t1, 0.45)
for k, m in enumerate([72, 76, 79, 81, 84]):
    add(pluck(m, 1.4), t1 + 0.6 + k * 0.6, 0.2, (-1) ** k * 0.5)
# run
t0, t1 = S["10_run"], S["12_orbit"]
for k in range(int((t1 - t0) / (BEAT / 2))):
    hat(t0 + k * 0.3, 0.1 + 0.08 * (k % 2), (-1) ** k * 0.4)
    add(pluck([50, 57, 62, 57][k % 4], 0.25), t0 + k * 0.3, 0.24)
    if k % 2 == 0:
        kick(t0 + k * 0.3, 0.55)
add(boom(), S["11_undock"], 0.7)
add(pad([38, 50, 57, 62], 5.0, 0.3, 1.0, 5), S["11_undock"], 0.4)
# orbit: quiet, wide, a melody
base = S["12_orbit"]
for k, ch in enumerate([[41, 53, 57, 64], [43, 55, 59, 62], [45, 57, 60, 67]]):
    add(pad(ch, 2.7, 0.7, 0.9, 4), base + k * 2.0, 0.55)
for k, m in enumerate([76, 79, 81, 79, 84, 83, 79, 76, 81]):
    add(pluck(m, 1.8), base + 0.3 + k * BEAT, 0.2, 0.3 * (-1) ** k)
# re-entry
t0, t1 = S["13_fire"], S["14_sea"]
roar = lowpass(rng.standard_normal(int((t1 - t0 + 0.3) * R)), 700)
roar *= (np.arange(len(roar)) / len(roar)) ** 1.3 * 2.4
add(env(roar, 0.1, 0.15), t0, 0.8)
add(pad([38, 45, 50, 53], t1 - t0, 0.3, 0.2, 7), t0, 0.4)
for k in range(int((t1 - t0) / BEAT)):
    kick(t0 + k * BEAT, 0.45 + 0.05 * k)
add(riser(2.4), t1 - 2.4, 0.5)
# splashdown and home
add(boom(2.8), t1, 1.0)
add(lowpass(rng.standard_normal(int(3.4 * R)), 900) * np.exp(-tt(3.4) * 0.9), t1, 0.7)
add(pad([41, 53, 57, 60, 65, 72], TOTAL - t1, 0.6, 2.2, 4), t1, 0.6)
for k, m in enumerate([72, 77, 81, 84]):
    add(pluck(m, 2.2), S["end"] + 0.2 + k * 0.45, 0.24, 0.3 * (-1) ** k)
# the sound makes the cuts: a soft low thud on each, a reverse swell into each act
for k in range(1, len(TIMELINE)):
    if TIMELINE[k][5][0] == "cut" and TIMELINE[k][0] != "black":
        add(boom(0.5, 85, 42), starts[k], 0.22)
for name in ("05_far", "09_shutters", "12_orbit", "14_sea"):
    add(riser(1.0, 300, 4000), S[name] - 1.0, 0.22)

mix = np.tanh(mix * 0.9)
mix *= 0.89 / np.abs(mix).max()
fade = int(1.5 * R)
mix[-fade:] *= np.linspace(1, 0, fade)[:, None]
score = os.path.join(SHOTS, "score.wav")
with wave.open(score, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(R)
    w.writeframes((mix * 32767).astype(np.int16).tobytes())

voice = os.path.join(ROOT, "Assets", "DeadOrbit", "Audio", "Voice", "DO_Voice_orbit.wav")
vat = int((S["12_orbit"] + 0.3) * 1000)
cmd = ["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
       "-i", score, "-i", voice,
       "-filter_complex", f"[2:a]atrim=0:5.2,afade=t=out:st=4.8:d=0.4,adelay={vat}|{vat},aresample={R},volume=1.1,apad[v];"
                          "[1:a][v]amix=inputs=2:duration=first:normalize=0,loudnorm=I=-14:TP=-1.5[a]",
       "-map", "0:v", "-map", "[a]", "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-maxrate", "6M", "-bufsize", "12M",
       "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-ar", str(R), "-movflags", "+faststart", "-shortest", OUT]
p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
for n in range(int(TOTAL * FPS)):
    p.stdin.write(frame(n).tobytes())
p.stdin.close()
p.wait()
print("done", OUT, round(TOTAL, 1), "s", round(os.path.getsize(OUT) / 1e6, 1), "MB")
