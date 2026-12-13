"""Dead Orbit defense, final version: native PowerPoint, few words, notes carry the detail.
Shapes named aN_* fade in by group (finish_final.ps1). '!!progress' morphs between slides."""
import os, random, copy
from PIL import Image, ImageDraw, ImageFilter
from lxml import etree
from pptx import Presentation
from pptx.util import Inches, Pt, Emu
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE, MSO_CONNECTOR
from pptx.oxml.ns import qn

ROOT = r"C:\Users\soula\VR_01"
P = os.path.join(ROOT, "Presentation")
M = os.path.join(P, "media")
REC = os.path.join(ROOT, "Recordings")
A = os.path.join(P, "build", "final", "assets")
GEN = os.path.join(P, "build", "final", "gen")
os.makedirs(GEN, exist_ok=True)
OUT = os.path.join(P, "build", "final", "DeadOrbit_raw.pptx")

BG = (6, 9, 17)
TXT, MUTED, DIM = "F3F5FA", "9AA3B8", "5F6880"
AMBER, CYAN, RED, TILE, TRACK = "FFC23D", "56D8F2", "FF6159", "131A2A", "1C2438"
HEAD, BODY = "DO Nunito Black", "DO Nunito"


def rgb(h): return RGBColor.from_string(h)


# ---------- generated backgrounds ----------
def base_bg(seed=3):
    W, H = 1920, 1080
    im = Image.new("RGB", (W, H), BG)
    glow = Image.new("RGB", (W, H), (0, 0, 0))
    d = ImageDraw.Draw(glow)
    d.ellipse((1150, -500, 2500, 700), fill=(18, 30, 62))
    d.ellipse((-600, 700, 700, 1600), fill=(40, 14, 22))
    glow = glow.filter(ImageFilter.GaussianBlur(220))
    from PIL import ImageChops
    im = ImageChops.add(im, Image.eval(glow, lambda v: int(v * .8)))
    d = ImageDraw.Draw(im)
    r = random.Random(seed)
    for _ in range(170):
        x, y, b = r.randrange(W), r.randrange(H), r.randrange(40, 120)
        s = 1 if r.random() < .85 else 2
        d.ellipse((x, y, x + s, y + s), fill=(b, b + 5, b + 15))
    return im


def cover(src, w, h, fx=.5, fy=.5):
    im = Image.open(src).convert("RGB")
    s = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    x, y = round((im.width - w) * fx), round((im.height - h) * fy)
    return im.crop((x, y, x + w, y + h))


def hero(src, out, frac=.55, fx=.5, fy=.5, dark=1.0):
    W, H = 1920, 1080
    bg = base_bg()
    w = round(W * frac)
    img = cover(src, w, H, fx, fy)
    if dark < 1: img = Image.eval(img, lambda v: int(v * dark))
    mask = Image.new("L", (w, H), 255)
    md = ImageDraw.Draw(mask)
    ramp = round(w * .55)
    for x in range(ramp):
        t = x / ramp
        md.line((x, 0, x, H), fill=int(255 * t * t * (3 - 2 * t)))
    bg.paste(img, (W - w, 0), mask)
    bg.save(os.path.join(GEN, out), quality=92)
    return os.path.join(GEN, out)


base_bg().save(os.path.join(GEN, "bg.jpg"), quality=92)
BGIMG = os.path.join(GEN, "bg.jpg")
TITLE_BG = hero(os.path.join(M, "p_title.jpg"), "title_bg.jpg", .52, .5, .35)
PROBLEM_BG = hero(os.path.join(M, "hatch.jpg"), "problem_bg.jpg", .78, .5, .5, .62)
THANKS_BG = hero(os.path.join(M, "p_earth.jpg"), "thanks_bg.jpg", .5, .5, .55)

# ---------- deck helpers ----------
prs = Presentation()
prs.slide_width, prs.slide_height = Inches(13.333), Inches(7.5)
BLANK = prs.slide_layouts[6]
SLIDES = []


def new_slide(bg=BGIMG, progress=True):
    s = prs.slides.add_slide(BLANK)
    p = s.shapes.add_picture(bg, 0, 0, prs.slide_width, prs.slide_height)
    p.name = "bg"
    SLIDES.append((s, progress))
    return s


