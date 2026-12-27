using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class EtasBuild
{
    public static void PerformBuild()
    {
        RunBuild(false);
    }

    public static void PerformBuildArm64()
    {
        RunBuild(true);
    }

    private static void RunBuild(bool arm64)
    {
        try
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                // Export may lose build settings: discover scene assets and put
                // Warning first, then MainMenu, then the rest.
                var found = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Distinct()
                    .Where(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                found.Sort((a, b) =>
                {
                    int ra = SceneRank(a);
                    int rb = SceneRank(b);
                    if (ra != rb) return ra.CompareTo(rb);
                    return string.CompareOrdinal(a, b);
                });
                scenes = found.ToArray();
                EditorBuildSettings.scenes = scenes.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
                Debug.Log("[EtasBuild] discovered scenes: " + string.Join(", ", scenes));
            }
            Debug.Log("[EtasBuild] enabled scenes: " + scenes.Length + " -> " + string.Join(", ", scenes));
            if (scenes.Length == 0)
                throw new Exception("[EtasBuild] no scenes found");

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            if (arm64)
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Minimal);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            }
            else
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
            }
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.narezany.etas");
            PlayerSettings.companyName = "DefaultCompany";
            PlayerSettings.productName = "ETAS";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowUnsafeCode = true;
            Debug.Log("[EtasBuild] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " stripping=" + PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, arm64 ? "ETAS-arm64.apk" : "ETAS.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[EtasBuild] output: " + apk);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log("[EtasBuild] result=" + summary.result + " errors=" + summary.totalErrors +
                      " warnings=" + summary.totalWarnings + " size=" + summary.totalSize +
                      " time=" + summary.totalTime);
            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
                return;
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(2);
        }
    }

    private static int SceneRank(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        // Same order as the original game's globalgamemanagers scene list.
        if (name == "Warning") return 0;
        if (name == "MainMenu") return 1;
        if (name == "School") return 2;
        if (name == "GameOverNormal") return 3;
        if (name == "GameOverVideo") return 4;
        if (name == "ResultsNormal") return 5;
        if (name == "ResultsVideo") return 6;
        if (name == "Secret") return 7;
        if (name == "TestRoom") return 8;
        if (name == "School 1") return 9;
        if (name == "GameOverNormal 1") return 10;
        return 20;
    }
}
