"""Icons for the tools slide: taken from the installed programs; neutral glyphs for web services."""
import os, subprocess, ctypes, math
from ctypes import wintypes
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(__file__), "..", "media", "icons")


def exe_icon(path, name, size=256):
    u, g = ctypes.windll.user32, ctypes.windll.gdi32
    h, i = wintypes.HICON(), wintypes.UINT()
    u.PrivateExtractIconsW(path, 0, size, size, ctypes.byref(h), ctypes.byref(i), 1, 0)
    if not h.value:
        print("no icon", path)
        return
    dc = u.GetDC(0)
    mem = g.CreateCompatibleDC(wintypes.HDC(dc))

    class BMI(ctypes.Structure):
        _fields_ = [("s", wintypes.DWORD), ("w", wintypes.LONG), ("h", wintypes.LONG), ("p", wintypes.WORD),
                    ("b", wintypes.WORD), ("c", wintypes.DWORD), ("si", wintypes.DWORD), ("x", wintypes.LONG),
                    ("y", wintypes.LONG), ("u", wintypes.DWORD), ("im", wintypes.DWORD)]
    bmi = BMI(40, size, -size, 1, 32, 0, 0, 0, 0, 0, 0)
    bits = ctypes.c_void_p()
    g.CreateDIBSection.restype = wintypes.HBITMAP
    bm = g.CreateDIBSection(wintypes.HDC(mem), ctypes.byref(bmi), 0, ctypes.byref(bits), None, 0)
    g.SelectObject(wintypes.HDC(mem), wintypes.HGDIOBJ(bm))
    u.DrawIconEx(wintypes.HDC(mem), 0, 0, h, size, size, 0, None, 3)
    im = Image.frombuffer("RGBA", (size, size), ctypes.string_at(bits, size * size * 4), "raw", "BGRA", 0, 1)
    im.save(os.path.join(OUT, name + ".png"))
    print("ok", name)


def glyph(name, draw):
    im = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((0, 0, 1023, 1023), fill=(31, 58, 110, 255))
    draw(d)
    im.resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))


def globe(d):
    w = 34
    d.ellipse((212, 212, 812, 812), outline="white", width=w)
    d.ellipse((372, 212, 652, 812), outline="white", width=w)
    d.line((212, 512, 812, 512), fill="white", width=w)


def cube(d):
    pts = [(512 + 320 * math.cos(math.radians(a)), 512 + 320 * math.sin(math.radians(a))) for a in range(-90, 270, 60)]
    d.line(pts + [pts[0]], fill="white", width=40, joint="curve")
    for k in (1, 3, 5):
        d.line((512, 512, *pts[k]), fill="white", width=40)


def speaker(d):
    d.polygon([(250, 420), (380, 420), (540, 270), (540, 754), (380, 604), (250, 604)], fill="white")
    for r in (110, 210):
        d.arc((540 - r, 512 - r, 540 + r, 512 + r), -55, 55, fill="white", width=40)


os.makedirs(OUT, exist_ok=True)
PF = r"C:\Program Files"
exe_icon(PF + r"\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe", "unity")
exe_icon(PF + r"\Blender Foundation\Blender 5.2\blender.exe", "blender")
exe_icon(PF + r"\Meta Horizon\Support\oculus-client\Client.exe", "meta")
claude = subprocess.run(["powershell", "-NoProfile", "-Command", "(Get-Process claude | ?{$_.Path -like '*claude-code*'} | select -First 1).Path"],
                        capture_output=True, text=True).stdout.strip()
exe_icon(claude, "claude")
glyph("nasa", globe)
glyph("hyper3d", cube)
glyph("tts", speaker)
