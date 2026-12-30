using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Runtime-created touch overlay for the COLON FIVE Android port:
//  - dynamic left-side joystick (360 degrees)
//  - right-side drag look
//  - ACT / USE / RUN / LOOK hold buttons + Pause
//  - 5 item slot buttons (top centre)
//  - numeric keypad for the math minigame (when MathGameScript is active)
// Native uGUI menus keep working through EventSystem/StandaloneInputModule.
[DefaultExecutionOrder(-10000)]
public sealed class Colon5MobileControls : MonoBehaviour
{
	private const float RefHeight = 720f;
	private const float JoyRadius = 72f;
	private const float JoyZoneFraction = 0.40f;

	private enum TouchKind
	{
		Joy,
		Look,
		Button,
		Slot,
		Pause
	}

	private sealed class TouchInfo
	{
		public TouchKind kind;
		public string action;
		public int slot;
		public Vector2 start;
		public Vector2 last;
	}

	private sealed class UiButton
	{
		public RectTransform rect;
		public Image bg;
		public Text label;
		public string action;
		public int slot;
		public bool isPause;
	}

	private sealed class KeyData
	{
		public RectTransform rect;
		public Image bg;
		public Text label;
		public int digit;
		public int type; // 0 digit, 1 clear, 2 ok
		public Color idle;
	}

	private static Sprite circleSprite;
	private static Sprite ringSprite;
	private static Sprite roundedSprite;

	private Font uiFont;
	private GameObject gameplayCanvasGo;
	private GameObject keypadCanvasGo;
	private RectTransform gameplayRoot;
	private RectTransform keypadRoot;

	private RectTransform joyHintRect;
	private RectTransform joyBaseRect;
	private RectTransform joyKnobRect;
	private Image joyHintImg;
	private Image joyBaseImg;
	private Image joyKnobImg;
	private Vector2 joyOrigin = new Vector2(190f, 175f);
	private bool joyActive;
	private Vector2 joyVector;
	private int menuFingerId = -1;

	private Text previewText;

	private readonly List<UiButton> buttons = new List<UiButton>();
	private readonly List<KeyData> keypadKeys = new List<KeyData>();
	private readonly Dictionary<int, TouchInfo> gameplayTouches = new Dictionary<int, TouchInfo>();
	private readonly Dictionary<int, KeyData> keypadTouches = new Dictionary<int, KeyData>();
	private readonly HashSet<int> activeIds = new HashSet<int>();
	private readonly List<int> staleIds = new List<int>();

	private GameControllerScript gc;
	private PlayerScript player;
	private MathGameScript math;
	private float nextGcPoll;
	private float nextMathPoll;
	private bool bootstrapped;

	private static readonly Color CircleIdle = new Color(1f, 1f, 1f, 0.20f);
	private static readonly Color CircleActive = new Color(1f, 0.72f, 0.25f, 0.62f);
	private static readonly Color SlotIdle = new Color(0.06f, 0.07f, 0.10f, 0.50f);
	private static readonly Color SlotEmpty = new Color(0.06f, 0.07f, 0.10f, 0.26f);
	private static readonly Color SlotSelected = new Color(0.84f, 0.16f, 0.16f, 0.88f);

	private void Awake()
	{
		BuildUi();
	}

	private void OnDisable()
	{
		Colon5MobileInput.ClearAll();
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
		ReleaseAllGameplay();
		ReleaseAllKeypad();
		Colon5MobileInput.ClearAll();
	}

	// ------------------------------------------------------------------ sprites
	private static Sprite GetCircle()
	{
		if (circleSprite != null) return circleSprite;
		int n = 96;
		Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
		tex.name = "Colon5Circle";
		tex.wrapMode = TextureWrapMode.Clamp;
		tex.filterMode = FilterMode.Bilinear;
		tex.hideFlags = HideFlags.HideAndDontSave;
		Color32[] px = new Color32[n * n];
		float c = n * 0.5f;
		float r = c - 1.5f;
		for (int y = 0; y < n; y++)
		{
			for (int x = 0; x < n; x++)
			{
				float dx = x + 0.5f - c;
				float dy = y + 0.5f - c;
				float d = Mathf.Sqrt(dx * dx + dy * dy);
				float a = Mathf.Clamp01(r - d + 0.5f);
				px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
			}
		}
		tex.SetPixels32(px);
		tex.Apply();
		circleSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
		circleSprite.name = "Colon5CircleSprite";
		return circleSprite;
	}

