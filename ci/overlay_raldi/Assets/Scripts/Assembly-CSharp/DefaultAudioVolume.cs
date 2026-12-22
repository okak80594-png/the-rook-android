using UnityEngine;

public class DefaultAudioVolume : MonoBehaviour
{
	private void Start()
	{
		if (!PlayerPrefs.HasKey("Music"))
		{
			PlayerPrefs.SetFloat("Music", 80f);
			PlayerPrefs.SetFloat("Sounds", 100f);
		}
	}
}
