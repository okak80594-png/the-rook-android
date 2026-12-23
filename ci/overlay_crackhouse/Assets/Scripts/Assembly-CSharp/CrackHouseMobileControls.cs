using System.Collections.Generic;
using ControlFreak2;
using ControlFreak2.Internal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Control Freak 2 runtime bootstrap for Raldi's CrackHouse Modded.
// CF2-Rig prefab is used AS-IS. Adds touch bridged input, HUD slot taps and
// on-screen DROP / TAB buttons (IMGUI drawn, touch-zone handled).
[DefaultExecutionOrder(-10000)]
public sealed class CrackHouseMobileControls : MonoBehaviour
{
	private const float LookGain = 1.8f;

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
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();
	private readonly Dictionary<int, string> uiTouches = new Dictionary<int, string>();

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
		ReleaseTouches();
		CrackHouseMobileInput.ClearAll();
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
		pauseTb = GetButton(panelT, "Pause");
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

	private Rect TabRect()
	{
		float h = Screen.height * 0.095f;
		float w = h * 1.65f;
		float m = Screen.height * 0.025f;
		float gap = h * 0.18f;
		float x0 = (Screen.width - (w * 2f + gap)) * 0.5f;
		return new Rect(x0, m, w, h);
	}

	private Rect DropRect()
	{
		Rect tab = TabRect();
		return new Rect(tab.xMax + tab.height * 0.18f, tab.y, tab.width, tab.height);
	}

	private static bool ContainsGuiPoint(Rect guiRect, Vector2 touchPos)
	{
		Vector2 guiPos = new Vector2(touchPos.x, Screen.height - touchPos.y);
		return guiRect.Contains(guiPos);
	}

	private string FindUiButtonAt(Vector2 touchPos)
	{
		if (ContainsGuiPoint(TabRect(), touchPos))
		{
			return "Tab";
		}
		if (ContainsGuiPoint(DropRect(), touchPos))
		{
			return "Drop";
		}
		return null;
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
			return;
		}

		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			lastSceneHandle = handle;
			ReleaseTouches();
			CrackHouseMobileInput.ClearAll();
			directRun = false;
			directInteract = false;
			directUse = false;
			directPause = false;
			directLook = false;
			nextVisibilityPoll = 0f;
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.25f;
			gc = FindObjectOfType<GameControllerScript>();
			bool show = gc != null;
			if (rigGo.activeSelf != show)
			{
				if (!show)
				{
					ReleaseTouches();
					CrackHouseMobileInput.ClearAll();
				}
				rigGo.SetActive(show);
			}
		}

		if (!rigGo.activeSelf || panel == null || gc == null)
		{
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
				string uiBtn = FindUiButtonAt(t.position);
				if (uiBtn != null)
				{
					uiTouches[id] = uiBtn;
					continue;
				}
				int slot = FindSlotAt(t.position);
				if (slot >= 0)
				{
					slotTouches.Add(id);
					SelectSlot(gc, slot);
					continue;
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
		if (uiTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (KeyValuePair<int, string> kv in uiTouches)
			{
				if (!TouchIdAlive(kv.Key, tc))
				{
					staleTouches.Add(kv.Key);
				}
			}
			for (int i = 0; i < staleTouches.Count; i++)
			{
				uiTouches.Remove(staleTouches[i]);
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

	private int FindSlotAt(Vector2 screenPos)
	{
		if (gc == null || gc.itemSlot == null)
		{
			return -1;
		}
		int n = Mathf.Min(gc.itemSlot.Length, 10);
		for (int i = 0; i < n; i++)
		{
			Image slot = gc.itemSlot[i];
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

	private static void SelectSlot(GameControllerScript controller, int slotIndex)
	{
		if (controller == null || slotIndex < 0)
		{
			return;
		}
		if (controller.item != null && slotIndex >= controller.item.Length)
		{
			return;
		}
		controller.itemSelected = slotIndex;
		controller.UpdateItemSelection();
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

		if (rigGo == null || !rigGo.activeSelf || panel == null || gc == null)
		{
			CrackHouseMobileInput.SetMove(Vector2.zero);
			return;
		}

		Vector2 move = joystick != null ? joystick.GetVector() : new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		CrackHouseMobileInput.SetMove(move);
		CrackHouseMobileInput.LookDeltaX = CF2Input.GetAxis("Mouse X") * LookGain;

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
			if (TouchInButton(pauseTb, t.position)) directPause = true;
			if (TouchInButton(lookBehindTb, t.position)) directLook = true;
		}

		bool run = directRun || (runTb != null && runTb.Toggled());
		CrackHouseMobileInput.SetAction("Run", run);

		bool interact = directInteract || (interactTb != null && interactTb.Pressed());
		CrackHouseMobileInput.SetAction("Interact", interact);

		CrackHouseMobileInput.SetAction("Use", directUse || (useTb != null && useTb.Pressed()));
		CrackHouseMobileInput.SetAction("LookBehind", directLook || (lookBehindTb != null && lookBehindTb.Pressed()));
		CrackHouseMobileInput.SetAction("Pause", directPause || (pauseTb != null && pauseTb.Pressed()));
		CrackHouseMobileInput.SetAction("Drop", directDrop);
		CrackHouseMobileInput.SetAction("Tab", directTab);
	}

	private void OnGUI()
	{
		if (rigGo == null || !rigGo.activeSelf || gc == null)
		{
			return;
		}
		Rect tab = TabRect();
		Rect drop = DropRect();
		bool tabPressed = false;
		bool dropPressed = false;
		foreach (KeyValuePair<int, string> kv in uiTouches)
		{
			if (kv.Value == "Tab") tabPressed = true;
			else if (kv.Value == "Drop") dropPressed = true;
		}
		DrawButton(tab, "TAB", tabPressed);
		DrawButton(drop, "DROP", dropPressed);
	}

	private static GUIStyle labelStyle;
	private static int labelStyleSize;

	private static void DrawButton(Rect r, string text, bool pressed)
	{
		Color oldBg = GUI.backgroundColor;
		GUI.backgroundColor = pressed ? new Color(0.95f, 0.75f, 0.15f, 0.95f) : new Color(0.12f, 0.12f, 0.12f, 0.8f);
		GUI.Box(r, GUIContent.none);
		GUI.backgroundColor = oldBg;
		int size = Mathf.Max(12, Mathf.RoundToInt(r.height * 0.48f));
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
