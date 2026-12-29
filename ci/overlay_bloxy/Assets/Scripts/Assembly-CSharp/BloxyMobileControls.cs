using System.Collections.Generic;
using ControlFreak2;
using ControlFreak2.Internal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Control Freak 2 runtime bootstrap for BloxyB's Lapping School.
// Instantiates the existing CF2-Rig prefab (same rig used by the other
// Android ports), feeds Android touches straight into the CF2 panel and
// bridges joystick/trackpad/buttons into BloxyInputManager.
[DefaultExecutionOrder(-10000)]
public sealed class BloxyMobileControls : MonoBehaviour
{
	private const float LookGain = 0.72f;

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
	private bool directLookBehind;
	private int lastSceneHandle = -999999;
	private float nextVisibilityPoll;
	private float nextLegacyPoll;
	private GameControllerScript gc;
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();

	private void Awake()
	{
		BuildRig();
		if (rigGo != null)
		{
			rigGo.SetActive(false);
		}
		BloxyMobileInput.ClearAll();
	}

	private void OnDisable()
	{
		ReleaseTouches();
		BloxyMobileInput.ClearAll();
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
			Debug.LogError("[Bloxy-Mobile] Resources/CF2-Rig.prefab missing");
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
			Debug.LogError("[Bloxy-Mobile] CF2-Panel missing");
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

		// Android touches are fed directly; disable Unity UI forwarding so
		// the synthetic Mouse0 events cannot double-trigger controls.
		TouchControlPanelUnityUiAddOn addon = panelT.GetComponent<TouchControlPanelUnityUiAddOn>();
		if (addon != null)
		{
			addon.enabled = false;
		}

		joystick = FindControl<TouchJoystick>(panelT, "Joystick-Region/Joystick");
		if (joystick == null)
		{
			joystick = GetCompInChildren<TouchJoystick>(panelT);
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
		if (lookBehindTb == null) lookBehindTb = GetButton(panelT, "LookBehind");
		pauseTb = GetButton(panelT, "Pause");
	}

	private static T GetCompInChildren<T>(Component root) where T : Component
	{
		if (root == null)
		{
			return null;
		}
		Component[] comps = root.GetComponentsInChildren<T>(true);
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

	private void ResetInputState()
	{
		ReleaseTouches();
		BloxyMobileInput.ClearAll();
		directRun = false;
		directInteract = false;
		directUse = false;
		directPause = false;
		directLookBehind = false;
	}

	private void Update()
	{
		if (!rigReady)
		{
			BuildRig();
		}
		if (rigGo == null)
		{
			return;
		}

		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			lastSceneHandle = handle;
			ResetInputState();
			nextVisibilityPoll = 0f;
			nextLegacyPoll = 0f;
		}

		if (Time.unscaledTime >= nextLegacyPoll)
		{
			nextLegacyPoll = Time.unscaledTime + 1f;
			BloxyMobilePatch.DisableLegacyMobileControls();
		}

		if (gc == null && Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.15f;
			gc = GameControllerScript.Instance;
			if (gc == null)
			{
				gc = FindObjectOfType<GameControllerScript>();
			}
		}

		bool show = gc != null && !gc.gamePaused && !gc.gameOver && !gc.learningActive;
		if (rigGo.activeSelf != show)
		{
			if (!show)
			{
				ResetInputState();
			}
			rigGo.SetActive(show);
			BloxyMobileInput.Active = show;
		}
		if (!show || panel == null || gc == null)
		{
			if (rigGo.activeSelf) rigGo.SetActive(false);
			BloxyMobileInput.Active = false;
			return;
		}
		FeedTouches();
	}

	private void FeedTouches()
	{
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
					BloxyMobileInput.PressSlot(slot);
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
				if (!found) staleTouches.Add(id);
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
				if (!found) staleTouches.Add(id);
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
		int n = Mathf.Min(gc.itemSlot.Length, 3);
		for (int i = 0; i < n; i++)
		{
			RawImage slot = gc.itemSlot[i];
			if (slot == null)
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
		if (rigGo == null || !rigGo.activeSelf || panel == null || gc == null)
		{
			return;
		}

		Vector2 move = joystick != null ? joystick.GetVector() : new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		if (move.sqrMagnitude > 1f)
		{
			move = move * (1f / Mathf.Sqrt(move.sqrMagnitude));
		}
		BloxyMobileInput.Move = move;
		BloxyMobileInput.SetLook(CF2Input.GetAxis("Mouse X") * LookGain, CF2Input.GetAxis("Mouse Y") * LookGain);

		directInteract = false;
		directUse = false;
		directPause = false;
		directLookBehind = false;
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
			if (t.phase == TouchPhase.Began && TouchInButton(runTb, t.position))
			{
				directRun = !directRun;
			}
			if (TouchInButton(interactTb, t.position)) directInteract = true;
			if (TouchInButton(useTb, t.position)) directUse = true;
			if (TouchInButton(lookBehindTb, t.position)) directLookBehind = true;
			if (TouchInButton(pauseTb, t.position)) directPause = true;
		}

		bool run = directRun || (runTb != null && runTb.Toggled());
		BloxyMobileInput.SetAction("Run", run);
		BloxyMobileInput.SetAction("Interact", directInteract || (interactTb != null && interactTb.Pressed()));
		BloxyMobileInput.SetAction("UseItem", directUse || (useTb != null && useTb.Pressed()));
		BloxyMobileInput.SetAction("LookBehind", directLookBehind || (lookBehindTb != null && lookBehindTb.Pressed()));
		BloxyMobileInput.SetAction("Pause", directPause || (pauseTb != null && pauseTb.Pressed()));
	}
}
