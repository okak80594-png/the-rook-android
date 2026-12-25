using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen UI layout for phones.
// All game menus/HUD were authored for 4:3 (640x480 / 800x600). Every
// ScaleWithScreenSize CanvasScaler is switched to match-height so vertical
// layouts stay inside the display, while the extra width fills the screen
// (native ScreenSpaceOverlay, no letterbox, no camera conversion).
// Extra's "ModMenuUI" was ConstantPixelSize (310 px wide -> tiny on a phone),
// so it is switched to the normal 640x480 match-height scale as well.
[DefaultExecutionOrder(-9000)]
public sealed class CrackHouseUiAspectFix : MonoBehaviour
{
	private readonly HashSet<int> configured = new HashSet<int>();
	private int lastSceneHandle = -999999;
	private int lastW;
	private int lastH;
	private int scansLeft;
	private float nextPoll;

	internal static void ResetForSceneLoad()
	{
		CrackHouseUiAspectFix f = Object.FindObjectOfType<CrackHouseUiAspectFix>();
		if (f != null)
		{
			f.configured.Clear();
			f.lastSceneHandle = -999999;
			f.scansLeft = 3;
			f.nextPoll = 0f;
		}
	}

	private void Update()
	{
		Scene active = SceneManager.GetActiveScene();
		int handle = active.IsValid() ? active.handle : -1;
		bool changed = handle != lastSceneHandle || Screen.width != lastW || Screen.height != lastH;
		if (changed)
		{
			lastSceneHandle = handle;
			lastW = Screen.width;
			lastH = Screen.height;
			configured.Clear();
			scansLeft = 3;
			nextPoll = 0f;
		}
		// Scan on scene/screen change and twice more shortly after (to catch
		// canvases spawned at runtime), then stop. Walking every scene object
		// every 0.5s forever wasted CPU in School.
		if (scansLeft > 0 && Time.unscaledTime >= nextPoll)
		{
			scansLeft--;
			nextPoll = Time.unscaledTime + 0.5f;
			ConfigureScene(active);
		}
	}

	private void ConfigureScene(Scene active)
	{
		if (!active.IsValid() || !active.isLoaded) return;
		GameObject[] roots = active.GetRootGameObjects();
		for (int r = 0; r < roots.Length; r++)
		{
			GameObject root = roots[r];
			if (root == null) continue;
			Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
			for (int i = 0; i < canvases.Length; i++)
			{
				Canvas c = canvases[i];
				if (c == null || !c.isRootCanvas) continue;
				int id = c.GetInstanceID();
				if (configured.Contains(id)) continue;
				ConfigureCanvas(c);
				configured.Add(id);
			}
		}
	}

	private static void ConfigureCanvas(Canvas c)
	{
		if (c == null) return;
		GameObject go = c.gameObject;
		CanvasScaler scaler = go.GetComponent<CanvasScaler>();
		if (scaler == null) return;
		if (scaler.referencePixelsPerUnit <= 0f) scaler.referencePixelsPerUnit = 100f;
		if (scaler.dynamicPixelsPerUnit <= 0f) scaler.dynamicPixelsPerUnit = 1f;
		if (go.name == "ModMenuUI")
		{
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(640f, 480f);
		}
		if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
		{
			bool changed = false;
			if (scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight)
			{
				scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
				changed = true;
			}
			if (Mathf.Abs(scaler.matchWidthOrHeight - 1f) > 0.001f)
			{
				scaler.matchWidthOrHeight = 1f;
				changed = true;
			}
			if (changed && c.gameObject.activeInHierarchy)
			{
				RectTransform rt = c.transform as RectTransform;
				if (rt != null) LayoutRebuilder.MarkLayoutForRebuild(rt);
			}
		}
	}
}
