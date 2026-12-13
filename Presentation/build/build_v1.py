"""Builds DeadOrbit_Defense.pptx. Shapes named a<N>_* get entrance animation group N (see finish.ps1)."""
import os
from PIL import Image
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR

ROOT = r"C:\Users\soula\VR_01"
P = os.path.join(ROOT, "Presentation")
M = os.path.join(P, "media")
REC = os.path.join(ROOT, "Recordings")

rgb = RGBColor.from_string
BG, PANEL, INK, MUTED = rgb("080A10"), rgb("141926"), rgb("F2F4F8"), rgb("A3ADBF")
RED, CYAN, AMBER = rgb("FF5A47"), rgb("5FD4FF"), rgb("FFC043")
HEAD, BODY = "Bahnschrift", "Segoe UI"

prs = Presentation()
prs.slide_width, prs.slide_height = Inches(13.333), Inches(7.5)
TOTAL = 14


def box(s, x, y, w, h, fill=PANEL, name="bg", shape=MSO_SHAPE.RECTANGLE, line=None):
    b = s.shapes.add_shape(shape, Inches(x), Inches(y), Inches(w), Inches(h))
    b.name = name
    b.fill.solid()
    b.fill.fore_color.rgb = fill
    if line is None:
        b.line.fill.background()
    else:
        b.line.color.rgb = line
        b.line.width = Pt(1.5)
    b.shadow.inherit = False
    return b


def text(s, x, y, w, h, value, size=18, color=INK, font=BODY, bold=False, align=PP_ALIGN.LEFT,
         name="t", anchor=MSO_ANCHOR.TOP):
    t = s.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    t.name = name
    tf = t.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = anchor
    for side in ("margin_left", "margin_right", "margin_top", "margin_bottom"):
        setattr(tf, side, 0)
    for i, line in enumerate(value.split("\n")):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = align
        r = p.add_run()
        r.text = line
        f = r.font
        f.size, f.name, f.bold, f.color.rgb = Pt(size), font, bold, color
    return t


def pic(s, path, x, y, w, h=None, name="img"):
    """Picture cropped to fill the box."""
    p = s.shapes.add_picture(path, Inches(x), Inches(y))
    iw, ih = Image.open(path).size
    if h is None:
        h = w * ih / iw
    src, dst = iw / ih, w / h
    if src > dst:
        p.crop_left = p.crop_right = (1 - dst / src) / 2
    elif src < dst:
        p.crop_top = p.crop_bottom = (1 - src / dst) / 2
    p.left, p.top, p.width, p.height = Inches(x), Inches(y), Inches(w), Inches(h)
    p.name = name
    return p


def slide(title=None, notes="", chapter="", tw=12.1):
    s = prs.slides.add_slide(prs.slide_layouts[5])   # "Title Only", so titles show in outline view
    s.background.fill.solid()
    s.background.fill.fore_color.rgb = BG
    n = len(prs.slides)
    t = s.shapes.title
    if title is None:
        t._element.getparent().remove(t._element)
    else:
        accent = RED if n <= 7 else CYAN   # red station, then power restored
        text(s, 0.6, 0.42, 6, 0.3, chapter, 13, accent, HEAD, name="chapter")
        t.left, t.top, t.width, t.height = Inches(0.6), Inches(0.78), Inches(tw), Inches(0.75)
        tf = t.text_frame
        tf.word_wrap = True
        tf.vertical_anchor = MSO_ANCHOR.TOP
        for side in ("margin_left", "margin_right", "margin_top", "margin_bottom"):
            setattr(tf, side, 0)
        tf.text = title
        p = tf.paragraphs[0]
        p.alignment = PP_ALIGN.LEFT
        f = p.runs[0].font
        f.size, f.name, f.color.rgb, f.bold = Pt(32), HEAD, INK, False
        for i in range(TOTAL):   # mission progress
            on = i < n
            box(s, 10.02 + i * 0.195, 0.47, 0.13, 0.13, accent if on else PANEL, "progress")
    s.notes_slide.notes_text_frame.text = notes
    return s


def card(s, x, y, w, h, head, body, group, color=CYAN, hs=19, bs=15):
    box(s, x, y, w, h, PANEL, f"a{group}_card")
    text(s, x + 0.22, y + 0.17, w - 0.44, 0.35, head, hs, color, HEAD, name=f"a{group}_h")
    text(s, x + 0.22, y + 0.17 + hs / 48, w - 0.44, h - 0.3 - hs / 48, body, bs, INK, name=f"a{group}_b")