def no_line(sh):
    sh.line.fill.background()
    sh.shadow.inherit = False


def text(s, x, y, w, h, t, size, color=TXT, font=BODY, align=PP_ALIGN.LEFT, name=None,
         spacing=1.0, anchor=MSO_ANCHOR.TOP, after=0):
    tb = s.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
    tf.vertical_anchor = anchor
    for i, line in enumerate(t.split("\n")):
        para = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        para.alignment = align
        para.line_spacing = spacing
        para.space_after = Pt(after)
        r = para.add_run()
        r.text = line
        r.font.name, r.font.size, r.font.color.rgb = font, Pt(size), rgb(color)
    if name: tb.name = name
    return tb


def title(s, t, sub=None):
    text(s, .75, .55, 11.8, .9, t, 40, font=HEAD)
    if sub: text(s, .78, 1.38, 11.5, .5, sub, 20, MUTED)


def round_geom(sh, adj):
    g = sh._element.spPr.find(qn("a:prstGeom"))
    g.set("prst", "roundRect")
    av = g.find(qn("a:avLst"))
    if av is None:
        av = etree.SubElement(g, qn("a:avLst"))
    for c in list(av): av.remove(c)
    gd = etree.SubElement(av, qn("a:gd"))
    gd.set("name", "adj"); gd.set("fmla", f"val {adj}")


def pic(s, path, x, y, w, h, name, radius=7000, fx=.5, fy=.5):
    im = Image.open(path)
    p = s.shapes.add_picture(path, Inches(x), Inches(y), Inches(w), Inches(h))
    tr, ir = w / h, im.width / im.height
    if ir > tr:
        e = 1 - tr / ir; p.crop_left, p.crop_right = e * fx, e * (1 - fx)
    else:
        e = 1 - ir / tr; p.crop_top, p.crop_bottom = e * fy, e * (1 - fy)
    if radius: round_geom(p, radius)
    p.name = name
    return p


def fit_pic(s, path, cx, cy, maxw, maxh, name):
    im = Image.open(path)
    sc = min(maxw / im.width, maxh / im.height)
    w, h = im.width * sc, im.height * sc
    p = s.shapes.add_picture(path, Inches(cx - w / 2), Inches(cy - h / 2), Inches(w), Inches(h))
    p.name = name
    return p


def box(s, x, y, w, h, fill, name, radius=.5, shape=MSO_SHAPE.ROUNDED_RECTANGLE):
    sh = s.shapes.add_shape(shape, Inches(x), Inches(y), Inches(w), Inches(h))
    if shape == MSO_SHAPE.ROUNDED_RECTANGLE: sh.adjustments[0] = radius
    sh.fill.solid(); sh.fill.fore_color.rgb = rgb(fill)
    no_line(sh)
    sh.name = name
    return sh


def pill(s, x, y, t, fill, fg, name, size=16, w=None):
    w = w or (len(t) * size * .0078 + .55)
    b = box(s, x, y, w, size / 72 * 1.9, fill, name)
    tf = b.text_frame
    tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
    tf.vertical_anchor = MSO_ANCHOR.MIDDLE
    r = tf.paragraphs[0].add_run(); tf.paragraphs[0].alignment = PP_ALIGN.CENTER
    r.text = t; r.font.name, r.font.size, r.font.color.rgb = HEAD, Pt(size), rgb(fg)
    return b


def dot(s, cx, cy, d, color, name):
    return box(s, cx - d / 2, cy - d / 2, d, d, color, name, shape=MSO_SHAPE.OVAL)


def notes(s, t):
    s.notes_slide.notes_text_frame.text = t


# ================= slides =================
# 1 Title
s = new_slide(TITLE_BG, progress=False)
text(s, .8, 2.35, 7.5, 1.6, "Dead Orbit", 100, font=HEAD, name="a1_t")
text(s, .85, 4.05, 6.6, 1.0, "A virtual reality survival horror game\nfor Meta Quest 2 and 3", 24, MUTED, name="a2_t", spacing=1.1)
text(s, .85, 5.55, 6.6, .4, "Virtual reality project defense, 2026–2027", 16, DIM, name="a3_t")
notes(s, "Introduce yourself and your supervisor (add both names to this slide).\n"
         "One sentence: Dead Orbit is a VR survival horror game on a space station. You wake up alone, "
         "repair the station by hand, avoid a creature, and fly home.\n[30 seconds]")

