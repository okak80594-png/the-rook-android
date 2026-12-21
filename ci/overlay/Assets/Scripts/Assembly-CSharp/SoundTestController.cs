using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class SoundTestController : MonoBehaviour
{
	public int Index;
	public AudioSource MusicSource;
	public AudioClip[] Music;
	private readonly string[] songNames = new string[]
	{
		"A stupid warning screen - EchoTyler",
		"Stage Play - Davey",
		"Daldtrakill - DogeAnimator75",
		"House Music - Davey",
		"DaldiPauseMenu.ogg - DillonLeft",
		"HURRY UP!! IT'S SHIT HOUR!! - Davey",
		"RANKED - Davey",
		"World Wide Shitposting - DillonLeft",
		"Brian Griffin's Revenge - lack the guy",
		"Purgatory - DillonLeft",
		"Objectasks? - DogeAnimator75",
		"The song that WONT play when you fight daldi - DogeAnimator75",
		"Chaos In The House! - lack the guy",
		"Waster's Theme - Moddy"
	};
	private bool[] conditions;
	private List<AudioClip> AllowedTracks = new List<AudioClip>();
	private List<string> AllowedNames = new List<string>();
	public TMP_Text songNameText;
	private DiscordController discord;

	public void SetDefaultThingsBcUnitySucks()
	{
		conditions = new bool[songNames.Length];
		for (int i = 0; i < conditions.Length; i++)
		{
			conditions[i] = true;
		}
	}

	private void Start()
	{
		discord = DiscordController.current;
		if (discord == null)
		{
			discord = FindObjectOfType<DiscordController>();
		}
		SetDefaultThingsBcUnitySucks();
		if (MusicSource != null)
		{
			MusicSource.loop = true;
		}
		if (Music == null)
		{
			return;
		}
		for (int i = 0; i < Music.Length; i++)
		{
			if (conditions != null && i < conditions.Length && conditions[i])
			{
				AllowedTracks.Add(Music[i]);
				if (songNames != null && i < songNames.Length)
				{
					AllowedNames.Add(songNames[i]);
				}
			}
		}
		UpdateSong();
	}

	public void Toggle()
	{
		if (MusicSource == null)
		{
			return;
		}
		if (!MusicSource.isPlaying)
		{
			MusicSource.UnPause();
		}
		else
		{
			MusicSource.Pause();
		}
	}

	public void ChangeIndex(int add)
	{
		Index += add;
		if (AllowedTracks != null && AllowedTracks.Count > 0)
		{
			Index = ((Index % AllowedTracks.Count) + AllowedTracks.Count) % AllowedTracks.Count;
		}
		else
		{
			Index = 0;
		}
		UpdateSong();
	}

	public void UpdateSong()
	{
		if (MusicSource == null)
		{
			return;
		}
		MusicSource.Stop();
		if (AllowedNames != null && Index >= 0 && Index < AllowedNames.Count)
		{
			if (songNameText != null)
			{
				songNameText.text = AllowedNames[Index];
			}
			if (AllowedTracks != null && Index < AllowedTracks.Count)
			{
				MusicSource.clip = AllowedTracks[Index];
				MusicSource.Play();
			}
			if (discord != null)
			{
				discord.UpdateStatus("Listening to: " + AllowedNames[Index], "SoundTest Room", "", "nosignal");
			}
		}
	}
}
