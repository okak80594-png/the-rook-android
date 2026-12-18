using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ControlFreak2;

// The Rook Android touch bootstrap: joystick, look trackpad, run, look behind,
// interact, pause, item slots and USE (Mouse1). No shield/dash.
public class MobileBootstrap : MonoBehaviour
{
    static MobileBootstrap instance;
    static GameObject persistentEventSystem;

    GameObject rig;
    GameObject panelGo;
    TouchControlPanel panel;
    GameControllerScript gc;
    bool addingButtons;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (instance != null) return;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        UnityEngine.Input.multiTouchEnabled = true;
        UnityEngine.Input.simulateMouseWithTouches = true;

        var go = new GameObject("Rook MobileBootstrap");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MobileBootstrap>();

        persistentEventSystem = new GameObject("EventSystem (Rook)");
        persistentEventSystem.AddComponent<EventSystem>();
        persistentEventSystem.AddComponent<StandaloneInputModule>();
        DontDestroyOnLoad(persistentEventSystem);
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

    void EnsureRig()
    {
        if (rig != null)
        {
            if (!rig.activeSelf) rig.SetActive(true);
            return;
        }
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
                scaler.referenceResolution = new Vector2(1280f, 720f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 1f;
                scaler.referencePixelsPerUnit = 100f;
            }
        }

        Transform panelT = rig.transform.Find("CF2-Canvas/CF2-Panel");
        if (panelT != null)
        {
            panelGo = panelT.gameObject;
            panelGo.SetActive(true);
            panel = panelGo.GetComponent<TouchControlPanel>();
            var addon = panelGo.GetComponent<TouchControlPanelUnityUiAddOn>();
            if (addon != null) addon.enabled = false;
            if (panel != null) panel.InvalidateHierarchy();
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
        CreateButton(interaction, "USE", new Vector2(-62.6f, 143f), new Vector2(75f, 75f), "Fire2");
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
        text.fontSize = 16;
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
        if (rig != null)
        {
            bool show = gc != null;
            if (rig.activeSelf != show) rig.SetActive(show);
        }
        UnityEngine.Input.simulateMouseWithTouches = true;
        if (rig != null && rig.activeSelf && panel != null)
            FeedTouches();
    }
}
