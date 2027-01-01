using UnityEngine;

// Creates the persistent JALDI mobile overlay as early as possible.
public static class JaldiMobileBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;
		if (!PlayerPrefs.HasKey("MouseSensitivity"))
		{
			PlayerPrefs.SetFloat("MouseSensitivity", 2f);
		}
		if (!PlayerPrefs.HasKey("AnalogMove"))
		{
			PlayerPrefs.SetInt("AnalogMove", 1);
		}
		if (Object.FindObjectOfType<JaldiMobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("JaldiMobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<JaldiMobileControls>();
	}
}
