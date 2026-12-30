using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class Colon5Build
{
    private static readonly string[] SceneOrder =
    {
        "Assets/Scene/Scenes/Warning.unity",
        "Assets/Scene/Scenes/MainMenu.unity",
        "Assets/Scene/Scenes/School.unity",
        "Assets/Scene/Scenes/Error.unity",
        "Assets/Scene/Scenes/School 1.unity",
        "Assets/Scene/Scenes/School 2.unity",
        "Assets/Scene/Scenes/Malware.unity",
    };

    public static void PerformBuild()
    {
        try
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var scenes = SceneOrder.Where(p => File.Exists(Path.Combine(projectRoot, p))).ToArray();
            if (scenes.Length == 0)
            {
                throw new Exception("[Colon5Build] no scenes found at expected paths under " + projectRoot);
            }
            Debug.Log("[Colon5Build] scenes (" + scenes.Length + "): " + string.Join(", ", scenes));
            EditorBuildSettings.scenes = scenes.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_4_6);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.narezany.colonfive");
            PlayerSettings.companyName = "Colon Five";
            PlayerSettings.productName = "COLON FIVE";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowUnsafeCode = true;
            PlayerSettings.runInBackground = true;

            Debug.Log("[Colon5Build] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " api=" + PlayerSettings.GetApiCompatibilityLevel(BuildTargetGroup.Android) +
                      " package=" + PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, "Colon5.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[Colon5Build] output: " + apk);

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
            Debug.Log("[Colon5Build] result=" + summary.result + " errors=" + summary.totalErrors +
                      " warnings=" + summary.totalWarnings + " size=" + summary.totalSize +
                      " time=" + summary.totalTime);
            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
                return;
            }
            if (!File.Exists(apk))
            {
                Debug.LogError("[Colon5Build] build reported success but APK is missing");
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
}
