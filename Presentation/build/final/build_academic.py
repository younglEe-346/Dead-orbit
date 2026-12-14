"""Academic version of the final deck: reuses helpers and slide blocks from build_final.py,
adds outline, objectives, related work, numbers, results table, limitations, conclusion, references,
plus a section name and slide number on every content slide."""
import os, re
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = open(os.path.join(HERE, "build_final.py"), encoding="utf-8").read()
head, body = SRC.split("# ================= slides =================")
exec(head)                       # helpers, colours, backgrounds, prs
exec(re.search(r"TRANS = \(.*?\)\n", body, re.S).group(0))
OUT = os.path.join(P, "build", "final", "DeadOrbit_academic_raw.pptx")

blocks = {}
for m in re.finditer(r"^# (\d+) [^\n]*\n(.*?)(?=^# \d+ |^# ---------- progress)", body, re.S | re.M):
    blocks[int(m.group(1))] = m.group(2)

BGFX = os.path.join(GEN, "bgfx.gif")
SECTION = [None]
META = []                        # (slide, section) for footer
_new_slide = new_slide


def new_slide(bg=BGIMG, progress=True):
    s = _new_slide(bg, progress)
    fx = s.shapes.add_picture(BGFX, 0, 0, prs.slide_width, prs.slide_height)
    fx.name = "bgfx"
    META.append((s, SECTION[0] if progress else None))
    return s


def reuse(n):
    exec(blocks[n], globals())


def swap(n, pairs):
    for a, b in pairs:
        assert a in blocks[n], a
        blocks[n] = blocks[n].replace(a, b)


swap(6, [('("cells.jpg", "Insert", "power cells")', '(os.path.join(REC, "c_power.png"), "Insert", "power cells")'),
         ('("valve.jpg", "Turn", "the leak valve")', '(os.path.join(REC, "p2_valve.png"), "Turn", "the leak valve")'),
         ('("code.jpg", "Type", "the locker code")', '(os.path.join(REC, "p2_fusebox.png"), "Plug", "the fuses")'),
         ("type the locker code.\\nOthers: grab and flashlight, hatch handles, fuses,",
          "plug in the fuses.\\nOthers: grab and flashlight, hatch handles, the locker keypad,")])
swap(8, [('os.path.join(M, "walk.jpg")', 'os.path.join(REC, "p1_wrist.png")'),
         ('"Pictures, icons, an arrow, a voice"', '"Icons, an arrow and a voice"')])


PLANET = os.path.join(GEN, "planet.png")
STATION = os.path.join(GEN, "station.png")


def ring(shapes, cx, cy, d, color, width, dash=False, name="ring"):
    o = shapes.add_shape(MSO_SHAPE.OVAL, Inches(cx - d / 2), Inches(cy - d / 2), Inches(d), Inches(d))
    o.fill.background(); o.line.color.rgb = rgb(color); o.line.width = Pt(width); o.shadow.inherit = False
    if dash:
        from pptx.enum.dml import MSO_LINE
        o.line.dash_style = MSO_LINE.DASH
    o.name = name
    return o


def orbit(s, cx, cy, d, name, sats, color="2A3350", width=1.25, dash=True, pad=.5):
    """A ring plus satellites, grouped around (cx, cy) so a Spin animation makes them orbit.
    sats: list of (angle in degrees, kind, size) where kind is 'station' or a hex colour."""
    ring(s.shapes, cx, cy, d, color, width, dash, name.split("_spin")[0] + "_ring")   # ring stays still
    g = s.shapes.add_group_shape()
    box_ = g.shapes.add_shape(MSO_SHAPE.OVAL, Inches(cx - d / 2 - pad), Inches(cy - d / 2 - pad),
                              Inches(d + 2 * pad), Inches(d + 2 * pad))
    box_.fill.background(); box_.line.fill.background(); box_.name = "bounds"
    for ang, kind, size in sats:
        a = math.radians(ang)
        x, y = cx + d / 2 * math.cos(a), cy + d / 2 * math.sin(a)
        if kind == "station":
            p = g.shapes.add_picture(STATION, Inches(x - size / 2), Inches(y - size / 2), Inches(size), Inches(size))
            p.rotation = ang + 90
        else:
            o = g.shapes.add_shape(MSO_SHAPE.OVAL, Inches(x - size / 2), Inches(y - size / 2), Inches(size), Inches(size))
            o.fill.solid(); o.fill.fore_color.rgb = rgb(kind); no_line(o)
    g.name = name
    return g


