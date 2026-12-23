using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WarHeroes.EditorTools
{
    public static class BuildTool
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string OutputDir = "../../Build";

        public static void CompileCheck()
        {
            Debug.Log("[WarHeroes] CompileCheck OK, version=" + Application.unityVersion);
        }

        /// <summary>菜单入口：Build → 一键打包 Windows。</summary>
        [MenuItem("Build/一键打包 Windows")]
        public static void BuildWindows()
        {
            var result = Build(true);
            if (result == BuildResult.Succeeded) EditorUtility.RevealInFinder(OutputExe);
        }

        /// <summary>
        /// 命令行入口：
        /// Unity.exe -quit -batchmode -projectPath &lt;项目&gt; -executeMethod WarHeroes.EditorTools.BuildTool.PerformBuild
        /// </summary>
        public static void PerformBuild()
        {
            var result = Build(false);
            EditorApplication.Exit(result == BuildResult.Succeeded ? 0 : 1);
        }

        private static string OutputExe
        {
            get
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, OutputDir));
                return Path.Combine(dir, "WarHeroes.exe");
            }
        }

        private static BuildResult Build(bool interactive)
        {
            string exe = OutputExe;
            Directory.CreateDirectory(Path.GetDirectoryName(exe));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            var summary = report.summary;
            Debug.Log("[WarHeroes] 打包结果=" + summary.result +
                      " 大小=" + (summary.totalSize / (1024 * 1024)) + "MB" +
                      " 耗时=" + summary.totalTime.TotalSeconds.ToString("0.0") + "s" +
                      " 输出=" + exe);

            if (interactive)
            {
                if (summary.result == BuildResult.Succeeded)
                    EditorUtility.DisplayDialog("打包完成", exe, "好");
                else
                    EditorUtility.DisplayDialog("打包失败", summary.result + "\n详见 Console", "好");
            }
            return summary.result;
        }
    }
}