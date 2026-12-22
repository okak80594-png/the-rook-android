using UnityEngine;

public class NeedMoreScript : MonoBehaviour
{
	public GameControllerScript gc;

	public AudioSource audioDevice;

	public AudioSource audioDeviceRaldi;

	public AudioClip baldiDoor;

	public AudioClip raldiDoor;

	private SubtitleManager sm;

	private void Start()
	{
		sm = FindObjectOfType<SubtitleManager>();
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player"))
		{
			return;
		}
		if (PlayerPrefs.GetInt("RaldiMode", 0) == 1)
		{
			if (audioDeviceRaldi != null && raldiDoor != null)
			{
				audioDeviceRaldi.PlayOneShot(raldiDoor);
			}
		}
		else if (audioDevice != null && baldiDoor != null)
		{
			audioDevice.PlayOneShot(baldiDoor);
		}
	}
}