# 2 Problem
s = new_slide(PROBLEM_BG)
text(s, .8, 2.0, 6.9, 3.6, "How do you make VR horror tense, clear and comfortable, even for people who never play games?",
     42, font=HEAD, name="a1_q", spacing=1.08)
notes(s, "Context: a standalone headset now allows room-scale horror where you use your hands, without a PC.\n"
         "Problem: horror needs tension, but new players get lost or feel sick in VR.\n"
         "Scenario: a station with no power and failing air. Something is on board. Repair it and return to Earth.\n[1 minute]")

# 3 Goals
s = new_slide()
title(s, "Three goals")
goals = [("Tense", RED, "A creature you can't\ntake your eyes off"),
         ("Clear", CYAN, "Icons and a voice,\nnot walls of text"),
         ("Comfortable", AMBER, "No nausea. You choose\nhow you move")]
for i, (w, c, line) in enumerate(goals):
    x = .78 + i * 4.1
    dot(s, x + .22, 3.05, .44, c, f"a{i+1}_d")
    text(s, x, 3.6, 3.8, .9, w, 44, c, HEAD, name=f"a{i+1}_w")
    text(s, x, 4.6, 3.8, 1.2, line, 21, MUTED, name=f"a{i+1}_l", spacing=1.15)
notes(s, "The six written objectives behind these three goals:\n"
         "O1 at least four distinct hand interactions. O2 learning panels on how a station works. "
         "O3 sound generated in code. O4 runs standalone on Quest 2 and 3. O5 target 72 frames per second. "
         "O6 playable and comfortable for non-gamers.\n"
         "Literature: Slater (2009) presence; LaViola (2000) cybersickness; Fernandes and Feiner (2016) "
         "narrowing the field of view while moving reduces discomfort.\n[1 minute]")

# 4 Method
s = new_slide()
title(s, "16 builds. Test, fix, repeat.")
xs = [1.55 + i * 2.55 for i in range(5)]
ln = s.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(xs[0]), Inches(4.3), Inches(xs[-1]), Inches(4.3))
ln.line.color.rgb = rgb(TRACK); ln.line.width = Pt(3); ln.name = "a1_line"
steps = [("2–4", "Look and\nsound"), ("5–8", "The\ncreature"), ("9–11", "Crew\nstories"),
         ("12–14", "New\nrooms"), ("15–16", "Comfort")]
for i, (b, lab) in enumerate(steps):
    g = i + 2
    text(s, xs[i] - 1.2, 3.35, 2.4, .5, "Builds " + b, 17, AMBER, HEAD, PP_ALIGN.CENTER, f"a{g}_b")
    dot(s, xs[i], 4.3, .5, AMBER if i == 4 else TXT, f"a{g}_d")
    text(s, xs[i] - 1.2, 4.85, 2.4, 1.2, lab, 26, TXT, HEAD, PP_ALIGN.CENTER, f"a{g}_l", spacing=1.0)
notes(s, "Every build followed the same loop: implement, test, observe, correct.\n"
         "Builds 2–4 textures, sound, first headset fixes. 5–8 creature, weapon, guide, ending. "
         "9–11 crew stories, less text, new consoles. 12–14 new rooms, cockpit, longer finale. "
         "15–16 comfort options and atmosphere.\n"
         "Testing: in the editor, with an automated playthrough, and on the headset for earlier builds.\n[1 minute]")

# 5 Game loop
s = new_slide()
title(s, "Wake up. Fix it. Go home.")
loop = [("cells.jpg", "Restore power", "and the air supply", .5, .5),
        ("p_near.jpg", "Survive", "the thing on board", .5, .45),
        ("home.jpg", "Fly home", "launch and splash down", .5, .5)]
for i, (f, a, b, fx, fy) in enumerate(loop):
    x = .78 + i * 4.0
    pic(s, os.path.join(M, f), x, 1.85, 3.7, 3.0, f"a{i+1}_p", fx=fx, fy=fy)
    text(s, x, 5.1, 3.7, .6, a, 26, TXT, HEAD, name=f"a{i+1}_a")
    text(s, x, 5.65, 3.7, .5, b, 18, MUTED, name=f"a{i+1}_b")
