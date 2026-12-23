using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WarHeroes.EditorTools
{
    public static class SceneGenerator
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("战火英雄/1. 生成主场景")]
        public static void GenerateScene()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Bootstrap");
            go.AddComponent<Bootstrap>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            PlayerSettings.productName = "战火英雄";
            PlayerSettings.companyName = "第15组";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WarHeroes] 主场景已生成: " + ScenePath);
        }

        [MenuItem("战火英雄/2. 打包 Windows 版本")]
        public static void BuildWindows()
        {
            GenerateScene();

            string root = Directory.GetParent(Application.dataPath).FullName;
            string outDir = Path.Combine(root, "Build");
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = new string[] { ScenePath },
                locationPathName = Path.Combine(outDir, "WarHeroes.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[WarHeroes] 打包结果: " + report.summary.result +
                      " / 大小 " + report.summary.totalSize + " 字节" +
                      " / 错误 " + report.summary.totalErrors);

            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}