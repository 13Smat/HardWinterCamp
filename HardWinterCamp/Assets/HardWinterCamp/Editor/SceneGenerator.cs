using System.IO;
using HardWinterCamp.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HardWinterCamp.Editor
{
    public static class SceneGenerator
    {
        const string ScenePath = "Assets/Scenes/Camp.unity";

        [MenuItem("Hard Winter Camp/Generate Play Scene")]
        public static void GeneratePlayScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var root = new GameObject("HardWinterCamp");
            root.AddComponent<GameController>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes;
            AssetDatabase.SaveAssets();
            Debug.Log("Hard Winter Camp play scene written to " + ScenePath);
        }

        [MenuItem("Hard Winter Camp/Build Windows Player")]
        public static void BuildWindowsPlayer()
        {
            BuildWindows();
        }

        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath))
            {
                GeneratePlayScene();
            }

            string output = Path.GetFullPath("Builds/Windows/HardWinterCamp.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new System.Exception("Windows build failed: " + report.summary.result);
            }
        }
    }
}
