using UnityEngine;

// Runs before any scene loads: Debug Menu is unlocked from the very start,
// 90 FPS target is pre-set so MaxFps.Start() does not overwrite it with 60.
public static class CrackHousePortInit
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.SetQualityLevel(0, true);
		if (PlayerPrefs.GetFloat("RenderDistance") <= 0f || PlayerPrefs.GetFloat("RenderDistance") > 85f)
		{
			PlayerPrefs.SetFloat("RenderDistance", 85f);
		}
		PlayerPrefs.SetInt("DebugMode", 1);
		PlayerPrefs.SetInt("FirstTime", 1);
		PlayerPrefs.SetInt("MaxFps", 90);
		// SettingsManager treats VSync==2 as on (which overrides targetFrameRate).
		// 1 = off, so FPSupdate's MaxFps value actually sticks.
		PlayerPrefs.SetFloat("VSync", 1f);
		if (PlayerPrefs.GetFloat("MouseSensitivity") <= 0f)
		{
			PlayerPrefs.SetFloat("MouseSensitivity", 2f);
		}
		PlayerPrefs.Save();
	}
}
