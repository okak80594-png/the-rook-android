using BaldiMobileControls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mobile bootstrap for the JALDI Android port. Uses the original mobile
// controls layout (touch joystick, swipe look, Interact/Item/Run/Look/Pause,
// item slots, DROP) and adds a persistent main-menu TAB button for
// UnityExplorer.
[DefaultExecutionOrder(-10000)]
public sealed class JaldiMobileControls : MonoBehaviour
{
	private const float DegreesPerCmPerSliderUnit = 12f;
	private const float DefaultSliderValue = 2f;
	private const float MinSliderValue = 0.1f;
	private const float MaxSliderValue = 10f;
	private const float HudGap = 8f;

	public static bool GameplayControlsActive { get; private set; }

	private GameObject rigGo;
	private BaldiTouchControls controls;
	private bool rigReady;
	private bool runToggle;
	private int lastSceneHandle = -999999;
	private string lastSceneName = string.Empty;
	private float nextVisibilityPoll;
	private float nextEventSystemCheck;
	private float lookScale = -1f;
	private float nextLookPoll;
	private GameControllerScript gc;
	private PlayerMovement testPlayer;
	private bool hudPrepared;
	private GameObject brandGo;
	private bool tabWasHeld;
	private bool mainMenuPatched;
	private float nextScalerPoll;
	private bool bepStarted;

	private GameObject tabCanvasGo;
	private RectTransform tabRect;
	private Image tabRingImage;
	private bool tabFingerHeld;
	private int tabFingerId = -1;
	private bool explorerOpen;

	private readonly RectTransform[] slotButtons = new RectTransform[3];
	private RectTransform pauseRect;
	private Vector2 pauseSize = new Vector2(30f, 30f);
	private readonly Vector3[] worldCorners = new Vector3[4];

	private static Sprite tabSprite;

	private void Awake()
	{
		Application.targetFrameRate = 90;
		QualitySettings.vSyncCount = 0;
		UnityEngine.Input.simulateMouseWithTouches = true;
		BuildTabButton();
		BuildRig();
		if (rigGo != null)
		{
			rigGo.SetActive(false);
		}
		if (tabCanvasGo != null)
		{
			tabCanvasGo.SetActive(false);
		}
	}

	private void Start()
	{
		if (!bepStarted)
		{
			bepStarted = true;
			JaldiBepInExBootstrap.Init();
		}
	}

