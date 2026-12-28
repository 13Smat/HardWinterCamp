using UnityEngine;

namespace HardWinterCamp.Presentation
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindFirstObjectByType<GameController>() != null)
            {
                return;
            }

            var root = new GameObject("HardWinterCamp");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<GameController>();

            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f);
                cam.orthographic = true;
                camGo.AddComponent<AudioListener>();
            }
            else
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0.08f, 0.11f, 0.16f);
            }
        }
    }
}
