using System.Collections.Generic;
using ControlFreak2;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Control Freak 2 runtime bootstrap for Daldi's House:
//  - uses the CF2 rig prefab (visible joystick, invisible full-screen drag
//    look trackpad and compact action buttons)
//  - adds visible ITEM (UseItem / right-click) and DROP buttons
//  - feeds Android touches into CF2's TouchControlPanel
//  - exposes five INVISIBLE item-slot touch zones on the right, aligned with
//    the original HUD item slots
//  - bridges CF2 axes/buttons to DaldiMobileInput for the restored scripts.
[DefaultExecutionOrder(-10000)]
public sealed class DaldiMobileControls : MonoBehaviour
{
	private const float LookGain = 0.35f; // ~35 deg per 4 cm swipe at sensitivity 2

	private GameObject rigGo;
	private InputRig rig;
	private TouchControlPanel panel;
	private RectTransform panelRect;
	private Canvas canvas;

	private TouchJoystick joystick;
	private TouchTrackPad trackPad;
	private TouchButton interactionTb;
	private TouchButton mirrorTb;
	private TouchButton runTb;
	private TouchButton pauseTb;
	private TouchButton useTb;
	private TouchButton dropTb;
	private readonly TouchButton[] itemTbs = new TouchButton[5];
	private readonly RectTransform[] itemRects = new RectTransform[5];

