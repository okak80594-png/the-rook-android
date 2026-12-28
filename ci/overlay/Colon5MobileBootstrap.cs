using UnityEngine;

// Creates the persistent COLON FIVE mobile overlay as early as possible.
public static class Colon5MobileBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;
		Input.backButtonLeavesApp = false;
		Screen.sleepTimeout = SleepTimeout.NeverSleep;
		if (!PlayerPrefs.HasKey("SliderCustom_MouseSensitivity"))
		{
			PlayerPrefs.SetInt("SliderCustom_MouseSensitivity", 2);
		}
		if (!PlayerPrefs.HasKey("AnalogMove"))
		{
			PlayerPrefs.SetInt("AnalogMove", 1);
		}
		if (!PlayerPrefs.HasKey("musicVolume"))
		{
			PlayerPrefs.SetFloat("musicVolume", 1f);
		}
		if (Object.FindObjectOfType<Colon5MobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("Colon5Mobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<Colon5MobileControls>();
	}
}