notes(s, "Fifteen objectives in order (Guide.cs): flashlight, hatch, power cells, close the leak, medkit, "
         "air filter, read the code, weapon locker, rivet gun, fuse box, robotics hatch, clamps, shutters, "
         "mission control, launch.\n"
         "The guide works out your step from the game state, so a reset or a skip never leaves it out of sync. "
         "A voice, an arrow and a marker point to the next step.\n[1 minute]")

# 6 Hands
s = new_slide()
title(s, "Everything is done by hand")
hands = [("cells.jpg", "Insert", "power cells"), ("valve.jpg", "Turn", "the leak valve"),
         ("crank.jpg", "Crank", "the antenna"), ("code.jpg", "Type", "the locker code")]
for i, (f, a, b) in enumerate(hands):
    x = .78 + i * 3.0
    pic(s, os.path.join(M, f), x, 1.85, 2.75, 3.2, f"a{i+1}_p")
    text(s, x, 5.3, 2.75, .6, a, 28, AMBER, HEAD, name=f"a{i+1}_a")
    text(s, x, 5.85, 2.75, .5, b, 18, MUTED, name=f"a{i+1}_b")
notes(s, "Four interactions to name clearly: insert the power cells, turn the leak valve, crank the antenna, "
         "type the locker code.\nOthers: grab and flashlight, hatch handles, fuses, robot arm buttons, rivet gun, launch lever.\n"
         "Built with XR Interaction Toolkit: grab, socket and simple interactables.\n[1 minute]")

# 7 Creature
s = new_slide()
title(s, "It only moves when you look away")
cr = [("p_far.jpg", "Unseen", TXT, "It creeps closer"), ("p_near.jpg", "Seen", CYAN, "It freezes"),
      ("p_close.jpg", "Lit up", AMBER, "It backs off")]
for i, (f, a, c, b) in enumerate(cr):
    x = .78 + i * 4.0
    pic(s, os.path.join(M, f), x, 1.7, 3.7, 3.95, f"a{i+1}_p", fy=.4)
    text(s, x, 5.85, 3.7, .6, a, 26, c, HEAD, name=f"a{i+1}_a")
    text(s, x, 6.38, 3.7, .5, b, 18, MUTED, name=f"a{i+1}_b")
notes(s, "The key design idea. It wakes after the power comes back and hops between waypoints towards you, "
         "only while unseen. When you look at it, it freezes and a sharp sound plays.\n"
         "Keep the flashlight on it for 3 seconds, or hit it with 3 rivets, and it leaves for a while. "
         "It never enters the capsule, so there is one safe place.\n"
         "Code: Stalker.cs, a small state machine: Dormant, Hidden, Hunting.\n[1 minute]")

# 8 Feedback
s = new_slide()
title(s, "Players said: too much text")
pic(s, os.path.join(REC, "v8_stalker_corridor.png"), .78, 1.8, 5.75, 3.4, "a1_p")
pill(s, .78, 5.45, "Before", RED, "1A0706", "a1_k", 16, 1.35)
text(s, 2.35, 5.47, 4.2, .5, "Sentences floating in your face", 19, MUTED, name="a1_t")
pic(s, os.path.join(M, "walk.jpg"), 6.8, 1.8, 5.75, 3.4, "a2_p")
pill(s, 6.8, 5.45, "After", CYAN, "04212A", "a2_k", 16, 1.35)
text(s, 8.37, 5.47, 4.2, .5, "Pictures, icons, an arrow, a voice", 19, MUTED, name="a2_t")
notes(s, "The most important lesson of the project. Classmates and the teacher said: too much text, "
         "and people who do not play games were lost.\n"
         "I replaced floating text with one-word signs and icons, a wrist screen, a wrist map and wall maps, "
         "an arrow, a voice and a picture tutorial for the controllers.\n[1 minute]")

