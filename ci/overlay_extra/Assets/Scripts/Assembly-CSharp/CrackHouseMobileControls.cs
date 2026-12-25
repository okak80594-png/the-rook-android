using System.Collections.Generic;
using ControlFreak2;
using ControlFreak2.Internal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Control Freak 2 runtime touch layer for Raldi's CrackHouse Extra:
// - gameplay controls: joystick, full-screen camera touchpad,
//   Use / Interact / Run / Look Behind / Pause
// - every control is shrunk except the HUD item slots 1-5 (exact hit boxes)
//   and the full-screen camera touchpad
// - while the pause menu or cheat/mod menu is open (Time.timeScale == 0)
//   CF2 controls hide and only TAB stays available so the cheat menu can
//   be closed; controls come back normally in gameplay
// - on-screen TAB / DROP buttons are IMGUI drawn and touch-zone handled
[DefaultExecutionOrder(-10000)]
public sealed class CrackHouseMobileControls : MonoBehaviour
{
	private const float LookGain = 1.8f;
	private const float CheatListScale = 1.6f;

	// CF2 canvas is 800 reference units wide (match-width); all sizes below
	// are in those units and are roughly half of the old oversized layout.
	private const float UseSize = 76f;
	private const float ActionSize = 70f;
	private const float PauseSize = 42f;
	private const float JoystickSize = 86f;
	private const float JoystickRegionSize = 96f;
	private const float UiButtonScale = 0.72f;
	private const float UiButtonGap = 0.14f;

	// True while the CF2 gameplay controls are on screen. CrackHouseUiTouchFix
	// uses this to skip its menu tap fallback during gameplay.
	public static bool GameplayControlsActive { get; private set; }

	private GameObject rigGo;
	private InputRig rig;
	private TouchControlPanel panel;
	private Canvas canvas;

	private TouchJoystick joystick;
	private TouchTrackPad trackPad;
	private TouchButton interactTb;
	private TouchButton runTb;
	private TouchButton lookBehindTb;
	private TouchButton pauseTb;
	private TouchButton useTb;

	private bool rigReady;
	private bool directRun;
	private bool directInteract;
	private bool directUse;
	private bool directPause;
	private bool directLook;
	private int lastSceneHandle = -999999;
	private float nextPoll;
	private GameControllerScript gc;
	private ItemManager cachedIm;
	private PlayerMovementScript pm;
	private Rect cachedTabRect;
	private Rect cachedDropRect;
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();
	private readonly Dictionary<int, string> uiTouches = new Dictionary<int, string>();
	private readonly Dictionary<int, TouchButton> buttonTouches = new Dictionary<int, TouchButton>();
	private readonly List<int> staleButtonTouches = new List<int>();

	private void Awake()
	{
		BuildRig();
		if (rigGo != null)
		{
			rigGo.SetActive(false);
		}
	}

	private void OnDisable()
	{
		GameplayControlsActive = false;
		ReleaseTouches();
		CrackHouseMobileInput.ClearAll();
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
		ReleaseTouches();
		CrackHouseMobileInput.ClearAll();
		directRun = false;
		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;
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
		uiTouches.Clear();
		buttonTouches.Clear();
		directRun = false;
		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;
	}

