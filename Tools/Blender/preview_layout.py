"""Assemble the exported modules in their station layout (Blender preview only)
and render two preview images. Layout numbers match StationLayout in Unity."""
import bpy, math
from mathutils import Vector, Matrix, Euler

T, HUBO = 0.12, 1.82            # wall thickness, hub outer half-size
LAYOUT = {                       # name: (x, y, rot_z_degrees)   Blender coords, X = main axis
    "Mod_Capsule":     (-1.52, 0.0, 180),
    "Mod_Airlock":     (2.5, 0.0, 0),
    "Mod_Hub1":        (6.82, 0.0, 0),
    "Mod_Power":       (11.64, 0.0, 0),
    "Mod_LifeSupport": (17.64, 0.0, 0),
    "Mod_Hub2":        (22.46, 0.0, 0),
    "Mod_Robotics":    (27.28, 0.0, 0),
    "Mod_Crew":        (22.46, 4.32, 90),
    "Mod_CupolaNeck":  (22.46, -2.62, -90),
    "Mod_Cupola":      (22.46, -3.42, -90),
}

coll = bpy.data.collections["DeadOrbit"]
cup = bpy.data.objects["Mod_Cupola"]
cup_origin = cup.location.copy()
# cupola children keep their offset to the frame
followers = [o for o in coll.objects if o.name.startswith("Mod_Cupola_")]
rel = {o.name: o.location - cup_origin for o in followers}

for name, (x, y, rz) in LAYOUT.items():
    o = bpy.data.objects[name]
    o.location = Vector((x, y, 0))
    o.rotation_euler = Euler((0, 0, math.radians(rz)))
R = Matrix.Rotation(math.radians(-90), 3, 'Z')
for o in followers:
    o.location = cup.location + R @ rel[o.name]
    o.rotation_euler = Euler((0, 0, math.radians(-90)))
hatch = bpy.data.objects["Prop_Hatch"]
hatch.location = Vector((8.64 + 0.15, -0.6, 0))   # an open hatch in the hub1 -> power hatchway
hatch.rotation_euler = Euler((0, 0, math.radians(-100)))

# lighting for the preview
scn = bpy.context.scene
for n in ("DO_Sun", "DO_Cam", "DO_Fill"):
    if n in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)
sun = bpy.data.objects.new("DO_Sun", bpy.data.lights.new("DO_Sun", 'SUN'))
sun.data.energy = 3.0
sun.rotation_euler = Euler((math.radians(50), 0, math.radians(30)))
coll.objects.link(sun)
fill = bpy.data.objects.new("DO_Fill", bpy.data.lights.new("DO_Fill", 'POINT'))
fill.data.energy = 600
fill.location = Vector((11.6, 0, 2.2))
coll.objects.link(fill)
cam = bpy.data.objects.new("DO_Cam", bpy.data.cameras.new("DO_Cam"))
cam.data.lens = 16
coll.objects.link(cam)
scn.camera = cam
scn.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
scn.render.resolution_x, scn.render.resolution_y = 1280, 720
scn.world = scn.world or bpy.data.worlds.new("World")
scn.world.color = (0.02, 0.02, 0.03)

def shot(path, loc, rot_deg, lens):
    cam.location = Vector(loc)
    cam.rotation_euler = Euler([math.radians(a) for a in rot_deg])
    cam.data.lens = lens
    scn.render.filepath = path
    bpy.ops.render.render(write_still=True)

out = "C:/Users/soula/VR_01/Tools/Blender/"
shot(out + "preview_interior.png", (9.2, -0.6, 1.6), (88, 0, -88), 14)      # inside Power, looking down the station
fill.location = Vector((22.46, 0, 2.2))
shot(out + "preview_outside.png", (14.0, -24.0, 20.0), (55, 0, 18), 24)      # outside overview
print("rendered")
