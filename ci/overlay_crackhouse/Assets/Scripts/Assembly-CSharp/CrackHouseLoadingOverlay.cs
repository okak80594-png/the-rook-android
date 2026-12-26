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

	// Heavy scenes are the only ones worth a full unload cycle before the
	// next load. Tiny menus/startup scenes load directly (one LoadSceneAsync)
	// so the startup chain and MainMenu -> School do not run transition scene,
	// two GCs and UnloadUnusedAssets on every single scene switch.
	private static bool NeedsDeepCleanup(string sceneName)
	{
		return sceneName == "School" || sceneName == "NeilHouse";
	}

	private IEnumerator RunLoad(string sceneName, int buildIndex, bool useIndex)
	{
		CrackHouseCrashGuard.Note("Staged load begin: " + sceneName);
		try
		{
			// Let the frame that requested the load finish first.
			yield return null;
			try { Time.timeScale = 1f; } catch (Exception) { }
			CrackHouseMobilePatch.PrepareForSceneLoad();
			try { Application.backgroundLoadingPriority = ThreadPriority.High; } catch (Exception) { }

			Scene old = SceneManager.GetActiveScene();
			bool deep = old.IsValid() && NeedsDeepCleanup(old.name);
			if (old.IsValid() && old.isLoaded)
			{
				GameObject[] roots = old.GetRootGameObjects();
				for (int i = 0; i < roots.Length; i++)
				{
					if (roots[i] != null) Destroy(roots[i]);
				}
			}
			if (deep)
			{
				phaseLabel = "CLEANING MEMORY";
				progress = 0.05f;
				yield return null;

				// Load the tiny empty transition scene first: a real Single-mode
				// scene load fully unloads the previous scene and its assets.
				if (Application.CanStreamedLevelBeLoaded(CrackHouseSceneLoader.TransitionSceneName))
				{
					AsyncOperation trans = null;
					try { trans = SceneManager.LoadSceneAsync(CrackHouseSceneLoader.TransitionSceneName, LoadSceneMode.Single); }
					catch (Exception) { trans = null; }
					if (trans != null)
					{
						while (!trans.isDone)
						{
							progress = Mathf.Lerp(0.05f, 0.28f, Mathf.Clamp01(trans.progress / 0.9f));
							yield return null;
						}
					}
				}
				progress = 0.3f;
				AsyncOperation unloadOp = null;
				try { unloadOp = Resources.UnloadUnusedAssets(); } catch (Exception) { }
				if (unloadOp != null)
				{
					while (!unloadOp.isDone)
					{
						progress = Mathf.Lerp(0.3f, 0.42f, Mathf.Clamp01(unloadOp.progress));
						yield return null;
					}
				}
				// One managed collection after the native unload frees the old
				// scene wrappers; the second redundant GC cost ~hundreds of ms.
				try { GC.Collect(); } catch (Exception) { }
				progress = 0.45f;
			}
			else
			{
				phaseLabel = "LOADING SCENE";
				progress = 0.1f;
				yield return null;
			}

			AsyncOperation op = null;
			try
			{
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
				float startP = deep ? 0.45f : 0.1f;
				while (!op.isDone)
				{
					float p = Mathf.Clamp01(op.progress / 0.9f);
					progress = Mathf.Lerp(startP, 1f, p);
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
