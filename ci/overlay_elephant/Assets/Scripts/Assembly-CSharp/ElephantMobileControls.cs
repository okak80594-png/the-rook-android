using System.Collections.Generic;
using BaldiMobileControls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mobile bootstrap for the SUPER DEATH Android port using the original Baldi
// controls layout. Touch input is bridged into the game via ElephantMobileInput.
[DefaultExecutionOrder(-10000)]
public sealed class ElephantMobileControls : MonoBehaviour
{
	// The options slider stores its raw value (range 0.1..10, default 2) in
	// PlayerPrefs "MouseSensitivity". Map it to physical rotation:
	// slider * 12 deg/cm, so default 2 gives 24 deg/cm, compensated for DPI.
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
	private float nextVisibilityPoll;
	private float nextEventSystemCheck;
	private float nextLookPoll;
	private float nextScalerPoll;
	private float nextLearningPoll;
	private float lookScale = -1f;
	private GameControllerScript gc;
	private PlayerMovement testPlayer;
	private int lastContinueLayout = -1;
	private GameObject brandGo;
	private UnityExplorerMenu explorer;
	private bool tabWasHeld;
	private bool mainMenuPatched;

	private readonly RectTransform[] slotButtons = new RectTransform[3];
	private RectTransform pauseRect;
	private RectTransform continueRect;
	private Vector2 pauseSize = new Vector2(30f, 30f);
	private readonly Vector3[] worldCorners = new Vector3[4];

	private void Awake()
	{
		explorer = gameObject.AddComponent<UnityExplorerMenu>();
		BuildRig();
		if (rigGo != null)
		{
			rigGo.SetActive(false);
		}
	}

	private void SetExplorerOpen(bool open)
	{
		if (explorer != null)
		{
			explorer.SetOpen(open);
		}
		if (controls != null)
		{
			controls.SetInputBlocked(open);
		}
		if (open)
		{
			runToggle = false;
			if (controls != null)
			{
				controls.SetRunActive(false);
			}
		}
	}

	private void OnDisable()
	{
		GameplayControlsActive = false;
		runToggle = false;
		ElephantMobileInput.ClearAll();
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
		ElephantMobileInput.ClearAll();
		if (controls != null)
		{
			controls.SetRunActive(false);
		}
	}

