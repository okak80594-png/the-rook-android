using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ControlFreak2;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The Rook Android touch bootstrap: joystick, look trackpad, run, look behind,
// interact, pause, item slots and USE (Mouse1). No shield/dash.
// Also enforces low-cost rendering and repairs legacy TMP fonts at runtime.
public class MobileBootstrap : MonoBehaviour
{
    static MobileBootstrap instance;
    static GameObject persistentEventSystem;
    static readonly Dictionary<Type, bool> postFxCache = new Dictionary<Type, bool>();
    static bool nativeCaptured;
    static int nativeWidth;
    static int nativeHeight;
    static TMP_FontAsset fallbackFont;
    static bool fallbackTried;

    GameObject rig;
    GameObject panelGo;
    TouchControlPanel panel;
    GameControllerScript gc;
    bool addingButtons;
    static float hudFps;
    static float hudMs;
    static float hudAccum;
    static int hudFrames;
    GUIStyle hudStyle;
    float adaptTimer;
    static float resScale = 0.72f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (instance != null) return;
        UnityEngine.Input.multiTouchEnabled = true;
        UnityEngine.Input.simulateMouseWithTouches = true;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        ApplyLowQuality();

        var go = new GameObject("Rook MobileBootstrap");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MobileBootstrap>();

        persistentEventSystem = new GameObject("EventSystem (Rook)");
        persistentEventSystem.AddComponent<EventSystem>();
        persistentEventSystem.AddComponent<StandaloneInputModule>();
        DontDestroyOnLoad(persistentEventSystem);
    }

    static void ApplyLowQuality()
    {
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        QualitySettings.pixelLightCount = 1;
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;
        QualitySettings.lodBias = 0.25f;
        QualitySettings.maximumLODLevel = 0;
        Application.targetFrameRate = 60;
    }

    void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        StartCoroutine(DeferredApply());
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(DeferredApply());
    }

    IEnumerator DeferredApply()
    {
        yield return null;
        yield return null;
        ApplyScene();
    }

    void CleanupExtraEventSystems()
    {
        var all = FindObjectsOfType<EventSystem>(true);
        for (int i = 0; i < all.Length; i++)
        {
            var es = all[i];
            if (es == null) continue;
            if (persistentEventSystem != null && es.gameObject == persistentEventSystem) continue;
            Destroy(es.gameObject);
        }
    }

    void ApplyScene()
    {
        CleanupExtraEventSystems();
        ApplyLowQuality();
        ApplyResolution();
        ApplyCameras();
        ApplyPostFx();
        ApplyRenderersAndLights();
        ApplyFonts();

        gc = FindObjectOfType<GameControllerScript>();
        if (gc != null)
        {
            EnsureRig();
            if (rig != null) rig.SetActive(true);
        }
        else if (rig != null)
        {
            rig.SetActive(false);
        }
    }

    static void ApplyResolution()
    {
        if (!nativeCaptured)
        {
            nativeWidth = Screen.width;
            nativeHeight = Screen.height;
            nativeCaptured = nativeWidth > 0 && nativeHeight > 0;
        }
        if (!nativeCaptured) return;
        int w = Mathf.Max(480, Mathf.RoundToInt(nativeWidth * resScale));
        int h = Mathf.Max(270, Mathf.RoundToInt(nativeHeight * resScale));
        if (Screen.width != w || Screen.height != h)
        {
            Screen.SetResolution(w, h, true);
        }
    }

    static void ApplyCameras()
    {
        var cams = FindObjectsOfType<Camera>(true);
        for (int i = 0; i < cams.Length; i++)
        {
            var cam = cams[i];
            if (cam == null) continue;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;
            cam.renderingPath = RenderingPath.Forward;
            cam.depthTextureMode = DepthTextureMode.None;
            cam.useOcclusionCulling = true;
        }
    }

    static void ApplyPostFx()
    {
        int disabled = 0;
        var all = FindObjectsOfType<MonoBehaviour>(true);
        for (int i = 0; i < all.Length; i++)
        {
            var mb = all[i];
            if (mb == null || !mb.enabled) continue;
            var t = mb.GetType();
            bool bad;
            if (!postFxCache.TryGetValue(t, out bad))
            {
                string n = t.Name;
                bad = n == "DebugScript"
                    || n.IndexOf("PostProcess", StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Bloom", StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Crumple", StringComparison.OrdinalIgnoreCase) >= 0
                    || t.GetMethod("OnRenderImage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null;
                postFxCache[t] = bad;
            }
            if (bad)
            {
                mb.enabled = false;
                disabled++;
            }
        }
        if (disabled > 0) Debug.Log("[Rook-Mobile] disabled post-fx/debug behaviours: " + disabled);
    }

    static void ApplyRenderersAndLights()
    {
        var lights = FindObjectsOfType<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            var l = lights[i];
            if (l == null) continue;
            l.shadows = LightShadows.None;
        }

        var probes = FindObjectsOfType<ReflectionProbe>(true);
        for (int i = 0; i < probes.Length; i++)
        {
            if (probes[i] != null) probes[i].enabled = false;
        }
        var probeGroups = FindObjectsOfType<LightProbeGroup>(true);
        for (int i = 0; i < probeGroups.Length; i++)
        {
            if (probeGroups[i] != null) probeGroups[i].enabled = false;
        }

        RenderSettings.fog = false;
        var renderers = FindObjectsOfType<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null) continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.allowOcclusionWhenDynamic = false;
        }
    }

    static bool IsFontBroken(TMP_FontAsset fa)
    {
        if (fa == null) return true;
        var chars = fa.characterTable;
        if (chars == null || chars.Count == 0) return true;
        var atlases = fa.atlasTextures;
        if (atlases == null || atlases.Length == 0 || atlases[0] == null) return true;
        return false;
    }

    static void AddFallbackFont(TMP_FontAsset fa, TMP_FontAsset fb)
    {
        if (fa == null || fb == null || fa == fb) return;
        try
        {
            if (fa.fallbackFontAssetTable == null)
                fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!fa.fallbackFontAssetTable.Contains(fb))
                fa.fallbackFontAssetTable.Add(fb);
        }
        catch (Exception) { }
    }

    static void ApplyFonts()
    {
        if (!fallbackTried)
        {
            fallbackTried = true;
            var f = Resources.Load<Font>("RookSans");
            if (f != null)
            {
                try
                {
                    fallbackFont = TMP_FontAsset.CreateFontAsset(f);
                    if (fallbackFont != null)
                    {
                        fallbackFont.name = "RookSans Fallback";
                        fallbackFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                        DontDestroyOnLoad(fallbackFont);
                        Debug.Log("[Rook-Mobile] dynamic fallback font ready");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Rook-Mobile] fallback font creation failed: " + e.Message);
                }
            }
            else
            {
                Debug.LogWarning("[Rook-Mobile] Resources/RookSans.ttf missing");
            }
        }

        var texts = FindObjectsOfType<TMP_Text>(true);
        int repaired = 0;
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null) continue;
            var fa = t.font;
            if (fallbackFont != null && IsFontBroken(fa))
            {
                try
                {
                    t.font = fallbackFont;
                    t.fontSharedMaterial = fallbackFont.material;
                    t.ForceMeshUpdate();
                    repaired++;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Rook-Mobile] TMP fallback failed: " + e.Message);
                }
            }
            else if (fallbackFont != null)
            {
                AddFallbackFont(fa, fallbackFont);
                if (t.fontSharedMaterial == null && fa.material != null)
                    t.fontSharedMaterial = fa.material;
            }
        }
        if (repaired > 0) Debug.Log("[Rook-Mobile] TMP texts repaired with fallback: " + repaired);
    }

    static Transform FindGroupRoot(Transform t, Transform envRoot)
    {
        var chain = new List<Transform>();
        var cur = t;
        while (cur != null && cur != envRoot)
        {
            chain.Add(cur);
            cur = cur.parent;
        }
        if (cur != envRoot || chain.Count == 0) return null;
        if (chain.Count >= 3) return chain[chain.Count - 3];
        if (chain.Count == 2) return chain[chain.Count - 2];
        return chain[chain.Count - 1];
    }

    void OptimizeEnvironment()
    {
        var envGo = GameObject.Find("Environment");
        if (envGo == null) return;
        var envRoot = envGo.transform;

        var groups = new Dictionary<Transform, List<MeshRenderer>>();
        var allRenderers = envGo.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < allRenderers.Length; i++)
        {
            var mr = allRenderers[i];
            if (mr == null) continue;
            var key = FindGroupRoot(mr.transform, envRoot);
            if (key == null) continue;
            List<MeshRenderer> list;
            if (!groups.TryGetValue(key, out list))
            {
                list = new List<MeshRenderer>();
                groups.Add(key, list);
            }
            list.Add(mr);
        }

        int combinedGroups = 0;
        int combinedRenderers = 0;
        foreach (var kv in groups)
        {
            var root = kv.Key;
            var list = kv.Value;
            if (root == null || list == null || list.Count < 2) continue;

            var mbs = root.GetComponentsInChildren<MonoBehaviour>(true);
            bool hasScript = false;
            for (int i = 0; i < mbs.Length; i++)
            {
                if (mbs[i] != null) { hasScript = true; break; }
            }
            if (hasScript) continue;
            if (root.GetComponentsInChildren<Animator>(true).Length > 0) continue;
            if (root.GetComponentsInChildren<Rigidbody>(true).Length > 0) continue;
            if (root.GetComponentsInChildren<Cloth>(true).Length > 0) continue;
            if (root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0) continue;
            if (root.GetComponentsInChildren<ParticleSystem>(true).Length > 0) continue;

            bool ok = true;
            for (int i = 0; i < list.Count; i++)
            {
                var mr = list[i];
                if (mr == null || !mr.gameObject.activeInHierarchy || !mr.enabled) { ok = false; break; }
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) { ok = false; break; }
                if (mr.sharedMaterials == null || mr.sharedMaterials.Length == 0) { ok = false; break; }
            }
            if (!ok) continue;

            try
            {
                StaticBatchingUtility.Combine(root.gameObject);
                combinedGroups++;
                combinedRenderers += list.Count;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Rook-Mobile] batch skipped for " + root.name + ": " + e.Message);
            }
        }
        if (combinedGroups > 0)
            Debug.Log("[Rook-Mobile] static-batched groups=" + combinedGroups + " renderers=" + combinedRenderers);
    }

    void EnsureRig()
    {
        if (rig == null)
        {
            var prefab = Resources.Load<GameObject>("CF2-Rig");
            if (prefab == null)
            {
                Debug.LogError("[Rook-Mobile] Resources/CF2-Rig.prefab not found!");
                return;
            }
            rig = Instantiate(prefab, transform);
            rig.name = "CF2-Rig";
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.identity;
            rig.transform.localScale = Vector3.one;
        }
        if (!rig.activeSelf) rig.SetActive(true);

        Transform canvasT = rig.transform.Find("CF2-Canvas");
        if (canvasT != null)
        {
            canvasT.localPosition = Vector3.zero;
            canvasT.localRotation = Quaternion.identity;
            canvasT.localScale = Vector3.one;
            var canvas = canvasT.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
            }
            var scaler = canvasT.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.enabled = true;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(800f, 450f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 1f;
                scaler.referencePixelsPerUnit = 100f;
            }
        }

        Transform panelT = rig.transform.Find("CF2-Canvas/CF2-Panel");
        if (panelT != null)
        {
            if (panelGo != panelT.gameObject)
            {
                panelGo = panelT.gameObject;
                panel = panelGo.GetComponent<TouchControlPanel>();
                var addon = panelGo.GetComponent<TouchControlPanelUnityUiAddOn>();
                if (addon != null) addon.enabled = false;
                if (panel != null) panel.InvalidateHierarchy();
            }
            panelGo.SetActive(true);
        }
        else
        {
            Debug.LogError("[Rook-Mobile] CF2-Panel not found");
        }

        if (!addingButtons && panelGo != null)
        {
            addingButtons = true;
            AddUseButton();
        }
    }

    void AddUseButton()
    {
        Transform interaction = panelGo.transform.Find("Interaction");
        if (interaction == null)
        {
            Debug.LogError("[Rook-Mobile] Interaction button not found");
            return;
        }
        CreateButton(interaction, "USE", new Vector2(-62.6f, 160f), new Vector2(95f, 95f), "Fire2");
        if (panel != null) panel.InvalidateHierarchy();
    }

    void CreateButton(Transform source, string labelText, Vector2 anchoredPos, Vector2 size, string axisName)
    {
        GameObject go = Instantiate(source.gameObject, panelGo.transform);
        go.name = labelText;
        go.transform.SetAsLastSibling();
        var rt = go.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.localScale = Vector3.one;
            rt.sizeDelta = size;
        }

        Transform oldIcon = go.transform.Find("Interaction-Sprite");
        if (oldIcon != null) Destroy(oldIcon.gameObject);

        var tb = go.GetComponent<TouchButton>();
        if (tb != null)
        {
            tb.toggle = false;
            tb.pressBinding.Clear();
            tb.pressBinding.Enable();
            if (!string.IsNullOrEmpty(axisName))
                tb.pressBinding.AddAxis().SetAxis(axisName, true);
        }

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelGo.transform.SetParent(go.transform, false);
        var lrt = (RectTransform)labelGo.transform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        lrt.localScale = Vector3.one;
        var text = labelGo.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = labelText;
        text.fontSize = 22;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        var shadow = labelGo.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1.2f, -1.2f);
    }

    void FeedTouches()
    {
        int tc = UnityEngine.Input.touchCount;
        for (int i = 0; i < tc; i++)
        {
            Touch t = UnityEngine.Input.GetTouch(i);
            var d = new TouchControlPanel.SystemTouchEventData();
            d.id = t.fingerId;
            d.pos = t.position;
            d.cam = null;
            d.isMouseEvent = false;
            if (t.phase == TouchPhase.Began)
                panel.OnSystemTouchStart(d);
            else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                panel.OnSystemTouchMove(d);
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                panel.OnSystemTouchEnd(d);
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > 0f)
        {
            hudAccum += dt;
            hudFrames++;
            if (hudAccum >= 0.5f)
            {
                hudFps = hudFrames / hudAccum;
                hudMs = 1000f * hudAccum / hudFrames;
                hudAccum = 0f;
                hudFrames = 0;
            }
        }
        if (rig != null)
        {
            bool show = gc != null;
            if (rig.activeSelf != show) rig.SetActive(show);
        }
        if (Time.frameCount % 120 == 0) ApplyLowQuality();
        UnityEngine.Input.simulateMouseWithTouches = true;
        if (rig != null && rig.activeSelf && panel != null)
            FeedTouches();

        adaptTimer += dt;
        if (adaptTimer >= 3f)
        {
            adaptTimer = 0f;
            AdaptResolution();
        }
    }

    void AdaptResolution()
    {
        if (Time.frameCount < 90 || hudFps <= 0f) return;
        float s = resScale;
        if (hudFps < 50f && s > 0.45f)
        {
            s = Mathf.Max(0.45f, s - 0.08f);
            float newScale = s;
            resScale = s;
            Debug.Log("[Rook-Mobile] low fps " + hudFps.ToString("0.0") + ", lowering render scale to " + newScale.ToString("0.00"));
            ApplyResolution();
        }
    }

    void OnGUI()
    {
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label);
            hudStyle.fontSize = 18;
            hudStyle.alignment = TextAnchor.UpperLeft;
        }
        float scale = Mathf.Max(1f, Screen.height / 720f);
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        string label = string.Format("FPS {0:0} | {1:0.0}ms | {2}x{3} | {4:0}%", hudFps, hudMs, Screen.width, Screen.height, resScale * 100f);
        Rect r = new Rect(10f, 8f, 640f, 32f);
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), label, hudStyle);
        GUI.color = hudFps < 30f ? new Color(1f, 0.4f, 0.4f, 0.95f) : new Color(0.6f, 1f, 0.6f, 0.95f);
        GUI.Label(r, label, hudStyle);
        GUI.color = oldColor;
        GUI.matrix = old;
    }
}