def emblem(s, cx, cy, grp):
    """Dead Orbit emblem: dark planet with two rings that turn slowly in opposite directions."""
    orbit(s, cx, cy, 4.95, f"a{grp}_spin_ccw_45", [(150, CYAN, .09), (20, RED, .12)], "232B44", 1.0, True)
    orbit(s, cx, cy, 3.9, f"a{grp}_spin_cw_24", [(-60, "station", .58), (120, AMBER, .1)], "39456A", 1.5, False)
    fit_pic(s, PLANET, cx, cy, 3.75, 3.75, f"a{grp}_planet")


import math
# ---------------- 1 Title ----------------
s = new_slide(progress=False)
emblem(s, 10.65, 3.75, 1)
text(s, .8, 2.0, 7.5, 1.6, "Dead Orbit", 100, font=HEAD, name="a2_t")
text(s, .85, 3.7, 6.6, 1.0, "Design and implementation of a virtual reality\nsurvival horror game for Meta Quest 2 and 3", 22, MUTED, name="a3_t", spacing=1.1)
text(s, .85, 5.1, 6.6, .45, "Soulaimane Lbah", 22, TXT, HEAD, name="a4_n")
text(s, .85, 5.6, 6.6, .4, "Virtual reality project defense, 2026–2027", 16, DIM, name="a4_y")
notes(s, "Introduce yourself.\n"
         "One sentence: Dead Orbit is a VR survival horror game on a space station. You wake up alone, "
         "repair the station by hand, avoid a creature, and fly home.\n[30 seconds]")

# ---------------- 2 Outline ----------------
SECTION[0] = "Outline"
s = new_slide()
title(s, "Outline")
parts = [("Introduction", "Problem, objectives, related work"), ("Design", "Method, gameplay, comfort"),
         ("Implementation", "Tools, figures and architecture"), ("Evaluation", "Demo, results, limitations"),
         ("Conclusion", "Answer and future work")]
# the talk as an orbit: a planet rising on the right, five waypoints on its ring, a station passing through them
PCX, PCY, PR = 15.4, 3.95, 4.45
fit_pic(s, PLANET, PCX, PCY, 10.2, 10.2, "a1_planet")
orbit(s, PCX, PCY, 2 * PR, "a1_spin_ccw_40", [(180, "station", .6), (100, AMBER, .1), (250, CYAN, .08)],
      "55648C", 1.75, False, .4)
cols = [RED, CYAN, AMBER, CYAN, RED]
for i, (a, b) in enumerate(parts):
    y = 1.75 + i * 1.0
    g = i + 2
    wy = y + .3
    wx = PCX - math.sqrt(PR ** 2 - (wy - PCY) ** 2)
    ln = s.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(6.3), Inches(wy), Inches(wx - .2), Inches(wy))
    ln.line.color.rgb = rgb("46557A"); ln.line.width = Pt(1.5); ln.name = f"a{g}_ln"
    from pptx.enum.dml import MSO_LINE
    ln.line.dash_style = MSO_LINE.ROUND_DOT
    dot(s, wx, wy, .26, cols[i], f"a{g}_w")
    text(s, .8, y, .8, .8, str(i + 1), 34, AMBER, HEAD, name=f"a{g}_n")
    text(s, 1.55, y + .02, 5.0, .5, a, 28, TXT, HEAD, name=f"a{g}_a")
    text(s, 1.57, y + .5, 5.0, .4, b, 16, MUTED, name=f"a{g}_b")
notes(s, "Five parts, like five stops on an orbit. About 18 minutes, then questions.\n[20 seconds]")

# ---------------- 3 Problem ----------------
SECTION[0] = "Introduction"
s = new_slide(PROBLEM_BG)
for i, (w, c) in enumerate([("Scared.", RED), ("Not lost.", CYAN), ("Not sick.", AMBER)]):
    text(s, .8, 1.55 + i * 1.12, 7.0, 1.1, w, 70, c, HEAD, name=f"a{i+1}_m")
