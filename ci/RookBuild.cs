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
            PlayerSettings.bundleVersion = "1.5.9";
            PlayerSettings.Android.bundleVersionCode = 9;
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
                    var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic;
                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject, flags);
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
            if (marked > 0)
                BakeOcclusion(scene, path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[RookBuild] static batching total marked: " + totalMarked);
    }

    static void BakeOcclusion(UnityEngine.SceneManagement.Scene scene, string path)
    {
        // Inactive helper cubes that partition the school for Umbra: enable them
        // only while baking so they act as occluders, then hide them again.
        var blockers = new System.Collections.Generic.List<GameObject>();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "OcclusionBlockers")
                    blockers.Add(t.gameObject);
            }
        }
        foreach (var b in blockers)
        {
            b.SetActive(true);
            // The helper cubes are occluders only; make sure they carry the flag.
            foreach (var mr in b.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr != null) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.OccluderStatic);
            }
        }
        try
        {
            // AssetRipper exported zeroed bake settings (smallestOccluder=0 etc.)
            // which makes Umbra reject the job with "Invalid computation parameters".
            StaticOcclusionCulling.SetDefaultOcclusionBakeSettings();
            StaticOcclusionCulling.smallestOccluder = 5f;
            StaticOcclusionCulling.smallestHole = 0.25f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool ok = StaticOcclusionCulling.Compute();
            sw.Stop();
            Debug.Log("[RookBuild] occlusion bake ok=" + ok + " time=" + sw.Elapsed.TotalSeconds.ToString("0.0") + "s size=" + StaticOcclusionCulling.umbraDataSize +
                      " blockers=" + blockers.Count +
                      " params=" + StaticOcclusionCulling.smallestOccluder + "/" + StaticOcclusionCulling.smallestHole + "/" + StaticOcclusionCulling.backfaceThreshold +
                      " scene=" + path);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RookBuild] occlusion bake failed for " + path + ": " + e.Message);
        }
        foreach (var b in blockers) if (b != null) b.SetActive(false);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
