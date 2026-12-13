"""Cuts a vertical 9:16 highlight reel from a 16:9 playthrough.  python make_reel.py <in.mp4> <out.mp4>"""
import subprocess, sys

# (start seconds, length, caption)
CLIPS = [
    (0.5, 3.0, "A SPACE STATION. NO POWER."),
    (17.0, 3.0, "OPEN THE HATCH"),
    (55.8, 3.0, "YOU ARE NOT ALONE"),
    (65.0, 3.0, "SEAL THE LEAK"),
    (124.5, 3.0, "FIND THE CODE"),
    (148.5, 3.0, "OPEN THE LOCKER"),
    (216.8, 3.4, "IT IS BACK"),
    (264.0, 3.0, "CALL EARTH"),
    (322.5, 3.2, "UNDOCK"),
    (346.5, 5.0, "RE-ENTRY"),
    (367.8, 3.5, ""),
]
FADE = 0.35
FONT = "C\\:/Windows/Fonts/arialbd.ttf"

src, out = sys.argv[1], sys.argv[2]
cmd = ["ffmpeg", "-v", "error", "-y"]
for start, length, _ in CLIPS:
    cmd += ["-ss", str(start), "-t", str(length), "-i", src]

f = []
for i, (_, length, caption) in enumerate(CLIPS):
    v = (f"[{i}:v]crop=1664:936:128:72,fps=30,split=2[a{i}][b{i}];"
         f"[a{i}]scale=-2:1920,crop=1080:1920,boxblur=24:2,eq=brightness=-0.18[bg{i}];"
         f"[b{i}]crop=ih*5/4:ih,scale=1080:864:flags=lanczos,eq=contrast=1.08:saturation=1.12[fg{i}];"
         f"[bg{i}][fg{i}]overlay=0:528")
    if caption:
        v += (f",drawtext=fontfile='{FONT}':text='DEAD ORBIT':fontsize=104:fontcolor=white:x=(w-tw)/2:y=300:borderw=3:bordercolor=black"
              f",drawtext=fontfile='{FONT}':text='VR SURVIVAL HORROR':fontsize=40:fontcolor=0x55D8FF:x=(w-tw)/2:y=430"
              f",drawtext=fontfile='{FONT}':text='{caption}':fontsize=62:fontcolor=0xFFC23A:x=(w-tw)/2:y=1460:borderw=4:bordercolor=black"
              f":alpha='min(1,t/0.35)'")
    f.append(v + f",setsar=1,format=yuv420p,settb=AVTB[v{i}]")
    f.append(f"[{i}:a]aresample=48000,asetpts=PTS-STARTPTS[s{i}]")

vprev, aprev, total = "v0", "s0", CLIPS[0][1]
styles = ["fade", "fadeblack", "slideup", "circleopen", "fade", "smoothleft", "fadeblack", "slideup", "fadewhite", "fade"]
for i in range(1, len(CLIPS)):
    f.append(f"[{vprev}][v{i}]xfade=transition={styles[i-1]}:duration={FADE}:offset={total-FADE:.3f}[x{i}]")
    f.append(f"[{aprev}][s{i}]acrossfade=d={FADE}[y{i}]")
    vprev, aprev = f"x{i}", f"y{i}"
    total += CLIPS[i][1] - FADE
f.append(f"[{vprev}]fade=t=out:st={total-0.6:.3f}:d=0.6[vout]")
f.append(f"[{aprev}]loudnorm=I=-14:TP=-1.5,afade=t=out:st={total-0.8:.3f}:d=0.8[aout]")

cmd += ["-filter_complex", ";".join(f), "-map", "[vout]", "-map", "[aout]",
        "-c:v", "libx264", "-preset", "slow", "-crf", "20", "-maxrate", "4500k", "-bufsize", "9000k",
        "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-ar", "48000", "-movflags", "+faststart", out]
subprocess.run(cmd, check=True)
print("reel length %.1f s" % total)
