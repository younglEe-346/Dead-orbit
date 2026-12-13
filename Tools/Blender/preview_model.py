"""Render a quick 3/4 preview of an FBX/GLB with its diffuse texture.
blender -b --factory-startup -P preview_model.py -- <model> <diffuse.png or -> <out.png>
Prints triangle count and bounding box size (Blender units)."""
import bpy, sys, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
model, tex, out = argv[0], argv[1], argv[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
if model.lower().endswith(".fbx"):
    bpy.ops.import_scene.fbx(filepath=model)
else:
    bpy.ops.import_scene.gltf(filepath=model)
objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
tris = 0
mn = Vector((1e9,) * 3); mx = Vector((-1e9,) * 3)
for o in objs:
    o.data.calc_loop_triangles()
    tris += len(o.data.loop_triangles)
    for v in o.data.vertices:
        w = o.matrix_world @ v.co
        mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
size = mx - mn
print("TRIS", tris, "SIZE", tuple(round(s, 4) for s in size))
if tex != "-":
    img = bpy.data.images.load(tex)
    mat = bpy.data.materials.new("prev"); mat.use_nodes = True
    nt = mat.node_tree; bsdf = nt.nodes["Principled BSDF"]
    ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = img
    nt.links.new(ti.outputs["Color"], bsdf.inputs["Base Color"])
    for o in objs:
        o.data.materials.clear(); o.data.materials.append(mat)
c = (mn + mx) / 2; r = max(size) or 1
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
bpy.context.scene.collection.objects.link(cam)
cam.location = c + Vector((1.6, -1.9, 1.1)) * r
d = c - cam.location
cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
bpy.context.scene.camera = cam
for i, (rot, e) in enumerate([((50, 0, 30), 3.0), ((120, 0, 200), 1.5)]):
    l = bpy.data.objects.new("sun%d" % i, bpy.data.lights.new("sun%d" % i, "SUN"))
    l.data.energy = e; l.rotation_euler = [math.radians(a) for a in rot]
    bpy.context.scene.collection.objects.link(l)
w = bpy.data.worlds.new("w"); w.color = (0.08, 0.08, 0.1); bpy.context.scene.world = w
s = bpy.context.scene
s.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
s.render.resolution_x = s.render.resolution_y = 640
s.render.filepath = out
bpy.ops.render.render(write_still=True)
