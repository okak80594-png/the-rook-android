using System.Collections.Generic;
using ControlFreak2;
using ControlFreak2.Internal;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Control Freak 2 runtime bootstrap for the ETAS Android port.
// CF2-Rig prefab is used AS-IS (same layout as the regular touch prefab).
// Touch input is bridged into ETAS via EtasMobileInput; the existing 3-slot
// item HUD (itemSlot[3]) is tapped directly, with no extra buttons added.
[DefaultExecutionOrder(-10000)]
public sealed class EtasMobileControls : MonoBehaviour
{
	private const float LookGain = 1.8f;

	// CF2 canvas is 800 reference units wide (match-width); shrunk controls.
	private const float UseSize = 76f;
	private const float ActionSize = 70f;
	private const float PauseSize = 42f;
	private const float JoystickSize = 150f;
	private const float JoystickRegionSize = 170f;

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
	private float nextVisibilityPoll;
	private GameControllerScript gc;
	private float lastCanvasW = -1f;
	private float lastCanvasH = -1f;
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();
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
		EtasMobileInput.ClearAll();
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
		EtasMobileInput.ClearAll();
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
		buttonTouches.Clear();
		directRun = false;
		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;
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
			Debug.LogError("[ETAS-Mobile] Resources/CF2-Rig.prefab missing");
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
			Debug.LogError("[ETAS-Mobile] CF2-Panel missing");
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
				rrt.anchoredPosition = new Vector2(100f, 96f);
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

		SetCf2Button(useTb, UseSize, -72f, 147f);
		SetCf2Button(interactTb, ActionSize, -72f, 64f);
		SetCf2Button(runTb, ActionSize, -160f, 64f);
		SetCf2Button(lookBehindTb, ActionSize, -248f, 64f);
		SetCf2PauseButton(pauseTb);
		if (panel != null) panel.InvalidateHierarchy();
		RefreshButtonDefaults();
		lastCanvasW = -1f;
		lastCanvasH = -1f;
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

	private void RefreshButtonDefaults()
	{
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
		// Keep the pause button left of the top-right 3-slot item HUD.
		rt.anchoredPosition = new Vector2(-200f, -46f);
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
		if (cw == lastCanvasW && ch == lastCanvasH) return;
		lastCanvasW = cw;
		lastCanvasH = ch;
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
				EtasMobileInput.PressAnyKey();
				break;
			}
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
			ReleaseTouches();
			EtasMobileInput.ClearAll();
			gc = null;
			nextVisibilityPoll = 0f;
			directRun = false;
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.2f;
			if (gc == null)
			{
				gc = Object.FindObjectOfType<GameControllerScript>();
			}
		}

		bool allowed = gc != null && gc.EtasControlsAllowed();
		bool wantRig = allowed && Time.timeScale > 0f;
		if (rigGo.activeSelf != wantRig)
		{
			if (!wantRig)
			{
				ReleaseTouches();
				EtasMobileInput.ClearAll();
				EtasMobileInput.SetMove(Vector2.zero);
				directRun = false;
			}
			rigGo.SetActive(wantRig);
		}
		GameplayControlsActive = wantRig && rigGo.activeSelf;
		if (wantRig)
		{
			ClampTouchLayout();
		}
		HandleTouches(tc, GameplayControlsActive);
	}

	private float nextEventSystemCheck;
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
		EventSystem existing = Object.FindObjectOfType<EventSystem>();
		if (existing != null)
		{
			return;
		}
		GameObject esgo = new GameObject("EtasEventSystem");
		esgo.AddComponent<EventSystem>();
		esgo.AddComponent<StandaloneInputModule>();
	}

	private void HandleTouches(int tc, bool canRig)
	{
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			int id = t.fingerId;

			if (t.phase == TouchPhase.Began)
			{
				if (canRig)
				{
					int slot = FindSlotAt(t.position);
					if (slot >= 0)
					{
						slotTouches.Add(id);
						SelectSlot(slot);
						continue;
					}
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

			if (!canRig || panel == null)
			{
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
				if (!TouchIdAlive(id, tc))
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
				if (!TouchIdAlive(id, tc))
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

	private static bool RectScreenContains(RectTransform rt, Vector2 screenPos, float padX, float padY)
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
		float w = xMax - xMin;
		float h = yMax - yMin;
		if (w <= 0.01f || h <= 0.01f) return false;
		float px = w * padX;
		float py = h * padY;
		return screenPos.x >= xMin - px && screenPos.x <= xMax + px && screenPos.y >= yMin - py && screenPos.y <= yMax + py;
	}

	private int FindSlotAt(Vector2 screenPos)
	{
		if (gc == null) return -1;
		RawImage[] slots = gc.itemSlot;
		if (slots == null) return -1;
		int n = Mathf.Min(slots.Length, 3);
		for (int i = 0; i < n; i++)
		{
			RawImage slot = slots[i];
			if (slot == null || !slot.enabled || !slot.gameObject.activeInHierarchy) continue;
			if (RectScreenContains(slot.transform as RectTransform, screenPos, 0.18f, 0.3f))
			{
				return i;
			}
		}
		return -1;
	}

	private void SelectSlot(int slotIndex)
	{
		if (gc == null || slotIndex < 0 || slotIndex > 2)
		{
			return;
		}
		gc.SelectItemSlot(slotIndex);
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
		EtasMobileInput.BeginFrame();

		bool rigActive = rigGo != null && rigGo.activeSelf && panel != null;
		Vector2 move = Vector2.zero;
		if (rigActive)
		{
			move = joystick != null ? joystick.GetVector() : new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		}
		EtasMobileInput.SetMove(move);
		EtasMobileInput.LookDeltaX = rigActive ? CF2Input.GetAxis("Mouse X") * LookGain : 0f;

		directInteract = false;
		directUse = false;
		directPause = false;
		directLook = false;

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
				if (t.phase != TouchPhase.Began) continue;
				if (slotTouches.Contains(id)) continue;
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
		EtasMobileInput.SetAction("Run", run);
		EtasMobileInput.SetAction("Interact", directInteract || (rigActive && interactTb != null && interactTb.Pressed()));
		EtasMobileInput.SetAction("Use", directUse || (rigActive && useTb != null && useTb.Pressed()));
		EtasMobileInput.SetAction("Space", directLook || (rigActive && lookBehindTb != null && lookBehindTb.Pressed()));
		EtasMobileInput.SetAction("Pause", directPause || (rigActive && pauseTb != null && pauseTb.Pressed()));
	}
}
