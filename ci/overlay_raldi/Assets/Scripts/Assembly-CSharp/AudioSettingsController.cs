using UnityEngine;
using UnityEngine.Audio;

public class AudioSettingsController : MonoBehaviour
{
	public AudioMixer mixer;

	private const string musicVolumeParam = "Music";

	private const string soundsVolumeParam = "Sounds";

	private float lastMusicVolume;

	private float lastSoundsVolume;

	private void Start()
	{
		lastMusicVolume = PlayerPrefs.GetFloat("Music", 0.8f);
		lastSoundsVolume = PlayerPrefs.GetFloat("Sounds", 1f);
		ApplyAudioSettings();
	}

	private void Update()
	{
		float music = PlayerPrefs.GetFloat("Music", 0.8f);
		float sounds = PlayerPrefs.GetFloat("Sounds", 1f);
		if (!Mathf.Approximately(music, lastMusicVolume) || !Mathf.Approximately(sounds, lastSoundsVolume))
		{
			lastMusicVolume = music;
			lastSoundsVolume = sounds;
			ApplyAudioSettings();
		}
	}

	public void ApplyAudioSettings()
	{
		if (mixer != null)
		{
			mixer.SetFloat(musicVolumeParam, LinearToDecibels(lastMusicVolume / 100f));
			mixer.SetFloat(soundsVolumeParam, LinearToDecibels(lastSoundsVolume / 100f));
		}
	}

	private float LinearToDecibels(float linear)
	{
		if (linear <= 0.0001f) return -80f;
		return Mathf.Log10(linear) * 20f;
	}
}
