using UnityEngine;

// Runs before any scene loads: Debug Menu is unlocked from the very start
// (Extra uses PlayerData.Debug + PlayerPrefs "modmenu"), forced 70 FPS is
// pre-set before any scene scripts run, render distance is sanitized.
public static class CrackHousePortInit
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.SetQualityLevel(0, true);
		QualitySettings.vSyncCount = 0;
		QualitySettings.antiAliasing = 0;
		Application.targetFrameRate = 90;
		Application.runInBackground = true;
		float rd = PlayerPrefs.GetFloat("RenderDistance");
		if (rd <= 0f || Mathf.Abs(rd - 85f) < 0.5f || rd > 500f)
		{
			PlayerPrefs.SetFloat("RenderDistance", 500f);
		}
		// Extra debug unlock: DebugIsOn / ToggleDebug / CheckBeat read these.
		PlayerPrefs.SetInt("modmenu", 1);
		PlayerPrefs.SetInt("DebugMode", 1);
		PlayerPrefs.SetInt("FirstTime", 1);
		PlayerPrefs.SetInt("MaxFps", 90);
		// SettingsManager treats VSync==2 as on (which overrides targetFrameRate).
		// 1 = off, so the 70 FPS target actually sticks.
		PlayerPrefs.SetFloat("VSync", 1f);
		if (PlayerPrefs.GetFloat("MouseSensitivity") <= 0f)
		{
			PlayerPrefs.SetFloat("MouseSensitivity", 2f);
		}
		PlayerPrefs.Save();
	}
}
