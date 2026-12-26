using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-20000)]
public sealed class CrackHouseLoadingOverlay : MonoBehaviour
{
	private bool running;
	private readonly List<GameObject> carriedUi = new List<GameObject>();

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
			CrackHouseSceneLoader.SetRunning(true);
			CrackHouseSceneLoader.SetProgress(0.01f);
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

	// Keep the game's own loading screen (BusLoading / Loading / SaveFile's
	// Load) visible while the old scene roots are destroyed and the next
	// scene loads. No custom IMGUI overlay is drawn anymore.
	private void PreserveNativeLoadingUi(Scene old)
	{
		LoadingScreen[] screens = UnityEngine.Object.FindObjectsOfType<LoadingScreen>();
		for (int i = 0; i < screens.Length; i++)
		{
			LoadingScreen ls = screens[i];
			if (ls == null || !ls.enabled) continue;
			GameObject go = ls.gameObject;
			if (go == null || go.scene != old || !go.activeInHierarchy) continue;
			CarryUi(go);
		}
		if (old.name == "SaveFileSelection")
		{
			GameObject[] roots = old.GetRootGameObjects();
			for (int i = 0; i < roots.Length; i++)
			{
				GameObject root = roots[i];
				if (root != null && root.name == "Load" && root.activeInHierarchy)
				{
					CarryUi(root);
				}
			}
		}
	}

	private void CarryUi(GameObject go)
	{
		if (go == null || carriedUi.Contains(go)) return;
		go.transform.SetParent(null, true);
		UnityEngine.Object.DontDestroyOnLoad(go);
		carriedUi.Add(go);
	}

	private void DestroyCarriedUi()
	{
		for (int i = 0; i < carriedUi.Count; i++)
		{
			if (carriedUi[i] != null) Destroy(carriedUi[i]);
		}
		carriedUi.Clear();
	}

	private IEnumerator RunLoad(string sceneName, int buildIndex, bool useIndex)
	{
		float tStart = Time.realtimeSinceStartup;
		float tSetup = tStart;
		float tTrans = 0f;
		float tUnload = 0f;
		float tGC = 0f;
		float tScene = 0f;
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
				PreserveNativeLoadingUi(old);
				GameObject[] roots = old.GetRootGameObjects();
				for (int i = 0; i < roots.Length; i++)
				{
					if (roots[i] != null) Destroy(roots[i]);
				}
			}
			tSetup = Time.realtimeSinceStartup;
			if (deep)
			{
				CrackHouseSceneLoader.SetProgress(0.05f);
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
							CrackHouseSceneLoader.SetProgress(Mathf.Lerp(0.05f, 0.28f, Mathf.Clamp01(trans.progress / 0.9f)));
							yield return null;
						}
					}
				}
				tTrans = Time.realtimeSinceStartup;
				CrackHouseSceneLoader.SetProgress(0.30f);
				AsyncOperation unloadOp = null;
				try { unloadOp = Resources.UnloadUnusedAssets(); } catch (Exception) { }
				if (unloadOp != null)
				{
					while (!unloadOp.isDone)
					{
						CrackHouseSceneLoader.SetProgress(Mathf.Lerp(0.30f, 0.42f, Mathf.Clamp01(unloadOp.progress)));
						yield return null;
					}
				}
				tUnload = Time.realtimeSinceStartup;
				// One managed collection after the native unload frees the old
				// scene wrappers; the second redundant GC cost ~hundreds of ms.
				try { GC.Collect(); } catch (Exception) { }
				tGC = Time.realtimeSinceStartup;
				CrackHouseSceneLoader.SetProgress(0.45f);
			}
			else
			{
				CrackHouseSceneLoader.SetProgress(0.15f);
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
				float startP = deep ? 0.45f : 0.15f;
				while (!op.isDone)
				{
					float p = Mathf.Clamp01(op.progress / 0.9f);
					CrackHouseSceneLoader.SetProgress(Mathf.Lerp(startP, 1f, p));
					yield return null;
				}
			}
			tScene = Time.realtimeSinceStartup;
			CrackHouseSceneLoader.SetProgress(1f);
			yield return null;
		}
		finally
		{
			CrackHouseSceneLoader.SetRunning(false);
			running = false;
			DestroyCarriedUi();
			float tEnd = Time.realtimeSinceStartup;
			string timing = "Staged load done: " + SceneManager.GetActiveScene().name + " in " + (tEnd - tStart).ToString("0.00") + "s";
			timing += " setup=" + (tSetup - tStart).ToString("0.00");
			if (tTrans > 0f) timing += " trans=" + (tTrans - tSetup).ToString("0.00");
			if (tUnload > 0f) timing += " unload=" + (tUnload - (tTrans > 0f ? tTrans : tSetup)).ToString("0.00");
			if (tGC > 0f) timing += " gc=" + (tGC - (tUnload > 0f ? tUnload : tSetup)).ToString("0.00");
			if (tScene > 0f) timing += " scene=" + (tScene - (tGC > 0f ? tGC : (tTrans > 0f ? tTrans : tSetup))).ToString("0.00");
			CrackHouseCrashGuard.Note(timing);
		}
	}
}
