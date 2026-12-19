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

// Raycast helpers that stay correct while the game camera renders into a
// scaled RenderTexture (ScreenPointToRay would use RT pixels otherwise).
public static class RookDisplay
{
    public static Ray ScreenPointRay(Vector3 screenPos)
    {
        var cam = Camera.main;
        if (cam == null) return new Ray(Vector3.zero, Vector3.forward);
        float x = Screen.width > 0 ? screenPos.x / Screen.width : 0.5f;
        float y = Screen.height > 0 ? screenPos.y / Screen.height : 0.5f;
        return cam.ViewportPointToRay(new Vector3(x, y, 0f));
    }
}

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
    float screenCheckTimer;
    float refreshHz = 90f;
    static float resScale = 0.55f;
    const float MinResScale = 0.35f;
    const int TargetFps = 90;

    RenderTexture scaledRT;
    Canvas displayCanvas;
    RawImage displayImage;
    Camera displayCam;

    InputManager inputManager;
    RectTransform itemButtonRect;
    RawImage itemButtonImage;
    Button itemButton;
    TouchButton interactionTb;
    TouchButton mirrorTb;
    TouchButton pauseTb;
    TouchButton runTb;
    TouchButton[] slotTbs;
    MethodInfo useItemMethod;
    MethodInfo updateItemSelectionMethod;
    string hudLabel = "FPS ...";

    static readonly KeyCode[] DefaultPrimary = {
        KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S, KeyCode.None, KeyCode.None,
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.LeftShift,
        KeyCode.Space, KeyCode.Space, KeyCode.Escape
    };
    static readonly KeyCode[] DefaultSecondary = {
        KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.Mouse0, KeyCode.Mouse1,
        KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
        KeyCode.None, KeyCode.None, KeyCode.None
    };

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
        QualitySettings.masterTextureLimit = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        QualitySettings.pixelLightCount = 1;
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;
        QualitySettings.lodBias = 1f;
        QualitySettings.maximumLODLevel = 0;
        RenderSettings.fog = false;
        Application.targetFrameRate = TargetFps;
        Physics.autoSyncTransforms = false;
        Physics.reuseCollisionCallbacks = true;
        Time.fixedDeltaTime = 0.0333333f;
        Time.maximumDeltaTime = 0.1f;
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

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            ApplyLowQuality();
            refreshRequested = false;
            RequestMaxRefreshRate();
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused)
        {
            ApplyLowQuality();
            refreshRequested = false;
            RequestMaxRefreshRate();
        }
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
        CaptureRefreshRate();
        RequestMaxRefreshRate();
        CaptureScreen();
        var canvases = FindObjectsOfType<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
            if (canvases[i] != null) canvases[i].pixelPerfect = false;
        gc = FindObjectOfType<GameControllerScript>();
        ApplyCameras();
        ApplyPostFx();
        ApplyRenderersAndLights();
        ApplyFonts();
        SanitizeInputManager();
        if (gc != null)
        {
            EnsureRig();
            if (rig != null) rig.SetActive(true);
        }
        else if (rig != null)
        {
            rig.SetActive(false);
        }
        ReleaseDisplay();
        UpdateItemIcon();
    }

    static void CaptureScreen()
    {
        if (Screen.width > 0 && Screen.height > 0)
        {
            nativeWidth = Screen.width;
            nativeHeight = Screen.height;
            nativeCaptured = true;
        }
    }

    void CaptureRefreshRate()
    {
        try
        {
            double hz = Screen.currentResolution.refreshRateRatio.value;
            if (hz > 1.0 && hz < 240.0) refreshHz = (float)hz;
        }
        catch (Exception) { }
    }

    static bool refreshRequested;
    static int refreshAttempts;

    static void RequestMaxRefreshRate()
    {
        if (refreshRequested) return;
        if (Application.platform != RuntimePlatform.Android) { refreshRequested = true; return; }
        try
        {
            var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            if (activity == null) return;
            var window = activity.Call<AndroidJavaObject>("getWindow");
            var attrs = window.Call<AndroidJavaObject>("getAttributes");
            var wm = activity.Call<AndroidJavaObject>("getWindowManager");
            var display = wm.Call<AndroidJavaObject>("getDefaultDisplay");
            var modes = display.Call<AndroidJavaObject[]>("getSupportedModes");
            if (modes == null || modes.Length == 0) return;
            int dw = display.Call<int>("getWidth");
            int dh = display.Call<int>("getHeight");
            int bestId = -1;
            float bestHz = 0f;
            bool bestNative = false;
            for (int i = 0; i < modes.Length; i++)
            {
                var m = modes[i];
                if (m == null) continue;
                float hz = m.Call<float>("getRefreshRate");
                int mw = m.Call<int>("getPhysicalWidth");
                int mh = m.Call<int>("getPhysicalHeight");
                bool native = (mw == dw && mh == dh) || (mw == dh && mh == dw);
                if (bestId < 0 || (native && !bestNative) || (native == bestNative && hz > bestHz + 0.05f))
                {
                    bestId = m.Call<int>("getModeId");
                    bestHz = hz;
                    bestNative = native;
                }
            }
            if (bestId >= 0)
            {
                attrs.Set("preferredDisplayModeId", bestId);
                window.Call("setAttributes", attrs);
                Debug.Log("[Rook-Mobile] display mode requested id=" + bestId + " hz=" + bestHz.ToString("0.0") + " native=" + bestNative);
                refreshRequested = true;
            }
        }
        catch (Exception e)
        {
            refreshAttempts++;
            if (refreshAttempts <= 3)
                Debug.LogWarning("[Rook-Mobile] refresh request failed: " + e.Message);
            if (refreshAttempts >= 12) refreshRequested = true;
        }
    }

    void EnsureDisplayCanvas()
    {
        if (displayCanvas != null) return;
        var go = new GameObject("Rook Display Canvas", typeof(Canvas));
        go.transform.SetParent(null, false);
        DontDestroyOnLoad(go);
        displayCanvas = go.GetComponent<Canvas>();
        displayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        displayCanvas.sortingOrder = -1000;

        var imgGo = new GameObject("Screen", typeof(RectTransform), typeof(RawImage));
        imgGo.transform.SetParent(go.transform, false);
        var rt = (RectTransform)imgGo.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        displayImage = imgGo.GetComponent<RawImage>();
        displayImage.raycastTarget = false;
        displayImage.color = Color.white;
        displayImage.uvRect = new Rect(0f, 0f, 1f, 1f);
    }

    void ReleaseDisplay()
    {
        if (displayCam != null) displayCam.targetTexture = null;
        displayCam = null;
        if (displayCanvas != null && displayCanvas.gameObject.activeSelf)
            displayCanvas.gameObject.SetActive(false);
        if (scaledRT != null)
        {
            var old = scaledRT;
            scaledRT = null;
            if (displayImage != null) displayImage.texture = null;
            old.Release();
            Destroy(old);
        }
    }

    void ApplyDisplay()
    {
        if (gc == null || !nativeCaptured)
        {
            ReleaseDisplay();
            return;
        }
        if (!nativeCaptured) CaptureScreen();
        int w = Mathf.Max(320, Mathf.RoundToInt(nativeWidth * resScale));
        int h = Mathf.Max(180, Mathf.RoundToInt(nativeHeight * resScale));
        w &= ~1;
        h &= ~1;

        if (scaledRT == null || scaledRT.width != w || scaledRT.height != h)
        {
            if (displayCam != null) displayCam.targetTexture = null;
            if (scaledRT != null)
            {
                var old = scaledRT;
                scaledRT = null;
                old.Release();
                Destroy(old);
            }
            scaledRT = new RenderTexture(w, h, 24, RenderTextureFormat.Default);
            scaledRT.name = "RookScaledRT";
            scaledRT.filterMode = FilterMode.Bilinear;
            scaledRT.wrapMode = TextureWrapMode.Clamp;
            scaledRT.antiAliasing = 1;
            scaledRT.useMipMap = false;
            scaledRT.autoGenerateMips = false;
            scaledRT.Create();
            Debug.Log("[Rook-Mobile] render " + nativeWidth + "x" + nativeHeight + " -> " + w + "x" + h + " scale=" + resScale.ToString("0.00"));
        }

        Camera cam = Camera.main;
        if (cam == null)
        {
            var cams = FindObjectsOfType<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].enabled && cams[i].gameObject.activeInHierarchy)
                {
                    cam = cams[i];
                    break;
                }
            }
        }
        if (cam == null)
        {
            ReleaseDisplay();
            return;
        }
        if (displayCam != null && displayCam != cam) displayCam.targetTexture = null;
        displayCam = cam;
        if (displayCam.targetTexture != scaledRT) displayCam.targetTexture = scaledRT;

        EnsureDisplayCanvas();
        if (!displayCanvas.gameObject.activeSelf) displayCanvas.gameObject.SetActive(true);
        if (displayImage != null)
        {
            if (!displayImage.gameObject.activeSelf) displayImage.gameObject.SetActive(true);
            if (displayImage.texture != scaledRT) displayImage.texture = scaledRT;
            if (!displayImage.enabled) displayImage.enabled = true;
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
                    || n == "ClickIndicator"
                    || n == "CursorControllerScript"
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
                canvas.pixelPerfect = false;
            }
            var scaler = canvasT.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.enabled = true;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(480f, 270f);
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
            SetupTouchActions();
        }
    }

    static TouchButton GetTouchButton(Transform t)
    {
        return t != null ? t.GetComponent<TouchButton>() : null;
    }

    void SetupTouchActions()
    {
        if (panelGo == null) return;
        interactionTb = GetTouchButton(panelGo.transform.Find("Interaction"));
        mirrorTb = GetTouchButton(panelGo.transform.Find("Mirror"));
        pauseTb = GetTouchButton(panelGo.transform.Find("Pause"));
        runTb = GetTouchButton(panelGo.transform.Find("Run"));
        if (slotTbs == null)
        {
            slotTbs = new TouchButton[3];
            for (int i = 0; i < 3; i++)
                slotTbs[i] = GetTouchButton(panelGo.transform.Find("Item" + i));
        }
        if (itemButtonRect == null)
        {
            Transform t = panelGo.transform.Find("Item Button");
            if (t == null)
            {
                var all = panelGo.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == "Item Button") { t = all[i]; break; }
                }
            }
            if (t != null)
            {
                itemButtonRect = t as RectTransform;
                itemButton = t.GetComponent<Button>();
                if (itemButton != null)
                {
                    itemButton.onClick = new Button.ButtonClickedEvent();
                    itemButton.onClick.AddListener(OnItemButtonClick);
                    itemButton.interactable = true;
                }
                itemButtonImage = t.GetComponentInChildren<RawImage>(true);
                if (itemButtonImage != null)
                {
                    itemButtonImage.raycastTarget = false;
                    itemButtonImage.enabled = true;
                    itemButtonImage.gameObject.SetActive(true);
                }
                Debug.Log("[Rook-Mobile] Item Button wired rect=" + (itemButtonRect != null) + " image=" + (itemButtonImage != null));
            }
            else
            {
                Debug.LogWarning("[Rook-Mobile] Item Button not found in rig");
            }
        }
    }

    void SanitizeInputManager()
    {
        if (inputManager == null) inputManager = FindObjectOfType<InputManager>();
        if (inputManager == null) return;
        var map = inputManager.KeyboardMapping;
        if (map == null) return;
        int fixedCount = 0;
        for (int i = 0; i < (int)InputAction.Count && i < DefaultPrimary.Length; i++)
        {
            var action = (InputAction)i;
            InputBinding b;
            if (!map.TryGetValue(action, out b)) continue;
            if (action == InputAction.Interact) continue;
            bool changed = false;
            if (b.primaryKey == KeyCode.Mouse0) { b.primaryKey = DefaultPrimary[i]; changed = true; }
            if (b.secondaryKey == KeyCode.Mouse0)
            {
                b.secondaryKey = DefaultSecondary[i];
                if (b.secondaryKey == KeyCode.Mouse0) b.secondaryKey = KeyCode.None;
                changed = true;
            }
            if (changed)
            {
                map[action] = b;
                fixedCount++;
            }
        }
        InputBinding use;
        if (!map.TryGetValue(InputAction.UseItem, out use) ||
            (use.primaryKey == KeyCode.None && use.secondaryKey == KeyCode.None))
        {
            map[InputAction.UseItem] = new InputBinding(KeyCode.None, KeyCode.Mouse1);
            fixedCount++;
        }
        if (fixedCount > 0)
            Debug.Log("[Rook-Mobile] sanitized input bindings: " + fixedCount);
    }

    KeyCode GetActionKey(InputAction action)
    {
        if (inputManager != null && inputManager.KeyboardMapping != null)
        {
            InputBinding b;
            if (inputManager.KeyboardMapping.TryGetValue(action, out b))
            {
                if (b.primaryKey != KeyCode.None) return b.primaryKey;
                if (b.secondaryKey != KeyCode.None) return b.secondaryKey;
            }
        }
        int i = (int)action;
        if (i >= 0 && i < DefaultPrimary.Length)
            return DefaultPrimary[i] != KeyCode.None ? DefaultPrimary[i] : DefaultSecondary[i];
        return KeyCode.None;
    }

    void SimulateAction(InputAction action)
    {
        if (inputManager == null) inputManager = FindObjectOfType<InputManager>();
        if (inputManager == null) return;
        KeyCode key = GetActionKey(action);
        if (key != KeyCode.None) inputManager.SimulateKey(key);
    }

    void OnItemButtonClick()
    {
        TriggerUseItem();
    }

    void TriggerUseItem()
    {
        if (gc == null || Time.timeScale == 0f) return;
        try
        {
            if (useItemMethod == null)
                useItemMethod = typeof(GameControllerScript).GetMethod("UseItem", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (useItemMethod != null) useItemMethod.Invoke(gc, null);
            else gc.SendMessage("UseItem", SendMessageOptions.DontRequireReceiver);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Rook-Mobile] UseItem failed: " + e.Message);
        }
    }

    void SelectSlot(int idx)
    {
        if (gc == null || Time.timeScale == 0f) return;
        gc.itemSelected = Mathf.Clamp(idx, 0, 2);
        try
        {
            if (updateItemSelectionMethod == null)
                updateItemSelectionMethod = typeof(GameControllerScript).GetMethod("UpdateItemSelection", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (updateItemSelectionMethod != null) updateItemSelectionMethod.Invoke(gc, null);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Rook-Mobile] UpdateItemSelection failed: " + e.Message);
        }
        UpdateItemIcon();
    }

    void UpdateItemIcon()
    {
        if (gc == null || itemButtonImage == null) return;
        Texture tex = null;
        if (gc.item != null && gc.itemTextures != null && gc.itemSelected >= 0 && gc.itemSelected < gc.item.Length)
        {
            int id = gc.item[gc.itemSelected];
            if (id >= 0 && id < gc.itemTextures.Length) tex = gc.itemTextures[id];
        }
        if (tex == null && gc.itemTextures != null && gc.itemTextures.Length > 0)
            tex = gc.itemTextures[0];
        if (itemButtonImage.texture != tex) itemButtonImage.texture = tex;
        if (itemButtonImage.color != Color.white) itemButtonImage.color = Color.white;
        if (!itemButtonImage.enabled) itemButtonImage.enabled = true;
        if (!itemButtonImage.gameObject.activeSelf) itemButtonImage.gameObject.SetActive(true);
    }

    static bool HitRect(RectTransform rt, Vector2 screenPos, float pad)
    {
        if (rt == null) return false;
        Vector2 lp;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, null, out lp)) return false;
        Rect r = rt.rect;
        return lp.x >= r.xMin - pad && lp.x <= r.xMax + pad &&
               lp.y >= r.yMin - pad && lp.y <= r.yMax + pad;
    }

    void ProcessTouchActions()
    {
        if (gc == null) return;
        if (interactionTb != null && interactionTb.PressedOrToggled()) SimulateAction(InputAction.Interact);
        if (mirrorTb != null && mirrorTb.PressedOrToggled()) SimulateAction(InputAction.LookBehind);
        if (runTb != null && runTb.Toggled()) SimulateAction(InputAction.Run);
        if (pauseTb != null && pauseTb.JustPressed()) SimulateAction(InputAction.PauseOrCancel);
        if (slotTbs != null)
        {
            for (int i = 0; i < slotTbs.Length; i++)
            {
                if (slotTbs[i] != null && slotTbs[i].JustPressed()) SelectSlot(i);
            }
        }
        if (itemButtonRect != null)
        {
            int tc = UnityEngine.Input.touchCount;
            for (int i = 0; i < tc; i++)
            {
                Touch t = UnityEngine.Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && HitRect(itemButtonRect, t.position, 22f))
                {
                    TriggerUseItem();
                    break;
                }
            }
        }
        UpdateItemIcon();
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
                hudLabel = string.Format("FPS {0:0} | {1:0.0}ms | {2}x{3} | {4:0}Hz", hudFps, hudMs, Screen.width, Screen.height, refreshHz);
            }
        }
        if (rig != null)
        {
            bool show = gc != null;
            if (rig.activeSelf != show) rig.SetActive(show);
        }
        if (Time.frameCount % 30 == 0) { ApplyLowQuality(); RequestMaxRefreshRate(); }
        UnityEngine.Input.simulateMouseWithTouches = true;
        if (rig != null && rig.activeSelf && panel != null)
        {
            FeedTouches();
            ProcessTouchActions();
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
        string label = hudLabel;
        Rect r = new Rect(10f, 8f, 800f, 32f);
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), label, hudStyle);
        GUI.color = hudFps < 30f ? new Color(1f, 0.4f, 0.4f, 0.95f) : new Color(0.6f, 1f, 0.6f, 0.95f);
        GUI.Label(r, label, hudStyle);
        GUI.color = oldColor;
        GUI.matrix = old;
    }
}
