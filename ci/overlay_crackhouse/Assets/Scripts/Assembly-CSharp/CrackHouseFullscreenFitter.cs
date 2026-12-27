using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Build 27: runtime full-screen background fitter for wide phone screens.
// Only large centered Image/RawImage backgrounds are stretched to fill their
// Canvas. Buttons, text, HUD controls, scroll views, masks, layout groups,
// already-scaled/animated transforms and rotate/skew geometry are skipped.
// Also stretches the centered 4:3 Results "WOW" backdrop to the camera view.
public sealed class CrackHouseFullscreenFitter : MonoBehaviour
{
	private static readonly HashSet<int> fitted = new HashSet<int>();
	private static readonly List<Canvas> canvases = new List<Canvas>();
	private static readonly Dictionary<int, float> nextAttempt = new Dictionary<int, float>();
	private static readonly Dictionary<int, int> attempts = new Dictionary<int, int>();
	private static readonly HashSet<int> activeCanvases = new HashSet<int>();
	private static readonly Vector3[] corners = new Vector3[4];
	private static readonly string[] skipAncestorNames = new string[]
	{
		"BGScroller",
		"Scroller",
		"ScrollView",
		"CREDITS_Text"
	};
	private static int lastScreenW = -1;
	private static int lastScreenH = -1;
	private static int sceneHandle = -999999;
	private static float nextTick;
	private static bool canvasesCached;
	private static bool wowFitted;

	public static void ResetForSceneLoad()
	{
		fitted.Clear();
		canvases.Clear();
		nextAttempt.Clear();
		attempts.Clear();
		activeCanvases.Clear();
		canvasesCached = false;
		wowFitted = false;
		sceneHandle = -999999;
		nextTick = 0f;
	}

	public static void FitNow()
	{
		int sw = Screen.width;
		int sh = Screen.height;
		if (sw != lastScreenW || sh != lastScreenH)
		{
			lastScreenW = sw;
			lastScreenH = sh;
			ClearState();
		}
		Scene sc = SceneManager.GetActiveScene();
		int handle = sc.IsValid() ? sc.handle : -999999;
		if (handle != sceneHandle)
		{
			sceneHandle = handle;
			fitted.Clear();
			canvases.Clear();
			nextAttempt.Clear();
			attempts.Clear();
			activeCanvases.Clear();
			canvasesCached = false;
			wowFitted = false;
		}
		RefreshCanvases();
		float now = Time.unscaledTime;
		for (int i = 0; i < canvases.Count; i++)
		{
			Canvas c = canvases[i];
			if (c == null || !c.isActiveAndEnabled)
			{
				continue;
			}
			int id = c.GetInstanceID();
			ScanCanvas(c);
			activeCanvases.Add(id);
			attempts[id] = 3;
			nextAttempt[id] = now + 999f;
		}
		FitResultsBackdrop(sc);
	}

	private static void ClearState()
	{
		fitted.Clear();
		canvases.Clear();
		nextAttempt.Clear();
		attempts.Clear();
		activeCanvases.Clear();
		canvasesCached = false;
		wowFitted = false;
		sceneHandle = -999999;
	}

	private void Update()
	{
		float now = Time.unscaledTime;
		if (now < nextTick)
		{
			return;
		}
		nextTick = now + 0.2f;
		int sw = Screen.width;
		int sh = Screen.height;
		if (sw != lastScreenW || sh != lastScreenH)
		{
			lastScreenW = sw;
			lastScreenH = sh;
			ClearState();
			FitNow();
			return;
		}
		Scene sc = SceneManager.GetActiveScene();
		int handle = sc.IsValid() ? sc.handle : -999999;
		if (handle != sceneHandle)
		{
			ClearState();
			FitNow();
			return;
		}
		RefreshCanvases();
		for (int i = 0; i < canvases.Count; i++)
		{
			Canvas c = canvases[i];
			if (c == null)
			{
				continue;
			}
			int id = c.GetInstanceID();
			if (!c.isActiveAndEnabled)
			{
				if (activeCanvases.Remove(id))
				{
					attempts[id] = 0;
				}
				continue;
			}
			if (!activeCanvases.Contains(id))
			{
				// Menu canvases start inactive/scaled in the scene; wait for
				// their open animation to settle before measuring/fitting.
				activeCanvases.Add(id);
				attempts[id] = 0;
				nextAttempt[id] = now + 0.4f;
				continue;
			}
			int done;
			attempts.TryGetValue(id, out done);
			if (done >= 3)
			{
				continue;
			}
			float due;
			nextAttempt.TryGetValue(id, out due);
			if (now < due)
			{
				continue;
			}
			ScanCanvas(c);
			attempts[id] = done + 1;
			nextAttempt[id] = now + 0.35f;
		}
		FitResultsBackdrop(sc);
	}

