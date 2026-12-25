using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-20000)]
public sealed class CrackHouseLoadingOverlay : MonoBehaviour
{
	private bool running;
	private bool loading;
	private float progress;
	private string sceneLabel = "";
	private string phaseLabel = "";
	private Texture2D white;
	private GUIStyle titleStyle;
	private GUIStyle subStyle;
	private GUIStyle pctStyle;
	private int fontH;

	private void Awake()
	{
		hideFlags = HideFlags.HideInHierarchy;
	}

	private void Update()
	{
		if (running) return;
		string name;
		int idx;
		bool byIndex;
		if (CrackHouseSceneLoader.TakeRequest(out name, out idx, out byIndex))
		{
			running = true;
			loading = true;
			CrackHouseSceneLoader.SetRunning(true);
			sceneLabel = name;
			phaseLabel = "PREPARING";
			progress = 0.01f;
			StartCoroutine(RunLoad(name, idx, byIndex));
		}
	}

	private IEnumerator RunLoad(string sceneName, int buildIndex, bool useIndex)
	{
		CrackHouseCrashGuard.Note("Staged load begin: " + sceneName);
		try
		{
			// Let the frame that requested the load finish first.
			yield return new WaitForEndOfFrame();
			try { Time.timeScale = 1f; } catch (Exception) { }
			CrackHouseMobilePatch.PrepareForSceneLoad();

			Scene old = SceneManager.GetActiveScene();
			if (old.IsValid() && old.isLoaded)
			{
				GameObject[] roots = old.GetRootGameObjects();
				for (int i = 0; i < roots.Length; i++)
				{
					if (roots[i] != null) Destroy(roots[i]);
				}
			}
			phaseLabel = "CLEANING MEMORY";
			progress = 0.05f;
			yield return null;
			yield return null;

			// Load the tiny empty transition scene first: a real Single-mode scene
			// load fully unloads the previous scene and its scene-owned assets, so
			// the next heavy scene never overlaps the old one in RAM. If the empty
			// scene is missing (older build), the destroy + UnloadUnusedAssets path
			// above still does its best.
			if (Application.CanStreamedLevelBeLoaded(CrackHouseSceneLoader.TransitionSceneName))
			{
				AsyncOperation trans = null;
				try { trans = SceneManager.LoadSceneAsync(CrackHouseSceneLoader.TransitionSceneName, LoadSceneMode.Single); }
				catch (Exception) { trans = null; }
				if (trans != null)
				{
					while (!trans.isDone)
					{
						progress = Mathf.Lerp(0.05f, 0.32f, Mathf.Clamp01(trans.progress / 0.9f));
						yield return null;
					}
				}
			}
			progress = 0.33f;
			try { GC.Collect(); } catch (Exception) { }
			AsyncOperation unloadOp = null;
			try { unloadOp = Resources.UnloadUnusedAssets(); } catch (Exception) { }
			if (unloadOp != null)
			{
				while (!unloadOp.isDone)
				{
					progress = Mathf.Lerp(0.33f, 0.44f, Mathf.Clamp01(unloadOp.progress));
					yield return null;
				}
			}
			try { GC.Collect(); } catch (Exception) { }
			progress = 0.45f;
			phaseLabel = "LOADING SCENE";
			yield return null;

			AsyncOperation op = null;
			try
			{
				try { Application.backgroundLoadingPriority = ThreadPriority.High; } catch (Exception) { }
				if (useIndex) op = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
				else op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
			}
			catch (Exception e)
			{
				CrackHouseCrashGuard.Note("Staged load exception: " + e.Message);
			}
			if (op == null && sceneName != "MainMenu" && Application.CanStreamedLevelBeLoaded("MainMenu"))
			{
				try { op = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single); }
				catch (Exception) { op = null; }
			}
			if (op != null)
			{
				while (!op.isDone)
				{
					float p = Mathf.Clamp01(op.progress / 0.9f);
					progress = Mathf.Lerp(0.45f, 1f, p);
					yield return null;
				}
			}
			progress = 1f;
			yield return null;
		}
		finally
		{
			loading = false;
			CrackHouseSceneLoader.SetRunning(false);
			running = false;
			CrackHouseCrashGuard.Note("Staged load done: " + SceneManager.GetActiveScene().name);
		}
	}

	private void OnGUI()
	{
		if (!loading) return;
		if (white == null)
		{
			white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			white.hideFlags = HideFlags.HideAndDontSave;
			white.SetPixel(0, 0, Color.white);
			white.Apply();
		}
		int sh = Screen.height;
		if (titleStyle == null || fontH != sh)
		{
			fontH = sh;
			titleStyle = new GUIStyle(GUI.skin.label);
			titleStyle.alignment = TextAnchor.MiddleCenter;
			titleStyle.fontStyle = FontStyle.Bold;
			titleStyle.normal.textColor = Color.white;
			titleStyle.fontSize = Mathf.Max(18, Mathf.RoundToInt(sh * 0.07f));
			subStyle = new GUIStyle(GUI.skin.label);
			subStyle.alignment = TextAnchor.MiddleCenter;
			subStyle.normal.textColor = new Color(0.85f, 0.85f, 0.88f, 1f);
			subStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(sh * 0.034f));
			pctStyle = new GUIStyle(subStyle);
			pctStyle.fontStyle = FontStyle.Bold;
			pctStyle.normal.textColor = Color.white;
		}
		Color old = GUI.color;
		GUI.color = new Color(0.035f, 0.035f, 0.045f, 1f);
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, sh), white);
		GUI.color = old;
		float w = Screen.width;
		float h = sh;
		float titleY = h * 0.32f;
		GUI.Label(new Rect(0f, titleY, w, h * 0.12f), "LOADING...", titleStyle);
		GUI.Label(new Rect(0f, titleY + h * 0.105f, w, h * 0.08f), sceneLabel, subStyle);
		float barW = Mathf.Min(w * 0.56f, h * 1.7f);
		float barH = Mathf.Max(10f, h * 0.022f);
		Rect bar = new Rect((w - barW) * 0.5f, h * 0.56f, barW, barH);
		GUI.color = new Color(1f, 1f, 1f, 0.18f);
		GUI.DrawTexture(bar, white);
		GUI.color = new Color(1f, 0.72f, 0.18f, 1f);
		GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(progress), bar.height), white);
		GUI.color = old;
		GUI.Label(new Rect(0f, bar.yMax + h * 0.02f, w, h * 0.07f),
			phaseLabel + "  " + Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f) + "%", pctStyle);
	}
}
