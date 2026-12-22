using System.Collections.Generic;
using UnityEngine;

public class AudioClipHolder : MonoBehaviour
{
	public AudioClip[] allClips;

	[SerializeField]
	private GameControllerScript gc;

	public static AudioClipHolder Instance { get; private set; }

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
		if (allClips == null || allClips.Length == 0)
		{
			allClips = Resources.FindObjectsOfTypeAll<AudioClip>();
		}
	}

	public AudioClip RandomAudioClip(bool excludeMusic = false)
	{
		if (allClips == null || allClips.Length == 0)
		{
			return null;
		}
		List<AudioClip> list = new List<AudioClip>();
		for (int i = 0; i < allClips.Length; i++)
		{
			AudioClip audioClip = allClips[i];
			if (audioClip == null)
			{
				continue;
			}
			if (excludeMusic && audioClip.length > 30f)
			{
				continue;
			}
			list.Add(audioClip);
		}
		if (list.Count == 0)
		{
			return allClips[Random.Range(0, allClips.Length)];
		}
		return list[Random.Range(0, list.Count)];
	}
}
