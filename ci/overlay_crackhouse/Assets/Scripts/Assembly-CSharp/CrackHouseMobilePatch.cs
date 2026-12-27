using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime-only glue for the CrackHouse mobile port:
//  - CF2 is the only touch controls layer
//  - forces EventSystem/StandaloneInputModule so UI buttons & toggles work
//  - forced 70 FPS target, full-resolution textures
//  - Debug Menu unlocked from the start (Debug toggle visible + on), and the
//    original Bolt graph on "Mod Menu Handler" replaced by equivalent code
//    (Debug toggle -> gc.ENABLED + Modmenu root, Tab -> Mod menu 2 + mute).
//  - staged scene loading (unload old scene before loading the next) + deferred lowMemory cleanup.
public static class CrackHouseMobilePatch
{
	private static bool hooked;
	private static bool lowMemoryHooked;
	private static CrackHouseMobileRuntimeRunner runner;

	private static bool eventSystemFixed;
	private static float nextLegacyPoll;

	private static GameControllerScript gc;
	private static Toggle debugToggle;
	private static GameObject modMenuRoot;
	private static GameObject modMenu2;
	private static GameObject debugInfo;
	private static GameObject debugHint;
	private static bool debugListenerAttached;
	private static bool debugAutoEnabled;
	private static float nextDebugSearch;
	private static float nextMenuPoll;
	private static float menuUnlockUntil;
	private static Transform pauseMenuTransform;
	private static Transform modMenuTransform;
	private static Transform modMenuHandlerTransform;
	private static int debugSceneHandle = -999999;
	private static int debugScanAttempts;
	private static bool debugHandlerDisabled;
	private static int legacyChecks;
	private static MainMenuScript mainMenuScript;

	private static float nextFpsPoll;
	private static float nextCameraGuard;
	private static float nextHeartbeat;
	private static Camera menuPreviewCamera;
	private static float nextMenuPreviewRender;
	private static int heartbeatCount;
	private static float lowMemoryCleanupAt = -1f;
	private static float lastLowMemoryAt = -100f;
	private static float nextAllowedCleanup;

	private static readonly List<Camera> extraCameras = new List<Camera>();

