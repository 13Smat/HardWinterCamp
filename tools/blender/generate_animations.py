"""
Hard Winter Camp - Humanoid Animation Generator (Blender 4.2)
Produces 9 seamless in-place FBX animation clips on the shared 52-bone MPFB2 'mixamo' rig:
  - Anim_Walk.fbx      (retargeted from CMU Graphics Lab Mocap 07_01.bvh)
  - Anim_Run.fbx       (retargeted from CMU Graphics Lab Mocap 09_01.bvh)
  - Anim_Idle.fbx      (natural breathing + relaxed arms + subtle weight shift)
  - Anim_Chop.fbx      (two-handed overhead woodchopping)
  - Anim_Forage.fbx    (crouch, reach, gather)
  - Anim_TendFire.fbx  (lean forward, warm hands over fire)
  - Anim_Scout.fbx     (alert lookout scan left/right)
  - Anim_Rest.fbx      (relaxed crouched/seated rest)
  - Anim_SickRest.fbx  (hunched/wrapped rest)
"""
import math
import os
import bpy
from mathutils import Vector, Quaternion, Euler

CHAR_BLEND = "/workspace/hwc-3d-models/work/characters/David.blend"
CMU_DIR = "/workspace/hwc-3d-models/downloads/cmu_bvh"
OUT_DIR = "/workspace/hwc-3d-models/work/animations"
QA_PNG = "/workspace/hwc-3d-models/work/blender_anim_qa.png"


def load_base_rig():
    bpy.ops.wm.open_mainfile(filepath=CHAR_BLEND)
    rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
    bpy.context.scene.render.fps = 30
    if rig.animation_data:
        rig.animation_data_clear()
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.location = (0, 0, 0)
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    return rig


def get_rest_world_quats(rig):
    return {b.name: (rig.matrix_world @ b.matrix_local).to_quaternion() for b in rig.data.bones}


def aim_bone_world(rig, bone_name, target_dir_world, twist_deg=0.0):
    """Rotate a pose bone cleanly so its axis points along target_dir_world (in world space),
    avoiding gimbal lock or awkward Euler sign errors!"""
    pb = rig.pose.bones.get(bone_name)
    if not pb:
        return
    d = Vector(target_dir_world).normalized()
    # Current bone direction in world space (after parent pose is already applied!)
    pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    cur_mat = rig.matrix_world @ pb.matrix
    cur_dir = (cur_mat.to_3x3() @ Vector((0, 1, 0))).normalized()
    q_diff_w = cur_dir.rotation_difference(d)
    if abs(twist_deg) > 1e-3:
        q_diff_w = Quaternion(d, math.radians(twist_deg)) @ q_diff_w
    q_target_w = q_diff_w @ cur_mat.to_quaternion()
    # Convert back to local pose rotation
    cur_q_w = cur_mat.to_quaternion()
    pb.rotation_quaternion = cur_q_w.inverted() @ q_target_w
    bpy.context.view_layer.update()


def set_bone_world_delta(rig, bone_name, world_euler_xyz_deg, rest_world_quats):
    pb = rig.pose.bones.get(bone_name)
    if not pb:
        return
    q_delta = Euler(tuple(math.radians(a) for a in world_euler_xyz_deg), "XYZ").to_quaternion()
    q_target_w = q_delta @ rest_world_quats[bone_name]
    if pb.parent:
        parent_w = (rig.matrix_world @ pb.parent.matrix).to_quaternion()
        rest_l = (pb.parent.bone.matrix_local.inverted() @ pb.bone.matrix_local).to_quaternion()
        pb.rotation_quaternion = (parent_w @ rest_l).inverted() @ q_target_w
    else:
        pb.rotation_quaternion = rest_world_quats[bone_name].inverted() @ q_target_w
    bpy.context.view_layer.update()


def export_anim_fbx(rig, action, name, frame_start, frame_end):
    os.makedirs(OUT_DIR, exist_ok=True)
    action.name = name
    rig.animation_data_create()
    rig.animation_data.action = action
    bpy.context.scene.frame_start = frame_start
    bpy.context.scene.frame_end = frame_end

    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    out_path = os.path.join(OUT_DIR, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"ARMATURE"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
    )
    print(f"  Exported {out_path} ({os.path.getsize(out_path)//1024} KB, frames {frame_start}..{frame_end})")
    return out_path


