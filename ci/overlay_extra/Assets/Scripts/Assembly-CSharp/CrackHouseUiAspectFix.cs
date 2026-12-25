using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen mobile UI setup.
// Extra's menus were authored for 4:3 reference resolutions, but the phone
// screen must stay completely filled (no 4:3 letterbox / black bars).
// Every root canvas renders through one full-screen UI camera on layer 5.
// The scenes keep their original CanvasScaler settings (match-width / expand),
// so menus fit the full width, stay unstretched and the offscreen Transition
// panel never covers the main menu buttons.
[DefaultExecutionOrder(-9000)]
public sealed class CrackHouseUiAspectFix : MonoBehaviour
{
	private Camera uiCamera;
	private readonly HashSet<int> configured = new HashSet<int>();
	private int lastSceneHandle = -999999;
	private int lastW;
	private int lastH;
	private float nextPoll;

	private void Awake()
	{
		EnsureCamera();
	}

	private void EnsureCamera()
	{
		if (uiCamera != null) return;
		GameObject go = new GameObject("CrackHouseUIFullscreen");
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
		c.depth = 95;
		c.allowHDR = false;
		c.allowMSAA = false;
		c.useOcclusionCulling = false;
		c.rect = new Rect(0f, 0f, 1f, 1f);
		uiCamera = c;
	}

	private void Update()
	{
		EnsureCamera();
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
		if (uiCamera != null && (uiCamera.rect.x != 0f || uiCamera.rect.y != 0f || uiCamera.rect.width != 1f || uiCamera.rect.height != 1f))
		{
			uiCamera.rect = new Rect(0f, 0f, 1f, 1f);
		}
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
		if (scaler != null)
		{
			if (scaler.referencePixelsPerUnit <= 0f) scaler.referencePixelsPerUnit = 100f;
			if (scaler.dynamicPixelsPerUnit <= 0f) scaler.dynamicPixelsPerUnit = 1f;
		}
		if (uiCamera == null) return;
		c.renderMode = RenderMode.ScreenSpaceCamera;
		c.worldCamera = uiCamera;
		c.planeDistance = 10f;
		uiCamera.cullingMask |= (1 << 5);
	}
}
