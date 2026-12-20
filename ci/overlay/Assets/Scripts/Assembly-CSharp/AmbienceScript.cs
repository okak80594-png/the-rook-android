using UnityEngine;

public class AmbienceScript : MonoBehaviour
{
	public Transform aiLocation;
	public AudioClip[] sounds;
	public AudioSource audioDevice;

	private void Start()
	{
	}

	public void PlayAudio()
	{
		if (audioDevice == null || audioDevice.isPlaying) return;
		if (aiLocation == null || sounds == null || sounds.Length == 0) return;
		transform.position = aiLocation.position;
		int index = Random.Range(0, sounds.Length);
		audioDevice.PlayOneShot(sounds[index]);
	}
}