def retarget_cmu_bvh(bvh_file, anim_name, src_start, src_end, dst_frames, arm_relax_deg=12.0):
    rig = load_base_rig()
    rest_rig = get_rest_world_quats(rig)

    bpy.ops.import_anim.bvh(filepath=bvh_file, global_scale=0.056444)
    bvh = [o for o in bpy.data.objects if o.type == "ARMATURE" and o != rig][0]

    bpy.context.scene.frame_set(src_start)
    bpy.context.view_layer.update()
    p0 = (bvh.matrix_world @ bvh.pose.bones["Hips"].head).copy()
    bpy.context.scene.frame_set(src_end)
    bpy.context.view_layer.update()
    p1 = (bvh.matrix_world @ bvh.pose.bones["Hips"].head).copy()
    disp = Vector((p1.x - p0.x, p1.y - p0.y, 0.0))
    stride_dist = disp.length
    if stride_dist > 0.05:
        travel_yaw = math.atan2(disp.y, disp.x)
        bvh.rotation_euler = (0.0, 0.0, -math.pi / 2.0 - travel_yaw)
        bpy.context.view_layer.update()

    rest_bvh = {b.name: (bvh.matrix_world @ b.matrix_local).to_quaternion() for b in bvh.data.bones}

    bvh_hips_zs = []
    for k in range(dst_frames):
        sf = src_start + (src_end - src_start) * (k / float(dst_frames))
        bpy.context.scene.frame_set(int(round(sf)))
        bpy.context.view_layer.update()
        bvh_hips_zs.append((bvh.matrix_world @ bvh.pose.bones["Hips"].head).z)
    bvh_hips_avg_z = sum(bvh_hips_zs) / len(bvh_hips_zs)

    ordered_bones = [
        ("Hips", "mixamorig:Hips"),
        ("Spine", "mixamorig:Spine"),
        ("Spine1", "mixamorig:Spine2"),
        ("Neck", "mixamorig:Neck"),
        ("Head", "mixamorig:Head"),
        ("LeftUpLeg", "mixamorig:LeftUpLeg"),
        ("LeftLeg", "mixamorig:LeftLeg"),
        ("LeftFoot", "mixamorig:LeftFoot"),
        ("LeftToeBase", "mixamorig:LeftToeBase"),
        ("RightUpLeg", "mixamorig:RightUpLeg"),
        ("RightLeg", "mixamorig:RightLeg"),
        ("RightFoot", "mixamorig:RightFoot"),
        ("RightToeBase", "mixamorig:RightToeBase"),
        ("LeftShoulder", "mixamorig:LeftShoulder"),
        ("LeftArm", "mixamorig:LeftArm"),
        ("LeftForeArm", "mixamorig:LeftForeArm"),
        ("RightShoulder", "mixamorig:RightShoulder"),
        ("RightArm", "mixamorig:RightArm"),
        ("RightForeArm", "mixamorig:RightForeArm"),
    ]

    sampled = []
    for k in range(dst_frames):
        sf = src_start + (src_end - src_start) * (k / float(dst_frames))
        bpy.context.scene.frame_set(int(round(sf)))
        bpy.context.view_layer.update()
        fdata = {}
        hips_z = (bvh.matrix_world @ bvh.pose.bones["Hips"].head).z
        fdata["_hips_dz"] = max(-0.07, min(0.07, (hips_z - bvh_hips_avg_z) * 0.85))
        for bvh_bn, rig_bn in ordered_bones:
            pb_bvh = bvh.pose.bones.get(bvh_bn)
            pb_rig = rig.pose.bones.get(rig_bn)
            if not pb_bvh or not pb_rig:
                continue
            q_bvh_w = (bvh.matrix_world @ pb_bvh.matrix).to_quaternion()
            q_delta = q_bvh_w @ rest_bvh[bvh_bn].inverted()
            if rig_bn == "mixamorig:LeftArm":
                q_delta = Euler((0, math.radians(arm_relax_deg), 0), "XYZ").to_quaternion() @ q_delta
            elif rig_bn == "mixamorig:RightArm":
                q_delta = Euler((0, math.radians(-arm_relax_deg), 0), "XYZ").to_quaternion() @ q_delta
            fdata[rig_bn] = q_delta @ rest_rig[rig_bn]
        sampled.append(fdata)

    fade_n = min(5, dst_frames // 5)
    for i in range(1, fade_n + 1):
        idx = dst_frames - i
        t = 1.0 - (i / float(fade_n + 1))
        sampled[idx]["_hips_dz"] = sampled[idx]["_hips_dz"] * (1.0 - t) + sampled[0]["_hips_dz"] * t
        for _, rig_bn in ordered_bones:
            if rig_bn in sampled[idx] and rig_bn in sampled[0]:
                sampled[idx][rig_bn] = sampled[idx][rig_bn].slerp(sampled[0][rig_bn], t)
    sampled.append(dict(sampled[0]))

    bpy.data.objects.remove(bvh, do_unlink=True)
    action = bpy.data.actions.new(name=anim_name)
    rig.animation_data_create()
    rig.animation_data.action = action

    for f_idx, fdata in enumerate(sampled):
        frame = f_idx + 1
        for pb in rig.pose.bones:
            pb.rotation_quaternion = (1, 0, 0, 0)
            pb.location = (0, 0, 0)
        bpy.context.view_layer.update()

        hips_pb = rig.pose.bones["mixamorig:Hips"]
        hips_pb.location = hips_pb.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, fdata["_hips_dz"]))
        hips_pb.keyframe_insert("location", frame=frame)

        for _, rig_bn in ordered_bones:
            pb = rig.pose.bones.get(rig_bn)
            if not pb or rig_bn not in fdata:
                continue
            q_target_w = fdata[rig_bn]
            if pb.parent:
                parent_w = (rig.matrix_world @ pb.parent.matrix).to_quaternion()
                rest_l = (pb.parent.bone.matrix_local.inverted() @ pb.bone.matrix_local).to_quaternion()
                pb.rotation_quaternion = (parent_w @ rest_l).inverted() @ q_target_w
            else:
                pb.rotation_quaternion = rest_rig[rig_bn].inverted() @ q_target_w
            bpy.context.view_layer.update()
            pb.keyframe_insert("rotation_quaternion", frame=frame)

    natural_speed = stride_dist / (dst_frames / 30.0)
    print(f"  Retargeted {anim_name}: stride={stride_dist:.2f}m over {dst_frames/30.0:.2f}s -> natural_speed={natural_speed:.2f} m/s")
    return export_anim_fbx(rig, action, anim_name, 1, dst_frames + 1)