# 1 ----------------------------------------------------------------- title
s = slide(notes="Good morning. My project is Dead Orbit, a VR survival horror game set on a space station, "
                "built in Unity for Meta Quest 2 and 3. I will show the game, explain how you play it, "
                "how I changed it after feedback, and how it is built.\n\n[About 30 seconds]")
pic(s, M + r"\p_title.jpg", 7.733, 0, 5.6, 7.5, "a3_hero")
text(s, 0.8, 1.55, 6.6, 0.35, "PROJECT DEFENSE  /  VIRTUAL REALITY", 14, RED, HEAD, name="a1_k")
text(s, 0.8, 2.05, 6.8, 2.4, "DEAD\nORBIT", 88, INK, HEAD, True, name="a1_title")
text(s, 0.8, 5.2, 6.0, 0.9, "A survival horror game aboard a dying space station, for Meta Quest 2 and 3",
     20, MUTED, name="a2_sub")
text(s, 0.8, 6.4, 6.0, 0.4, "Soulaimane", 18, INK, HEAD, name="a2_name")

# 2 ----------------------------------------------------------------- video
s = slide("Forty seconds aboard the station",
          "Let the clip play; do not talk over it. It has the game's own sound.\n"
          "It is captured in the game on the PC. If the video does not start, click it.\n\n[About 1 minute]",
          "GAMEPLAY")
v = s.shapes.add_movie(M + r"\highlight.mp4", Inches(2.01), Inches(1.65), Inches(9.31), Inches(5.24),
                       poster_frame_image=M + r"\poster.jpg", mime_type="video/mp4")
v.name = "video"

# 3 ----------------------------------------------------------------- premise
s = slide("You wake up and the station is dead",
          "The premise: you are in a docked capsule. The station has no power, the air is going bad, "
          "and something is on board with you. The goal is simple: repair enough to get home.\n\n[45 seconds]",
          "THE PREMISE", tw=7.4)
pic(s, M + r"\p_corridor.jpg", 8.733, 0, 4.6, 7.5, "a1_img")
for i, (h, b, c) in enumerate([
        ("No power", "Red emergency light only. Your flashlight runs on a battery.", RED),
        ("Bad air", "CO₂ rises while life support is off. Frost creeps into your view.", AMBER),
        ("Not alone", "Something moves through the station when you are not watching it.", RED),
        ("Get home", "Repair the station, seal the capsule, undock and ride down to Earth.", CYAN)]):
    card(s, 0.6, 1.85 + i * 1.3, 7.4, 1.12, h, b, i + 2, c)
# the progress squares must stay visible over the picture
for shp in [x for x in s.shapes if x.name == "progress"]:
    shp.left -= Inches(4.7)

# 4 ----------------------------------------------------------------- route
s = slide("Fifteen objectives lead from waking up to launch",
          "This is the order of the game as it is written in Guide.cs. The guide works out your current step "
          "from the game state, so a reset or a skip never leaves it out of sync. A voice, an arrow and a "
          "marker point to the next step.\n\n[1 minute]", "THE ROUTE")
rows = [("GET MOVING", RED, ["Flashlight", "Hatch", "Power cells"]),
        ("STAY ALIVE", AMBER, ["Close the leak", "Medkit", "Air filter"]),
        ("ARM YOURSELF", AMBER, ["Read the code", "Weapon locker", "Rivet gun"]),
        ("OPEN THE WAY", CYAN, ["Fuse box", "Robotics hatch", "Shutters"]),
        ("GO HOME", CYAN, ["Mission control", "Launch"])]
# order inside "open the way" follows the enum: fuses, robot arm (clamps), shutters
rows[3] = ("OPEN THE WAY", CYAN, ["Fuse box", "Robotics hatch", "Clamps", "Shutters"])
n = 0
for r, (label, c, steps) in enumerate(rows):
    y = 1.85 + r * 1.07
    text(s, 0.6, y, 2.2, 0.75, label, 17, c, HEAD, name=f"a{r+1}_l", anchor=MSO_ANCHOR.MIDDLE)
    for k, step in enumerate(steps):
        n += 1
        x = 2.9 + k * 2.48
        box(s, x, y, 2.3, 0.75, PANEL, f"a{r+1}_s")
        dot = box(s, x + 0.14, y + 0.17, 0.41, 0.41, c, f"a{r+1}_d", MSO_SHAPE.OVAL)
        text(s, x + 0.14, y + 0.17, 0.41, 0.41, str(n), 13, BG, HEAD, True, PP_ALIGN.CENTER, f"a{r+1}_n",
             MSO_ANCHOR.MIDDLE)
        text(s, x + 0.66, y, 1.58, 0.75, step, 15, INK, name=f"a{r+1}_t", anchor=MSO_ANCHOR.MIDDLE)

