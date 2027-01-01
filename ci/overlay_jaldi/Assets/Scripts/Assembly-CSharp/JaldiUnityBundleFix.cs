using System;
using System.Reflection;
using UnityEngine;

// UniverseLib ships its UI bundle built for Windows, which Android cannot
// load. Replace the embedded bundle lookup with an Android-built bundle
// generated from the same fonts by JaldiBuild.cs.
public static class JaldiUnityBundleFix
{
    private static bool installed;
    private static AssetBundle uiBundle;

    public static void Install()
    {
        if (installed) return;
        installed = true;
        try
        {
            Type uiType = null;
            Assembly universe = null;
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length && uiType == null; i++)
            {
                try
                {
                    uiType = assemblies[i].GetType("UniverseLib.UI.UniversalUI", false);
                    if (uiType != null) universe = assemblies[i];
                }
                catch { }
            }
            if (uiType == null)
            {
                JaldiBepInExBootstrap.Log("ui fix: UniverseLib not loaded yet");
                installed = false;
                return;
            }
            MethodInfo loadString = null;
            MethodInfo[] methods = uiType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name != "LoadBundle") continue;
                ParameterInfo[] ps = methods[i].GetParameters();
                if (ps.Length == 1 && ps[0].ParameterType == typeof(string) && methods[i].ReturnType == typeof(AssetBundle))
                {
                    loadString = methods[i];
                    break;
                }
            }
            if (loadString == null)
            {
                JaldiBepInExBootstrap.Log("ui fix: LoadBundle(string) not found");
                installed = false;
                return;
            }

            Type harmonyType = null;
            Type harmonyMethodType = null;
            for (int i = 0; i < assemblies.Length; i++)
            {
                try
                {
                    if (harmonyType == null) harmonyType = assemblies[i].GetType("HarmonyLib.Harmony", false);
                    if (harmonyMethodType == null) harmonyMethodType = assemblies[i].GetType("HarmonyLib.HarmonyMethod", false);
                }
                catch { }
            }
            if (harmonyType == null || harmonyMethodType == null)
            {
                JaldiBepInExBootstrap.Log("ui fix: Harmony types not loaded");
                installed = false;
                return;
            }
            object harmony = Activator.CreateInstance(harmonyType, new object[] { "jaldi.unityexplorer.ui" });
            object harmonyMethod = Activator.CreateInstance(harmonyMethodType);
            FieldInfo methodField = harmonyMethodType.GetField("method", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (methodField == null)
            {
                JaldiBepInExBootstrap.Log("ui fix: HarmonyMethod.method missing");
                installed = false;
                return;
            }
            methodField.SetValue(harmonyMethod, typeof(JaldiUnityBundleFix).GetMethod("LoadBundlePrefix", BindingFlags.Static | BindingFlags.Public));

            bool patched = false;
            MethodInfo[] patchMethods = harmonyType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < patchMethods.Length && !patched; i++)
            {
                MethodInfo pm = patchMethods[i];
                if (pm.Name != "Patch") continue;
                ParameterInfo[] ps = pm.GetParameters();
                if (ps.Length < 2) continue;
                if (!typeof(MethodBase).IsAssignableFrom(ps[0].ParameterType)) continue;
                bool ok = true;
                for (int j = 1; j < ps.Length; j++)
                {
                    if (!ps[j].ParameterType.IsAssignableFrom(harmonyMethodType)) { ok = false; break; }
                }
                if (!ok) continue;
                object[] args = new object[ps.Length];
                args[0] = loadString;
                for (int j = 1; j < args.Length; j++) args[j] = (j == 1) ? harmonyMethod : null;
                try
                {
                    pm.Invoke(harmony, args);
                    patched = true;
                }
                catch (Exception e)
                {
                    Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                    JaldiBepInExBootstrap.Log("ui fix: Patch(" + ps.Length + ") failed: " + inner.Message);
                }
            }
            JaldiBepInExBootstrap.Log("ui fix: installed=" + patched + " universe=" + (universe != null ? universe.GetName().Name : "?"));
            if (!patched) installed = false;
        }
        catch (Exception e)
        {
            installed = false;
            JaldiBepInExBootstrap.Log("ui fix FAILED: " + e);
        }
    }

    public static bool LoadBundlePrefix(string name, ref AssetBundle __result)
    {
        AssetBundle bundle = GetUiBundle();
        if (bundle == null)
        {
            JaldiBepInExBootstrap.Log("ui fix: Android UI bundle missing, falling back to " + name);
            return true;
        }
        __result = bundle;
        JaldiBepInExBootstrap.Log("ui fix: supplied Android UI bundle for " + name);
        return false;
    }

    private static AssetBundle GetUiBundle()
    {
        if (uiBundle != null) return uiBundle;
        try
        {
            TextAsset asset = Resources.Load<TextAsset>("JaldiUi");
            if (asset == null)
            {
                JaldiBepInExBootstrap.Log("ui fix: Resources/JaldiUi.bytes missing");
                return null;
            }
            uiBundle = AssetBundle.LoadFromMemory(asset.bytes);
            JaldiBepInExBootstrap.Log("ui fix: loaded Android UI bundle bytes=" + asset.bytes.Length + " ok=" + (uiBundle != null));
        }
        catch (Exception e)
        {
            JaldiBepInExBootstrap.Log("ui fix: Android UI bundle load failed: " + e);
            uiBundle = null;
        }
        return uiBundle;
    }
}
