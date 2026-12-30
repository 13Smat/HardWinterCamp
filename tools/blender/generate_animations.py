"""
Hard Winter Camp - Humanoid Animation Generator v3 (Blender 4.2)
Produces 10 seamless in-place FBX animation clips on the shared 52-bone MPFB2 'mixamo' rig:
  - Anim_Walk.fbx         (world-vector retarget from CMU Graphics Lab Mocap 02_01.bvh, 1.16 m/s snow walk)
  - Anim_WalkInjured.fbx  (guarded, hunched, subtly limping walk from CMU 02_01.bvh, 0.82 m/s)
  - Anim_Run.fbx          (world-vector retarget from CMU Graphics Lab Mocap 09_01.bvh, 2.45 m/s jog)
  - Anim_Idle.fbx         (relaxed breathing + natural side-hanging arms)
  - Anim_Chop.fbx         (two-handed woodchopping with tucked elbows)
  - Anim_Forage.fbx       (crouch, reach, gather)
  - Anim_TendFire.fbx     (lean/crouch toward fire, elbows tucked, warming hands)
  - Anim_Scout.fbx        (alert lookout scan left/right)
  - Anim_Rest.fbx         (relaxed crouched rest)
  - Anim_SickRest.fbx     (hunched/wrapped rest)

Note on MPFB2 rig bind pose:
  MPFB2 creates the MakeHuman base mesh in A-pose (~40 deg down, ~20 deg forward)
  while the built-in 'mixamo' skeleton edit bones are in T-pose (horizontal).
  All arm vectors below compensate for that bind-pose offset so visible arms hang
  naturally beside the winter coat without clipping or T-pose splay.
"""
import math
import os
import bpy
from mathutils import Vector, Quaternion, Euler

CHAR_BLEND = "/workspace/hwc-3d-models/work/characters/David.blend"
CMU_DIR = "/workspace/hwc-3d-models/downloads/cmu_bvh"
OUT_DIR = "/workspace/hwc-walk/animations"
QA_WALK_PREFIX = "/workspace/hwc-walk/diag/v6_walk"
QA_POSES_PNG = "/workspace/hwc-walk/diag/v6_poses_qa.png"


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


def aim_bone_clean(rig, bone_name, target_dir, twist_deg=0.0):
    """Minimal-twist swing aligning bone's +Y axis to target_dir (world space)."""
    pb = rig.pose.bones.get(bone_name)
    if not pb:
        return
    d = Vector(target_dir).normalized()
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()

    cur_mat = (rig.matrix_world @ pb.matrix).to_3x3().normalized()
    cur_y = (cur_mat @ Vector((0, 1, 0))).normalized()
    q_swing = cur_y.rotation_difference(d)
    if abs(twist_deg) > 1e-3:
        q_swing = Quaternion(d, math.radians(twist_deg)) @ q_swing

    cur_q = cur_mat.to_quaternion()
    pb.rotation_quaternion = cur_q.inverted() @ (q_swing @ cur_q)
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


def relax_fingers(rig, curl_deg=0.0):
    """Keep MPFB2 finger bones at identity rest pose (avoid skinning stretch)."""
    return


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


