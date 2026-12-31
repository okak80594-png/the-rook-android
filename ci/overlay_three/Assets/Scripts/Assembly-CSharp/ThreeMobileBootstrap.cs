using UnityEngine;

// Creates the persistent Three mobile overlay as early as possible.
public static class ThreeMobileBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;
		if (Object.FindObjectOfType<ThreeMobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("ThreeMobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<ThreeMobileControls>();
	}
}
