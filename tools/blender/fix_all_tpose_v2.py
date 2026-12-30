
import bpy, mathutils, math, os

CHARS = [
    ("David", "/workspace/hwc-3d-models/work/characters/David.blend"),
    ("Clara", "/workspace/hwc-walk/characters/Clara.blend"),
    ("Milo",  "/workspace/hwc-3d-models/work/characters/Milo.blend"),
    ("Elias", "/workspace/hwc-3d-models/work/characters/Elias.blend"),
    ("Nora",  "/workspace/hwc-3d-models/work/characters/Nora.blend"),
]

OUT_DIR = "/workspace/hwc-walk2/chars"
os.makedirs(OUT_DIR, exist_ok=True)

def fix_character_tpose(cid, blend_in):
    bpy.ops.wm.open_mainfile(filepath=blend_in)
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']

    def jb(bone_a, bone_b):
        pts = []
        for m in meshes:
            if not any(k in m.name for k in ("Body", "Suit", "Boots", "Shoes")): continue
            va = m.vertex_groups.get(bone_a); vb = m.vertex_groups.get(bone_b)
            if not va or not vb: continue
            for v in m.data.vertices:
                wa = wb = 0.0
                for g in v.groups:
                    if g.group == va.index: wa = g.weight
                    elif g.group == vb.index: wb = g.weight
                if wa > 0.15 and wb > 0.15:
                    pts.append(m.matrix_world @ v.co)
        return sum(pts, mathutils.Vector())/len(pts) if pts else None

    def bcent(bone_name):
        pts = []
        for m in meshes:
            if not any(k in m.name for k in ("Body", "Suit", "Boots", "Shoes")): continue
            vg = m.vertex_groups.get(bone_name)
            if not vg: continue
            for v in m.data.vertices:
                for g in v.groups:
                    if g.group == vg.index and g.weight > 0.35:
                        pts.append(m.matrix_world @ v.co)
        return sum(pts, mathutils.Vector())/len(pts) if pts else None

    # Measure actual mesh joint positions
    arm_joints = {}
    leg_joints = {}
    for side in ("Left", "Right"):
        m_sh = jb(f"mixamorig:{side}Shoulder", f"mixamorig:{side}Arm")
        m_el = jb(f"mixamorig:{side}Arm", f"mixamorig:{side}ForeArm")
        m_wr = jb(f"mixamorig:{side}ForeArm", f"mixamorig:{side}Hand") or bcent(f"mixamorig:{side}Hand")
        m_md = bcent(f"mixamorig:{side}HandMiddle1")
        # Shoulder joint center sits ~3.5cm below top deltoid boundary (scaled by height)
        hscale = m_sh.z / 1.45
        sh = mathutils.Vector((m_sh.x, m_sh.y + 0.015 * hscale, m_sh.z - 0.035 * hscale))
        arm_joints[side] = (sh, m_el, m_wr, m_md, hscale)

        m_hip = jb("mixamorig:Hips", f"mixamorig:{side}UpLeg")
        m_kn = jb(f"mixamorig:{side}UpLeg", f"mixamorig:{side}Leg")
        m_an = jb(f"mixamorig:{side}Leg", f"mixamorig:{side}Foot")
        leg_joints[side] = (m_hip, m_kn, m_an)

    # Check Hips height vs actual mesh hip height
    l_hip = leg_joints["Left"][0]
    r_hip = leg_joints["Right"][0]
    b_hip_z = (arm.matrix_world @ arm.data.bones["mixamorig:LeftUpLeg"].head_local).z
    m_hip_z = 0.5 * (l_hip.z + r_hip.z) if (l_hip and r_hip) else b_hip_z
    print(f"  {cid:6s}: bone_hipZ={b_hip_z:.3f} mesh_hipZ={m_hip_z:.3f} shZ={arm_joints['Left'][0].z:.3f} elZ={arm_joints['Left'][1].z:.3f}")

    inv_arm = arm.matrix_world.inverted()

    # Step A: Align edit bones to sit inside the actual A-pose mesh!
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones

    # Scale spine/hips Z slightly if hips bone is far off from mesh hips (e.g. Milo!)
    sh_z = 0.5 * (arm_joints["Left"][0].z + arm_joints["Right"][0].z)
    if abs(b_hip_z - m_hip_z) > 0.04:
        # Proportionally remap Hips, Spine, Spine1, Spine2 to span [m_hip_z, sh_z]
        eb["mixamorig:Hips"].head.z = m_hip_z + 0.06 * (sh_z / 1.40)
        eb["mixamorig:Hips"].tail.z = m_hip_z + 0.14 * (sh_z / 1.40)
        spine_names = ["mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2"]
        z0 = m_hip_z + 0.10 * (sh_z / 1.40)
        z1 = sh_z + 0.03 * (sh_z / 1.40)
        for idx, sn in enumerate(spine_names):
            if sn in eb:
                eb[sn].head.z = z0 + (z1 - z0) * (idx / len(spine_names))
                eb[sn].tail.z = z0 + (z1 - z0) * ((idx + 1) / len(spine_names))

    for side in ("Left", "Right"):
        sh, elbow, wrist, mid, hscale = arm_joints[side]
        b_sh = eb[f"mixamorig:{side}Shoulder"]
        b_arm = eb[f"mixamorig:{side}Arm"]
        b_fore = eb[f"mixamorig:{side}ForeArm"]
        b_hand = eb[f"mixamorig:{side}Hand"]

        old_hand_head = b_hand.head.copy()
        old_mid = eb.get(f"mixamorig:{side}HandMiddle1")
        old_hand_dir = ((old_mid.head - old_hand_head) if old_mid else (b_hand.tail - old_hand_head)).normalized()

        sh_l = inv_arm @ sh
        el_l = inv_arm @ elbow
        wr_l = inv_arm @ wrist
        md_l = inv_arm @ mid

        # Position clavicle cleanly from upper chest to actual shoulder joint
        sgn = 1.0 if side == "Left" else -1.0
        b_sh.head = mathutils.Vector((sgn * 0.045 * hscale, sh_l.y, sh_l.z + 0.03 * hscale))
        b_sh.tail = sh_l
        b_arm.head = sh_l
        b_arm.tail = el_l
        b_fore.head = el_l
        b_fore.tail = wr_l
        b_hand.head = wr_l
        b_hand.tail = md_l

        new_hand_dir = (md_l - wr_l).normalized()
        q_hand = old_hand_dir.rotation_difference(new_hand_dir)
        for b in eb:
            if b.name.startswith(f"mixamorig:{side}Hand") and b.name != f"mixamorig:{side}Hand":
                b.head = wr_l + q_hand @ ((b.head - old_hand_head) * hscale)
                b.tail = wr_l + q_hand @ ((b.tail - old_hand_head) * hscale)

        hip, knee, ankle = leg_joints[side]
        if hip is not None and knee is not None and ankle is not None:
            b_up = eb[f"mixamorig:{side}UpLeg"]
            b_leg = eb[f"mixamorig:{side}Leg"]
            b_foot = eb[f"mixamorig:{side}Foot"]
            b_toe = eb.get(f"mixamorig:{side}ToeBase")
            old_ankle = b_foot.head.copy()
            hp_l = inv_arm @ hip
            kn_l = inv_arm @ knee
            an_l = inv_arm @ ankle
            delta_an = an_l - old_ankle
            b_up.head = mathutils.Vector((hp_l.x * 0.85, hp_l.y, hp_l.z))
            b_up.tail = kn_l
            b_leg.head = kn_l
            b_leg.tail = an_l
            b_foot.head = an_l
            b_foot.tail = b_foot.tail + delta_an
            if b_toe:
                b_toe.head = b_toe.head + delta_an
                b_toe.tail = b_toe.tail + delta_an

    bpy.ops.armature.select_all(action='SELECT')
    bpy.ops.armature.calculate_roll(type='GLOBAL_POS_Z')
    bpy.ops.object.mode_set(mode='OBJECT')

    # Step B: Pose arms horizontally (+X/-X) and legs straight down (-Z) into textbook T-pose
    bpy.ops.object.mode_set(mode='POSE')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = mathutils.Quaternion((1, 0, 0, 0))
        pb.location = mathutils.Vector((0, 0, 0))
    bpy.context.view_layer.update()

    def align_pose_bone(bname, target_dir):
        pb = arm.pose.bones[bname]
        cur_dir = (pb.tail - pb.head).normalized()
        q_world = cur_dir.rotation_difference(target_dir)
        m_rot = pb.matrix.to_3x3().to_quaternion()
        q_local = m_rot.inverted() @ q_world @ m_rot
        pb.rotation_quaternion = pb.rotation_quaternion @ q_local
        bpy.context.view_layer.update()

    for side, target_dir in [("Left", mathutils.Vector((1, 0, 0))), ("Right", mathutils.Vector((-1, 0, 0)))]:
        align_pose_bone(f"mixamorig:{side}Arm", target_dir)
        align_pose_bone(f"mixamorig:{side}ForeArm", target_dir)
        align_pose_bone(f"mixamorig:{side}Hand", target_dir)
        align_pose_bone(f"mixamorig:{side}UpLeg", mathutils.Vector((0, 0, -1)))
        align_pose_bone(f"mixamorig:{side}Leg", mathutils.Vector((0, 0, -1)))

    bpy.ops.object.mode_set(mode='OBJECT')

    # Step C: Bake T-pose into all meshes and apply pose as rest pose
    for m in meshes:
        arm_mods = [mod for mod in m.modifiers if mod.type == 'ARMATURE']
        if not arm_mods: continue
        bpy.ops.object.select_all(action='DESELECT')
        m.select_set(True)
        bpy.context.view_layer.objects.active = m
        for mod in arm_mods:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        new_mod = m.modifiers.new("Armature", "ARMATURE")
        new_mod.object = arm

    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode='OBJECT')

    # Ground feet at Z = 0.000
    min_z = min((m.matrix_world @ v.co).z for m in meshes for v in m.data.vertices)
    if abs(min_z) > 0.002:
        arm.location.z -= min_z
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action='DESELECT')
        arm.select_set(True)
        bpy.context.view_layer.objects.active = arm
        bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)

    fbx_out = os.path.join(OUT_DIR, f"{cid}.fbx")
    blend_out = os.path.join(OUT_DIR, f"{cid}.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)

    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    for m in meshes: m.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=fbx_out,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False,
        bake_anim=False,
        path_mode='COPY',
        embed_textures=True,
    )
    print(f"OK {cid:6s}: fbx={os.path.getsize(fbx_out)//1024} KB")

