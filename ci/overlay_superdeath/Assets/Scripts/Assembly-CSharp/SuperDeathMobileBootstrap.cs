using UnityEngine;

// Creates the persistent SUPER DEATH mobile overlay as early as possible and
// normalizes the saved sensitivity/analog defaults before any game script runs.
public static class SuperDeathMobileBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;

		bool hadKey = PlayerPrefs.HasKey("MouseSensitivity");
		float sens = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
		bool changed = !hadKey;
		if (sens <= 0.01f)
		{
			sens = 2f;
			changed = true;
		}
		if (sens > 10f)
		{
			sens /= 100f;
			changed = true;
		}
		if (sens < 0.1f)
		{
			sens = 0.1f;
			changed = true;
		}
		if (sens > 10f)
		{
			sens = 10f;
			changed = true;
		}
		if (changed)
		{
			PlayerPrefs.SetFloat("MouseSensitivity", sens);
		}
		if (PlayerPrefs.GetInt("AnalogMove", 0) != 1)
		{
			PlayerPrefs.SetInt("AnalogMove", 1);
		}

		if (Object.FindObjectOfType<SuperDeathMobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("SuperDeathMobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<SuperDeathMobileControls>();
	}
}
