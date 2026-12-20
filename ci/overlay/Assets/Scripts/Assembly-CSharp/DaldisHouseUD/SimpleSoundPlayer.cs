using UnityEngine;
using UnityEngine.Audio;

namespace DaldisHouseUD
{
	public static class SimpleSoundPlayer
	{
		private static AudioSource _source;

		public static AudioSource PlaySound(AudioClip sound, float volume = 1f, AudioMixerGroup mixer = null)
		{
			if (_source == null)
			{
				_source = new GameObject("SoundPlayer").AddComponent<AudioSource>();
				_source.playOnAwake = false;
				_source.loop = false;
				Object.DontDestroyOnLoad(_source.gameObject);
			}
			_source.outputAudioMixerGroup = mixer;
			_source.clip = sound;
			_source.volume = volume;
			_source.Play();
			return _source;
		}
	}
}
