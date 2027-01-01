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
	// Plays pre-rendered OGG conversions of the original boss MIDI files through an
	// AudioSource while keeping the original serialized scene fields and GUID.
	public class SongPlayer : MonoBehaviour
	{
		private static readonly HashSet<SongPlayer> players = new HashSet<SongPlayer>();
		private static AudioClip instrumentsClip;
		private static AudioClip drumsClip;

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

		public int Ticks
		{
			get { return 0; }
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
			get { return false; }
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

		private static AudioClip LoadClip(string path)
		{
			bool drums = path != null && path.IndexOf("drums", StringComparison.OrdinalIgnoreCase) >= 0;
			if (drums)
			{
				if (drumsClip == null) drumsClip = Resources.Load<AudioClip>("elephant_boss_drums");
				return drumsClip;
			}
			if (instrumentsClip == null) instrumentsClip = Resources.Load<AudioClip>("elephant_boss_instruments");
			return instrumentsClip;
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
			AudioClip clip = LoadClip(song != null ? song.Path : string.Empty);
			if (clip == null) Debug.LogError("[FluidMidiCompat] Missing boss music clip for: " + (song != null ? song.Path : "(null)"));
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
			return false;
		}

		public bool IsChannelEnabled(int channel)
		{
			return channel >= 1 && channel <= 16 && (channels & (1 << (channel - 1))) != 0;
		}

		public void EnableChannels(params int[] channels)
		{
		}

		public void DisableChannels(params int[] channels)
		{
		}
	}
}
