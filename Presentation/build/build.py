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
BG, PANEL, INK, MUTED = rgb("FFFFFF"), rgb("F1F3F8"), rgb("14213D"), rgb("4F5B73")
RED, CYAN, AMBER = rgb("A62B1F"), rgb("1F4E8C"), rgb("8A5A00")
HEAD, BODY = "Cambria", "Calibri"
ICO = os.path.join(M, "icons")

prs = Presentation()
prs.slide_width, prs.slide_height = Inches(13.333), Inches(7.5)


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
    t = s.shapes.title
    if title is None:
        t._element.getparent().remove(t._element)
    else:
        text(s, 0.6, 0.38, 6, 0.3, chapter, 14, CYAN, BODY, True, name="chapter")
        t.left, t.top, t.width, t.height = Inches(0.6), Inches(0.74), Inches(tw), Inches(0.7)
        tf = t.text_frame
        tf.word_wrap = True
        tf.vertical_anchor = MSO_ANCHOR.TOP
        for side in ("margin_left", "margin_right", "margin_top", "margin_bottom"):
            setattr(tf, side, 0)
        tf.text = title
        p = tf.paragraphs[0]
        p.alignment = PP_ALIGN.LEFT
        f = p.runs[0].font
        f.size, f.name, f.color.rgb, f.bold = Pt(30), HEAD, INK, False
        text(s, 12.23, 7.05, 0.6, 0.25, str(len(prs.slides)), 12, MUTED, align=PP_ALIGN.RIGHT, name="page")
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
text(s, 0.8, 1.55, 6.6, 0.35, "Virtual Reality project defense", 14, RED, HEAD, name="a1_k")
text(s, 0.8, 2.05, 6.8, 2.4, "Dead\nOrbit", 88, INK, HEAD, True, name="a1_title")
text(s, 0.8, 5.2, 6.0, 0.9, "Design and implementation of a virtual reality survival horror game for Meta Quest 2 and 3",
     20, MUTED, name="a2_sub")
text(s, 0.8, 6.3, 6.6, 0.8, "Presented by Soulaimane\nSupervisor: [name]   |   Academic year 2026–2027", 16, INK, name="a2_name")

s = slide("Outline", "Announce the plan in one sentence per part.\n\n[20 seconds]", "")
for i, (h, b) in enumerate([("Introduction", "Context, problem, objectives, related literature"),
                            ("Design", "Method, gameplay, interaction, comfort, atmosphere"),
                            ("Implementation", "Software architecture and performance"),
                            ("Evaluation", "Demonstration, results, limitations"),
                            ("Conclusion", "Summary and future work")]):
    y = 1.75 + i * 1.02
    box(s, 0.6, y, 0.75, 0.75, CYAN, f"a{i+1}_num", MSO_SHAPE.OVAL)
    text(s, 0.6, y, 0.75, 0.75, str(i + 1), 22, BG, HEAD, True, PP_ALIGN.CENTER, f"a{i+1}_n", MSO_ANCHOR.MIDDLE)
    text(s, 1.65, y + 0.04, 9, 0.4, h, 22, INK, HEAD, name=f"a{i+1}_h")
    text(s, 1.65, y + 0.43, 9, 0.3, b, 16, MUTED, name=f"a{i+1}_b")

s = slide("Context and problem statement",
          "Virtual reality puts the player inside the scene, which suits horror and also learning about a real "
          "place. The difficulty: many visitors have never used a controller, and VR can cause nausea. The "
          "scenario: you wake in a docked capsule, the station has no power and you must get home.\n\n[1 minute]",
          "1  Introduction", tw=7.4)