	private static void RefreshCanvases()
	{
		if (canvasesCached)
		{
			return;
		}
		canvases.Clear();
		canvasesCached = true;
		Scene sc = SceneManager.GetActiveScene();
		if (!sc.IsValid() || !sc.isLoaded)
		{
			return;
		}
		GameObject[] roots = sc.GetRootGameObjects();
		for (int r = 0; r < roots.Length; r++)
		{
			if (roots[r] == null)
			{
				continue;
			}
			Canvas[] found = roots[r].GetComponentsInChildren<Canvas>(true);
			for (int i = 0; i < found.Length; i++)
			{
				if (found[i] != null)
				{
					canvases.Add(found[i]);
				}
			}
		}
	}

	private static void ScanCanvas(Canvas canvas)
	{
		RectTransform canvasRT = canvas.transform as RectTransform;
		if (canvasRT == null)
		{
			return;
		}
		Vector3 cs = canvasRT.lossyScale;
		if (Mathf.Abs(cs.x) <= 0.0001f || Mathf.Abs(cs.y) <= 0.0001f)
		{
			return;
		}
		Rect cr = canvasRT.rect;
		float cw = cr.width;
		float ch = cr.height;
		if (cw <= 1f || ch <= 1f)
		{
			return;
		}
		float canvasCenterX = cr.center.x;
		float canvasCenterY = cr.center.y;
		Graphic[] graphics = canvas.GetComponentsInChildren<Graphic>(true);
		for (int i = 0; i < graphics.Length; i++)
		{
			Graphic g = graphics[i];
			if (g == null)
			{
				continue;
			}
			bool isImage = g is Image;
			bool isRaw = g is RawImage;
			if (!isImage && !isRaw)
			{
				continue;
			}
			if (!g.enabled)
			{
				continue;
			}
			RectTransform rt = g.rectTransform;
			if (rt == null || rt == canvasRT)
			{
				continue;
			}
			int id = rt.GetInstanceID();
			if (fitted.Contains(id))
			{
				continue;
			}
			Vector3 ls = rt.localScale;
			if (Mathf.Abs(ls.x - 1f) > 0.02f || Mathf.Abs(ls.y - 1f) > 0.02f)
			{
				continue;
			}
			rt.GetWorldCorners(corners);
			Vector3 c0 = canvasRT.InverseTransformPoint(corners[0]);
			Vector3 c1 = canvasRT.InverseTransformPoint(corners[1]);
			Vector3 c2 = canvasRT.InverseTransformPoint(corners[2]);
			Vector3 c3 = canvasRT.InverseTransformPoint(corners[3]);
			float minX = Mathf.Min(Mathf.Min(c0.x, c1.x), Mathf.Min(c2.x, c3.x));
			float maxX = Mathf.Max(Mathf.Max(c0.x, c1.x), Mathf.Max(c2.x, c3.x));
			float minY = Mathf.Min(Mathf.Min(c0.y, c1.y), Mathf.Min(c2.y, c3.y));
			float maxY = Mathf.Max(Mathf.Max(c0.y, c1.y), Mathf.Max(c2.y, c3.y));
			float w = maxX - minX;
			float h = maxY - minY;
			if (w <= 0.01f || h <= 0.01f)
			{
				continue;
			}
			float horizErr = Mathf.Abs(c3.y - c0.y) + Mathf.Abs(c2.y - c1.y);
			float vertErr = Mathf.Abs(c1.x - c0.x) + Mathf.Abs(c2.x - c3.x);
			if (horizErr + vertErr > Mathf.Max(1f, (w + h) * 0.02f))
			{
				continue;
			}
			float wr = w / cw;
			float hr = h / ch;
			if (wr < 0.50f || wr > 1.02f || hr < 0.55f || hr > 1.02f)
			{
				continue;
			}
			if (wr >= 0.98f && hr >= 0.98f)
			{
				continue;
			}
			float cx = (minX + maxX) * 0.5f;
			float cy = (minY + maxY) * 0.5f;
			if (Mathf.Abs(cx - canvasCenterX) > cw * 0.06f)
			{
				continue;
			}
			if (Mathf.Abs(cy - canvasCenterY) > ch * 0.08f)
			{
				continue;
			}
			if (IsUnsafe(rt, canvasRT))
			{
				continue;
			}
			if (!FitToCanvas(canvasRT, rt))
			{
				continue;
			}
			Image img = g as Image;
			if (img != null)
			{
				img.preserveAspect = false;
			}
			fitted.Add(id);
		}
	}

