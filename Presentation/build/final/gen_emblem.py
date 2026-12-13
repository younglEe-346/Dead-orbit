"""Dead Orbit emblem assets: a dark planet with red rim light (PIL + numpy), a small station icon,
and Lucide line icons recoloured for the GameState diagram (rendered with headless Chrome)."""
import os, re, subprocess
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
GEN = os.path.join(HERE, "gen"); os.makedirs(GEN, exist_ok=True)
LUC = os.path.join(HERE, "assets", "lucide")
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"

# ---------- planet ----------
N = 1400
R = 470
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
x, y = (xx - N / 2) / R, (yy - N / 2) / R
r2 = x * x + y * y
inside = r2 <= 1
z = np.sqrt(np.clip(1 - r2, 0, 1))
n = np.stack([x, y, z], -1)


def lam(d):
    d = np.array(d, np.float32); d /= np.linalg.norm(d)
    return np.clip((n * d).sum(-1), 0, 1)


key = lam([-.75, -.55, .35])                     # cold starlight, upper left
rim = lam([.85, .6, -.1])                        # red emergency glow, lower right
fres = (1 - z) ** 2.2
rng = np.random.default_rng(7)
lat = np.sin(y * 9 + np.sin(x * 3) * .8) * .5 + .5             # soft cloud bands
noise = np.asarray(Image.fromarray((rng.random((N // 8, N // 8)) * 255).astype(np.uint8))
                   .resize((N, N), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6)), np.float32) / 255
tex = .75 + .25 * lat * noise
base = np.array([16, 22, 40], np.float32)
col = base * (.2 + .4 * tex[..., None])
col = col + (np.array([150, 205, 235]) * (key ** 2.6 * tex)[..., None]) * .85
col = col + (np.array([255, 70, 60]) * (rim ** 2.2 * .9 + fres * rim ** .5 * .6)[..., None]) * .7
col = np.clip(col, 0, 255)
alpha = np.clip((1 - np.sqrt(r2)) * R * 1.5, 0, 1) * 255
planet = np.dstack([col, alpha]).astype(np.uint8)
planet = Image.fromarray(planet, "RGBA")

# atmosphere halo: red on the lower right, faint cyan on the upper left
d = np.sqrt(r2)
halo_a = np.exp(-((d - 1.0) / .07) ** 2) * (d > .96)
ang = np.arctan2(y, x)
red_w = np.clip(np.cos(ang - np.arctan2(.6, .85)), 0, 1) ** 1.5
cy_w = np.clip(np.cos(ang - np.arctan2(-.55, -.75)), 0, 1) ** 2
hc = np.array([255, 80, 70]) * red_w[..., None] + np.array([120, 210, 240]) * cy_w[..., None] * .7
ha = np.clip(halo_a * (red_w + cy_w * .6), 0, 1) * 255
halo = Image.fromarray(np.dstack([np.clip(hc, 0, 255), ha]).astype(np.uint8), "RGBA").filter(ImageFilter.GaussianBlur(10))
glow_a = np.exp(-np.clip(d - 1, 0, None) / .18) * (d > .9) * red_w * 110
glow = Image.fromarray(np.dstack([np.full_like(d, 255), np.full_like(d, 60), np.full_like(d, 55), glow_a]).astype(np.uint8),
                       "RGBA").filter(ImageFilter.GaussianBlur(30))
img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
img = Image.alpha_composite(img, glow)
img = Image.alpha_composite(img, halo)
img = Image.alpha_composite(img, planet)
img.save(os.path.join(GEN, "planet.png"))
print("planet ok")


# ---------- SVG icons through Chrome ----------
def render_svg(svg, out, px=512):
    html = os.path.join(GEN, "_icon.html")
    open(html, "w", encoding="utf-8").write(
        f"<html><body style='margin:0;background:transparent'><div style='width:{px}px;height:{px}px'>{svg}</div></body></html>")
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--window-size={px},{px}",
                    "--default-background-color=00000000", f"--screenshot={out}", "file:///" + html.replace("\\", "/")],
                   check=True, capture_output=True)


icons = {"hand": "FF6159", "compass": "56D8F2", "lightbulb": "FFC23D", "eye": "FF6159", "watch": "56D8F2"}
for name, color in icons.items():
    svg = open(os.path.join(LUC, f"{name}.svg"), encoding="utf-8").read()
    svg = re.sub(r"<!--.*?-->", "", svg, flags=re.S)
    svg = svg.replace('width="24"', 'width="512"').replace('height="24"', 'height="512"')
    svg = svg.replace('stroke="currentColor"', f'stroke="#{color}"').replace('stroke-width="2"', 'stroke-width="1.7"')
    render_svg(svg, os.path.join(GEN, f"ic_{name}.png"))
    print("icon", name)

station = """<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 64 64">
<g fill="none" stroke="#F3F5FA" stroke-width="2" stroke-linejoin="round">
<rect x="2" y="24" width="16" height="16" rx="1.5" fill="#1C2438"/><line x1="10" y1="24" x2="10" y2="40"/><line x1="2" y1="32" x2="18" y2="32"/>
<rect x="46" y="24" width="16" height="16" rx="1.5" fill="#1C2438"/><line x1="54" y1="24" x2="54" y2="40"/><line x1="46" y1="32" x2="62" y2="32"/>
<line x1="18" y1="32" x2="22" y2="32"/><line x1="42" y1="32" x2="46" y2="32"/>
<rect x="22" y="25" width="20" height="14" rx="7" fill="#131A2A"/>
<rect x="27" y="15" width="10" height="10" rx="2" fill="#131A2A"/></g>
<circle cx="32" cy="32" r="3" fill="#FFC23D"/></svg>"""
render_svg(station, os.path.join(GEN, "station.png"))
print("station ok")
