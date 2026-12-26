using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-20000)]
public sealed class CrackHouseLoadingOverlay : MonoBehaviour
{
	private const string PreloadSceneName = "School";
	private const float PreloadStartDelay = 0.05f;

	private bool running;
	private readonly List<GameObject> carriedUi = new List<GameObject>();

	// Background preload of School while MainMenu is open. Unlike the earlier
	// attempt, the menu roots are destroyed BEFORE the additive scene is
	// allowed to activate, so School's Awake/Start never sees the live menu.
	private AsyncOperation preloadOp;
	private AsyncOperation preloadCleanupOp;
	private int preloadStage; // 0 none, 1 loading (allowSceneActivation=false), 2 ready at 0.9, 3 activating
	private bool preloadAttempted;
	private bool preloadPreparing;
	private int preloadMenuHandle = -999999;
	private int lastSceneHandle = -999999;
	private float preloadStartAt;
	private float preloadStartRealtime;
	private float preloadReadyRealtime;

	private void Awake()
	{
		hideFlags = HideFlags.HideInHierarchy;
	}

	private void Update()
	{
		if (running) return;
		Scene active = SceneManager.GetActiveScene();
		if (active.handle != lastSceneHandle)
		{
			lastSceneHandle = active.handle;
			ResetPreloadForScene(active);
		}
		UpdatePreload();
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

	private void ResetPreloadForScene(Scene active)
	{
		preloadOp = null;
		preloadCleanupOp = null;
		preloadStage = 0;
		preloadPreparing = false;
		preloadAttempted = false;
		CrackHouseSceneLoader.SetPreloading(false);
		CrackHouseSceneLoader.SetPreloadActivating(null);
		if (active.IsValid() && active.isLoaded && active.name == "MainMenu")
		{
			preloadMenuHandle = active.handle;
			preloadStartAt = Time.unscaledTime + PreloadStartDelay;
		}
		else
		{
			preloadMenuHandle = -999999;
			preloadStartAt = 0f;
		}
	}

	private void UpdatePreload()
	{
		if (preloadStage == 1 && preloadOp != null)
		{
			try
			{
				float p = preloadOp.progress;
				if (p >= 0.89f)
				{
					preloadStage = 2;
					preloadReadyRealtime = Time.realtimeSinceStartup;
					try { Application.backgroundLoadingPriority = ThreadPriority.Normal; } catch (Exception) { }
					CrackHouseCrashGuard.Note("Preload ready: " + PreloadSceneName + " in " + (preloadReadyRealtime - preloadStartRealtime).ToString("0.0") + "s");
				}
				else if (preloadOp.isDone)
				{
					AbortPreload();
				}
			}
			catch (Exception)
			{
				AbortPreload();
			}
			return;
		}
		if (preloadStage != 0 || preloadAttempted || preloadPreparing) return;
		if (preloadStartAt <= 0f || Time.unscaledTime < preloadStartAt) return;
		if (preloadMenuHandle == -999999 || SceneManager.GetActiveScene().handle != preloadMenuHandle) return;
		if (CrackHouseSceneLoader.HasPending) return;
		preloadAttempted = true;
		StartCoroutine(PreparePreload(preloadMenuHandle));
	}

	private void AbortPreload()
	{
		preloadOp = null;
		preloadStage = 0;
		preloadPreparing = false;
		preloadAttempted = true;
		CrackHouseSceneLoader.SetPreloading(false);
		CrackHouseSceneLoader.SetPreloadActivating(null);
		try { Application.backgroundLoadingPriority = ThreadPriority.Normal; } catch (Exception) { }
	}

	private IEnumerator PreparePreload(int menuHandle)
	{
		preloadPreparing = true;
		try
		{
			yield return null;
			if (running || CrackHouseSceneLoader.HasPending || SceneManager.GetActiveScene().handle != menuHandle)
			{
				yield break;
			}
			long availKb = ReadMemAvailableKb();
			CrackHouseCrashGuard.Note("Preload check: total=" + SystemInfo.systemMemorySize + "MB avail=" + (availKb >= 0 ? (availKb / 1024) + "MB" : "?"));
			if (CrackHouseMobilePatch.IsMemoryPressured() || !CanAffordPreload(availKb))
			{
				CrackHouseCrashGuard.Note("Preload skipped (memory guard)");
				yield break;
			}

			// Free anything left over from the startup screens before adding
			// the School scene on top of MainMenu.
			AsyncOperation cleanup = null;
			try { cleanup = Resources.UnloadUnusedAssets(); } catch (Exception) { cleanup = null; }
			preloadCleanupOp = cleanup;
			if (cleanup != null)
			{
				while (!cleanup.isDone)
				{
					if (SceneManager.GetActiveScene().handle != menuHandle)
					{
						preloadCleanupOp = null;
						yield break;
					}
					yield return null;
				}
			}
			preloadCleanupOp = null;
			if (running || CrackHouseSceneLoader.HasPending || SceneManager.GetActiveScene().handle != menuHandle)
			{
				yield break;
			}
			availKb = ReadMemAvailableKb();
			if (CrackHouseMobilePatch.IsMemoryPressured() || !CanAffordPreload(availKb))
			{
				CrackHouseCrashGuard.Note("Preload skipped after cleanup (memory guard)");
				yield break;
			}
			if (!Application.CanStreamedLevelBeLoaded(PreloadSceneName))
			{
				yield break;
			}

			AsyncOperation op = null;
			try
			{
				Application.backgroundLoadingPriority = ThreadPriority.High;
				op = SceneManager.LoadSceneAsync(PreloadSceneName, LoadSceneMode.Additive);
			}
			catch (Exception e)
			{
				CrackHouseCrashGuard.Note("Preload start error: " + e.Message);
				op = null;
			}
			if (op == null)
			{
				try { Application.backgroundLoadingPriority = ThreadPriority.Normal; } catch (Exception) { }
				yield break;
			}
			op.allowSceneActivation = false;
			preloadOp = op;
			preloadStage = 1;
			preloadStartRealtime = Time.realtimeSinceStartup;
			CrackHouseSceneLoader.SetPreloading(true);
			CrackHouseCrashGuard.Note("Preload begin: " + PreloadSceneName);
		}
		finally
		{
			preloadPreparing = false;
		}
	}

	private static bool CanAffordPreload(long availKb)
	{
		int totalMb = 0;
		try { totalMb = SystemInfo.systemMemorySize; } catch (Exception) { totalMb = 0; }
		// Additive School on top of MainMenu needs a few hundred MB; on
		// 2-3GB phones the risk of LMK killing the app is too high.
		if (totalMb > 0 && totalMb < 2900) return false;
		if (availKb < 0) return totalMb >= 3000;
		long needKb = totalMb >= 3400 ? 320L * 1024L : 480L * 1024L;
		return availKb >= needKb;
	}

	private static long ReadMemAvailableKb()
	{
		try
		{
			string[] lines = System.IO.File.ReadAllLines("/proc/meminfo");
			for (int i = 0; i < lines.Length; i++)
			{
				string line = lines[i];
				if (line.StartsWith("MemAvailable:", StringComparison.Ordinal))
				{
					int colon = line.IndexOf(':');
					if (colon < 0) return -1;
					string rest = line.Substring(colon + 1).Trim();
					int sp = rest.IndexOf(' ');
					if (sp > 0) rest = rest.Substring(0, sp);
					long kb;
					if (long.TryParse(rest, out kb)) return kb;
				}
			}
		}
		catch (Exception)
		{
		}
		return -1;
	}

	// Heavy scenes are the only ones worth a full unload cycle before the
	// next load. When School/NeilHouse is the TARGET we clean up first too,
	// unless the School preload path below is used. Tiny menus load directly.
	private static bool NeedsDeepCleanup(string oldName, string targetName)
	{
		return oldName == "School" || oldName == "NeilHouse" || targetName == "School" || targetName == "NeilHouse";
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

	private static void DestroySceneRoots(Scene scene)
	{
		if (!scene.IsValid() || !scene.isLoaded) return;
		GameObject[] roots = scene.GetRootGameObjects();
		for (int i = 0; i < roots.Length; i++)
		{
			if (roots[i] != null) UnityEngine.Object.Destroy(roots[i]);
		}
	}

	private IEnumerator ReleaseOldScene(Scene oldScene)
	{
		if (!oldScene.IsValid() || !oldScene.isLoaded)
		{
			yield break;
		}
		string oldName = oldScene.name;
		Scene active = SceneManager.GetActiveScene();
		if (active.handle == oldScene.handle)
		{
			yield break;
		}
		AsyncOperation unload = null;
		try { unload = SceneManager.UnloadSceneAsync(oldScene); }
		catch (Exception e) { CrackHouseCrashGuard.Note("Unload old scene error: " + e.Message); }
		if (unload != null)
		{
			while (!unload.isDone)
			{
				yield return null;
			}
		}
		AsyncOperation unused = null;
		try { unused = Resources.UnloadUnusedAssets(); }
		catch (Exception) { unused = null; }
		if (unused != null)
		{
			while (!unused.isDone)
			{
				yield return null;
			}
		}
		CrackHouseCrashGuard.Note("Old scene released: " + oldName);
	}

	private IEnumerator FinishPreloadRelease(Scene oldScene)
	{
		yield return StartCoroutine(ReleaseOldScene(oldScene));
		long availKb = ReadMemAvailableKb();
		CrackHouseCrashGuard.Note("Preload cleanup done: avail=" + (availKb >= 0 ? (availKb / 1024) + "MB" : "?"));
	}

	private IEnumerator RunLoad(string sceneName, int buildIndex, bool useIndex)
	{
		CrackHouseCrashGuard.Note("Staged load begin: " + sceneName);
		float loadStart = Time.realtimeSinceStartup;
		try
		{
			// Let the frame that requested the load finish first.
			yield return null;
			try { Time.timeScale = 1f; } catch (Exception) { }
			CrackHouseMobilePatch.PrepareForSceneLoad();
			try { Application.backgroundLoadingPriority = ThreadPriority.High; } catch (Exception) { }

			// A preload prepare pass that has not created its op yet is cancelled.
			preloadPreparing = false;
			if (preloadCleanupOp != null && !preloadCleanupOp.isDone)
			{
				while (preloadCleanupOp != null && !preloadCleanupOp.isDone)
				{
					yield return null;
				}
			}

			bool havePreload = preloadOp != null && (preloadStage == 1 || preloadStage == 2);
			if (havePreload)
			{
				Scene oldMain = SceneManager.GetActiveScene();
				if (oldMain.IsValid() && oldMain.isLoaded)
				{
					PreserveNativeLoadingUi(oldMain);
					DestroySceneRoots(oldMain);
				}
				// Let Destroy actually remove the MainMenu objects before the
				// preloaded additive scene activates.
				yield return null;
				yield return null;

				AsyncOperation pop = preloadOp;
				// If the user tapped Story before the background preload
				// finished, keep the native loading screen visible until the
				// scene reaches the activation point.
				while (pop != null && !pop.isDone && pop.progress < 0.89f)
				{
					float pp = Mathf.Clamp01(pop.progress / 0.9f);
					CrackHouseSceneLoader.SetProgress(Mathf.Lerp(0.05f, 0.85f, pp));
					yield return null;
				}
				float activateStart = Time.realtimeSinceStartup;
				preloadStage = 3;
				CrackHouseSceneLoader.SetPreloadActivating(PreloadSceneName);
				if (pop != null)
				{
					try { pop.allowSceneActivation = true; }
					catch (Exception e) { CrackHouseCrashGuard.Note("Preload activate error: " + e.Message); }
					while (!pop.isDone)
					{
						yield return null;
					}
				}
				CrackHouseSceneLoader.SetPreloadActivating(null);
				preloadOp = null;
				preloadStage = 0;
				preloadAttempted = true;
				CrackHouseSceneLoader.SetPreloading(false);
				try { Application.backgroundLoadingPriority = ThreadPriority.BelowNormal; } catch (Exception) { }

				Scene nowActive = SceneManager.GetActiveScene();
				if (nowActive.name != PreloadSceneName)
				{
					Scene pre = SceneManager.GetSceneByName(PreloadSceneName);
					if (pre.IsValid() && pre.isLoaded)
					{
						try { SceneManager.SetActiveScene(pre); } catch (Exception) { }
						nowActive = SceneManager.GetActiveScene();
					}
				}
				bool switchedToPreload = nowActive.IsValid() && nowActive.isLoaded && nowActive.name == PreloadSceneName;
				CrackHouseCrashGuard.Note("Preload switch: " + PreloadSceneName + " in " + (Time.realtimeSinceStartup - activateStart).ToString("0.00") + "s active=" + nowActive.name);
				if (switchedToPreload)
				{
					CrackHouseSceneLoader.SetProgress(1f);
					DestroyCarriedUi();
					if (sceneName == PreloadSceneName)
					{
						// Release the old menu scene and its unused assets in
						// the background; gameplay controls unlock right away.
						StartCoroutine(FinishPreloadRelease(oldMain));
						yield return null;
						yield break;
					}
					// A different target (e.g. PosterRoom) was requested while
					// School was preloaded; finish cleanup before Single load.
					yield return StartCoroutine(ReleaseOldScene(oldMain));
				}
			}

			Scene old = SceneManager.GetActiveScene();
			bool deep = old.IsValid() && NeedsDeepCleanup(old.name, sceneName);
			if (old.IsValid() && old.isLoaded)
			{
				PreserveNativeLoadingUi(old);
				DestroySceneRoots(old);
			}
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
				// One managed collection after the native unload frees the old
				// scene wrappers; the second redundant GC cost ~hundreds of ms.
				try { GC.Collect(); } catch (Exception) { }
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
			CrackHouseSceneLoader.SetProgress(1f);
			DestroyCarriedUi();
			yield return null;
			if (sceneName == PreloadSceneName || sceneName == "NeilHouse")
			{
				AsyncOperation unused = null;
				try { unused = Resources.UnloadUnusedAssets(); }
				catch (Exception) { unused = null; }
				if (unused != null)
				{
					while (!unused.isDone)
					{
						yield return null;
					}
				}
			}
			yield return null;
		}
		finally
		{
			CrackHouseSceneLoader.SetRunning(false);
			running = false;
			DestroyCarriedUi();
			if (preloadStage == 3)
			{
				preloadStage = 0;
				preloadOp = null;
				preloadAttempted = true;
				CrackHouseSceneLoader.SetPreloading(false);
				CrackHouseSceneLoader.SetPreloadActivating(null);
			}
			float elapsed = Time.realtimeSinceStartup - loadStart;
			CrackHouseCrashGuard.Note("Staged load done: " + SceneManager.GetActiveScene().name + " in " + elapsed.ToString("0.00") + "s");
		}
	}
}
