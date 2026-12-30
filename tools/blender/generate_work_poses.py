
import bpy, mathutils, math, os
from mathutils import Vector, Euler, Quaternion

BLEND_IN = "/workspace/hwc-walk2/chars/David.blend"
OUT_DIR = "/workspace/hwc-walk2/anims"
os.makedirs(OUT_DIR, exist_ok=True)

def aim_bone_world(rig, bone_name, target_world_dir):
    pb = rig.pose.bones.get(bone_name)
    if not pb: return
    bpy.context.view_layer.update()
    cur_dir = (pb.tail - pb.head).normalized()
    tgt = Vector(target_world_dir).normalized()
    q_world = cur_dir.rotation_difference(tgt)
    m_rot = pb.matrix.to_3x3().to_quaternion()
    q_local = m_rot.inverted() @ q_world @ m_rot
    pb.rotation_quaternion = pb.rotation_quaternion @ q_local
    bpy.context.view_layer.update()

def set_world_euler_delta(rig, bone_name, euler_deg):
    pb = rig.pose.bones.get(bone_name)
    if not pb: return
    q_world = Euler((math.radians(euler_deg[0]), math.radians(euler_deg[1]), math.radians(euler_deg[2])), 'XYZ').to_quaternion()
    m_rot = pb.bone.matrix_local.to_3x3().to_quaternion()
    q_local = m_rot.inverted() @ q_world @ m_rot
    pb.rotation_quaternion = q_local

def relax_fingers(rig, curl_deg=18.0):
    for side in ("Left", "Right"):
        for finger in ("Index", "Middle", "Ring", "Pinky"):
            for seg, mult in [("1", 0.8), ("2", 1.1), ("3", 0.7)]:
                pb = rig.pose.bones.get(f"mixamorig:{side}Hand{finger}{seg}")
                if pb:
                    # Curl fingers gently inward toward palm (-Z in T-pose)
                    q = Euler((0.0, 0.0, math.radians(curl_deg * mult * (1.0 if side == "Left" else -1.0))), 'XYZ').to_quaternion()
                    pb.rotation_quaternion = q

def generate_pose_clip(anim_name, num_frames, fps, pose_fn, finger_curl=18.0):
    bpy.ops.wm.open_mainfile(filepath=BLEND_IN)
    rig = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    scene = bpy.context.scene
    scene.render.fps = fps
    scene.render.fps_base = 1.0
    scene.frame_start = 0
    scene.frame_end = num_frames

    rig.animation_data_create()
    action = bpy.data.actions.new(name=anim_name)
    rig.animation_data.action = action

    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'

    delta_bones = [
        "mixamorig:Hips", "mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2",
        "mixamorig:Neck", "mixamorig:Head",
        "mixamorig:LeftUpLeg", "mixamorig:LeftLeg", "mixamorig:LeftFoot",
        "mixamorig:RightUpLeg", "mixamorig:RightLeg", "mixamorig:RightFoot",
    ]
    aim_bones = [
        "mixamorig:LeftArm", "mixamorig:LeftForeArm",
        "mixamorig:RightArm", "mixamorig:RightForeArm",
    ]

    for k in range(num_frames + 1):
        phase = (k % num_frames) / float(num_frames)
        hips_dz, deltas, aims = pose_fn(phase)

        for pb in rig.pose.bones:
            pb.rotation_quaternion = Quaternion((1, 0, 0, 0))
            pb.location = Vector((0, 0, 0))
        bpy.context.view_layer.update()

        hips_pb = rig.pose.bones["mixamorig:Hips"]
        hips_pb.location = hips_pb.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, hips_dz))
        hips_pb.keyframe_insert("location", frame=k)

        for bn in delta_bones:
            pb = rig.pose.bones.get(bn)
            if not pb: continue
            if bn in deltas:
                set_world_euler_delta(rig, bn, deltas[bn])
            pb.keyframe_insert("rotation_quaternion", frame=k)

        bpy.context.view_layer.update()
        for bn in aim_bones:
            pb = rig.pose.bones.get(bn)
            if not pb: continue
            if bn in aims:
                aim_bone_world(rig, bn, aims[bn])
            pb.keyframe_insert("rotation_quaternion", frame=k)

        relax_fingers(rig, finger_curl)
        for pb in rig.pose.bones:
            if "Hand" in pb.name:
                pb.keyframe_insert("rotation_quaternion", frame=k)

    # Export armature-only FBX
    fbx_out = os.path.join(OUT_DIR, f"{anim_name}.fbx")
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=fbx_out,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        object_types={'ARMATURE'},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
    )
    print(f"OK {anim_name:14s}: {num_frames}f @ {fps}fps ({num_frames/fps:.2f}s) -> {os.path.getsize(fbx_out)//1024} KB")