# 5 ----------------------------------------------------------------- hands
s = slide("Every repair is something you do with your hands",
          "The brief asks for at least four interactions. Name four clearly: insert the power cells, turn the "
          "leak valve, turn the antenna crank, type the locker code. Then mention the others: grab and "
          "flashlight, hatch handles, fuses, robot arm buttons, rivet gun, launch lever.\n\n[1 minute]",
          "INTERACTION")
tiles = [("cells", "Carry three power cells to the console"), ("valve", "Turn the valve to stop the air leak"),
         ("crank", "Crank the antenna to call home"), ("code", "Find the locker code on the wall"),
         ("arm", "Run the robot arm sequence"), ("sealed", "Complete the undock checklist")]
for i, (img, cap) in enumerate(tiles):
    x, y = 0.6 + (i % 3) * 4.1, 1.75 + (i // 3) * 2.75
    pic(s, M + rf"\{img}.jpg", x, y, 3.9, 2.19, f"a{i+1}_img")
    text(s, x, y + 2.27, 3.9, 0.3, cap, 14, MUTED, name=f"a{i+1}_c")

# 6 ----------------------------------------------------------------- learning
s = slide("The station teaches while you play",
          "Information panels explain how a real station works: airlock pressure, orbit, sleeping in "
          "microgravity. They stay hidden until you walk up, so the screen is not full of text. "
          "Two dead crew members leave radio logs that tell what happened.\n\n[45 seconds]", "CONTENT")
pic(s, REC + r"\p2_panel_open.png", 0.6, 1.8, 5.95, 4.0, "a1_img")
pic(s, M + r"\crew.jpg", 6.78, 1.8, 5.95, 4.0, "a2_img")
text(s, 0.6, 6.05, 5.9, 0.4, "Info panels", 19, CYAN, HEAD, name="a1_h")
text(s, 0.6, 6.45, 5.9, 0.7, "Real space station facts that open only when you walk up to them", 15, name="a1_b")
text(s, 6.78, 6.05, 5.9, 0.4, "Crew logs", 19, CYAN, HEAD, name="a2_h")
text(s, 6.78, 6.45, 5.9, 0.7, "Look at a crew member or their tablet and a radio message plays", 15, name="a2_b")

# 7 ----------------------------------------------------------------- creature
s = slide("The creature only moves when you look away",
          "The key design idea. It wakes after the power comes back and hops between waypoints towards you, "
          "only while unseen. When you look at it, it freezes. Keep the flashlight on it, or hit it three "
          "times with rivets, and it leaves for a while. It never enters the capsule, so there is one safe "
          "place. Code: Stalker.cs, a small state machine: Dormant, Hidden, Hunting.\n\n[1 minute]", "HORROR")
for i, img in enumerate(["p_far", "p_near", "p_close"]):
    pic(s, M + rf"\{img}.jpg", 0.6 + i * 2.87, 1.8, 2.75, 5.1, f"a{i+1}_img")
for i, (h, b) in enumerate([("Unseen", "It comes closer, one waypoint at a time."),
                            ("Seen", "It freezes and a sharp sound plays."),
                            ("Fought off", "Hold the light on it for 3 seconds, or hit it with 3 rivets.")]):
    card(s, 9.35, 1.8 + i * 1.75, 3.38, 1.6, h, b, i + 1, RED)

# 8 ----------------------------------------------------------------- atmosphere
s = slide("Sound and light tell you how the station is doing",
          "All sound effects are generated by code when the game runs, so there are no sound effect files. "
          "The voice lines are different: they are audio files made with the Windows text to speech voice "
          "and a radio filter. For light, the game swaps between baked lightmaps: red, restored, black.\n\n"
          "[1 minute]", "ATMOSPHERE")
for i, (img, cap) in enumerate([("v16_medbay", "Medical bay, cool white"), ("v16_life", "Life support, green"),
                                ("v16_power", "Power room, amber")]):
    pic(s, REC + rf"\{img}.png", 0.6 + i * 4.1, 1.75, 3.9, 2.9, f"a{i+1}_img")
    text(s, 0.6 + i * 4.1, 4.75, 3.9, 0.3, cap, 14, MUTED, name=f"a{i+1}_c")
for i, (big, small) in enumerate([("34", "sound effects synthesised in code"),
                                  ("3", "light states: emergency, restored, blackout"),
                                  ("0", "sound effect files to load")]):
    x = 0.6 + i * 4.1
    text(s, x, 5.45, 3.9, 0.85, big, 54, CYAN, HEAD, name=f"a{i+4}_n")
    text(s, x, 6.35, 3.9, 0.6, small, 15, INK, name=f"a{i+4}_t")

# 9 ----------------------------------------------------------------- feedback
s = slide("Players found it confusing, so the text went away",
          "This is the most important lesson of the project. Feedback said: too much text, and people who do "
          "not play games were lost. I replaced floating text with one-word signs and icons, a wrist screen, "
          "a wrist map and wall maps, an arrow, a voice and a controller tutorial.\n\n[1 minute]",
          "DESIGNING FOR NON-GAMERS")
text(s, 0.6, 1.75, 5.9, 0.35, "BEFORE", 16, RED, HEAD, name="a1_h")
pic(s, REC + r"\v8_stalker_corridor.png", 0.6, 2.15, 5.9, 3.32, "a1_img")
text(s, 0.6, 5.65, 5.9, 1.2, "Objective, CO₂ and battery as floating sentences in front of your face",
     16, MUTED, name="a1_b")
text(s, 6.83, 1.75, 5.9, 0.35, "AFTER", 16, CYAN, HEAD, name="a2_h")
pic(s, M + r"\walk.jpg", 6.83, 2.15, 5.9, 3.32, "a2_img")
text(s, 6.83, 5.65, 5.9, 1.2, "Picture tutorial, icons and an arrow. Status moved to the glove on your wrist",
     16, INK, name="a2_b")

# 10 ---------------------------------------------------------------- comfort
s = slide("You choose your comfort level before you start",
          "VR can cause nausea, so the game asks first. Comfort is the default. The mode can be changed in the "
          "pause menu. There are also hidden presenter controls so a demo can never get stuck.\n\n[45 seconds]",
          "COMFORT AND SAFETY")
pic(s, REC + r"\v15_start.png", 0.6, 1.8, 5.2, 3.9, "a1_img")
text(s, 0.6, 5.85, 5.2, 0.3, "The two picture cards at the start", 14, MUTED, name="a1_c")
card(s, 6.15, 1.8, 3.2, 2.0, "Comfort", "30° snap turning\nSoft vignette while walking\nCalmer lighting", 2, CYAN, bs=14)
card(s, 9.53, 1.8, 3.2, 2.0, "Immersive", "Smooth turning\nNo vignette\nFull lighting effects", 3, AMBER, bs=14)
card(s, 6.15, 4.0, 6.58, 1.1, "Reset height", "For seated players or different body heights", 4)
card(s, 6.15, 5.25, 6.58, 1.1, "Bring my things", "Dropped items also float back up on their own", 5)

# 11 ---------------------------------------------------------------- tech
s = slide("It is built to run on a headset without a PC",
          "Say: a standalone headset has a phone class chip, so everything is planned for performance. "
          "Lighting is baked in advance, foveated rendering lowers the resolution at the edges of the lenses, "
          "and the target is 72 frames per second.\n"
          "BE CAREFUL: the 72 FPS result is from build 4. The latest build has not been measured yet. "
          "Update this slide after Monday's headset test.\n\n[1 minute]", "UNDER THE HOOD")
for i, (big, small) in enumerate([("46", "runtime C# scripts"), ("6,900", "lines of runtime code"),
                                  ("72", "Hz display target")]):
    x = 0.6 + i * 4.1
    box(s, x, 1.8, 3.9, 1.75, PANEL, f"a{i+1}_card")
    text(s, x + 0.25, 1.95, 3.4, 0.85, big, 54, CYAN, HEAD, name=f"a{i+1}_n")
    text(s, x + 0.25, 2.95, 3.4, 0.35, small, 16, INK, name=f"a{i+1}_t")
card(s, 0.6, 3.8, 3.9, 2.6, "Stack", "Unity 6 (6000.3)\nUniversal Render Pipeline\nXR Interaction Toolkit 3.3.2\n"
     "OpenXR with Meta XR", 4)
card(s, 4.7, 3.8, 3.9, 2.6, "Performance", "Baked lighting\nGlow from materials instead of new lights\n"
     "Fixed foveated rendering\n22 kHz mono sound", 5)
card(s, 8.8, 3.8, 3.9, 2.6, "Testing", "An autopilot plays the whole game from start to ending\n"
     "Build menu stamps the version number", 6)
text(s, 0.6, 6.65, 12.1, 0.35, "Measured on Quest 2: build 4 held 72 FPS most of the time", 14, MUTED, name="a6_m")

# 12 ---------------------------------------------------------------- iterations
s = slide("Sixteen builds, each one fixing what the last one showed",
          "Tell one story in detail, for example the pink objects: after the power came on, the light probes "
          "still held the red baked light, so moving objects looked pink. The fix was to swap the light probes "
          "together with the lightmaps.\n\n[1 minute]", "HOW IT GREW")
phases = [("2–4", "Textures, sound, first headset fixes"), ("5–8", "Creature, weapon, guide, ending"),
          ("9–11", "Crew stories, less text, new consoles"), ("12–14", "New rooms, cockpit, longer finale"),
          ("15–16", "Comfort options and atmosphere")]
box(s, 0.6, 2.38, 12.13, 0.04, MUTED, "line")
for i, (v_, d) in enumerate(phases):
    x = 0.6 + i * 2.45
    box(s, x, 2.27, 0.27, 0.27, CYAN, f"a{i+1}_dot", MSO_SHAPE.OVAL)
    text(s, x, 1.75, 2.2, 0.35, "Builds " + v_, 17, INK, HEAD, name=f"a{i+1}_h")
    text(s, x, 2.75, 2.15, 0.8, d, 14, MUTED, name=f"a{i+1}_d")
for i, (h, b) in enumerate([
        ("Teleport error", "Seen on the Quest 2 in build 3 and fixed in build 4."),
        ("Dead power cell", "One cell and the air filter stopped working because their script was missing. Fixed in build 7."),
        ("Pink objects", "Red light stayed on objects after power. Fixed by swapping light probes too.")]):
    card(s, 0.6 + i * 4.1, 4.2, 3.9, 2.2, h, b, i + 6, AMBER)

# 13 ---------------------------------------------------------------- credits
s = slide("Tools and sources",
          "Say honestly what you made and what you used. The teacher may ask about AI: explain which parts you "
          "directed, tested and decided, and show that you can explain the code.\n\n[30 seconds]", "CREDITS")
for i, (h, b) in enumerate([
        ("Unity 6 and Meta XR", "Engine, rendering and headset support"),
        ("Blender", "Station modules and model preparation"),
        ("Hyper3D", "AI generated 3D models, including the creature and the consoles"),
        ("NASA imagery", "Earth and star textures"),
        ("Windows text to speech", "Voice lines, with a radio filter"),
        ("Claude Code", "AI assistant used for code, scene tooling and testing")]):
    card(s, 0.6 + (i % 2) * 6.15, 1.85 + (i // 2) * 1.6, 5.98, 1.4, h, b, i + 1)

# 14 ---------------------------------------------------------------- end
s = slide(notes="Summarise in one sentence: a complete VR game from waking up to splashdown, designed so that "
                "someone who never played a game can finish it. Then offer the live demo and take questions.\n\n"
                "[30 seconds, then questions]")
pic(s, M + r"\p_earth.jpg", 8.333, 0, 5.0, 7.5, "a1_img")
text(s, 0.8, 0.95, 6.8, 0.35, "WHAT COMES NEXT", 14, CYAN, HEAD, name="a2_k")
text(s, 0.8, 1.45, 7.0, 1.7, "Test with new players\nMeasure the frame rate\nPolish what they find",
     26, INK, name="a2_l")
text(s, 0.8, 4.2, 7.0, 1.1, "Questions?", 66, INK, HEAD, True, name="a3_q")
text(s, 0.8, 5.55, 6.8, 0.8, "The headset is ready if you want to try it.", 18, MUTED, name="a4_s")

prs.save(os.path.join(P, "DeadOrbit_Defense.pptx"))
print("slides", len(prs.slides))