	private static Camera finaleCamera;
	private static AudioListener finaleListener;
	private static Animator finaleAnimator;
	private static bool finaleReleased;
	private static int hudFixedScene = -999999;
	private static int warningSceneHandle = -999999;
	private static float warningSince;
	private static bool warningTap;
	private static Transform timerHolder;
	private static Quaternion timerBaseRot = Quaternion.identity;
	private static float beatPulseStart = -100f;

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
		lastLowMemoryAt = Time.unscaledTime;
		// Never run GC.Collect / UnloadUnusedAssets inside the callback:
		// doing that synchronously under memory pressure stalled/killed the
		// app. Defer one throttled async unused-assets pass instead.
		if (lowMemoryCleanupAt < 0f)
		{
			lowMemoryCleanupAt = Time.unscaledTime + 2f;
		}
	}

	internal static bool IsMemoryPressured()
	{
		if (lowMemoryCleanupAt >= 0f) return true;
		return Time.unscaledTime - lastLowMemoryAt < 20f;
	}

	private static void HandleLowMemoryCleanup()
	{
		if (lowMemoryCleanupAt < 0f) return;
		float now = Time.unscaledTime;
		if (now < lowMemoryCleanupAt) return;
		if (CrackHouseSceneLoader.IsBusy) return;
		lowMemoryCleanupAt = -1f;
		if (now < nextAllowedCleanup) return;
		nextAllowedCleanup = now + 30f;
		try
		{
			Resources.UnloadUnusedAssets();
			CrackHouseCrashGuard.Note("unused assets unload requested");
		}
		catch (System.Exception)
		{
		}
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (CrackHouseSceneLoader.IsTransitionScene(scene.name))
		{
			CrackHouseCrashGuard.Note("OnSceneLoaded (transition scene): " + scene.name);
			return;
		}
		try { Application.backgroundLoadingPriority = ThreadPriority.BelowNormal; } catch (System.Exception) { }
		CrackHouseCrashGuard.Note("OnSceneLoaded begin: " + scene.name);
		EnsureRunner();
		ApplyFrameRate();
		ResetSceneState();
		CaptureTimerBase(scene);
		CrackHouseCrashGuard.Note("Apply start: " + scene.name);
		Apply();
		CrackHouseCrashGuard.Note("Apply done: " + scene.name);
	}

	// Called by every scene load in the game (LoadingScreen, direct
	// LoadScene/LoadSceneAsync calls). The request is queued and handled by
	// CrackHouseLoadingOverlay: old scene roots are destroyed and
	// Resources.UnloadUnusedAssets completes before the next scene loads.
	public static void RequestScene(string sceneName)
	{
		CrackHouseSceneLoader.Request(sceneName);
	}

	public static void RequestScene(int buildIndex)
	{
		CrackHouseSceneLoader.Request(buildIndex);
	}

	// Drops every persistent reference into the old scene before its roots are
	// destroyed so UnloadUnusedAssets can actually free the old textures.
	internal static void PrepareForSceneLoad()
	{
		gc = null;
		debugToggle = null;
		modMenuRoot = null;
		modMenu2 = null;
		debugInfo = null;
		debugHint = null;
		pauseMenuTransform = null;
		modMenuTransform = null;
		modMenuHandlerTransform = null;
		debugListenerAttached = false;
		debugAutoEnabled = false;
		debugHandlerDisabled = false;
		debugScanAttempts = 0;
		debugSceneHandle = -999999;
		mainMenuScript = null;
		menuPreviewCamera = null;
		nextMenuPreviewRender = 0f;
		lowMemoryCleanupAt = -1f;
		extraCameras.Clear();
		finaleCamera = null;
		finaleListener = null;
		finaleAnimator = null;
		finaleReleased = false;
		eventSystemFixed = false;
		CrackHouseFastFind.Reset();
		CrackHouseMobileInput.ClearAll();
		CrackHouseMobileControls.ResetForSceneLoad();
		CrackHouseFullscreenFitter.ResetForSceneLoad();
		warningSceneHandle = -999999;
		warningTap = false;
		timerHolder = null;
		timerBaseRot = Quaternion.identity;
		beatPulseStart = -100f;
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
			QualitySettings.antiAliasing = 0;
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
			try { QualitySettings.asyncUploadTimeSlice = 8; } catch (System.Exception) { }
			try { QualitySettings.asyncUploadBufferSize = 32; } catch (System.Exception) { }
			Application.targetFrameRate = 70;
			Application.runInBackground = true;
			Screen.sleepTimeout = SleepTimeout.NeverSleep;
			try
			{
				if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow)
				{
					Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
				}
			}
			catch (System.Exception)
			{
			}
		}
		catch (System.Exception)
		{
		}
	}

	private static void ResetSceneState()
	{
		eventSystemFixed = false;
		nextLegacyPoll = 0f;
		gc = null;
		debugToggle = null;
		modMenuRoot = null;
		modMenu2 = null;
		debugInfo = null;
		debugHint = null;
		debugListenerAttached = false;
		debugAutoEnabled = false;
		debugHandlerDisabled = false;
		debugScanAttempts = 0;
		debugSceneHandle = -999999;
		pauseMenuTransform = null;
		modMenuTransform = null;
		modMenuHandlerTransform = null;
		mainMenuScript = null;
		legacyChecks = 0;
		nextDebugSearch = 0f;
		nextMenuPoll = 0f;
		// Keep re-applying the menu unlocks for 3 seconds after the scene
		// loads so MainMenuScript.Start() can never leave modes locked.
		menuUnlockUntil = Time.unscaledTime + 3f;
		menuPreviewCamera = null;
		nextMenuPreviewRender = 0f;
		extraCameras.Clear();
		finaleCamera = null;
		finaleListener = null;
		finaleAnimator = null;
		finaleReleased = false;
		hudFixedScene = -999999;
		CrackHouseFastFind.Reset();
		CrackHouseMobileInput.ClearAll();
		warningSceneHandle = -999999;
		warningTap = false;
		timerHolder = null;
		timerBaseRot = Quaternion.identity;
		beatPulseStart = -100f;
		nextFpsPoll = 0f;
		nextCameraGuard = 0f;
		heartbeatCount = 0;
		nextHeartbeat = Time.unscaledTime + 1f;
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
		go.AddComponent<CrackHouseLoadingOverlay>();
		go.AddComponent<CrackHouseFullscreenFitter>();
	}

	private static void Apply()
	{
		EnsureEventSystem();
		DisableLegacyMobileControls();
		OptimizeScene();
		Poll();
		CrackHouseFullscreenFitter.FitNow();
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
						cam.allowMSAA = false;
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
							if (tn == "PostProcessLayer" || tn == "CameraFOVFollower")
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
			if (activeSc.IsValid() && activeSc.isLoaded && activeSc.name == "MainMenu")
			{
				OptimizeMainMenu(activeSc);
			}
			if (activeSc.IsValid() && activeSc.isLoaded && activeSc.name == "School")
			{
				OptimizeSchoolObstacles();
			}
		}
		catch (System.Exception)
		{
		}
	}

	// School has ~2500 NavMeshObstacles on static walls/props. Non-carving
	// obstacles only add per-agent avoidance work; the baked NavMesh already
	// blocks static geometry, so disable the redundant scenery ones once.
	private static void OptimizeSchoolObstacles()
	{
		try
		{
			NavMeshObstacle[] obstacles = Object.FindObjectsOfType<NavMeshObstacle>();
			int disabled = 0;
			for (int i = 0; i < obstacles.Length; i++)
			{
				NavMeshObstacle ob = obstacles[i];
				if (ob == null || ob.carving || !ob.enabled) continue;
				string n = ob.gameObject.name;
				if (n.StartsWith("Wall") || n.StartsWith("Grass") || n.StartsWith("Poster") || n.StartsWith("Ceiling") || n.StartsWith("Floor") || n.StartsWith("Window"))
				{
					ob.enabled = false;
					disabled++;
				}
			}
			CrackHouseCrashGuard.Note("School redundant obstacles disabled: " + disabled);
		}
		catch (System.Exception)
		{
		}
	}

	// The main menu has no NavMesh (m_NavMeshData: null) yet keeps 112 active
	// NavMeshObstacles + a NavMeshAgent; Unity rebuilds/carves them every time
	// menu objects move. Also throttle the second camera that renders the
	// 500x500 character preview RenderTexture to ~15 fps.
	private static void OptimizeMainMenu(Scene scene)
	{
		try
		{
			GameObject[] roots = scene.GetRootGameObjects();
			int navOff = 0;
			bool previewFound = false;
			for (int i = 0; i < roots.Length; i++)
			{
				GameObject root = roots[i];
				if (root == null) continue;
				NavMeshObstacle[] obstacles = root.GetComponentsInChildren<NavMeshObstacle>(true);
				for (int j = 0; j < obstacles.Length; j++)
				{
					NavMeshObstacle ob = obstacles[j];
					if (ob != null && ob.enabled)
					{
						ob.enabled = false;
						navOff++;
					}
				}
				NavMeshAgent[] agents = root.GetComponentsInChildren<NavMeshAgent>(true);
				for (int j = 0; j < agents.Length; j++)
				{
					NavMeshAgent ag = agents[j];
					if (ag != null && ag.enabled)
					{
						ag.enabled = false;
						navOff++;
					}
				}
				Camera[] cams = root.GetComponentsInChildren<Camera>(true);
				for (int j = 0; j < cams.Length; j++)
				{
					Camera cam = cams[j];
					if (cam != null && cam.targetTexture != null && cam.name == "Camera")
					{
						menuPreviewCamera = cam;
						if (cam.enabled) cam.enabled = false;
						nextMenuPreviewRender = 0f;
						previewFound = true;
					}
				}
			}
			CrackHouseCrashGuard.Note("MainMenu optimized: navOff=" + navOff + " preview=" + previewFound);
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
		HandleLowMemoryCleanup();
		if (Time.unscaledTime >= nextFpsPoll)
		{
			nextFpsPoll = Time.unscaledTime + 1f;
			if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;
			if (Application.targetFrameRate != 70) Application.targetFrameRate = 70;
			if (QualitySettings.masterTextureLimit != 0) QualitySettings.masterTextureLimit = 0;
			if (QualitySettings.antiAliasing != 0) QualitySettings.antiAliasing = 0;
		}
		GuardFinaleCamera();
		if (menuPreviewCamera != null && Time.unscaledTime >= nextMenuPreviewRender)
		{
			nextMenuPreviewRender = Time.unscaledTime + 1f / 15f;
			try { menuPreviewCamera.Render(); } catch (System.Exception) { }
		}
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
			if (aliveScene != "MainMenu")
			{
				int fps = Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime));
				CrackHouseCrashGuard.Note("alive " + aliveScene + " +" + heartbeatCount + "s frame=" + Time.frameCount + " fps~" + fps);
			}
		}
		if (legacyChecks < 3 && Time.unscaledTime >= nextLegacyPoll)
		{
			nextLegacyPoll = Time.unscaledTime + 1f;
			legacyChecks++;
			DisableLegacyMobileControls();
		}
		if (Time.unscaledTime >= nextDebugSearch)
		{
			nextDebugSearch = Time.unscaledTime + 0.5f;
			PollDebugMenu();
		}
		if (Time.unscaledTime <= menuUnlockUntil && Time.unscaledTime >= nextMenuPoll)
		{
			nextMenuPoll = Time.unscaledTime + 0.3f;
			UnlockMenuModes();
		}
		HandleWarning();
		HandleTab();
	}

	// Warning scene must advance on a tap/key AND never get stuck if the load
	// request arrives while the previous scene is still finalizing. The old
	// Canvas script set a one-shot "loading" flag and dropped the request, so
	// any touch (or a slow first frame) froze the screen forever.
	private static void HandleWarning()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (scene.name != "Warning")
		{
			warningSceneHandle = -999999;
			warningTap = false;
			return;
		}
		if (scene.handle != warningSceneHandle)
		{
			warningSceneHandle = scene.handle;
			warningSince = Time.unscaledTime;
			warningTap = false;
		}
		if (!warningTap)
		{
			int tc = Input.touchCount;
			for (int i = 0; i < tc; i++)
			{
				if (Input.GetTouch(i).phase == TouchPhase.Began)
				{
					warningTap = true;
					break;
				}
			}
			if (!warningTap && (Input.GetMouseButtonDown(0) || Input.anyKeyDown))
			{
				warningTap = true;
			}
		}
		if ((warningTap || Time.unscaledTime - warningSince >= 6f) && !CrackHouseSceneLoader.IsBusy)
		{
			warningTap = false;
			CrackHouseMobilePatch.RequestScene("SaveFileSelection");
		}
	}

	private static void ScanDebugScene(Scene scene)
	{
		if (!scene.IsValid() || !scene.isLoaded)
		{
			return;
		}
		GameObject[] roots = scene.GetRootGameObjects();
		for (int i = 0; i < roots.Length; i++)
		{
			GameObject root = roots[i];
			if (root != null)
			{
				ScanDebugTransform(root.transform);
			}
		}
	}

	private static void ScanDebugTransform(Transform t)
	{
		if (t == null)
		{
			return;
		}
		string n = t.name;
		if (pauseMenuTransform == null && n == "PauseMenu")
		{
			pauseMenuTransform = t;
		}
		else if (modMenuTransform == null && n == "Modmenu")
		{
			modMenuTransform = t;
		}
		else if (modMenuHandlerTransform == null && n == "Mod Menu Handler")
		{
			modMenuHandlerTransform = t;
		}
		if (pauseMenuTransform != null && modMenuTransform != null && modMenuHandlerTransform != null)
		{
			return;
		}
		int count = t.childCount;
		for (int i = 0; i < count; i++)
		{
			ScanDebugTransform(t.GetChild(i));
			if (pauseMenuTransform != null && modMenuTransform != null && modMenuHandlerTransform != null)
			{
				return;
			}
		}
	}

	private static void PollDebugMenu()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (scene.name != "School" && scene.name != "NeilHouse")
		{
			return;
		}
		if (gc == null)
		{
			gc = CrackHouseFastFind.CachedGameController();
		}
		if (gc == null)
		{
			return;
		}
		if (scene.handle != debugSceneHandle)
		{
			debugSceneHandle = scene.handle;
			debugScanAttempts = 0;
			pauseMenuTransform = null;
			modMenuTransform = null;
			modMenuHandlerTransform = null;
			debugToggle = null;
		}
		if (scene.name == "School" && hudFixedScene != scene.handle && gc.slots != null)
		{
			if (TryFixHud(gc))
			{
				hudFixedScene = scene.handle;
			}
		}
		if (debugScanAttempts < 4 && (pauseMenuTransform == null || modMenuTransform == null || modMenuHandlerTransform == null))
		{
			debugScanAttempts++;
			ScanDebugScene(scene);
		}

		if (debugToggle == null && pauseMenuTransform != null)
		{
			Transform dbg = pauseMenuTransform.Find("Debug");
			if (dbg != null)
			{
				debugToggle = dbg.GetComponent<Toggle>();
				if (!dbg.gameObject.activeSelf)
				{
					dbg.gameObject.SetActive(true);
				}
			}
			Transform hintT = pauseMenuTransform.Find("Debug hint");
			if (hintT != null && hintT.gameObject.activeSelf)
			{
				hintT.gameObject.SetActive(false);
			}
		}

		if (modMenuRoot == null && modMenuTransform != null)
		{
			modMenuRoot = modMenuTransform.gameObject;
			Transform md2 = modMenuTransform.Find("DebugModeText/Mod menu 2");
			if (md2 != null) modMenu2 = md2.gameObject;
			Transform info = modMenuTransform.Find("DebugModeText/Info");
			if (info != null) debugInfo = info.gameObject;
		}

		// Disable only the original Tab/Debug-toggle Bolt FlowMachine on the
		// "Mod Menu Handler" object; the mod menu buttons' own graphs stay alive.
		if (!debugHandlerDisabled && modMenuHandlerTransform != null)
		{
			MonoBehaviour[] comps = modMenuHandlerTransform.GetComponents<MonoBehaviour>();
			for (int i = 0; i < comps.Length; i++)
			{
				MonoBehaviour mb = comps[i];
				if (mb != null && mb.GetType().Name == "FlowMachine")
				{
					mb.enabled = false;
				}
			}
			debugHandlerDisabled = true;
		}
		if (!debugListenerAttached && debugToggle != null)
		{
			debugToggle.onValueChanged.AddListener(OnDebugToggleChanged);
			debugListenerAttached = true;
		}

		if (debugToggle != null)
		{
			if (!debugToggle.interactable) debugToggle.interactable = true;
			if (!debugToggle.gameObject.activeSelf) debugToggle.gameObject.SetActive(true);

			// Force the Debug toggle ON once per scene so the mod menu is ready
			// from the start (Debug Menu unlocked on launch).
			if (!debugAutoEnabled)
			{
				debugAutoEnabled = true;
				if (!debugToggle.isOn)
				{
					debugToggle.isOn = true;
				}
				ApplyDebugState(debugToggle.isOn);
			}
			else if (debugToggle.isOn != gc.ENABLED)
			{
				ApplyDebugState(debugToggle.isOn);
			}
		}
	}

	private static bool TryFixHud(GameControllerScript controller)
	{
		if (controller == null || controller.slots == null)
		{
			return false;
		}
		Transform root = controller.slots.transform;
		Transform panel = root.Find("ItemSlots");
		if (panel != null)
		{
			RectTransform rt = panel.GetComponent<RectTransform>();
			if (rt != null)
			{
				rt.anchorMin = new Vector2(0f, 0.5f);
				rt.anchorMax = new Vector2(0f, 0.5f);
				rt.pivot = new Vector2(0f, 0.5f);
				rt.anchoredPosition = new Vector2(-136f, 32.9f);
				rt.sizeDelta = new Vector2(312f, 64f);
			}
			Image img = panel.GetComponent<Image>();
			if (img != null)
			{
				img.color = new Color(0.06f, 0.06f, 0.06f, 0.55f);
				img.raycastTarget = false;
			}
		}
		Transform row = root.Find("Slots");
		if (row != null)
		{
			for (int i = 0; i < 5; i++)
			{
				Transform slot = row.Find("ItemSlot" + i);
				if (slot == null) continue;
				RectTransform srt = slot.GetComponent<RectTransform>();
				if (srt == null) continue;
				srt.anchorMin = new Vector2(0f, 0.5f);
				srt.anchorMax = new Vector2(0f, 0.5f);
				srt.pivot = new Vector2(0f, 0.5f);
				srt.sizeDelta = new Vector2(46f, 46f);
				srt.anchoredPosition = new Vector2(-71.4f + i * 59.2f, 28.5f);
			}
		}
		for (int i = 0; i < 5; i++)
		{
			Transform bg = root.Find("ItemBG" + i);
			if (bg == null) continue;
			RectTransform brt = bg.GetComponent<RectTransform>();
			if (brt == null) continue;
			brt.anchorMin = new Vector2(0f, 0.5f);
			brt.anchorMax = new Vector2(0f, 0.5f);
			brt.pivot = new Vector2(0f, 0.5f);
			brt.sizeDelta = new Vector2(51f, 48f);
			brt.anchoredPosition = new Vector2(-124.5f + i * 59.2f, 32.9f);
		}
		CrackHouseCrashGuard.Note("HUD normalized");
		return true;
	}

	private static void UnlockMenuModes()
	{
		try
		{
			if (SceneManager.GetActiveScene().name != "MainMenu")
			{
				return;
			}
			if (mainMenuScript == null) mainMenuScript = Object.FindObjectOfType<MainMenuScript>();
			MainMenuScript mms = mainMenuScript;
			PlayerStats stats = CrackHouseFastFind.PlayerStats();
			if (mms == null && stats == null)
			{
				return;
			}
			// Unlock Ishaan mode (needed by GameControllerScript.StartGame) without
			// touching completion flags/badges (storyModeWon, beatHardMode, theEnd).
			if (stats != null && stats.data != null && !stats.data.ishaanModeUnlocked)
			{
				stats.data.ishaanModeUnlocked = true;
				stats.Save();
			}
			if (mms != null)
			{
				if (mms.hardModeButton != null)
				{
					for (int i = 0; i < mms.hardModeButton.Length; i++)
					{
						Button b = mms.hardModeButton[i];
						if (b == null) continue;
						if (!b.interactable) b.interactable = true;
						Image img = b.GetComponent<Image>();
						if (img != null && img.color != Color.white) img.color = Color.white;
					}
				}
				if (mms.hardModeDesc != null)
				{
					for (int i = 0; i < mms.hardModeDesc.Length; i++)
					{
						if (mms.hardModeDesc[i] == null) continue;
						if (i == 0)
						{
							if (mms.hardModeDesc[i].text != "Can you beat Raldi's hardest challenge yet?")
								mms.hardModeDesc[i].text = "Can you beat Raldi's hardest challenge yet?";
						}
						else if (i == 1)
						{
							string dt = "10/10...\nDo you have what it takes?";
							if (mms.hardModeDesc[i].text != dt) mms.hardModeDesc[i].text = dt;
						}
					}
				}
				if (mms.ishaanMode != null && !mms.ishaanMode.activeSelf)
				{
					mms.ishaanMode.SetActive(true);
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

	private static void OnDebugToggleChanged(bool isOn)
	{
		ApplyDebugState(isOn);
	}

	private static void ApplyDebugState(bool isOn)
	{
		if (gc != null)
		{
			gc.ENABLED = isOn;
		}
		if (modMenuRoot != null)
		{
			if (modMenuRoot.activeSelf != isOn)
			{
				modMenuRoot.SetActive(isOn);
			}
		}
		if (!isOn && modMenu2 != null && modMenu2.activeSelf)
		{
			modMenu2.SetActive(false);
		}
	}

	internal static bool IsModMenuOpen()
	{
		return modMenu2 != null && modMenu2.activeSelf;
	}

	private static void HandleTab()
	{
		if (!CrackHouseMobileInput.ActionDown("Tab"))
		{
			return;
		}
		if (debugToggle == null || !debugToggle.isOn || gc == null)
		{
			return;
		}
		if (!gc.ShowDebug)
		{
			return;
		}
		PlayerScript ps = CrackHouseFastFind.Player();
		if (ps != null && ps.inNotebook)
		{
			return;
		}
		if (modMenu2 == null)
		{
			return;
		}
		if (!modMenu2.activeSelf)
		{
			modMenu2.SetActive(true);
			gc.mute();
		}
		else
		{
			modMenu2.SetActive(false);
			gc.unmute();
			if (debugInfo != null && debugInfo.activeSelf)
			{
				debugInfo.SetActive(false);
			}
		}
	}
	// Capture the authored rest rotation of the HUD TimerHolder during
	// sceneLoaded, before Start()/the HUD Animator can touch it. The School
	// scene authors it at 180 degrees; falling back to identity would flip
	// the timer icon. If the capture is missed, TickHudBeat uses the rotation
	// it sees when first locating the object.
	private static Transform FindDeep(Transform root, string name)
	{
		if (root == null) return null;
		if (root.name == name) return root;
		for (int i = 0; i < root.childCount; i++)
		{
			Transform found = FindDeep(root.GetChild(i), name);
			if (found != null) return found;
		}
		return null;
	}

	private static void CaptureTimerBase(Scene scene)
	{
		timerHolder = null;
		timerBaseRot = Quaternion.identity;
		beatPulseStart = -100f;
		try
		{
			if (!scene.IsValid() || !scene.isLoaded) return;
			if (scene.name != "School" && scene.name != "NeilHouse") return;
			GameObject[] roots = scene.GetRootGameObjects();
			Transform found = null;
			for (int i = 0; i < roots.Length && found == null; i++)
			{
				if (roots[i] != null) found = FindDeep(roots[i].transform, "TimerHolder");
			}
			if (found != null)
			{
				timerHolder = found;
				timerBaseRot = found.localRotation;
			}
		}
		catch (System.Exception)
		{
		}
	}

	public static void NotifyBeat()
	{
		beatPulseStart = Time.unscaledTime;
	}

	// Runtime beat pulse for the HUD timer icon (Baldi head): rotates the
	// TimerHolder briefly on every music beat in LateUpdate, independent of
	// the HUD Animator state machine. Restores the exact original rotation.
	public static void TickHudBeat()
	{
		try
		{
			if (timerHolder == null)
			{
				Scene sc = SceneManager.GetActiveScene();
				if (sc.name != "School" && sc.name != "NeilHouse") return;
				if (gc == null) gc = CrackHouseFastFind.CachedGameController();
				if (gc != null && gc.hud != null)
				{
					timerHolder = gc.hud.transform.Find("TimerHolder");
				}
				if (timerHolder == null)
				{
					GameObject hudGo = GameObject.Find("Hud");
					if (hudGo != null) timerHolder = hudGo.transform.Find("TimerHolder");
				}
				if (timerHolder == null) return;
				timerBaseRot = timerHolder.localRotation;
				beatPulseStart = -100f;
			}
			float elapsed = Time.unscaledTime - beatPulseStart;
			if (elapsed < 0f || elapsed > 0.55f)
			{
				if (timerHolder.localRotation != timerBaseRot) timerHolder.localRotation = timerBaseRot;
				return;
			}
			float p = elapsed / 0.55f;
			float deg = Mathf.Sin(p * Mathf.PI) * 7f * (1f - 0.35f * p);
			timerHolder.localRotation = timerBaseRot * Quaternion.AngleAxis(deg, Vector3.forward);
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

	private void LateUpdate()
	{
		CrackHouseMobilePatch.TickHudBeat();
	}
}
