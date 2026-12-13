"""Cuts the highlight clip and the stills used by the deck."""
import os, subprocess
from PIL import Image

ROOT = r"C:\Users\soula\VR_01"
REC = os.path.join(ROOT, "Recordings")
OUT = os.path.join(ROOT, "Presentation", "media")
os.makedirs(OUT, exist_ok=True)
DEMO = os.path.join(REC, "DeadOrbit_demo.mp4")
CROP = "crop=1796:1010:74:12,scale=1920:1080"   # drops the editor's "Input Selection" box


def ff(*a):
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", *a], check=True)


stills = dict(walk=1, hatch=11, cells=50, medbay=71, crew=96, code=126, shutters=171,
              arm=224, crank=262, sealed=321, orbit=352, reentry=371, home=401)
for name, t in stills.items():
    ff("-ss", str(t), "-i", DEMO, "-frames:v", "1", "-vf", CROP, "-q:v", "2", os.path.join(OUT, name + ".jpg"))

segs = [(1, 4), (44, 5), (99, 4), (170, 3), (219, 5), (260, 4), (319, 5), (347, 4), (369, 5), (399, 4)]
args, chains, pads = [], [], ""
for i, (s, d) in enumerate(segs):
    args += ["-ss", str(s), "-t", str(d), "-i", DEMO]
    chains.append(f"[{i}:v]{CROP},scale=1280:720,fps=30,setpts=PTS-STARTPTS[v{i}]")
    chains.append(f"[{i}:a]asetpts=PTS-STARTPTS,afade=t=in:d=0.05,afade=t=out:st={d-0.05}:d=0.05[a{i}]")
    pads += f"[v{i}][a{i}]"
chains.append(f"{pads}concat=n={len(segs)}:v=1:a=1[v][a]")
ff(*args, "-filter_complex", ";".join(chains), "-map", "[v]", "-map", "[a]",
   "-c:v", "libx264", "-crf", "23", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k",
   "-movflags", "+faststart", os.path.join(OUT, "highlight.mp4"))
ff("-ss", "14", "-i", os.path.join(OUT, "highlight.mp4"), "-frames:v", "1", "-q:v", "2", os.path.join(OUT, "poster.jpg"))


def fit(src, name, w, h, focus=0.5):
    """Cover-crop src to the box shape so pictures are never stretched."""
    im = Image.open(src).convert("RGB")
    r = w / h
    if im.width / im.height > r:
        nw = round(im.height * r)
        x = (im.width - nw) // 2
        im = im.crop((x, 0, x + nw, im.height))
    else:
        nh = round(im.width / r)
        y = round((im.height - nh) * focus)
        im = im.crop((0, y, im.width, y + nh))
    im.save(os.path.join(OUT, name + ".jpg"), quality=92)


T = os.path.join(REC, "trailer")
fit(T + r"\06_rush\0040.jpg", "p_title", 5.6, 7.5, 0.4)
fit(T + r"\05_far\0081.jpg", "p_far", 2.75, 5.1, 0.55)
fit(T + r"\06_rush\0013.jpg", "p_near", 2.75, 5.1, 0.55)
fit(T + r"\06_rush\0040.jpg", "p_close", 2.75, 5.1, 0.4)
fit(T + r"\01_corridor\0036.jpg", "p_corridor", 4.6, 7.5, 0.4)
fit(T + r"\12_orbit\0135.jpg", "p_earth", 5.0, 7.5, 0.5)
fit(T + r"\07_leak\0054.jpg", "valve", 16, 9, 0.45)
print("media ok")