# 9 Comfort
s = new_slide()
title(s, "You choose how it feels")
text(s, .8, 2.1, 5.2, .7, "Comfort", 40, CYAN, HEAD, name="a1_h")
text(s, .82, 2.85, 5.2, 1.0, "Snap turning\nSoft vignette while walking", 21, MUTED, name="a1_t", spacing=1.2)
text(s, .8, 4.2, 5.2, .7, "Immersive", 40, AMBER, HEAD, name="a2_h")
text(s, .82, 4.95, 5.2, 1.0, "Smooth turning\nFull light effects", 21, MUTED, name="a2_t", spacing=1.2)
pic(s, os.path.join(REC, "v15_start.png"), 6.4, 1.7, 6.15, 4.75, "a3_p")
notes(s, "VR can cause nausea, so the game asks first, with two picture cards. Comfort is the default: "
         "30 degree snap turn, vignette while walking, calmer lights.\n"
         "The mode can be changed in the pause menu. Also: reset height, bring my things, dropped items float back. "
         "Hidden presenter controls make sure a demo never gets stuck.\n[45 seconds]")

# 10 Sound and light
s = new_slide()
title(s, "Sound and light guide you")
text(s, .72, 1.5, 3.0, 1.9, "34", 120, AMBER, HEAD, name="a1_n")
text(s, 3.55, 2.0, 8.8, .6, "sound effects, all generated by code", 28, TXT, HEAD, name="a1_t")
text(s, 3.57, 2.7, 8.8, .5, "Every room has its own light", 20, MUTED, name="a1_s")
pic(s, os.path.join(M, "modern", "lights.jpg"), .78, 3.85, 11.77, 2.9, "a2_p", radius=5000)
notes(s, "All 34 sound effects are synthesised when the game starts (DeadOrbitAudio.cs, AudioClip.Create, "
         "22 kHz mono), so there are no sound effect files. Some are spatial, so you hear where the creature is.\n"
         "Voice lines are separate audio files made with the Windows text to speech voice and a radio filter.\n"
         "Light: baked lightmaps swapped at run time between emergency red, restored and blackout. "
         "Pictures: medical bay, life support, power room.\n[1 minute]")

# 11 Learning
s = new_slide()
title(s, "Learn while you play")
lrn = [(os.path.join(REC, "p2_panel_open.png"), "Station facts", "They open when you walk up"),
       (os.path.join(M, "crew.jpg"), "Crew radio logs", "Two lost crew tell their story")]
for i, (f, a, b) in enumerate(lrn):
    x = .78 + i * 6.02
    pic(s, f, x, 1.8, 5.75, 3.55, f"a{i+1}_p")
    text(s, x, 5.6, 5.75, .6, a, 28, TXT, HEAD, name=f"a{i+1}_a")
    text(s, x, 6.15, 5.75, .5, b, 19, MUTED, name=f"a{i+1}_b")
notes(s, "Information panels explain how a real station works: airlock pressure, orbit, sleeping in microgravity. "
         "They stay hidden until you walk up, so the view is not full of text.\n"
         "Two dead crew members leave radio logs that tell what happened. Look at them or a tablet and the log plays.\n[45 seconds]")

# 12 Architecture
s = new_slide()
title(s, "One shared brain: GameState", "Every action is written here. Everything else reads it.")
import math
cx, cy, rx, ry = 6.67, 4.5, 3.6, 1.95
nodes = [("Your\nhands", RED), ("Guide", CYAN), ("Lights", AMBER), ("Creature", RED), ("Wrist\nscreen", CYAN)]
pts = []
for i in range(5):
    a = math.radians(-90 + 72 * i)
    pts.append((cx + rx * math.cos(a), cy + ry * math.sin(a)))
for i, (x, y) in enumerate(pts):
    c = s.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(x), Inches(y), Inches(cx), Inches(cy))
    c.line.color.rgb = rgb("3A4560"); c.line.width = Pt(2.5); c.name = "a1_c%d" % i
