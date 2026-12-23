using UnityEngine;
using UnityEngine.Audio;

public class AudioSettingsController : MonoBehaviour
{
	public AudioMixer mixer;

	private const string musicVolumeParam = "TMuPJJH";

	private const string soundsVolumeParam = "ukUjjUN";

	private float lastMusicVolume;

	private float lastSoundsVolume;

	private void Start()
	{
		lastMusicVolume = PlayerPrefs.GetFloat("Music", 80f);
		lastSoundsVolume = PlayerPrefs.GetFloat("Sounds", 100f);
		ApplyAudioSettings();
	}

	private void Update()
	{
		float music = PlayerPrefs.GetFloat("Music", 80f);
		float sounds = PlayerPrefs.GetFloat("Sounds", 100f);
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
			mixer.SetFloat(musicVolumeParam, LinearToDecibels(Mathf.Clamp01(lastMusicVolume / 100f)));
			mixer.SetFloat(soundsVolumeParam, LinearToDecibels(Mathf.Clamp01(lastSoundsVolume / 100f)));
		}
	}

	private float LinearToDecibels(float linear)
	{
		if (linear <= 0.0001f) return -80f;
		return Mathf.Log10(linear) * 20f;
	}
}
