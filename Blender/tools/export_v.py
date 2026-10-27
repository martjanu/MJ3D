
import bpy, os
ART = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Chapter5"
def export_v(rig_name, npc, rename):
    for a, b in rename.items():
        for m in list(bpy.data.materials):
            if m.name == a or m.name.startswith(a + "."): m.name = b
    rig = bpy.data.objects[rig_name]
    if rig.animation_data: rig.animation_data.action = None
    for pb in rig.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.rotation_euler = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.ops.object.select_all(action='DESELECT')
    objs = [rig] + [o for o in bpy.data.objects if o.parent == rig]
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, "V_" + npc + ".fbx"), use_selection=True,
        object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, path_mode='COPY', embed_textures=False)
    return sorted({s.material.name for o in objs if o.type == 'MESH' for s in o.material_slots if s.material})
def save_tex(img_name, npc):
    img = bpy.data.images[img_name]
    p = os.path.join(ART, "Textures", "vm_" + npc + ".png")
    img.filepath_raw = p; img.file_format = 'PNG'; img.save()