hub = dot(s, cx, cy, 2.1, AMBER, "a1_hub")
tf = hub.text_frame; tf.vertical_anchor = MSO_ANCHOR.MIDDLE
r = tf.paragraphs[0].add_run(); tf.paragraphs[0].alignment = PP_ALIGN.CENTER
tf.margin_left = tf.margin_right = 0; tf.word_wrap = False; r.text = "GameState"; r.font.name, r.font.size, r.font.color.rgb = HEAD, Pt(20), rgb("1A1405")
for i, ((x, y), (lab, col)) in enumerate(zip(pts, nodes)):
    n = dot(s, x, y, 1.45, TILE, f"a{i+2}_n")
    n.line.color.rgb = rgb(col); n.line.width = Pt(3)
    tf = n.text_frame; tf.vertical_anchor = MSO_ANCHOR.MIDDLE
    tf.margin_left = tf.margin_right = 0
    for j, part in enumerate(lab.split("\n")):
        para = tf.paragraphs[0] if j == 0 else tf.add_paragraph()
        para.alignment = PP_ALIGN.CENTER
        rr = para.add_run(); rr.text = part
        rr.font.name, rr.font.size, rr.font.color.rgb = HEAD, Pt(16), rgb(TXT)
notes(s, "GameState is the single source of truth. Interactions set flags in it; the guide, the lights (Mood), "
         "the creature (Stalker) and the wrist screen (WristHud) read them. That is why a presenter skip or a reset "
         "keeps everything consistent.\n"
         "46 runtime C# scripts, about 6,900 lines. Unity 6 (6000.3), Universal Render Pipeline, "
         "XR Interaction Toolkit 3.3.2, OpenXR with Meta XR.\n[1 minute]")

# 13 Demo
s = new_slide(progress=False)
v = s.shapes.add_movie(os.path.join(M, "highlight.mp4"), Inches(1.17), Inches(.66), Inches(11.0), Inches(6.19),
                       poster_frame_image=os.path.join(M, "poster.jpg"), mime_type="video/mp4")
v.name = "video"
notes(s, "The clip starts by itself (43 seconds, with the game's own sound). Do not talk over it. "
         "It was captured in the game on the PC.\nIf it does not play, open Presentation/media/highlight.mp4.\n[About 1 minute]")

# 14 Results
s = new_slide()
title(s, "Where it stands")
text(s, .8, 1.85, 5.5, .7, "Done", 36, CYAN, HEAD, name="a1_h")
for j, t in enumerate(["Hands-on interactions", "Learning inside the game", "Sound made in code", "Comfort options"]):
    dot(s, .97, 2.95 + j * .72, .2, CYAN, f"a1_d{j}")
    text(s, 1.3, 2.75 + j * .72, 5.0, .5, t, 23, TXT, name=f"a1_t{j}")
text(s, 7.0, 1.85, 5.5, .7, "Next", 36, AMBER, HEAD, name="a2_h")
for j, t in enumerate(["Test build 16 on Quest", "Measure the frame rate", "Test with new players"]):
    dot(s, 7.17, 2.95 + j * .72, .2, AMBER, f"a2_d{j}")
    text(s, 7.5, 2.75 + j * .72, 5.0, .5, t, 23, TXT, name=f"a2_t{j}")
text(s, .8, 6.3, 11.5, .45, "Last measurement: build 4 held 72 FPS most of the time on Quest 2.", 17, DIM, name="a3_f")
notes(s, "Be exact. O1 interaction, O2 learning, O3 audio: met. The automated playthrough of build 16 ran in the "
         "editor with no console errors, but build 16 has not been tested on a headset yet.\n"
         "O4 platform: earlier builds ran on Quest. O5 performance: only build 4 was measured. "
         "O6 accessibility: changes made after feedback, no structured user study yet.\n"
         "Problems solved: teleport error (build 3, fixed in 4), missing script on a power cell and the air filter "
         "(fixed in 7), pink objects fixed by swapping light probes with the lightmaps.\n"
         "Update this slide after the headset test.\n[1 minute 15]")

# 15 Tools
s = new_slide()
title(s, "Built with")
tools = [("unity.png", M, "Unity 6", "Game engine"), ("meta_symbol.png", A, "Meta XR", "Quest headsets"),
         ("blender.png", M, "Blender", "Station models"), ("hyper3d_white.png", A, "Hyper3D", "AI 3D models"),
         ("nasa.png", A, "NASA", "Earth and stars"), ("microsoft.png", A, "Windows voices", "Radio voice lines"),
         ("claude.png", M, "Claude Code", "Coding help")]
