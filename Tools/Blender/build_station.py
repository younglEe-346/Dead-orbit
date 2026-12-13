"""
Dead Orbit - station module generator for Blender 5.x.
Builds every station module procedurally and exports one FBX per module to
Assets/DeadOrbit/Models. Re-running it rebuilds everything (only the objects
inside the "DeadOrbit" collection are touched).

Conventions (Blender, Z up): each module is centred on the origin, its long axis
is X, the floor is at z = 0. Unity places the modules (see StationLayout.cs).
"""
import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix

OUT = r"C:/Users/soula/VR_01/Assets/DeadOrbit/Models"
W, H, T = 2.8, 2.6, 0.12          # corridor inner width, inner height, wall thickness
HUB = 3.4                          # hub inner size (square)
DOOR_W, DOOR_H = 1.2, 2.05         # hatchway opening
RACK_D = 0.06                      # how far racks stand out from the wall
COLL = "DeadOrbit"

# ---------------------------------------------------------------- materials
def mat(name, rgb, rough=0.55, metal=0.0, emit=0.0, alpha=1.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Alpha"].default_value = alpha
    if emit > 0:
        b.inputs["Emission Color"].default_value = (*rgb, 1)
        b.inputs["Emission Strength"].default_value = emit
    m.diffuse_color = (*rgb, alpha)
    return m

M = {}
def make_materials():
    M["Panel"] = mat("DO_Panel", (0.80, 0.80, 0.76))
    M["Rack"]  = mat("DO_Rack",  (0.56, 0.58, 0.60), 0.5)
    M["Dark"]  = mat("DO_Dark",  (0.09, 0.09, 0.10), 0.45)
    M["Floor"] = mat("DO_Floor", (0.21, 0.22, 0.24), 0.75)
    M["Rail"]  = mat("DO_Rail",  (0.82, 0.62, 0.18), 0.4)
    M["Blue"]  = mat("DO_AccentBlue", (0.10, 0.24, 0.55), 0.5)
    M["Red"]   = mat("DO_AccentRed",  (0.62, 0.07, 0.05), 0.5)
    M["Bag"]   = mat("DO_CargoBag", (0.86, 0.84, 0.74), 0.9)
    M["Metal"] = mat("DO_Metal", (0.72, 0.72, 0.74), 0.35, 1.0)
    M["Light"] = mat("DO_LightPanel", (1.0, 0.96, 0.88), 0.5, 0.0, 4.0)
    M["Screen"]= mat("DO_Screen", (0.10, 0.45, 0.85), 0.3, 0.0, 1.5)
    M["Glass"] = mat("DO_Glass", (0.55, 0.75, 0.95), 0.05, 0.0, 0.0, 0.25)

# ---------------------------------------------------------------- mesh builder
class Builder:
    """Collects boxes / cylinders / beams into one bmesh with material slots."""
    def __init__(self, name):
        self.name, self.bm, self.mats = name, bmesh.new(), []

    def _mi(self, m):
        if m not in self.mats:
            self.mats.append(m)
        return self.mats.index(m)

    def _paint(self, verts, m):
        idx = self._mi(m)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = idx

    def box(self, c, s, m):
        mtx = Matrix.Translation(Vector(c)) @ Matrix.Diagonal((s[0], s[1], s[2], 1))
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=mtx)
        self._paint(r["verts"], m)

    def beam(self, p1, p2, w, h, m):
        p1, p2 = Vector(p1), Vector(p2)
        d = p2 - p1
        q = d.to_track_quat('X', 'Z')
        mtx = Matrix.Translation((p1 + p2) / 2) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((d.length, w, h, 1))
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=mtx)
        self._paint(r["verts"], m)

    def cyl(self, p1, p2, r, m, seg=12, inward=False):
        p1, p2 = Vector(p1), Vector(p2)
        d = p2 - p1
        q = d.to_track_quat('Z', 'Y')
        mtx = Matrix.Translation((p1 + p2) / 2) @ q.to_matrix().to_4x4()
        res = bmesh.ops.create_cone(self.bm, cap_ends=not inward, cap_tris=False, segments=seg,
                                    radius1=r, radius2=r, depth=d.length, matrix=mtx)
        self._paint(res["verts"], m)
        if inward:
            faces = list({f for v in res["verts"] for f in v.link_faces})
            bmesh.ops.reverse_faces(self.bm, faces=faces)

    def poly(self, pts, m, solid=0.0):
        vs = [self.bm.verts.new(Vector(p)) for p in pts]
        f = self.bm.faces.new(vs)
        f.material_index = self._mi(m)
        if solid:
            bmesh.ops.solidify(self.bm, geom=[f], thickness=solid)
            self._paint(vs, m)

    def finish(self, coll, bevel=0.006):
        # box-projected UVs at world scale (1 UV unit = 1 m), so tiling textures keep the same size everywhere
        uv = self.bm.loops.layers.uv.verify()
        self.bm.normal_update()
        for f in self.bm.faces:
            f.smooth = True
            n = f.normal
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for loop in f.loops:
                p = loop.vert.co
                if az >= ax and az >= ay:
                    loop[uv].uv = (p.x, p.y)
                elif ax >= ay:
                    loop[uv].uv = (p.y, p.z)
                else:
                    loop[uv].uv = (p.x, p.z)
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(self.name, me)
        coll.objects.link(ob)
        if bevel > 0:
            bv = ob.modifiers.new("Bevel", "BEVEL")
            bv.width, bv.segments, bv.limit_method, bv.harden_normals = bevel, 1, 'ANGLE', True
        wn = ob.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
        wn.keep_sharp = True
        return ob