def retarget_locomotion_bvh(bvh_file, anim_name, src_start, src_end, dst_frames, mode="walk"):
    """World-vector retargeting from CMU BVH onto MPFB2 mixamo rig.
    Immune to BVH rest-pose hip splay (20-deg wide stance) and MPFB2 A-pose arm offset."""
    rig = load_base_rig()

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

    def bvh_pos(name):
        pb = bvh.pose.bones.get(name)
        return (bvh.matrix_world @ pb.head).copy() if pb else None

    names = [
        "Hips", "Spine", "Spine1", "Neck", "Head",
        "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
        "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase",
        "LeftArm", "LeftForeArm", "LeftHand",
        "RightArm", "RightForeArm", "RightHand",
    ]

    samples = []
    for k in range(dst_frames):
        sf = src_start + (src_end - src_start) * (k / float(dst_frames))
        f_lo = int(math.floor(sf))
        f_hi = min(int(math.ceil(sf)), src_end)
        alpha = sf - f_lo

        bpy.context.scene.frame_set(f_lo)
        bpy.context.view_layer.update()
        pts_lo = {n: bvh_pos(n) for n in names}
        if f_hi != f_lo:
            bpy.context.scene.frame_set(f_hi)
            bpy.context.view_layer.update()
            pts = {n: pts_lo[n].lerp(bvh_pos(n), alpha) for n in names}
        else:
            pts = pts_lo

        hip_left = (pts["LeftUpLeg"] - pts["RightUpLeg"]).normalized()
        spine_up = (pts["Spine1"] - pts["Hips"]).normalized()

        l_thigh = (pts["LeftLeg"] - pts["LeftUpLeg"]).normalized()
        l_shin  = (pts["LeftFoot"] - pts["LeftLeg"]).normalized()
        l_foot  = (pts["LeftToeBase"] - pts["LeftFoot"]).normalized()
        r_thigh = (pts["RightLeg"] - pts["RightUpLeg"]).normalized()
        r_shin  = (pts["RightFoot"] - pts["RightLeg"]).normalized()
        r_foot  = (pts["RightToeBase"] - pts["RightFoot"]).normalized()

        if mode == "injured":
            # Subtle limp: shorten right leg swing slightly and hunch torso forward
            r_thigh = Vector((r_thigh.x, r_thigh.y * 0.72, r_thigh.z)).normalized()
            r_shin  = Vector((r_shin.x,  r_shin.y  * 0.78, r_shin.z)).normalized()
            l_thigh = Vector((l_thigh.x, l_thigh.y * 0.85, l_thigh.z)).normalized()
            spine_up = Vector((spine_up.x * 0.4 + 0.04, min(-0.14, spine_up.y - 0.14), spine_up.z)).normalized()
        elif mode == "run":
            spine_up = Vector((spine_up.x * 0.4, min(-0.14, spine_up.y - 0.12), spine_up.z)).normalized()
        else:
            # Grounded winter walk: gentle 4-deg forward lean
            spine_up = Vector((spine_up.x * 0.45, min(-0.04, spine_up.y - 0.05), spine_up.z)).normalized()

        # Clamp lateral leg X to prevent knock-knee or cowboy splay
        l_thigh = Vector((max(-0.03, min(0.07, l_thigh.x)), l_thigh.y, l_thigh.z)).normalized()
        r_thigh = Vector((max(-0.07, min(0.03, r_thigh.x)), r_thigh.y, r_thigh.z)).normalized()
        l_shin  = Vector((max(-0.04, min(0.06, l_shin.x)),  l_shin.y,  l_shin.z)).normalized()
        r_shin  = Vector((max(-0.06, min(0.04, r_shin.x)),  r_shin.y,  r_shin.z)).normalized()

        # Forward-aligned feet with natural boot pitch (no elf-shoe toe curl!)
        l_foot = Vector((0.02, min(-0.78, l_foot.y), max(-0.55, min(0.04, l_foot.z)))).normalized()
        r_foot = Vector((-0.02, min(-0.78, r_foot.y), max(-0.55, min(0.04, r_foot.z)))).normalized()

        # Opposite-leg arm swing (A-pose-compensated for MPFB2!)
        l_arm_raw = (pts["LeftForeArm"] - pts["LeftArm"]).normalized()
        r_arm_raw = (pts["RightForeArm"] - pts["RightArm"]).normalized()
        l_swing_y = max(-0.40, min(0.36, r_thigh.y * 0.78 + l_arm_raw.y * 0.22))
        r_swing_y = max(-0.40, min(0.36, l_thigh.y * 0.78 + r_arm_raw.y * 0.22))

        if mode == "run":
            # Brisk bent-elbow jogger arms
            l_ay = l_swing_y * 1.45 + 0.38
            r_ay = r_swing_y * 1.45 + 0.38
            l_arm = Vector((+0.80, l_ay, -0.48)).normalized()
            r_arm = Vector((-0.80, r_ay, -0.48)).normalized()
            l_fore = Vector((+0.70, l_ay - 0.55, -0.22)).normalized()
            r_fore = Vector((-0.70, r_ay - 0.55, -0.22)).normalized()
        elif mode == "injured":
            # Guarded, low-swing arms held down near sides
            l_ay = l_swing_y * 0.65 + 0.50
            r_ay = r_swing_y * 0.45 + 0.44
            l_arm = Vector((+0.70, l_ay, -0.66)).normalized()
            r_arm = Vector((-0.70, r_ay, -0.66)).normalized()
            l_fore = Vector((+0.68, l_ay + 0.08, -0.72)).normalized()
            r_fore = Vector((-0.68, r_ay + 0.02, -0.72)).normalized()
        else:
            # Natural winter walk: relaxed downward arms swinging cleanly beside hips (no bent zombie forearms!)
            # Note: Unity Humanoid maps forearm hinge relative to upper arm; keep forearm nearly straight (+0.12 back) to cancel MPFB2 A-pose elbow bend.
            l_ay = l_swing_y * 1.15 + 0.56
            r_ay = r_swing_y * 1.15 + 0.56
            l_arm = Vector((+0.58, l_ay, -0.78)).normalized()
            r_arm = Vector((-0.58, r_ay, -0.78)).normalized()
            l_fbend = -0.16 + max(0.0, -l_swing_y) * 0.18
            r_fbend = -0.16 + max(0.0, -r_swing_y) * 0.18
            l_fore = Vector((+0.56, l_ay - l_fbend, -0.82)).normalized()
            r_fore = Vector((-0.56, r_ay - r_fbend, -0.82)).normalized()

        samples.append({
            "hip_yaw": max(-0.18, min(0.18, math.atan2(hip_left.y, hip_left.x))),
            "hip_roll": max(-0.10, min(0.10, math.asin(max(-0.5, min(0.5, hip_left.z))))),
            "spine_dir": spine_up,
            "l_thigh": l_thigh, "l_shin": l_shin, "l_foot": l_foot,
            "r_thigh": r_thigh, "r_shin": r_shin, "r_foot": r_foot,
            "l_arm": l_arm, "l_fore": l_fore,
            "r_arm": r_arm, "r_fore": r_fore,
        })

    bpy.data.objects.remove(bvh, do_unlink=True)

    # Smooth 3-frame cosine cyclic seam blend
    n = len(samples)
    def blend_s(a, b, t):
        return {k: (a[k].lerp(b[k], t).normalized() if isinstance(a[k], Vector) else a[k]*(1-t)+b[k]*t) for k in a}
    for i in range(1, 4):
        t = 0.5 * (1.0 - math.cos(math.pi * (4 - i) / 4.0)) * 0.5
        samples[n - i] = blend_s(samples[n - i], samples[0], t)
    samples.append(dict(samples[0]))

    action = bpy.data.actions.new(name=anim_name)
    rig.animation_data_create()
    rig.animation_data.action = action

    for f_idx, s in enumerate(samples):
        frame = f_idx + 1
        for pb in rig.pose.bones:
            pb.rotation_quaternion = (1, 0, 0, 0)
            pb.location = (0, 0, 0)
        bpy.context.view_layer.update()

        hips_pb = rig.pose.bones["mixamorig:Hips"]
        q_hips = Quaternion((0, 0, 1), s["hip_yaw"] * 0.65) @ Quaternion((0, -1, 0), s["hip_roll"] * 0.60)
        cur_m = (rig.matrix_world @ hips_pb.matrix).to_3x3().normalized()
        hips_pb.rotation_quaternion = cur_m.to_quaternion().inverted() @ (q_hips @ cur_m.to_quaternion())
        bpy.context.view_layer.update()

        aim_bone_clean(rig, "mixamorig:Spine", s["spine_dir"])
        aim_bone_clean(rig, "mixamorig:Spine2", s["spine_dir"], twist_deg=math.degrees(-s["hip_yaw"] * 0.55))
        head_pitch = -0.14 if mode == "injured" else -0.04
        aim_bone_clean(rig, "mixamorig:Neck", Vector((0, head_pitch, 1.0)).normalized())
        aim_bone_clean(rig, "mixamorig:Head", Vector((0, head_pitch, 1.0)).normalized())

        aim_bone_clean(rig, "mixamorig:LeftUpLeg", s["l_thigh"])
        aim_bone_clean(rig, "mixamorig:LeftLeg", s["l_shin"])
        aim_bone_clean(rig, "mixamorig:LeftFoot", s["l_foot"])

        aim_bone_clean(rig, "mixamorig:RightUpLeg", s["r_thigh"])
        aim_bone_clean(rig, "mixamorig:RightLeg", s["r_shin"])
        aim_bone_clean(rig, "mixamorig:RightFoot", s["r_foot"])

        aim_bone_clean(rig, "mixamorig:LeftArm", s["l_arm"])
        aim_bone_clean(rig, "mixamorig:LeftForeArm", s["l_fore"])
        aim_bone_clean(rig, "mixamorig:RightArm", s["r_arm"])
        aim_bone_clean(rig, "mixamorig:RightForeArm", s["r_fore"])

        relax_fingers(rig, 20.0 if mode != "run" else 38.0)

        # Ground lowest stance foot cleanly at boot sole z=0
        bpy.context.view_layer.update()
        lf_z = (rig.matrix_world @ rig.pose.bones["mixamorig:LeftFoot"].head).z
        rf_z = (rig.matrix_world @ rig.pose.bones["mixamorig:RightFoot"].head).z
        lt_z = (rig.matrix_world @ rig.pose.bones["mixamorig:LeftToeBase"].head).z
        rt_z = (rig.matrix_world @ rig.pose.bones["mixamorig:RightToeBase"].head).z
        dz = min(0.075 - min(lf_z, rf_z), 0.025 - min(lt_z, rt_z))
        dz = max(-0.10, min(0.06, dz))
        hips_pb.location = hips_pb.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, dz))
        bpy.context.view_layer.update()

        hips_pb.keyframe_insert("location", frame=frame)
        for pb in rig.pose.bones:
            pb.keyframe_insert("rotation_quaternion", frame=frame)

    natural_speed = stride_dist / (dst_frames / 30.0)
    print(f"  Retargeted {anim_name}: stride={stride_dist:.2f}m over {dst_frames/30.0:.2f}s -> natural_speed={natural_speed:.2f} m/s")
    out_fbx = export_anim_fbx(rig, action, anim_name, 1, dst_frames + 1)

    # Render side + front QA sheet for Anim_Walk directly on David.blend
    if anim_name == "Anim_Walk":
        scene = bpy.context.scene
        scene.render.engine = "CYCLES"
        scene.cycles.device = "CPU"
        scene.cycles.samples = 8
        scene.cycles.use_denoising = False
        scene.render.resolution_x = 320
        scene.render.resolution_y = 420
        world = bpy.data.worlds.new("W")
        scene.world = world
        world.use_nodes = True
        world.node_tree.nodes["Background"].inputs[0].default_value = (0.78, 0.82, 0.88, 1.0)
        world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
        bpy.ops.object.light_add(type="SUN", location=(4, -4, 8))
        bpy.context.active_object.data.energy = 3.0
        bpy.context.active_object.rotation_euler = (math.radians(45), 0, math.radians(35))
        bpy.ops.mesh.primitive_plane_add(size=10, location=(0, 0, 0))
        bpy.ops.object.camera_add(location=(3.2, 0.0, 0.95), rotation=(math.radians(90), 0, math.radians(90)))
        cam_side = bpy.context.active_object; cam_side.data.lens = 50
        bpy.ops.object.camera_add(location=(0.0, -3.2, 0.95), rotation=(math.radians(90), 0, 0))
        cam_front = bpy.context.active_object; cam_front.data.lens = 50
        frames = [1 + int(round(dst_frames * i / 8.0)) for i in range(8)]
        for idx, f in enumerate(frames):
            scene.frame_set(f)
            bpy.context.view_layer.update()
            scene.camera = cam_side
            scene.render.filepath = f"{QA_WALK_PREFIX}_side_{idx}.png"
            bpy.ops.render.render(write_still=True)
            scene.camera = cam_front
            scene.render.filepath = f"{QA_WALK_PREFIX}_front_{idx}.png"
            bpy.ops.render.render(write_still=True)

    return out_fbx


