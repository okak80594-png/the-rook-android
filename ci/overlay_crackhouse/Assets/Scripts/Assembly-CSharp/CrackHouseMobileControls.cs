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
	private PlayerMovementScript pm;
	private GameControllerScript scaledGc;
	private Camera minimapCam;
	private Camera playerDisplayCam;
	private RenderTexture worldRT;
	private RawImage worldImage;
	private Canvas worldCanvas;
	private int worldRTW;
	private int worldRTH;
	private float nextCameraScan;
	private int minimapFrames;
	private float sceneLoadedAt;
	private bool uiScaledForScene;
	private bool unusedUnloadDone;
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();
	private readonly Dictionary<int, string> uiTouches = new Dictionary<int, string>();

	private void Awake()
	{
		BuildRig();
		SetupWorldDisplay();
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

		// Big white circle buttons, spaced so the rings never touch.
		// CF2-Rig scales by height (480 units tall), so spacing is in those units.
		SetCf2Button(useTb, 116f, -78f, 214f);
		SetCf2Button(interactTb, 116f, -78f, 82f);
		SetCf2Button(runTb, 116f, -210f, 82f);
		SetCf2Button(lookBehindTb, 116f, -342f, 82f);
		SetCf2PauseButton(pauseTb);
		if (panel != null) panel.InvalidateHierarchy();
	}

	private static void SetCf2Button(TouchButton tb, float size, float x, float y)
	{
		if (tb == null) return;
		RectTransform rt = tb.transform as RectTransform;
		if (rt == null) return;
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
		rt.anchorMin = new Vector2(1f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(72f, 72f);
		rt.anchoredPosition = new Vector2(-180f, -70f);
		rt.localScale = new Vector3(1.05f, 1.05f, 1f);
	}

	private void SetupWorldDisplay()
	{
		if (worldCanvas != null) return;
		GameObject cgo = new GameObject("CrackHouseWorldCanvas");
		cgo.transform.SetParent(transform, false);
		worldCanvas = cgo.AddComponent<Canvas>();
		worldCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
		worldCanvas.sortingOrder = -1000;
		worldCanvas.pixelPerfect = false;
		GameObject igo = new GameObject("WorldView");
		igo.transform.SetParent(cgo.transform, false);
		worldImage = igo.AddComponent<RawImage>();
		worldImage.raycastTarget = false;
		worldImage.color = Color.white;
		RectTransform rt = igo.GetComponent<RectTransform>();
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
		worldImage.enabled = false;
	}

	private void EnsureWorldRT()
	{
		int sw = Screen.width;
		int sh = Screen.height;
		if (sw <= 0 || sh <= 0) return;
		// Native resolution: textures stay sharp; other optimizations do the work.
		int w = Mathf.Max(320, sw);
		int h = Mathf.Max(180, sh);
		if (worldRT != null && (w != worldRTW || h != worldRTH))
		{
			ReleaseWorldRTCameras();
			worldRT.Release();
			Destroy(worldRT);
			worldRT = null;
			nextCameraScan = 0f;
		}
		if (worldRT == null)
		{
			worldRT = new RenderTexture(w, h, 24, RenderTextureFormat.Default);
			worldRT.name = "CrackHouseWorldRT";
			worldRT.filterMode = FilterMode.Bilinear;
			worldRT.useMipMap = false;
			worldRT.autoGenerateMips = false;
			worldRT.antiAliasing = 1;
			worldRT.Create();
			worldRTW = w;
			worldRTH = h;
		}
		if (worldImage != null)
		{
			if (worldImage.texture != worldRT) worldImage.texture = worldRT;
			if (!worldImage.enabled) worldImage.enabled = true;
		}
	}

	private void ReleaseWorldRTCameras()
	{
		Camera[] cams = Camera.allCameras;
		for (int i = 0; i < cams.Length; i++)
		{
			Camera c = cams[i];
			if (c != null && worldRT != null && c.targetTexture == worldRT)
			{
				c.targetTexture = null;
			}
		}
	}

	private void ScanWorldCameras()
	{
		if (Time.unscaledTime < nextCameraScan) return;
		nextCameraScan = Time.unscaledTime + 0.2f;
		if (worldRT == null) return;
		Camera[] cams = Camera.allCameras;
		for (int i = 0; i < cams.Length; i++)
		{
			Camera c = cams[i];
			if (c == null) continue;
			if (c.name == "CameraAboveLayer")
			{
				// Extra full-layer overlay pass; skip it on mobile.
				if (c.enabled) c.enabled = false;
				continue;
			}
			if (c == minimapCam || c == playerDisplayCam) continue;
			if (c.targetTexture == null)
			{
				c.targetTexture = worldRT;
				c.allowHDR = false;
				c.allowMSAA = false;
				c.useOcclusionCulling = false;
			}
			if (c.targetTexture == worldRT)
			{
				if (c.name == "Main Camera" && c.farClipPlane > 500f)
				{
					c.farClipPlane = 500f;
				}
			}
		}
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
		if (runTb != null)
		{
			Rect run = ButtonGuiRect(runTb, 1f);
			if (run.width > 0f && run.height > 0f)
			{
				return AboveGuiRect(run, 0.88f, 0.16f);
			}
		}
		Rect fallback = ButtonGuiRect(interactTb, 1f);
		if (fallback.width > 0f)
		{
			return AboveGuiRect(fallback, 1f, 0.18f);
		}
		float h = Screen.height * 0.09f;
		return new Rect(Screen.width - h * 2.2f, Screen.height - h * 2.4f, h * 1.5f, h);
	}

	private Rect TabRect()
	{
		// TAB goes above SPACE (the Use button), DROP above Run (L SHIFT).
		if (useTb != null)
		{
			Rect use = ButtonGuiRect(useTb, 1f);
			if (use.width > 0f && use.height > 0f)
			{
				return AboveGuiRect(use, 0.88f, 0.16f);
			}
		}
		if (interactTb != null)
		{
			Rect inter = ButtonGuiRect(interactTb, 1f);
			if (inter.width > 0f && inter.height > 0f)
			{
				return AboveGuiRect(inter, 1f, 0.18f);
			}
		}
		float h = Screen.height * 0.09f;
		return new Rect(Screen.width - h * 3.6f, Screen.height - h * 2.4f, h * 1.5f, h);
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
			nextCameraScan = 0f;
			minimapFrames = 0;
			sceneLoadedAt = Time.unscaledTime;
			uiScaledForScene = false;
			unusedUnloadDone = false;
		}

		EnsureWorldRT();
		ScanWorldCameras();
		if (!unusedUnloadDone && Time.unscaledTime >= sceneLoadedAt + 1.5f)
		{
			unusedUnloadDone = true;
			Resources.UnloadUnusedAssets();
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.25f;
			if (gc == null)
			{
				gc = GameControllerScript.current;
			}
			if (gc == null)
			{
				gc = FindObjectOfType<GameControllerScript>();
			}
			if (gc == null)
			{
				pm = FindObjectOfType<PlayerMovementScript>();
			}
			else
			{
				pm = null;
			}
			if (gc != null)
			{
				if (gc != scaledGc)
				{
					scaledGc = gc;
					EnlargeHud(gc);
				}
				minimapCam = gc.minimapCamera;
			}
			else
			{
				scaledGc = null;
				minimapCam = null;
			}
			if (playerDisplayCam == null)
			{
				Camera[] cams = FindObjectsOfType<Camera>();
				for (int ci = 0; ci < cams.Length; ci++)
				{
					if (cams[ci] != null && cams[ci].gameObject.name == "PlayerDisplayCamera")
					{
						playerDisplayCam = cams[ci];
						break;
					}
				}
			}
			else if (!playerDisplayCam.gameObject.activeInHierarchy)
			{
				playerDisplayCam = null;
			}
			bool show = gc != null || pm != null;
			if (!uiScaledForScene && show && Time.unscaledTime >= sceneLoadedAt + 0.35f)
			{
				uiScaledForScene = true;
				ScaleSceneUi();
			}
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

		if (!rigGo.activeSelf || panel == null)
		{
			return;
		}
		// Minimap is a static overview: render it a few times, then freeze it.
		// Player portrait only needs a low refresh rate.
		if (minimapCam != null)
		{
			if (minimapFrames < 6) minimapFrames++;
			bool on = minimapFrames <= 4;
			if (minimapCam.enabled != on) minimapCam.enabled = on;
		}
		if (playerDisplayCam != null)
		{
			bool on = (Time.frameCount % 20) == 0;
			if (playerDisplayCam.enabled != on) playerDisplayCam.enabled = on;
		}
		FeedTouches();
	}

	private void ScaleSceneUi()
	{
		try
		{
			Scene active = SceneManager.GetActiveScene();
			Canvas[] canvases = FindObjectsOfType<Canvas>();
			for (int i = 0; i < canvases.Length; i++)
			{
				Canvas cv = canvases[i];
				if (cv == null || cv == worldCanvas || cv == canvas) continue;
				if (!cv.gameObject.scene.IsValid() || cv.gameObject.scene != active) continue;
				if (cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
				if (!cv.isActiveAndEnabled || !cv.gameObject.activeInHierarchy) continue;
				float baseScale = cv.scaleFactor;
				if (baseScale <= 0.01f) baseScale = 1f;
				CanvasScaler scaler = cv.GetComponent<CanvasScaler>();
				if (scaler != null) scaler.enabled = false;
				cv.scaleFactor = baseScale * 1.3f;
			}
		}
		catch (System.Exception)
		{
		}
	}

	private static void EnlargeHud(GameControllerScript controller)
	{
		if (controller == null)
		{
			return;
		}
		if (controller.slots != null)
		{
			Transform t = controller.slots.transform;
			t.localScale = t.localScale * 0.62f;
		}
		if (controller.basicSlots != null)
		{
			Transform t = controller.basicSlots.transform;
			t.localScale = t.localScale * 0.62f;
		}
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
		Vector2 guiPos = new Vector2(screenPos.x, Screen.height - screenPos.y);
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
			Rect r = GetGuiRect(rt);
			// Generous touch area: slots are tiny on a phone screen.
			float padX = r.width * 0.22f;
			float padY = r.height * 0.35f;
			r = new Rect(r.xMin - padX, r.yMin - padY, r.width + padX * 2f, r.height + padY * 2f);
			if (r.Contains(guiPos))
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

		if (rigGo == null || !rigGo.activeSelf || panel == null)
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
