"""GLB (Hyper3D) -> FBX + base color PNG for Unity, plus a preview render. args: src.glb out_dir name"""
import bpy, sys, math, mathutils, os
src, outd, name = sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
tris=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes)
# base color image
for img in bpy.data.images:
    if img.size[0] > 0:
        print("IMG", img.name, tuple(img.size))
saved=False
for o in meshes:
    for m in o.data.materials:
        if not m or not m.use_nodes: continue
        for n in m.node_tree.nodes:
            if n.type=='BSDF_PRINCIPLED':
                l=n.inputs['Base Color'].links
                if l and l[0].from_node.type=='TEX_IMAGE' and not saved:
                    img=l[0].from_node.image
                    img.filepath_raw=os.path.join(outd, name+"_Albedo.png"); img.file_format='PNG'; img.save(); saved=True
mn=mathutils.Vector((1e9,)*3); mx=-mn
for o in meshes:
    for v in o.bound_box:
        w=o.matrix_world@mathutils.Vector(v); mn=mathutils.Vector(map(min,mn,w)); mx=mathutils.Vector(map(max,mx,w))
print("TRIS",tris,"BOUNDS",tuple(round(x,3) for x in mn),tuple(round(x,3) for x in mx),"ALBEDO",saved)
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(outd,name+".fbx"), use_selection=True, object_types={'MESH','EMPTY'},
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, path_mode='STRIP', axis_forward='-Z', axis_up='Y')
# preview
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x=900; sc.render.resolution_y=700
w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0.05,0.06,0.08,1)
for i,(ang,e) in enumerate([(30,4),(200,2)]):
    L=bpy.data.lights.new("l%d"%i,'SUN'); L.energy=e; ob=bpy.data.objects.new("l%d"%i,L); sc.collection.objects.link(ob); ob.rotation_euler=(math.radians(55),0,math.radians(ang))
cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co
c=(mn+mx)/2; size=max((mx-mn).x,(mx-mn).y,(mx-mn).z); cam.type='ORTHO'; cam.ortho_scale=size*1.3
for vn,ang in [("front",0),("side",70)]:
    a=math.radians(ang); r=size*3
    co.location=(c.x+r*math.sin(a), c.y-r*math.cos(a), c.z+size*0.6)
    co.rotation_euler=(mathutils.Vector(c)-co.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.path.join(outd,name+"_preview_%s.png"%vn); bpy.ops.render.render(write_still=True)