def bake_aim_clip(anim_name, num_frames, pose_fn, finger_curl=20.0):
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
                aim_bone_clean(rig, bn, aims[bn])
            pb.keyframe_insert("rotation_quaternion", frame=frame)

        relax_fingers(rig, finger_curl)
        for pb in rig.pose.bones:
            if "Hand" in pb.name and pb.name not in aim_bones:
                pb.keyframe_insert("rotation_quaternion", frame=frame)

    return export_anim_fbx(rig, action, anim_name, 1, num_frames + 1)


def pose_idle(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    sway = math.sin(t * 0.5)
    deltas = {
        "mixamorig:Hips": (0, 1.0 * sway, 0),
        "mixamorig:Spine": (1.5 + 1.0 * breath, -0.6 * sway, 0),
        "mixamorig:Spine2": (1.0 - 0.6 * breath, 0, 0),
        "mixamorig:Head": (0.8 * math.sin(t * 0.5), 0, 4.0 * math.sin(t * 0.5)),
        "mixamorig:LeftUpLeg": (-2.0, -1.5, 0),
        "mixamorig:LeftLeg": (4.0, 0, 0),
        "mixamorig:RightUpLeg": (2.0, 1.5, 0),
        "mixamorig:RightLeg": (2.0, 0, 0),
    }
    # A-pose compensated natural relaxed side hang (straight relaxed forearms, no forward bend)
    aims = {
        "mixamorig:LeftArm": (0.68, 0.54 + 0.02 * breath, -0.68),
        "mixamorig:LeftForeArm": (0.66, 0.62, -0.74),
        "mixamorig:RightArm": (-0.68, 0.54 + 0.02 * breath, -0.68),
        "mixamorig:RightForeArm": (-0.66, 0.62, -0.74),
    }
    return (0.005 * breath, deltas, aims)


def pose_chop(p):
    # Softened two-handed woodchopping: elbows tucked closer to ribs, natural axe swing
    if p < 0.42:
        u = 0.5 - 0.5 * math.cos(math.pi * (p / 0.42))
        arm_z = -0.35 + 0.85 * u      # gentle lift to shoulder/head height (not wide T-pose!)
        fore_z = -0.25 + 0.95 * u
        arm_y = -0.45 - 0.15 * u
        spine_p = 10.0 - 16.0 * u
        knee = 12.0 - 4.0 * u
        yaw = -8.0 * u
    elif p < 0.56:
        u = ((p - 0.42) / 0.14) ** 2
        arm_z = 0.50 - 1.05 * u       # crisp downward chop
        fore_z = 0.70 - 1.30 * u
        arm_y = -0.60
        spine_p = -6.0 + 24.0 * u
        knee = 8.0 + 14.0 * u
        yaw = -8.0 + 14.0 * u
    elif p < 0.72:
        arm_z, fore_z, arm_y = -0.55, -0.60, -0.60
        spine_p, knee, yaw = 18.0, 22.0, 6.0
    else:
        u = 0.5 - 0.5 * math.cos(math.pi * ((p - 0.72) / 0.28))
        arm_z = -0.55 + 0.20 * u
        fore_z = -0.60 + 0.35 * u
        arm_y = -0.60 + 0.15 * u
        spine_p = 18.0 - 8.0 * u
        knee = 22.0 - 10.0 * u
        yaw = 6.0 * (1.0 - u)

    deltas = {
        "mixamorig:Hips": (4.0, 0, yaw * 0.3),
        "mixamorig:Spine": (spine_p * 0.55, 0, yaw * 0.45),
        "mixamorig:Spine2": (spine_p * 0.45, 0, yaw * 0.45),
        "mixamorig:Head": (8.0, 0, -yaw * 0.4),
        "mixamorig:LeftUpLeg": (-knee * 0.80, -3.0, 0),
        "mixamorig:LeftLeg": (knee * 1.35, 0, 0),
        "mixamorig:RightUpLeg": (-knee * 0.50 + 6.0, 3.0, 0),
        "mixamorig:RightLeg": (knee * 1.15, 0, 0),
    }
    # A-pose compensated: keep upper arms tucked forward/down (positive X ~0.55 keeps elbows close to body!)
    aims = {
        "mixamorig:LeftArm": (0.52, arm_y, arm_z),
        "mixamorig:LeftForeArm": (0.28, -0.75, fore_z),
        "mixamorig:RightArm": (-0.52, arm_y, arm_z),
        "mixamorig:RightForeArm": (-0.28, -0.75, fore_z),
    }
    return (-0.05 - 0.003 * (knee - 8.0), deltas, aims)


def pose_forage(p):
    t = p * 2.0 * math.pi
    reach = 0.5 + 0.5 * math.sin(t)
    crouch = 0.7 + 0.3 * math.sin(t - 0.3)
    deltas = {
        "mixamorig:Hips": (10.0 * crouch, 0, 3.0 * math.sin(t)),
        "mixamorig:Spine": (20.0 * crouch, 0, 0),
        "mixamorig:Spine2": (14.0 * crouch, 0, -4.0 * reach),
        "mixamorig:Head": (14.0, 0, 6.0 * math.cos(t)),
        "mixamorig:LeftUpLeg": (-50.0 * crouch, -3.0, 0),
        "mixamorig:LeftLeg": (80.0 * crouch, 0, 0),
        "mixamorig:RightUpLeg": (-42.0 * crouch, 3.0, 0),
        "mixamorig:RightLeg": (72.0 * crouch, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.70, -0.25, -0.60),
        "mixamorig:LeftForeArm": (0.45, -0.65, -0.45),
        "mixamorig:RightArm": (-0.65, -0.40 - 0.18 * reach, -0.58),
        "mixamorig:RightForeArm": (-0.38, -0.60 - 0.20 * reach, -0.50 + 0.20 * (1.0 - reach)),
    }
    return (-0.25 * crouch, deltas, aims)


def pose_tend_fire(p):
    # Softened fire-warming pose: gentle crouch/lean, elbows tucked near ribs, palms held out gently
    t = p * 2.0 * math.pi
    rub = math.sin(t * 2.0)
    sway = math.sin(t)
    deltas = {
        "mixamorig:Hips": (6.0, 1.0 * sway, 0),
        "mixamorig:Spine": (12.0, 0, 0),
        "mixamorig:Spine2": (10.0 + 1.2 * sway, 0, 0),
        "mixamorig:Head": (12.0, 0, 3.5 * sway),
        "mixamorig:LeftUpLeg": (-26.0, -3.0, 0),
        "mixamorig:LeftLeg": (44.0, 0, 0),
        "mixamorig:RightUpLeg": (-24.0, 3.0, 0),
        "mixamorig:RightLeg": (42.0, 0, 0),
    }
    # Elbows stay tucked down beside torso (X=±0.72, Z=-0.52), forearms gently reach forward toward fire!
    aims = {
        "mixamorig:LeftArm": (0.72, 0.05, -0.56),
        "mixamorig:LeftForeArm": (0.48, -0.58, -0.28 + 0.06 * rub),
        "mixamorig:RightArm": (-0.72, 0.05, -0.56),
        "mixamorig:RightForeArm": (-0.48, -0.58, -0.28 - 0.06 * rub),
    }
    return (-0.14, deltas, aims)


def pose_scout(p):
    t = p * 2.0 * math.pi
    scan = math.sin(t)
    deltas = {
        "mixamorig:Hips": (0, 0, 5.0 * scan),
        "mixamorig:Spine": (2.0, 0, 7.0 * scan),
        "mixamorig:Spine2": (2.0, 0, 9.0 * scan),
        "mixamorig:Head": (-2.0, 0, 24.0 * scan),
        "mixamorig:LeftUpLeg": (-4.0, -2.0, 0),
        "mixamorig:LeftLeg": (6.0, 0, 0),
        "mixamorig:RightUpLeg": (4.0, 2.0, 0),
        "mixamorig:RightLeg": (4.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.80, 0.34, -0.52),
        "mixamorig:LeftForeArm": (0.76, 0.18, -0.56),
        "mixamorig:RightArm": (-0.60, -0.45, 0.25),
        "mixamorig:RightForeArm": (-0.15, -0.40, 0.72),
    }
    return (0.0, deltas, aims)


def pose_rest(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    deltas = {
        "mixamorig:Hips": (8.0, 0, 0),
        "mixamorig:Spine": (12.0 + 1.5 * breath, 0, 0),
        "mixamorig:Spine2": (8.0 - 1.0 * breath, 0, 0),
        "mixamorig:Head": (8.0 + 1.2 * breath, 0, 3.5 * math.sin(t * 0.5)),
        "mixamorig:LeftUpLeg": (-66.0, -5.0, 0),
        "mixamorig:LeftLeg": (92.0, 0, 0),
        "mixamorig:RightUpLeg": (-64.0, 5.0, 0),
        "mixamorig:RightLeg": (90.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.74, 0.10, -0.58),
        "mixamorig:LeftForeArm": (0.55, -0.45, -0.48),
        "mixamorig:RightArm": (-0.74, 0.10, -0.58),
        "mixamorig:RightForeArm": (-0.55, -0.45, -0.48),
    }
    return (-0.31, deltas, aims)


def pose_sick_rest(p):
    t = p * 2.0 * math.pi
    breath = math.sin(t)
    shiver = math.sin(t * 6.0) * 1.0
    deltas = {
        "mixamorig:Hips": (14.0, 0, 0),
        "mixamorig:Spine": (18.0 + 2.0 * breath, shiver, 0),
        "mixamorig:Spine2": (14.0 - 1.5 * breath, -shiver, 0),
        "mixamorig:Head": (20.0 + 1.5 * breath, 0, 0),
        "mixamorig:LeftUpLeg": (-72.0, -4.0, 0),
        "mixamorig:LeftLeg": (100.0, 0, 0),
        "mixamorig:RightUpLeg": (-70.0, 4.0, 0),
        "mixamorig:RightLeg": (98.0, 0, 0),
    }
    aims = {
        "mixamorig:LeftArm": (0.68, -0.10, -0.58),
        "mixamorig:LeftForeArm": (0.20, -0.55, -0.25),
        "mixamorig:RightArm": (-0.68, -0.10, -0.58),
        "mixamorig:RightForeArm": (-0.20, -0.55, -0.25),
    }
    return (-0.35, deltas, aims)


def main():
    print("=== Generating Hard Winter Camp Animations (v3 world-vector + A-pose compensated) ===")
    retarget_locomotion_bvh(os.path.join(CMU_DIR, "02_01.bvh"), "Anim_Walk", src_start=113, src_end=245, dst_frames=34, mode="walk")
    retarget_locomotion_bvh(os.path.join(CMU_DIR, "02_01.bvh"), "Anim_WalkInjured", src_start=113, src_end=245, dst_frames=42, mode="injured")
    retarget_locomotion_bvh(os.path.join(CMU_DIR, "09_01.bvh"), "Anim_Run", src_start=2, src_end=57, dst_frames=20, mode="run")
    bake_aim_clip("Anim_Idle", 90, pose_idle, finger_curl=18.0)
    bake_aim_clip("Anim_Chop", 36, pose_chop, finger_curl=55.0)
    bake_aim_clip("Anim_Forage", 60, pose_forage, finger_curl=28.0)
    bake_aim_clip("Anim_TendFire", 60, pose_tend_fire, finger_curl=15.0)
    bake_aim_clip("Anim_Scout", 90, pose_scout, finger_curl=18.0)
    bake_aim_clip("Anim_Rest", 90, pose_rest, finger_curl=22.0)
    bake_aim_clip("Anim_SickRest", 90, pose_sick_rest, finger_curl=25.0)
    print("ALL 10 ANIMATIONS GENERATED.")


if __name__ == "__main__":
    main()
