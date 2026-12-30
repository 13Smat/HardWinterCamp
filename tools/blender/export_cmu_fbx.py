
import bpy, mathutils, math, os

CMU_SCALE = 0.056444
OUT_DIR = "/workspace/hwc-walk2/anims"
os.makedirs(OUT_DIR, exist_ok=True)

def export_cmu_cycle(bvh_name, f_start, f_end, out_name, target_fps=30, speed_scale=1.0, injured_limp=False):
    path = f"/workspace/hwc-walk2/bvh/{bvh_name}"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_anim.bvh(filepath=path, global_scale=CMU_SCALE, use_fps_scale=False, update_scene_fps=False, update_scene_duration=True)
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    scene = bpy.context.scene
    src_fps = 120.0

    # Compute exact horizontal displacement over [f_start, f_end]
    hp = arm.pose.bones["Hips"]
    scene.frame_set(f_start)
    p0 = (arm.matrix_world @ hp.head).copy()
    scene.frame_set(f_end)
    p1 = (arm.matrix_world @ hp.head).copy()

    dx, dy = p1.x - p0.x, p1.y - p0.y
    dist = math.hypot(dx, dy)
    dur = (f_end - f_start) / src_fps
    nat_speed = dist / max(0.001, dur)
    # Yaw angle of travel vector relative to Blender -Y (which exports to Unity +Z forward)
    travel_yaw = math.atan2(dx, -dy)
    print(f"EXPORT {out_name} from {bvh_name} [{f_start}..{f_end}]: dist={dist:.3f}m dur={dur:.3f}s nat_speed={nat_speed:.3f}m/s yaw={math.degrees(travel_yaw):+.2f}deg")

    # Resample onto a clean new action [0 .. n_frames] at target_fps, rotating root around Z by -travel_yaw so travel is EXACT -Y!
    # Also zero out starting XY at frame 0 so clip starts cleanly at origin.
    n_out = max(4, int(round((dur / speed_scale) * target_fps)))
    rot_fix = mathutils.Matrix.Rotation(-travel_yaw, 4, 'Z')

    # Bake posed transforms at each output frame, then apply to clean action
    baked_loc = []
    baked_rot = [] # list of dict[bone_name -> quat]
    for i in range(n_out + 1):
        u = i / float(n_out)
        sf = f_start + u * (f_end - f_start)
        f_lo = int(math.floor(sf))
        f_hi = min(f_end, f_lo + 1)
        alpha = sf - f_lo

        scene.frame_set(f_lo)
        q_lo = {pb.name: pb.rotation_quaternion.copy() if pb.rotation_mode == 'QUATERNION' else pb.rotation_euler.to_quaternion() for pb in arm.pose.bones}
        l_lo = hp.location.copy()

        scene.frame_set(f_hi)
        q_hi = {pb.name: pb.rotation_quaternion.copy() if pb.rotation_mode == 'QUATERNION' else pb.rotation_euler.to_quaternion() for pb in arm.pose.bones}
        l_hi = hp.location.copy()

        loc = l_lo.lerp(l_hi, alpha)
        rots = {}
        for name in q_lo:
            rots[name] = q_lo[name].slerp(q_hi[name], alpha)
        baked_loc.append(loc)
        baked_rot.append(rots)

    # Clear old action and create clean looping action
    new_act = bpy.data.actions.new(name=out_name)
    arm.animation_data.action = new_act
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'

    # Rotate armature-level travel yaw cleanly into Hips root bone keyframes!
    # First compute Hips rest-to-armature rotation so we transform loc & rot cleanly
    hips_rest = arm.data.bones["Hips"].matrix_local.to_3x3()
    hips_rest_inv = hips_rest.inverted()
    rot_fix_3 = rot_fix.to_3x3()
    q_fix_hips = (hips_rest_inv @ rot_fix_3 @ hips_rest).to_quaternion()

    loc0 = baked_loc[0].copy()
    loc0_xy = mathutils.Vector((loc0.x, loc0.y, 0.0))

    scene.render.fps = target_fps
    scene.render.fps_base = 1.0
    scene.frame_start = 0
    scene.frame_end = n_out

    for i in range(n_out + 1):
        u = i / float(n_out)
        # Keep Z height, rotate horizontal XY delta into exact -Y travel
        raw_l = baked_loc[i]
        world_l = hips_rest @ raw_l
        world_l0 = hips_rest @ loc0
        delta_xy = mathutils.Vector((world_l.x - world_l0.x, world_l.y - world_l0.y, 0.0))
        fixed_xy = rot_fix_3 @ delta_xy
        fixed_world_l = mathutils.Vector((fixed_xy.x, fixed_xy.y, world_l.z))
        hp.location = hips_rest_inv @ fixed_world_l
        hp.keyframe_insert(data_path="location", frame=i)

        for pb in arm.pose.bones:
            q = baked_rot[i][pb.name].copy()
            if pb.name == "Hips":
                q = q_fix_hips @ q
                if injured_limp:
                    # Subtle limp dip & favor right leg during right stance
                    dip = math.sin(u * math.pi * 2.0)
                    q = q @ mathutils.Euler((math.radians(5.0), math.radians(-3.5 * max(0.0, dip)), 0.0)).to_quaternion()
            elif injured_limp and pb.name == "Spine":
                q = q @ mathutils.Euler((math.radians(6.0), 0.0, 0.0)).to_quaternion()
            elif injured_limp and pb.name == "RightLeg":
                # Slightly stiffer right knee (guarding injured leg)
                q = q.slerp(mathutils.Quaternion((1, 0, 0, 0)), 0.25)
            pb.rotation_quaternion = q
            pb.keyframe_insert(data_path="rotation_quaternion", frame=i)

    # Verify final travel direction and speed
    scene.frame_set(0)
    fp0 = (arm.matrix_world @ hp.head).copy()
    scene.frame_set(n_out)
    fp1 = (arm.matrix_world @ hp.head).copy()
    fdist = math.hypot(fp1.x - fp0.x, fp1.y - fp0.y)
    fdur = n_out / float(target_fps)
    fyaw = math.degrees(math.atan2(fp1.x - fp0.x, -(fp1.y - fp0.y)))
    print(f"  VERIFIED {out_name}: frames=0..{n_out} ({fdur:.3f}s) dist={fdist:.3f}m speed={fdist/fdur:.3f}m/s yaw={fyaw:+.2f}deg")

    # Export CMU armature directly as FBX (own skeleton, NO retarget!)
    fbx_out = os.path.join(OUT_DIR, f"{out_name}.fbx")
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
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
    print(f"  Saved {fbx_out} ({os.path.getsize(fbx_out)//1024} KB)")

export_cmu_cycle("02_01.bvh", 113, 245, "Anim_Walk", target_fps=30, speed_scale=1.0)
export_cmu_cycle("07_02.bvh", 50, 181, "Anim_Walk_07", target_fps=30, speed_scale=1.0)
export_cmu_cycle("02_01.bvh", 113, 245, "Anim_WalkInjured", target_fps=30, speed_scale=0.78, injured_limp=True)
export_cmu_cycle("09_01.bvh", 57, 147, "Anim_Run", target_fps=30, speed_scale=1.0)
