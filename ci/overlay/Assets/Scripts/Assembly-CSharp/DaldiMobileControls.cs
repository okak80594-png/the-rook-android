using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime touch overlay: visible joystick, look pad and action buttons plus
// five INVISIBLE touch zones for selecting item slots 1-5.
[DefaultExecutionOrder(-10000)]
public sealed class DaldiMobileControls : MonoBehaviour
{
	private static Sprite circleSprite;
	private static Font uiFont;

	private GameObject canvasGo;
	private RectTransform canvasRt;
	private RectTransform joyBase;
	private RectTransform joyKnob;
	private RectTransform lookBase;
	private RectTransform lookKnob;

	private readonly RectTransform[] buttonRoots = new RectTransform[5];
	private readonly Image[] buttonFills = new Image[5];
	private readonly string[] buttonActions = new string[] { "UseItem", "Interact", null, "Pause", "Drop" };
	private readonly int[] buttonFingers = new int[] { -1, -1, -1, -1, -1 };
	private readonly RectTransform[] slotZones = new RectTransform[5];
	private readonly Color[] buttonBaseColors = new Color[5];

	private readonly Color buttonIdleColor = new Color(0.12f, 0.16f, 0.22f, 0.72f);
	private readonly Color buttonPressedColor = new Color(0.25f, 0.90f, 0.85f, 0.92f);
	private readonly Color runIdleColor = new Color(0.15f, 0.35f, 0.55f, 0.78f);
	private readonly Color runActiveColor = new Color(0.20f, 0.88f, 0.45f, 0.92f);

	private bool built;
	private bool canvasVisible;
	private float nextVisibilityCheck;
	private int lastSceneHandle = -999999;
	private int joyFinger = -1;
	private int lookFinger = -1;
	private Vector2 lookLastPos;

	private void Awake()
	{
		Build();
		SetCanvasVisible(false);
	}

	private void OnDisable()
	{
		ReleaseAll();
	}

