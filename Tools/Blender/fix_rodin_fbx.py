import bpy, sys
a=sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=a[0])
print("ACTIONS",[x.name for x in bpy.data.actions])
bpy.ops.export_scene.fbx(filepath=a[1], object_types={'ARMATURE','MESH'}, apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, add_leaf_bones=False,
    use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
    path_mode='STRIP', axis_forward='-Z', axis_up='Y')
print("EXPORTED")
