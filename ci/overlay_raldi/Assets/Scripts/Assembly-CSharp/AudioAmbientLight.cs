using UnityEngine;

public class AudioAmbientLight : MonoBehaviour
{
	public GameObject targetObject;

	public float colorChangeSpeed = 10f;

	public Color minColor = Color.black;

	public Color maxColor = Color.white;

	private AudioSource audioSource;

	private void Start()
	{
		if (targetObject != null)
		{
			audioSource = targetObject.GetComponent<AudioSource>();
		}
	}

	private void LateUpdate()
	{
		if (targetObject == null || !targetObject.activeSelf || audioSource == null || !audioSource.isPlaying)
		{
			return;
		}
		float t = GetAudioLevel();
		Color b = Color.Lerp(minColor, maxColor, t);
		RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, b, Time.deltaTime * colorChangeSpeed);
		if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Tint"))
		{
			Color color = RenderSettings.skybox.GetColor("_Tint");
			RenderSettings.skybox.SetColor("_Tint", Color.Lerp(color, b, Time.deltaTime * colorChangeSpeed));
		}
	}

	private float GetAudioLevel()
	{
		if (audioSource == null)
		{
			return 0f;
		}
		float[] array = new float[256];
		audioSource.GetOutputData(array, 0);
		float num = 0f;
		for (int i = 0; i < array.Length; i++)
		{
			num += array[i] * array[i];
		}
		num /= (float)array.Length;
		return Mathf.Clamp01(Mathf.Sqrt(num) * 10f);
	}
}
