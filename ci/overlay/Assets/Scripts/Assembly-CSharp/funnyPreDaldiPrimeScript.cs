using GameJolt.API;
using UnityEngine;
using UnityEngine.SceneManagement;

public class funnyPreDaldiPrimeScript : MonoBehaviour
{
	public AudioSource audioDevice;

	public AudioClip clip;

	public GameObject wall;

	private bool played;

	private bool loading;

	private void Update()
	{
		if (audioDevice != null && !audioDevice.isPlaying && played && !loading)
		{
			loading = true;
			SceneManager.LoadSceneAsync("MainMenu");
			SaveLoadSystem.Get().Save("Save", true);
			Trophies.TryUnlock(261454);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.name == "Player" && !played)
		{
			if (wall != null)
			{
				wall.SetActive(true);
			}
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(clip);
			}
			played = true;
		}
	}
}
