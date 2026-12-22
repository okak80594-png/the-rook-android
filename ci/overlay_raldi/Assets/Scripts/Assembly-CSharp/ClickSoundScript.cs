using UnityEngine;

public class ClickSoundScript : MonoBehaviour
{
	private AudioSource audioDevice;

	public AudioClip aud_ClickSound;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
	}

	private void Update()
	{
		if (Input.GetMouseButtonDown(0) || RaldiMobileInput.PrimaryClickDown())
		{
			PlayClickSound();
		}
	}

	private void PlayClickSound()
	{
		if (audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_ClickSound);
		}
	}
}