	private void BuildRig()
	{
		if (rigReady) return;
		rigReady = true;

		GameObject prefab = Resources.Load<GameObject>("BaldiMobileControls");
		if (prefab == null)
		{
			Debug.LogError("[Elephant-Mobile] Resources/BaldiMobileControls.prefab missing");
			return;
		}

		rigGo = Instantiate(prefab, transform);
		rigGo.name = "BaldiMobileControls";
		rigGo.transform.localPosition = Vector3.zero;
		rigGo.transform.localRotation = Quaternion.identity;
		rigGo.transform.localScale = Vector3.one;

		controls = rigGo.GetComponent<BaldiTouchControls>();
		if (controls == null)
		{
			controls = rigGo.GetComponentInChildren<BaldiTouchControls>(true);
		}
		if (controls == null)
		{
			Debug.LogError("[Elephant-Mobile] BaldiTouchControls component missing");
			return;
		}
		controls.RunPressed += OnRunPressed;
		controls.SetItemSlotsInvisible(true);
		controls.SetRunActive(false);

		slotButtons[0] = controls.GetButtonRect("Item1 Button");
		slotButtons[1] = controls.GetButtonRect("Item2 Button");
		slotButtons[2] = controls.GetButtonRect("Item3 Button");
		pauseRect = controls.GetButtonRect("Pause Button");
		continueRect = controls.GetButtonRect("Continue Button");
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

	private float LookScale()
	{
		if (lookScale > 0f && Time.unscaledTime < nextLookPoll)
		{
			return lookScale;
		}
		nextLookPoll = Time.unscaledTime + 0.1f;
		float slider = PlayerPrefs.GetFloat("MouseSensitivity", DefaultSliderValue);
		if (slider <= 0.01f) slider = DefaultSliderValue;
		// Older builds wrote 100..1000-scale values; convert them back to 0.1..10.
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

	private void UpdateBrandLabel(string sceneName)
	{
		bool want = sceneName == "Warning";
		if (want && brandGo == null)
		{
			GameObject canvasGo = new GameObject("ElephantBrandLabel");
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

	private static bool IsContinueScene(string sceneName)
	{
		return sceneName == "GameOver" || sceneName == "Results" || sceneName == "IbaldiAd";
	}

	private void ApplyContinueLayout(bool learning)
	{
		if (continueRect == null) return;
		if (learning)
		{
			// Bottom-left, away from the MathGame OK button on the right.
			continueRect.anchorMin = Vector2.zero;
			continueRect.anchorMax = Vector2.zero;
			continueRect.pivot = Vector2.zero;
			continueRect.anchoredPosition = new Vector2(25f, 25f);
			continueRect.sizeDelta = new Vector2(75f, 75f);
		}
		else
		{
			continueRect.anchorMin = new Vector2(1f, 0f);
			continueRect.anchorMax = new Vector2(1f, 0f);
			continueRect.pivot = new Vector2(1f, 0f);
			continueRect.anchoredPosition = new Vector2(-25f, 25f);
			continueRect.sizeDelta = new Vector2(75f, 75f);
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
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			if (Input.GetTouch(i).phase == TouchPhase.Began)
			{
				ElephantMobileInput.PressAnyKey();
				break;
			}
		}
		if (tc == 0 && Input.GetMouseButtonDown(0))
		{
			ElephantMobileInput.PressAnyKey();
		}

		EnsureEventSystem();

		if (!rigReady)
		{
			BuildRig();
		}
		if (rigGo == null)
		{
			GameplayControlsActive = false;
			return;
		}

		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			lastSceneHandle = handle;
			ElephantMobileInput.ClearAll();
			gc = null;
			testPlayer = null;
			nextVisibilityPoll = 0f;
			nextLearningPoll = 0f;
			nextScalerPoll = 0f;
			runToggle = false;
			lastContinueLayout = -1;
			tabWasHeld = false;
			mainMenuPatched = false;
			if (explorer != null && explorer.IsOpen)
			{
				SetExplorerOpen(false);
			}
			if (controls != null)
			{
				controls.SetRunActive(false);
				controls.SetContinueMode(false);
			}
			FixCanvasScalers();
		}
		string sceneName = SceneManager.GetActiveScene().name;
		UpdateBrandLabel(sceneName);
		if (sceneName == "MainMenu" && !mainMenuPatched)
		{
			mainMenuPatched = true;
			PatchMainMenu();
		}

		bool tabHeld = controls != null && controls.TabHeld;
		bool tabTap = tabHeld && !tabWasHeld;
		tabWasHeld = tabHeld;
		if (tabTap || UnityEngine.Input.GetKeyDown(KeyCode.Tab))
		{
			SetExplorerOpen(!(explorer != null && explorer.IsOpen));
		}
		if (controls != null && explorer != null)
		{
			controls.SetInputBlocked(explorer.IsOpen);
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

		bool learning = gc != null && gc.SDLearningActive();
		bool allowed = gc != null && gc.SDControlsAllowed();
		bool testRoomGameplay = sceneName == "TestRoom" && gc == null && testPlayer != null;
		bool gameplay = (allowed || testRoomGameplay) && Time.timeScale > 0.001f;
		bool continueScene = IsContinueScene(sceneName);
		bool continueMode = (continueScene || learning) && !gameplay;
		bool wantRig = gameplay || continueMode;

		if (continueMode && learning)
		{
			if (Time.unscaledTime >= nextLearningPoll)
			{
				nextLearningPoll = Time.unscaledTime + 0.2f;
				MathGameScript mg = Object.FindObjectOfType<MathGameScript>();
				if (mg != null && mg.playerAnswer != null && mg.playerAnswer.interactable)
				{
					mg.playerAnswer.interactable = false;
				}
			}
		}

		if (continueMode && continueRect != null)
		{
			int layout = learning ? 1 : 0;
			if (layout != lastContinueLayout)
			{
				lastContinueLayout = layout;
				ApplyContinueLayout(learning);
			}
		}
		else
		{
			lastContinueLayout = -1;
		}

		if (pauseRect != null)
		{
			bool showPause = gc != null;
			if (pauseRect.gameObject.activeSelf != showPause)
			{
				pauseRect.gameObject.SetActive(showPause);
			}
		}

		if (controls != null) controls.SetContinueMode(continueMode);
		if (rigGo.activeSelf != wantRig)
		{
			if (!wantRig)
			{
				ElephantMobileInput.ClearAll();
				ElephantMobileInput.SetMove(Vector2.zero);
				runToggle = false;
				tabWasHeld = false;
				if (controls != null) controls.SetRunActive(false);
			}
			rigGo.SetActive(wantRig);
		}
		GameplayControlsActive = gameplay && rigGo.activeSelf;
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
		GameObject esgo = new GameObject("ElephantEventSystem");
		Object.DontDestroyOnLoad(esgo);
		esgo.AddComponent<EventSystem>();
		esgo.AddComponent<StandaloneInputModule>();
	}

	private void LateUpdate()
	{
		ElephantMobileInput.BeginFrame();

		bool active = rigGo != null && rigGo.activeSelf && controls != null;
		if (active)
		{
			ElephantMobileInput.SetMove(controls.Move);
			ElephantMobileInput.LookDeltaX = controls.LookDelta.x * LookScale();
			ElephantMobileInput.SetAction("Run", runToggle);
			ElephantMobileInput.SetAction("Interact", controls.InteractHeld);
			ElephantMobileInput.SetAction("Use", controls.ItemHeld);
			ElephantMobileInput.SetAction("Space", controls.LookHeld);
			ElephantMobileInput.SetAction("Pause", controls.PauseHeld);
			ElephantMobileInput.SetAction("KeyE", controls.EHeld);
			ElephantMobileInput.SetAction("Submit", controls.ContinueHeld);
			ElephantMobileInput.SetAction("Slot0", controls.Item1Held);
			ElephantMobileInput.SetAction("Slot1", controls.Item2Held);
			ElephantMobileInput.SetAction("Slot2", controls.Item3Held);
			if (controls.RunActive != runToggle) controls.SetRunActive(runToggle);
			if (GameplayControlsActive) AlignHudControls();
		}
		else
		{
			ElephantMobileInput.SetMove(Vector2.zero);
			ElephantMobileInput.LookDeltaX = 0f;
			ElephantMobileInput.SetAction("Run", false);
			ElephantMobileInput.SetAction("Interact", false);
			ElephantMobileInput.SetAction("Use", false);
			ElephantMobileInput.SetAction("Space", false);
			ElephantMobileInput.SetAction("Pause", false);
			ElephantMobileInput.SetAction("KeyE", false);
			ElephantMobileInput.SetAction("Submit", false);
			ElephantMobileInput.SetAction("Slot0", false);
			ElephantMobileInput.SetAction("Slot1", false);
			ElephantMobileInput.SetAction("Slot2", false);
			runToggle = false;
			if (controls != null) controls.SetRunActive(false);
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
		Graphic[] hudSlots = gc.itemSlot;
		if (hudSlots == null) return;

		// 1) Invisible item buttons exactly cover the HUD item slots.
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

		// 2) Pause sits completely outside the whole HUD item block.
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
			string[] hudNames = { "ItemBG", "ItemSlots", "ItemImages", "ItemSelect" };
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

		// Pause always sits to the LEFT of the HUD item slots, vertically centered on the row.
		float cx = uMin.x - HudGap - pauseSize.x * 0.5f;
		float cy = (uMin.y + uMax.y) * 0.5f;
		if (cx - pauseSize.x * 0.5f < pxMin + 4f) cx = pxMin + 4f + pauseSize.x * 0.5f;
		if (cx + pauseSize.x * 0.5f > pxMax - 4f) cx = pxMax - 4f - pauseSize.x * 0.5f;
		if (cy - pauseSize.y * 0.5f < pyMin + 4f) cy = pyMin + 4f + pauseSize.y * 0.5f;
		if (cy + pauseSize.y * 0.5f > pyMax - 4f) cy = pyMax - 4f - pauseSize.y * 0.5f;
		PlaceButton(pauseRect, pauseParent, new Vector2(cx, cy), pauseSize);
	}
}