# ---------------------------------------------------------------- pieces
def wall_x(b, x, y0, y1, open_door, inner_dir, mat_wall):
    """Bulkhead perpendicular to X at x (outer face), spanning y0..y1, optional hatchway."""
    cx = x + inner_dir * T / 2          # x = outer face; inner_dir = +1 if the room is towards +x
    span = y1 - y0
    zc, zs = H / 2, H + 2 * T
    if not open_door:
        b.box((cx, (y0 + y1) / 2, zc), (T, span, zs), mat_wall)
        return
    side = (span - DOOR_W) / 2
    b.box((cx, y0 + side / 2, zc), (T, side, zs), mat_wall)
    b.box((cx, y1 - side / 2, zc), (T, side, zs), mat_wall)
    top = H + T - DOOR_H
    b.box((cx, 0, DOOR_H + top / 2), (T, DOOR_W, top), mat_wall)
    # hatch frame (stands out on both sides of the wall)
    fd, fw = T + 0.08, 0.07
    b.box((cx, -DOOR_W / 2 - fw / 2, DOOR_H / 2), (fd, fw, DOOR_H), M["Rail"])
    b.box((cx,  DOOR_W / 2 + fw / 2, DOOR_H / 2), (fd, fw, DOOR_H), M["Rail"])
    b.box((cx, 0, DOOR_H + fw / 2), (fd, DOOR_W + 2 * fw, fw), M["Rail"])
    b.box((cx, 0, 0.02), (fd, DOOR_W, 0.04), M["Metal"])               # threshold
    # label plate above the hatch (module name is added in Unity)
    b.box((cx + inner_dir * (T / 2 + 0.01), 0, DOOR_H + 0.22), (0.02, 0.9, 0.22), M["Blue"])


def wall_y(b, y, x0, x1, open_door, inner_dir, mat_wall):
    """Same as wall_x but perpendicular to Y (used by the hubs)."""
    cy = y + inner_dir * T / 2
    span = x1 - x0
    zc, zs = H / 2, H + 2 * T
    if not open_door:
        b.box(((x0 + x1) / 2, cy, zc), (span, T, zs), mat_wall)
        return
    side = (span - DOOR_W) / 2
    b.box((x0 + side / 2, cy, zc), (side, T, zs), mat_wall)
    b.box((x1 - side / 2, cy, zc), (side, T, zs), mat_wall)
    top = H + T - DOOR_H
    b.box((0, cy, DOOR_H + top / 2), (DOOR_W, T, top), mat_wall)
    fd, fw = T + 0.08, 0.07
    b.box((-DOOR_W / 2 - fw / 2, cy, DOOR_H / 2), (fw, fd, DOOR_H), M["Rail"])
    b.box(( DOOR_W / 2 + fw / 2, cy, DOOR_H / 2), (fw, fd, DOOR_H), M["Rail"])
    b.box((0, cy, DOOR_H + fw / 2), (DOOR_W + 2 * fw, fd, fw), M["Rail"])
    b.box((0, cy, 0.02), (DOOR_W, fd, 0.04), M["Metal"])
    b.box((0, cy + inner_dir * (T / 2 + 0.01), DOOR_H + 0.22), (0.9, 0.02, 0.22), M["Blue"])


