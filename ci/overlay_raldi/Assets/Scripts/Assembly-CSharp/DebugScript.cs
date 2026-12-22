using UnityEngine;

public class DebugScript : MonoBehaviour
{
	public bool limitFramerate;

	public int framerate;

	private void Start()
	{
		if (limitFramerate)
		{
			System.Reflection.PropertyInfo vsync = typeof(QualitySettings).GetProperty("vSyncCount", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
			if (vsync != null && vsync.CanWrite)
			{
				vsync.SetValue(null, 0, null);
			}
			Application.targetFrameRate = framerate;
		}
	}

	private void Update()
	{
	}
}
