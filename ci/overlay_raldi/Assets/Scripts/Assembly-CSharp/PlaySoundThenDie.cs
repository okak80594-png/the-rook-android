using UnityEngine;

public class PlaySoundThenDie : MonoBehaviour
{
	private AudioSource audioDevice;

	private float audioDuration;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		if (audioDevice != null && audioDevice.clip != null)
		{
			audioDuration = audioDevice.clip.length + 1f;
			Destroy(base.gameObject, audioDuration);
		}
	}
}