	private bool rigReady;
	private bool controlsAdded;
	private bool controlsReordered;
	private bool prevInteractPressed;
	private int lastSceneHandle = -999999;
	private float nextSlotsAlign;
	private float nextReorder;
	private float nextVisibilityPoll;
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();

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
		DaldiMobileInput.ClearAll();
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
			Debug.LogError("[Daldi-Mobile] Resources/CF2-Rig.prefab missing");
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
			canvasT.localPosition = Vector3.zero;
			canvasT.localRotation = Quaternion.identity;
			canvasT.localScale = Vector3.one;
			canvas = canvasT.GetComponent<Canvas>();
			if (canvas != null)
			{
				canvas.renderMode = RenderMode.ScreenSpaceOverlay;
				canvas.sortingOrder = 100;
			}
			CanvasScaler scaler = canvasT.GetComponent<CanvasScaler>();
			if (scaler != null)
			{
				scaler.enabled = true;
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				scaler.referenceResolution = new Vector2(480f, 270f);
				scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
				scaler.matchWidthOrHeight = 1f;
				scaler.referencePixelsPerUnit = 100f;
			}
		}

		Transform panelT = rigGo.transform.Find("CF2-Canvas/CF2-Panel");
		if (panelT == null)
		{
			Debug.LogError("[Daldi-Mobile] CF2-Panel missing");
			return;
		}
		panelRect = panelT as RectTransform;
		panel = panelT.GetComponent<TouchControlPanel>();
		TouchControlPanelUnityUiAddOn addon = panelT.GetComponent<TouchControlPanelUnityUiAddOn>();
		if (addon != null)
		{
			addon.enabled = false;
		}
		if (panel != null)
		{
			panel.InvalidateHierarchy();
		}
		rig = rigGo.GetComponent<InputRig>();
		if (rig == null)
		{
			rig = rigGo.GetComponentInParent<InputRig>();
		}

		joystick = FindControl<TouchJoystick>(panelT, "Joystick-Region/Joystick");
		if (joystick == null)
		{
			joystick = panelT.GetComponentInChildren<TouchJoystick>(true);
		}
		trackPad = panelT.GetComponentInChildren<TouchTrackPad>(true);
		interactionTb = GetButton(panelT, "Interaction");
		mirrorTb = GetButton(panelT, "Mirror");
		runTb = GetButton(panelT, "Run");
		pauseTb = GetButton(panelT, "Pause");

		SetupDaldiControls(panelT);
		ConfigureVisibleControls();
		ApplyCompactLayout();
		EnsureLookPadVisual();

		if (panel != null)
		{
			panel.InvalidateHierarchy();
		}
		ReorderControls();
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

	private void SetupDaldiControls(Transform panelT)
	{
		if (controlsAdded)
		{
			return;
		}
		controlsAdded = true;

		// Existing invisible item buttons: slots 1..3. Clone for slots 4..5.
		itemTbs[0] = GetButton(panelT, "Item0");
		itemTbs[1] = GetButton(panelT, "Item1");
		itemTbs[2] = GetButton(panelT, "Item2");
		TouchButton itemSource = itemTbs[0] != null ? itemTbs[0] : itemTbs[1];
		if (itemSource != null)
		{
			if (itemTbs[3] == null)
			{
				itemTbs[3] = CloneButton(itemSource, panelT, "Item3", Vector2.zero, new Vector2(34.65f, 36.38f), null);
			}
			if (itemTbs[4] == null)
			{
				itemTbs[4] = CloneButton(itemSource, panelT, "Item4", Vector2.zero, new Vector2(34.65f, 36.38f), null);
			}
		}
		for (int i = 0; i < itemTbs.Length; i++)
		{
			TouchButton tb = itemTbs[i];
			if (tb == null)
			{
				continue;
			}
			tb.toggle = false;
			tb.pressBinding.Clear();
			tb.pressBinding.Enable();
			itemRects[i] = tb.transform as RectTransform;
		}

		// Visible UseItem / Drop buttons cloned from the Interaction button.
		TouchButton visibleSource = interactionTb != null ? interactionTb : mirrorTb;
		if (visibleSource != null)
		{
			if (useTb == null)
			{
				useTb = CloneButton(visibleSource, panelT, "DaldiUseButton", new Vector2(-90f, 38f), new Vector2(42f, 42f), "ITEM");
			}
			if (dropTb == null)
			{
				dropTb = CloneButton(visibleSource, panelT, "DaldiDropButton", new Vector2(-136f, 38f), new Vector2(34f, 34f), "DROP");
			}
		}
	}

	private TouchButton CloneButton(TouchButton source, Transform parent, string name, Vector2 anchoredPos, Vector2 size, string labelText)
	{
		if (source == null || parent == null)
		{
			return null;
		}
		bool visibleButton = !string.IsNullOrEmpty(labelText);
		GameObject go = Instantiate(source.gameObject, parent);
		go.name = name;
		go.SetActive(true);
		RectTransform rt = go.GetComponent<RectTransform>();
		if (rt != null)
		{
			Vector2 anchor = visibleButton ? new Vector2(1f, 0f) : new Vector2(1f, 1f);
			rt.anchorMin = anchor;
			rt.anchorMax = anchor;
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = anchoredPos;
			rt.localScale = Vector3.one;
			rt.sizeDelta = size;
		}

		// Remove the old icon child (interaction cursor etc.).
		Transform icon = go.transform.Find(source.name + "-Sprite");
		if (icon == null && go.transform.childCount > 0)
		{
			icon = go.transform.GetChild(0);
		}
		if (icon != null)
		{
			icon.gameObject.SetActive(false);
		}

		TouchButton tb = go.GetComponent<TouchButton>();
		if (tb != null)
		{
			tb.toggle = false;
			tb.pressBinding.Clear();
			tb.pressBinding.Enable();
		}

		if (!string.IsNullOrEmpty(labelText))
		{
			GameObject labelGo = new GameObject("Label");
			labelGo.AddComponent<RectTransform>();
			labelGo.AddComponent<Text>();
			labelGo.transform.SetParent(go.transform, false);
			RectTransform lrt = (RectTransform)labelGo.transform;
			lrt.anchorMin = Vector2.zero;
			lrt.anchorMax = Vector2.one;
			lrt.offsetMin = Vector2.zero;
			lrt.offsetMax = Vector2.zero;
			lrt.localScale = Vector3.one;
			Text text = labelGo.GetComponent<Text>();
			text.font = GetUiFont();
			text.text = labelText;
			text.fontSize = Mathf.Clamp(Mathf.RoundToInt(size.x / 4f), 9, 14);
			text.fontStyle = FontStyle.Bold;
			text.alignment = TextAnchor.MiddleCenter;
			text.color = Color.white;
			text.raycastTarget = false;
			text.horizontalOverflow = HorizontalWrapMode.Overflow;
			text.verticalOverflow = VerticalWrapMode.Overflow;
			Shadow shadow = labelGo.AddComponent<Shadow>();
			shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
			shadow.effectDistance = new Vector2(0.8f, -0.8f);
		}
		if (visibleButton)
		{
			MakeAlwaysVisible(tb);
		}
		return tb;
	}

	private void ConfigureVisibleControls()
	{
		MakeAlwaysVisible(joystick);
		MakeAlwaysVisible(interactionTb);
		MakeAlwaysVisible(mirrorTb);
		MakeAlwaysVisible(runTb);
		MakeAlwaysVisible(pauseTb);
		MakeAlwaysVisible(useTb);
		MakeAlwaysVisible(dropTb);
	}

	private static void MakeAlwaysVisible(DynamicTouchControl control)
	{
		if (control == null)
		{
			return;
		}
		control.fadeOutWhenReleased = false;
		control.startFadedOut = false;
		control.fadeOutTargetAlpha = 1f;
		control.ResetControl();
	}

	private static Font GetUiFont()
	{
		Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		if (font == null)
		{
			font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		}
		return font;
	}

	private void EnsureLookPadVisual()
	{
		// Look is drag-anywhere: no visible LOOK pad or label.
		if (trackPad == null)
		{
			return;
		}
		Transform existing = trackPad.transform.Find("LookPadVisual");
		if (existing != null)
		{
			existing.gameObject.SetActive(false);
			Destroy(existing.gameObject);
		}
	}

	private void ApplyCompactLayout()
	{
		if (trackPad != null)
		{
			RectTransform trt = trackPad.transform as RectTransform;
			if (trt != null)
			{
				trt.anchorMin = Vector2.zero;
				trt.anchorMax = Vector2.one;
				trt.pivot = new Vector2(0.5f, 0.5f);
				trt.offsetMin = Vector2.zero;
				trt.offsetMax = Vector2.zero;
				trt.anchoredPosition = Vector2.zero;
				trt.sizeDelta = Vector2.zero;
				trt.localScale = Vector3.one;
			}
			// Larger depth loses hit-test against buttons/zones at depth 0.
			Vector3 lp = trackPad.transform.localPosition;
			lp.z = 5f;
			trackPad.transform.localPosition = lp;
		}

		Transform region = panel != null ? panel.transform.Find("Joystick-Region") : null;
		if (region != null)
		{
			SetRect(region as RectTransform, new Vector2(0f, 0f), new Vector2(50f, 50f), 84f);
			Transform joy = region.Find("Joystick");
			if (joy != null)
			{
				SetRect(joy as RectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, 84f);
			}
		}

		ResizeButtonVisuals(interactionTb, 42f, 30f, new Vector2(1f, 0f), new Vector2(-42f, 38f));
		ResizeButtonVisuals(useTb, 42f, 0f, new Vector2(1f, 0f), new Vector2(-90f, 38f));
		ResizeButtonVisuals(dropTb, 34f, 0f, new Vector2(1f, 0f), new Vector2(-136f, 38f));
		ResizeButtonVisuals(runTb, 32f, 27f, new Vector2(1f, 0f), new Vector2(-42f, 82f));
		ResizeButtonVisuals(mirrorTb, 32f, 27f, new Vector2(1f, 0f), new Vector2(-82f, 82f));
		ResizeButtonVisuals(pauseTb, 26f, 0f, new Vector2(0f, 1f), new Vector2(24f, -24f));
	}

	private static void SetRect(RectTransform rt, Vector2 anchor, Vector2 pos, float size)
	{
		if (rt == null)
		{
			return;
		}
		rt.anchorMin = anchor;
		rt.anchorMax = anchor;
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.anchoredPosition = pos;
		rt.sizeDelta = new Vector2(size, size);
		rt.localScale = Vector3.one;
	}

	private static void ResizeButtonVisuals(TouchButton tb, float size, float spriteSize, Vector2 anchor, Vector2 pos)
	{
		if (tb == null)
		{
			return;
		}
		SetRect(tb.transform as RectTransform, anchor, pos, size);
		Transform root = tb.transform;
		for (int i = 0; i < root.childCount; i++)
		{
			Transform ch = root.GetChild(i);
			if (ch == null || !ch.gameObject.activeSelf)
			{
				continue;
			}
			RectTransform crt = ch as RectTransform;
			if (crt == null || ch.name == "Label")
			{
				continue;
			}
			bool stretched = !Mathf.Approximately(crt.anchorMin.x, crt.anchorMax.x) || !Mathf.Approximately(crt.anchorMin.y, crt.anchorMax.y);
			if (stretched)
			{
				crt.offsetMin = Vector2.zero;
				crt.offsetMax = Vector2.zero;
				continue;
			}
			crt.anchorMin = new Vector2(0.5f, 0.5f);
			crt.anchorMax = new Vector2(0.5f, 0.5f);
			crt.pivot = new Vector2(0.5f, 0.5f);
			crt.anchoredPosition = Vector2.zero;
			float s = ch.name.EndsWith("-Sprite") ? (spriteSize > 0f ? spriteSize : size * 0.72f) : size;
			crt.sizeDelta = new Vector2(s, s);
			crt.localScale = Vector3.one;
		}
	}

	// Make sure the look trackpad is tested last so touches on visible buttons
	// and invisible item zones are not swallowed by it.
	private void ReorderControls()
	{
		if (panel == null)
		{
			return;
		}
		List<TouchControl> list = panel.GetControlList();
		if (list == null)
		{
			return;
		}
		TouchTrackPad tp = null;
		for (int i = 0; i < list.Count; i++)
		{
			TouchTrackPad p = list[i] as TouchTrackPad;
			if (p != null)
			{
				tp = p;
				list.RemoveAt(i);
				break;
			}
		}
		bool changed = tp != null;
		if (tp != null)
		{
			list.Add(tp);
		}
		TouchJoystick j = joystick;
		if (j != null && list.Contains(j))
		{
			list.Remove(j);
			list.Insert(0, j);
			changed = true;
		}
		if (changed)
		{
			controlsReordered = true;
		}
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
			ReleaseTouches();
			DaldiMobileInput.ClearAll();
			nextVisibilityPoll = 0f;
			nextSlotsAlign = 0f;
			controlsReordered = false;
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.25f;
			GameControllerScript gc = FindObjectOfType<GameControllerScript>();
			bool show = gc != null;
			if (rigGo.activeSelf != show)
			{
				if (!show)
				{
					ReleaseTouches();
					DaldiMobileInput.ClearAll();
				}
				rigGo.SetActive(show);
			}
		}

		if (!rigGo.activeSelf)
		{
			return;
		}

		if (!controlsReordered)
		{
			ReorderControls();
		}
		if (panel == null)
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
	}

	private void LateUpdate()
	{
		if (rigGo == null || !rigGo.activeSelf || panel == null)
		{
			return;
		}

		AlignItemZones();

		Vector2 move = new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		if (move.sqrMagnitude > 1f)
		{
			move.Normalize();
		}
		DaldiMobileInput.Move = move;
		DaldiMobileInput.LookDeltaX = CF2Input.GetAxis("Mouse X") * LookGain;

		bool run = runTb != null && runTb.Toggled();
		DaldiMobileInput.RunToggle = run;

		bool interact = interactionTb != null && interactionTb.Pressed();
		DaldiMobileInput.SetAction("Interact", interact);
		if (interact && !prevInteractPressed)
		{
			DaldiMobileInput.TriggerPrimaryClick();
		}
		prevInteractPressed = interact;

		DaldiMobileInput.SetAction("LookBehind", mirrorTb != null && mirrorTb.Pressed());
		DaldiMobileInput.SetAction("Pause", pauseTb != null && pauseTb.Pressed());
		DaldiMobileInput.SetAction("UseItem", useTb != null && useTb.Pressed());
		DaldiMobileInput.SetAction("Drop", dropTb != null && dropTb.Pressed());

		for (int i = 0; i < itemTbs.Length; i++)
		{
			TouchButton tb = itemTbs[i];
			if (tb != null && tb.JustPressed())
			{
				DaldiMobileInput.PressSlot(i);
			}
		}
	}

	private void AlignItemZones()
	{
		if (Time.unscaledTime < nextSlotsAlign)
		{
			return;
		}
		nextSlotsAlign = Time.unscaledTime + 0.5f;
		if (panelRect == null || canvas == null)
		{
			return;
		}
		GameControllerScript gc = FindObjectOfType<GameControllerScript>();
		if (gc == null || gc.itemSlot == null || gc.itemSlot.Length == 0)
		{
			return;
		}
		for (int i = 0; i < itemRects.Length; i++)
		{
			RectTransform zone = itemRects[i];
			if (zone == null)
			{
				continue;
			}
			RawImage slot = i < gc.itemSlot.Length ? gc.itemSlot[i] : null;
			if (slot == null)
			{
				continue;
			}
			RectTransform slotRt = slot.transform as RectTransform;
			if (slotRt == null)
			{
				continue;
			}
			Rect r = slotRt.rect;
			Vector3 worldMin = slotRt.TransformPoint(new Vector3(r.xMin, r.yMin, 0f));
			Vector3 worldMax = slotRt.TransformPoint(new Vector3(r.xMax, r.yMax, 0f));
			Vector3 worldMid = slotRt.TransformPoint(new Vector3(r.center.x, r.center.y, 0f));
			Vector3 localMin = panelRect.InverseTransformPoint(worldMin);
			Vector3 localMax = panelRect.InverseTransformPoint(worldMax);
			Vector3 localMid = panelRect.InverseTransformPoint(worldMid);
			Rect pr = panelRect.rect;
			Vector2 topRight = new Vector2(pr.xMax, pr.yMax);
			Vector2 offset = new Vector2(localMid.x - topRight.x, localMid.y - topRight.y);
			Vector2 size = new Vector2(Mathf.Abs(localMax.x - localMin.x), Mathf.Abs(localMax.y - localMin.y));
			if (size.x < 4f) size.x = 34.65f;
			if (size.y < 4f) size.y = 36.38f;
			zone.anchorMin = new Vector2(1f, 1f);
			zone.anchorMax = new Vector2(1f, 1f);
			zone.pivot = new Vector2(0.5f, 0.5f);
			zone.anchoredPosition = offset;
			zone.sizeDelta = size;
			Vector3 zlp = zone.localPosition;
			zlp.z = 0f;
			zone.localPosition = zlp;
		}
		if (!controlsReordered)
		{
			ReorderControls();
		}
	}
}