text(s, .85, 5.15, 6.4, .9, "VR horror that works even for people\nwho never play games.", 22, MUTED, name="a4_q", spacing=1.15)
notes(s, "The research question: how do you make VR horror tense, clear and comfortable, even for people who never play games?\n"
         "The motto: scared (tension), not lost (clarity), not sick (comfort).\n"
         "Context: a standalone headset now allows room-scale horror where you use your hands, without a PC. "
         "But new players get lost or feel sick in VR.\n"
         "Scenario: a station with no power and failing air. Something is on board. Repair it and return to Earth.\n[1 minute]")

# ---------------- 4 Objectives ----------------
s = new_slide()
title(s, "Objectives")
objs = [("O1", "Interaction", "At least four hands-on\ninteractions", RED),
        ("O2", "Learning", "Teach how a real\nstation works", CYAN),
        ("O3", "Audio", "Sound effects\ngenerated in code", AMBER),
        ("O4", "Platform", "Runs standalone on\nQuest 2 and 3", CYAN),
        ("O5", "Performance", "Aim for 72 frames\nper second", AMBER),
        ("O6", "Accessibility", "Playable by non-gamers,\nwithout nausea", RED)]
for i, (k, n, line, c) in enumerate(objs):
    x, y = .78 + (i % 3) * 4.02, 1.75 + (i // 3) * 2.6
    box(s, x, y, 3.75, 2.3, TILE, f"a{i+1}_tile", radius=.1)
    text(s, x + .35, y + .3, 1.0, .4, k, 17, c, HEAD, name=f"a{i+1}_k")
    text(s, x + .35, y + .68, 3.2, .55, n, 27, TXT, HEAD, name=f"a{i+1}_n")
    text(s, x + .35, y + 1.3, 3.2, .8, line, 16, MUTED, name=f"a{i+1}_l", spacing=1.1)
notes(s, "Six measurable objectives, grouped under three goals: tense (O1, O3), clear (O2, O6), "
         "comfortable and runnable (O4, O5, O6). They come back on the results slide.\n[1 minute]")

# ---------------- 5 Related work ----------------
s = new_slide()
title(s, "Related work")
lit = [("Slater, 2009 [3]", "Presence", RED, "People act for real when\nthe place feels real", "A believable station"),
       ("LaViola, 2000 [2]", "Cybersickness", CYAN, "Moving in VR without moving\nyour body causes nausea", "Comfort mode by default"),
       ("Fernandes and Feiner, 2016 [1]", "Field of view", AMBER, "Narrowing the view while\nmoving reduces discomfort", "Vignette while walking")]
for i, (cite, w, c, find, game) in enumerate(lit):
    x = .78 + i * 4.02
    g = i + 1
    text(s, x, 1.85, 3.75, .4, cite, 16, MUTED, name=f"a{g}_c")
    text(s, x, 2.3, 3.75, .8, w, 36, c, HEAD, name=f"a{g}_w")
    text(s, x, 3.2, 3.75, 1.0, find, 18, TXT, name=f"a{g}_f", spacing=1.15)
    box(s, x, 4.65, 3.75, 1.45, TILE, f"a{g}_b", radius=.14)
    text(s, x + .3, 4.85, 3.2, .4, "In Dead Orbit", 15, c, HEAD, name=f"a{g}_h")
    text(s, x + .3, 5.25, 3.2, .6, game, 20, TXT, HEAD, name=f"a{g}_g")
notes(s, "Slater (2009): place illusion and plausibility. If the place feels real and reacts to you, people respond "
         "as if it were real. That is why the station reacts: lights, sounds, a creature that watches you.\n"
         "LaViola (2000): cybersickness comes from a conflict between what the eyes see and what the body feels. "
         "So comfort mode is the default.\n"
         "Fernandes and Feiner (2016): subtly narrowing the field of view while moving reduces sickness. "
         "So the comfort mode adds a vignette while walking.\n[1 minute]")

# ---------------- Design ----------------
SECTION[0] = "Design"
s = new_slide()
title(s, "19 builds. Test, fix, repeat.")
X = lambda b: 1.0 + (b - 1) * .629      # x of build b
TY = 4.05
box(s, X(1), TY - .03, X(19) - X(1), .06, TRACK, "track_tl", radius=.5)
box(s, X(1), TY - .03, X(19) - X(1), .06, AMBER, "a1_wipe", radius=.5)
for b in range(1, 20):
    d = .42 if b == 19 else .28
    dot(s, X(b), TY, d, AMBER if b == 19 else TXT, f"a1_tl{b-1:02d}")
    text(s, X(b) - .4, TY + .32, .8, .35, str(b), 15, AMBER if b == 19 else MUTED, HEAD, PP_ALIGN.CENTER, f"a1_tl{b-1:02d}n")
phases = [(2, 4, "Look and\nsound", CYAN), (5, 8, "The\ncreature", RED), (9, 11, "Crew\nstories", AMBER),
          (12, 14, "New\nrooms", CYAN), (15, 16, "Comfort", RED), (17, 19, "Headset\nfixes", CYAN)]
for i, (a, b, lab, c) in enumerate(phases):
    g = i + 2
    box(s, X(a) - .14, 3.45, X(b) - X(a) + .28, .05, c, f"a{g}_br", radius=.5)
    cxp = (X(a) + X(b)) / 2
    text(s, cxp - 1.0, 2.35, 2.0, 1.0, lab, 22, TXT, HEAD, PP_ALIGN.CENTER, f"a{g}_l", spacing=1.0, anchor=MSO_ANCHOR.BOTTOM)
x = .78
for j, t in enumerate(["Implement", "Test", "Observe", "Fix"]):
    b_ = pill(s, x, 5.55, t, TILE, TXT, f"a8_p{j}", 18)
    x += b_.width / 914400
    if j < 3:
        text(s, x, 5.55, .45, 18 / 72 * 1.9, "›", 24, AMBER, HEAD, PP_ALIGN.CENTER, f"a8_s{j}", anchor=MSO_ANCHOR.MIDDLE)
        x += .45
text(s, x + .35, 5.6, 3.5, .5, "the loop behind every build", 18, MUTED, name="a8_t", anchor=MSO_ANCHOR.MIDDLE)
notes(s, "Every build followed the same loop: implement, test, observe, correct.\n"
         "Build 1 was the first prototype. Builds 2–4 textures, sound, first headset fixes. 5–8 creature, weapon, guide, ending. "
         "9–11 crew stories, less text, new consoles. 12–14 new rooms, cockpit, longer finale. "
         "15–16 comfort options and atmosphere. 17–19 fixes found by playing on the Quest 3.\n"
         "Testing: in the editor, with an automated playthrough, and on the headset, on Quest 3.\n[1 minute]")
for n in (5, 6, 7, 8, 9, 10, 11):
    reuse(n)

# ---------------- Implementation ----------------
SECTION[0] = "Implementation"
reuse(15)
s = new_slide()
title(s, "Implementation in numbers")
nums = [("46", "C# scripts", AMBER), ("6,900", "lines of code", CYAN), ("34", "sound effects", RED), ("19", "builds", TXT)]
for i, (n, lab, c) in enumerate(nums):
    x = .78 + i * 3.02
    text(s, x, 1.95, 2.9, 1.3, n, 58, c, HEAD, name=f"a{i+1}_n")
    text(s, x + .04, 3.25, 2.9, .5, lab, 21, MUTED, name=f"a{i+1}_l")
stack = ["Unity 6", "URP", "XR Interaction Toolkit 3.3.2", "OpenXR + Meta XR"]
x = .78
for j, t in enumerate(stack):
    b = pill(s, x, 4.75, t, TILE, TXT, f"a5_p{j}", 16)
    x += b.width / 914400 + .25
text(s, .8, 5.75, 11.5, .5, "Baked lighting, glowing materials and fixed foveated rendering [5] keep it light for a standalone headset.",
     17, MUTED, name="a6_t")
notes(s, "46 runtime C# scripts, about 6,900 lines. 34 sound effects synthesised in code (22 kHz mono). "
         "19 builds, each stamped with its version by the build menu.\n"
         "A standalone headset has a phone-class chip, so: baked lighting, no extra realtime lights, glowing materials "
         "instead, and fixed foveated rendering, which lowers resolution at the edges of the lenses.\n"
         "An autopilot plays the game from start to ending to test each build.\n[1 minute]")
s = new_slide()
title(s, "One shared brain: GameState", "Your hands write to it. Everything else reads it.")
cx, cy, rx, ry, ND, HD = 6.67, 4.55, 3.9, 2.0, 1.4, 1.8
nodes = [("Your hands", RED, "hand"), ("Guide", CYAN, "compass"), ("Lights", AMBER, "lightbulb"),
         ("Creature", RED, "eye"), ("Wrist screen", CYAN, "watch")]
pts = [(cx + rx * math.cos(math.radians(-90 + 72 * i)), cy + ry * math.sin(math.radians(-90 + 72 * i))) for i in range(5)]
for i, (x, y) in enumerate(pts):
    c = s.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(x), Inches(y), Inches(cx), Inches(cy))
    c.line.color.rgb = rgb("2E3852"); c.line.width = Pt(2); c.name = "a1_c%d" % i
