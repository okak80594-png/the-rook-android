using UnityEngine;

// Runs before any scene loads: Debug Menu is unlocked from the very start,
// Forced 70 FPS target is pre-set before any scene scripts run.
public static class CrackHousePortInit
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.SetQualityLevel(0, true);
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 70;
		Application.runInBackground = true;
		float rd = PlayerPrefs.GetFloat("RenderDistance");
		if (rd <= 0f || Mathf.Abs(rd - 85f) < 0.5f || rd > 500f)
		{
			PlayerPrefs.SetFloat("RenderDistance", 500f);
		}
		PlayerPrefs.SetInt("DebugMode", 1);
		PlayerPrefs.SetInt("FirstTime", 1);
		PlayerPrefs.SetInt("MaxFps", 70);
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
