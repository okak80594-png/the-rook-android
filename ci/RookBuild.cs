using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class RookBuild
{
    public static void PerformBuild()
    {
        try
        {
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
            Debug.Log("[RookBuild] enabled scenes: " + scenes.Length + " -> " + string.Join(", ", scenes));
            if (scenes.Length == 0)
                throw new Exception("[RookBuild] no enabled scenes");

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            // ARM64 on Android requires IL2CPP in Unity 2022.3 (Mono is ARMv7 only).
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.bundleVersion = "1.6.0";
            PlayerSettings.Android.bundleVersionCode = 10;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.narezany.therook");
            PlayerSettings.companyName = "Narezany";
            PlayerSettings.productName = "THE ROOK!!!";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowUnsafeCode = true;
            Debug.Log("[RookBuild] backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) +
                      " archs=" + PlayerSettings.Android.targetArchitectures +
                      " stripping=" + PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android) +
                      " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode);

            MarkStaticForBatching(scenes);

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var outDir = Path.Combine(projectRoot, "build", "Android");
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, "TheRook.apk");
            if (File.Exists(apk)) File.Delete(apk);
            Debug.Log("[RookBuild] output: " + apk);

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
            Debug.Log("[RookBuild] result=" + summary.result + " errors=" + summary.totalErrors +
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

    static void ConvertCubeColliders(UnityEngine.SceneManagement.Scene scene, string path)
    {
        // The exported school has ~2600 non-convex MeshColliders that all use the
        // built-in 1x1x1 cube mesh. Replace them with equivalent BoxColliders:
        // same collision shape, far cheaper broadphase/raycasts, no mesh cooking.
        int converted = 0;
        int skipped = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            var cols = root.GetComponentsInChildren<MeshCollider>(true);
            foreach (var mc in cols)
            {
                if (mc == null) continue;
                if (mc.convex || mc.isTrigger) { skipped++; continue; }
                var mesh = mc.sharedMesh;
                if (mesh == null || mesh.name != "Cube") { skipped++; continue; }
                if (Vector3.Distance(mesh.bounds.center, Vector3.zero) > 0.01f ||
                    Vector3.Distance(mesh.bounds.size, Vector3.one) > 0.01f) { skipped++; continue; }
                try
                {
                    var go = mc.gameObject;
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = Vector3.zero;
                    bc.size = Vector3.one;
                    bc.isTrigger = false;
                    UnityEngine.Object.DestroyImmediate(mc);
                    converted++;
                }
                catch (Exception) { skipped++; }
            }
        }
        if (converted > 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("[RookBuild] cube MeshColliders -> BoxColliders: converted=" + converted + " skipped=" + skipped + " in " + path);
    }

    static void MarkStaticForBatching(string[] scenes)
    {
        int totalMarked = 0;
        foreach (var path in scenes)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
            ConvertCubeColliders(scene, path);
            int marked = 0;
            int skipped = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var mr in renderers)
                {
                    if (mr == null) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (!mr.gameObject.activeInHierarchy) { skipped++; continue; }
                    bool dynamic = false;
                    for (var t = mr.transform; t != null; t = t.parent)
                    {
                        if (t.GetComponent<MonoBehaviour>() != null
                            || t.GetComponent<Animator>() != null
                            || t.GetComponent<Rigidbody>() != null
                            || t.GetComponent<Rigidbody2D>() != null
                            || t.GetComponent<Cloth>() != null
                            || t.GetComponent<ParticleSystem>() != null
                            || t.GetComponent<SkinnedMeshRenderer>() != null)
                        {
                            dynamic = true;
                            break;
                        }
                    }
                    if (dynamic) { skipped++; continue; }
                    // Batching only: the exported school's Umbra bake produced broken
                    // PVS data that culled almost every wall/floor. Keep static
                    // batching, never mark occluders/occludees and never bake Umbra.
                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.BatchingStatic);
                    marked++;
                }
            }
            if (marked > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[RookBuild] static batching marked " + marked + " renderers, skipped " + skipped + " in " + path);
            totalMarked += marked;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[RookBuild] static batching total marked: " + totalMarked + " (occlusion culling bake disabled)");
    }

}
