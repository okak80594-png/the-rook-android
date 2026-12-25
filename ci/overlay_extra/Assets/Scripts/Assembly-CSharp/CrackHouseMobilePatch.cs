using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime-only glue for Raldi's CrackHouse Extra on Android:
//  - touch UI is only the bottom-right TAB button (no CF2 controls)
//  - forces EventSystem/StandaloneInputModule so UI buttons & toggles work
//  - 90 FPS target, 4x MSAA, full-resolution textures, shadows/lights trimmed
//  - high-latency cameras (CameraAboveLayer / post-processing) disabled
//  - Extra debug unlock kept alive: PlayerData.Debug=true, PlayerPrefs
//    "modmenu"=1, Ishaan mode + story-locked menu buttons unlocked
//  - scene-load + menu + lowMemory Resources.UnloadUnusedAssets cleanup
public static class CrackHouseMobilePatch
{
	private static bool hooked;
	private static bool lowMemoryHooked;
	private static CrackHouseMobileRuntimeRunner runner;

	private static bool eventSystemFixed;
	private static float nextLegacyPoll;
	private static int legacyChecks;

	private static float nextMenuPoll;
	private static float menuUnlockUntil;
	private static MainMenuScript mainMenuScript;
	private static float nextDebugEnsure;
	private static bool sceneLoadInProgress;

	private static float nextFpsPoll;
	private static float nextCameraGuard;
	private static float nextHeartbeat;
	private static int heartbeatCount;

	private static readonly List<Camera> extraCameras = new List<Camera>();
	private static Camera finaleCamera;
	private static AudioListener finaleListener;
	private static Animator finaleAnimator;
	private static bool finaleReleased;

