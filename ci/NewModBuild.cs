using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class NewModBuild
{
    private static readonly string[] PreferredScenes = new[]
    {
        "Assets/Scene/Warning.unity",
        "Assets/Scene/MainMenu.unity",
        "Assets/Scene/School.unity",
        "Assets/Scene/GameOver.unity",
        "Assets/Scene/Results.unity",
        "Assets/Scene/Secret.unity",
        "Assets/Scene/TestRoom.unity",
        "Assets/Scene/GameOverVideo.unity",
        "Assets/Scene/ResultsVideo.unity",
        "Assets/Scene/-532 cubed extend.unity",
        "Assets/Scene/OMG MODE.unity",
        "Assets/Scene/9p43 Mode.unity",
        "Assets/Scene/33 Mode.unity",
        "Assets/Scene/SubjectMode.unity",
        "Assets/Scene/ItsOVER.unity",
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
                Debug.Log("[NewModBuild] discovered scenes: " + string.Join(", ", scenes));
            }
            Debug.Log("[NewModBuild] scenes (" + scenes.Count + "): " + string.Join(", ", scenes));
            if (scenes.Count == 0)
                throw new Exception("[NewModBuild] no scenes found");

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.bundleVersion = "1.4.3";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.larik22880.532cn");
            PlayerSettings.companyName = "DefaultCompany";
            PlayerSettings.productName = "-532CN";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowUnsafeCode = true;
            Debug.Log("[NewModBuild] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " stripping=" + PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, "532CN.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[NewModBuild] output: " + apk);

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
            Debug.Log("[NewModBuild] result=" + summary.result + " errors=" + summary.totalErrors +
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
        if (name == "Results") return 4;
        if (name == "Secret") return 5;
        if (name == "TestRoom") return 6;
        if (name == "GameOverVideo") return 7;
        if (name == "ResultsVideo") return 8;
        return 20;
    }
}
