using UnityEngine;

// Creates the persistent Divided mobile overlay as early as possible.
public static class DividedMobileBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;
		if (Object.FindObjectOfType<DividedMobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("DividedMobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<DividedMobileControls>();
	}
}