for cid, path in CHARS:
    fix_character_tpose(cid, path)

# Render all 5 characters side by side!
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'BLENDER_EEVEE_NEXT'
scene.render.resolution_x = 1600
scene.render.resolution_y = 540
scene.render.filepath = "/workspace/hwc-walk2/all5_tpose_v2.png"
if scene.world is None: scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
bg = scene.world.node_tree.nodes.get("Background")
if bg: bg.inputs[0].default_value = (0.14, 0.16, 0.20, 1.0)

xs = [-3.6, -1.8, 0.0, 1.8, 3.6]
for (cid, _), x in zip(CHARS, xs):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT_DIR, f"{cid}.fbx"))
    for o in bpy.data.objects:
        if o not in before and o.parent is None:
            o.location.x += x

cam_data = bpy.data.cameras.new("Cam")
cam_obj = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam_obj)
cam_obj.location = (0.0, -9.2, 1.0)
cam_obj.rotation_euler = (math.radians(88), 0, 0)
scene.camera = cam_obj
light_data = bpy.data.lights.new("Sun", type='SUN')
light_data.energy = 3.5
light_obj = bpy.data.objects.new("Sun", light_data)
scene.collection.objects.link(light_obj)
light_obj.rotation_euler = (math.radians(40), 0, math.radians(-25))
bpy.ops.render.render(write_still=True)
print("Rendered v2 lineup.")