for i, (f, base, name, sub) in enumerate(tools):
    row, col = (0, i) if i < 4 else (1, i - 4)
    x = .83 + col * 3.0 + (1.5 if row else 0)
    y = 1.75 + row * 2.6
    g = i + 1
    box(s, x, y, 2.7, 2.35, TILE, f"a{g}_tile", radius=.12)
    path = os.path.join(base, "icons", f) if base == M else os.path.join(base, f)
    fit_pic(s, path, x + 1.35, y + .8, 1.25 if f == "meta_symbol.png" else 1.0, 1.0, f"a{g}_logo")
    text(s, x, y + 1.5, 2.7, .45, name, 20, TXT, HEAD, PP_ALIGN.CENTER, f"a{g}_n")
    text(s, x, y + 1.9, 2.7, .35, sub, 14, MUTED, align=PP_ALIGN.CENTER, name=f"a{g}_s")
notes(s, "Say honestly what you made and what you used. Unity 6 with OpenXR and Meta XR; Blender for station models; "
         "Hyper3D for AI-generated 3D models including the creature; NASA imagery for Earth and the star map; "
         "Windows text to speech for the radio voices; Claude Code as an AI coding assistant.\n"
         "If asked about AI: explain which parts you directed, tested and decided, and show you can explain the code.\n[30 seconds]")

# 16 Thanks
s = new_slide(THANKS_BG, progress=False)
text(s, .8, 2.3, 7.0, 1.5, "Thank you", 96, font=HEAD, name="a1_t")
text(s, .85, 3.95, 6.5, .8, "Questions?", 40, AMBER, HEAD, name="a2_q")
text(s, .85, 5.0, 6.5, .5, "The headset is ready if you want to try it.", 20, MUTED, name="a3_s")
notes(s, "One sentence: a complete VR game from waking up to splashdown, designed so that someone who never played "
         "a game can finish it. Then offer the headset and take questions.\n[30 seconds, then questions]")

# 17 References (hidden backup)
s = new_slide(progress=False)
title(s, "References")
refs = ("1. Fernandes, A. S., & Feiner, S. K. (2016). Combating VR sickness through subtle dynamic field-of-view modification. IEEE 3DUI, 201–210.\n"
        "2. LaViola, J. J. (2000). A discussion of cybersickness in virtual environments. ACM SIGCHI Bulletin, 32(1), 47–56.\n"
        "3. Slater, M. (2009). Place illusion and plausibility can lead to realistic behaviour in immersive virtual environments. Phil. Trans. R. Soc. B, 364(1535), 3549–3557.\n"
        "4. Unity Technologies. XR Interaction Toolkit 3.3 manual. docs.unity3d.com\n"
        "5. Meta. Fixed foveated rendering for Unity. developers.meta.com/horizon\n"
        "6. NASA Scientific Visualization Studio (2020). Deep Star Maps 2020. svs.gsfc.nasa.gov/4851\n"
        "7. NASA Visible Earth. Blue Marble. visibleearth.nasa.gov")
text(s, .8, 1.7, 11.7, 5.2, refs, 15, MUTED, after=10, spacing=1.1)
s._element.set("show", "0")
notes(s, "Hidden backup slide: shown only if the jury asks for sources.")

# ---------- progress bar + transitions ----------
content = [i for i, (_, p) in enumerate(SLIDES) if p]
for k, i in enumerate(content):
    s = SLIDES[i][0]
    box(s, .78, 7.08, 11.77, .07, TRACK, "track")
    box(s, .78, 7.08, max(.25, 11.77 * (k + 1) / len(content)), .07, AMBER, "!!progress")

TRANS = ('<mc:AlternateContent xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006" '
         'xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main" '
         'xmlns:p14="http://schemas.microsoft.com/office/powerpoint/2010/main" '
         'xmlns:p159="http://schemas.microsoft.com/office/powerpoint/2015/09/main">'
         '<mc:Choice Requires="p159"><p:transition spd="slow" p14:dur="1100"><p159:morph option="byObject"/></p:transition></mc:Choice>'
         '<mc:Fallback><p:transition spd="slow"><p:fade/></p:transition></mc:Fallback></mc:AlternateContent>')
for s, _ in SLIDES:
    el = s._element
    clr = el.find(qn("p:clrMapOvr"))
    clr.addnext(etree.fromstring(TRANS))

prs.save(OUT)
print("saved", OUT, len(prs.slides), "slides")