def floor_and_ceiling(b, x0, x1, y0, y1, light_every=1.6):
    sx, sy = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    b.box((cx, cy, -T / 2), (sx + 2 * T, sy + 2 * T, T), M["Floor"])
    b.box((cx, cy, H + T / 2), (sx + 2 * T, sy + 2 * T, T), M["Panel"])
    # floor plate seams + centre walkway strip
    n = max(1, int(sx / 1.0))
    for i in range(1, n):
        x = x0 + i * sx / n
        b.box((x, cy, 0.004), (0.025, sy, 0.008), M["Dark"])
    b.box((cx, cy, 0.006), (sx, 0.5, 0.012), M["Metal"])
    # ceiling light panels
    k = max(1, round(sx / light_every))
    for i in range(k):
        x = x0 + (i + 0.5) * sx / k
        b.box((x, cy, H - 0.02), (0.85, 0.32, 0.04), M["Light"])
        b.box((x, cy, H - 0.005), (0.95, 0.42, 0.01), M["Dark"])


def rack_details(b, rnd, xc, w, s, z0, z1):
    """Random equipment on one rack. s = +1 wall at +y, -1 wall at -y."""
    face = s * (W / 2 - RACK_D)                     # rack front face (y)
    def y_at(depth):
        return face - s * depth / 2
    kind = rnd.choice(["panel", "drawers", "cargo", "vent", "screen", "panel", "drawers"])
    zm = (z0 + z1) / 2
    if kind == "panel":
        b.box((xc, y_at(0.02), zm + 0.2), (w * 0.8, 0.02, 0.7), M["Dark"])
        for i in range(rnd.randint(3, 6)):
            b.box((xc - w * 0.3 + i * w * 0.12, y_at(0.05), zm + 0.2), (0.05, 0.05, 0.05), M["Metal"])
        b.box((xc, y_at(0.01), zm - 0.45), (w * 0.6, 0.01, 0.08), M["Blue"])
    elif kind == "drawers":
        rows = rnd.randint(3, 5)
        hgt = (z1 - z0 - 0.3) / rows
        for r in range(rows):
            z = z0 + 0.15 + (r + 0.5) * hgt
            b.box((xc, y_at(0.03), z), (w * 0.85, 0.03, hgt * 0.85), M["Rack"])
            b.box((xc, y_at(0.06), z), (0.18, 0.03, 0.025), M["Metal"])
    elif kind == "cargo":
        for r in range(rnd.randint(2, 3)):
            z = z0 + 0.35 + r * 0.55
            b.box((xc + rnd.uniform(-0.05, 0.05), y_at(0.22), z), (w * 0.75, 0.4, 0.45), M["Bag"])
            b.box((xc, y_at(0.43), z), (w * 0.4, 0.02, 0.05), M["Blue"])
    elif kind == "vent":
        for i in range(8):
            b.box((xc, y_at(0.015), zm - 0.4 + i * 0.1), (w * 0.7, 0.015, 0.035), M["Dark"])
        b.box((xc, y_at(0.01), zm + 0.55), (0.12, 0.01, 0.12), M["Red"])
    elif kind == "screen":
        b.box((xc, y_at(0.03), zm + 0.25), (w * 0.55, 0.03, 0.4), M["Dark"])
        b.box((xc, y_at(0.04), zm + 0.25), (w * 0.48, 0.01, 0.33), M["Screen"])
        b.box((xc, y_at(0.12), zm - 0.1), (w * 0.55, 0.22, 0.03), M["Dark"])   # keyboard shelf