	private void OnDisable()
	{
		GameplayControlsActive = false;
		runToggle = false;
		explorerOpen = false;
		JaldiMobileInput.ClearAll();
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused) SuspendInput();
	}

	private void OnApplicationFocus(bool hasFocus)
	{
		if (!hasFocus) SuspendInput();
	}

	private void SuspendInput()
	{
		runToggle = false;
		JaldiMobileInput.ClearAll();
		if (controls != null)
		{
			controls.SetRunActive(false);
		}
	}

	// ------------------------------------------------------------------ rig
	private void BuildRig()
	{
		if (rigReady) return;
		rigReady = true;

		GameObject prefab = Resources.Load<GameObject>("BaldiMobileControls");
		if (prefab == null)
		{
			Debug.LogError("[Jaldi-Mobile] Resources/BaldiMobileControls.prefab missing");
			return;
		}

		rigGo = Instantiate(prefab, transform);
		rigGo.name = "BaldiMobileControls";
		rigGo.transform.localPosition = Vector3.zero;
		rigGo.transform.localRotation = Quaternion.identity;
		rigGo.transform.localScale = Vector3.one;
		GraphicRaycaster[] raycasters = rigGo.GetComponentsInChildren<GraphicRaycaster>(true);
		for (int i = 0; i < raycasters.Length; i++)
		{
			if (raycasters[i] != null) raycasters[i].enabled = false;
		}

		controls = rigGo.GetComponent<BaldiTouchControls>();
		if (controls == null)
		{
			controls = rigGo.GetComponentInChildren<BaldiTouchControls>(true);
		}
		if (controls == null)
		{
			Debug.LogError("[Jaldi-Mobile] BaldiTouchControls component missing");
			return;
		}
		controls.RunPressed += OnRunPressed;
		controls.ItemSlotPressed += OnItemSlotPressed;
		controls.DropPressed += OnDropPressed;
		controls.SetItemSlotsInvisible(true);
		controls.SetRunActive(false);
		controls.SetContinueMode(false);

		slotButtons[0] = controls.GetButtonRect("Item1 Button");
		slotButtons[1] = controls.GetButtonRect("Item2 Button");
		slotButtons[2] = controls.GetButtonRect("Item3 Button");
		pauseRect = controls.GetButtonRect("Pause Button");
		if (pauseRect != null)
		{
			Vector2 sz = pauseRect.rect.size;
			if (sz.x > 1f && sz.y > 1f) pauseSize = sz;
		}
	}

	private void OnRunPressed()
	{
		if (GameplayControlsActive)
		{
			runToggle = !runToggle;
			if (controls != null) controls.SetRunActive(runToggle);
		}
	}

	private void OnItemSlotPressed(int slot)
	{
		if (gc == null)
		{
			gc = Object.FindObjectOfType<GameControllerScript>();
		}
		if (gc != null && GameplayControlsActive)
		{
			gc.SelectItemSlot(slot - 1);
		}
	}

	private void OnDropPressed()
	{
		if (gc == null)
		{
			gc = Object.FindObjectOfType<GameControllerScript>();
		}
		if (gc != null && GameplayControlsActive)
		{
			gc.ResetItem();
			if (controls != null)
			{
				controls.SetRunActive(runToggle);
			}
		}
	}

	// ------------------------------------------------------------------ TAB button
	private static Sprite GetTabSprite()
	{
		if (tabSprite != null) return tabSprite;
		const int size = 128;
		Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
		tex.name = "JaldiTabRing";
		tex.wrapMode = TextureWrapMode.Clamp;
		tex.filterMode = FilterMode.Bilinear;
		Color[] pixels = new Color[size * size];
		float center = (size - 1) * 0.5f;
		float outer = size * 0.5f - 3f;
		float inner = outer - 8f;
		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				float dx = x - center;
				float dy = y - center;
				float d = Mathf.Sqrt(dx * dx + dy * dy);
				float aOuter = Mathf.Clamp01(outer - d + 0.5f);
				float aInner = Mathf.Clamp01(d - inner + 0.5f);
				float a = Mathf.Min(aOuter, aInner);
				Color c = new Color(1f, 1f, 1f, a);
				pixels[y * size + x] = c;
			}
		}
		tex.SetPixels(pixels);
		tex.Apply(false, true);
		tabSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
		tabSprite.name = "JaldiTabRingSprite";
		return tabSprite;
	}

	private void BuildTabButton()
	{
		if (tabCanvasGo != null) return;
		tabCanvasGo = new GameObject("JaldiTabCanvas");
		tabCanvasGo.transform.SetParent(transform, false);
		Canvas canvas = tabCanvasGo.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 32760;
		CanvasScaler scaler = tabCanvasGo.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1280f, 720f);
		scaler.matchWidthOrHeight = 0.5f;

		GameObject btnGo = new GameObject("TabButton", typeof(RectTransform));
		btnGo.layer = 5;
		tabRect = btnGo.GetComponent<RectTransform>();
		tabRect.SetParent(tabCanvasGo.transform, false);
		tabRect.anchorMin = new Vector2(1f, 1f);
		tabRect.anchorMax = new Vector2(1f, 1f);
		tabRect.pivot = new Vector2(0.5f, 0.5f);
		tabRect.anchoredPosition = new Vector2(-66f, -66f);
		tabRect.sizeDelta = new Vector2(88f, 88f);

		GameObject ringGo = new GameObject("Ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		ringGo.layer = 5;
		RectTransform ringRt = ringGo.GetComponent<RectTransform>();
		ringRt.SetParent(tabRect, false);
		ringRt.anchorMin = Vector2.zero;
		ringRt.anchorMax = Vector2.one;
		ringRt.offsetMin = Vector2.zero;
		ringRt.offsetMax = Vector2.zero;
		tabRingImage = ringGo.GetComponent<Image>();
		tabRingImage.sprite = GetTabSprite();
		tabRingImage.color = Color.white;
		tabRingImage.raycastTarget = false;
		tabRingImage.preserveAspect = true;

		GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
		textGo.layer = 5;
		RectTransform textRt = textGo.GetComponent<RectTransform>();
		textRt.SetParent(tabRect, false);
		textRt.anchorMin = Vector2.zero;
		textRt.anchorMax = Vector2.one;
		textRt.offsetMin = new Vector2(4f, 4f);
		textRt.offsetMax = new Vector2(-4f, -4f);
		Text label = textGo.GetComponent<Text>();
		Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);
		label.font = font;
		label.text = "TAB";
		label.fontSize = 26;
		label.fontStyle = FontStyle.Bold;
		label.alignment = TextAnchor.MiddleCenter;
		label.color = Color.white;
		label.raycastTarget = false;
		label.horizontalOverflow = HorizontalWrapMode.Overflow;
		label.verticalOverflow = VerticalWrapMode.Overflow;
		label.resizeTextForBestFit = true;
		label.resizeTextMinSize = 10;
		label.resizeTextMaxSize = 26;
		Outline textOutline = textGo.AddComponent<Outline>();
		textOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
		textOutline.effectDistance = new Vector2(1.4f, -1.4f);
		textOutline.useGraphicAlpha = true;
	}

	private void ToggleExplorer()
	{
		JaldiExplorerToggle.Toggle();
		explorerOpen = JaldiExplorerToggle.IsOpen;
		JaldiBepInExBootstrap.Log("TAB toggle -> explorerOpen=" + explorerOpen);
		if (explorerOpen)
		{
			runToggle = false;
			if (controls != null) controls.SetRunActive(false);
		}
	}

	private bool UpdateTabButton(string sceneName)
	{
		bool mainMenu = sceneName == "MainMenu";
		if (tabCanvasGo != null && tabCanvasGo.activeSelf != mainMenu)
		{
			tabCanvasGo.SetActive(mainMenu);
		}
		if (!mainMenu || tabRect == null)
		{
			tabFingerHeld = false;
			tabFingerId = -1;
			return false;
		}

		bool down = false;
		bool held = false;
		int tc = UnityEngine.Input.touchCount;
		if (tc > 0)
		{
			for (int i = 0; i < tc; i++)
			{
				Touch t = UnityEngine.Input.GetTouch(i);
				if (t.phase == TouchPhase.Began && tabFingerId < 0 && RectTransformUtility.RectangleContainsScreenPoint(tabRect, t.position, null))
				{
					down = true;
					tabFingerHeld = true;
					tabFingerId = t.fingerId;
				}
				if (t.fingerId == tabFingerId)
				{
					if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
					{
						tabFingerHeld = false;
						tabFingerId = -1;
					}
					else
					{
						held = true;
					}
				}
			}
		}
		else if (UnityEngine.Input.GetMouseButtonDown(0))
		{
			if (RectTransformUtility.RectangleContainsScreenPoint(tabRect, UnityEngine.Input.mousePosition, null))
			{
				down = true;
				held = true;
			}
		}
		else if (UnityEngine.Input.GetMouseButton(0))
		{
			held = tabFingerHeld;
		}
		else
		{
			tabFingerHeld = false;
			tabFingerId = -1;
		}
		tabFingerHeld = held;

		if (tabRingImage != null)
		{
			Color c = tabRingImage.color;
			float a = held || down ? 0.55f : 1f;
			if (Mathf.Abs(c.a - a) > 0.01f)
			{
				c.a = a;
				tabRingImage.color = c;
			}
		}
		return down;
	}

	// ------------------------------------------------------------------ settings / HUD
	private float LookScale()
	{
		if (lookScale > 0f && Time.unscaledTime < nextLookPoll)
		{
			return lookScale;
		}
		nextLookPoll = Time.unscaledTime + 0.15f;
		float slider = PlayerPrefs.GetFloat("MouseSensitivity", DefaultSliderValue);
		if (slider <= 0.001f) slider = DefaultSliderValue;
		if (slider > MaxSliderValue + 0.5f) slider /= 100f;
		if (slider < MinSliderValue) slider = MinSliderValue;
		if (slider > MaxSliderValue) slider = MaxSliderValue;
		float dpi = Screen.dpi;
		if (dpi < 40f) dpi = 320f;
		float dpcm = dpi / 2.54f;
		float degreesPerCm = slider * DegreesPerCmPerSliderUnit;
		lookScale = degreesPerCm / dpcm;
		if (lookScale <= 0f) lookScale = 0.005f;
		return lookScale;
	}

	private void PrepareHud()
	{
		if (hudPrepared || gc == null) return;
		hudPrepared = true;
	}

	private void UpdateBrandLabel(string sceneName)
	{
		bool want = sceneName == "Warning";
		if (want && brandGo == null)
		{
			GameObject canvasGo = new GameObject("JaldiBrandLabel");
			canvasGo.transform.SetParent(transform, false);
			Canvas canvas = canvasGo.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 32000;
			CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1280f, 720f);
			scaler.matchWidthOrHeight = 0.5f;

			GameObject textGo = new GameObject("PortByLarik22880");
			textGo.transform.SetParent(canvasGo.transform, false);
			Text text = textGo.AddComponent<Text>();
			Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);
			text.font = font;
			text.fontSize = 24;
			text.alignment = TextAnchor.LowerCenter;
			text.color = new Color(1f, 1f, 1f, 0.95f);
			text.raycastTarget = false;
			text.text = "Port by Larik22880";
			Outline outline = textGo.AddComponent<Outline>();
			outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
			outline.effectDistance = new Vector2(1.5f, -1.5f);
			RectTransform rt = textGo.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 0f);
			rt.anchorMax = new Vector2(0.5f, 0f);
			rt.pivot = new Vector2(0.5f, 0f);
			rt.anchoredPosition = new Vector2(0f, 18f);
			rt.sizeDelta = new Vector2(520f, 36f);
			brandGo = canvasGo;
		}
		if (brandGo != null && brandGo.activeSelf != want)
		{
			brandGo.SetActive(want);
		}
	}

	private void FixCanvasScalers()
	{
		CanvasScaler[] scalers = Resources.FindObjectsOfTypeAll<CanvasScaler>();
		for (int i = 0; i < scalers.Length; i++)
		{
			CanvasScaler s = scalers[i];
			if (s == null) continue;
			GameObject go = s.gameObject;
			if (go == null) continue;
			Scene scene = go.scene;
			if (!scene.IsValid() || !scene.isLoaded) continue;
			Transform t = s.transform;
			if (t == null || t.IsChildOf(transform)) continue;
			if (s.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
				&& Mathf.Abs(s.matchWidthOrHeight - 1f) > 0.001f)
			{
				s.matchWidthOrHeight = 1f;
			}
		}
	}

	private void PatchMainMenu()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (!scene.IsValid() || !scene.isLoaded) return;
		GameObject[] roots = scene.GetRootGameObjects();
		for (int i = 0; i < roots.Length; i++)
		{
			Transform[] all = roots[i].GetComponentsInChildren<Transform>(true);
			for (int j = 0; j < all.Length; j++)
			{
				Transform t = all[j];
				if (t == null) continue;
				if (t.name == "ControlsButtonPC")
				{
					if (t.gameObject.activeSelf) t.gameObject.SetActive(false);
				}
				else if (t.name == "ControlsButtonMobile")
				{
					if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
				}
			}
		}
	}

	// ------------------------------------------------------------------ update
	private void Update()
	{
		if (Application.targetFrameRate != 90)
		{
			Application.targetFrameRate = 90;
		}
		if (QualitySettings.vSyncCount != 0)
		{
			QualitySettings.vSyncCount = 0;
		}
		UnityEngine.Input.simulateMouseWithTouches = true;

		if (!bepStarted)
		{
			bepStarted = true;
			JaldiBepInExBootstrap.Init();
		}
		JaldiExplorerToggle.Update();

		int tc = UnityEngine.Input.touchCount;
		bool touchBegan = false;
		for (int i = 0; i < tc; i++)
		{
			if (UnityEngine.Input.GetTouch(i).phase == TouchPhase.Began)
			{
				touchBegan = true;
				break;
			}
		}
		if (touchBegan || (tc == 0 && UnityEngine.Input.GetMouseButtonDown(0)))
		{
			JaldiMobileInput.PressAnyKey();
		}

		EnsureEventSystem();

		if (!rigReady)
		{
			BuildRig();
		}

		Scene activeScene = SceneManager.GetActiveScene();
		int handle = activeScene.handle;
		string sceneName = activeScene.name;
		if (handle != lastSceneHandle)
		{
			if (!string.IsNullOrEmpty(lastSceneName) && lastSceneName == "MainMenu" && sceneName != "MainMenu")
			{
				if (JaldiExplorerToggle.IsOpen || JaldiExplorerToggle.IsPending)
				{
					JaldiExplorerToggle.Request(false);
				}
			}
			lastSceneHandle = handle;
			JaldiMobileInput.ClearAll();
			gc = null;
			testPlayer = null;
			hudPrepared = false;
			nextVisibilityPoll = 0f;
			nextScalerPoll = 0f;
			runToggle = false;
			tabWasHeld = false;
			mainMenuPatched = false;
			tabFingerHeld = false;
			tabFingerId = -1;
			if (controls != null)
			{
				controls.SetRunActive(false);
				controls.SetContinueMode(false);
			}
			FixCanvasScalers();
		}
		lastSceneName = sceneName;
		UpdateBrandLabel(sceneName);

		if (sceneName == "MainMenu" && !mainMenuPatched)
		{
			mainMenuPatched = true;
			PatchMainMenu();
		}

		bool tabDown = UpdateTabButton(sceneName);
		bool tabHeld = tabDown || tabFingerHeld;
		bool tabTap = tabHeld && !tabWasHeld;
		tabWasHeld = tabHeld;
		bool hardwareTab = UnityEngine.Input.GetKeyDown(KeyCode.Tab) || UnityEngine.Input.GetKeyDown(KeyCode.F1);
		if (tabTap || hardwareTab)
		{
			ToggleExplorer();
		}

		explorerOpen = JaldiExplorerToggle.IsOpen;
		if (controls != null)
		{
			controls.SetInputBlocked(explorerOpen);
		}

		if (Time.unscaledTime >= nextScalerPoll)
		{
			nextScalerPoll = Time.unscaledTime + 0.5f;
			FixCanvasScalers();
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.25f;
			if (gc == null)
			{
				gc = Object.FindObjectOfType<GameControllerScript>();
			}
			if (testPlayer == null)
			{
				testPlayer = Object.FindObjectOfType<PlayerMovement>();
			}
		}
		if (gc != null && !hudPrepared)
		{
			PrepareHud();
		}

		bool allowed = gc != null && gc.JaldiControlsAllowed();
		bool testRoomGameplay = gc == null && testPlayer != null && sceneName == "TestRoom";
		bool gameplay = (allowed || testRoomGameplay) && Time.timeScale > 0.001f;
		bool wantRig = gameplay && rigGo != null;

		if (controls != null)
		{
			controls.SetContinueMode(false);
		}

		if (rigGo != null && rigGo.activeSelf != wantRig)
		{
			if (!wantRig)
			{
				JaldiMobileInput.ClearAll();
				JaldiMobileInput.SetMove(Vector2.zero);
				runToggle = false;
				tabWasHeld = false;
				if (controls != null) controls.SetRunActive(false);
			}
			rigGo.SetActive(wantRig);
		}
		GameplayControlsActive = gameplay && rigGo != null && rigGo.activeSelf;
	}

	private void EnsureEventSystem()
	{
		if (EventSystem.current != null)
		{
			return;
		}
		if (Time.unscaledTime < nextEventSystemCheck)
		{
			return;
		}
		nextEventSystemCheck = Time.unscaledTime + 0.5f;
		if (Object.FindObjectOfType<EventSystem>() != null)
		{
			return;
		}
		GameObject esgo = new GameObject("JaldiEventSystem");
		Object.DontDestroyOnLoad(esgo);
		esgo.AddComponent<EventSystem>();
		esgo.AddComponent<StandaloneInputModule>();
	}

	private void LateUpdate()
	{
		JaldiMobileInput.BeginFrame();

		bool active = rigGo != null && rigGo.activeSelf && controls != null && !explorerOpen;
		if (active)
		{
			float look = LookScale();
			JaldiMobileInput.SetMove(controls.Move);
			JaldiMobileInput.LookDeltaX = controls.LookDelta.x * look;
			JaldiMobileInput.LookDeltaY = controls.LookDelta.y * look;
			JaldiMobileInput.SetAction("Run", runToggle);
			JaldiMobileInput.SetAction("Interact", controls.InteractHeld);
			JaldiMobileInput.SetAction("Use", controls.ItemHeld);
			JaldiMobileInput.SetAction("Look", controls.LookHeld);
			JaldiMobileInput.SetAction("Jump", controls.LookHeld);
			JaldiMobileInput.SetAction("Pause", controls.PauseHeld);
			JaldiMobileInput.SetAction("Slot0", controls.Item1Held);
			JaldiMobileInput.SetAction("Slot1", controls.Item2Held);
			JaldiMobileInput.SetAction("Slot2", controls.Item3Held);
			if (controls.RunActive != runToggle) controls.SetRunActive(runToggle);
			if (GameplayControlsActive) AlignHudControls();
		}
		else
		{
			JaldiMobileInput.SetMove(Vector2.zero);
			JaldiMobileInput.LookDeltaX = 0f;
			JaldiMobileInput.LookDeltaY = 0f;
			JaldiMobileInput.SetAction("Run", false);
			JaldiMobileInput.SetAction("Interact", false);
			JaldiMobileInput.SetAction("Use", false);
			JaldiMobileInput.SetAction("Look", false);
			JaldiMobileInput.SetAction("Jump", false);
			JaldiMobileInput.SetAction("Pause", false);
			JaldiMobileInput.SetAction("Slot0", false);
			JaldiMobileInput.SetAction("Slot1", false);
			JaldiMobileInput.SetAction("Slot2", false);
			if (runToggle)
			{
				runToggle = false;
				if (controls != null) controls.SetRunActive(false);
			}
		}
	}

	// ------------------------------------------------------------------ HUD alignment
	private static Camera CanvasCamera(Canvas c)
	{
		if (c == null) return null;
		if (c.renderMode == RenderMode.ScreenSpaceOverlay) return null;
		return c.worldCamera != null ? c.worldCamera : Camera.main;
	}

	private bool GetScreenRect(RectTransform rt, out Rect screenRect)
	{
		screenRect = new Rect();
		if (rt == null || !rt.gameObject.activeInHierarchy) return false;
		Canvas c = rt.GetComponentInParent<Canvas>();
		Camera cam = CanvasCamera(c);
		rt.GetWorldCorners(worldCorners);
		Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, worldCorners[0]);
		float xMin = p.x, xMax = p.x, yMin = p.y, yMax = p.y;
		for (int i = 1; i < 4; i++)
		{
			p = RectTransformUtility.WorldToScreenPoint(cam, worldCorners[i]);
			if (p.x < xMin) xMin = p.x;
			if (p.x > xMax) xMax = p.x;
			if (p.y < yMin) yMin = p.y;
			if (p.y > yMax) yMax = p.y;
		}
		screenRect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
		return true;
	}

	private static bool ScreenRectToLocal(RectTransform parent, Rect sr, out Vector2 min, out Vector2 max)
	{
		min = Vector2.zero;
		max = Vector2.zero;
		if (parent == null) return false;
		Canvas pc = parent.GetComponentInParent<Canvas>();
		Camera pcam = CanvasCamera(pc);
		Vector2[] pts = new Vector2[4];
		pts[0] = new Vector2(sr.xMin, sr.yMin);
		pts[1] = new Vector2(sr.xMin, sr.yMax);
		pts[2] = new Vector2(sr.xMax, sr.yMin);
		pts[3] = new Vector2(sr.xMax, sr.yMax);
		bool first = true;
		for (int i = 0; i < 4; i++)
		{
			Vector2 lp;
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, pts[i], pcam, out lp))
			{
				return false;
			}
			if (first)
			{
				min = lp;
				max = lp;
				first = false;
			}
			else
			{
				if (lp.x < min.x) min.x = lp.x;
				if (lp.y < min.y) min.y = lp.y;
				if (lp.x > max.x) max.x = lp.x;
				if (lp.y > max.y) max.y = lp.y;
			}
		}
		return true;
	}

	private static Vector2 AnchorLocal(RectTransform parent, float anchorX, float anchorY)
	{
		Rect r = parent.rect;
		return new Vector2(
			(anchorX - parent.pivot.x) * r.width,
			(anchorY - parent.pivot.y) * r.height);
	}

	private void PlaceButton(RectTransform btn, RectTransform parent, Vector2 centerLocal, Vector2 sizeLocal)
	{
		if (btn == null || parent == null) return;
		btn.anchorMin = Vector2.zero;
		btn.anchorMax = Vector2.zero;
		btn.pivot = new Vector2(0.5f, 0.5f);
		btn.sizeDelta = sizeLocal;
		btn.anchoredPosition = centerLocal - AnchorLocal(parent, 0f, 0f);
	}

	private void AlignHudControls()
	{
		if (gc == null || controls == null) return;
		RawImage[] hudSlots = gc.itemSlot;
		if (hudSlots == null) return;

		for (int i = 0; i < 3 && i < slotButtons.Length; i++)
		{
			RectTransform btn = slotButtons[i];
			if (btn == null) continue;
			RectTransform parent = btn.parent as RectTransform;
			if (parent == null) continue;
			RectTransform src = (i < hudSlots.Length && hudSlots[i] != null) ? hudSlots[i].rectTransform : null;
			Rect sr;
			if (src == null || !GetScreenRect(src, out sr))
			{
				PlaceButton(btn, parent, new Vector2(-100000f, -100000f), Vector2.zero);
				continue;
			}
			Vector2 min, max;
			if (!ScreenRectToLocal(parent, sr, out min, out max))
			{
				continue;
			}
			Vector2 center = (min + max) * 0.5f;
			Vector2 size = max - min;
			if (size.x < 1f) size.x = 1f;
			if (size.y < 1f) size.y = 1f;
			PlaceButton(btn, parent, center, size);
		}

		if (pauseRect == null) return;
		RectTransform pauseParent = pauseRect.parent as RectTransform;
		if (pauseParent == null) return;
		bool haveUnion = false;
		Vector2 uMin = Vector2.zero;
		Vector2 uMax = Vector2.zero;
		for (int i = 0; i < hudSlots.Length; i++)
		{
			if (hudSlots[i] == null) continue;
			Rect sr;
			if (!GetScreenRect(hudSlots[i].rectTransform, out sr)) continue;
			Vector2 min, max;
			if (!ScreenRectToLocal(pauseParent, sr, out min, out max)) continue;
			if (!haveUnion)
			{
				uMin = min;
				uMax = max;
				haveUnion = true;
			}
			else
			{
				if (min.x < uMin.x) uMin.x = min.x;
				if (min.y < uMin.y) uMin.y = min.y;
				if (max.x > uMax.x) uMax.x = max.x;
				if (max.y > uMax.y) uMax.y = max.y;
			}
		}
		Transform hudRoot = (gc.player != null && gc.player.hud != null) ? gc.player.hud.transform : null;
		if (hudRoot != null)
		{
			string[] hudNames = { "ItemBG", "ItemSlots" };
			for (int i = 0; i < hudNames.Length; i++)
			{
				Transform ht = hudRoot.Find(hudNames[i]);
				RectTransform hr = ht as RectTransform;
				if (hr == null) continue;
				Rect sr;
				if (!GetScreenRect(hr, out sr)) continue;
				Vector2 min, max;
				if (!ScreenRectToLocal(pauseParent, sr, out min, out max)) continue;
				if (!haveUnion)
				{
					uMin = min;
					uMax = max;
					haveUnion = true;
				}
				else
				{
					if (min.x < uMin.x) uMin.x = min.x;
					if (min.y < uMin.y) uMin.y = min.y;
					if (max.x > uMax.x) uMax.x = max.x;
					if (max.y > uMax.y) uMax.y = max.y;
				}
			}
		}
		if (!haveUnion)
		{
			return;
		}
		Rect pr = pauseParent.rect;
		float pxMin = -pauseParent.pivot.x * pr.width;
		float pxMax = pxMin + pr.width;
		float pyMin = -pauseParent.pivot.y * pr.height;
		float pyMax = pyMin + pr.height;

		float cx = uMin.x - HudGap - pauseSize.x * 0.5f;
		float cy = (uMin.y + uMax.y) * 0.5f;
		if (cx - pauseSize.x * 0.5f < pxMin + 4f) cx = pxMin + 4f + pauseSize.x * 0.5f;
		if (cx + pauseSize.x * 0.5f > pxMax - 4f) cx = pxMax - 4f - pauseSize.x * 0.5f;
		if (cy - pauseSize.y * 0.5f < pyMin + 4f) cy = pyMin + 4f + pauseSize.y * 0.5f;
		if (cy + pauseSize.y * 0.5f > pyMax - 4f) cy = pyMax - 4f - pauseSize.y * 0.5f;
		PlaceButton(pauseRect, pauseParent, new Vector2(cx, cy), pauseSize);
	}
}
