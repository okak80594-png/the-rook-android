using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class JaldiBuild
{
    private static readonly string[] PreferredScenes = new[]
    {
        "Assets/Scene/Scenes/Warning.unity",
        "Assets/Scene/Scenes/MainMenu.unity",
        "Assets/Scene/Scenes/School.unity",
        "Assets/Scene/Scenes/Fast.unity",
        "Assets/Scene/Scenes/Spaghetti.unity",
        "Assets/Scene/Scenes/DoubleTrouble.unity",
        "Assets/Scene/Scenes/GULL.unity",
        "Assets/Scene/Scenes/ETEAR.unity",
        "Assets/Scene/Scenes/Secret.unity",
        "Assets/Scene/Scenes/Secret2.unity",
        "Assets/Scene/Scenes/Results.unity",
        "Assets/Scene/Scenes/SpongeResults.unity",
        "Assets/Scene/Scenes/GameOver.unity",
        "Assets/Scene/Scenes/VideoGullDead.unity",
        "Assets/Scene/Scenes/TestRoom.unity",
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
            var discovered = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .Where(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => SceneRank(p))
                .ThenBy(p => p, StringComparer.Ordinal)
                .ToList();
            foreach (var p in discovered)
            {
                if (!scenes.Contains(p)) scenes.Add(p);
            }
            Debug.Log("[JaldiBuild] scenes (" + scenes.Count + "): " + string.Join(", ", scenes));
            if (scenes.Count == 0)
                throw new Exception("[JaldiBuild] no scenes found");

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
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.larik22880.jaldi");
            PlayerSettings.companyName = "larik22880";
            PlayerSettings.productName = "JALDI";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowUnsafeCode = true;
            Debug.Log("[JaldiBuild] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " stripping=" + PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android) +
                      " api=" + PlayerSettings.GetApiCompatibilityLevel(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            BuildUnityExplorerBundle(projectRoot);

            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, "JALDI.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[JaldiBuild] output: " + apk);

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
            Debug.Log("[JaldiBuild] result=" + summary.result + " errors=" + summary.totalErrors +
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

    private static void BuildUnityExplorerBundle(string projectRoot)
    {
        string uiDir = "Assets/JaldiUnityExplorerUI";
        string[] assetNames =
        {
            uiDir + "/CONSOLA.ttf",
            uiDir + "/arial.ttf",
            uiDir + "/DefaultUI.shader",
        };
        foreach (var assetName in assetNames)
        {
            UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetName);
            if (obj == null)
                throw new Exception("[JaldiBuild] missing UI asset: " + assetName);
            Debug.Log("[JaldiBuild] UI asset " + assetName + " -> " + obj.GetType().Name + " name=" + obj.name);
        }

        string bundleDir = Path.Combine(projectRoot, "build", "JaldiUi");
        if (Directory.Exists(bundleDir)) Directory.Delete(bundleDir, true);
        Directory.CreateDirectory(bundleDir);
        var build = new AssetBundleBuild
        {
            assetBundleName = "jaldiui",
            assetNames = assetNames,
        };
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
            bundleDir,
            new[] { build },
            BuildAssetBundleOptions.UncompressedAssetBundle | BuildAssetBundleOptions.ForceRebuildAssetBundle,
            BuildTarget.Android);
        if (manifest == null)
            throw new Exception("[JaldiBuild] BuildAssetBundles failed");
        string bundlePath = Path.Combine(bundleDir, "jaldiui");
        if (!File.Exists(bundlePath))
            throw new Exception("[JaldiBuild] UI bundle missing: " + bundlePath);
        byte[] bytes = File.ReadAllBytes(bundlePath);
        string resDir = Path.Combine(projectRoot, "Assets", "Resources");
        Directory.CreateDirectory(resDir);
        string outPath = Path.Combine(resDir, "JaldiUi.bytes");
        File.WriteAllBytes(outPath, bytes);
        AssetDatabase.ImportAsset("Assets/Resources/JaldiUi.bytes", ImportAssetOptions.ForceUpdate);
        Debug.Log("[JaldiBuild] Android UI bundle bytes=" + bytes.Length + " -> " + outPath);
    }

    private static int SceneRank(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        string[] order =
        {
            "Warning", "MainMenu", "School", "Fast", "Spaghetti", "DoubleTrouble",
            "GULL", "ETEAR", "Secret", "Secret2", "Results", "SpongeResults",
            "GameOver", "VideoGullDead", "TestRoom"
        };
        for (int i = 0; i < order.Length; i++)
        {
            if (name == order[i]) return i;
        }
        return 100;
    }
}