	private static Sprite GetRing()
	{
		if (ringSprite != null) return ringSprite;
		int n = 96;
		Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
		tex.name = "Colon5Ring";
		tex.wrapMode = TextureWrapMode.Clamp;
		tex.filterMode = FilterMode.Bilinear;
		tex.hideFlags = HideFlags.HideAndDontSave;
		Color32[] px = new Color32[n * n];
		float c = n * 0.5f;
		float rOut = c - 1.5f;
		float rIn = rOut - 6.5f;
		for (int y = 0; y < n; y++)
		{
			for (int x = 0; x < n; x++)
			{
				float dx = x + 0.5f - c;
				float dy = y + 0.5f - c;
				float d = Mathf.Sqrt(dx * dx + dy * dy);
				float outer = Mathf.Clamp01(rOut - d + 0.5f);
				float inner = Mathf.Clamp01(rIn - d + 0.5f);
				float a = Mathf.Clamp01(outer - inner);
				px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
			}
		}
		tex.SetPixels32(px);
		tex.Apply();
		ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
		ringSprite.name = "Colon5RingSprite";
		return ringSprite;
	}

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

	// ------------------------------------------------------------------ ui builders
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

	private UiButton AddCircleButton(string label, string action, Vector2 pos, float size, int fontSize)
	{
		RectTransform rt = MakeImage(gameplayRoot, "Btn_" + label, GetCircle(), CircleIdle, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), false);
		MakeLabel(rt, "Label", label, fontSize, Color.white, true, TextAnchor.MiddleCenter);
		UiButton b = new UiButton();
		b.rect = rt;
		b.bg = rt.GetComponent<Image>();
		b.action = action;
		b.slot = -1;
		buttons.Add(b);
		return b;
	}

	private void AddSlotButton(int index)
	{
		RectTransform rt = MakeImage(gameplayRoot, "Slot_" + (index + 1), GetRounded(), SlotIdle, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2((index - 2) * 78f, -44f), new Vector2(70f, 60f), false);
		MakeLabel(rt, "Label", (index + 1).ToString(), 26, Color.white, true, TextAnchor.MiddleCenter);
		UiButton b = new UiButton();
		b.rect = rt;
		b.bg = rt.GetComponent<Image>();
		b.slot = index;
		buttons.Add(b);
	}

	private void BuildUi()
	{
		uiFont = LoadFont();

		// ------------------------------------------------ gameplay overlay
		gameplayCanvasGo = MakeCanvas("Colon5GameplayCanvas", 1000, false);
		gameplayRoot = gameplayCanvasGo.GetComponent<RectTransform>();

		joyHintRect = MakeImage(gameplayRoot, "JoyHint", GetRing(), new Color(1f, 1f, 1f, 0.30f), Vector2.zero, new Vector2(0.5f, 0.5f), joyOrigin, new Vector2(150f, 150f), false);
		joyHintImg = joyHintRect.GetComponent<Image>();
		joyBaseRect = MakeImage(gameplayRoot, "JoyBase", GetRing(), new Color(1f, 1f, 1f, 0.65f), Vector2.zero, new Vector2(0.5f, 0.5f), joyOrigin, new Vector2(190f, 190f), false);
		joyBaseImg = joyBaseRect.GetComponent<Image>();
		joyKnobRect = MakeImage(gameplayRoot, "JoyKnob", GetCircle(), new Color(1f, 0.84f, 0.45f, 0.72f), Vector2.zero, new Vector2(0.5f, 0.5f), joyOrigin, new Vector2(86f, 86f), false);
		joyKnobImg = joyKnobRect.GetComponent<Image>();

		AddCircleButton("ACT", "Interact", new Vector2(-125f, 128f), 128f, 30);
		AddCircleButton("USE", "Use", new Vector2(-256f, 104f), 106f, 24);
		AddCircleButton("RUN", "Run", new Vector2(-125f, 262f), 102f, 24);
		AddCircleButton("LOOK", "Space", new Vector2(-256f, 230f), 102f, 22);

		RectTransform pauseRt = MakeImage(gameplayRoot, "Btn_Pause", GetRounded(), new Color(1f, 1f, 1f, 0.24f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-62f, -44f), new Vector2(88f, 58f), false);
		MakeLabel(pauseRt, "Label", "II", 26, Color.white, true, TextAnchor.MiddleCenter);
		UiButton pauseBtn = new UiButton();
		pauseBtn.rect = pauseRt;
		pauseBtn.bg = pauseRt.GetComponent<Image>();
		pauseBtn.isPause = true;
		pauseBtn.slot = -1;
		buttons.Add(pauseBtn);

		for (int i = 0; i < 5; i++)
		{
			AddSlotButton(i);
		}
		gameplayCanvasGo.SetActive(false);

		// ------------------------------------------------ math keypad overlay
		keypadCanvasGo = MakeCanvas("Colon5KeypadCanvas", 1100, true);
		keypadRoot = keypadCanvasGo.GetComponent<RectTransform>();

		RectTransform blocker = MakeImage(keypadRoot, "Blocker", null, new Color(0f, 0f, 0f, 0.45f), Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
		blocker.anchorMin = Vector2.zero;
		blocker.anchorMax = Vector2.one;
		blocker.offsetMin = Vector2.zero;
		blocker.offsetMax = Vector2.zero;

		RectTransform previewBg = MakeImage(keypadRoot, "PreviewBg", GetRounded(), new Color(0.05f, 0.07f, 0.12f, 0.92f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(520f, 78f), false);
		previewText = MakeLabel(previewBg, "PreviewText", "0", 44, Color.white, true, TextAnchor.MiddleCenter);

		// Bottom row first: 7 8 9 / 4 5 6 / 1 2 3 / CLR 0 OK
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
		bootstrapped = true;
	}

	// ------------------------------------------------------------------ helpers
	private float CanvasScale()
	{
		return Mathf.Max(0.01f, Screen.height / RefHeight);
	}

	private Vector2 ToCanvas(Vector2 screenPos)
	{
		return screenPos / CanvasScale();
	}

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

	private void SetMode(bool wantGameplay, bool wantKeypad)
	{
		if (gameplayCanvasGo.activeSelf != wantGameplay)
		{
			if (!wantGameplay)
			{
				ReleaseAllGameplay();
			}
			gameplayCanvasGo.SetActive(wantGameplay);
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
		// Any touch counts as "any key" (warning screen advance, etc.)
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				Colon5MobileInput.PressAnyKey();
			}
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
			ProcessGameplayTouches();
			UpdateButtonVisuals();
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

	// ------------------------------------------------------------------ gameplay touch handling
	private void RefreshJoystickVisuals()
	{
		if (joyHintRect == null) return;
		if (joyActive)
		{
			joyHintRect.gameObject.SetActive(false);
			joyBaseRect.gameObject.SetActive(true);
			joyKnobRect.gameObject.SetActive(true);
			joyBaseRect.anchoredPosition = joyOrigin;
			joyKnobRect.anchoredPosition = joyOrigin + joyVector * JoyRadius;
		}
		else
		{
			joyHintRect.gameObject.SetActive(true);
			joyHintRect.anchoredPosition = ToCanvas(new Vector2(190f * CanvasScale(), 175f * CanvasScale()));
			joyBaseRect.gameObject.SetActive(false);
			joyKnobRect.gameObject.SetActive(false);
		}
	}

	private Vector2 ClampJoyOrigin(Vector2 canvasPos)
	{
		float sw = Screen.width / CanvasScale();
		float sh = RefHeight;
		float maxX = Mathf.Max(120f, sw * 0.44f);
		canvasPos.x = Mathf.Clamp(canvasPos.x, 110f, maxX);
		canvasPos.y = Mathf.Clamp(canvasPos.y, 110f, sh - 110f);
		return canvasPos;
	}

	private TouchInfo BeginGameplayTouch(Touch t)
	{
		// 1. buttons / slots / pause
		for (int i = 0; i < buttons.Count; i++)
		{
			UiButton b = buttons[i];
			if (!RectTransformUtility.RectangleContainsScreenPoint(b.rect, t.position, null))
			{
				continue;
			}
			TouchInfo info = new TouchInfo();
			if (b.isPause)
			{
				Colon5MobileInput.Pulse("Pause");
				info.kind = TouchKind.Pause;
				return info;
			}
			if (b.slot >= 0)
			{
				if (gc != null && gc.item != null && b.slot < gc.item.Length)
				{
					gc.SelectItemSlot(b.slot);
				}
				info.kind = TouchKind.Slot;
				info.slot = b.slot;
				return info;
			}
			Colon5MobileInput.SetAction(b.action, true);
			info.kind = TouchKind.Button;
			info.action = b.action;
			return info;
		}

		TouchInfo ti = new TouchInfo();
		ti.start = t.position;
		ti.last = t.position;
		// 2. dynamic left joystick zone
		if (!joyActive && t.position.x < Screen.width * JoyZoneFraction)
		{
			joyActive = true;
			joyVector = Vector2.zero;
			joyOrigin = ClampJoyOrigin(ToCanvas(t.position));
			ti.kind = TouchKind.Joy;
			RefreshJoystickVisuals();
			return ti;
		}
		// 3. right side drag look
		ti.kind = TouchKind.Look;
		return ti;
	}

	private void UpdateGameplayTouch(TouchInfo info, Touch t)
	{
		if (info.kind == TouchKind.Joy)
		{
			Vector2 delta = ToCanvas(t.position) - joyOrigin;
			if (delta.magnitude > JoyRadius)
			{
				delta = delta.normalized * JoyRadius;
			}
			joyVector = delta / JoyRadius;
			joyKnobRect.anchoredPosition = joyOrigin + delta;
		}
		else if (info.kind == TouchKind.Look)
		{
			float dx = t.position.x - info.last.x;
			float dy = t.position.y - info.last.y;
			if (dx != 0f || dy != 0f)
			{
				Colon5MobileInput.AddLook(dx, dy);
				info.last = t.position;
			}
		}
	}

	private void ReleaseGameplayTouch(int fingerId)
	{
		TouchInfo info;
		if (!gameplayTouches.TryGetValue(fingerId, out info))
		{
			return;
		}
		gameplayTouches.Remove(fingerId);
		switch (info.kind)
		{
		case TouchKind.Button:
			Colon5MobileInput.SetAction(info.action, false);
			break;
		case TouchKind.Joy:
			joyActive = false;
			joyVector = Vector2.zero;
			RefreshJoystickVisuals();
			break;
		}
	}

	private void ReleaseAllGameplay()
	{
		if (gameplayTouches.Count > 0)
		{
			staleIds.Clear();
			foreach (KeyValuePair<int, TouchInfo> kv in gameplayTouches)
			{
				staleIds.Add(kv.Key);
			}
			for (int i = 0; i < staleIds.Count; i++)
			{
				ReleaseGameplayTouch(staleIds[i]);
			}
			staleIds.Clear();
		}
		joyActive = false;
		joyVector = Vector2.zero;
		RefreshJoystickVisuals();
		Colon5MobileInput.SetMove(Vector2.zero);
	}

	private void ProcessGameplayTouches()
	{
		activeIds.Clear();
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			activeIds.Add(t.fingerId);
			if (t.phase == TouchPhase.Began)
			{
				TouchInfo created = BeginGameplayTouch(t);
				if (created != null)
				{
					gameplayTouches[t.fingerId] = created;
				}
				continue;
			}
			if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
			{
				ReleaseGameplayTouch(t.fingerId);
				continue;
			}
			TouchInfo info;
			if (gameplayTouches.TryGetValue(t.fingerId, out info))
			{
				UpdateGameplayTouch(info, t);
			}
		}
		if (gameplayTouches.Count > 0)
		{
			staleIds.Clear();
			foreach (KeyValuePair<int, TouchInfo> kv in gameplayTouches)
			{
				if (!activeIds.Contains(kv.Key))
				{
					staleIds.Add(kv.Key);
				}
			}
			for (int i = 0; i < staleIds.Count; i++)
			{
				ReleaseGameplayTouch(staleIds[i]);
			}
			staleIds.Clear();
		}
		if (!joyActive)
		{
			RefreshJoystickVisuals();
		}
		Colon5MobileInput.SetMove(joyActive ? joyVector : Vector2.zero);
	}

	private void UpdateButtonVisuals()
	{
		for (int i = 0; i < buttons.Count; i++)
		{
			UiButton b = buttons[i];
			if (b.isPause)
			{
				b.bg.color = new Color(1f, 1f, 1f, 0.24f);
				continue;
			}
			if (b.slot >= 0)
			{
				bool selected = gc != null && gc.itemSelected == b.slot;
				bool nonEmpty = gc != null && gc.item != null && b.slot < gc.item.Length && gc.item[b.slot] != 0;
				b.bg.color = selected ? SlotSelected : (nonEmpty ? SlotIdle : SlotEmpty);
				continue;
			}
			b.bg.color = Colon5MobileInput.ActionHeld(b.action) ? CircleActive : CircleIdle;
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
		// highlight pressed keys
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