orbit(s, cx, cy, 2.55, "a1_spin_cw_10", [(0, CYAN, .14), (180, RED, .1), (90, AMBER, .08)], "3A4560", 1.25, False, .3)
hub = dot(s, cx, cy, HD, AMBER, "a1_hub")
tf = hub.text_frame; tf.vertical_anchor = MSO_ANCHOR.MIDDLE
r = tf.paragraphs[0].add_run(); tf.paragraphs[0].alignment = PP_ALIGN.CENTER
tf.margin_left = tf.margin_right = 0; tf.word_wrap = False
r.text = "GameState"; r.font.name, r.font.size, r.font.color.rgb = HEAD, Pt(19), rgb("1A1405")
for i, ((x, y), (lab, col, ic)) in enumerate(zip(pts, nodes)):
    g = 2
    n = dot(s, x, y, ND, TILE, f"a{g}_n")
    n.line.color.rgb = rgb(col); n.line.width = Pt(2.5)
    fit_pic(s, os.path.join(GEN, f"ic_{ic}.png"), x, y - .2, .58, .58, f"a{g}_i")
    text(s, x - .7, y + .17, 1.4, .3, lab, 12.5, TXT, HEAD, PP_ALIGN.CENTER, f"a{g}_l")
# signal pulses: hands -> GameState (write), GameState -> the others (read)
for i, ((x, y), (lab, col, ic)) in enumerate(zip(pts, nodes)):
    L = math.hypot(cx - x, cy - y); ux, uy = (cx - x) / L, (cy - y) / L
    p0 = (x + ux * ND / 2, y + uy * ND / 2); p1 = (cx - ux * (HD / 2 + .02), cy - uy * (HD / 2 + .02))
    if i: p0, p1 = p1, p0
    dx, dy = (p1[0] - p0[0]) / 13.333, (p1[1] - p0[1]) / 7.5
    delay = 0 if i == 0 else .9 + .12 * i
    dot(s, p0[0], p0[1], .15, col, f"a3_flow_{dx:.4f}_{dy:.4f}_{delay:.2f}")
