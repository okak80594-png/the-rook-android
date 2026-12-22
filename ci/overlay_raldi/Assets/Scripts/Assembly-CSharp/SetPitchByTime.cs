using UnityEngine;

public class SetPitchByTime : MonoBehaviour
{
	private AudioSource audioDevice;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
	}

	private void LateUpdate()
	{
		if (audioDevice != null)
		{
			audioDevice.pitch = Time.timeScale;
		}
	}
}