	private static float nextSceneCleanup;
	private static int pendingCleanups;
	private static float nextMenuCleanup;
	private static AsyncOperation cleanupOp;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Init()
	{
		if (!hooked)
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			hooked = true;
		}
		if (!lowMemoryHooked)
		{
			Application.lowMemory += OnLowMemory;
			lowMemoryHooked = true;
		}
		EnsureRunner();
		ApplyFrameRate();
		ResetSceneState();
		Apply();
	}

	private static void OnLowMemory()
	{
		try
		{
			CrackHouseCrashGuard.Note("lowMemory event");
		}
		catch (System.Exception)
		{
		}
		DoMemoryCleanup(true);
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		sceneLoadInProgress = false;
		try { Application.backgroundLoadingPriority = ThreadPriority.BelowNormal; } catch (System.Exception) { }
		CrackHouseCrashGuard.Note("OnSceneLoaded begin: " + scene.name);
		EnsureRunner();
		ApplyFrameRate();
		ResetSceneState();
		CrackHouseCrashGuard.Note("Apply start: " + scene.name);
		Apply();
		CrackHouseCrashGuard.Note("Apply done: " + scene.name);
	}

	// Called by LoadingScreen when a scene load is requested. Always use the
	// normal single-scene async load; no additive preloading in the main menu.
	// Ignore duplicate requests (double taps on slow loading screens used to
	// start two overlapping LoadSceneAsync calls and crash).
	public static AsyncOperation BeginSceneLoad(string sceneName)
	{
		if (sceneLoadInProgress)
		{
			return null;
		}
		sceneLoadInProgress = true;
		CrackHouseCrashGuard.Note("BeginSceneLoad: " + sceneName);
		try { Application.backgroundLoadingPriority = ThreadPriority.High; } catch (System.Exception) { }
		return SceneManager.LoadSceneAsync(sceneName);
	}

	public static AsyncOperation BeginSceneLoadByIndex(int buildIndex)
	{
		if (sceneLoadInProgress)
		{
			return null;
		}
		sceneLoadInProgress = true;
		CrackHouseCrashGuard.Note("BeginSceneLoadByIndex: " + buildIndex);
		try { Application.backgroundLoadingPriority = ThreadPriority.High; } catch (System.Exception) { }
		return SceneManager.LoadSceneAsync(buildIndex);
	}

	private static void ApplyFrameRate()
	{
		try
		{
			QualitySettings.SetQualityLevel(0, true);
			QualitySettings.pixelLightCount = 0;
			QualitySettings.shadows = ShadowQuality.Disable;
			QualitySettings.shadowResolution = ShadowResolution.Low;
			QualitySettings.shadowDistance = 0f;
			QualitySettings.antiAliasing = 4;
			QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
			QualitySettings.softParticles = false;
			QualitySettings.softVegetation = false;
			QualitySettings.realtimeReflectionProbes = false;
			QualitySettings.vSyncCount = 0;
			QualitySettings.lodBias = 0.3f;
			QualitySettings.maximumLODLevel = 0;
			QualitySettings.particleRaycastBudget = 4;
			QualitySettings.masterTextureLimit = 0;
			float rd = PlayerPrefs.GetFloat("RenderDistance");
			if (rd <= 0f || rd > 500f)
			{
				PlayerPrefs.SetFloat("RenderDistance", 500f);
			}
			QualitySettings.maxQueuedFrames = 1;
			Application.targetFrameRate = 90;
			Application.runInBackground = true;
			Screen.sleepTimeout = SleepTimeout.NeverSleep;
		}
		catch (System.Exception)
		{
		}
	}

	private static void ResetSceneState()
	{
		eventSystemFixed = false;
		nextLegacyPoll = 0f;
		legacyChecks = 0;
		nextMenuPoll = 0f;
		// Keep re-applying the menu unlocks for 3 seconds after the scene
		// loads so MainMenuScript.Start() can never leave modes locked.
		menuUnlockUntil = Time.unscaledTime + 3f;
		mainMenuScript = null;
		extraCameras.Clear();
		finaleCamera = null;
		finaleListener = null;
		finaleAnimator = null;
		finaleReleased = false;
		CrackHouseFastFind.Reset();
		CrackHouseMobileInput.ClearAll();
		nextFpsPoll = 0f;
		nextCameraGuard = 0f;
		heartbeatCount = 0;
		nextHeartbeat = Time.unscaledTime + 1f;
		nextDebugEnsure = Time.unscaledTime + 0.25f;
		nextSceneCleanup = Time.unscaledTime + 2f;
		pendingCleanups = 2;
		nextMenuCleanup = Time.unscaledTime + 20f;
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("CrackHouseMobileRuntime");
		go.hideFlags = HideFlags.HideInHierarchy;
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<CrackHouseMobileRuntimeRunner>();
		go.AddComponent<CrackHouseMobileControls>();
		go.AddComponent<CrackHouseKeyboardFix>();
		go.AddComponent<CrackHouseUiAspectFix>();
		go.AddComponent<CrackHouseUiTouchFix>();
	}

	private static void Apply()
	{
		EnsureEventSystem();
		DisableLegacyMobileControls();
		OptimizeScene();
		Poll();
	}

	private static void OptimizeScene()
	{
		try
		{
			// Walk the loaded scene once: no Resources.FindObjectsOfTypeAll and no
			// all-MonoBehaviour scan on scene load.
			Scene activeSc = SceneManager.GetActiveScene();
			if (activeSc.IsValid() && activeSc.isLoaded)
			{
				GameObject[] roots = activeSc.GetRootGameObjects();
				for (int r = 0; r < roots.Length; r++)
				{
					GameObject root = roots[r];
					if (root == null) continue;
					Camera[] cams = root.GetComponentsInChildren<Camera>(true);
					for (int i = 0; i < cams.Length; i++)
					{
						Camera cam = cams[i];
						if (cam == null) continue;
						cam.allowHDR = false;
						cam.allowMSAA = true;
						cam.useOcclusionCulling = false;
						if (cam.name == "Camera" && cam.transform.parent != null && cam.transform.parent.name == "NeilFinaleCutscene")
						{
							SetupFinaleGuard(cam);
							continue;
						}
						if (cam.name == "CameraAboveLayer")
						{
							TrackExtraCamera(cam);
							KillExtraCamera(cam);
						}
						MonoBehaviour[] camComps = cam.GetComponents<MonoBehaviour>();
						for (int j = 0; j < camComps.Length; j++)
						{
							MonoBehaviour mb = camComps[j];
							if (mb == null || !mb.enabled) continue;
							string tn = mb.GetType().Name;
							if (tn == "PostProcessLayer" || tn == "PostProcessVolume" || tn == "CameraFOVFollower")
							{
								mb.enabled = false;
							}
						}
					}
				}
			}
			Light[] lights = Object.FindObjectsOfType<Light>();
			for (int i = 0; i < lights.Length; i++)
			{
				Light l = lights[i];
				if (l == null) continue;
				l.shadows = LightShadows.None;
				if (l.renderMode == LightRenderMode.ForcePixel)
				{
					l.renderMode = LightRenderMode.ForceVertex;
				}
			}
			// "Load bald" reads Saved variables that don't exist on a fresh
			// install and throws every launch; its graph aborts anyway.
			GameObject loadBald = GameObject.Find("Load bald");
			if (loadBald != null)
			{
				MonoBehaviour[] lb = loadBald.GetComponents<MonoBehaviour>();
				for (int i = 0; i < lb.Length; i++)
				{
					if (lb[i] != null && lb[i].GetType().Name == "FlowMachine")
					{
						lb[i].enabled = false;
					}
				}
			}
		}
		catch (System.Exception)
		{
		}
	}

	private static void SetupFinaleGuard(Camera cam)
	{
		finaleCamera = cam;
		finaleListener = cam.GetComponent<AudioListener>();
		finaleAnimator = cam.GetComponent<Animator>();
		finaleReleased = false;
		cam.enabled = false;
		if (finaleListener != null)
		{
			finaleListener.enabled = false;
		}
	}

	private static void GuardFinaleCamera()
	{
		if (finaleReleased)
		{
			return;
		}
		if (finaleCamera == null)
		{
			finaleReleased = true;
			return;
		}
		if (!finaleCamera.gameObject.activeInHierarchy)
		{
			if (finaleCamera.enabled) finaleCamera.enabled = false;
			if (finaleListener != null && finaleListener.enabled) finaleListener.enabled = false;
			return;
		}
		bool zooming = false;
		if (finaleAnimator != null)
		{
			AnimatorStateInfo state = finaleAnimator.GetCurrentAnimatorStateInfo(0);
			zooming = state.IsName("FinaleCameraZoom");
		}
		if (zooming)
		{
			finaleCamera.enabled = true;
			if (finaleListener != null) finaleListener.enabled = true;
			finaleReleased = true;
			finaleCamera = null;
			finaleListener = null;
			finaleAnimator = null;
			CrackHouseCrashGuard.Note("Finale camera enabled");
		}
		else
		{
			if (finaleCamera.enabled) finaleCamera.enabled = false;
			if (finaleListener != null && finaleListener.enabled) finaleListener.enabled = false;
		}
	}

	private static void TrackExtraCamera(Camera cam)
	{
		if (cam != null && !extraCameras.Contains(cam))
		{
			extraCameras.Add(cam);
		}
	}

	private static void KillExtraCamera(Camera cam)
	{
		if (cam == null) return;
		if (cam.enabled) cam.enabled = false;
		MonoBehaviour[] comps = cam.GetComponents<MonoBehaviour>();
		for (int i = 0; i < comps.Length; i++)
		{
			MonoBehaviour mb = comps[i];
			if (mb == null || !mb.enabled) continue;
			string tn = mb.GetType().Name;
			if (tn == "CameraFOVFollower" || tn == "PostProcessLayer" || tn == "PostProcessVolume")
			{
				mb.enabled = false;
			}
		}
	}

	private static void GuardExtraCameras()
	{
		for (int i = extraCameras.Count - 1; i >= 0; i--)
		{
			Camera cam = extraCameras[i];
			if (cam == null)
			{
				extraCameras.RemoveAt(i);
				continue;
			}
			if (cam.enabled)
			{
				KillExtraCamera(cam);
			}
		}
	}

	private static void DisableLegacyMobileControls()
	{
		GameObject mcRoot = GameObject.Find("MobileControls");
		if (mcRoot != null && mcRoot.activeSelf)
		{
			mcRoot.SetActive(false);
		}
		MobileController[] mcs = Object.FindObjectsOfType<MobileController>();
		for (int i = 0; i < mcs.Length; i++)
		{
			MobileController mc = mcs[i];
			if (mc == null || !mc.gameObject.scene.IsValid() || mc.gameObject.scene != SceneManager.GetActiveScene())
			{
				continue;
			}
			if (mc.enabled) mc.enabled = false;
			if (mc.simpleControls != null && mc.simpleControls.activeSelf) mc.simpleControls.SetActive(false);
			if (mc.proControls != null && mc.proControls.activeSelf) mc.proControls.SetActive(false);
			if (mc.gameObject.activeSelf) mc.gameObject.SetActive(false);
		}
	}

	private static void EnsureEventSystem()
	{
		if (eventSystemFixed && EventSystem.current != null)
		{
			return;
		}
		eventSystemFixed = false;
		Scene active = SceneManager.GetActiveScene();
		EventSystem existing = EventSystem.current;
		if (existing != null && (existing.gameObject.scene != active || !existing.gameObject.activeInHierarchy || !existing.enabled))
		{
			existing = null;
		}
		if (existing == null)
		{
			EventSystem[] all = Resources.FindObjectsOfTypeAll<EventSystem>();
			for (int i = 0; i < all.Length; i++)
			{
				EventSystem es = all[i];
				if (es != null && es.enabled && es.gameObject.activeInHierarchy && es.gameObject.scene == active && es.gameObject.scene.IsValid())
				{
					existing = es;
					break;
				}
			}
		}
		if (existing == null)
		{
			GameObject go = new GameObject("EventSystem");
			EventSystem es = go.AddComponent<EventSystem>();
			es.pixelDragThreshold = 40;
			go.AddComponent<StandaloneInputModule>();
			eventSystemFixed = true;
			return;
		}
		// Touch jitter while tapping menu buttons used to drag the ScrollRect
		// list and shift the buttons around; require a longer drag to scroll.
		if (existing.pixelDragThreshold < 40)
		{
			existing.pixelDragThreshold = 40;
		}
		MonoBehaviour[] modules = existing.GetComponents<MonoBehaviour>();
		for (int i = 0; i < modules.Length; i++)
		{
			MonoBehaviour mb = modules[i];
			if (mb != null && mb.GetType().Name == "InputSystemUIInputModule" && mb.enabled)
			{
				mb.enabled = false;
			}
		}
		StandaloneInputModule standalone = existing.GetComponent<StandaloneInputModule>();
		if (standalone == null)
		{
			standalone = existing.gameObject.AddComponent<StandaloneInputModule>();
		}
		standalone.enabled = true;
		if (!existing.gameObject.activeSelf) existing.gameObject.SetActive(true);
		if (!existing.enabled) existing.enabled = true;
		eventSystemFixed = true;
	}

	internal static void Poll()
	{
		if (Time.unscaledTime >= nextFpsPoll)
		{
			nextFpsPoll = Time.unscaledTime + 1f;
			if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;
			if (Application.targetFrameRate != 90) Application.targetFrameRate = 90;
			if (QualitySettings.masterTextureLimit != 0) QualitySettings.masterTextureLimit = 0;
			if (QualitySettings.antiAliasing != 4) QualitySettings.antiAliasing = 4;
		}
		GuardFinaleCamera();
		if (Time.unscaledTime >= nextCameraGuard)
		{
			nextCameraGuard = Time.unscaledTime + 1f;
			GuardExtraCameras();
		}
		if (!eventSystemFixed || EventSystem.current == null)
		{
			EnsureEventSystem();
		}
		if (heartbeatCount < 10 && Time.unscaledTime >= nextHeartbeat)
		{
			nextHeartbeat = Time.unscaledTime + 1f;
			heartbeatCount++;
			string aliveScene = SceneManager.GetActiveScene().name;
			int fps = Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime));
			long memMb = 0;
			try { memMb = Profiler.GetTotalAllocatedMemoryLong() / (1024L * 1024L); } catch (System.Exception) { }
			CrackHouseCrashGuard.Note("alive " + aliveScene + " +" + heartbeatCount + "s frame=" + Time.frameCount + " fps~" + fps + " mem=" + memMb + "MB");
		}
		if (legacyChecks < 3 && Time.unscaledTime >= nextLegacyPoll)
		{
			nextLegacyPoll = Time.unscaledTime + 1f;
			legacyChecks++;
			DisableLegacyMobileControls();
		}
		if (Time.unscaledTime >= nextDebugEnsure)
		{
			nextDebugEnsure = Time.unscaledTime + 1f;
			EnsureDebugState();
		}
		if (Time.unscaledTime <= menuUnlockUntil && Time.unscaledTime >= nextMenuPoll)
		{
			nextMenuPoll = Time.unscaledTime + 0.15f;
			UnlockMenuModes();
		}
		CleanupTick();
	}

	private static void EnsureDebugState()
	{
		try
		{
			if (PlayerPrefs.GetInt("modmenu", 1) != 1)
			{
				PlayerPrefs.SetInt("modmenu", 1);
				PlayerPrefs.Save();
			}
			PlayerStats stats = CrackHouseFastFind.CachedPlayerStats();
			if (stats != null && stats.data != null && !stats.data.Debug)
			{
				stats.data.Debug = true;
			}
		}
		catch (System.Exception)
		{
		}
	}

	private static void UnlockMenuModes()
	{
		try
		{
			if (SceneManager.GetActiveScene().name != "MainMenu")
			{
				return;
			}
			if (mainMenuScript == null) mainMenuScript = MainMenuScript.current;
			if (mainMenuScript == null) mainMenuScript = Object.FindObjectOfType<MainMenuScript>();
			PlayerStats stats = CrackHouseFastFind.CachedPlayerStats();
			if (mainMenuScript == null && stats == null)
			{
				return;
			}
			// Unlock Ishaan mode without touching completion flags/badges
			// (storyModeWon, beatHardMode, theEnd).
			if (stats != null && stats.data != null && !stats.data.ishaanModeUnlocked)
			{
				stats.data.ishaanModeUnlocked = true;
			}
			if (mainMenuScript != null)
			{
				MainMenuScript mms = mainMenuScript;
				if (mms.grayOutBeforeStoryComplete != null)
				{
					for (int i = 0; i < mms.grayOutBeforeStoryComplete.Length; i++)
					{
						Button b = mms.grayOutBeforeStoryComplete[i];
						if (b == null) continue;
						if (!b.interactable) b.interactable = true;
						Image img = b.GetComponent<Image>();
						if (img != null && img.color != Color.white) img.color = Color.white;
						if (b.transform.childCount > 0)
						{
							Image ci = b.transform.GetChild(0).GetComponent<Image>();
							if (ci != null && ci.color != Color.white) ci.color = Color.white;
						}
					}
				}
				if (mms.ishaanMode != null && !mms.ishaanMode.activeSelf)
				{
					mms.ishaanMode.SetActive(true);
				}
				if (mms.collIshaan != null && !mms.collIshaan.activeSelf)
				{
					mms.collIshaan.SetActive(true);
				}
				if (mms.hardRecordText != null && !mms.hardRecordText.activeSelf)
				{
					mms.hardRecordText.SetActive(true);
				}
			}
		}
		catch (System.Exception)
		{
		}
	}

	private static void CleanupTick()
	{
		if (pendingCleanups > 0 && Time.unscaledTime >= nextSceneCleanup)
		{
			pendingCleanups--;
			DoMemoryCleanup(false);
			nextSceneCleanup = Time.unscaledTime + 1.5f;
		}
		string sc = SceneManager.GetActiveScene().name;
		if ((sc == "MainMenu" || sc == "SaveFileSelection") && Time.unscaledTime >= nextMenuCleanup)
		{
			nextMenuCleanup = Time.unscaledTime + 30f;
			DoMemoryCleanup(false);
		}
	}

	private static void DoMemoryCleanup(bool aggressive)
	{
		try
		{
			if (aggressive)
			{
				System.GC.Collect();
			}
			if (cleanupOp == null || cleanupOp.isDone)
			{
				cleanupOp = Resources.UnloadUnusedAssets();
			}
			CrackHouseCrashGuard.Note("memory cleanup" + (aggressive ? " (lowMemory)" : ""));
		}
		catch (System.Exception)
		{
		}
	}
}

internal sealed class CrackHouseMobileRuntimeRunner : MonoBehaviour
{
	private void Update()
	{
		CrackHouseMobilePatch.Poll();
	}
}