notes(s, "GameState is the single source of truth. Interactions (your hands) set flags in it; the guide, the lights (Mood), "
         "the creature (Stalker) and the wrist screen (WristHud) read them. The moving dots show that direction: "
         "your hands write, everything else reads. That is why a presenter skip or a reset keeps everything consistent.\n"
         "46 runtime C# scripts, about 6,900 lines. Unity 6 (6000.3), Universal Render Pipeline, "
         "XR Interaction Toolkit 3.3.2, OpenXR with Meta XR.\n[1 minute]")

# ---------------- Evaluation ----------------
SECTION[0] = "Evaluation"
s = new_slide()
title(s, "Gameplay demo", "55 seconds of real play on Meta Quest 3, with the game's own sound")
v = s.shapes.add_movie(os.path.join(M, "gameplay_montage.mp4"), Inches(2.37), Inches(1.98), Inches(8.6), Inches(4.84),
                       poster_frame_image=os.path.join(M, "montage_poster.jpg"), mime_type="video/mp4")
v.name = "video"
notes(s, "The clip starts by itself (55 seconds, with the game's own sound). Do not talk over it. "
         "This is my own run, recorded from the headset. It ends by inviting the audience to try the game: offer the headset.\nIf it does not play, open Presentation/media/gameplay_montage.mp4.\n[About 1 minute]")
