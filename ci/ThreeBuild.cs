using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class ThreeBuild
{
    private static readonly string[] PreferredScenes = new[]
    {
        "Assets/Scene/Warning.unity",
        "Assets/Scene/MainMenu.unity",
        "Assets/Scene/School.unity",
        "Assets/Scene/GameOver.unity",
        "Assets/Scene/Error.unity",
        "Assets/Scene/Secret.unity",
        "Assets/Scene/TestRoom.unity",
        "Assets/Scene/MainMenuP2.unity",
        "Assets/Scene/SchoolP2.unity",
        "Assets/Scene/Error2.unity",
        "Assets/Scene/MainMenuP3.unity",
        "Assets/Scene/SchoolP3.unity",
        "Assets/Scene/Error3.unity",
        "Assets/Scene/MainMenuP4.unity",
        "Assets/Scene/SchoolP4.unity",
        "Assets/Scene/Error4.unity",
        "Assets/Scene/Why.unity",
    };

    public static void PerformBuild()
    {
        RunBuild();
    }

    private static void RunBuild()
    {
        try
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var scenes = new List<string>();
            foreach (var p in PreferredScenes)
            {
                if (File.Exists(Path.Combine(projectRoot, p)) && !scenes.Contains(p)) scenes.Add(p);
            }
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled && File.Exists(Path.Combine(projectRoot, s.path)) && !scenes.Contains(s.path)) scenes.Add(s.path);
            }
            if (scenes.Count == 0)
            {
                var found = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scene", "Assets" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Distinct()
                    .Where(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(p => SceneRank(p))
                    .ThenBy(p => p, StringComparer.Ordinal)
                    .ToList();
                scenes.AddRange(found);
                Debug.Log("[ThreeBuild] discovered scenes: " + string.Join(", ", scenes));
            }
            Debug.Log("[ThreeBuild] scenes (" + scenes.Count + "): " + string.Join(", ", scenes));
            if (scenes.Count == 0)
                throw new Exception("[ThreeBuild] no scenes found");

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Minimal);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.larik22880.three");
            PlayerSettings.companyName = "larik22880";
            PlayerSettings.productName = "THREE ANNIVERSARY UPDATE";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowUnsafeCode = true;
            Debug.Log("[ThreeBuild] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " stripping=" + PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, "THREE.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[ThreeBuild] output: " + apk);

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log("[ThreeBuild] result=" + summary.result + " errors=" + summary.totalErrors +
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
        if (name == "Warning") return 0;
        if (name == "MainMenu") return 1;
        if (name == "School") return 2;
        if (name == "GameOver") return 3;
        if (name == "Error") return 4;
        if (name == "Secret") return 5;
        if (name == "TestRoom") return 6;
        if (name == "MainMenuP2") return 7;
        if (name == "SchoolP2") return 8;
        if (name == "Error2") return 9;
        if (name == "MainMenuP3") return 10;
        if (name == "SchoolP3") return 11;
        if (name == "Error3") return 12;
        if (name == "MainMenuP4") return 13;
        if (name == "SchoolP4") return 14;
        if (name == "Error4") return 15;
        if (name == "Why") return 16;
        return 20;
    }
}
