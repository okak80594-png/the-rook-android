using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Staged Android scene loader.
// Uncompressed textures make scenes heavy (School ~322MB). A plain
// LoadSceneAsync keeps the old scene alive while the new one loads, so peak
// RAM is old + new and phones OOM/crawl. Here the old scene roots are
// destroyed and Resources.UnloadUnusedAssets finishes BEFORE the next scene
// starts loading. A tiny IMGUI overlay stays alive on the persistent runner,
// so the user still sees progress while the old scene is gone.
public static class CrackHouseSceneLoader
{
	public const string TransitionSceneName = "CrackHouseStagedLoading";

	private static bool pending;
	private static bool running;
	private static string pendingName;
	private static int pendingIndex = -1;
	private static bool pendingByName;
	private static float progress;
	private static bool preloading;
	private static string preloadActivatingScene;

	public static bool IsBusy
	{
		get { return pending || running; }
	}

	public static bool HasPending
	{
		get { return pending; }
	}

	public static bool IsPreloading
	{
		get { return preloading; }
	}

	internal static void SetPreloading(bool value)
	{
		preloading = value;
	}

	internal static void SetPreloadActivating(string sceneName)
	{
		preloadActivatingScene = sceneName;
	}

	public static bool IsPreloadActivation(string sceneName)
	{
		return !string.IsNullOrEmpty(sceneName) && preloadActivatingScene == sceneName;
	}

	public static float Progress
	{
		get { return progress; }
	}

	internal static void SetProgress(float value)
	{
		progress = Mathf.Clamp01(value);
	}

	public static bool IsTransitionScene(string sceneName)
	{
		return sceneName == TransitionSceneName;
	}

	public static void Request(string sceneName)
	{
		if (pending || running) return;
		if (string.IsNullOrEmpty(sceneName)) return;
		if (!Application.CanStreamedLevelBeLoaded(sceneName))
		{
			CrackHouseCrashGuard.Note("LoadScene skipped (not in build): " + sceneName);
			return;
		}
		pending = true;
		pendingByName = true;
		pendingName = sceneName;
		pendingIndex = -1;
	}

	public static void Request(int buildIndex)
	{
		if (pending || running) return;
		if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
		{
			CrackHouseCrashGuard.Note("LoadScene skipped (bad index): " + buildIndex);
			return;
		}
		string path = SceneUtility.GetScenePathByBuildIndex(buildIndex);
		if (string.IsNullOrEmpty(path))
		{
			CrackHouseCrashGuard.Note("LoadScene skipped (no path for index): " + buildIndex);
			return;
		}
		string name = System.IO.Path.GetFileNameWithoutExtension(path);
		if (string.IsNullOrEmpty(name) || !Application.CanStreamedLevelBeLoaded(name))
		{
			CrackHouseCrashGuard.Note("LoadScene skipped (not in build): " + name);
			return;
		}
		pending = true;
		pendingByName = false;
		pendingName = name;
		pendingIndex = buildIndex;
	}

	internal static bool TakeRequest(out string sceneName, out int buildIndex, out bool useIndex)
	{
		sceneName = pendingName;
		buildIndex = pendingIndex;
		useIndex = !pendingByName;
		if (!pending) return false;
		pending = false;
		return true;
	}

	internal static void SetRunning(bool value)
	{
		running = value;
		if (value) progress = 0.01f;
	}
}
