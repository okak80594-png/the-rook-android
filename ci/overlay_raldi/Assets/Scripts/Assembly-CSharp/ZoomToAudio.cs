using UnityEngine;

public class ZoomToAudio : MonoBehaviour
{
	public GameObject targetObject;

	public float minFOV = 40f;

	public float maxFOV = 60f;

	public float zoomSpeed = 5f;

	private Camera cam;

	private AudioSource audioSource;

	private void Start()
	{
		cam = GetComponent<Camera>();
		if (targetObject != null)
		{
			audioSource = targetObject.GetComponent<AudioSource>();
		}
	}

	private void LateUpdate()
	{
		if (cam == null || audioSource == null)
		{
			return;
		}
		float t = GetAudioLevel();
		float target = Mathf.Lerp(minFOV, maxFOV, t);
		cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target, Time.deltaTime * zoomSpeed);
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
		return Mathf.Clamp01(Mathf.Sqrt(num / (float)array.Length) * 10f);
	}
}