	internal static void ResetForSceneLoad()
	{
		CrackHouseMobileControls c = Object.FindObjectOfType<CrackHouseMobileControls>();
		GameplayControlsActive = false;
		if (c != null)
		{
			c.gc = null;
			c.cachedIm = null;
			c.pm = null;
			c.nextPoll = 0f;
			c.ReleaseTouches();
			if (c.rigGo != null && c.rigGo.activeSelf) c.rigGo.SetActive(false);
		}
	}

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
			Debug.LogError("[CrackHouse-Mobile] Resources/CF2-Rig.prefab missing");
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
			canvas = canvasT.GetComponent<Canvas>();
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
			Debug.LogError("[CrackHouse-Mobile] CF2-Panel missing");
			return;
		}
		panel = panelT.GetComponent<TouchControlPanel>();
		if (panel != null)
		{
			panel.InvalidateHierarchy();
		}
		rig = rigGo.GetComponent(typeof(InputRig)) as InputRig;
		if (rig == null)
		{
			Transform pt = rigGo.transform.parent;
			while (rig == null && pt != null)
			{
				rig = pt.GetComponent(typeof(InputRig)) as InputRig;
				pt = pt.parent;
			}
		}
		TouchControlPanelUnityUiAddOn addon = panelT.GetComponent<TouchControlPanelUnityUiAddOn>();
		if (addon != null)
		{
			addon.enabled = false;
		}

		// Shrink the joystick (prefab native size is 150, dynamic region ~172).
		Transform joyRegionT = panelT.Find("Joystick-Region");
		if (joyRegionT != null)
		{
			RectTransform rrt = joyRegionT as RectTransform;
			if (rrt != null)
			{
				rrt.anchorMin = new Vector2(0f, 0f);
				rrt.anchorMax = new Vector2(0f, 0f);
				rrt.pivot = new Vector2(0.5f, 0.5f);
				rrt.sizeDelta = new Vector2(JoystickRegionSize, JoystickRegionSize);
				rrt.localScale = Vector3.one;
				rrt.anchoredPosition = new Vector2(90f, 84f);
			}
		}
		joystick = FindControl<TouchJoystick>(panelT, "Joystick-Region/Joystick");
		if (joystick == null)
		{
			joystick = GetCompInChildren<TouchJoystick>(panelT);
		}
		if (joystick != null)
		{
			RectTransform jrt = joystick.transform as RectTransform;
			if (jrt != null)
			{
				jrt.anchorMin = new Vector2(0.5f, 0.5f);
				jrt.anchorMax = new Vector2(0.5f, 0.5f);
				jrt.pivot = new Vector2(0.5f, 0.5f);
				jrt.anchoredPosition = Vector2.zero;
				jrt.sizeDelta = new Vector2(JoystickSize, JoystickSize);
			}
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
			trackPad = GetCompInChildren<TouchTrackPad>(panelT);
		}
		if (trackPad != null)
		{
			// Camera touchpad stays full-screen.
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
		pauseTb = GetButton(panelT, "Pause");

		// Shrunk right-hand action cluster (CF2 canvas is 800 units wide).
		SetCf2Button(useTb, UseSize, -72f, 147f);
		SetCf2Button(interactTb, ActionSize, -72f, 64f);
		SetCf2Button(runTb, ActionSize, -160f, 64f);
		SetCf2Button(lookBehindTb, ActionSize, -248f, 64f);
		SetCf2PauseButton(pauseTb);
		if (panel != null) panel.InvalidateHierarchy();
		RefreshButtonDefaults();
	}

	private static void ConfigureStaticButton(TouchButton tb)
	{
		if (tb == null) return;
		// We place these buttons ourselves; keep CF2 from re-centering/moving them.
		tb.centerOnDirectTouch = false;
		tb.centerOnIndirectTouch = false;
		tb.centerWhenFollowing = false;
		tb.stickyMode = false;
		tb.returnToStartingPosition = false;
		tb.fadeOutWhenReleased = false;
		tb.startFadedOut = false;
	}

	private void RefreshButtonDefaults()
	{
		// StoreDefaultPos() runs in DynamicTouchControl.InvalidateHierarchy(); without
		// this, CF2 remembers the prefab position and snaps buttons back on release.
		if (useTb != null) useTb.InvalidateHierarchy();
		if (interactTb != null) interactTb.InvalidateHierarchy();
		if (runTb != null) runTb.InvalidateHierarchy();
		if (lookBehindTb != null) lookBehindTb.InvalidateHierarchy();
		if (pauseTb != null) pauseTb.InvalidateHierarchy();
	}

	private static void SetCf2Button(TouchButton tb, float size, float x, float y)
	{
		if (tb == null) return;
		RectTransform rt = tb.transform as RectTransform;
		if (rt == null) return;
		ConfigureStaticButton(tb);
		rt.anchorMin = new Vector2(1f, 0f);
		rt.anchorMax = new Vector2(1f, 0f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(size, size);
		rt.anchoredPosition = new Vector2(x, y);
	}

	private static void SetCf2PauseButton(TouchButton tb)
	{
		if (tb == null) return;
		RectTransform rt = tb.transform as RectTransform;
		if (rt == null) return;
		ConfigureStaticButton(tb);
		rt.anchorMin = new Vector2(1f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(PauseSize, PauseSize);
		rt.anchoredPosition = new Vector2(-88f, -46f);
		rt.localScale = Vector3.one;
	}

	private void ClampTouchLayout()
	{
		if (canvas == null) return;
		RectTransform crt = canvas.transform as RectTransform;
		if (crt == null) return;
		float cw = crt.rect.width;
		float ch = crt.rect.height;
		if (cw < 10f || ch < 10f) return;
		bool changed = false;
		changed |= ClampButton(useTb, cw, ch, 10f, false);
		changed |= ClampButton(interactTb, cw, ch, 10f, false);
		changed |= ClampButton(runTb, cw, ch, 10f, false);
		changed |= ClampButton(lookBehindTb, cw, ch, 10f, false);
		changed |= ClampButton(pauseTb, cw, ch, 10f, true);
		if (changed)
		{
			RefreshButtonDefaults();
		}
	}

	private static bool ClampButton(TouchButton tb, float cw, float ch, float margin, bool top)
	{
		if (tb == null) return false;
		RectTransform rt = tb.transform as RectTransform;
		if (rt == null) return false;
		float half = Mathf.Max(rt.sizeDelta.x, rt.sizeDelta.y) * 0.5f;
		Vector2 p = rt.anchoredPosition;
		Vector2 old = p;
		float minX = -(cw - half - margin);
		float maxX = -(half + margin);
		if (minX > maxX) { minX = maxX = -cw * 0.5f; }
		p.x = Mathf.Clamp(p.x, minX, maxX);
		if (top)
		{
			float minY = -(ch - half - margin);
			float maxY = -(half + margin);
			if (minY > maxY) { minY = maxY = -ch * 0.5f; }
			p.y = Mathf.Clamp(p.y, minY, maxY);
		}
		else
		{
			float minY = half + margin;
			float maxY = ch - half - margin;
			if (minY > maxY) { minY = maxY = ch * 0.5f; }
			p.y = Mathf.Clamp(p.y, minY, maxY);
		}
		if (p == old) return false;
		rt.anchoredPosition = p;
		return true;
	}

	private static T GetCompInChildren<T>(Component root) where T : Component
	{
		if (root == null)
		{
			return null;
		}
		Transform rt = root.transform;
		Component[] comps = rt.GetComponentsInChildren<T>(true);
		for (int i = 0; i < comps.Length; i++)
		{
			if (comps[i] is T)
			{
				return (T)comps[i];
			}
		}
		return null;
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

	private static Rect GetGuiRect(RectTransform rt)
	{
		if (rt == null)
		{
			return new Rect(0f, 0f, 0f, 0f);
		}
		Canvas c = rt.GetComponentInParent<Canvas>();
		Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
		Vector3[] corners = new Vector3[4];
		rt.GetWorldCorners(corners);
		float xMin = float.MaxValue;
		float xMax = float.MinValue;
		float yMin = float.MaxValue;
		float yMax = float.MinValue;
		for (int i = 0; i < 4; i++)
		{
			Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
			if (sp.x < xMin) xMin = sp.x;
			if (sp.x > xMax) xMax = sp.x;
			if (sp.y < yMin) yMin = sp.y;
			if (sp.y > yMax) yMax = sp.y;
		}
		// GUI coordinates have origin at top-left.
		return new Rect(xMin, Screen.height - yMax, xMax - xMin, yMax - yMin);
	}

	private static Rect AboveGuiRect(Rect anchor, float scale, float gapFactor)
	{
		float w = anchor.width * scale;
		float h = anchor.height * scale;
		float gap = anchor.height * gapFactor;
		return new Rect(anchor.center.x - w * 0.5f, anchor.yMin - gap - h, w, h);
	}

	private Rect ButtonGuiRect(TouchButton tb, float scale)
	{
		if (tb == null) return new Rect(0f, 0f, 0f, 0f);
		Rect r = GetGuiRect(tb.transform as RectTransform);
		float size = Mathf.Max(r.width, r.height) * scale;
		return new Rect(r.center.x - size * 0.5f, r.center.y - size * 0.5f, size, size);
	}

	private Rect DropRect()
	{
		Rect run = ButtonGuiRect(runTb, 1f);
		if (run.width > 0f && run.height > 0f)
		{
			cachedDropRect = AboveGuiRect(run, UiButtonScale, UiButtonGap);
			return cachedDropRect;
		}
		if (cachedDropRect.width > 0f) return cachedDropRect;
		float h = Screen.height * 0.075f;
		return new Rect(Screen.width - h * 2.1f, Screen.height - h * 2.8f, h, h);
	}

	private Rect TabRect()
	{
		Rect use = ButtonGuiRect(useTb, 1f);
		if (use.width > 0f && use.height > 0f)
		{
			cachedTabRect = AboveGuiRect(use, UiButtonScale, UiButtonGap);
			return cachedTabRect;
		}
		if (cachedTabRect.width > 0f) return cachedTabRect;
		float h = Screen.height * 0.075f;
		return new Rect(Screen.width - h * 2.1f, Screen.height - h * 2.8f, h, h);
	}

	private static bool ContainsGuiPoint(Rect guiRect, Vector2 touchPos)
	{
		Vector2 guiPos = new Vector2(touchPos.x, Screen.height - touchPos.y);
		return guiRect.Contains(guiPos);
	}

	private static bool IsPauseMenuOpen()
	{
		PauseMenuScript pms = PauseMenuScript.current;
		return pms != null && pms.paused;
	}

	private void Update()
	{
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			if (Input.GetTouch(i).phase == TouchPhase.Began)
			{
				CrackHouseMobileInput.PressAnyKey();
				break;
			}
		}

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
			ReleaseTouches();
			CrackHouseMobileInput.ClearAll();
			gc = null;
			cachedIm = null;
			pm = null;
			nextPoll = 0f;
		}

		if (Time.unscaledTime >= nextPoll)
		{
			nextPoll = Time.unscaledTime + 0.25f;
			if (gc == null)
			{
				gc = GameControllerScript.current;
			}
			if (gc == null)
			{
				gc = CrackHouseFastFind.CachedGameController();
			}
			if (gc == null)
			{
				pm = CrackHouseFastFind.PlayerMovement();
			}
			else
			{
				pm = null;
			}
			if (gc != null && gc.itemManager != null)
			{
				cachedIm = gc.itemManager;
			}
			ScaleCheatList();
		}

		bool loading = CrackHouseSceneLoader.IsBusy;
		bool paused = IsPauseMenuOpen();
		bool hasGameplay = !loading && !paused && (gc != null || pm != null);
		bool wantRig = hasGameplay && Time.timeScale > 0f;
		if (rigGo.activeSelf != wantRig)
		{
			if (!wantRig)
			{
				ReleaseTouches();
				CrackHouseMobileInput.ClearAll();
				CrackHouseMobileInput.SetMove(Vector2.zero);
			}
			rigGo.SetActive(wantRig);
		}
		GameplayControlsActive = wantRig && rigGo.activeSelf;

		bool canTab = hasGameplay && (wantRig || DebugIsOn.ModMenuOpen);
		bool canRig = wantRig && rigGo.activeSelf;
		if (canRig)
		{
			ClampTouchLayout();
		}
		HandleTouches(tc, canTab, canRig);
	}

	private void HandleTouches(int tc, bool canTab, bool canRig)
	{
		Rect tab = canTab ? TabRect() : new Rect(0f, 0f, 0f, 0f);
		Rect drop = canRig ? DropRect() : new Rect(0f, 0f, 0f, 0f);
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			int id = t.fingerId;

			if (t.phase == TouchPhase.Began)
			{
				if (canTab && ContainsGuiPoint(tab, t.position))
				{
					uiTouches[id] = "Tab";
					continue;
				}
				if (canRig && ContainsGuiPoint(drop, t.position))
				{
					uiTouches[id] = "Drop";
					continue;
				}
				if (canRig)
				{
					int slot = FindSlotAt(t.position);
					if (slot >= 0)
					{
						slotTouches.Add(id);
						SelectSlot(ResolveItemManager(), slot);
						continue;
					}
				}
			}
			else if (uiTouches.ContainsKey(id))
			{
				if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					uiTouches.Remove(id);
				}
				continue;
			}
			else if (slotTouches.Contains(id))
			{
				if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					slotTouches.Remove(id);
				}
				continue;
			}

			if (!canRig) continue;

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

		// Release fingers that vanished without an Ended/Canceled event.
		if (activeTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (int id in activeTouches)
			{
				if (!TouchIdAlive(id, tc)) staleTouches.Add(id);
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
				if (!TouchIdAlive(id, tc)) staleTouches.Add(id);
			}
			for (int i = 0; i < staleTouches.Count; i++) slotTouches.Remove(staleTouches[i]);
		}
		if (uiTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (KeyValuePair<int, string> kv in uiTouches)
			{
				if (!TouchIdAlive(kv.Key, tc)) staleTouches.Add(kv.Key);
			}
			for (int i = 0; i < staleTouches.Count; i++) uiTouches.Remove(staleTouches[i]);
		}
	}

	private void ScaleCheatList()
	{
		if (gc == null || gc.itemList == null) return;
		RectTransform rt = gc.itemList.transform as RectTransform;
		if (rt == null) return;
		if (Mathf.Abs(rt.localScale.x - CheatListScale) > 0.01f)
		{
			rt.localScale = new Vector3(CheatListScale, CheatListScale, 1f);
		}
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

	private ItemManager ResolveItemManager()
	{
		if (gc != null && gc.itemManager != null)
		{
			return gc.itemManager;
		}
		if (cachedIm != null) return cachedIm;
		return CrackHouseFastFind.ItemManager();
	}

	private static bool RectScreenContains(RectTransform rt, Vector2 screenPos)
	{
		if (rt == null || !rt.gameObject.activeInHierarchy) return false;
		Canvas c = rt.GetComponentInParent<Canvas>();
		Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
		Vector3[] corners = new Vector3[4];
		rt.GetWorldCorners(corners);
		float xMin = float.MaxValue;
		float xMax = float.MinValue;
		float yMin = float.MaxValue;
		float yMax = float.MinValue;
		for (int i = 0; i < 4; i++)
		{
			Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
			if (sp.x < xMin) xMin = sp.x;
			if (sp.x > xMax) xMax = sp.x;
			if (sp.y < yMin) yMin = sp.y;
			if (sp.y > yMax) yMax = sp.y;
		}
		return screenPos.x >= xMin && screenPos.x <= xMax && screenPos.y >= yMin && screenPos.y <= yMax;
	}

	private int FindSlotAt(Vector2 screenPos)
	{
		if (gc == null) return -1;
		ItemManager im = ResolveItemManager();
		if (im == null) return -1;
		// Extra swaps itemSlot/itemBGS to basicitemSlot/basicitemBGS in
		// "back to the basics" mode, so read the live arrays. Hit boxes are
		// the exact HUD slot rectangles (no inflated padding).
		Image[] icons = im.itemSlot;
		RawImage[] bgs = im.itemBGS;
		int ni = icons != null ? icons.Length : 0;
		int nb = bgs != null ? bgs.Length : 0;
		int n = Mathf.Min(Mathf.Max(ni, nb), 10);
		for (int i = 0; i < n; i++)
		{
			if (ni > 0 && i < ni && icons[i] != null && icons[i].enabled && RectScreenContains(icons[i].transform as RectTransform, screenPos))
			{
				return i;
			}
			if (nb > 0 && i < nb && bgs[i] != null && bgs[i].enabled && RectScreenContains(bgs[i].transform as RectTransform, screenPos))
			{
				return i;
			}
		}
		return -1;
	}

	private static void SelectSlot(ItemManager im, int slotIndex)
	{
		if (im == null || slotIndex < 0 || !im.allowItemSwitch || Time.timeScale == 0f)
		{
			return;
		}
		if (im.item != null && slotIndex >= im.item.Length) return;
		if (im.itemSelected == slotIndex) return;
		im.itemSelected = slotIndex;
		im.UpdateItemSelection();
	}

	private static bool TouchInButton(TouchButton tb, Vector2 pos)
	{
		if (tb == null) return false;
		RectTransform rt = tb.transform as RectTransform;
		if (rt == null) return false;
		Canvas c = tb.GetComponentInParent<Canvas>();
		Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
		return RectTransformUtility.RectangleContainsScreenPoint(rt, pos, cam);
	}

	private void LateUpdate()
	{
		CrackHouseMobileInput.BeginFrame();
		UpdateMousePosition();

		bool rigActive = rigGo != null && rigGo.activeSelf && panel != null;
		Vector2 move = Vector2.zero;
		if (rigActive)
		{
			move = joystick != null ? joystick.GetVector() : new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
			CrackHouseMobileInput.LookDeltaX = CF2Input.GetAxis("Mouse X") * LookGain;
			CrackHouseMobileInput.LookDeltaY = CF2Input.GetAxis("Mouse Y") * LookGain;
		}
		else
		{
			CrackHouseMobileInput.LookDeltaX = 0f;
			CrackHouseMobileInput.LookDeltaY = 0f;
		}
		CrackHouseMobileInput.SetMove(move);

		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;
		bool directDrop = false;
		bool directTab = false;
		foreach (KeyValuePair<int, string> kv in uiTouches)
		{
			if (kv.Value == "Tab") directTab = true;
			else if (kv.Value == "Drop") directDrop = true;
		}

		if (rigActive)
		{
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
				// Only a finger that STARTS on a button may press it. A look/joystick
				// finger sliding across buttons must never trigger them.
				if (t.phase != TouchPhase.Began) continue;
				if (slotTouches.Contains(id) || uiTouches.ContainsKey(id)) continue;
				TouchButton hit = null;
				if (TouchInButton(runTb, t.position)) hit = runTb;
				else if (TouchInButton(interactTb, t.position)) hit = interactTb;
				else if (TouchInButton(useTb, t.position)) hit = useTb;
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
		else
		{
			buttonTouches.Clear();
			directRun = false;
		}

		bool run = directRun || (rigActive && runTb != null && runTb.Toggled());
		CrackHouseMobileInput.SetAction("Run", run);

		bool interact = directInteract || (rigActive && interactTb != null && interactTb.Pressed());
		CrackHouseMobileInput.SetAction("Interact", interact);

		CrackHouseMobileInput.SetAction("Use", directUse || (rigActive && useTb != null && useTb.Pressed()));
		CrackHouseMobileInput.SetAction("LookBehind", directLook || (rigActive && lookBehindTb != null && lookBehindTb.Pressed()));
		CrackHouseMobileInput.SetAction("Pause", directPause || (rigActive && pauseTb != null && pauseTb.Pressed()));
		CrackHouseMobileInput.SetAction("Drop", directDrop);
		CrackHouseMobileInput.SetAction("Tab", directTab);
	}

	private static void UpdateMousePosition()
	{
		// Legacy Input.mousePosition is rewritten to CrackHouseMobileInput.mousePosition
		// (ColorPicker, custom cursor, drag windows, menus). simulateMouseWithTouches
		// is off, so track the active finger directly.
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled)
			{
				CrackHouseMobileInput.mousePosition = new Vector3(t.position.x, t.position.y, 0f);
				return;
			}
		}
		CrackHouseMobileInput.mousePosition = Input.mousePosition;
	}

	private void OnGUI()
	{
		if (gc == null || CrackHouseSceneLoader.IsBusy || IsPauseMenuOpen())
		{
			return;
		}
		bool rigVisible = rigGo != null && rigGo.activeSelf;
		if (!rigVisible && !DebugIsOn.ModMenuOpen)
		{
			return;
		}
		Rect tab = TabRect();
		Rect drop = rigVisible ? DropRect() : new Rect(0f, 0f, 0f, 0f);
		bool tabPressed = false;
		bool dropPressed = false;
		foreach (KeyValuePair<int, string> kv in uiTouches)
		{
			if (kv.Value == "Tab") tabPressed = true;
			else if (kv.Value == "Drop") dropPressed = true;
		}
		DrawButton(tab, "TAB", tabPressed);
		if (rigVisible)
		{
			DrawButton(drop, "DROP", dropPressed);
		}
	}

	private static GUIStyle labelStyle;
	private static int labelStyleSize;

	private static void DrawButton(Rect r, string text, bool pressed)
	{
		Color oldBg = GUI.backgroundColor;
		GUI.backgroundColor = pressed ? new Color(0.95f, 0.75f, 0.15f, 0.95f) : new Color(0.12f, 0.12f, 0.12f, 0.8f);
		GUI.Box(r, GUIContent.none);
		GUI.backgroundColor = oldBg;
		int size = Mathf.Max(12, Mathf.RoundToInt(r.height * 0.42f));
		if (labelStyle == null || labelStyleSize != size)
		{
			labelStyle = new GUIStyle(GUI.skin.label);
			labelStyle.alignment = TextAnchor.MiddleCenter;
			labelStyle.fontStyle = FontStyle.Bold;
			labelStyle.normal.textColor = Color.white;
			labelStyleSize = size;
		}
		labelStyle.fontSize = size;
		GUI.Label(r, text, labelStyle);
	}
}