s = new_slide()
title(s, "Results against the objectives")
rows = [("O1", "Interaction", "Grab, sockets, valve, crank, keypad, rivet gun", "Met", CYAN),
        ("O2", "Learning", "Panels that open on approach, two crew logs", "Met", CYAN),
        ("O3", "Audio", "34 effects synthesised in code", "Met", CYAN),
        ("O4", "Platform", "Build 18 played start to finish on Quest 3", "Met", CYAN),
        ("O5", "Performance", "Average 72 FPS on Quest 3 (target 72)", "Met", CYAN),
        ("O6", "Accessibility", "Comfort mode by default; no user study yet", "To evaluate", AMBER)]
for i, (k, n, ev, st, c) in enumerate(rows):
    y = 1.75 + i * .82
    g = i + 1
    if i: box(s, .78, y - .1, 11.77, .02, TRACK, f"a{g}_r", radius=0, shape=MSO_SHAPE.RECTANGLE)
    text(s, .8, y + .12, .7, .45, k, 18, AMBER, HEAD, name=f"a{g}_k")
    text(s, 1.55, y + .08, 2.6, .5, n, 21, TXT, HEAD, name=f"a{g}_n")
    text(s, 4.25, y + .12, 5.9, .5, ev, 17, MUTED, name=f"a{g}_e")
    pill(s, 10.45, y + .05, st, c, "0B1220", f"a{g}_s", 15, 2.1)
notes(s, "Be exact. O1 to O5 are met. Build 18 was played on a Quest 3 from the start to the splashdown.\n"
         "Frame rate on Quest 3: build 16 averaged 72.9 FPS; build 18 averaged 72.4 FPS while the screen was being "
         "recorded, with 7 of 602 one-second samples below 68. Quest 2 was not measured.\n"
         "O6 stays open: one tester felt nausea, so every game now starts in comfort mode. No structured study yet.\n[1 minute]")

s = new_slide()
title(s, "Problems solved and limitations")
text(s, .8, 1.85, 5.5, .7, "Solved", 36, CYAN, HEAD, name="a1_h")
for j, t in enumerate(["Hands could not turn the valve\nor crank, fixed in build 17", "Fuse box was behind the door it\npowers, fixed in build 18",
                       "Pink objects, fixed by swapping\nlight probes with the lightmaps"]):
    dot(s, .97, 2.98 + j * 1.15, .2, CYAN, f"a1_d{j}")
    text(s, 1.3, 2.75 + j * 1.15, 5.2, .9, t, 20, TXT, name=f"a1_t{j}", spacing=1.1)
text(s, 7.0, 1.85, 5.5, .7, "Limitations", 36, AMBER, HEAD, name="a2_h")
for j, t in enumerate(["One tester felt nausea;\ncomfort is now the default", "Frame rate not measured\non Quest 2",
                       "No structured study\nwith new players"]):
    dot(s, 7.17, 2.98 + j * 1.15, .2, AMBER, f"a2_d{j}")
    text(s, 7.5, 2.75 + j * 1.15, 5.0, .9, t, 20, TXT, name=f"a2_t{j}", spacing=1.1)
notes(s, "Tell one bug in detail, for example the pink objects: the light probes still held the red baked light after "
         "power returned, so the fix was to swap the probes together with the lightmaps.\n"
         "Then state the limits openly; a jury values that.\n[1 minute]")

# ---------------- Conclusion ----------------
SECTION[0] = "Conclusion"
s = new_slide()
title(s, "Conclusion")
ans = [("Tension", RED, "comes from gaze, sound and light"), ("Clarity", CYAN, "comes from icons, an arrow and a voice"),
       ("Comfort", AMBER, "comes from a gentle mode that is on from the start")]
for i, (w, c, rest) in enumerate(ans):
    y = 1.8 + i * .78
    text(s, .8, y, 2.6, .6, w, 30, c, HEAD, name=f"a{i+1}_w")
    text(s, 3.2, y + .06, 9.0, .6, rest, 26, TXT, name=f"a{i+1}_r")
