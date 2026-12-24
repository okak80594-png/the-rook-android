using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime-only glue for the CrackHouse mobile port:
//  - CF2 is the only touch controls layer
//  - forces EventSystem/StandaloneInputModule so UI buttons & toggles work
//  - 60 FPS target, full-resolution textures
//  - Debug Menu unlocked from the start (Debug toggle visible + on), and the
//    original Bolt graph on "Mod Menu Handler" replaced by equivalent code
//    (Debug toggle -> gc.ENABLED + Modmenu root, Tab -> Mod menu 2 + mute).
public static class CrackHouseMobilePatch
{
	private static bool hooked;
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
	private static bool sceneLoadInProgress;

	private static float nextFpsPoll;
	private static float nextCameraGuard;
	private static float nextHeartbeat;
	private static int heartbeatCount;

	private static readonly List<Camera> extraCameras = new List<Camera>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Init()
	{
		if (!hooked)
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			hooked = true;
		}
		EnsureRunner();
		ApplyFrameRate();
		ResetSceneState();
		Apply();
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
			Application.targetFrameRate = 60;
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
		gc = null;
		debugToggle = null;
		modMenuRoot = null;
		modMenu2 = null;
		debugInfo = null;
		debugHint = null;
		debugListenerAttached = false;
		debugAutoEnabled = false;
		nextDebugSearch = 0f;
		nextMenuPoll = 0f;
		// Keep re-applying the menu unlocks for 3 seconds after the scene
		// loads so MainMenuScript.Start() can never leave modes locked.
		menuUnlockUntil = Time.unscaledTime + 3f;
		extraCameras.Clear();
		CrackHouseFastFind.Reset();
		CrackHouseMobileInput.ClearAll();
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
			// Post-processing stack + HDR + shadows are the heaviest mobile costs.
			MonoBehaviour[] behaviours = Object.FindObjectsOfType<MonoBehaviour>();
			for (int i = 0; i < behaviours.Length; i++)
			{
				MonoBehaviour mb = behaviours[i];
				if (mb == null) continue;
				string tn = mb.GetType().Name;
				if ((tn == "PostProcessLayer" || tn == "CameraFOVFollower") && mb.enabled)
				{
					mb.enabled = false;
				}
			}
			Camera[] cams = Object.FindObjectsOfType<Camera>();
			for (int i = 0; i < cams.Length; i++)
			{
				Camera cam = cams[i];
				if (cam == null) continue;
				cam.allowHDR = false;
				cam.allowMSAA = false;
				cam.useOcclusionCulling = false;
				if (cam.name == "CameraAboveLayer")
				{
					TrackExtraCamera(cam);
					KillExtraCamera(cam);
				}
			}
			// Also kill CameraAboveLayer copies sitting on inactive objects so they
			// never wake up later with their FOV follower / extra pass.
			Scene activeSc = SceneManager.GetActiveScene();
			Camera[] allCams = Resources.FindObjectsOfTypeAll<Camera>();
			for (int i = 0; i < allCams.Length; i++)
			{
				Camera cam = allCams[i];
				if (cam != null && cam.name == "CameraAboveLayer" && cam.gameObject.scene == activeSc)
				{
					TrackExtraCamera(cam);
					KillExtraCamera(cam);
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
		MobileController[] mcs = Resources.FindObjectsOfTypeAll<MobileController>();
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
			if (Application.targetFrameRate != 60) Application.targetFrameRate = 60;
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
		if (Time.unscaledTime >= nextLegacyPoll)
		{
			nextLegacyPoll = Time.unscaledTime + 1f;
			DisableLegacyMobileControls();
		}
		if (Time.unscaledTime >= nextDebugSearch)
		{
			nextDebugSearch = Time.unscaledTime + 0.25f;
			PollDebugMenu();
		}
		if (Time.unscaledTime <= menuUnlockUntil && Time.unscaledTime >= nextMenuPoll)
		{
			nextMenuPoll = Time.unscaledTime + 0.15f;
			UnlockMenuModes();
		}
		HandleTab();
	}

	private static Transform FindSceneTransform(string name, Scene scene)
	{
		Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
		for (int i = 0; i < all.Length; i++)
		{
			Transform t = all[i];
			if (t != null && t.name == name && t.gameObject.scene == scene && t.gameObject.scene.IsValid())
			{
				return t;
			}
		}
		return null;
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
			gc = Object.FindObjectOfType<GameControllerScript>();
		}
		if (gc == null)
		{
			return;
		}

		if (debugToggle == null)
		{
			Transform pauseT = FindSceneTransform("PauseMenu", scene);
			if (pauseT != null)
			{
				Transform dbg = pauseT.Find("Debug");
				if (dbg != null)
				{
					debugToggle = dbg.GetComponent<Toggle>();
				}
				if (dbg != null && !dbg.gameObject.activeSelf)
				{
					dbg.gameObject.SetActive(true);
				}
				Transform hintT = pauseT.Find("Debug hint");
				if (hintT != null && hintT.gameObject.activeSelf)
				{
					hintT.gameObject.SetActive(false);
				}
			}
		}

		if (modMenuRoot == null)
		{
			Transform rootT = FindSceneTransform("Modmenu", scene);
			if (rootT != null)
			{
				modMenuRoot = rootT.gameObject;
				Transform md2 = rootT.Find("DebugModeText/Mod menu 2");
				if (md2 != null) modMenu2 = md2.gameObject;
				Transform info = rootT.Find("DebugModeText/Info");
				if (info != null) debugInfo = info.gameObject;
			}
		}

		// Disable only the original Tab/Debug-toggle Bolt FlowMachine on the
		// "Mod Menu Handler" object; the mod menu buttons' own graphs stay alive.
		if (!debugListenerAttached)
		{
			GameObject handler = GameObject.Find("Mod Menu Handler");
			if (handler == null)
			{
				Transform ht = FindSceneTransform("Mod Menu Handler", scene);
				if (ht != null) handler = ht.gameObject;
			}
			if (handler != null)
			{
				MonoBehaviour[] comps = handler.GetComponents<MonoBehaviour>();
				for (int i = 0; i < comps.Length; i++)
				{
					MonoBehaviour mb = comps[i];
					if (mb != null && mb.GetType().Name == "FlowMachine")
					{
						mb.enabled = false;
					}
				}
			}
			if (debugToggle != null)
			{
				debugToggle.onValueChanged.AddListener(OnDebugToggleChanged);
				debugListenerAttached = true;
			}
		}

		if (debugToggle != null)
		{
			if (!debugToggle.interactable) debugToggle.interactable = true;
			if (debugToggle.gameObject.activeSelf) debugToggle.gameObject.SetActive(true);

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

	private static void UnlockMenuModes()
	{
		try
		{
			if (SceneManager.GetActiveScene().name != "MainMenu")
			{
				return;
			}
			MainMenuScript mms = Object.FindObjectOfType<MainMenuScript>();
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
}

internal sealed class CrackHouseMobileRuntimeRunner : MonoBehaviour
{
	private void Update()
	{
		CrackHouseMobilePatch.Poll();
	}
}