	private static bool IsUnsafe(RectTransform rt, RectTransform canvasRT)
	{
		Transform p = rt.parent;
		bool reachedCanvas = false;
		while (p != null)
		{
			if (p == canvasRT)
			{
				reachedCanvas = true;
				break;
			}
			if (p.GetComponent<Canvas>() != null)
			{
				return true;
			}
			for (int i = 0; i < skipAncestorNames.Length; i++)
			{
				if (p.name.IndexOf(skipAncestorNames[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
			if (p.GetComponent<Selectable>() != null || p.GetComponent<ScrollRect>() != null ||
				p.GetComponent<Mask>() != null || p.GetComponent<RectMask2D>() != null ||
				p.GetComponent<LayoutGroup>() != null || p.GetComponent<TMP_InputField>() != null ||
				p.GetComponent<InputField>() != null)
			{
				return true;
			}
			p = p.parent;
		}
		if (!reachedCanvas)
		{
			return true;
		}
		GameObject go = rt.gameObject;
		if (go.GetComponent<Selectable>() != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<Selectable>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<TMP_Text>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<TMP_InputField>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<Text>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<InputField>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<ScrollRect>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<Mask>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<RectMask2D>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<LayoutGroup>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<ContentSizeFitter>(true) != null)
		{
			return true;
		}
		if (go.GetComponentInChildren<Canvas>(true) != null)
		{
			return true;
		}
		return false;
	}

	private static bool FitToCanvas(RectTransform canvasRT, RectTransform rt)
	{
		RectTransform parent = rt.parent as RectTransform;
		if (parent == null)
		{
			return false;
		}
		Rect cr = canvasRT.rect;
		Vector2 cc = cr.center;
		Vector3 wCenter = canvasRT.TransformPoint(new Vector3(cc.x, cc.y, 0f));
		Vector3 wRight = canvasRT.TransformPoint(new Vector3(cc.x + cr.width * 0.5f, cc.y, 0f));
		Vector3 wTop = canvasRT.TransformPoint(new Vector3(cc.x, cc.y + cr.height * 0.5f, 0f));
		Vector3 pCenter = parent.InverseTransformPoint(wCenter);
		Vector3 pRight = parent.InverseTransformPoint(wRight);
		Vector3 pTop = parent.InverseTransformPoint(wTop);
		float dx = Mathf.Abs(pRight.x - pCenter.x);
		float dy = Mathf.Abs(pTop.y - pCenter.y);
		if (dx <= 0.005f || dy <= 0.005f)
		{
			return false;
		}
		if (Mathf.Abs(pRight.y - pCenter.y) > dx * 0.02f + 0.5f)
		{
			return false;
		}
		if (Mathf.Abs(pTop.x - pCenter.x) > dy * 0.02f + 0.5f)
		{
			return false;
		}
		float targetW = dx * 2f;
		float targetH = dy * 2f;
		Vector3 ls = rt.localScale;
		float sx = Mathf.Abs(ls.x);
		float sy = Mathf.Abs(ls.y);
		if (sx <= 0.0001f || sy <= 0.0001f)
		{
			return false;
		}
		Vector2 parentCenter = parent.rect.center;
		Vector2 anchored = new Vector2(pCenter.x - parentCenter.x, pCenter.y - parentCenter.y);
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(targetW / sx, targetH / sy);
		rt.anchoredPosition = anchored;
		return true;
	}

	private static void FitResultsBackdrop(Scene sc)
	{
		if (wowFitted)
		{
			return;
		}
		if (!sc.IsValid() || sc.name != "Results")
		{
			return;
		}
		GameObject[] roots = sc.GetRootGameObjects();
		SpriteRenderer target = null;
		Camera cam = null;
		for (int r = 0; r < roots.Length; r++)
		{
			if (roots[r] == null)
			{
				continue;
			}
			if (target == null)
			{
				SpriteRenderer[] srs = roots[r].GetComponentsInChildren<SpriteRenderer>(true);
				for (int i = 0; i < srs.Length; i++)
				{
					if (srs[i] != null && srs[i].gameObject.name == "WOW")
					{
						target = srs[i];
						break;
					}
				}
			}
			if (cam == null)
			{
				Camera[] cams = roots[r].GetComponentsInChildren<Camera>(true);
				for (int i = 0; i < cams.Length; i++)
				{
					if (cams[i] != null && cams[i].enabled && cams[i].gameObject.activeInHierarchy)
					{
						cam = cams[i];
						if (cams[i].CompareTag("MainCamera"))
						{
							break;
						}
					}
				}
			}
		}
		if (target == null || cam == null)
		{
			return;
		}
		if (!target.gameObject.activeInHierarchy || !target.enabled || target.sprite == null)
		{
			return;
		}
		Transform wt = target.transform;
		Vector3 toTarget = wt.position - cam.transform.position;
		float dist = Vector3.Dot(toTarget, cam.transform.forward);
		if (dist <= 0.01f)
		{
			return;
		}
		float visH;
		if (cam.orthographic)
		{
			visH = cam.orthographicSize * 2f;
		}
		else
		{
			visH = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
		}
		float aspect = cam.aspect;
		if (aspect <= 0.01f)
		{
			aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
		}
		float visW = visH * aspect;
		Bounds b = target.bounds;
		if (b.size.x <= 0.0001f || b.size.y <= 0.0001f)
		{
			return;
		}
		Vector3 ls = wt.localScale;
		float kx = visW / b.size.x;
		float ky = visH / b.size.y;
		if (float.IsNaN(kx) || float.IsNaN(ky) || float.IsInfinity(kx) || float.IsInfinity(ky))
		{
			return;
		}
		wt.localScale = new Vector3(ls.x * kx, ls.y * ky, ls.z);
		wowFitted = true;
	}
}