	private void Update()
	{
		if (!built)
		{
			Build();
		}
		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			lastSceneHandle = handle;
			ReleaseAll();
			DaldiMobileInput.ClearAll();
		}
		if (Time.unscaledTime >= nextVisibilityCheck)
		{
			nextVisibilityCheck = Time.unscaledTime + 0.4f;
			GameControllerScript gc = FindObjectOfType<GameControllerScript>();
			bool show = gc != null;
			if (show != canvasVisible)
			{
				SetCanvasVisible(show);
			}
		}
		if (!canvasVisible)
		{
			return;
		}
		ProcessTouches();
		RefreshRunButton();
	}

	public void ReleaseAll()
	{
		joyFinger = -1;
		lookFinger = -1;
		for (int i = 0; i < buttonFingers.Length; i++)
		{
			if (buttonFingers[i] >= 0 && i != 2)
			{
				DaldiMobileInput.SetAction(buttonActions[i], false);
			}
			buttonFingers[i] = -1;
			RefreshButtonVisual(i);
		}
		DaldiMobileInput.Move = Vector2.zero;
		DaldiMobileInput.LookDeltaX = 0f;
		if (joyKnob != null) joyKnob.anchoredPosition = Vector2.zero;
		if (lookKnob != null) lookKnob.anchoredPosition = Vector2.zero;
	}

	private void SetCanvasVisible(bool show)
	{
		canvasVisible = show;
		if (!show)
		{
			ReleaseAll();
		}
		if (canvasGo != null && canvasGo.activeSelf != show)
		{
			canvasGo.SetActive(show);
		}
	}

	private void Build()
	{
		if (built)
		{
			return;
		}
		built = true;
		if (circleSprite == null)
		{
			circleSprite = MakeCircleSprite();
		}
		if (uiFont == null)
		{
			uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
		}

		canvasGo = new GameObject("DaldiMobileControlsCanvas", new Type[] { typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler) });
		canvasGo.transform.SetParent(transform, false);
		canvasGo.layer = 5;
		canvasRt = canvasGo.GetComponent<RectTransform>();
		canvasRt.anchorMin = Vector2.zero;
		canvasRt.anchorMax = Vector2.one;
		canvasRt.offsetMin = Vector2.zero;
		canvasRt.offsetMax = Vector2.zero;
		Canvas canvas = canvasGo.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 300;
		CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1280f, 720f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;
		scaler.referencePixelsPerUnit = 100f;
		Transform root = canvasGo.transform;

		// ---------------- visible joystick (bottom-left)
		joyBase = CreateCircle("JoystickBase", root, new Vector2(0f, 0f), new Vector2(160f, 150f), 200f, new Color(0.85f, 0.95f, 1f, 0.32f));
		CreateCircle("JoystickBaseFill", joyBase, new Vector2(0.5f, 0.5f), Vector2.zero, 188f, new Color(0.07f, 0.10f, 0.14f, 0.50f));
		joyKnob = CreateCircle("JoystickKnob", joyBase, new Vector2(0.5f, 0.5f), Vector2.zero, 78f, new Color(0.72f, 0.90f, 1f, 0.82f));
		CreateCircle("JoystickKnobCore", joyKnob, new Vector2(0.5f, 0.5f), Vector2.zero, 42f, new Color(0.22f, 0.42f, 0.58f, 0.85f));

		// ---------------- visible look pad (bottom-right)
		lookBase = CreateCircle("LookPad", root, new Vector2(1f, 0f), new Vector2(-158f, 148f), 178f, new Color(0.85f, 0.95f, 1f, 0.26f));
		CreateCircle("LookPadFill", lookBase, new Vector2(0.5f, 0.5f), Vector2.zero, 166f, new Color(0.07f, 0.10f, 0.14f, 0.36f));
		AddLabel(lookBase, "LOOK", 15, new Color(1f, 1f, 1f, 0.50f));
		lookKnob = CreateCircle("LookKnob", lookBase, new Vector2(0.5f, 0.5f), Vector2.zero, 64f, new Color(0.72f, 0.90f, 1f, 0.55f));

		// ---------------- visible action buttons
		buttonRoots[0] = CreateButton("ItemUseButton", root, new Vector2(1f, 0f), new Vector2(-348f, 112f), 98f, "ITEM", 21);
		buttonRoots[1] = CreateButton("InteractButton", root, new Vector2(1f, 0f), new Vector2(-348f, 236f), 88f, "USE", 22);
		buttonRoots[2] = CreateButton("RunButton", root, new Vector2(1f, 0f), new Vector2(-472f, 186f), 78f, "RUN", 20);
		buttonRoots[4] = CreateButton("DropButton", root, new Vector2(1f, 0f), new Vector2(-472f, 82f), 74f, "DROP", 15);
		buttonRoots[3] = CreateButton("PauseButton", root, new Vector2(1f, 1f), new Vector2(-62f, -62f), 62f, "II", 24);

		// ---------------- INVISIBLE item slot zones 1..5 (bottom center)
		for (int i = 0; i < slotZones.Length; i++)
		{
			GameObject zone = new GameObject("SlotTouchZone" + (i + 1), new Type[] { typeof(RectTransform) });
			zone.transform.SetParent(root, false);
			zone.layer = 5;
			RectTransform zr = zone.GetComponent<RectTransform>();
			zr.anchorMin = new Vector2(0.5f, 0f);
			zr.anchorMax = new Vector2(0.5f, 0f);
			zr.pivot = new Vector2(0.5f, 0.5f);
			zr.anchoredPosition = new Vector2((i - 2) * 100f - 30f, 58f);
			zr.sizeDelta = new Vector2(96f, 88f);
			slotZones[i] = zr;
		}
	}

	private RectTransform CreateCircle(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, Color color)
	{
		GameObject go = new GameObject(name, new Type[] { typeof(RectTransform) });
		go.transform.SetParent(parent, false);
		go.layer = 5;
		RectTransform rt = go.GetComponent<RectTransform>();
		rt.anchorMin = anchor;
		rt.anchorMax = anchor;
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.anchoredPosition = pos;
		rt.sizeDelta = new Vector2(size, size);
		rt.localScale = Vector3.one;
		Image img = go.AddComponent<Image>();
		img.sprite = circleSprite;
		img.type = Image.Type.Simple;
		img.color = color;
		img.raycastTarget = false;
		return rt;
	}

	private RectTransform CreateButton(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, string text, int fontSize)
	{
		int idx = -1;
		for (int i = 0; i < buttonActions.Length; i++)
		{
			if ((name == "ItemUseButton" && i == 0) || (name == "InteractButton" && i == 1) ||
				(name == "RunButton" && i == 2) || (name == "PauseButton" && i == 3) ||
				(name == "DropButton" && i == 4))
			{
				idx = i;
				break;
			}
		}
		RectTransform outer = CreateCircle(name, parent, anchor, pos, size, new Color(0.85f, 0.95f, 1f, 0.42f));
		RectTransform inner = CreateCircle(name + "Fill", outer, new Vector2(0.5f, 0.5f), Vector2.zero, size - 6f, buttonIdleColor);
		AddLabel(outer, text, fontSize, Color.white);
		if (idx >= 0)
		{
			buttonFills[idx] = inner.GetComponent<Image>();
			buttonBaseColors[idx] = buttonIdleColor;
		}
		return outer;
	}

	private void AddLabel(RectTransform parent, string text, int fontSize, Color color)
	{
		GameObject go = new GameObject("Label", new Type[] { typeof(RectTransform) });
		go.transform.SetParent(parent, false);
		go.layer = 5;
		RectTransform rt = go.GetComponent<RectTransform>();
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
		rt.localScale = Vector3.one;
		Text label = go.AddComponent<Text>();
		label.font = uiFont;
		label.text = text;
		label.fontSize = fontSize;
		label.fontStyle = FontStyle.Bold;
		label.alignment = TextAnchor.MiddleCenter;
		label.color = color;
		label.raycastTarget = false;
		label.horizontalOverflow = HorizontalWrapMode.Overflow;
		label.verticalOverflow = VerticalWrapMode.Overflow;
		Shadow shadow = go.AddComponent<Shadow>();
		shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
		shadow.effectDistance = new Vector2(1.3f, -1.3f);
	}

	private static Sprite MakeCircleSprite()
	{
		int n = 64;
		Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
		tex.name = "DaldiCircleSprite";
		tex.filterMode = FilterMode.Bilinear;
		tex.wrapMode = TextureWrapMode.Clamp;
		Color32[] pixels = new Color32[n * n];
		float radius = n * 0.5f - 1f;
		for (int y = 0; y < n; y++)
		{
			for (int x = 0; x < n; x++)
			{
				float dx = x + 0.5f - n * 0.5f;
				float dy = y + 0.5f - n * 0.5f;
				float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
				pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
			}
		}
		tex.SetPixels32(pixels);
		tex.Apply();
		return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
	}

	private void ProcessTouches()
	{
		int count = Input.touchCount;
		for (int i = 0; i < count; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				OnTouchBegan(t.fingerId, t.position);
			}
			else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
			{
				OnTouchMoved(t.fingerId, t.position);
			}
			else
			{
				OnTouchEnded(t.fingerId);
			}
		}
	}

	private void OnTouchBegan(int fingerId, Vector2 pos)
	{
		if (joyFinger < 0 && HitCircle(joyBase, pos))
		{
			joyFinger = fingerId;
			UpdateJoystick(pos);
			return;
		}
		if (lookFinger < 0 && HitCircle(lookBase, pos))
		{
			lookFinger = fingerId;
			lookLastPos = pos;
			UpdateLookKnob(pos);
			return;
		}
		for (int i = 0; i < buttonRoots.Length; i++)
		{
			if (buttonFingers[i] < 0 && HitRect(buttonRoots[i], pos, 12f))
			{
				PressButton(i, fingerId);
				return;
			}
		}
		for (int i = 0; i < slotZones.Length; i++)
		{
			if (HitRect(slotZones[i], pos, 0f))
			{
				DaldiMobileInput.PressSlot(i);
				return;
			}
		}
	}

	private void PressButton(int index, int fingerId)
	{
		buttonFingers[index] = fingerId;
		if (index == 2)
		{
			DaldiMobileInput.RunToggle = !DaldiMobileInput.RunToggle;
			RefreshButtonVisual(index);
			return;
		}
		if (index == 1)
		{
			DaldiMobileInput.SetAction("Interact", true);
			DaldiMobileInput.TriggerPrimaryClick();
		}
		else
		{
			DaldiMobileInput.SetAction(buttonActions[index], true);
		}
		RefreshButtonVisual(index);
	}

	private void OnTouchMoved(int fingerId, Vector2 pos)
	{
		if (fingerId == joyFinger)
		{
			UpdateJoystick(pos);
			return;
		}
		if (fingerId == lookFinger)
		{
			DaldiMobileInput.LookDeltaX += pos.x - lookLastPos.x;
			lookLastPos = pos;
			UpdateLookKnob(pos);
		}
	}

	private void OnTouchEnded(int fingerId)
	{
		if (fingerId == joyFinger)
		{
			joyFinger = -1;
			DaldiMobileInput.Move = Vector2.zero;
			if (joyKnob != null) joyKnob.anchoredPosition = Vector2.zero;
		}
		if (fingerId == lookFinger)
		{
			lookFinger = -1;
			if (lookKnob != null) lookKnob.anchoredPosition = Vector2.zero;
		}
		for (int i = 0; i < buttonFingers.Length; i++)
		{
			if (buttonFingers[i] == fingerId)
			{
				buttonFingers[i] = -1;
				if (i == 1)
				{
					DaldiMobileInput.SetAction("Interact", false);
				}
				else if (i != 2)
				{
					DaldiMobileInput.SetAction(buttonActions[i], false);
				}
				RefreshButtonVisual(i);
			}
		}
	}

	private void UpdateJoystick(Vector2 screenPos)
	{
		if (joyBase == null || joyKnob == null)
		{
			return;
		}
		Vector2 local;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(joyBase, screenPos, null, out local))
		{
			return;
		}
		float radius = Mathf.Min(joyBase.rect.width, joyBase.rect.height) * 0.5f;
		if (radius <= 0.01f) return;
		Vector2 v = local / radius;
		if (v.magnitude > 1f)
		{
			v.Normalize();
		}
		if (v.magnitude < 0.08f)
		{
			v = Vector2.zero;
		}
		DaldiMobileInput.Move = v;
		joyKnob.anchoredPosition = v * (radius * 0.55f);
	}

	private void UpdateLookKnob(Vector2 screenPos)
	{
		if (lookBase == null || lookKnob == null)
		{
			return;
		}
		Vector2 local;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(lookBase, screenPos, null, out local))
		{
			return;
		}
		float radius = Mathf.Min(lookBase.rect.width, lookBase.rect.height) * 0.5f;
		if (radius <= 0.01f) return;
		Vector2 v = local / radius;
		if (v.magnitude > 0.48f)
		{
			v = v.normalized * 0.48f;
		}
		lookKnob.anchoredPosition = v * radius;
	}

	private bool HitCircle(RectTransform rt, Vector2 screenPos)
	{
		if (rt == null || !rt.gameObject.activeInHierarchy)
		{
			return false;
		}
		Vector2 local;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, null, out local))
		{
			return false;
		}
		float radius = Mathf.Min(rt.rect.width, rt.rect.height) * 0.5f + 26f;
		return local.sqrMagnitude <= radius * radius;
	}

	private static bool HitRect(RectTransform rt, Vector2 screenPos, float pad)
	{
		if (rt == null || !rt.gameObject.activeInHierarchy)
		{
			return false;
		}
		Vector2 local;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, null, out local))
		{
			return false;
		}
		Rect r = rt.rect;
		return local.x >= r.xMin - pad && local.x <= r.xMax + pad &&
			local.y >= r.yMin - pad && local.y <= r.yMax + pad;
	}

	private void RefreshRunButton()
	{
		if (buttonFills[2] == null)
		{
			return;
		}
		Image fill = buttonFills[2];
		Color target = DaldiMobileInput.RunToggle ? runActiveColor : runIdleColor;
		if (fill.color != target)
		{
			fill.color = target;
		}
	}

	private void RefreshButtonVisual(int index)
	{
		if (index < 0 || index >= buttonFills.Length || buttonFills[index] == null)
		{
			return;
		}
		Color c;
		if (index == 2)
		{
			c = DaldiMobileInput.RunToggle ? runActiveColor : runIdleColor;
		}
		else
		{
			c = buttonFingers[index] >= 0 ? buttonPressedColor : buttonIdleColor;
		}
		buttonFills[index].color = c;
	}
}