def side_wall(b, rnd, x0, x1, s):
    """Long wall at y = s*W/2 with a row of racks, handrail and cable runs."""
    b.box(((x0 + x1) / 2, s * (W / 2 + T / 2), H / 2), (x1 - x0, T, H), M["Panel"])
    usable = (x1 - x0) - 0.2
    n = max(1, round(usable / 1.05))
    w = usable / n
    z0, z1 = 0.2, H - 0.35
    for i in range(n):
        xc = x0 + 0.1 + (i + 0.5) * w
        b.box((xc, s * (W / 2 - RACK_D / 2), (z0 + z1) / 2), (w - 0.035, RACK_D, z1 - z0), M["Rack"])
        rack_details(b, rnd, xc, w - 0.06, s, z0, z1)
    # kick plate + top ceiling panel
    b.box(((x0 + x1) / 2, s * (W / 2 - 0.04), 0.1), (x1 - x0, 0.08, 0.2), M["Dark"])
    b.box(((x0 + x1) / 2, s * (W / 2 - 0.3), H - 0.06), (x1 - x0, 0.6, 0.12), M["Rack"])
    # handrail with stand-offs
    yr = s * (W / 2 - RACK_D - 0.09)
    b.cyl((x0 + 0.15, yr, 1.05), (x1 - 0.15, yr, 1.05), 0.022, M["Rail"], 10)
    k = max(2, int((x1 - x0) / 1.2) + 1)
    for i in range(k):
        x = x0 + 0.2 + i * (x1 - x0 - 0.4) / (k - 1)
        b.box((x, s * (W / 2 - RACK_D - 0.045), 1.05), (0.03, 0.09, 0.03), M["Rail"])
    # cable bundles along the ceiling corner
    yc = s * (W / 2 - 0.1)
    b.cyl((x0, yc, H - 0.16), (x1, yc, H - 0.16), 0.035, M["Dark"], 8)
    b.cyl((x0, yc - s * 0.07, H - 0.2), (x1, yc - s * 0.07, H - 0.2), 0.02, M["Blue"], 8)


# ---------------------------------------------------------------- modules
def corridor(name, L, open_neg=True, open_pos=True, seed=1, coll=None):
    rnd = random.Random(seed)
    b = Builder(name)
    xi0, xi1 = -L / 2 + T, L / 2 - T                 # inner extents
    floor_and_ceiling(b, xi0, xi1, -W / 2, W / 2)
    side_wall(b, rnd, xi0, xi1, -1)
    side_wall(b, rnd, xi0, xi1, +1)
    wall_x(b, -L / 2, -W / 2 - T, W / 2 + T, open_neg, +1, M["Panel"])
    wall_x(b,  L / 2, -W / 2 - T, W / 2 + T, open_pos, -1, M["Panel"])
    return b.finish(coll)


def hub(name, openings, coll=None):
    """openings: set of '+x', '-x', '+y', '-y'."""
    b = Builder(name)
    h = HUB / 2
    floor_and_ceiling(b, -h, h, -h, h, light_every=1.7)
    b.box((0, 0, H - 0.02), (0.9, 0.9, 0.04), M["Light"])
    wall_x(b, -h - T, -h - T, h + T, '-x' in openings, +1, M["Panel"])
    wall_x(b,  h + T, -h - T, h + T, '+x' in openings, -1, M["Panel"])
    wall_y(b, -h - T, -h, h, '-y' in openings, +1, M["Panel"])
    wall_y(b,  h + T, -h, h, '+y' in openings, -1, M["Panel"])
    # corner columns with handrails and stowage
    for sx in (-1, 1):
        for sy in (-1, 1):
            cx, cy = sx * (h - 0.25), sy * (h - 0.25)
            b.box((cx, cy, H / 2), (0.5, 0.5, H), M["Rack"])
            b.box((cx - sx * 0.26, cy, 1.4), (0.02, 0.4, 0.5), M["Dark"])
            b.cyl((cx - sx * 0.3, cy - sy * 0.3, 0.6), (cx - sx * 0.3, cy - sy * 0.3, 1.9), 0.02, M["Rail"], 8)
    return b.finish(coll)


