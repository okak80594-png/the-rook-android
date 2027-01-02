using UnityEngine;

// Creates the persistent Newmod mobile overlay as early as possible.
public static class NewmodMobileBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;
		if (Object.FindObjectOfType<NewmodMobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("NewmodMobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<NewmodMobileControls>();
	}
}
