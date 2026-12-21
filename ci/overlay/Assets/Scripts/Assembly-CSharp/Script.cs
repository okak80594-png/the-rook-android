using GameJolt.API;
using UnityEngine;

public class Script : MonoBehaviour
{
	public AudioSource audioDevice;

	private bool played;

	public bool crashGame;

	public int TrophieID;

	public bool unlockTrophie;

	private void Update()
	{
		if (audioDevice != null && (!audioDevice.isPlaying) != played && crashGame)
		{
			Application.Quit();
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.name == "Player" && !played)
		{
			if (audioDevice != null)
			{
				audioDevice.Play();
			}
			if (unlockTrophie)
			{
				Trophies.TryUnlock(TrophieID);
			}
			SaveLoadSystem.Get().Save("Save", true);
			played = true;
		}
	}
}