def capsule(name, coll=None):
    """Return capsule cabin: cylinder along X, open hatch at -x, couches at +x."""
    b = Builder(name)
    L, R, zc = 2.8, 1.3, 1.2
    b.cyl((-L / 2, 0, zc), (L / 2, 0, zc), R, M["Panel"], 20, inward=True)
    b.box((0, 0, -0.06), (L, 2.2, 0.12), M["Floor"])
    # far end dome-ish plate + control panel
    b.box((L / 2 + 0.05, 0, zc), (0.1, 2.7, 2.7), M["Panel"])
    b.box((L / 2 - 0.08, 0, 1.45), (0.1, 1.4, 0.6), M["Dark"])
    for i, y in enumerate((-0.45, 0.0, 0.45)):
        b.box((L / 2 - 0.14, y, 1.47), (0.02, 0.36, 0.26), M["Screen"])
    for y in (-0.55, 0.55):
        b.box((L / 2 - 0.16, y, 1.0), (0.05, 0.3, 0.12), M["Metal"])
    # two couches only, pushed to the sides, so the middle is a clear aisle to the launch panel
    for y in (-0.85, 0.85):
        b.box((0.45, y, 0.35), (0.7, 0.5, 0.12), M["Dark"])
        b.beam((0.1, y, 0.4), (-0.1, y, 1.2), 0.5, 0.1, M["Dark"])
        b.box((0.45, y, 0.42), (0.6, 0.4, 0.04), M["Blue"])
    # structural ribs: heavy frames round the hull, the way an escape capsule is braced
    for x in (-1.1, -0.35, 0.4, 1.15):
        b.cyl((x, 0, zc), (x + 0.07, 0, zc), R - 0.04, M["Rack"], 20, inward=True)
        b.cyl((x + 0.01, 0, zc), (x + 0.06, 0, zc), R - 0.05, M["Rail"], 20, inward=True) if x == 0.4 else None
    # entry wall with hatchway at -x
    wall_x(b, -L / 2 - T, -1.4, 1.4, True, +1, M["Panel"])
    # a real porthole on each side: thick bolted frame, recessed, with a heavy dark inner ring
    for side in (-1, 1):
        ang = math.radians(22)
        n = Vector((0, side * math.cos(ang), math.sin(ang)))            # outward normal
        c = Vector((0.2, 0, zc)) + n * (R - 0.0)
        u = Vector((1, 0, 0)); v = n.cross(u).normalized()
        b.cyl(c + n * 0.01, c - n * 0.11, 0.36, M["Metal"], 24)           # outer frame
        b.cyl(c - n * 0.10, c - n * 0.15, 0.29, M["Dark"], 24)            # inner ring
        b.cyl(c - n * 0.00, c - n * 0.09, 0.22, M["Glass"], 24)           # thick glass
        for i in range(10):
            a = i * 2 * math.pi / 10
            pos = c - n * 0.115 + (u * math.cos(a) + v * math.sin(a)) * 0.325
            b.cyl(pos, pos - n * 0.03, 0.018, M["Rail"], 6)               # bolt heads
    # hazard stripe and evac marker above the aisle (amber/red bars)
    for i in range(7):
        b.box((-0.3 + i * 0.1, 0, 2.38), (0.05, 0.5, 0.03), M["Rail"] if i % 2 == 0 else M["Dark"])
    b.box((L / 2 - 0.12, 0, 0.55), (0.06, 1.2, 0.35), M["Red"])         # emergency release housing under the panel
    return b.finish(coll)