def bake_aim_clip(anim_name, num_frames, pose_fn):
    """Bake a seamless looping animation where torso/head/legs use world deltas and
    arms use exact 3D world-space aim directions (zero gimbal lock, hands follow forearms naturally!)."""
    rig = load_base_rig()
    rest_rig = get_rest_world_quats(rig)
    action = bpy.data.actions.new(name=anim_name)
    rig.animation_data_create()
    rig.animation_data.action = action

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
        frame = k + 1
        hips_dz, deltas, aims = pose_fn(phase)

        for pb in rig.pose.bones:
            pb.rotation_quaternion = (1, 0, 0, 0)
            pb.location = (0, 0, 0)
        bpy.context.view_layer.update()

        hips_pb = rig.pose.bones["mixamorig:Hips"]
        hips_pb.location = hips_pb.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, hips_dz))
        hips_pb.keyframe_insert("location", frame=frame)

        for bn in delta_bones:
            pb = rig.pose.bones.get(bn)
            if not pb:
                continue
            if bn in deltas:
                set_bone_world_delta(rig, bn, deltas[bn], rest_rig)
            pb.keyframe_insert("rotation_quaternion", frame=frame)

        for bn in aim_bones:
            pb = rig.pose.bones.get(bn)
            if not pb:
                continue
            if bn in aims:
                aim_bone_world(rig, bn, aims[bn])
            pb.keyframe_insert("rotation_quaternion", frame=frame)

    return export_anim_fbx(rig, action, anim_name, 1, num_frames + 1)


# World axes: character faces -Y, +X is character's LEFT, -X is RIGHT, +Z is UP.
# In aim vectors: (x, y, z) -> -y is forward, -z is down, +z is up!

