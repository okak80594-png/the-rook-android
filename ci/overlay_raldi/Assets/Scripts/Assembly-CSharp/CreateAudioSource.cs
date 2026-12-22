using UnityEngine;

public static class CreateAudioSource
{
	private static AudioSource Make(Vector3 position, AudioClip clipToPlay, string subtitle, Color subtitleColor, float maxDist)
	{
		GameObject gameObject = new GameObject("Temporary Audio Source");
		gameObject.transform.position = position;
		AudioSource audioSource = gameObject.AddComponent<AudioSource>();
		audioSource.clip = clipToPlay;
		audioSource.spatialBlend = 1f;
		audioSource.rolloffMode = AudioRolloffMode.Linear;
		if (maxDist > 0f)
		{
			audioSource.maxDistance = maxDist;
		}
		audioSource.Play();
		float duration = (clipToPlay != null) ? clipToPlay.length : 1f;
		if (!string.IsNullOrEmpty(subtitle))
		{
			SubtitleManager subtitleManager = Object.FindObjectOfType<SubtitleManager>();
			if (subtitleManager != null)
			{
				subtitleManager.Add3DSubtitle(subtitle, duration, subtitleColor, gameObject.transform, audioSource);
			}
		}
		Object.Destroy(gameObject, duration + 1f);
		return audioSource;
	}

	public static AudioSource CreateTemporaryAudioSourceInPosition(AudioSource device, AudioClip clipToPlay, string subtitle, Color subtitleColor, Vector3 audioPosition)
	{
		float maxDist = (device != null) ? device.maxDistance : 30f;
		return Make(audioPosition, clipToPlay, subtitle, subtitleColor, maxDist);
	}

	public static AudioSource CreateTemporaryAudioSourceWithCustomMaxDistance(float maxDist, AudioClip clipToPlay, string subtitle, Color subtitleColor, Vector3 audioPosition)
	{
		return Make(audioPosition, clipToPlay, subtitle, subtitleColor, maxDist);
	}

	public static AudioSource CreateTemporaryAudioSourceInPosition(AudioSource device, AudioClip clipToPlay, Vector3 audioPosition)
	{
		return CreateTemporaryAudioSourceInPosition(device, clipToPlay, null, Color.white, audioPosition);
	}

	public static AudioSource CreateTemporaryAudioSourceWithCustomMaxDistance(float maxDist, AudioClip clipToPlay, Vector3 audioPosition)
	{
		return CreateTemporaryAudioSourceWithCustomMaxDistance(maxDist, clipToPlay, null, Color.white, audioPosition);
	}
}
