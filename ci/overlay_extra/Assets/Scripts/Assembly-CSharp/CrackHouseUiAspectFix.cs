using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Raldi's Crackhouse Extra UI was authored for 4:3 (640x480 / 800x600).
// Stretching those canvases across a 20:9 phone screen both distorts them and
// moves off-screen transition panels over the menu buttons. Keep 4:3 canvases
// as 4:3: render them through a centered 4:3 UI camera viewport so the logical
// canvas is exactly its reference resolution. Wider (16:9) canvases stay
// full-screen on a second UI camera.
[DefaultExecutionOrder(-9000)]
public sealed class CrackHouseUiAspectFix : MonoBehaviour
{
	private Camera cam43;
	private Camera camFull;
	private readonly HashSet<int> configured = new HashSet<int>();
	private int lastSceneHandle = -999999;
	private int lastW;
	private int lastH;
	private float nextPoll;

	private void Awake()
	{
		EnsureCameras();
		UpdateCameraRects();
	}

	private Camera MakeCamera(string objName, int depth)
	{
		GameObject go = new GameObject(objName);
		go.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
		Object.DontDestroyOnLoad(go);
		go.tag = "Untagged";
		Camera c = go.AddComponent<Camera>();
		c.orthographic = true;
		c.orthographicSize = 5f;
		c.nearClipPlane = 0.01f;
		c.farClipPlane = 1000f;
		c.clearFlags = CameraClearFlags.Depth;
		c.cullingMask = 1 << 5;
		c.depth = depth;
		c.allowHDR = false;
		c.allowMSAA = false;
		c.useOcclusionCulling = false;
		c.rect = new Rect(0f, 0f, 1f, 1f);
		return c;
	}

	private void EnsureCameras()
	{
		if (cam43 == null) cam43 = MakeCamera("CrackHouseUI43", 95);
		if (camFull == null) camFull = MakeCamera("CrackHouseUIAny", 90);
	}

	private void UpdateCameraRects()
	{
		if (cam43 == null || camFull == null) return;
		float sw = Mathf.Max(1f, Screen.width);
		float sh = Mathf.Max(1f, Screen.height);
		float sa = sw / sh;
		float target = 4f / 3f;
		Rect r;
		if (sa > target)
		{
			float w = target / sa;
			r = new Rect((1f - w) * 0.5f, 0f, w, 1f);
		}
		else
		{
			float h = sa / target;
			r = new Rect(0f, (1f - h) * 0.5f, 1f, h);
		}
		if (cam43.rect != r) cam43.rect = r;
		Rect full = new Rect(0f, 0f, 1f, 1f);
		if (camFull.rect != full) camFull.rect = full;
	}

	private void Update()
	{
		EnsureCameras();
		Scene active = SceneManager.GetActiveScene();
		int handle = active.IsValid() ? active.handle : -1;
		bool changed = handle != lastSceneHandle || Screen.width != lastW || Screen.height != lastH;
		if (changed)
		{
			lastSceneHandle = handle;
			lastW = Screen.width;
			lastH = Screen.height;
			configured.Clear();
			nextPoll = 0f;
		}
		UpdateCameraRects();
		if (changed || Time.unscaledTime >= nextPoll)
		{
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

	private void ConfigureCanvas(Canvas c)
	{
		GameObject go = c.gameObject;
		if (go.name.StartsWith("CrackHouse")) return;
		if (go.layer != 5)
		{
			Transform[] all = go.GetComponentsInChildren<Transform>(true);
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] != null) all[i].gameObject.layer = 5;
			}
		}
		CanvasScaler scaler = go.GetComponent<CanvasScaler>();
		bool boxed43 = true;
		if (scaler != null)
		{
			if (scaler.referencePixelsPerUnit <= 0f) scaler.referencePixelsPerUnit = 100f;
			if (scaler.dynamicPixelsPerUnit <= 0f) scaler.dynamicPixelsPerUnit = 1f;
			if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
			{
				Vector2 refRes = scaler.referenceResolution;
				float aspect = refRes.x / Mathf.Max(1f, refRes.y);
				boxed43 = aspect >= 1.15f && aspect <= 1.55f;
			}
			// Keep the canvas scaling mode; for a 4:3 viewport both Expand and
			// match-height produce the exact reference logical size.
		}
		Camera cam = boxed43 ? cam43 : camFull;
		if (cam == null) return;
		c.renderMode = RenderMode.ScreenSpaceCamera;
		c.worldCamera = cam;
		c.planeDistance = 10f;
		cam.cullingMask |= (1 << 5);
	}
}
