"""Cuts the demo video from a headset recording: title card, captioned clips with crossfades, invitation card.
usage: python make_montage.py <recording.mp4> <out.mp4> <poster.jpg>"""
import os, subprocess, sys, tempfile, glob, random
from PIL import Image, ImageDraw, ImageFont

src, out, poster = sys.argv[1:4]
W, H, FPS, X = 1280, 720, 30, 0.4          # X = crossfade seconds
AMBER, CYAN, WHITE, GREY = (255, 194, 61), (85, 216, 242), (244, 246, 255), (160, 170, 195)

def font(size, bold=True):
    fonts = os.path.join(os.environ["LOCALAPPDATA"], "Microsoft", "Windows", "Fonts")
    found = glob.glob(os.path.join(fonts, "Nunito*.ttf")) + glob.glob(r"C:\Windows\Fonts\Nunito*.ttf")
    if not found:
        found = [r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf"]
    return ImageFont.truetype(found[0], size)

# (start second in the recording, length, caption). Keep clear of 546-560 s: the headset's home menu is on screen there.
CLIPS = [(9, 3.6, "Learn by doing"), (55, 3.6, "Restore the power"), (117, 5.5, "Stop the leak"),
         (201, 3.8, "Crack the code"), (381.2, 2.6, "You are not alone"), (287, 3.8, "Power the hatch"),
         (312, 4.2, "Release the clamps"), (334, 4.2, "See home"), (405, 4.4, "Call for help"),
         (439, 3.8, "Launch"), (500, 3.6, "Re-entry"), (517, 3.6, "Splashdown"), (544.6, 3.8, "")]

tmp = tempfile.mkdtemp()

def run(*a):
    subprocess.run(["ffmpeg", "-v", "error", "-y", *a], check=True)

def card(name, lines):
    im = Image.new("RGB", (W, H), (7, 9, 18))
    d = ImageDraw.Draw(im)
    rnd = random.Random(7)
    for _ in range(260):
        x, y, v = rnd.randrange(W), rnd.randrange(H), rnd.randrange(60, 190)
        d.point((x, y), fill=(v, v, v + 30))
    for text, size, colour, y in lines:
        f = font(size)
        d.text(((W - d.textlength(text, font=f)) / 2, y), text, font=f, fill=colour)
    p = os.path.join(tmp, name + ".png")
    im.save(p)
    return p

def caption(i, text):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    if text:
        d = ImageDraw.Draw(im)
        f = font(40)
        w = d.textlength(text, font=f)
        d.rounded_rectangle((60, H - 122, 60 + w + 56, H - 50), radius=36, fill=(7, 9, 18, 215))
        d.text((88, H - 114), text, font=f, fill=WHITE)
    p = os.path.join(tmp, f"cap{i}.png")
    im.save(p)
    return p

enc = ["-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p", "-r", str(FPS),
       "-c:a", "aac", "-ar", "48000", "-ac", "2", "-b:a", "160k"]
parts = []

def still(name, png, seconds, audio_at):
    p = os.path.join(tmp, name + ".mp4")
    run("-loop", "1", "-t", str(seconds), "-i", png, "-ss", str(audio_at), "-t", str(seconds), "-i", src,
        "-map", "0:v", "-map", "1:a", "-vf", f"fps={FPS},format=yuv420p", *enc, p)
    parts.append((p, seconds))

still("title", card("title", [("DEAD ORBIT", 104, WHITE, 230), ("A VR survival story in space", 38, CYAN, 372),
                               ("Real gameplay, recorded on Meta Quest 3", 30, GREY, 442)]), 3.2, 22)
for i, (start, length, text) in enumerate(CLIPS):
    p = os.path.join(tmp, f"c{i}.mp4")
    run("-ss", str(start), "-t", str(length), "-i", src, "-loop", "1", "-t", str(length), "-i", caption(i, text),
        "-filter_complex",
        f"[0:v]scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H},fps={FPS}[v];"
        f"[1:v]format=rgba,fade=in:st=0.3:d=0.3:alpha=1[c];[v][c]overlay=shortest=1,format=yuv420p[o]",
        "-map", "[o]", "-map", "0:a", *enc, p)
    parts.append((p, length))
still("outro", card("outro", [("Your turn.", 92, AMBER, 150), ("Put on the headset and try Dead Orbit.", 46, WHITE, 300),
                               ("Can you make it home?", 46, CYAN, 364),
                               ("github.com/younglEe-346/Dead-Orbit", 30, GREY, 500)]), 7.0, 530)

inputs, graph, v, a, total = [], [], "[0:v]", "[0:a]", parts[0][1]
for p, _ in parts:
    inputs += ["-i", p]
for i in range(1, len(parts)):
    off = total - X
    graph.append(f"{v}[{i}:v]xfade=transition=fade:duration={X}:offset={off:.3f}[v{i}]")
    graph.append(f"{a}[{i}:a]acrossfade=d={X}[a{i}]")
    v, a, total = f"[v{i}]", f"[a{i}]", total + parts[i][1] - X
graph.append(f"{v}fade=in:d=0.5,fade=out:st={total - 0.8:.3f}:d=0.8[vo]")
graph.append(f"{a}loudnorm=I=-16:TP=-1.5,afade=out:st={total - 1.2:.3f}:d=1.2[ao]")
run(*inputs, "-filter_complex", ";".join(graph), "-map", "[vo]", "-map", "[ao]",
    "-c:v", "libx264", "-preset", "slow", "-crf", "23", "-pix_fmt", "yuv420p", "-r", str(FPS),
    "-c:a", "aac", "-ar", "48000", "-b:a", "160k", "-movflags", "+faststart", out)
run("-ss", "1.5", "-i", out, "-frames:v", "1", "-q:v", "2", poster)
print(f"{total:.1f} s, {os.path.getsize(out) / 1e6:.1f} MB")