def cupola(name, coll=None):
    """Observation dome. Base flange at x=0 (attaches to a corridor end), dome towards +x.
    Returns (frame, glass, [shutters])."""
    zc, R0, R1, D = 1.3, 1.25, 0.72, 0.85
    def ring(r, x, ang0=0.0):
        return [Vector((x, r * math.cos(ang0 + i * math.pi / 3), zc + r * math.sin(ang0 + i * math.pi / 3))) for i in range(6)]
    base, top = ring(R0, 0.0), ring(R1, D)
    fb = Builder(name)
    # flange: fills the corridor end around the hexagon
    hw, z0, z1 = W / 2 + T, -T, H + T
    def rect_hit(a):
        c, s = math.cos(a), math.sin(a)
        tx = hw / abs(c) if abs(c) > 1e-6 else 1e9
        tz = ((z1 - zc) if s > 0 else (zc - z0)) / abs(s) if abs(s) > 1e-6 else 1e9
        t = min(tx, tz)
        return Vector((0.0, t * c, zc + t * s))
    def hex_hit(a):
        sector = int((a % (2 * math.pi)) // (math.pi / 3))
        a0, a1 = sector * math.pi / 3, (sector + 1) * math.pi / 3
        p0 = Vector((R0 * math.cos(a0), R0 * math.sin(a0)))
        p1 = Vector((R0 * math.cos(a1), R0 * math.sin(a1)))
        d = Vector((math.cos(a), math.sin(a)))
        e = p1 - p0
        den = d.x * e.y - d.y * e.x
        t = (p0.x * e.y - p0.y * e.x) / den
        return Vector((0.0, t * d.x, zc + t * d.y))
    corners = [math.atan2(z1 - zc, hw), math.atan2(z1 - zc, -hw), math.atan2(z0 - zc, -hw), math.atan2(z0 - zc, hw)]
    angs = sorted({round(i * math.pi / 3, 6) for i in range(6)} | {round(a % (2 * math.pi), 6) for a in corners})
    for i in range(len(angs)):
        a, a2 = angs[i], angs[(i + 1) % len(angs)]
        if a2 <= a:
            a2 += 2 * math.pi
        fb.poly([rect_hit(a), rect_hit(a2), hex_hit(a2 - 1e-5), hex_hit(a + 1e-5)], M["Panel"], solid=0.08)
    # frame beams
    for i in range(6):
        j = (i + 1) % 6
        fb.beam(base[i], base[j], 0.12, 0.12, M["Metal"])
        fb.beam(top[i], top[j], 0.1, 0.1, M["Metal"])
        fb.beam(base[i], top[i], 0.1, 0.1, M["Metal"])
    fb.box((D + 0.02, 0, zc), (0.04, 0.2, 0.2), M["Metal"])
    frame = fb.finish(coll, bevel=0.004)
    # glass: 6 side trapezoids + top hexagon
    gb = Builder(name + "_Glass")
    for i in range(6):
        j = (i + 1) % 6
        gb.poly([base[i], base[j], top[j], top[i]], M["Glass"])
    gb.poly(list(reversed(top)), M["Glass"])
    glass = gb.finish(coll, bevel=0)
    # shutters (separate objects, origin at their centre; Unity animates them open)
    shutters = []
    for i in range(7):
        sb = Builder(f"{name}_Shutter_{i}")
        if i < 6:
            j = (i + 1) % 6
            quad = [base[i], base[j], top[j], top[i]]
        else:
            quad = top
        c = sum(quad, Vector()) / len(quad)
        n = (c - Vector((D * 0.4, 0, zc))).normalized()
        pts = [c + (p - c) * 0.93 + n * 0.06 - c for p in quad]
        sb.poly(pts, M["Rack"], solid=0.03)
        ob = sb.finish(coll, bevel=0)
        ob.location = c
        shutters.append(ob)
    return frame, glass, shutters


def hatch_door(name, coll=None):
    """Hatch door, origin on the hinge (left edge, floor level). Opening is DOOR_W x DOOR_H."""
    b = Builder(name)
    w, h, d = DOOR_W - 0.03, DOOR_H - 0.03, 0.07
    b.box((0, w / 2, h / 2), (d, w, h), M["Rack"])
    b.box((0, w / 2, h / 2), (d + 0.02, w - 0.2, h - 0.2), M["Panel"])
    for sx in (-1, 1):
        b.cyl((sx * 0.02, w / 2, 1.45), (sx * 0.06, w / 2, 1.45), 0.17, M["Metal"], 16)
        b.cyl((sx * 0.06, w / 2, 1.45), (sx * 0.065, w / 2, 1.45), 0.13, M["Glass"], 16)
        b.box((sx * 0.08, w - 0.15, 1.0), (0.05, 0.05, 0.4), M["Rail"])
        b.box((sx * 0.05, w - 0.15, 1.18), (0.05, 0.05, 0.05), M["Rail"])
        b.box((sx * 0.05, w - 0.15, 0.82), (0.05, 0.05, 0.05), M["Rail"])
        b.box((sx * 0.045, w / 2, 0.35), (0.01, w * 0.6, 0.06), M["Red"])
    for z in (0.3, h - 0.3):
        b.cyl((0, -0.02, z - 0.1), (0, -0.02, z + 0.1), 0.035, M["Metal"], 10)
    return b.finish(coll)


# ---------------------------------------------------------------- run
def get_collection():
    coll = bpy.data.collections.get(COLL)
    if coll:
        for ob in list(coll.objects):
            bpy.data.objects.remove(ob, do_unlink=True)
    else:
        coll = bpy.data.collections.new(COLL)
        bpy.context.scene.collection.children.link(coll)
    for me in [m for m in bpy.data.meshes if m.users == 0]:
        bpy.data.meshes.remove(me)
    return coll


def export(objs, filename):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, filename), use_selection=True,
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='OFF',
        object_types={'MESH', 'EMPTY'}, add_leaf_bones=False, bake_anim=False,
        path_mode='STRIP')


