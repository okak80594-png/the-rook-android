using System.Collections.Generic;
using ControlFreak2;
using ControlFreak2.Internal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime touch overlay for the COLON FIVE Android port:
//  - Control Freak 2 rig (CF2-Rig prefab) for gameplay controls
//  - native HUD item slots 1..5 as invisible touch zones
//  - numeric keypad for the math minigame
//  - native uGUI menus through the in-game cursor controller
[DefaultExecutionOrder(-10000)]
public sealed class Colon5MobileControls : MonoBehaviour
{
	private const float RefHeight = 720f;

	private sealed class KeyData
	{
		public RectTransform rect;
		public Image bg;
		public Text label;
		public int digit;
		public int type; // 0 digit, 1 clear, 2 ok
		public Color idle;
	}

	private GameObject rigGo;
	private InputRig rig;
	private TouchControlPanel panel;
	private TouchJoystick joystick;
	private TouchTrackPad trackPad;
	private TouchButton interactTb;
	private TouchButton runTb;
	private TouchButton lookBehindTb;
	private TouchButton pauseTb;
	private TouchButton useTb;
	private bool rigReady;
	private int lastSceneHandle = -999999;
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();
	private readonly Dictionary<int, TouchButton> buttonTouches = new Dictionary<int, TouchButton>();
	private readonly List<int> staleButtonTouches = new List<int>();
	private bool directRun;
	private bool directInteract;
	private bool directUse;
	private bool directPause;
	private bool directLook;

	private static Sprite roundedSprite;
	private Font uiFont;
	private GameObject keypadCanvasGo;
	private RectTransform keypadRoot;
	private Text previewText;
	private readonly List<KeyData> keypadKeys = new List<KeyData>();
	private readonly Dictionary<int, KeyData> keypadTouches = new Dictionary<int, KeyData>();
	private readonly HashSet<int> activeIds = new HashSet<int>();
	private readonly List<int> staleIds = new List<int>();

	private int menuFingerId = -1;
	private GameControllerScript gc;
	private PlayerScript player;
	private MathGameScript math;
	private float nextGcPoll;
	private float nextMathPoll;
	private bool bootstrapped;

	private void Awake()
	{
		BuildKeypad();
		BuildRig();
		if (rigGo != null)
		{
			rigGo.SetActive(false);
		}
		bootstrapped = true;
	}

