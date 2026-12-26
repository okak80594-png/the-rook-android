using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public class CrackHouseManifestPostprocessor : IPostGenerateGradleAndroidProject
{
    public int callbackOrder { get { return 100; } }

    public void OnPostGenerateGradleAndroidProject(string basePath)
    {
        try
        {
            string[] candidates = new string[]
            {
                Path.Combine(basePath, "src", "main", "AndroidManifest.xml"),
                Path.Combine(basePath, "unityLibrary", "src", "main", "AndroidManifest.xml")
            };
            string manifest = null;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i])) { manifest = candidates[i]; break; }
            }
            if (manifest == null)
            {
                Debug.LogWarning("[CrackHouseBuild] AndroidManifest.xml not found under " + basePath);
                return;
            }
            string xml = File.ReadAllText(manifest);
            string perms =
                "    <uses-permission android:name=\"android.permission.READ_EXTERNAL_STORAGE\" android:maxSdkVersion=\"32\" />\n" +
                "    <uses-permission android:name=\"android.permission.READ_MEDIA_AUDIO\" />\n" +
                "    <uses-permission android:name=\"android.permission.READ_MEDIA_IMAGES\" />\n";
            if (!xml.Contains("android.permission.READ_MEDIA_AUDIO"))
            {
                int idx = xml.IndexOf("<application");
                if (idx >= 0)
                {
                    xml = xml.Insert(idx, perms);
                }
            }
            // Wide phone screens (20:9 / 21:9): raise the Android max aspect
            // ratio cap from Unity's default 2.1 to 2.4 so the app fills the
            // native screen instead of being letterboxed in a smaller window.
            if (xml.Contains("android:maxAspectRatio="))
            {
                xml = Regex.Replace(xml, "android:maxAspectRatio=\"[^\"]*\"", "android:maxAspectRatio=\"2.4\"");
            }
            else
            {
                int appIdx = xml.IndexOf("<application");
                if (appIdx >= 0)
                {
                    int close = xml.IndexOf('>', appIdx);
                    if (close > appIdx)
                    {
                        int at = close;
                        int slash = close - 1;
                        while (slash > appIdx && char.IsWhiteSpace(xml[slash])) slash--;
                        if (xml[slash] == '/') at = slash;
                        xml = xml.Insert(at, "\n        android:maxAspectRatio=\"2.4\"");
                    }
                }
            }
            File.WriteAllText(manifest, xml);
            Debug.Log("[CrackHouseBuild] media permissions + maxAspectRatio=2.4 written to " + manifest);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CrackHouseBuild] manifest postprocess failed: " + e);
        }
    }
}

public static class CrackHouseBuild
{
    private const string StagedLoadingScenePath = "Assets/Scenes/CrackHouseStagedLoading.unity";

    private static void EnsureStagedLoadingScene()
    {
        try
        {
            if (!File.Exists(StagedLoadingScenePath))
            {
                string dir = Path.GetDirectoryName(StagedLoadingScenePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var empty = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(empty, StagedLoadingScenePath);
                EditorSceneManager.CloseScene(empty, true);
                AssetDatabase.Refresh();
                Debug.Log("[CrackHouseBuild] created staged loading scene");
            }
            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => s.path == StagedLoadingScenePath))
            {
                list.Add(new EditorBuildSettingsScene(StagedLoadingScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
                Debug.Log("[CrackHouseBuild] added staged loading scene to build settings");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CrackHouseBuild] staged loading scene setup failed: " + e);
        }
    }

    public static void PerformBuild()
    {
        try
        {
            EnsureStagedLoadingScene();
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
            Debug.Log("[CrackHouseBuild] enabled scenes: " + scenes.Length + " -> " + string.Join(", ", scenes));
            if (scenes.Length == 0)
                throw new Exception("[CrackHouseBuild] no enabled scenes");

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
            PlayerSettings.bundleVersion = "1.6";
            PlayerSettings.Android.bundleVersionCode = 22;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.narezany.crackhouse");
            PlayerSettings.companyName = "OE77 Studios";
            PlayerSettings.productName = "Raldi's CrackHouse Modded";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.allowUnsafeCode = true;
            Debug.Log("[CrackHouseBuild] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " stripping=" + PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, "CrackHouse.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[CrackHouseBuild] output: " + apk);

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
            Debug.Log("[CrackHouseBuild] result=" + summary.result + " errors=" + summary.totalErrors +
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
}