pic(s, M + r"\p_corridor.jpg", 8.733, 0, 4.6, 7.5, "a1_img")
card(s, 0.6, 1.75, 7.6, 1.2, "Context", "A standalone headset allows room scale horror with hands-on tasks, without a PC.", 2)
card(s, 0.6, 3.1, 7.6, 1.45, "Problem", "How can a VR horror game stay tense while remaining understandable and comfortable for people who do not play games?", 3, RED)
card(s, 0.6, 4.7, 7.6, 1.9, "Scenario", "You wake up aboard a space station with no power and failing air. Something is on board. Repair the station, seal the capsule and return to Earth.", 4)

s = slide("Objectives and requirements",
          "These are the targets the results slide is checked against, so remember the order.\n\n[45 seconds]",
          "1  Introduction")
for i, (h, b) in enumerate([
        ("O1  Interaction", "At least four distinct hands-on interactions"),
        ("O2  Learning", "Information panels about how a space station works"),
        ("O3  Audio", "Sound effects generated procedurally in code"),
        ("O4  Platform", "Run standalone on Meta Quest 2 and 3"),
        ("O5  Performance", "Target of 72 frames per second"),
        ("O6  Accessibility", "Playable and comfortable for people who do not play games")]):
    card(s, 0.6 + (i % 2) * 6.15, 1.8 + (i // 2) * 1.6, 5.98, 1.4, h, b, i + 1, bs=17)

s = slide("Related literature",
          "Read the abstract of each reference before the defense. Say that these works support the choices; "
          "do not claim the project tested their hypotheses.\n\n[1 minute]", "1  Introduction")
for i, (h, b, c) in enumerate([
        ("Presence", "Slater (2009) [3]: people react realistically when the place feels real and the events seem to be really happening.",
         "In the game: a consistent station, spatial sound, a creature that reacts to your gaze."),
        ("Cybersickness", "LaViola (2000) [2]: reviews the factors and theories behind VR discomfort and ways to reduce it.",
         "In the game: comfort is offered before play starts, with snap turning."),
        ("Field of view", "Fernandes and Feiner (2016) [1]: narrowing the field of view during virtual motion can reduce discomfort.",
         "In the game: a soft vignette while walking.")]):
    x = 0.6 + i * 4.1
    box(s, x, 1.8, 3.9, 4.4, PANEL, f"a{i+1}_card")
    text(s, x + 0.25, 2.0, 3.4, 0.4, h, 22, CYAN, HEAD, name=f"a{i+1}_h")
    text(s, x + 0.25, 2.65, 3.4, 1.9, b, 17, INK, name=f"a{i+1}_b")
    text(s, x + 0.25, 4.75, 3.4, 1.2, c, 16, MUTED, name=f"a{i+1}_g")

s = slide("Methodology: iterative development",
          "Each build followed the same loop: implement, test, collect what was wrong, correct. Testing was done "
          "in the Unity editor, with an automated playthrough, and on the headset for the early builds.\n\n"
          "[1 minute]", "2  Design")
for i, (h, b) in enumerate([("1. Implement", "Add one feature or fix"), ("2. Test", "Editor, autopilot, headset"),
                            ("3. Observe", "Errors and player feedback"), ("4. Correct", "Fix, then build again")]):
    x = 0.6 + i * 3.1
    card(s, x, 1.8, 2.7, 1.35, h, b, i + 1)
    if i < 3:
        box(s, x + 2.76, 2.33, 0.28, 0.3, MUTED, f"a{i+1}_arrow", MSO_SHAPE.RIGHT_ARROW)
text(s, 0.6, 3.75, 8, 0.4, "Sixteen builds", 20, INK, HEAD, name="a5_h")
phases = [("2–4", "Textures, sound, first headset fixes"), ("5–8", "Creature, weapon, guide, ending"),
          ("9–11", "Crew stories, less text, new consoles"), ("12–14", "New rooms, cockpit, longer finale"),
          ("15–16", "Comfort options and atmosphere")]
box(s, 0.6, 5.13, 12.13, 0.04, MUTED, "line")
for i, (v_, d) in enumerate(phases):
    x = 0.6 + i * 2.45
    box(s, x, 5.02, 0.27, 0.27, CYAN, f"a{i+5}_dot", MSO_SHAPE.OVAL)
    text(s, x, 4.5, 2.2, 0.35, "Builds " + v_, 17, INK, HEAD, name=f"a{i+5}_bh")
    text(s, x, 5.5, 2.15, 0.8, d, 15, MUTED, name=f"a{i+5}_bd")

# 4 ----------------------------------------------------------------- route
s = slide("Game progression: fifteen objectives",
          "This is the order of the game as it is written in Guide.cs. The guide works out your current step "
          "from the game state, so a reset or a skip never leaves it out of sync. A voice, an arrow and a "
          "marker point to the next step.\n\n[1 minute]", "2  Design")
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
s = slide("Interaction design: repairs are done by hand",
          "The brief asks for at least four interactions. Name four clearly: insert the power cells, turn the "
          "leak valve, turn the antenna crank, type the locker code. Then mention the others: grab and "
          "flashlight, hatch handles, fuses, robot arm buttons, rivet gun, launch lever.\n\n[1 minute]",
          "2  Design")
tiles = [("cells", "Carry three power cells to the console"), ("valve", "Turn the valve to stop the air leak"),
         ("crank", "Crank the antenna to call home"), ("code", "Find the locker code on the wall"),
         ("arm", "Run the robot arm sequence"), ("sealed", "Complete the undock checklist")]
for i, (img, cap) in enumerate(tiles):
    x, y = 0.6 + (i % 3) * 4.1, 1.75 + (i // 3) * 2.75
    pic(s, M + rf"\{img}.jpg", x, y, 3.9, 2.19, f"a{i+1}_img")
    text(s, x, y + 2.27, 3.9, 0.3, cap, 14, MUTED, name=f"a{i+1}_c")

# 9 ----------------------------------------------------------------- feedback
s = slide("Iteration on feedback: accessibility for non-gamers",
          "This is the most important lesson of the project. Classmates and the teacher said: too much text, and people who do "
          "not play games were lost. I replaced floating text with one-word signs and icons, a wrist screen, "
          "a wrist map and wall maps, an arrow, a voice and a controller tutorial.\n\n[1 minute]",
          "2  Design")
text(s, 0.6, 1.75, 5.9, 0.35, "BEFORE", 16, RED, HEAD, name="a1_h")
pic(s, REC + r"\v8_stalker_corridor.png", 0.6, 2.15, 5.9, 3.32, "a1_img")
text(s, 0.6, 5.65, 5.9, 1.2, "Objective, CO₂ and battery as floating sentences in front of your face",
     16, MUTED, name="a1_b")
text(s, 6.83, 1.75, 5.9, 0.35, "AFTER", 16, CYAN, HEAD, name="a2_h")
pic(s, M + r"\walk.jpg", 6.83, 2.15, 5.9, 3.32, "a2_img")
text(s, 6.83, 5.65, 5.9, 1.2, "Picture tutorial, icons and an arrow. Status moved to the glove on your wrist",
     16, INK, name="a2_b")

# 10 ---------------------------------------------------------------- comfort
s = slide("Comfort and cybersickness",
          "VR can cause nausea, so the game asks first. Comfort is the default. The mode can be changed in the "
          "pause menu. There are also hidden presenter controls so a demo can never get stuck.\n\n[45 seconds]",
          "2  Design")
pic(s, REC + r"\v15_start.png", 0.6, 1.8, 5.2, 3.9, "a1_img")
text(s, 0.6, 5.85, 5.2, 0.3, "The two picture cards at the start", 14, MUTED, name="a1_c")
card(s, 6.15, 1.8, 3.2, 2.0, "Comfort", "30° snap turning\nSoft vignette while walking\nCalmer lighting", 2, CYAN, bs=14)
card(s, 9.53, 1.8, 3.2, 2.0, "Immersive", "Smooth turning\nNo vignette\nFull lighting effects", 3, AMBER, bs=14)
card(s, 6.15, 4.0, 6.58, 1.1, "Reset height", "For seated players or different body heights", 4)
card(s, 6.15, 5.25, 6.58, 1.1, "Bring my things", "Dropped items also float back up on their own", 5)

# 7 ----------------------------------------------------------------- creature
s = slide("Antagonist behaviour: it moves only when unseen",
          "The key design idea. It wakes after the power comes back and hops between waypoints towards you, "
          "only while unseen. When you look at it, it freezes. Keep the flashlight on it, or hit it three "
          "times with rivets, and it leaves for a while. It never enters the capsule, so there is one safe "
          "place. Code: Stalker.cs, a small state machine: Dormant, Hidden, Hunting.\n\n[1 minute]", "2  Design")
for i, img in enumerate(["p_far", "p_near", "p_close"]):
    pic(s, M + rf"\{img}.jpg", 0.6 + i * 2.87, 1.8, 2.75, 5.1, f"a{i+1}_img")
for i, (h, b) in enumerate([("Unseen", "It comes closer, one waypoint at a time."),
                            ("Seen", "It freezes and a sharp sound plays."),
                            ("Fought off", "Hold the light on it for 3 seconds, or hit it with 3 rivets.")]):
    card(s, 9.35, 1.8 + i * 1.75, 3.38, 1.6, h, b, i + 1, RED)

# 8 ----------------------------------------------------------------- atmosphere
s = slide("Audio and lighting as feedback",
          "All sound effects are generated by code when the game runs, so there are no sound effect files. "
          "The voice lines are different: they are audio files made with the Windows text to speech voice "
          "and a radio filter. For light, the game swaps between baked lightmaps: red, restored, black.\n\n"
          "[1 minute]", "2  Design")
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

# 6 ----------------------------------------------------------------- learning
s = slide("Embedded learning content",
          "Information panels explain how a real station works: airlock pressure, orbit, sleeping in "
          "microgravity. They stay hidden until you walk up, so the screen is not full of text. "
          "Two dead crew members leave radio logs that tell what happened.\n\n[45 seconds]", "2  Design")
pic(s, REC + r"\p2_panel_open.png", 0.6, 1.8, 5.95, 4.0, "a1_img")
pic(s, M + r"\crew.jpg", 6.78, 1.8, 5.95, 4.0, "a2_img")
text(s, 0.6, 6.05, 5.9, 0.4, "Info panels", 19, CYAN, HEAD, name="a1_h")
text(s, 0.6, 6.45, 5.9, 0.7, "Real space station facts that open only when you walk up to them", 15, name="a1_b")
text(s, 6.78, 6.05, 5.9, 0.4, "Crew logs", 19, CYAN, HEAD, name="a2_h")
text(s, 6.78, 6.45, 5.9, 0.7, "Look at a crew member or their tablet and a radio message plays", 15, name="a2_b")

s = slide("Software architecture",
          "GameState is the single source of truth. Interactions set flags in it; the other systems read them. "
          "That is why a presenter skip or a reset keeps the guide, lights and creature consistent. "
          "46 runtime scripts, about 6,900 lines.\n\n[1 minute]", "3  Implementation")
def node(x, y, w, h, head_, body_, g, fill=PANEL, hc=CYAN, bc=INK):
    box(s, x, y, w, h, fill, f"a{g}_node")
    text(s, x + 0.15, y + 0.14, w - 0.3, 0.35, head_, 18, hc, HEAD, align=PP_ALIGN.CENTER, name=f"a{g}_h")
    text(s, x + 0.15, y + 0.55, w - 0.3, h - 0.6, body_, 14, bc, align=PP_ALIGN.CENTER, name=f"a{g}_b")
node(0.6, 2.35, 3.2, 1.9, "Player interactions", "XR Interaction Toolkit: grab, socket, press. Puzzle scripts.", 1)
node(4.9, 2.35, 3.2, 1.9, "GameState", "Power, leak, air, clamps, shutters and the other progress flags", 2, CYAN, BG, BG)
for j, (h, b) in enumerate([("Guide", "Next objective, voice, arrow"), ("Mood", "Lightmaps, frost, events"),
                            ("Stalker", "Creature state machine"), ("WristHud", "Air, battery, goal")]):
    node(9.2, 1.7 + j * 0.99, 3.5, 0.89, h, b, 3)
box(s, 3.95, 3.13, 0.8, 0.34, MUTED, "a2_arr1", MSO_SHAPE.RIGHT_ARROW)
box(s, 8.25, 3.13, 0.8, 0.34, MUTED, "a3_arr2", MSO_SHAPE.RIGHT_ARROW)
text(s, 0.6, 5.95, 12.1, 0.35, "Unity 6 (6000.3), Universal Render Pipeline, XR Interaction Toolkit 3.3.2 [4], OpenXR with Meta XR. Sound is synthesised by DeadOrbitAudio.", 15, MUTED, name="a4_stack")

# 11 ---------------------------------------------------------------- tech
s = slide("Performance on a standalone headset",
          "Say: a standalone headset has a phone class chip, so everything is planned for performance. "
          "Lighting is baked in advance, foveated rendering lowers the resolution at the edges of the lenses, "
          "and the target is 72 frames per second.\n"
          "BE CAREFUL: the 72 FPS result is from build 4. The latest build has not been measured yet. "
          "Update this slide after Monday's headset test.\n\n[1 minute]", "3  Implementation")
for i, (big, small) in enumerate([("46", "runtime C# scripts"), ("6,900", "lines of runtime code"),
                                  ("72", "Hz display target")]):
    x = 0.6 + i * 4.1
    box(s, x, 1.8, 3.9, 1.75, PANEL, f"a{i+1}_card")
    text(s, x + 0.25, 1.95, 3.4, 0.85, big, 54, CYAN, HEAD, name=f"a{i+1}_n")
    text(s, x + 0.25, 2.95, 3.4, 0.35, small, 16, INK, name=f"a{i+1}_t")
card(s, 0.6, 3.8, 3.9, 2.6, "Stack", "Unity 6 (6000.3)\nUniversal Render Pipeline\nXR Interaction Toolkit 3.3.2\n"
     "OpenXR with Meta XR", 4)
card(s, 4.7, 3.8, 3.9, 2.6, "Performance", "Baked lighting\nGlow from materials instead of new lights\n"
     "Fixed foveated rendering [5]\n22 kHz mono sound", 5)
card(s, 8.8, 3.8, 3.9, 2.6, "Testing", "An autopilot plays the whole game from start to ending\n"
     "Build menu stamps the version number", 6)
text(s, 0.6, 6.65, 12.1, 0.35, "Measured on Quest 2: build 4 held 72 FPS most of the time", 14, MUTED, name="a6_m")

# 2 ----------------------------------------------------------------- video
s = slide("Demonstration",
          "This is the demonstration. Let the clip play; do not talk over it. It has the game's own sound.\n"
          "It is captured in the game on the PC. If the video does not start, click it.\n\n[About 1 minute]",
          "4  Evaluation")
v = s.shapes.add_movie(M + r"\highlight.mp4", Inches(2.01), Inches(1.65), Inches(9.31), Inches(5.24),
                       poster_frame_image=M + r"\poster.jpg", mime_type="video/mp4")
v.name = "video"

s = slide("Results against the objectives",
          "Be exact. O1 to O3 are done. The automated playthrough ran in the editor, not on the headset. "
          "O4 to O6 need the headset test: update this slide afterwards.\n\n[1 minute]", "4  Evaluation")
rows_ = [("Objective", "Evidence", "Status"),
         ("O1  Interaction", "Grab, sockets, valve, crank, keypad, levers, rivet gun", "Met"),
         ("O2  Learning", "Panels that open on approach, two crew logs", "Met"),
         ("O3  Audio", "34 effects synthesised in code", "Met"),
         ("O4  Platform", "Earlier builds ran on a headset; build 16 not yet tested", "Partly verified"),
         ("O5  Performance", "Build 4 held 72 FPS most of the time on Quest 2", "To measure again"),
         ("O6  Accessibility", "Changes made after feedback; no structured user test yet", "To evaluate")]
tb = s.shapes.add_table(len(rows_), 3, Inches(0.6), Inches(1.75), Inches(12.13), Inches(4.2))
tb.name = "a1_table"
tbl = tb.table
for c_, w_ in enumerate((2.6, 7.03, 2.5)):
    tbl.columns[c_].width = Inches(w_)
for r_, row in enumerate(rows_):
    for c_, val in enumerate(row):
        cell = tbl.cell(r_, c_)
        cell.fill.solid()
        cell.fill.fore_color.rgb = INK if r_ == 0 else (PANEL if r_ % 2 else BG)
        cell.vertical_anchor = MSO_ANCHOR.MIDDLE
        cell.text = val
        f = cell.text_frame.paragraphs[0].runs[0].font
        f.size, f.name, f.bold = Pt(16), BODY, r_ == 0 or c_ == 2
        f.color.rgb = BG if r_ == 0 else INK
        if r_ and c_ == 2:
            f.color.rgb = CYAN if val == "Met" else AMBER
text(s, 0.6, 6.3, 12.1, 0.35, "An automated playthrough of build 16 completed every step in the Unity editor with no console errors.", 15, MUTED, name="a2_auto")

s = slide("Problems solved and limitations",
          "Tell one bug in detail, for example the pink objects: the light probes still held the red baked light "
          "after power returned, so the fix was to swap the probes with the lightmaps. Then state the limits "
          "openly; a jury values that.\n\n[1 minute 15]", "4  Evaluation")
text(s, 0.6, 1.7, 6, 0.4, "Problems solved", 20, INK, HEAD, name="a1_t")
for i, (h, b) in enumerate([
        ("Teleport error", "Seen on the Quest 2 in build 3, fixed in build 4."),
        ("Dead power cell", "A missing script stopped one cell and the air filter. Fixed in build 7."),
        ("Pink objects", "Red light stayed on objects after power. Fixed by swapping light probes too.")]):
    card(s, 0.6, 2.2 + i * 1.45, 5.95, 1.3, h, b, i + 1)
text(s, 6.78, 1.7, 6, 0.4, "Current limitations", 20, INK, HEAD, name="a4_t")
card(s, 6.78, 2.2, 5.95, 4.2, "Not yet established",
     "The latest build has not been tested on a headset.\n\nFrame rate has not been measured on recent builds.\n\nNo structured study with new players.\n\nCreature sounds and glimpses added in build 16 still need checking in play.", 4, RED, bs=17)

s = slide("Conclusion and future work",
          "Answer the problem statement: tension comes from gaze, sound and light; clarity from icons, the wrist "
          "screen and the guide; comfort from a choice made before starting. Whether it works for non-gamers "
          "still has to be measured.\n\n[45 seconds]", "5  Conclusion")
card(s, 0.6, 1.8, 5.95, 4.6, "What was achieved",
     "A complete VR game from waking up to splashdown.\n\nHands-on repairs, learning content and procedural sound effects.\n\nComfort options and guidance designed for people who do not play games.", 1, bs=19)
card(s, 6.78, 1.8, 5.95, 4.6, "Future work",
     "Test with new players and measure where they get stuck.\n\nRate discomfort, for example with the Simulator Sickness Questionnaire.\n\nMeasure frame rate on Quest 2 and optimise.", 2, AMBER, bs=19)

s = slide("Tools and sources",
          "Say honestly what you made and what you used. The teacher may ask about AI: explain which parts you "
          "directed, tested and decided, and show that you can explain the code.\n\n[30 seconds]", "5  Conclusion")
for i, (ic, h, b) in enumerate([
        ("unity", "Unity 6", "Game engine and rendering"),
        ("meta", "Meta XR and OpenXR", "Headset support"),
        ("blender", "Blender", "Station modules and models"),
        ("hyper3d", "Hyper3D", "AI generated 3D models, including the creature"),
        ("nasa", "NASA imagery", "Earth [7] and star [6] textures"),
        ("tts", "Windows text to speech", "Voice lines, with a radio filter"),
        ("claude", "Claude Code", "AI assistant for code, tooling and testing")]):
    x, y = (3.675 if i == 6 else 0.6 + (i % 2) * 6.15), 1.7 + (i // 2) * 1.3
    box(s, x, y, 5.98, 1.14, PANEL, f"a{i+1}_card")
    pic(s, os.path.join(ICO, ic + ".png"), x + 0.2, y + 0.17, 0.8, 0.8, f"a{i+1}_icon")
    text(s, x + 1.2, y + 0.2, 4.6, 0.35, h, 19, CYAN, HEAD, name=f"a{i+1}_h")
    text(s, x + 1.2, y + 0.63, 4.6, 0.35, b, 15, INK, name=f"a{i+1}_b")

s = slide("References", "Do not read this slide aloud.\n\n[5 seconds]", "5  Conclusion")
for i, ref in enumerate([
        "Fernandes, A. S., & Feiner, S. K. (2016). Combating VR sickness through subtle dynamic field-of-view modification. IEEE Symposium on 3D User Interfaces, 201–210.",
        "LaViola, J. J. (2000). A discussion of cybersickness in virtual environments. ACM SIGCHI Bulletin, 32(1), 47–56.",
        "Slater, M. (2009). Place illusion and plausibility can lead to realistic behaviour in immersive virtual environments. Philosophical Transactions of the Royal Society B, 364(1535), 3549–3557.",
        "Unity Technologies. XR Interaction Toolkit 3.3 manual. https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.3/manual/index.html (accessed December 2026).",
        "Meta. Fixed foveated rendering for Unity. https://developers.meta.com/horizon/documentation/unity/unity-fixed-foveated-rendering/ (accessed December 2026).",
        "NASA Scientific Visualization Studio (2020). Deep Star Maps 2020. https://svs.gsfc.nasa.gov/4851/ (accessed December 2026).",
        "NASA Visible Earth. Blue Marble: land surface, shallow water and shaded topography. https://visibleearth.nasa.gov"]):
    text(s, 0.6, 1.65 + i * 0.73, 0.6, 0.4, f"[{i+1}]", 17, CYAN, name=f"a1_n{i}")
    text(s, 1.3, 1.65 + i * 0.73, 11.4, 0.65, ref, 15, INK, name=f"a1_r{i}")

# 14 ---------------------------------------------------------------- end
s = slide(notes="Summarise in one sentence: a complete VR game from waking up to splashdown, designed so that "
                "someone who never played a game can finish it. Then offer the live demo and take questions.\n\n"
                "[30 seconds, then questions]")
pic(s, M + r"\p_earth.jpg", 8.333, 0, 5.0, 7.5, "a1_img")
text(s, 0.8, 0.95, 6.8, 0.35, "Dead Orbit", 14, CYAN, HEAD, name="a2_k")
text(s, 0.8, 1.45, 7.0, 1.7, "Thank you for your attention",
     26, INK, name="a2_l")
text(s, 0.8, 2.9, 7.0, 1.1, "Questions?", 66, INK, HEAD, True, name="a3_q")
text(s, 0.8, 4.3, 6.8, 0.8, "The headset is ready if the jury wants to try it.", 18, MUTED, name="a4_s")

prs.save(os.path.join(P, "DeadOrbit_Defense.pptx"))
print("slides", len(prs.slides))
