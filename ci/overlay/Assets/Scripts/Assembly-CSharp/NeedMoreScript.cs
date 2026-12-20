using UnityEngine;

public class NeedMoreScript : MonoBehaviour
{
	public GameControllerScript gc;

	public AudioSource audioDevice;

	public AudioClip baldiDoor;

	private void OnTriggerEnter(Collider other)
	{
		if (gc == null || gc.UnlockYellowDoors || other == null || !other.CompareTag("Player") || audioDevice == null)
		{
			return;
		}
		audioDevice.PlayOneShot(baldiDoor, 1f);
	}
}
