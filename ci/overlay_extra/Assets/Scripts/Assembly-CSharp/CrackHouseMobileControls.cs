using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Minimal mobile touch layer for Raldi's CrackHouse Extra:
// all CF2 controls (joystick, touchpad, hand/run/use/pause buttons) are gone.
// The only on-screen control is a TAB button in the bottom-right corner.
// HUD item slots 1-5 are tappable using their exact HUD rectangles.
[DefaultExecutionOrder(-10000)]
public sealed class CrackHouseMobileControls : MonoBehaviour
{
	private const float TabSizeFraction = 0.115f;
	private const float TabMarginFraction = 0.025f;
	private const float CheatListScale = 1.6f;

	private readonly HashSet<int> uiTouches = new HashSet<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();

	private GameControllerScript gc;
	private ItemManager cachedIm;
	private float nextPoll;
	private bool tabPulse;

	private void OnDisable()
	{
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
	}

	private void ReleaseTouches()
	{
		uiTouches.Clear();
		slotTouches.Clear();
		tabPulse = false;
	}

	private Rect TabRect()
	{
		float size = Mathf.Clamp(Screen.height * TabSizeFraction, 64f, 220f);
		float margin = Mathf.Max(12f, Screen.height * TabMarginFraction);
		return new Rect(Screen.width - size - margin, Screen.height - size - margin, size, size);
	}

	private static bool ContainsGuiPoint(Rect guiRect, Vector2 touchPos)
	{
		return guiRect.Contains(new Vector2(touchPos.x, Screen.height - touchPos.y));
	}

	private void Update()
	{
		// Touch UI must still receive a mouse position (menus, file browser,
		// color picker) even though gameplay touch controls are removed.
		UpdateMousePosition();

		if (Time.unscaledTime >= nextPoll)
		{
			nextPoll = Time.unscaledTime + 0.25f;
			if (gc == null || !gc.gameObject.scene.IsValid() || gc.gameObject.scene != SceneManager.GetActiveScene())
			{
				gc = GameControllerScript.current;
				if (gc == null) gc = CrackHouseFastFind.CachedGameController();
				cachedIm = null;
			}
			if (gc != null && gc.itemManager != null) cachedIm = gc.itemManager;
			ScaleCheatList();
		}

		int tc = Input.touchCount;
		Rect tab = TabRect();
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			int id = t.fingerId;
			if (t.phase == TouchPhase.Began)
			{
				CrackHouseMobileInput.PressAnyKey();
				if (gc != null)
				{
					if (ContainsGuiPoint(tab, t.position))
					{
						uiTouches.Add(id);
						tabPulse = true;
						continue;
					}
					int slot = FindSlotAt(t.position);
					if (slot >= 0)
					{
						slotTouches.Add(id);
						SelectSlot(ResolveItemManager(), slot);
						continue;
					}
				}
			}
			else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
			{
				uiTouches.Remove(id);
				slotTouches.Remove(id);
			}
		}

		if (uiTouches.Count > 0 || slotTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (int id in uiTouches)
			{
				if (!TouchIdAlive(id, tc)) staleTouches.Add(id);
			}
			for (int i = 0; i < staleTouches.Count; i++) uiTouches.Remove(staleTouches[i]);
			staleTouches.Clear();
			foreach (int id in slotTouches)
			{
				if (!TouchIdAlive(id, tc)) staleTouches.Add(id);
			}
			for (int i = 0; i < staleTouches.Count; i++) slotTouches.Remove(staleTouches[i]);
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

	private void LateUpdate()
	{
		CrackHouseMobileInput.BeginFrame();
		CrackHouseMobileInput.SetMove(Vector2.zero);
		CrackHouseMobileInput.LookDeltaX = 0f;
		CrackHouseMobileInput.LookDeltaY = 0f;
		bool tabHeld = uiTouches.Count > 0 || tabPulse;
		tabPulse = false;
		CrackHouseMobileInput.SetAction("Tab", tabHeld);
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

	private static void UpdateMousePosition()
	{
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

	private ItemManager ResolveItemManager()
	{
		if (gc != null && gc.itemManager != null) return gc.itemManager;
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

	private void OnGUI()
	{
		if (gc == null) return;
		bool pressed = uiTouches.Count > 0;
		Rect tab = TabRect();
		DrawButton(tab, "TAB", pressed);
	}

	private static GUIStyle labelStyle;
	private static int labelStyleSize;

	private static void DrawButton(Rect r, string text, bool pressed)
	{
		Color oldBg = GUI.backgroundColor;
		GUI.backgroundColor = pressed ? new Color(0.95f, 0.75f, 0.15f, 0.95f) : new Color(0.12f, 0.12f, 0.12f, 0.8f);
		GUI.Box(r, GUIContent.none);
		GUI.backgroundColor = oldBg;
		int size = Mathf.Max(14, Mathf.RoundToInt(r.height * 0.38f));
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
