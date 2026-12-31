using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HardWinterCamp.Editor
{
    public static class MixamoImport
    {
        const string Dir = "Assets/ThirdParty/Mixamo";

        static readonly string[] Files =
        {
            "Y Bot@Walking.fbx",
            "Y Bot@Standing Walk Forward.fbx",
            "Y Bot@Male Hurried Walk.fbx",
            "Y Bot@Happy Walk.fbx",
            "Y Bot@Walking Turn 180.fbx",
            "Y Bot@Injured Walk.fbx",
            "Y Bot@Running.fbx",
            "Y Bot@Breathing Idle.fbx",
            "Y Bot@Left Turn 90.fbx",
            "Y Bot@Right Turn 90.fbx",
            "Y Bot@Left Turn.fbx",
            "Y Bot@Standing Melee Attack Downward.fbx",
            "Y Bot@Kneel.fbx",
            "Y Bot@Picking Up.fbx",
        };

        public static void ConfigureAndReport()
        {
            var sb = new StringBuilder();
            foreach (string file in Files)
            {
                string path = Dir + "/" + file;
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null)
                {
                    sb.AppendLine("MISSING " + path);
                    continue;
                }
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.autoGenerateAvatarMappingIfUnspecified = true;
                imp.importAnimation = true;
                imp.sourceAvatar = null;

                bool turn = file.Contains("Turn");
                bool loop = !turn && (file.Contains("Walking") || file.Contains("Walk") || file.Contains("Running") || file.Contains("Breathing Idle"));
                bool locomotion = file.Contains("Walking") || file.Contains("Walk") || file.Contains("Running");
                var clips = imp.defaultClipAnimations;
                if (imp.clipAnimations != null && imp.clipAnimations.Length > 0) clips = imp.clipAnimations;
                if (clips != null)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        clips[i].loopTime = loop;
                        clips[i].loopPose = loop;
                        // Locomotion keeps extracted XZ root motion. Turns keep root rotation so the clip can yaw the body.
                        clips[i].lockRootRotation = !turn;
                        clips[i].keepOriginalOrientation = false;
                        clips[i].lockRootHeightY = true;
                        clips[i].keepOriginalPositionY = false;
                        clips[i].heightFromFeet = true;
                        clips[i].lockRootPositionXZ = !locomotion;
                        clips[i].keepOriginalPositionXZ = locomotion;
                    }
                    imp.clipAnimations = clips;
                }
                imp.SaveAndReimport();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            foreach (string file in Files)
            {
                string path = Dir + "/" + file;
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                sb.AppendLine("FILE " + file);
                if (imp != null)
                {
                    sb.AppendLine("  animationType=" + imp.animationType + " avatarSetup=" + imp.avatarSetup);
                    var clips = imp.clipAnimations;
                    if (clips != null)
                    {
                        foreach (var c in clips)
                        {
                            sb.AppendLine("  clip " + c.name + " take=" + c.takeName + " frames=" + c.firstFrame + "-" + c.lastFrame
                                + " loopTime=" + c.loopTime + " loopPose=" + c.loopPose
                                + " lockRot=" + c.lockRootRotation + " lockY=" + c.lockRootHeightY + " lockXZ=" + c.lockRootPositionXZ
                                + " keepOrient=" + c.keepOriginalOrientation + " keepY=" + c.keepOriginalPositionY + " keepXZ=" + c.keepOriginalPositionXZ
                                + " heightFromFeet=" + c.heightFromFeet);
                        }
                    }
                }
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    var clip = o as AnimationClip;
                    if (clip == null) continue;
                    sb.AppendLine("  AnimationClip " + clip.name + " len=" + clip.length.ToString("F3")
                        + " fps=" + clip.frameRate
                        + " avgSpeed=" + clip.averageSpeed.ToString("F3")
                        + " apparent=" + clip.apparentSpeed.ToString("F3")
                        + " human=" + clip.isHumanMotion
                        + " loop=" + clip.isLooping);
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    sb.AppendLine("  bindings=" + bindings.Length);
                }
                var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
                if (avatar != null) sb.AppendLine("  avatar " + avatar.name + " human=" + avatar.isHuman + " valid=" + avatar.isValid);
            }

            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest-output", "mixamo-import.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}