text(s, .8, 4.45, 6, .5, "Future work", 22, MUTED, HEAD, name="a4_h")
x = .8
for j, t in enumerate(["Playtest with new players", "Measure discomfort (SSQ)", "Optimise on Quest 2"]):
    b = pill(s, x, 5.05, t, TILE, TXT, f"a5_p{j}", 16)
    x += b.width / 914400 + .3
notes(s, "Answer the research question: tension comes from gaze, sound and light; clarity from icons, the wrist screen "
         "and the guide; comfort from a gentle mode that is on from the start.\n"
         "Whether it really works for non-gamers still has to be measured: playtests where I watch where people get "
         "stuck, the Simulator Sickness Questionnaire (SSQ) for discomfort, and frame-rate profiling on Quest 2.\n[45 seconds]")

# references (visible)
s = new_slide()
title(s, "References")
refs = ("[1] Fernandes, A. S., & Feiner, S. K. (2016). Combating VR sickness through subtle dynamic field-of-view modification. IEEE 3DUI, 201–210.\n"
        "[2] LaViola, J. J. (2000). A discussion of cybersickness in virtual environments. ACM SIGCHI Bulletin, 32(1), 47–56.\n"
        "[3] Slater, M. (2009). Place illusion and plausibility can lead to realistic behaviour in immersive virtual environments. Phil. Trans. R. Soc. B, 364(1535), 3549–3557.\n"
        "[4] Unity Technologies. XR Interaction Toolkit 3.3 manual. docs.unity3d.com\n"
        "[5] Meta. Fixed foveated rendering for Unity. developers.meta.com/horizon\n"
        "[6] NASA Scientific Visualization Studio (2020). Deep Star Maps 2020. svs.gsfc.nasa.gov/4851\n"
        "[7] NASA Visible Earth. Blue Marble. visibleearth.nasa.gov")
text(s, .8, 1.7, 11.7, 5.0, refs, 16, MUTED, after=12, spacing=1.1, name="a1_r")
notes(s, "Do not read this slide aloud. Leave it up for a few seconds.\n[5 seconds]")

s = new_slide(progress=False)
emblem(s, 10.65, 3.75, 1)
text(s, .8, 2.3, 7.0, 1.5, "Thank you", 96, font=HEAD, name="a2_t")
text(s, .85, 3.95, 6.5, .8, "Questions?", 40, AMBER, HEAD, name="a3_q")
text(s, .85, 5.0, 6.5, .5, "The headset is ready if you want to try it.", 20, MUTED, name="a4_s")
GH_URL = "https://github.com/younglEe-346/Dead-Orbit"
ghb = box(s, .85, 5.85, 6.35, .95, TILE, "a5_gh_box", radius=.22)
gh = text(s, 1.15, 5.98, 5.9, .75, "Code and technical details on GitHub\ngithub.com/younglEe-346/Dead-Orbit",
          14, MUTED, name="a5_gh_txt", spacing=1.1)
p0, p1 = gh.text_frame.paragraphs
p1.runs[0].font.size, p1.runs[0].font.color.rgb, p1.runs[0].font.name = Pt(20), rgb(CYAN), HEAD
for shp in (ghb, gh): shp.click_action.hyperlink.address = GH_URL   # whole chip clickable in the slideshow
notes(s, "One sentence: a complete VR game from waking up to splashdown, designed so that someone who never played "
         "a game can finish it. Then offer the headset and take questions. Point to the GitHub link for anyone who "
         "wants the code, the README and the technical details.\n[30 seconds, then questions]")

# ---------------- footer: section, number, progress ----------------
content = [(s, sec) for s, sec in META if sec]
for k, (s, sec) in enumerate(content):
    num = prs.slides.index(s) + 1
    text(s, .78, 7.0, 2.0, .3, sec, 12, DIM, name="section")
    text(s, 11.95, 7.0, .6, .3, str(num), 12, DIM, align=PP_ALIGN.RIGHT, name="num")
    box(s, 2.6, 7.1, 9.1, .06, TRACK, "track")
    box(s, 2.6, 7.1, max(.2, 9.1 * (k + 1) / len(content)), .06, AMBER, "!!progress")

for s in prs.slides:
    clr = s._element.find(qn("p:clrMapOvr"))
    clr.addnext(etree.fromstring(TRANS))
prs.save(OUT)
print("saved", OUT, len(prs.slides), "slides")