	private void OnDisable()
	{
		Suspend();
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused)
		{
			Suspend();
		}
	}

	private void OnApplicationFocus(bool hasFocus)
	{
		if (!hasFocus)
		{
			Suspend();
		}
	}

	private void Suspend()
	{
		ReleaseMenuTouch();
		ReleaseAllKeypad();
		ReleaseTouches();
		ResetGameplayState();
		Colon5MobileInput.ClearAll();
	}

	// ------------------------------------------------------------------ sprites
	private static Sprite GetRounded()
	{
		if (roundedSprite != null) return roundedSprite;
		int n = 64;
		int r = 14;
		Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
		tex.name = "Colon5Rounded";
		tex.wrapMode = TextureWrapMode.Clamp;
		tex.filterMode = FilterMode.Bilinear;
		tex.hideFlags = HideFlags.HideAndDontSave;
		Color32[] px = new Color32[n * n];
		for (int y = 0; y < n; y++)
		{
			for (int x = 0; x < n; x++)
			{
				float fx = x + 0.5f;
				float fy = y + 0.5f;
				float dx = Mathf.Max(0f, Mathf.Max(r - fx, fx - (n - r)));
				float dy = Mathf.Max(0f, Mathf.Max(r - fy, fy - (n - r)));
				float d = Mathf.Sqrt(dx * dx + dy * dy);
				float a = Mathf.Clamp01(r - d + 0.5f);
				px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
			}
		}
		tex.SetPixels32(px);
		tex.Apply();
		roundedSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
		roundedSprite.name = "Colon5RoundedSprite";
		return roundedSprite;
	}

	private Font LoadFont()
	{
		Font f = null;
		try
		{
			f = Resources.GetBuiltinResource<Font>("Arial.ttf");
		}
		catch (System.Exception)
		{
		}
		if (f == null)
		{
			try
			{
				f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}
			catch (System.Exception)
			{
			}
		}
		if (f == null)
		{
			try
			{
				f = Font.CreateDynamicFontFromOSFont(new string[] { "Roboto", "Droid Sans", "Arial", "sans-serif" }, 24);
			}
			catch (System.Exception)
			{
			}
		}
		return f;
	}

	// ------------------------------------------------------------------ keypad ui
	private GameObject MakeCanvas(string name, int order, bool raycaster)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.transform.SetParent(transform, false);
		Canvas canvas = go.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = order;
		CanvasScaler scaler = go.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1280f, RefHeight);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;
		scaler.referencePixelsPerUnit = 100f;
		if (raycaster)
		{
			go.AddComponent<GraphicRaycaster>();
		}
		return go;
	}

	private RectTransform MakeImage(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, bool raycast)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.transform.SetParent(parent, false);
		RectTransform rt = go.GetComponent<RectTransform>();
		rt.anchorMin = anchor;
		rt.anchorMax = anchor;
		rt.pivot = pivot;
		rt.anchoredPosition = pos;
		rt.sizeDelta = size;
		rt.localScale = Vector3.one;
		Image img = go.AddComponent<Image>();
		img.sprite = sprite;
		img.color = color;
		img.raycastTarget = raycast;
		if (sprite != null && sprite.border.sqrMagnitude > 0f)
		{
			img.type = Image.Type.Sliced;
		}
		return rt;
	}

	private Text MakeLabel(Transform parent, string name, string text, int fontSize, Color color, bool stretch, TextAnchor align)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.transform.SetParent(parent, false);
		RectTransform rt = go.GetComponent<RectTransform>();
		if (stretch)
		{
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = new Vector2(2f, 0f);
			rt.offsetMax = new Vector2(-2f, 0f);
		}
		else
		{
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = Vector2.zero;
			rt.offsetMax = Vector2.zero;
		}
		Text txt = go.AddComponent<Text>();
		txt.font = uiFont;
		txt.fontSize = fontSize;
		txt.fontStyle = FontStyle.Bold;
		txt.alignment = align;
		txt.color = color;
		txt.text = text;
		txt.raycastTarget = false;
		txt.supportRichText = false;
		txt.horizontalOverflow = HorizontalWrapMode.Overflow;
		txt.verticalOverflow = VerticalWrapMode.Overflow;
		return txt;
	}

	private void BuildKeypad()
	{
		uiFont = LoadFont();
		keypadCanvasGo = MakeCanvas("Colon5KeypadCanvas", 1100, true);
		keypadRoot = keypadCanvasGo.GetComponent<RectTransform>();

		RectTransform blocker = MakeImage(keypadRoot, "Blocker", null, new Color(0f, 0f, 0f, 0.45f), Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
		blocker.anchorMin = Vector2.zero;
		blocker.anchorMax = Vector2.one;
		blocker.offsetMin = Vector2.zero;
		blocker.offsetMax = Vector2.zero;

		RectTransform previewBg = MakeImage(keypadRoot, "PreviewBg", GetRounded(), new Color(0.05f, 0.07f, 0.12f, 0.92f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(520f, 78f), false);
		previewText = MakeLabel(previewBg, "PreviewText", "0", 44, Color.white, true, TextAnchor.MiddleCenter);

		string[] labels = new string[]
		{
			"CLR", "0", "OK",
			"7", "8", "9",
			"4", "5", "6",
			"1", "2", "3"
		};
		for (int i = 0; i < labels.Length; i++)
		{
			int row = i / 3;
			int col = i % 3;
			string label = labels[i];
			Color idle;
			int type;
			int digit = -1;
			if (label == "CLR")
			{
				idle = new Color(0.62f, 0.20f, 0.20f, 0.92f);
				type = 1;
			}
			else if (label == "OK")
			{
				idle = new Color(0.18f, 0.62f, 0.32f, 0.94f);
				type = 2;
			}
			else
			{
				idle = new Color(0.16f, 0.19f, 0.25f, 0.92f);
				type = 0;
				digit = int.Parse(label);
			}
			float x = (col - 1f) * 132f;
			float y = 78f + row * 96f;
			RectTransform rt = MakeImage(keypadRoot, "Key_" + label, GetRounded(), idle, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(124f, 84f), false);
			int fs = type == 0 ? 36 : (type == 1 ? 24 : 28);
			MakeLabel(rt, "Label", label, fs, Color.white, true, TextAnchor.MiddleCenter);
			KeyData kd = new KeyData();
			kd.rect = rt;
			kd.bg = rt.GetComponent<Image>();
			kd.digit = digit;
			kd.type = type;
			kd.idle = idle;
			keypadKeys.Add(kd);
		}
		keypadCanvasGo.SetActive(false);
	}

	// ------------------------------------------------------------------ CF2 rig
	private void BuildRig()
	{
		if (rigReady)
		{
			return;
		}
		rigReady = true;

		GameObject prefab = Resources.Load<GameObject>("CF2-Rig");
		if (prefab == null)
		{
			Debug.LogError("[Colon5-Mobile] Resources/CF2-Rig.prefab missing");
			return;
		}

		rigGo = Instantiate(prefab, transform);
		rigGo.name = "CF2-Rig";
		rigGo.transform.localPosition = Vector3.zero;
		rigGo.transform.localRotation = Quaternion.identity;
		rigGo.transform.localScale = Vector3.one;

		Transform canvasT = rigGo.transform.Find("CF2-Canvas");
		if (canvasT != null)
		{
			GraphicRaycaster cf2Raycaster = canvasT.GetComponent<GraphicRaycaster>();
			if (cf2Raycaster != null)
			{
				cf2Raycaster.enabled = false;
			}
			Graphic[] cf2Graphics = canvasT.GetComponentsInChildren<Graphic>(true);
			for (int i = 0; i < cf2Graphics.Length; i++)
			{
				if (cf2Graphics[i] != null)
				{
					cf2Graphics[i].raycastTarget = false;
				}
			}
		}

		Transform panelT = rigGo.transform.Find("CF2-Canvas/CF2-Panel");
		if (panelT == null)
		{
			Debug.LogError("[Colon5-Mobile] CF2-Panel missing");
			return;
		}
		panel = panelT.GetComponent<TouchControlPanel>();
		if (panel != null)
		{
			panel.InvalidateHierarchy();
		}
		rig = rigGo.GetComponent<InputRig>();
		if (rig == null)
		{
			rig = rigGo.GetComponentInParent<InputRig>();
		}
		TouchControlPanelUnityUiAddOn addon = panelT.GetComponent<TouchControlPanelUnityUiAddOn>();
		if (addon != null)
		{
			addon.enabled = false;
		}

		joystick = FindControl<TouchJoystick>(panelT, "Joystick-Region/Joystick");
		if (joystick == null)
		{
			joystick = panelT.GetComponentInChildren<TouchJoystick>(true);
		}
		if (joystick != null)
		{
			JoystickConfig cfg = joystick.config;
			if (cfg == null)
			{
				cfg = new JoystickConfig();
				joystick.config = cfg;
			}
			cfg.stickMode = JoystickConfig.StickMode.Analog;
			cfg.clampMode = JoystickConfig.ClampMode.Circle;
			cfg.perAxisDeadzones = false;
			cfg.angularMagnet = 0f;
			cfg.blockX = false;
			cfg.blockY = false;
			JoystickState jstate = joystick.GetState();
			if (jstate != null)
			{
				jstate.SetConfig(cfg);
				if (jstate.config != null)
				{
					jstate.config.stickMode = JoystickConfig.StickMode.Analog;
					jstate.config.clampMode = JoystickConfig.ClampMode.Circle;
					jstate.config.perAxisDeadzones = false;
					jstate.config.angularMagnet = 0f;
					jstate.config.blockX = false;
					jstate.config.blockY = false;
				}
			}
		}
		if (rig != null)
		{
			InputRig.AxisConfig strafeAxis = rig.GetAxisConfig("Strafe");
			if (strafeAxis != null) strafeAxis.snap = false;
			InputRig.AxisConfig forwardAxis = rig.GetAxisConfig("Forward");
			if (forwardAxis != null) forwardAxis.snap = false;
		}
		trackPad = FindControl<TouchTrackPad>(panelT, "Mouse");
		if (trackPad == null)
		{
			trackPad = panelT.GetComponentInChildren<TouchTrackPad>(true);
		}
		if (trackPad != null)
		{
			RectTransform trackRect = trackPad.transform as RectTransform;
			if (trackRect != null)
			{
				trackRect.anchorMin = Vector2.zero;
				trackRect.anchorMax = Vector2.one;
				trackRect.anchoredPosition = Vector2.zero;
				trackRect.sizeDelta = Vector2.zero;
			}
		}

		interactTb = GetButton(panelT, "Interact");
		useTb = GetButton(panelT, "Use");
		runTb = GetButton(panelT, "Run");
		lookBehindTb = GetButton(panelT, "Look Behind");
		if (lookBehindTb == null) lookBehindTb = GetButton(panelT, "LookBehind");
		pauseTb = GetButton(panelT, "Pause");

		ConfigureStaticButton(interactTb);
		ConfigureStaticButton(useTb);
		ConfigureStaticButton(runTb);
		ConfigureStaticButton(lookBehindTb);
		ConfigureStaticButton(pauseTb);

		// Keep the native HUD item slots 1..5 unobstructed: move Pause above Use.
		if (pauseTb != null)
		{
			RectTransform prt = pauseTb.transform as RectTransform;
			if (prt != null)
			{
				prt.anchorMin = new Vector2(1f, 0f);
				prt.anchorMax = new Vector2(1f, 0f);
				prt.pivot = new Vector2(0.5f, 0.5f);
				prt.anchoredPosition = new Vector2(-68.8f, 225f);
			}
		}
		if (interactTb != null) interactTb.InvalidateHierarchy();
		if (useTb != null) useTb.InvalidateHierarchy();
		if (runTb != null) runTb.InvalidateHierarchy();
		if (lookBehindTb != null) lookBehindTb.InvalidateHierarchy();
		if (pauseTb != null) pauseTb.InvalidateHierarchy();
		if (panel != null) panel.InvalidateHierarchy();
	}

	private static void ConfigureStaticButton(TouchButton tb)
	{
		if (tb == null) return;
		tb.centerOnDirectTouch = false;
		tb.centerOnIndirectTouch = false;
		tb.centerWhenFollowing = false;
		tb.stickyMode = false;
		tb.returnToStartingPosition = false;
		tb.fadeOutWhenReleased = false;
		tb.startFadedOut = false;
	}

	private static T FindControl<T>(Transform root, string path) where T : Component
	{
		if (root == null)
		{
			return null;
		}
		Transform t = root.Find(path);
		return t != null ? t.GetComponent<T>() : null;
	}

	private static TouchButton GetButton(Transform root, string name)
	{
		if (root == null)
		{
			return null;
		}
		Transform t = root.Find(name);
		return t != null ? t.GetComponent<TouchButton>() : null;
	}

	// ------------------------------------------------------------------ helpers
	private void UpdateRefs()
	{
		if (gc == null)
		{
			player = null;
			math = null;
			if (Time.unscaledTime >= nextGcPoll)
			{
				nextGcPoll = Time.unscaledTime + 0.25f;
				gc = Object.FindObjectOfType<GameControllerScript>();
			}
			if (gc == null)
			{
				return;
			}
		}
		player = gc.player;
		if (gc.learningActive)
		{
			if (math == null && Time.unscaledTime >= nextMathPoll)
			{
				nextMathPoll = Time.unscaledTime + 0.1f;
				math = Object.FindObjectOfType<MathGameScript>();
			}
		}
		else
		{
			math = null;
			nextMathPoll = 0f;
		}
	}

	private void ReleaseTouches()
	{
		if (panel != null && activeTouches.Count > 0)
		{
			foreach (int id in activeTouches)
			{
				TouchControlPanel.SystemTouchEventData d = new TouchControlPanel.SystemTouchEventData();
				d.id = id;
				d.pos = Vector2.zero;
				d.cam = null;
				d.isMouseEvent = false;
				panel.OnSystemTouchEnd(d);
			}
		}
		activeTouches.Clear();
		slotTouches.Clear();
		buttonTouches.Clear();
		directRun = false;
		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;
	}

	private void ResetGameplayState()
	{
		Colon5MobileInput.SetAction("Interact", false);
		Colon5MobileInput.SetAction("Use", false);
		Colon5MobileInput.SetAction("Run", false);
		Colon5MobileInput.SetAction("Space", false);
		Colon5MobileInput.SetAction("Pause", false);
		Colon5MobileInput.SetMove(Vector2.zero);
		directRun = false;
		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;
	}

	private void SetMode(bool wantGameplay, bool wantKeypad)
	{
		if (rigGo != null && rigGo.activeSelf != wantGameplay)
		{
			if (!wantGameplay)
			{
				ReleaseTouches();
				ResetGameplayState();
			}
			rigGo.SetActive(wantGameplay);
		}
		if (keypadCanvasGo.activeSelf != wantKeypad)
		{
			if (!wantKeypad)
			{
				ReleaseAllKeypad();
			}
			keypadCanvasGo.SetActive(wantKeypad);
		}
	}

	// ------------------------------------------------------------------ unity update
	private void Update()
	{
		if (!bootstrapped)
		{
			return;
		}
		Colon5MobileInput.BeginFrame();
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Colon5MobileInput.PressAnyKey();
			Colon5MobileInput.Pulse("Pause");
		}
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				Colon5MobileInput.PressAnyKey();
			}
		}

		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			lastSceneHandle = handle;
			gc = null;
			player = null;
			math = null;
			nextGcPoll = 0f;
			nextMathPoll = 0f;
			ReleaseMenuTouch();
			ReleaseAllKeypad();
			ReleaseTouches();
			if (rigGo != null && rigGo.activeSelf)
			{
				rigGo.SetActive(false);
			}
			Colon5MobileInput.ClearAll();
		}

		UpdateRefs();
		bool inGame = gc != null && player != null;
		bool wantKeypad = inGame && gc.learningActive && math != null;
		bool wantGameplay = inGame && !gc.learningActive && !gc.gamePaused && !player.gameOver;
		bool wantMenu = !wantGameplay && !wantKeypad && !(gc != null && gc.learningActive);
		SetMode(wantGameplay, wantKeypad);

		if (wantGameplay)
		{
			ReleaseMenuTouch();
			FeedTouches();
			UpdateDirectButtons();
			PublishGameplayInput();
		}
		else
		{
			if (!wantKeypad && (gc == null || !gc.learningActive))
			{
				Colon5MobileInput.SetMove(Vector2.zero);
			}
			if (wantMenu)
			{
				ProcessMenuTouches();
			}
			else
			{
				ReleaseMenuTouch();
			}
		}

		if (wantKeypad)
		{
			KeypadUpdate();
		}
	}

	// ------------------------------------------------------------------ CF2 touch feeding
	private void PublishGameplayInput()
	{
		if (rigGo == null || !rigGo.activeSelf || panel == null)
		{
			return;
		}
		Vector2 move = joystick != null ? joystick.GetVector() : new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		if (move.sqrMagnitude > 1f)
		{
			move.Normalize();
		}
		Colon5MobileInput.SetMove(move);

		Vector2 swipe = trackPad != null ? trackPad.GetSwipeDelta() : Vector2.zero;
		if (swipe.x != 0f || swipe.y != 0f)
		{
			Colon5MobileInput.AddLook(swipe.x, swipe.y);
		}

		Colon5MobileInput.SetAction("Interact", directInteract || (interactTb != null && interactTb.Pressed()));
		Colon5MobileInput.SetAction("Use", directUse || (useTb != null && useTb.Pressed()));
		Colon5MobileInput.SetAction("Run", directRun || (runTb != null && runTb.Toggled()));
		Colon5MobileInput.SetAction("Space", directLook || (lookBehindTb != null && lookBehindTb.Pressed()));
		Colon5MobileInput.SetAction("Pause", directPause || (pauseTb != null && pauseTb.Pressed()));
	}

	private static bool TouchInButton(TouchButton tb, Vector2 pos)
	{
		if (tb == null) return false;
		RectTransform rt = tb.transform as RectTransform;
		if (rt == null || !rt.gameObject.activeInHierarchy) return false;
		Canvas c = tb.GetComponentInParent<Canvas>();
		Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
		return RectTransformUtility.RectangleContainsScreenPoint(rt, pos, cam);
	}

	private static bool TouchIdAlive(int id, int tc)
	{
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.fingerId == id && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled)
			{
				return true;
			}
		}
		return false;
	}

	// Direct hit-test fallback so buttons work even if CF2's touch hi-test
	// gives a touch to the full-screen look pad first.
	private void UpdateDirectButtons()
	{
		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;
		if (rigGo == null || !rigGo.activeSelf)
		{
			buttonTouches.Clear();
			directRun = false;
			return;
		}
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			int id = t.fingerId;
			if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
			{
				buttonTouches.Remove(id);
				continue;
			}
			TouchButton owned;
			if (buttonTouches.TryGetValue(id, out owned))
			{
				if (owned == null)
				{
					buttonTouches.Remove(id);
					continue;
				}
				if (owned == interactTb) directInteract = true;
				else if (owned == useTb) directUse = true;
				else if (owned == pauseTb) directPause = true;
				else if (owned == lookBehindTb) directLook = true;
				continue;
			}
			if (t.phase != TouchPhase.Began) continue;
			if (slotTouches.Contains(id)) continue;
			TouchButton hit = null;
			if (TouchInButton(runTb, t.position)) hit = runTb;
			else if (TouchInButton(useTb, t.position)) hit = useTb;
			else if (TouchInButton(interactTb, t.position)) hit = interactTb;
			else if (TouchInButton(pauseTb, t.position)) hit = pauseTb;
			else if (TouchInButton(lookBehindTb, t.position)) hit = lookBehindTb;
			if (hit != null)
			{
				buttonTouches[id] = hit;
				if (hit == runTb) directRun = !directRun;
				else if (hit == interactTb) directInteract = true;
				else if (hit == useTb) directUse = true;
				else if (hit == pauseTb) directPause = true;
				else if (hit == lookBehindTb) directLook = true;
			}
		}
		if (buttonTouches.Count > 0)
		{
			staleButtonTouches.Clear();
			foreach (KeyValuePair<int, TouchButton> kv in buttonTouches)
			{
				if (!TouchIdAlive(kv.Key, tc))
				{
					staleButtonTouches.Add(kv.Key);
				}
			}
			for (int i = 0; i < staleButtonTouches.Count; i++)
			{
				buttonTouches.Remove(staleButtonTouches[i]);
			}
		}
	}

	private void FeedTouches()
	{
		if (panel == null || rigGo == null || !rigGo.activeSelf)
		{
			return;
		}
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			int id = t.fingerId;

			if (t.phase == TouchPhase.Began)
			{
				int slot = FindSlotAt(t.position);
				if (slot >= 0)
				{
					slotTouches.Add(id);
					if (gc.item != null && slot < gc.item.Length)
					{
						gc.SelectItemSlot(slot);
					}
					continue;
				}
			}
			else if (slotTouches.Contains(id))
			{
				if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					slotTouches.Remove(id);
				}
				continue;
			}

			TouchControlPanel.SystemTouchEventData d = new TouchControlPanel.SystemTouchEventData();
			d.id = id;
			d.pos = t.position;
			d.cam = null;
			d.isMouseEvent = false;

			if (t.phase == TouchPhase.Began)
			{
				activeTouches.Add(id);
				panel.OnSystemTouchStart(d);
			}
			else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
			{
				if (!activeTouches.Contains(id))
				{
					activeTouches.Add(id);
					panel.OnSystemTouchStart(d);
				}
				panel.OnSystemTouchMove(d);
			}
			else
			{
				if (!activeTouches.Contains(id))
				{
					activeTouches.Add(id);
					panel.OnSystemTouchStart(d);
				}
				activeTouches.Remove(id);
				panel.OnSystemTouchEnd(d);
			}
		}

		if (activeTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (int id in activeTouches)
			{
				bool found = false;
				for (int i = 0; i < tc; i++)
				{
					if (Input.GetTouch(i).fingerId == id)
					{
						found = true;
						break;
					}
				}
				if (!found)
				{
					staleTouches.Add(id);
				}
			}
			for (int i = 0; i < staleTouches.Count; i++)
			{
				int id = staleTouches[i];
				activeTouches.Remove(id);
				TouchControlPanel.SystemTouchEventData d = new TouchControlPanel.SystemTouchEventData();
				d.id = id;
				d.pos = Vector2.zero;
				d.cam = null;
				d.isMouseEvent = false;
				panel.OnSystemTouchEnd(d);
			}
		}
		if (slotTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (int id in slotTouches)
			{
				bool found = false;
				for (int i = 0; i < tc; i++)
				{
					Touch t = Input.GetTouch(i);
					if (t.fingerId == id && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled)
					{
						found = true;
						break;
					}
				}
				if (!found)
				{
					staleTouches.Add(id);
				}
			}
			for (int i = 0; i < staleTouches.Count; i++)
			{
				slotTouches.Remove(staleTouches[i]);
			}
		}
	}

	private int FindSlotAt(Vector2 screenPos)
	{
		if (gc == null || gc.itemSlot == null)
		{
			return -1;
		}
		for (int i = 0; i < gc.itemSlot.Length; i++)
		{
			RawImage slot = gc.itemSlot[i];
			if (slot == null || !slot.gameObject.activeInHierarchy)
			{
				continue;
			}
			RectTransform rt = slot.transform as RectTransform;
			if (rt == null)
			{
				continue;
			}
			Canvas c = slot.GetComponentInParent<Canvas>();
			Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
			if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam))
			{
				return i;
			}
		}
		return -1;
	}

	// ------------------------------------------------------------------ menu cursor touch handling
	private void SetMenuPointer(bool active, Vector2 screenPos)
	{
		Colon5MobileInput.SetMenuPointer(active, screenPos);
	}

	private void ReleaseMenuTouch()
	{
		if (menuFingerId != -1)
		{
			Colon5MobileInput.SetAction("Interact", false);
		}
		menuFingerId = -1;
		SetMenuPointer(false, Vector2.zero);
	}

	private void ProcessMenuTouches()
	{
		activeIds.Clear();
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			activeIds.Add(t.fingerId);
			if (t.phase == TouchPhase.Began && menuFingerId == -1)
			{
				menuFingerId = t.fingerId;
				SetMenuPointer(true, t.position);
				Colon5MobileInput.SetAction("Interact", true);
				continue;
			}
			if (t.fingerId != menuFingerId)
			{
				continue;
			}
			if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
			{
				ReleaseMenuTouch();
			}
			else
			{
				SetMenuPointer(true, t.position);
			}
		}
		if (menuFingerId != -1 && !activeIds.Contains(menuFingerId))
		{
			ReleaseMenuTouch();
		}
	}

	// ------------------------------------------------------------------ keypad
	private void ReleaseKeypadTouch(int fingerId)
	{
		keypadTouches.Remove(fingerId);
	}

	private void ReleaseAllKeypad()
	{
		keypadTouches.Clear();
		ResetKeypadVisuals();
	}

	private void ResetKeypadVisuals()
	{
		for (int i = 0; i < keypadKeys.Count; i++)
		{
			keypadKeys[i].bg.color = keypadKeys[i].idle;
		}
	}

	private bool FindKeyAt(Vector2 pos, out KeyData found)
	{
		for (int i = 0; i < keypadKeys.Count; i++)
		{
			if (RectTransformUtility.RectangleContainsScreenPoint(keypadKeys[i].rect, pos, null))
			{
				found = keypadKeys[i];
				return true;
			}
		}
		found = null;
		return false;
	}

	private void KeypadUpdate()
	{
		if (previewText != null)
		{
			string cur = (math != null && math.playerAnswer != null) ? math.playerAnswer.text : string.Empty;
			previewText.text = string.IsNullOrEmpty(cur) ? "_" : cur;
		}
		activeIds.Clear();
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			activeIds.Add(t.fingerId);
			if (t.phase == TouchPhase.Began)
			{
				KeyData kd;
				if (FindKeyAt(t.position, out kd))
				{
					keypadTouches[t.fingerId] = kd;
					if (math != null)
					{
						if (kd.type == 0)
						{
							math.ButtonPress(kd.digit);
						}
						else if (kd.type == 1)
						{
							math.ButtonPress(-2);
						}
						else
						{
							Colon5MobileInput.Pulse("Submit");
						}
					}
				}
			}
			else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
			{
				ReleaseKeypadTouch(t.fingerId);
			}
		}
		if (keypadTouches.Count > 0)
		{
			staleIds.Clear();
			foreach (KeyValuePair<int, KeyData> kv in keypadTouches)
			{
				if (!activeIds.Contains(kv.Key))
				{
					staleIds.Add(kv.Key);
				}
			}
			for (int i = 0; i < staleIds.Count; i++)
			{
				keypadTouches.Remove(staleIds[i]);
			}
			staleIds.Clear();
		}
		ResetKeypadVisuals();
		if (keypadTouches.Count > 0)
		{
			foreach (KeyValuePair<int, KeyData> kv in keypadTouches)
			{
				KeyData kd = kv.Value;
				Color hi = kd.idle;
				hi.r = Mathf.Lerp(hi.r, 1f, 0.45f);
				hi.g = Mathf.Lerp(hi.g, 1f, 0.45f);
				hi.b = Mathf.Lerp(hi.b, 1f, 0.45f);
				hi.a = Mathf.Min(1f, hi.a + 0.05f);
				kd.bg.color = hi;
			}
		}
	}
}