# All aims are TRUE anatomical directions in Blender world space (+X=Left, -X=Right, -Y=Forward, +Z=Up)
def pose_idle(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    sway = math.sin(t * 0.5)
    deltas = {
        "mixamorig:Hips": (0, 1.0 * sway, 0),
        "mixamorig:Spine": (1.5 + 1.0 * breath, -0.5 * sway, 0),
        "mixamorig:Spine2": (1.0 - 0.5 * breath, 0, 0),
        "mixamorig:Head": (1.0 * math.sin(t * 0.5), 0, 4.0 * math.sin(t * 0.5)),
        "mixamorig:LeftUpLeg": (-2.0, -2.0, 0),
        "mixamorig:LeftLeg": (4.0, 0, 0),
        "mixamorig:RightUpLeg": (2.0, 2.0, 0),
        "mixamorig:RightLeg": (2.0, 0, 0),
    }
    # Natural relaxed arms hanging at sides (~10 deg from torso, slight natural elbow bend forward)
    aims = {
        "mixamorig:LeftArm": (0.16, 0.04 + 0.02 * breath, -0.98),
        "mixamorig:LeftForeArm": (0.06, -0.18, -0.98),
        "mixamorig:RightArm": (-0.16, 0.04 + 0.02 * breath, -0.98),
        "mixamorig:RightForeArm": (-0.06, -0.18, -0.98),
    }
    return (0.004 * breath, deltas, aims)

def pose_chop(p):
    if p < 0.42:
        u = 0.5 - 0.5 * math.cos(math.pi * (p / 0.42))
        arm_z = -0.70 + 1.15 * u
        fore_z = -0.40 + 1.10 * u
        arm_y = -0.55 - 0.20 * u
        spine_p = 8.0 - 14.0 * u
        knee = 10.0 - 4.0 * u
        yaw = -8.0 * u
    elif p < 0.56:
        u = ((p - 0.42) / 0.14) ** 2
        arm_z = 0.45 - 1.25 * u
        fore_z = 0.70 - 1.40 * u
        arm_y = -0.75
        spine_p = -6.0 + 22.0 * u
        knee = 6.0 + 14.0 * u
        yaw = -8.0 + 14.0 * u
    elif p < 0.72:
        arm_z, fore_z, arm_y = -0.80, -0.70, -0.75
        spine_p, knee, yaw = 16.0, 20.0, 6.0
    else:
        u = 0.5 - 0.5 * math.cos(math.pi * ((p - 0.72) / 0.28))
        arm_z = -0.80 + 0.10 * u
        fore_z = -0.70 + 0.30 * u
        arm_y = -0.75 + 0.20 * u
        spine_p = 16.0 - 8.0 * u
        knee = 20.0 - 10.0 * u
        yaw = 6.0 * (1.0 - u)
    deltas = {
        "mixamorig:Hips": (4.0, 0, yaw * 0.3),
        "mixamorig:Spine": (spine_p * 0.55, 0, yaw * 0.45),
        "mixamorig:Spine2": (spine_p * 0.45, 0, yaw * 0.45),
        "mixamorig:Head": (8.0, 0, -yaw * 0.4),
        "mixamorig:LeftUpLeg": (-knee * 0.80, -4.0, 0),
        "mixamorig:LeftLeg": (knee * 1.30, 0, 0),
        "mixamorig:RightUpLeg": (-knee * 0.50 + 5.0, 4.0, 0),
        "mixamorig:RightLeg": (knee * 1.10, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.14, arm_y, arm_z),
        "mixamorig:LeftForeArm": (-0.18, -0.82, fore_z),
        "mixamorig:RightArm": (-0.14, arm_y, arm_z),
        "mixamorig:RightForeArm": (0.18, -0.82, fore_z),
    }
    return (-0.04 - 0.002 * (knee - 8.0), deltas, aims)

def pose_forage(p):
    t = p * 2.0 * math.pi
    reach = 0.5 + 0.5 * math.sin(t)
    crouch = 0.7 + 0.3 * math.sin(t - 0.3)
    deltas = {
        "mixamorig:Hips": (10.0 * crouch, 0, 3.0 * math.sin(t)),
        "mixamorig:Spine": (18.0 * crouch, 0, 0),
        "mixamorig:Spine2": (12.0 * crouch, 0, -4.0 * reach),
        "mixamorig:Head": (12.0, 0, 5.0 * math.cos(t)),
        "mixamorig:LeftUpLeg": (-46.0 * crouch, -4.0, 0),
        "mixamorig:LeftLeg": (74.0 * crouch, 0, 0),
        "mixamorig:RightUpLeg": (-38.0 * crouch, 4.0, 0),
        "mixamorig:RightLeg": (66.0 * crouch, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.18, -0.35, -0.92),
        "mixamorig:LeftForeArm": (-0.10, -0.70, -0.70),
        "mixamorig:RightArm": (-0.18, -0.45 - 0.15 * reach, -0.85),
        "mixamorig:RightForeArm": (0.05, -0.65 - 0.18 * reach, -0.65 + 0.15 * (1.0 - reach)),
    }
    return (-0.22 * crouch, deltas, aims)

def pose_tend_fire(p):
    t = p * 2.0 * math.pi
    rub = math.sin(t * 2.0)
    sway = math.sin(t)
    deltas = {
        "mixamorig:Hips": (6.0, 1.0 * sway, 0),
        "mixamorig:Spine": (12.0, 0, 0),
        "mixamorig:Spine2": (8.0, 0, 0),
        "mixamorig:Head": (10.0, 0, 3.0 * sway),
        "mixamorig:LeftUpLeg": (-10.0, -3.0, 0),
        "mixamorig:LeftLeg": (18.0, 0, 0),
        "mixamorig:RightUpLeg": (-8.0, 3.0, 0),
        "mixamorig:RightLeg": (16.0, 0, 0),
    }
    # Elbows naturally near ribs, forearms extended forward toward firepit warming hands
    aims = {
        "mixamorig:LeftArm": (0.12, -0.42, -0.90),
        "mixamorig:LeftForeArm": (-0.22, -0.92, -0.25 + 0.08 * rub),
        "mixamorig:RightArm": (-0.12, -0.42, -0.90),
        "mixamorig:RightForeArm": (0.22, -0.92, -0.25 - 0.08 * rub),
    }
    return (-0.04, deltas, aims)

def pose_scout(p):
    t = p * 2.0 * math.pi
    look = math.sin(t)
    deltas = {
        "mixamorig:Hips": (0, 0, 4.0 * look),
        "mixamorig:Spine": (2.0, 0, 5.0 * look),
        "mixamorig:Spine2": (2.0, 0, 6.0 * look),
        "mixamorig:Head": (-3.0, 0, 22.0 * look),
        "mixamorig:LeftUpLeg": (-3.0, -3.0, 0),
        "mixamorig:LeftLeg": (6.0, 0, 0),
        "mixamorig:RightUpLeg": (3.0, 3.0, 0),
        "mixamorig:RightLeg": (4.0, 0, 0),
    }
    # Left arm relaxed at side, right arm raised shielding brow looking out
    aims = {
        "mixamorig:LeftArm": (0.16, 0.02, -0.98),
        "mixamorig:LeftForeArm": (0.06, -0.18, -0.98),
        "mixamorig:RightArm": (-0.35, -0.82, 0.45),
        "mixamorig:RightForeArm": (0.68, -0.35, 0.64),
    }
    return (0.0, deltas, aims)

def pose_rest(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    deltas = {
        "mixamorig:Hips": (4.0, 0, 0),
        "mixamorig:Spine": (6.0 + 1.5 * breath, 0, 0),
        "mixamorig:Spine2": (6.0 - 0.8 * breath, 0, 0),
        "mixamorig:Head": (10.0, 0, 2.0 * math.sin(t * 0.5)),
        "mixamorig:LeftUpLeg": (-4.0, -2.5, 0),
        "mixamorig:LeftLeg": (8.0, 0, 0),
        "mixamorig:RightUpLeg": (-2.0, 2.5, 0),
        "mixamorig:RightLeg": (6.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.14, -0.12, -0.98),
        "mixamorig:LeftForeArm": (-0.25, -0.58, -0.77),
        "mixamorig:RightArm": (-0.14, -0.12, -0.98),
        "mixamorig:RightForeArm": (0.25, -0.58, -0.77),
    }
    return (-0.01 + 0.004 * breath, deltas, aims)

def pose_sick_rest(p):
    t = p * 2.0 * math.pi
    shiver = math.sin(t * 6.0)
    breath = math.sin(t)
    deltas = {
        "mixamorig:Hips": (8.0, 0, 0),
        "mixamorig:Spine": (14.0 + 2.0 * breath, 0.6 * shiver, 0),
        "mixamorig:Spine2": (12.0, -0.6 * shiver, 0),
        "mixamorig:Head": (18.0, 0, 2.0 * shiver),
        "mixamorig:LeftUpLeg": (-10.0, -2.0, 0),
        "mixamorig:LeftLeg": (18.0, 0, 0),
        "mixamorig:RightUpLeg": (-8.0, 2.0, 0),
        "mixamorig:RightLeg": (16.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.08, -0.35, -0.93),
        "mixamorig:LeftForeArm": (-0.55, -0.55, -0.62),
        "mixamorig:RightArm": (-0.08, -0.35, -0.93),
        "mixamorig:RightForeArm": (0.55, -0.55, -0.62),
    }
    return (-0.04 + 0.005 * breath, deltas, aims)

generate_pose_clip("Anim_Idle",     90, 30, pose_idle,      finger_curl=18.0)
generate_pose_clip("Anim_Chop",     45, 30, pose_chop,      finger_curl=55.0)
generate_pose_clip("Anim_Forage",   75, 30, pose_forage,    finger_curl=30.0)
generate_pose_clip("Anim_TendFire", 75, 30, pose_tend_fire, finger_curl=12.0)
generate_pose_clip("Anim_Scout",    90, 30, pose_scout,     finger_curl=14.0)
generate_pose_clip("Anim_Rest",     90, 30, pose_rest,      finger_curl=22.0)
generate_pose_clip("Anim_SickRest", 75, 30, pose_sick_rest, finger_curl=35.0)