def build():
    os.makedirs(OUT, exist_ok=True)
    make_materials()
    coll = get_collection()
    for ob in bpy.context.scene.objects:          # hide the user's own objects, never delete them
        if ob.name not in coll.objects:
            ob.hide_set(True)
    made = {}
    made["Capsule"]     = [capsule("Mod_Capsule", coll)]
    made["Airlock"]     = [corridor("Mod_Airlock", 5.0, seed=11, coll=coll)]
    made["Hub1"]        = [hub("Mod_Hub1", {'-x', '+x', '+y', '-y'}, coll)]   # side doors: Medical bay, Comms
    made["Power"]       = [corridor("Mod_Power", 6.0, seed=21, coll=coll)]
    made["LifeSupport"] = [corridor("Mod_LifeSupport", 6.0, seed=31, coll=coll)]
    made["Hub2"]        = [hub("Mod_Hub2", {'-x', '+x', '+y', '-y'}, coll)]
    made["Robotics"]    = [corridor("Mod_Robotics", 6.0, open_pos=False, seed=41, coll=coll)]
    made["Crew"]        = [corridor("Mod_Crew", 5.0, open_pos=False, seed=51, coll=coll)]
    made["Medbay"]      = [corridor("Mod_Medbay", 5.0, open_pos=False, seed=71, coll=coll)]
    made["Comms"]       = [corridor("Mod_Comms", 5.0, open_pos=False, seed=81, coll=coll)]
    made["CupolaNeck"]  = [corridor("Mod_CupolaNeck", 1.6, open_pos=True, seed=61, coll=coll)]
    f, g, sh = cupola("Mod_Cupola", coll)
    made["Cupola"]      = [f, g] + sh
    made["Hatch"]       = [hatch_door("Prop_Hatch", coll)]
    report = []
    only = [k for k in os.environ.get("DO_ONLY", "").split(",") if k]   # e.g. DO_ONLY=Hub1,Medbay,Comms
    for key, objs in made.items():
        if only and key not in only:
            continue
        export(objs, f"DO_{key}.fbx")
        report.append(f"{key}: {sum(len(o.data.polygons) for o in objs)} faces")
    # spread the modules out in the viewport so the user can see them
    x = 0.0
    for key, objs in made.items():
        dx = x - objs[0].location.x
        for o in objs:
            o.location.x += dx
        x += 7.5
    bpy.ops.object.select_all(action='DESELECT')
    return report


print("\n".join(build()))
