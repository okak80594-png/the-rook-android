using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
        string[] uiAssetNames =
        {
            uiDir + "/CONSOLA.ttf",
            uiDir + "/arial.ttf",
            uiDir + "/DefaultUI.shader",
        };
        foreach (var assetName in uiAssetNames)
        {
            UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetName);
            if (obj == null)
                throw new Exception("[JaldiBuild] missing UI asset: " + assetName);
            Debug.Log("[JaldiBuild] UI asset " + assetName + " -> " + obj.GetType().Name + " name=" + obj.name);
        }

        string bundleDir = Path.Combine(projectRoot, "build", "JaldiUiOut");
        if (Directory.Exists(bundleDir)) Directory.Delete(bundleDir, true);
        Directory.CreateDirectory(bundleDir);
        var build = new AssetBundleBuild
        {
            assetBundleName = "jaldi_ui_assets",
            assetNames = uiAssetNames,
            addressableNames = new[] { "CONSOLA", "arial", "DefaultUI" },
        };
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
            bundleDir,
            new[] { build },
            BuildAssetBundleOptions.UncompressedAssetBundle | BuildAssetBundleOptions.ForceRebuildAssetBundle,
            BuildTarget.Android);
        if (manifest == null)
            throw new Exception("[JaldiBuild] BuildAssetBundles failed");
        string bundlePath = Path.Combine(bundleDir, "jaldi_ui_assets");
        foreach (string bf in Directory.GetFiles(bundleDir))
            Debug.Log("[JaldiBuild] bundle output " + Path.GetFileName(bf) + " bytes=" + new FileInfo(bf).Length);
        if (!File.Exists(bundlePath))
            throw new Exception("[JaldiBuild] UI bundle missing: " + bundlePath);
        byte[] bytes = File.ReadAllBytes(bundlePath);
        if (bytes.Length < 200000)
            throw new Exception("[JaldiBuild] Android UI bundle unexpectedly small: " + bytes.Length);
        Debug.Log("[JaldiBuild] Android UI bundle bytes=" + bytes.Length);
        PatchBundledUniverseLib(projectRoot, bytes);
    }

    private static void PatchBundledUniverseLib(string projectRoot, byte[] bundleBytes)
    {
        string archivePath = Path.Combine(projectRoot, "Assets", "Resources", "JaldiBepInEx.bytes");
        if (!File.Exists(archivePath))
            throw new Exception("[JaldiBuild] bundled BepInEx archive missing: " + archivePath);
        byte[] archive = File.ReadAllBytes(archivePath);
        var paths = new List<string>();
        var datas = new List<byte[]>();
        string refsDir = Path.Combine(projectRoot, "build", "JaldiCecilRefs");
        if (Directory.Exists(refsDir)) Directory.Delete(refsDir, true);
        Directory.CreateDirectory(refsDir);
        using (var ms = new MemoryStream(archive))
        using (var br = new BinaryReader(ms))
        {
            string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
            if (magic != "JBE1")
                throw new Exception("[JaldiBuild] bad archive magic: " + magic);
            int count = br.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                int pathLen = br.ReadInt32();
                string rel = Encoding.UTF8.GetString(br.ReadBytes(pathLen));
                long dataLen = br.ReadInt64();
                byte[] data = br.ReadBytes((int)dataLen);
                if (data.Length != (int)dataLen)
                    throw new Exception("[JaldiBuild] truncated archive entry: " + rel);
                if (rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    string dst = Path.Combine(refsDir, Path.GetFileName(rel));
                    if (!File.Exists(dst)) File.WriteAllBytes(dst, data);
                    else if (new FileInfo(dst).Length != data.Length)
                        Debug.Log("[JaldiBuild] duplicate ref skipped: " + rel);
                }
                paths.Add(rel);
                datas.Add(data);
            }
        }
        bool patched = false;
        for (int i = 0; i < paths.Count; i++)
        {
            if (paths[i] != "plugins/sinai-dev-UnityExplorer/UniverseLib.Mono.dll") continue;
            datas[i] = PatchUniverseLibDll(datas[i], bundleBytes, refsDir);
            patched = true;
        }
        if (!patched)
            throw new Exception("[JaldiBuild] UniverseLib.Mono.dll missing in archive");
        Debug.Log("[JaldiBuild] Cecil refs=" + Directory.GetFiles(refsDir).Length);
        using (var outMs = new MemoryStream())
        using (var bw = new BinaryWriter(outMs))
        {
            bw.Write(Encoding.ASCII.GetBytes("JBE1"));
            bw.Write(paths.Count);
            for (int i = 0; i < paths.Count; i++)
            {
                byte[] pb = Encoding.UTF8.GetBytes(paths[i]);
                bw.Write(pb.Length);
                bw.Write(pb);
                bw.Write((long)datas[i].Length);
                bw.Write(datas[i]);
            }
            bw.Flush();
            File.WriteAllBytes(archivePath, outMs.ToArray());
        }
        AssetDatabase.ImportAsset("Assets/Resources/JaldiBepInEx.bytes", ImportAssetOptions.ForceUpdate);
        Debug.Log("[JaldiBuild] patched UniverseLib embedded UI bundle");
    }

    private static byte[] PatchUniverseLibDll(byte[] dllBytes, byte[] bundleBytes, string refsDir)
    {
        using (var inMs = new MemoryStream(dllBytes))
        using (var outMs = new MemoryStream())
        {
            var resolver = new Mono.Cecil.DefaultAssemblyResolver();
            resolver.AddSearchDirectory(refsDir);
            var readerParams = new Mono.Cecil.ReaderParameters { AssemblyResolver = resolver };
            Mono.Cecil.AssemblyDefinition asm = Mono.Cecil.AssemblyDefinition.ReadAssembly(inMs, readerParams);
            Mono.Cecil.ModuleDefinition module = asm.MainModule;
            bool replaced = false;
            for (int i = module.Resources.Count - 1; i >= 0; i--)
            {
                if (module.Resources[i].Name == "UniverseLib.Resources.modern.bundle")
                {
                    module.Resources.RemoveAt(i);
                    module.Resources.Add(new Mono.Cecil.EmbeddedResource(
                        "UniverseLib.Resources.modern.bundle",
                        Mono.Cecil.ManifestResourceAttributes.Public,
                        bundleBytes));
                    replaced = true;
                }
            }
            if (!replaced)
                throw new Exception("[JaldiBuild] modern UI bundle resource not found in UniverseLib");
            asm.Write(outMs);
            byte[] result = outMs.ToArray();
            using (var checkMs = new MemoryStream(result))
            {
                var check = Mono.Cecil.AssemblyDefinition.ReadAssembly(checkMs, new Mono.Cecil.ReaderParameters { AssemblyResolver = resolver });
                bool found = false;
                foreach (var res in check.MainModule.Resources)
                {
                    if (res.Name != "UniverseLib.Resources.modern.bundle") continue;
                    var emb = res as Mono.Cecil.EmbeddedResource;
                    if (emb != null)
                    {
                        using (var rs = emb.GetResourceStream())
                        using (var copy = new MemoryStream())
                        {
                            rs.CopyTo(copy);
                            found = copy.Length == bundleBytes.Length;
                        }
                    }
                }
                if (!found)
                    throw new Exception("[JaldiBuild] patched UniverseLib resource verification failed");
            }
            Debug.Log("[JaldiBuild] patched UniverseLib dll bytes=" + result.Length + " bundle=" + bundleBytes.Length);
            return result;
        }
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