def pose_idle(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    sway = math.sin(t * 0.5)
    deltas = {
        "mixamorig:Hips": (0, 1.0 * sway, 1.5 * sway),
        "mixamorig:Spine": (2.0 + 1.2 * breath, 0, 0),
        "mixamorig:Spine2": (1.0 - 1.2 * breath, 0, -1.5 * sway),
        "mixamorig:Head": (-1.0 + 0.8 * breath, 0, 8.0 * math.sin(t)),
        "mixamorig:LeftUpLeg": (-2.0, 0, 0),
        "mixamorig:LeftLeg": (4.0, 0, 0),
        "mixamorig:RightUpLeg": (2.0, 0, 0),
        "mixamorig:RightLeg": (2.0, 0, 0),
    }
    aims = {
        # Arms hanging naturally at sides with slight forward bend at elbows
        "mixamorig:LeftArm": (0.20 + 0.02 * breath, -0.05, -1.0),
        "mixamorig:LeftForeArm": (0.08, -0.26, -0.95),
        "mixamorig:RightArm": (-0.20 - 0.02 * breath, -0.05, -1.0),
        "mixamorig:RightForeArm": (-0.08, -0.26, -0.95),
    }
    return (0.006 * breath, deltas, aims)


def pose_chop(p):
    # Two-handed overhead woodchopping
    if p < 0.42:
        u = 0.5 - 0.5 * math.cos(math.pi * (p / 0.42))  # 0 -> 1 lift
        arm_z = -0.35 + 1.25 * u      # -0.35 -> +0.90 (overhead!)
        fore_z = -0.15 + 1.15 * u     # hands lifted high overhead together
        arm_y = -0.82 - 0.15 * (1 - u)
        spine_p = 14.0 - 20.0 * u
        knee = 14.0 - 6.0 * u
        yaw = -10.0 * u
    elif p < 0.56:
        u = ((p - 0.42) / 0.14) ** 2  # fast accelerating downward strike!
        arm_z = 0.90 - 1.55 * u       # +0.90 -> -0.65 (downward strike)
        fore_z = 1.00 - 1.75 * u
        arm_y = -0.85
        spine_p = -6.0 + 30.0 * u
        knee = 8.0 + 16.0 * u
        yaw = -10.0 + 18.0 * u
    elif p < 0.72:
        arm_z, fore_z, arm_y = -0.65, -0.75, -0.85
        spine_p, knee, yaw = 24.0, 24.0, 8.0
    else:
        u = 0.5 - 0.5 * math.cos(math.pi * ((p - 0.72) / 0.28))
        arm_z = -0.65 + 0.30 * u
        fore_z = -0.75 + 0.60 * u
        arm_y = -0.85
        spine_p = 24.0 - 10.0 * u
        knee = 24.0 - 10.0 * u
        yaw = 8.0 * (1.0 - u)

    deltas = {
        "mixamorig:Hips": (4.0, 0, yaw * 0.3),
        "mixamorig:Spine": (spine_p * 0.55, 0, yaw * 0.45),
        "mixamorig:Spine2": (spine_p * 0.45, 0, yaw * 0.45),
        "mixamorig:Head": (10.0, 0, -yaw * 0.4),
        "mixamorig:LeftUpLeg": (-knee * 0.85, -4.0, 0),
        "mixamorig:LeftLeg": (knee * 1.4, 0, 0),
        "mixamorig:RightUpLeg": (-knee * 0.55 + 8.0, 4.0, 0),
        "mixamorig:RightLeg": (knee * 1.2, 0, 0),
    }
    aims = {
        # Both arms angled inward toward center to grip axe handle together
        "mixamorig:LeftArm": (-0.18, arm_y, arm_z),
        "mixamorig:LeftForeArm": (-0.42, -0.85, fore_z),
        "mixamorig:RightArm": (0.18, arm_y, arm_z),
        "mixamorig:RightForeArm": (0.42, -0.85, fore_z),
    }
    return (-0.05 - 0.003 * (knee - 8.0), deltas, aims)


def pose_forage(p):
    t = p * 2.0 * math.pi
    reach = 0.5 + 0.5 * math.sin(t)
    crouch = 0.7 + 0.3 * math.sin(t - 0.3)
    deltas = {
        "mixamorig:Hips": (10.0 * crouch, 0, 4.0 * math.sin(t)),
        "mixamorig:Spine": (22.0 * crouch, 0, 0),
        "mixamorig:Spine2": (16.0 * crouch, 0, -5.0 * reach),
        "mixamorig:Head": (16.0, 0, 8.0 * math.cos(t)),
        "mixamorig:LeftUpLeg": (-52.0 * crouch, -4.0, 0),
        "mixamorig:LeftLeg": (82.0 * crouch, 0, 0),
        "mixamorig:RightUpLeg": (-44.0 * crouch, 4.0, 0),
        "mixamorig:RightLeg": (74.0 * crouch, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.10, -0.45, -0.85),
        "mixamorig:LeftForeArm": (-0.25, -0.80, -0.35),
        "mixamorig:RightArm": (-0.05, -0.65 - 0.25 * reach, -0.75),
        "mixamorig:RightForeArm": (0.15, -0.70 - 0.25 * reach, -0.65 + 0.30 * (1.0 - reach)),
    }
    return (-0.26 * crouch, deltas, aims)


def pose_tend_fire(p):
    t = p * 2.0 * math.pi
    rub = math.sin(t * 2.0)
    sway = math.sin(t)
    deltas = {
        "mixamorig:Hips": (5.0, 1.2 * sway, 0),
        "mixamorig:Spine": (12.0, 0, 0),
        "mixamorig:Spine2": (10.0 + 1.5 * sway, 0, 0),
        "mixamorig:Head": (10.0, 0, 4.0 * sway),
        "mixamorig:LeftUpLeg": (-24.0, -3.0, 0),
        "mixamorig:LeftLeg": (40.0, 0, 0),
        "mixamorig:RightUpLeg": (-22.0, 3.0, 0),
        "mixamorig:RightLeg": (38.0, 0, 0),
    }
    aims = {
        # Arms angled down-forward, forearms brought forward & inward warming palms over the fire!
        "mixamorig:LeftArm": (0.10, -0.58, -0.78),
        "mixamorig:LeftForeArm": (-0.42, -0.90, -0.05 + 0.08 * rub),
        "mixamorig:RightArm": (-0.10, -0.58, -0.78),
        "mixamorig:RightForeArm": (0.42, -0.90, -0.05 - 0.08 * rub),
    }
    return (-0.13, deltas, aims)


def pose_scout(p):
    t = p * 2.0 * math.pi
    scan = math.sin(t)
    deltas = {
        "mixamorig:Hips": (0, 0, 6.0 * scan),
        "mixamorig:Spine": (2.0, 0, 8.0 * scan),
        "mixamorig:Spine2": (2.0, 0, 10.0 * scan),
        "mixamorig:Head": (-3.0, 0, 26.0 * scan),
        "mixamorig:LeftUpLeg": (-4.0, -2.0, 0),
        "mixamorig:LeftLeg": (6.0, 0, 0),
        "mixamorig:RightUpLeg": (4.0, 2.0, 0),
        "mixamorig:RightLeg": (4.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.22, -0.05, -0.96),
        "mixamorig:LeftForeArm": (-0.15, -0.35, -0.85),
        # Right hand raised toward brow shading eyes
        "mixamorig:RightArm": (-0.35, -0.82, 0.35),
        "mixamorig:RightForeArm": (0.58, -0.25, 0.78),
    }
    return (0.0, deltas, aims)


def pose_rest(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    deltas = {
        "mixamorig:Hips": (8.0, 0, 0),
        "mixamorig:Spine": (12.0 + 1.8 * breath, 0, 0),
        "mixamorig:Spine2": (8.0 - 1.2 * breath, 0, 0),
        "mixamorig:Head": (8.0 + 1.5 * breath, 0, 4.0 * math.sin(t * 0.5)),
        "mixamorig:LeftUpLeg": (-68.0, -6.0, 0),
        "mixamorig:LeftLeg": (94.0, 0, 0),
        "mixamorig:RightUpLeg": (-66.0, 6.0, 0),
        "mixamorig:RightLeg": (92.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.12, -0.38, -0.90),
        "mixamorig:LeftForeArm": (-0.12, -0.82, -0.45),
        "mixamorig:RightArm": (-0.12, -0.38, -0.90),
        "mixamorig:RightForeArm": (0.12, -0.82, -0.45),
    }
    return (-0.32, deltas, aims)


def pose_sick_rest(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    shiver = math.sin(t * 6.0) * 1.2
    deltas = {
        "mixamorig:Hips": (14.0, 0, 0),
        "mixamorig:Spine": (20.0 + 2.2 * breath, shiver, 0),
        "mixamorig:Spine2": (16.0 - 1.8 * breath, -shiver, 0),
        "mixamorig:Head": (22.0 + 1.8 * breath, 0, 0),
        "mixamorig:LeftUpLeg": (-74.0, -4.0, 0),
        "mixamorig:LeftLeg": (102.0, 0, 0),
        "mixamorig:RightUpLeg": (-72.0, 4.0, 0),
        "mixamorig:RightLeg": (100.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.05, -0.50, -0.85),
        "mixamorig:LeftForeArm": (-0.82, -0.45, 0.20),
        "mixamorig:RightArm": (-0.05, -0.50, -0.85),
        "mixamorig:RightForeArm": (0.82, -0.45, 0.20),
    }
    return (-0.36, deltas, aims)


def render_anim_qa(anim_paths):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 1400
    scene.render.resolution_y = 650
    scene.render.filepath = QA_PNG

    world = bpy.data.worlds.new("QAWorld")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.68, 0.76, 0.86, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8

    bpy.ops.mesh.primitive_plane_add(size=16, location=(0, 0, 0))
    bpy.ops.object.light_add(type="SUN", location=(3, -5, 6), rotation=(math.radians(52), math.radians(10), math.radians(24)))
    bpy.context.active_object.data.energy = 3.2

    poses = [
        ("Anim_Idle", 15, -2.1),
        ("Anim_Walk", 10, -0.7),
        ("Anim_Chop", 20, 0.7),
        ("Anim_TendFire", 20, 2.1),
    ]
    for aname, fnum, xpos in poses:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath="/workspace/hwc-3d-models/work/characters/David.fbx")
        added = [o for o in bpy.data.objects if o not in before]
        rig = [o for o in added if o.type == "ARMATURE"][0]
        holder = bpy.data.objects.new(f"Holder_{aname}", None)
        bpy.context.collection.objects.link(holder)
        holder.location.x = xpos
        rig.parent = holder

        before_act = set(bpy.data.actions)
        before_obj2 = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=anim_paths[aname])
        new_acts = [a for a in bpy.data.actions if a not in before_act]
        for o in list(bpy.data.objects):
            if o not in before_obj2:
                bpy.data.objects.remove(o, do_unlink=True)
        if new_acts:
            rig.animation_data_create()
            rig.animation_data.action = new_acts[0]
            for fc in new_acts[0].fcurves:
                for kp in fc.keyframe_points:
                    kp.co.x -= (fnum - 1)
                fc.update()

    scene.frame_set(1)
    bpy.context.view_layer.update()
    bpy.ops.object.camera_add(location=(0.0, -5.8, 1.05), rotation=(math.radians(87), 0, 0))
    cam = bpy.context.active_object
    cam.data.lens = 45
    scene.camera = cam
    bpy.ops.render.render(write_still=True)
    print(f"Rendered animation QA to {QA_PNG}")


def main():
    print("=== Generating Hard Winter Camp Animations (v2 aim-vector arms) ===")
    paths = {}
    paths["Anim_Walk"] = retarget_cmu_bvh(
        os.path.join(CMU_DIR, "07_01.bvh"), "Anim_Walk", src_start=70, src_end=202, dst_frames=32, arm_relax_deg=12.0
    )
    paths["Anim_Run"] = retarget_cmu_bvh(
        os.path.join(CMU_DIR, "09_01.bvh"), "Anim_Run", src_start=20, src_end=108, dst_frames=22, arm_relax_deg=10.0
    )
    paths["Anim_Idle"] = bake_aim_clip("Anim_Idle", 90, pose_idle)
    paths["Anim_Chop"] = bake_aim_clip("Anim_Chop", 48, pose_chop)
    paths["Anim_Forage"] = bake_aim_clip("Anim_Forage", 72, pose_forage)
    paths["Anim_TendFire"] = bake_aim_clip("Anim_TendFire", 78, pose_tend_fire)
    paths["Anim_Scout"] = bake_aim_clip("Anim_Scout", 96, pose_scout)
    paths["Anim_Rest"] = bake_aim_clip("Anim_Rest", 90, pose_rest)
    paths["Anim_SickRest"] = bake_aim_clip("Anim_SickRest", 90, pose_sick_rest)

    render_anim_qa(paths)
    print("=== ALL 9 ANIMATIONS COMPLETE ===")


if __name__ == "__main__":
    main()
