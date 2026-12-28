using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ChargoggagBuild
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
                var found = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scene", "Assets" })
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
                Debug.Log("[ChargoggagBuild] discovered scenes: " + string.Join(", ", scenes));
            }
            Debug.Log("[ChargoggagBuild] enabled scenes: " + scenes.Length + " -> " + string.Join(", ", scenes));
            if (scenes.Length == 0)
                throw new Exception("[ChargoggagBuild] no scenes found");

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
                // Universal APK: 32-bit ARMv7 + 64-bit ARM64 together.
                // Mono on Unity 2022.3 Android only produces ARMv7, so use IL2CPP
                // for a true fat APK containing both ABIs.
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Minimal);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            }
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.narezany.chargoggag");
            PlayerSettings.companyName = "DefaultCompany";
            PlayerSettings.productName = "Chargoggag 2.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowUnsafeCode = true;
            Debug.Log("[ChargoggagBuild] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " stripping=" + PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            OptimizeProject();

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, arm64 ? "Chargoggag-arm64.apk" : "Chargoggag.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[ChargoggagBuild] output: " + apk);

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
            Debug.Log("[ChargoggagBuild] result=" + summary.result + " errors=" + summary.totalErrors +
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

    // ------------------------------------------------------------------
    // UsefullPack optimization: drop PostProcessing components and turn
    // shadows off on every Light in all prefabs and scenes (UsefullPack's
    // RemovePostProcessing.cs + RemoveLights.cs ShadowsOff mode).
    // ------------------------------------------------------------------
    private const string PostProcessingNamespace = "UnityEngine.Rendering.PostProcessing";

    private static void OptimizeProject()
    {
        int ppRemoved = 0, lightsOff = 0, prefabsChanged = 0, scenesChanged = 0;

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        Debug.Log("[ChargOpt] prefabs found: " + prefabGuids.Length);
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                continue;
            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(path);
                int r = StripPostProcessing(new[] { root });
                int l = DisableLightShadows(new[] { root });
                if (r > 0 || l > 0)
                {
                    prefabsChanged++;
                    ppRemoved += r;
                    lightsOff += l;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ChargOpt] skipped prefab " + path + ": " + e.Message);
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }
        }

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
        Debug.Log("[ChargOpt] scenes found: " + sceneGuids.Length);
        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                continue;
            try
            {
                UnityEngine.SceneManagement.Scene scene =
                    EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int r = StripPostProcessing(scene.GetRootGameObjects());
                int l = DisableLightShadows(scene.GetRootGameObjects());
                if (r > 0 || l > 0)
                {
                    scenesChanged++;
                    ppRemoved += r;
                    lightsOff += l;
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ChargOpt] skipped scene " + path + ": " + e.Message);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ChargOpt] post-processing removed=" + ppRemoved +
                  " lights shadows-off=" + lightsOff +
                  " prefabs changed=" + prefabsChanged +
                  " scenes changed=" + scenesChanged);
    }

    private static int StripPostProcessing(GameObject[] roots)
    {
        var targets = new List<Component>();
        foreach (var root in roots)
        {
            if (root == null) continue;
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue; // missing script
                var t = c.GetType();
                if (t.Namespace == PostProcessingNamespace) targets.Add(c);
            }
        }
        int count = 0;
        foreach (var c in targets.OrderBy(x => x.GetType().Name == "PostProcessLayer" ? 1 : 0).ToList())
        {
            if (c == null) continue;
            // Comes from a prefab asset; the prefab pass handles it.
            if (PrefabUtility.IsPartOfPrefabInstance(c) &&
                PrefabUtility.GetCorrespondingObjectFromSource(c) != null)
            {
                continue;
            }
            UnityEngine.Object.DestroyImmediate(c, true);
            count++;
        }
        return count;
    }

    private static int DisableLightShadows(GameObject[] roots)
    {
        int count = 0;
        foreach (var root in roots)
        {
            if (root == null) continue;
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (l == null || l.shadows == LightShadows.None) continue;
                l.shadows = LightShadows.None;
                EditorUtility.SetDirty(l);
                count++;
            }
        }
        return count;
    }

    private static int SceneRank(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        // Same order as the original game's globalgamemanagers scene list.
        if (name == "Warning") return 0;
        if (name == "MainMenu") return 1;
        if (name == "School") return 2;
        if (name == "Triple") return 3;
        if (name == "Cubed") return 4;
        if (name == "Four") return 5;
        if (name == "GameOverNormal") return 6;
        if (name == "GameOverVideo") return 7;
        if (name == "ResultsNormal") return 8;
        if (name == "ResultsVideo") return 9;
        if (name == "Secret") return 10;
        if (name == "TestRoom") return 11;
        return 20;
    }
}
