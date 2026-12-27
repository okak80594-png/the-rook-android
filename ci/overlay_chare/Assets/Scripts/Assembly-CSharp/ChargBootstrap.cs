using UnityEngine;

// Creates the persistent Chargoggag mobile overlay as early as possible.
public static class ChargBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;
		if (Object.FindObjectOfType<ChargMobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("ChargMobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<ChargMobileControls>();
	}
}
