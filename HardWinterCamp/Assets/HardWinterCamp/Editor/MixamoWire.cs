using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HardWinterCamp.Editor
{
    public static class MixamoWire
    {
        const string Mixamo = "Assets/ThirdParty/Mixamo";
        const string CtrlPath = "Assets/HardWinterCamp/Art3D/Animations/HWC_SurvivorAnimator.controller";

        public static void Run()
        {
            ConfigureLoops();
            WireController();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Mixamo wire complete");
        }

        static void ConfigureLoops()
        {
            SetLoop(Mixamo + "/Y Bot@Standing Melee Attack Downward.fbx", true, 0, -1);
            SetLoop(Mixamo + "/Y Bot@Picking Up.fbx", true, 0, -1);
            // Kneel starts and ends standing. Keep the kneeling middle so TendFire stays down.
            SetLoop(Mixamo + "/Y Bot@Kneel.fbx", true, 95, 190);
        }

        static void SetLoop(string path, bool loop, int first, int last)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) throw new FileNotFoundException(path);
            var clips = imp.clipAnimations;
            if (clips == null || clips.Length == 0) clips = imp.defaultClipAnimations;
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = loop;
                clips[i].loopPose = loop;
                if (first >= 0) clips[i].firstFrame = first;
                if (last >= 0) clips[i].lastFrame = last;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        static AnimationClip LoadClip(string path)
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var clip = o as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__")) return clip;
            }
            throw new FileNotFoundException("No clip in " + path);
        }

        static void WireController()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
            if (ctrl == null) throw new FileNotFoundException(CtrlPath);

            var idle = LoadClip(Mixamo + "/Y Bot@Breathing Idle.fbx");
            var walk = LoadClip(Mixamo + "/Y Bot@Male Hurried Walk.fbx");
            var injured = LoadClip(Mixamo + "/Y Bot@Injured Walk.fbx");
            var run = LoadClip(Mixamo + "/Y Bot@Running.fbx");
            var chop = LoadClip(Mixamo + "/Y Bot@Standing Melee Attack Downward.fbx");
            var forage = LoadClip(Mixamo + "/Y Bot@Picking Up.fbx");
            var tend = LoadClip(Mixamo + "/Y Bot@Kneel.fbx");
            var left90 = LoadClip(Mixamo + "/Y Bot@Left Turn 90.fbx");
            var left180 = LoadClip(Mixamo + "/Y Bot@Left Turn.fbx");
            var walk180 = LoadClip(Mixamo + "/Y Bot@Walking Turn 180.fbx");

            bool hasTurning = false;
            foreach (var p in ctrl.parameters) if (p.name == "Turning") hasTurning = true;
            if (!hasTurning) ctrl.AddParameter("Turning", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            foreach (var child in sm.states)
            {
                var st = child.state;
                if (st.name == "Locomotion" || st.name == "LocomotionInjured")
                {
                    var tree = st.motion as BlendTree;
                    if (tree == null) continue;
                    var kids = tree.children;
                    for (int i = 0; i < kids.Length; i++)
                    {
                        if (Mathf.Approximately(kids[i].threshold, 0f)) kids[i].motion = idle;
                        else if (Mathf.Approximately(kids[i].threshold, 1f)) kids[i].motion = st.name == "LocomotionInjured" ? injured : walk;
                        else if (Mathf.Approximately(kids[i].threshold, 2f)) kids[i].motion = run;
                    }
                    tree.children = kids;
                    EditorUtility.SetDirty(tree);
                }
                else if (st.name == "Chop") st.motion = chop;
                else if (st.name == "Forage") st.motion = forage;
                else if (st.name == "TendFire") st.motion = tend;
            }

            EnsureTurn(sm, "TurnLeft90", left90, false, new Vector3(620f, -40f, 0f));
            EnsureTurn(sm, "TurnRight90", left90, true, new Vector3(620f, 20f, 0f));
            EnsureTurn(sm, "TurnLeft180", left180, false, new Vector3(620f, 80f, 0f));
            EnsureTurn(sm, "TurnRight180", left180, true, new Vector3(620f, 140f, 0f));
            // The downloaded Walking Turn 180 clip turns right in Unity; mirror it for left reversals.
            EnsureTurn(sm, "WalkTurnLeft180", walk180, true, new Vector3(820f, 80f, 0f));
            EnsureTurn(sm, "WalkTurnRight180", walk180, false, new Vector3(820f, 140f, 0f));

            var any = sm.anyStateTransitions;
            for (int i = 0; i < any.Length; i++)
            {
                bool has = false;
                foreach (var c in any[i].conditions) if (c.parameter == "Turning") has = true;
                if (!has) any[i].AddCondition(AnimatorConditionMode.IfNot, 0f, "Turning");
            }
            sm.anyStateTransitions = any;

            EditorUtility.SetDirty(ctrl);
        }

        static void EnsureTurn(AnimatorStateMachine sm, string name, Motion motion, bool mirror, Vector3 pos)
        {
            foreach (var child in sm.states)
            {
                if (child.state.name == name)
                {
                    child.state.motion = motion;
                    child.state.mirror = mirror;
                    child.state.iKOnFeet = true;
                    return;
                }
            }
            var st = sm.AddState(name, pos);
            st.motion = motion;
            st.mirror = mirror;
            st.iKOnFeet = true;
            st.writeDefaultValues = true;
        }
    }
}
