using UnityEngine;

public class YouDidntWonScript : MonoBehaviour
{
	private AudioSource audioDevice;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
	}

	private void Update()
	{
		if (audioDevice != null)
		{
			audioDevice.pitch -= Time.unscaledDeltaTime * 0.2f;
			if (audioDevice.pitch < 0f)
			{
				audioDevice.pitch = 0f;
			}
		}
	}
}
