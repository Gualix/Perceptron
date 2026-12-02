using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Perceptron.Editor
{
    /// <summary>
    /// Resolves duplicate libopenxr_loader.so conflict between Unity OpenXR 1.16.1 and Meta XR SDK 209.0.0 in Gradle.
    /// </summary>
    public sealed class OpenXrGradleFixPostProcessor : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 999;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            DirectoryInfo parent = Directory.GetParent(unityLibraryPath);
            if (parent == null) return;
            string launcherGradle = Path.Combine(parent.FullName, "launcher", "build.gradle");
            if (!File.Exists(launcherGradle)) return;

            string content = File.ReadAllText(launcherGradle);
            if (content.Contains("libopenxr_loader.so")) return;

            const string anchor = "useLegacyPackaging true";
            if (content.Contains(anchor))
            {
                content = content.Replace(
                    anchor,
                    anchor + "\n            pickFirsts += ['lib/arm64-v8a/libopenxr_loader.so']");
                File.WriteAllText(launcherGradle, content);
                Debug.Log("[Perceptron] Applied Gradle pickFirst for lib/arm64-v8a/libopenxr_loader.so.");
            }
        }
    }

    public static class PerceptronQuestBuildDeploy
    {
        private const string DefaultApkRelativePath = "Builds/Perceptron.apk";

        [MenuItem("Perceptron/Compilar APK Quest 2 (Builds/Perceptron.apk)", false, 20)]
        public static void BuildOnlyMenu()
        {
            string apkPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", DefaultApkRelativePath));
            BuildApk(apkPath, developmentBuild: false);
        }

        public static void BuildForQuest2Cli()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                string apkArg = GetArgValue(args, "-apkPath", DefaultApkRelativePath);
                bool devBuild = args.Any(a => string.Equals(a, "-developmentBuild", StringComparison.OrdinalIgnoreCase));
                string apkPath = Path.IsPathRooted(apkArg)
                    ? apkArg
                    : Path.GetFullPath(Path.Combine(Application.dataPath, "..", apkArg));

                bool ok = BuildApk(apkPath, devBuild);
                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Perceptron] Fatal error in BuildForQuest2Cli: {ex}");
                EditorApplication.Exit(1);
            }
        }

        private static bool BuildApk(string apkFullPath, bool developmentBuild)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Debug.LogError("[Perceptron] Failed to switch active build target to Android.");
                    return false;
                }
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[Perceptron] No enabled scenes in EditorBuildSettings.");
                return false;
            }

            string outDir = Path.GetDirectoryName(apkFullPath);
            if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);

            EditorUserBuildSettings.buildAppBundle = false;
            BuildOptions options = developmentBuild
                ? (BuildOptions.Development | BuildOptions.AllowDebugging)
                : BuildOptions.None;

            var buildOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkFullPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options
            };

            Debug.Log($"[Perceptron] Building APK -> {apkFullPath} (Startup Scene[0]={scenes[0]})");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[Perceptron] Build failed ({report.summary.result}) with {report.summary.totalErrors} errors.");
                return false;
            }

            double mb = report.summary.totalSize / (1024.0 * 1024.0);
            Debug.Log($"[Perceptron] APK built in {report.summary.totalTime.TotalSeconds:F1}s ({mb:F1} MB): {apkFullPath}");
            return true;
        }

        private static string GetArgValue(string[] args, string flag, string fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            }
            return fallback;
        }
    }
}
