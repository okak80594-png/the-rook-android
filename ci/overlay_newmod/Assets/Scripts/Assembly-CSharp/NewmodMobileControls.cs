using System.Collections.Generic;
using BaldiMobileControls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mobile bootstrap for the Newmod Android port using the original Baldi
// controls layout (Baldi Mobile Controls prefab, normal size). Touch input is
// bridged into the game via NewmodMobileInput; no CF2 / Rewired dependency.
[DefaultExecutionOrder(-10000)]
public sealed class NewmodMobileControls : MonoBehaviour
{
	// Degrees of camera rotation per centimetre of swipe at the default
	// MouseSensitivity slider value (200). The slider scales this linearly,
	// so the settings slider stays fully functional.
	private const float DefaultDegreesPerCm = 20f;
	private const float DefaultSliderValue = 200f;
	// The pause button is placed outside the HUD item slots with this gap
	// (in scaled-controls local units, roughly screen pixels).
	private const float HudGap = 14f;

	public static bool GameplayControlsActive { get; private set; }

	private GameObject rigGo;
	private BaldiTouchControls controls;
	private bool rigReady;
	private bool runToggle;
	private int lastSceneHandle = -999999;
	private float nextVisibilityPoll;
	private float nextEventSystemCheck;
	private float lookScale = -1f;
	private GameControllerScript gc;

	private readonly RectTransform[] slotButtons = new RectTransform[3];
	private RectTransform pauseRect;
	private Vector2 pauseSize = new Vector2(30f, 30f);
	private readonly List<RectTransform> slotSources = new List<RectTransform>();
	private readonly Vector3[] worldCorners = new Vector3[4];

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
		runToggle = false;
		NewmodMobileInput.ClearAll();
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
		NewmodMobileInput.ClearAll();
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
			Debug.LogError("[Newmod-Mobile] Resources/BaldiMobileControls.prefab missing");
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
			Debug.LogError("[Newmod-Mobile] BaldiTouchControls component missing");
			return;
		}
		controls.RunPressed += OnRunPressed;
		controls.ItemSlotPressed += OnItemSlotPressed;
		controls.SetItemSlotsInvisible(true);
		controls.SetRunActive(false);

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
		if (gc != null)
		{
			gc.SelectItemSlot(slot - 1);
		}
	}

	private float LookScale()
	{
		if (lookScale < 0f)
		{
			float dpi = Screen.dpi;
			if (dpi < 40f) dpi = 320f;
			float dpcm = dpi / 2.54f;
			lookScale = (DefaultDegreesPerCm / dpcm) / DefaultSliderValue;
			if (lookScale <= 0f) lookScale = 0.0006f;
		}
		return lookScale;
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
				NewmodMobileInput.PressAnyKey();
				break;
			}
		}
		if (tc == 0 && Input.GetMouseButtonDown(0))
		{
			NewmodMobileInput.PressAnyKey();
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
			NewmodMobileInput.ClearAll();
			gc = null;
			nextVisibilityPoll = 0f;
			runToggle = false;
			if (controls != null) controls.SetRunActive(false);
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.2f;
			if (gc == null)
			{
				gc = Object.FindObjectOfType<GameControllerScript>();
			}
		}

		bool allowed = gc != null && gc.NewmodControlsAllowed();
		bool wantRig = allowed && Time.timeScale > 0f;
		if (rigGo.activeSelf != wantRig)
		{
			if (!wantRig)
			{
				NewmodMobileInput.ClearAll();
				NewmodMobileInput.SetMove(Vector2.zero);
				runToggle = false;
				if (controls != null) controls.SetRunActive(false);
			}
			rigGo.SetActive(wantRig);
		}
		GameplayControlsActive = wantRig && rigGo.activeSelf;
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
		GameObject esgo = new GameObject("NewmodEventSystem");
		Object.DontDestroyOnLoad(esgo);
		esgo.AddComponent<EventSystem>();
		esgo.AddComponent<StandaloneInputModule>();
	}

	private void LateUpdate()
	{
		NewmodMobileInput.BeginFrame();

		bool active = rigGo != null && rigGo.activeSelf && controls != null;
		if (active)
		{
			NewmodMobileInput.SetMove(controls.Move);
			NewmodMobileInput.LookDeltaX = controls.LookDelta.x * LookScale();
			NewmodMobileInput.SetAction("Run", runToggle);
			NewmodMobileInput.SetAction("Interact", controls.InteractHeld);
			NewmodMobileInput.SetAction("Use", controls.ItemHeld);
			NewmodMobileInput.SetAction("Space", controls.LookHeld);
			NewmodMobileInput.SetAction("Pause", controls.PauseHeld);
			if (controls.RunActive != runToggle) controls.SetRunActive(runToggle);
			AlignHudControls();
		}
		else
		{
			NewmodMobileInput.SetMove(Vector2.zero);
			NewmodMobileInput.LookDeltaX = 0f;
			NewmodMobileInput.SetAction("Run", false);
			NewmodMobileInput.SetAction("Interact", false);
			NewmodMobileInput.SetAction("Use", false);
			NewmodMobileInput.SetAction("Space", false);
			NewmodMobileInput.SetAction("Pause", false);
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
		RawImage[] hudSlots = gc.itemSlot;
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

		// 2) Pause button sits completely outside the union of the HUD slots.
		if (pauseRect == null) return;
		RectTransform pauseParent = pauseRect.parent as RectTransform;
		if (pauseParent == null) return;
		RectTransform defaultParent = pauseParent;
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
		if (!haveUnion)
		{
			return;
		}
		Rect pr = pauseParent.rect;
		float pxMin = -pauseParent.pivot.x * pr.width;
		float pxMax = pxMin + pr.width;
		float pyMin = -pauseParent.pivot.y * pr.height;
		float pyMax = pyMin + pr.height;

		float cx = uMax.x - pauseSize.x * 0.5f;
		float cy = uMin.y - HudGap - pauseSize.y * 0.5f;
		if (cy - pauseSize.y * 0.5f < pyMin + 4f)
		{
			// No room below the HUD slots: place to the left of them instead.
			cx = uMin.x - HudGap - pauseSize.x * 0.5f;
			cy = uMax.y - pauseSize.y * 0.5f;
		}
		if (cx - pauseSize.x * 0.5f < pxMin + 4f) cx = pxMin + 4f + pauseSize.x * 0.5f;
		if (cx + pauseSize.x * 0.5f > pxMax - 4f) cx = pxMax - 4f - pauseSize.x * 0.5f;
		if (cy - pauseSize.y * 0.5f < pyMin + 4f) cy = pyMin + 4f + pauseSize.y * 0.5f;
		if (cy + pauseSize.y * 0.5f > pyMax - 4f) cy = pyMax - 4f - pauseSize.y * 0.5f;
		PlaceButton(pauseRect, pauseParent, new Vector2(cx, cy), pauseSize);
	}
}
