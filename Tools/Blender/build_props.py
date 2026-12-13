"""
Dead Orbit - props and characters for Blender 5.x (run headless):
  blender -b -P build_props.py
Exports to Assets/DeadOrbit/Models:
  DO_Stalker.fbx    3 poses (Pose_0..2), body + glowing eyes ("Eye" material)
  DO_RivetGun.fbx   gun body + separate "Lamp" mesh ("Glow" / "Dark" materials)
  DO_PowerCell.fbx  0.09 x 0.2 m cell, glow windows
  DO_Filter.fbx     0.12 x 0.28 m CO2 scrubber cartridge with pleated media
  DO_Cockpit.fbx    return-capsule interior, window towards +Z, floor at y = 0
All coordinates below are written in UNITY space (y up, z forward) and converted with u().
Shares the materials and mesh Builder of build_station.py.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in dir() else "C:/Users/soula/VR_01/Tools/Blender"
src = open(os.path.join(HERE, "build_station.py"), encoding="utf-8").read()
exec(src.split("# ---------------------------------------------------------------- pieces")[0])   # mat, M, Builder, OUT
exec("def get_collection" + src.split("def get_collection")[1].split("def build()")[0])         # get_collection, export
COLL = "DeadOrbitProps"
PREVIEW = os.path.join(HERE, "previews")


def u(p):
    """Unity (x, y, z) -> Blender (x, -z, y). Unity +Z (forward) = Blender -Y (front)."""
    return Vector((p[0], -p[2], p[1]))


def uscale(s):
    return (s[0], s[2], s[1])


class UB(Builder):
    """Builder that takes Unity-space coordinates."""
    def ubox(self, c, s, m, rx=0.0, ry=0.0, rz=0.0):
        # rotation in Unity degrees around the box centre (applied in Unity space, converted)
        R = Euler((math.radians(rx), math.radians(rz), math.radians(-ry)), 'XYZ').to_matrix().to_4x4()
        mtx = Matrix.Translation(u(c)) @ R @ Matrix.Diagonal((*uscale(s), 1))
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=mtx)
        self._paint(r["verts"], m)

    def ucyl(self, p1, p2, r, m, seg=16, inward=False, r2=None):
        a, b = u(p1), u(p2)
        d = b - a
        up = 'Y' if abs(d.normalized().y) < 0.9 else 'X'
        q = d.to_track_quat('Z', up)
        mtx = Matrix.Translation((a + b) / 2) @ q.to_matrix().to_4x4()
        res = bmesh.ops.create_cone(self.bm, cap_ends=not inward, cap_tris=False, segments=seg,
                                    radius1=r, radius2=r if r2 is None else r2, depth=d.length, matrix=mtx)
        self._paint(res["verts"], m)
        if inward:
            faces = list({f for v in res["verts"] for f in v.link_faces})
            bmesh.ops.reverse_faces(self.bm, faces=faces)

    def uquad(self, corners, m, solid=0.0):
        self.poly([u(c) for c in corners], m, solid)

    def pleats(self, y0, y1, r_in, r_out, n, m):
        """Star-shaped prism along Unity Y: the pleated filter paper."""
        bm = self.bm
        bot, top = [], []
        for i in range(n * 2):
            a = math.pi * i / n
            r = r_out if i % 2 == 0 else r_in
            x, z = math.cos(a) * r, math.sin(a) * r
            bot.append(bm.verts.new(u((x, y0, z))))
            top.append(bm.verts.new(u((x, y1, z))))
        idx = self._mi(m)
        k = len(bot)
        for i in range(k):
            j = (i + 1) % k
            f = bm.faces.new((bot[i], bot[j], top[j], top[i]))
            f.material_index = idx
        for ring in (top, list(reversed(bot))):
            f = bm.faces.new(ring)
            f.material_index = idx
        bmesh.ops.recalc_face_normals(bm, faces=list({f for v in bot + top for f in v.link_faces}))


def materials():
    make_materials()
    M["GunBody"] = mat("DO_GunBody", (0.80, 0.55, 0.14), 0.45, 0.6)
    M["GunDark"] = mat("DO_GunDark", (0.06, 0.06, 0.07), 0.5)
    M["GunGlow"] = mat("DO_GunGlow", (1.0, 0.55, 0.1), 0.5, 0.0, 6.0)
    M["CellBody"] = mat("DO_CellBody", (0.85, 0.85, 0.82), 0.4, 0.3)
    M["CellDark"] = mat("DO_CellDark", (0.08, 0.08, 0.09), 0.45)
    M["CellMetal"] = mat("DO_CellMetal", (0.75, 0.75, 0.78), 0.3, 1.0)
    M["CellGlow"] = mat("DO_CellGlow", (1.0, 0.6, 0.12), 0.5, 0.0, 6.0)
    M["FilterBody"] = mat("DO_FilterBody", (0.78, 0.79, 0.80), 0.35, 0.8)
    M["FilterMedia"] = mat("DO_FilterMedia", (0.25, 0.75, 0.90), 0.8, 0.0, 0.6)
    M["FilterDark"] = mat("DO_FilterDark", (0.07, 0.07, 0.08), 0.5)
    M["FilterStripe"] = mat("DO_FilterStripe", (0.85, 0.65, 0.12), 0.5)
    M["StalkerBody"] = mat("DO_StalkerBody", (0.04, 0.035, 0.035), 0.6)
    M["StalkerEye"] = mat("DO_StalkerEye", (0.9, 0.95, 0.85), 0.5, 0.0, 8.0)
    M["CockStrip"] = mat("DO_CockpitStrip", (0.55, 0.75, 1.0), 0.5, 0.0, 4.0)
    M["CockScreen"] = mat("DO_CockpitScreen", (0.10, 0.45, 0.85), 0.3, 0.0, 1.5)


# ------------------------------------------------------------------ rivet gun
def rivet_gun(coll):
    b = UB("Gun_Body")
    body, dark = M["GunBody"], M["GunDark"]
    b.ubox((0, 0.0, 0.02), (0.06, 0.085, 0.20), body)                        # receiver
    b.ubox((0, 0.047, 0.03), (0.04, 0.012, 0.16), dark)                      # top rail
    for z in (-0.02, 0.02, 0.06, 0.10):
        b.ubox((0, 0.056, z), (0.044, 0.006, 0.012), dark)                   # rail teeth
    for sx in (-1, 1):
        b.ubox((sx * 0.031, 0.0, 0.03), (0.004, 0.05, 0.14), dark)           # side plates
        for z in (-0.03, 0.0, 0.03, 0.06):
            b.ubox((sx * 0.0335, 0.0, z), (0.002, 0.03, 0.006), body)        # vents
        b.ucyl((sx * 0.031, -0.025, -0.05), (sx * 0.036, -0.025, -0.05), 0.008, M["Metal"], 10)   # bolt heads
        b.ucyl((sx * 0.031, 0.025, 0.09), (sx * 0.036, 0.025, 0.09), 0.008, M["Metal"], 10)
    # barrel with cooling rings and a flared muzzle
    b.ucyl((0, 0.015, 0.11), (0, 0.015, 0.232), 0.015, dark, 16)
    for z in (0.135, 0.155, 0.175, 0.195):
        b.ucyl((0, 0.015, z), (0, 0.015, z + 0.008), 0.021, M["Metal"], 16)
    b.ucyl((0, 0.015, 0.215), (0, 0.015, 0.24), 0.019, body, 16, r2=0.024)
    b.ucyl((0, 0.015, 0.238), (0, 0.015, 0.242), 0.009, M["Dark"], 12)     # bore
    # pressure tank on top-rear with end caps and a gauge
    b.ucyl((0, 0.078, -0.105), (0, 0.078, 0.02), 0.026, M["Metal"], 18)
    b.ucyl((0, 0.078, -0.115), (0, 0.078, -0.105), 0.022, dark, 18)
    b.ucyl((0, 0.078, 0.02), (0, 0.078, 0.03), 0.022, dark, 18)
    b.ubox((0, 0.06, -0.04), (0.02, 0.02, 0.05), dark)                       # tank mount
    b.ucyl((0.026, 0.085, -0.06), (0.038, 0.085, -0.06), 0.012, dark, 14)   # gauge
    # pistol grip, trigger and guard
    b.ubox((0, -0.095, -0.06), (0.036, 0.13, 0.05), dark, rx=-18)
    for k in range(4):
        b.ubox((0, -0.06 - k * 0.026, -0.04 - k * 0.0085), (0.039, 0.006, 0.03), body, rx=-18)   # grip ridges
    b.ubox((0, -0.058, 0.012), (0.008, 0.035, 0.01), M["Metal"], rx=15)      # trigger
    b.ubox((0, -0.085, 0.03), (0.01, 0.006, 0.07), dark)                     # guard bottom
    b.ubox((0, -0.06, 0.063), (0.01, 0.055, 0.006), dark)                    # guard front
    # stock block and hose from the tank to the grip
    b.ubox((0, 0.0, -0.1), (0.05, 0.07, 0.04), dark)
    pts = [(0.0, 0.06, -0.115), (0.0, 0.03, -0.135), (0.0, -0.05, -0.125), (0.0, -0.14, -0.105)]
    for p1, p2 in zip(pts, pts[1:]):
        b.ucyl(p1, p2, 0.007, M["Dark"], 8)
    # side glow strips (static)
    for sx in (-1, 1):
        b.ubox((sx * 0.0335, 0.03, 0.03), (0.002, 0.006, 0.09), M["GunGlow"])
    gun = b.finish(coll, bevel=0.002)
    lamp = UB("Lamp")
    lamp.ubox((0, 0.052, 0.075), (0.026, 0.008, 0.04), M["GunGlow"])
    lamp = lamp.finish(coll, bevel=0)
    return [gun, lamp]


# ------------------------------------------------------------------ power cell
def power_cell(coll):
    b = UB("Cell")
    H = 0.2
    b.ucyl((0, -0.08, 0), (0, 0.08, 0), 0.037, M["CellBody"], 20)
    b.ucyl((0, 0.08, 0), (0, 0.097, 0), 0.042, M["CellDark"], 20)           # caps
    b.ucyl((0, -0.097, 0), (0, -0.08, 0), 0.042, M["CellDark"], 20)
    b.ucyl((0, 0.097, 0), (0, 0.1, 0), 0.03, M["CellMetal"], 16)            # top plate
    b.ucyl((0, 0.1, 0), (0, 0.108, 0), 0.012, M["CellMetal"], 12)           # + terminal
    b.ucyl((0, -0.1, 0), (0, -0.097, 0), 0.03, M["CellMetal"], 16)
    for y in (-0.055, 0.055):
        b.ucyl((0, y - 0.005, 0), (0, y + 0.005, 0), 0.04, M["CellDark"], 20)   # rings
    for a in range(4):                                                       # 4 glowing windows
        ang = a * math.pi / 2
        x, z = math.cos(ang) * 0.036, math.sin(ang) * 0.036
        b.ubox((x, 0.0, z), (0.006 if a % 2 == 0 else 0.014, 0.085, 0.014 if a % 2 == 0 else 0.006), M["CellGlow"])
    for a in range(4):                                                       # rails between windows
        ang = a * math.pi / 2 + math.pi / 4
        x, z = math.cos(ang) * 0.038, math.sin(ang) * 0.038
        b.ubox((x, 0.0, z), (0.008, 0.15, 0.008), M["CellMetal"], ry=-math.degrees(ang))
    b.ubox((0, 0.055, -0.04), (0.03, 0.012, 0.004), M["CellDark"])         # label plate
    return [b.finish(coll, bevel=0.0015)]


# ------------------------------------------------------------------ CO2 filter
def co2_filter(coll):
    b = UB("Filter")
    b.pleats(-0.105, 0.105, 0.044, 0.054, 22, M["FilterMedia"])
    b.ucyl((0, -0.105, 0), (0, 0.105, 0), 0.03, M["FilterDark"], 12)       # inner core
    for y0, y1 in ((0.105, 0.14), (-0.14, -0.105)):
        b.ucyl((0, y0, 0), (0, y1, 0), 0.06, M["FilterBody"], 24)           # end caps
    b.ucyl((0, 0.112, 0), (0, 0.124, 0), 0.0615, M["FilterStripe"], 24)    # hazard band
    b.ucyl((0, -0.124, 0), (0, -0.112, 0), 0.0615, M["FilterStripe"], 24)
    for k in range(6):                                                       # cage bars
        ang = k * math.pi / 3
        x, z = math.cos(ang) * 0.058, math.sin(ang) * 0.058
        b.ucyl((x, -0.105, z), (x, 0.105, z), 0.004, M["FilterDark"], 6)
    b.ucyl((0, -0.002, 0), (0, 0.002, 0), 0.06, M["FilterDark"], 24)        # middle hoop
    # carry handle
    b.ubox((-0.035, 0.155, 0), (0.008, 0.03, 0.012), M["FilterDark"])
    b.ubox((0.035, 0.155, 0), (0.008, 0.03, 0.012), M["FilterDark"])
    b.ubox((0, 0.172, 0), (0.078, 0.01, 0.016), M["FilterDark"])
    # bottom connector (goes into the scrubber socket)
    b.ucyl((0, -0.16, 0), (0, -0.14, 0), 0.025, M["Metal"], 16)
    for k in range(3):
        ang = k * 2 * math.pi / 3
        b.ubox((math.cos(ang) * 0.025, -0.15, math.sin(ang) * 0.025), (0.008, 0.012, 0.008), M["FilterDark"])
    return [b.finish(coll, bevel=0.0015)]


# ------------------------------------------------------------------ stalker
def stalker_joints(pose):
    """Joint positions (Unity space, feet on y = 0, facing +Z) and skin radii."""
    J = {
        "pelvis": ((0, 1.00, 0.00), 0.11), "spine": ((0, 1.28, 0.04), 0.085), "chest": ((0, 1.58, 0.12), 0.15),
        "neck": ((0, 1.80, 0.22), 0.045), "head": ((0, 1.93, 0.30), 0.10), "jaw": ((0, 1.84, 0.40), 0.05),
        "crown": ((0, 2.03, 0.27), 0.06),
    }
    for s, n in ((-1, "L"), (1, "R")):
        J["hip" + n] = ((s * 0.12, 0.98, 0.0), 0.07)
        J["knee" + n] = ((s * 0.15, 0.55, 0.10), 0.045)
        J["ankle" + n] = ((s * 0.14, 0.08, -0.02), 0.032)
        J["toe" + n] = ((s * 0.15, 0.02, 0.16), 0.022)
        J["shoulder" + n] = ((s * 0.24, 1.66, 0.12), 0.06)
        J["elbow" + n] = ((s * 0.34, 1.20, 0.16), 0.035)
        J["wrist" + n] = ((s * 0.33, 0.78, 0.22), 0.028)
        for k, dx in enumerate((-0.03, 0.0, 0.03)):
            J["finger%d%s" % (k, n)] = ((s * 0.33 + dx, 0.50, 0.28), 0.006)
    J = {k: (Vector(p), r) for k, (p, r) in J.items()}

    def rot(names, pivot, euler):
        R = Euler([math.radians(a) for a in euler]).to_matrix()
        pv = J[pivot][0].copy()
        for n in names:
            p, r = J[n]
            J[n] = (pv + R @ (p - pv), r)

    upper = ["spine", "chest", "neck", "head", "jaw", "crown"] + [k for k in J if k.startswith(("shoulder", "elbow", "wrist", "finger"))]
    head = ["head", "jaw", "crown"]

    def arm(n, elbow, wrist, spread=0.03):
        J["elbow" + n] = (Vector(elbow), J["elbow" + n][1])
        J["wrist" + n] = (Vector(wrist), J["wrist" + n][1])
        d = (Vector(wrist) - Vector(elbow)).normalized()
        side = Vector((1, 0, 0)) if abs(d.x) < 0.8 else Vector((0, 0, 1))
        for k, dx in enumerate((-spread, 0.0, spread)):
            J["finger%d%s" % (k, n)] = (Vector(wrist) + d * 0.3 + side * dx, J["finger%d%s" % (k, n)][1])

    if pose == 0:      # hunched, waiting, head cocked
        rot(upper, "pelvis", (14, 0, 0))
        rot(head, "neck", (10, 0, 18))
    elif pose == 1:    # lunging forward, both arms reaching
        rot(upper, "pelvis", (32, 0, 0))
        arm("L", (-0.30, 1.50, 0.62), (-0.24, 1.48, 1.02))
        arm("R", (0.30, 1.45, 0.60), (0.26, 1.38, 0.98))
        J["kneeL"] = (Vector((-0.15, 0.58, 0.32)), 0.045)
        J["ankleL"] = (Vector((-0.14, 0.10, 0.36)), 0.032)
        J["toeL"] = (Vector((-0.15, 0.02, 0.52)), 0.022)
        J["kneeR"] = (Vector((0.15, 0.48, -0.20)), 0.045)
        J["ankleR"] = (Vector((0.14, 0.12, -0.42)), 0.032)
        J["toeR"] = (Vector((0.15, 0.02, -0.30)), 0.022)
        rot(head, "neck", (-15, 0, 0))
    else:              # crouched low, head twisted sideways, one arm up the wall
        for k in list(J):
            if not k.startswith(("ankle", "toe")):
                p, r = J[k]
                J[k] = (p - Vector((0, 0.28, 0)), r)
        for n, s in (("L", -1), ("R", 1)):
            J["knee" + n] = (Vector((s * 0.30, 0.62, 0.20)), 0.045)
        rot(upper, "pelvis", (40, 0, 0))
        rot(head, "neck", (0, 0, 70))
        arm("R", (0.52, 1.62, 0.35), (0.55, 2.05, 0.30), 0.04)
        arm("L", (-0.36, 0.92, 0.50), (-0.30, 0.52, 0.70))
    return J


BONES = [("pelvis", "spine"), ("spine", "chest"), ("chest", "neck"), ("neck", "head"), ("head", "jaw"), ("head", "crown")]
for n in "LR":
    BONES += [("pelvis", "hip" + n), ("hip" + n, "knee" + n), ("knee" + n, "ankle" + n), ("ankle" + n, "toe" + n),
              ("chest", "shoulder" + n), ("shoulder" + n, "elbow" + n), ("elbow" + n, "wrist" + n)]
    BONES += [("wrist" + n, "finger%d%s" % (k, n)) for k in range(3)]


def stalker_pose(coll, pose):
    J = stalker_joints(pose)
    names = list(J)
    # subdivide long bones so the skin bulges at the joints
    verts = [u(J[n][0]) for n in names]
    radii = [J[n][1] for n in names]
    edges = []
    for a, b in BONES:
        ia, ib = names.index(a), names.index(b)
        pa, pb = verts[ia], verts[ib]
        ra, rb = radii[ia], radii[ib]
        steps = max(1, int((pa - pb).length / 0.12))
        prev = ia
        for s in range(1, steps):
            t = s / steps
            verts.append(pa.lerp(pb, t))
            # thin in the middle of limbs: bony, starved look
            radii.append((ra + (rb - ra) * t) * (0.8 if a not in ("pelvis", "spine", "chest") else 1.0))
            edges.append((prev, len(verts) - 1))
            prev = len(verts) - 1
        edges.append((prev, ib))
    me = bpy.data.meshes.new("Pose_%d" % pose)
    me.from_pydata([tuple(v) for v in verts], edges, [])
    ob = bpy.data.objects.new("Pose_%d" % pose, me)
    coll.objects.link(ob)
    sk = ob.modifiers.new("Skin", "SKIN")
    sk.use_smooth_shade = True
    for i, r in enumerate(radii):
        d = me.skin_vertices[0].data[i]
        d.radius = (r, r * (1.25 if i in (names.index("chest"),) else 1.0))
        d.use_root = (i == names.index("pelvis"))
    sub = ob.modifiers.new("Sub", "SUBSURF")
    sub.levels = sub.render_levels = 1
    tex = bpy.data.textures.get("DO_SkinNoise") or bpy.data.textures.new("DO_SkinNoise", "CLOUDS")
    tex.noise_scale = 0.06
    disp = ob.modifiers.new("Disp", "DISPLACE")
    disp.texture, disp.strength, disp.mid_level = tex, 0.012, 0.5
    me.materials.append(M["StalkerBody"])
    # bake the modifiers so the eyes can be joined into the same mesh
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.convert(target='MESH')
    # glowing eyes: two pin-points on the face, plus a faint third one (wrong)
    head, jaw, crown = J["head"][0], J["jaw"][0], J["crown"][0]
    fwd = (jaw - crown).normalized()
    fwd = (fwd + (jaw - head).normalized()).normalized()
    side = fwd.cross(Vector((0, 1, 0)))
    side = side.normalized() if side.length > 0.01 else Vector((1, 0, 0))
    up = side.cross(fwd).normalized()
    e = UB("Eyes")
    for sx, sz, rr in ((-0.035, 0.035, 0.016), (0.035, 0.035, 0.016), (0.0, 0.075, 0.009)):
        c = head + fwd * 0.085 + side * sx + up * sz
        e.ucyl(c - fwd * 0.01, c + fwd * 0.01, rr, M["StalkerEye"], 10)
    eyes = e.finish(coll, bevel=0)
    eyes.modifiers.clear()
    bpy.ops.object.select_all(action='DESELECT')
    eyes.select_set(True)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.join()
    ob.name = me.name = "Pose_%d" % pose
    return ob


# ------------------------------------------------------------------ cockpit
def cockpit(coll):
    b = UB("Cockpit")
    P, D, R = M["Panel"], M["Dark"], M["Rail"]
    CY, RAD = 1.05, 1.3
    b.ucyl((0, CY, -1.3), (0, CY, 1.25), RAD, P, 20, inward=True)          # pressure hull
    for z in (-1.0, -0.5, 0.0, 0.5, 0.95):
        b.ucyl((0, CY, z - 0.03), (0, CY, z + 0.03), RAD - 0.03, D, 20, inward=True)   # ribs
    b.ubox((0, -0.05, -0.02), (1.7, 0.1, 2.6), M["Floor"])                    # deck
    for x in (-0.6, -0.2, 0.2, 0.6):
        b.ubox((x, 0.003, -0.02), (0.02, 0.006, 2.5), D)                      # deck grooves
    b.ubox((0, CY, -1.33), (2.8, 2.8, 0.06), P)                               # aft bulkhead
    b.ubox((0, 1.25, -1.29), (0.9, 1.3, 0.04), D)                             # aft hatch
    b.ucyl((0, 1.25, -1.27), (0, 1.25, -1.24), 0.12, M["Metal"], 18)          # hatch wheel
    # front bulkhead with the big window (x -0.75..0.75, y 0.95..1.85)
    WX, WY0, WY1, FZ = 0.88, 0.93, 1.9, 1.27
    b.ubox((0, (WY0 - 0.3) / 2, FZ), (2.8, WY0 + 0.3, 0.08), P)
    b.ubox((0, (WY1 + 2.4) / 2, FZ), (2.8, 2.4 - WY1, 0.08), P)
    for s in (-1, 1):
        b.ubox((s * (WX + 0.7), (WY0 + WY1) / 2, FZ), (1.4, WY1 - WY0, 0.08), P)
    # one big viewport with cut corners and a heavy bolted pressure frame (no house-window cross bars)
    CH = 0.26
    for sx in (-1, 1):
        for wy, sy in ((WY0, 1), (WY1, -1)):
            tri = [(sx * WX, wy, FZ - 0.03), (sx * (WX - CH), wy, FZ - 0.03), (sx * WX, wy + sy * CH, FZ - 0.03)]
            b.uquad(tri if sx * sy > 0 else tri[::-1], P, solid=0.07)
    ring = [(-WX + CH, WY0), (WX - CH, WY0), (WX, WY0 + CH), (WX, WY1 - CH), (WX - CH, WY1), (-WX + CH, WY1), (-WX, WY1 - CH), (-WX, WY0 + CH)]
    for i in range(8):
        p0, p1 = Vector((ring[i][0], ring[i][1], 0)), Vector((ring[(i + 1) % 8][0], ring[(i + 1) % 8][1], 0))
        d = p1 - p0
        mid = (p0 + p1) / 2
        ang = -math.degrees(math.atan2(d.y, d.x))
        b.ubox((mid.x, mid.y, FZ - 0.07), (d.length + 0.07, 0.09, 0.11), D, rz=ang)          # outer frame
        b.ubox((mid.x, mid.y, FZ - 0.128), (d.length + 0.03, 0.04, 0.012), M["Metal"], rz=ang)  # seal ring
        for k in range(1, 4):
            q = p0.lerp(p1, k / 4.0)
            out = Vector((d.y, -d.x, 0)).normalized() * 0.03
            b.ubox((q.x + out.x, q.y + out.y, FZ - 0.135), (0.022, 0.022, 0.014), R, rz=ang)   # bolts
    # overhead panel with toggle switches
    b.ubox((0, 2.08, 0.35), (1.0, 0.05, 0.9), D)
    for i in range(6):
        for j in range(3):
            b.ubox((-0.35 + i * 0.14, 2.045, 0.1 + j * 0.25), (0.012, 0.03, 0.012), M["Metal"], rx=20)
    b.ubox((0, 2.05, 0.55), (0.6, 0.02, 0.12), M["CockScreen"])
    # light strips (tinted by the engine and re-entry): their own mesh, so only they are tinted
    st = UB("Strips")
    for s in (-1, 1):
        st.ubox((s * 0.62, 2.12, -0.1), (0.04, 0.02, 2.0), M["CockStrip"])
        st.ubox((s * 0.8, 0.01, -0.1), (0.03, 0.02, 2.2), M["CockStrip"])
        b.ubox((s * 0.95, 1.35, -0.1), (0.04, 0.04, 1.9), R)                   # wall handrails
        for z in (-0.95, 0.0, 0.8):
            b.ubox((s * 0.97, 1.35, z), (0.08, 0.04, 0.04), R)
        # stowage bags and boxes on the side walls
        b.ubox((s * 1.05, 0.75, -0.6), (0.3, 0.45, 0.5), M["Bag"])
        b.ubox((s * 1.08, 1.75, -0.4), (0.22, 0.3, 0.7), M["Rack"])
        b.ubox((s * 1.0, 0.75, 0.35), (0.28, 0.5, 0.5), M["Rack"])
    hull = b.finish(coll, bevel=0.004)
    strips = st.finish(coll, bevel=0)
    g = UB("Glass")
    g.ubox((0, (WY0 + WY1) / 2, FZ + 0.03), (2 * WX, WY1 - WY0, 0.01), M["Glass"])
    glass = g.finish(coll, bevel=0)
    return [hull, strips, glass]


# ------------------------------------------------------------------ preview renders
def preview(objs, name, loc, look, lens=50):
    os.makedirs(PREVIEW, exist_ok=True)
    scn = bpy.context.scene
    for o in coll_all():
        o.hide_render = o not in objs
    cam = bpy.data.objects.get("DOP_Cam") or bpy.data.objects.new("DOP_Cam", bpy.data.cameras.new("DOP_Cam"))
    if cam.name not in scn.collection.objects:
        scn.collection.objects.link(cam)
    key = bpy.data.objects.get("DOP_Key") or bpy.data.objects.new("DOP_Key", bpy.data.lights.new("DOP_Key", 'SUN'))
    if key.name not in scn.collection.objects:
        scn.collection.objects.link(key)
    key.data.energy = 3.5
    key.rotation_euler = Euler((math.radians(55), 0, math.radians(35)))
    cam.data.lens = lens
    cam.data.clip_start = 0.01
    cam.location = u(loc)
    d = u(look) - u(loc)
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scn.camera = cam
    eng = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    scn.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
    scn.render.resolution_x, scn.render.resolution_y = 800, 600
    scn.world = scn.world or bpy.data.worlds.new("World")
    scn.world.use_nodes = False
    scn.world.color = (0.08, 0.09, 0.11)
    scn.render.filepath = os.path.join(PREVIEW, name + ".png")
    bpy.ops.render.render(write_still=True)


def coll_all():
    return list(bpy.data.collections[COLL].objects)


def build():
    os.makedirs(OUT, exist_ok=True)
    materials()
    coll = get_collection()
    for ob in bpy.context.scene.objects:
        if ob.users_collection and ob.users_collection[0].name != COLL:
            ob.hide_render = True
    made = {
        "RivetGun": rivet_gun(coll),
        "PowerCell": power_cell(coll),
        "Filter": co2_filter(coll),
        "Stalker": [stalker_pose(coll, k) for k in range(3)],
        "Cockpit": cockpit(coll),
    }
    report = []
    only = [k for k in os.environ.get("DO_ONLY", "").split(",") if k]
    for key, objs in made.items():
        if only and key not in only:
            continue
        export(objs, f"DO_{key}.fbx")
        report.append(f"{key}: {sum(len(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.polygons) for o in objs)} faces")
    if only:
        return report
    # previews
    preview(made["RivetGun"], "gun", (0.35, 0.18, 0.15), (0, 0, 0.03), 50)
    preview(made["PowerCell"] + made["Filter"], "cell_filter", (0.12, 0.12, -0.6), (0.06, 0, 0), 50)
    st = made["Stalker"]
    for i, o in enumerate(st):
        o.location = u((i * 1.3 - 1.3, 0, 0))
    preview(st, "stalker", (0.0, 1.4, 4.2), (0, 1.1, 0), 40)
    preview([st[1]], "stalker_side", (3.4, 1.3, 0.3), (0, 1.1, 0.3), 45)
    for o in st:
        o.location = (0, 0, 0)
    preview(made["Cockpit"], "cockpit", (0.0, 1.6, -0.3), (0, 1.2, 1.2), 14)
    preview(made["Cockpit"], "cockpit_back", (0.0, 1.6, 0.6), (0, 1.0, -1.2), 14)
    # spread out in the viewport for the user
    made["PowerCell"][0].location = u((0.5, 0, 0))
    made["Filter"][0].location = u((0.8, 0, 0))
    for o in made["Cockpit"]:
        o.location = u((4.0, 0, 0))
    return report


print("\n".join(build()))
