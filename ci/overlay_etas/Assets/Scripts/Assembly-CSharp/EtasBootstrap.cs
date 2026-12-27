using UnityEngine;

// Creates the persistent ETAS mobile overlay as early as possible.
public static class EtasBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = 90;
		if (Object.FindObjectOfType<EtasMobileControls>() != null)
		{
			return;
		}
		GameObject go = new GameObject("EtasMobile");
		Object.DontDestroyOnLoad(go);
		go.AddComponent<EtasMobileControls>();
	}
}
