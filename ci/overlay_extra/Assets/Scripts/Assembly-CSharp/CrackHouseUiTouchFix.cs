using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Touch safety net for uGUI menus:
//  - Extra's buttons have their own Image disabled (only TMP labels raycast)
//    and overlay canvases can put invisible transition panels over the menu.
//  - On a clean tap, if the top raycast target is not inside a uGUI Selectable,
//    find the topmost interactable Button whose RectTransform contains the tap
//    and invoke it. Normal uGUI clicks on buttons/controls are left untouched
//    so nothing is fired twice.
[DefaultExecutionOrder(500)]
public sealed class CrackHouseUiTouchFix : MonoBehaviour
{
	private bool tracking;
	private int fingerId = -1;
	private Vector2 startPos;
	private float startTime;
	private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
	private PointerEventData pointerData;

	private void Update()
	{
		// Gameplay has its own CF2 controls / HUD slot hit boxes; don't run
		// the uGUI menu tap fallback (and don't scan scene Buttons) there.
		if (CrackHouseMobileControls.GameplayControlsActive)
		{
			tracking = false;
			fingerId = -1;
			return;
		}
		if (UnityEngine.Input.touchCount == 0)
		{
			tracking = false;
			fingerId = -1;
			return;
		}
		for (int i = 0; i < UnityEngine.Input.touchCount; i++)
		{
			Touch t = UnityEngine.Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				if (!tracking)
				{
					tracking = true;
					fingerId = t.fingerId;
					startPos = t.position;
					startTime = Time.unscaledTime;
				}
				else if (t.fingerId != fingerId)
				{
					// second finger: not a menu click
					tracking = false;
					fingerId = -1;
				}
			}
			else if (tracking && t.fingerId == fingerId)
			{
				if (t.phase == TouchPhase.Moved)
				{
					if ((t.position - startPos).sqrMagnitude > 1600f)
					{
						tracking = false;
						fingerId = -1;
					}
				}
				else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					bool ok = t.phase == TouchPhase.Ended
						&& (t.position - startPos).sqrMagnitude <= 1600f
						&& Time.unscaledTime - startTime <= 0.7f;
					Vector2 pos = t.position;
					tracking = false;
					fingerId = -1;
					if (ok)
					{
						HandleTap(pos);
					}
				}
			}
		}
	}

	private void HandleTap(Vector2 pos)
	{
		EventSystem es = EventSystem.current;
		if (es == null) return;
		if (pointerData == null)
		{
			pointerData = new PointerEventData(es);
		}
		pointerData.position = pos;
		pointerData.delta = Vector2.zero;
		raycastResults.Clear();
		es.RaycastAll(pointerData, raycastResults);
		for (int i = 0; i < raycastResults.Count; i++)
		{
			GameObject go = raycastResults[i].gameObject;
			if (go == null || !go.activeInHierarchy) continue;
			if (go.GetComponentInParent<Selectable>() != null)
			{
				// real uGUI control is on top -> let the input module handle it
				return;
			}
			break;
		}
		Button b = FindButtonUnder(pos);
		if (b != null)
		{
			CrackHouseCrashGuard.Note("ui fallback click: " + b.name);
			try
			{
				b.onClick.Invoke();
			}
			catch (System.Exception)
			{
			}
		}
	}

	private Button FindButtonUnder(Vector2 pos)
	{
		Scene active = SceneManager.GetActiveScene();
		if (!active.IsValid() || !active.isLoaded) return null;
		Button best = null;
		int bestOrder = int.MinValue;
		Transform bestRoot = null;
		GameObject[] roots = active.GetRootGameObjects();
		for (int r = 0; r < roots.Length; r++)
		{
			GameObject root = roots[r];
			if (root == null) continue;
			Canvas[] canvases = root.GetComponentsInChildren<Canvas>(false);
			for (int ci = 0; ci < canvases.Length; ci++)
			{
				Canvas c = canvases[ci];
				if (c == null || !c.isRootCanvas) continue;
				if (!c.gameObject.activeInHierarchy) continue;
				Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
				Button[] buttons = c.GetComponentsInChildren<Button>(false);
				for (int bi = 0; bi < buttons.Length; bi++)
				{
					Button btn = buttons[bi];
					if (btn == null || !btn.gameObject.activeInHierarchy || !btn.IsInteractable()) continue;
					RectTransform rt = btn.transform as RectTransform;
					if (rt == null) continue;
					if (!RectTransformUtility.RectangleContainsScreenPoint(rt, pos, cam)) continue;
					int order = c.sortingOrder;
					bool take = false;
					if (best == null || order > bestOrder)
					{
						take = true;
					}
					else if (order == bestOrder)
					{
						Transform btnCanvasRoot = c.transform;
						if (bestRoot != btnCanvasRoot)
						{
							take = true;
						}
						else
						{
							take = IsLater(btn.transform, best.transform, root.transform);
						}
					}
					if (take)
					{
						best = btn;
						bestOrder = order;
						bestRoot = c.transform;
					}
				}
			}
		}
		return best;
	}

	private static bool IsLater(Transform a, Transform b, Transform stop)
	{
		List<int> pa = new List<int>();
		List<int> pb = new List<int>();
		Transform t = a;
		while (t != null && t != stop)
		{
			pa.Add(t.GetSiblingIndex());
			t = t.parent;
		}
		t = b;
		while (t != null && t != stop)
		{
			pb.Add(t.GetSiblingIndex());
			t = t.parent;
		}
		int n = Mathf.Min(pa.Count, pb.Count);
		for (int i = 1; i <= n; i++)
		{
			int ia = pa[pa.Count - i];
			int ib = pb[pb.Count - i];
			if (ia != ib) return ia > ib;
		}
		return pa.Count > pb.Count;
	}
}
