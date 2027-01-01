using System;
using System.Collections.Generic;
using UnityEngine;

namespace FluidMidi
{
	[Serializable]
	public class StreamingAsset
	{
		[SerializeField]
		private string path = string.Empty;

		public string Path
		{
			get { return path; }
			set { path = value ?? string.Empty; }
		}

		public string GetFullPath()
		{
			if (string.IsNullOrEmpty(path)) return string.Empty;
			return Application.streamingAssetsPath + "/" + path;
		}

		public override string ToString()
		{
			return GetFullPath();
		}
	}

	[Serializable]
	public struct ToggleInt
	{
		public bool Enabled;
		public int Value;

		public ToggleInt(bool enabled, int value)
		{
			Enabled = enabled;
			Value = value;
		}
	}

	// Android-compatible replacement for the Windows-only FluidSynth SongPlayer.
	// Plays pre-rendered OGG conversions of the original MIDI files through an
	// AudioSource while keeping the original serialized scene fields and GUID.
	public class SongPlayer : MonoBehaviour
	{
		private static readonly HashSet<SongPlayer> players = new HashSet<SongPlayer>();
		private static AudioClip finaleClip;
		private static AudioClip bossInstrumentsClip;
		private static AudioClip bossDrumsClip;

		[SerializeField]
		private Synthesizer synthesizer;

		[SerializeField]
		private StreamingAsset song = new StreamingAsset();

		[SerializeField]
		private bool playOnStart = true;

		[SerializeField]
		private ToggleInt unloadOnStop = new ToggleInt(true, 3);

		[SerializeField]
		private ToggleInt loop = new ToggleInt(false, 0);

		[SerializeField]
		private ToggleInt endTicks = new ToggleInt(false, 0);

		[SerializeField]
		private float gain = 0.2f;

		[SerializeField]
		private float tempo = 1f;

		[SerializeField]
		private int channels = -1;

		private AudioSource source;
		private bool started;
		private bool paused;
		private int channelMask;

		public int Ticks
		{
			get
			{
				if (source == null || source.clip == null) return 0;
				return Mathf.Max(0, (int)(source.time * 1000f));
			}
		}

		public float Gain
		{
			get { return gain; }
			set
			{
				if (value < 0f || value > 100f)
				{
					Debug.LogError("Unable to set gain to " + value);
					return;
				}
				gain = value;
				if (source != null) source.volume = Mathf.Clamp01(gain);
			}
		}

		public float Tempo
		{
			get { return tempo; }
			set
			{
				if (value < 0.001f || value > 1000f)
				{
					Debug.LogError("Unable to set tempo to " + value);
					return;
				}
				tempo = value;
				if (source != null) source.pitch = Mathf.Clamp(tempo, 0.01f, 3f);
			}
		}

		public bool IsReady
		{
			get { return source != null && source.clip != null; }
		}

		public bool IsPlaying
		{
			get { return source != null && source.isPlaying; }
		}

		public bool IsPaused
		{
			get { return paused; }
		}

		public bool IsDone
		{
			get
			{
				if (source == null || source.clip == null || source.loop) return false;
				return !source.isPlaying && source.time >= source.clip.length - 0.05f;
			}
		}

		public static void PauseAll()
		{
			foreach (SongPlayer player in players) player.Pause();
		}

		public static void ResumeAll()
		{
			foreach (SongPlayer player in players) player.Resume();
		}

		public static void StopAll()
		{
			foreach (SongPlayer player in players) player.Stop();
		}

		private static AudioClip LoadClip(string path, int channelMask)
		{
			string p = path ?? string.Empty;
			if (p.IndexOf("schoolhouse", StringComparison.OrdinalIgnoreCase) >= 0 ||
				p.IndexOf("sigma", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				if (finaleClip == null) finaleClip = Resources.Load<AudioClip>("divided_finale");
				return finaleClip;
			}
			if ((channelMask & 0xFFFF) == 0x0200)
			{
				if (bossDrumsClip == null) bossDrumsClip = Resources.Load<AudioClip>("divided_boss_drums");
				return bossDrumsClip;
			}
			if (bossInstrumentsClip == null) bossInstrumentsClip = Resources.Load<AudioClip>("divided_boss_instruments");
			return bossInstrumentsClip;
		}

		private void EnsureSource()
		{
			if (source != null) return;
			source = gameObject.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.spatialBlend = 0f;
			source.dopplerLevel = 0f;
		}

		private void ApplySettings()
		{
			EnsureSource();
			channelMask = channels;
			AudioClip clip = LoadClip(song != null ? song.Path : string.Empty, channelMask);
			if (clip == null)
			{
				Debug.LogError("[FluidMidiCompat] Missing music clip for: " + (song != null ? song.Path : "(null)"));
			}
			source.clip = clip;
			source.loop = loop.Enabled;
			source.volume = Mathf.Clamp01(gain);
			source.pitch = Mathf.Clamp(tempo, 0.01f, 3f);
			source.time = 0f;
		}

		private void Awake()
		{
			players.Add(this);
			EnsureSource();
		}

		private void OnEnable()
		{
			EnsureSource();
			source.Stop();
			paused = false;
			ApplySettings();
			if (started && playOnStart) Play();
		}

		private void Start()
		{
			started = true;
			if (playOnStart) Play();
		}

		private void OnDisable()
		{
			if (source != null) source.Stop();
			paused = false;
		}

		private void OnDestroy()
		{
			players.Remove(this);
		}

		public void Play()
		{
			EnsureSource();
			if (source.clip == null) ApplySettings();
			if (source.clip == null) return;
			if (source.isPlaying) source.Stop();
			source.time = 0f;
			source.Play();
			paused = false;
		}

		public void Stop()
		{
			if (source != null) source.Stop();
			paused = false;
		}

		public void Pause()
		{
			if (source != null && source.isPlaying)
			{
				source.Pause();
				paused = true;
			}
		}

		public void Resume()
		{
			if (source != null && paused)
			{
				source.UnPause();
				paused = false;
			}
		}

		public bool Seek(int ticks)
		{
			if (source == null || source.clip == null) return false;
			float max = Mathf.Max(0f, source.clip.length - 0.01f);
			float sec = Mathf.Clamp(Mathf.Max(0, ticks) / 1000f, 0f, max);
			source.time = sec;
			return true;
		}

		public bool IsChannelEnabled(int channel)
		{
			return channel >= 1 && channel <= 16 && ((channelMask == 0 ? channels : channelMask) & (1 << (channel - 1))) != 0;
		}

		public void EnableChannels(params int[] channels)
		{
			if (channels == null) return;
			for (int i = 0; i < channels.Length; i++)
			{
				int c = channels[i];
				if (c >= 1 && c <= 16) channelMask |= 1 << (c - 1);
			}
		}

		public void DisableChannels(params int[] channels)
		{
			if (channels == null) return;
			for (int i = 0; i < channels.Length; i++)
			{
				int c = channels[i];
				if (c >= 1 && c <= 16) channelMask &= ~(1 << (c - 1));
			}
		}
	}
}
