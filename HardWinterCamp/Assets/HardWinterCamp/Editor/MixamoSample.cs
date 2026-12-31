using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HardWinterCamp.Editor
{
    public static class MixamoSample
    {
        public static void Run()
        {
            var sb = new StringBuilder();
            string[] files =
            {
                "Assets/ThirdParty/Mixamo/Y Bot@Walking.fbx",
                "Assets/ThirdParty/Mixamo/Y Bot@Left Turn 90.fbx",
                "Assets/ThirdParty/Mixamo/Y Bot@Right Turn 90.fbx",
                "Assets/ThirdParty/Mixamo/Y Bot@Left Turn.fbx",
                "Assets/ThirdParty/Mixamo/Y Bot@Kneel.fbx",
                "Assets/ThirdParty/Mixamo/Y Bot@Picking Up.fbx",
                "Assets/ThirdParty/Mixamo/Y Bot@Standing Melee Attack Downward.fbx",
                "Assets/ThirdParty/Mixamo/Y Bot@Injured Walk.fbx",
            };
            foreach (string path in files)
            {
                AnimationClip clip = null;
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    var c = o as AnimationClip;
                    if (c != null && !c.name.StartsWith("__preview__")) clip = c;
                }
                if (clip == null || model == null)
                {
                    sb.AppendLine("missing " + path);
                    continue;
                }
                var inst = Object.Instantiate(model);
                inst.hideFlags = HideFlags.HideAndDontSave;
                var anim = inst.GetComponent<Animator>();
                if (anim == null) anim = inst.AddComponent<Animator>();
                sb.AppendLine("CLIP " + clip.name + " len=" + clip.length.ToString("F3") + " avg=" + clip.averageSpeed.ToString("F3"));
                int steps = 8;
                for (int i = 0; i <= steps; i++)
                {
                    float t = clip.length * i / steps;
                    clip.SampleAnimation(inst, t);
                    Transform hips = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
                    Transform lf = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
                    Transform rf = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightFoot) : null;
                    float yaw = inst.transform.eulerAngles.y;
                    if (hips != null) yaw = hips.eulerAngles.y;
                    sb.AppendLine("  t=" + t.ToString("F2")
                        + " rootYaw=" + inst.transform.eulerAngles.y.ToString("F1")
                        + " hipsYaw=" + yaw.ToString("F1")
                        + " hipsY=" + (hips != null ? hips.position.y.ToString("F3") : "?")
                        + " hipsXZ=" + (hips != null ? hips.position.x.ToString("F2") + "," + hips.position.z.ToString("F2") : "?")
                        + " lf=" + (lf != null ? lf.position.x.ToString("F2") + "," + lf.position.y.ToString("F2") + "," + lf.position.z.ToString("F2") : "?")
                        + " rf=" + (rf != null ? rf.position.x.ToString("F2") + "," + rf.position.y.ToString("F2") + "," + rf.position.z.ToString("F2") : "?"));
                }
                Object.DestroyImmediate(inst);
            }
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest-output", "mixamo-sample.txt"));
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}
