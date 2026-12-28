using System.Collections.Generic;
using UnityEngine;

namespace FluidMidi
{
	// Android port replacement for the FluidSynth SongPlayer. The original MIDI
	// tunes were rendered offline to OGG loops (with the original soundfont) and
	// are played back through a regular AudioSource, so no native FluidSynth
	// library is needed on Android. Serialized field names are kept identical so
	// existing scenes deserialize unchanged.
	public class SongPlayer : MonoBehaviour
	{
		private const float TicksPerSecond = 960f;

		private static readonly HashSet<SongPlayer> players = new HashSet<SongPlayer>();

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

		[SerializeField, Range(0f, 100f)]
		private float gain = 0.2f;

		[SerializeField, Range(0.001f, 1000f)]
		private float tempo = 1f;

		[SerializeField]
		private int channels = -1;

		private AudioSource source;
		private bool paused;
		private bool ready;
		private float unloadDelay = -1f;

		public int Ticks
		{
			get
			{
				if (source == null || source.clip == null)
				{
					return 0;
				}
				return Mathf.RoundToInt(source.time * TicksPerSecond);
			}
		}

		public float Gain
		{
			get
			{
				return gain;
			}
			set
			{
				if (value < 0f || value > 100f)
				{
					Logger.LogError("Unable to set gain to " + value);
					return;
				}
				gain = value;
			}
		}

		public float Tempo
		{
			get
			{
				return tempo;
			}
			set
			{
				if ((double)value < 0.001 || (double)value > 1000.0)
				{
					Logger.LogError("Unable to set tempo to " + value);
					return;
				}
				tempo = value;
				ApplyPitch();
			}
		}

		public bool IsReady
		{
			get
			{
				return ready && source != null && source.clip != null;
			}
		}

		public bool IsPlaying
		{
			get
			{
				if (paused)
				{
					return true;
				}
				return source != null && source.isPlaying;
			}
		}

		public bool IsPaused
		{
			get
			{
				return paused;
			}
		}

		public bool IsDone
		{
			get
			{
				if (unloadDelay >= 0f)
				{
					return !IsPlaying;
				}
				return false;
			}
		}

		public static void PauseAll()
		{
			foreach (SongPlayer player in players)
			{
				if (player != null)
				{
					player.Pause();
				}
			}
		}

		public static void ResumeAll()
		{
			foreach (SongPlayer player in players)
			{
				if (player != null)
				{
					player.Resume();
				}
			}
		}

		public static void StopAll()
		{
			foreach (SongPlayer player in players)
			{
				if (player != null)
				{
					player.Stop();
				}
			}
		}

		public void Play()
		{
			base.enabled = true;
			EnsureSource();
			if (source == null || source.clip == null)
			{
				return;
			}
			if (!source.isPlaying && !paused)
			{
				source.time = 0f;
				source.Play();
				unloadDelay = unloadOnStop.Value;
			}
		}

		public void Stop()
		{
			if (source != null && (source.isPlaying || paused))
			{
				source.Stop();
				paused = false;
			}
		}

		public void Pause()
		{
			if (source != null && source.isPlaying && !paused)
			{
				source.Pause();
				paused = true;
			}
		}

		public void Resume()
		{
			if (paused && source != null && source.clip != null)
			{
				source.UnPause();
				paused = false;
			}
		}

		public bool Seek(int ticks)
		{
			if (source == null || source.clip == null)
			{
				return false;
			}
			float t = Mathf.Max(0f, ticks / TicksPerSecond);
			float max = Mathf.Max(0f, source.clip.length - 0.02f);
			source.time = Mathf.Clamp(t, 0f, max);
			return true;
		}

		public bool IsChannelEnabled(int channel)
		{
			ValidateChannel(channel);
			return (channels & (1 << channel - 1)) != 0;
		}

		public void EnableChannels(params int[] channels)
		{
			foreach (int num in channels)
			{
				if (ValidateChannel(num))
				{
					this.channels |= 1 << num - 1;
				}
			}
		}

		public void DisableChannels(params int[] channels)
		{
			foreach (int num in channels)
			{
				if (ValidateChannel(num))
				{
					this.channels &= ~(1 << num - 1);
				}
			}
		}

		private void Awake()
		{
			players.Add(this);
		}

		private void OnEnable()
		{
			paused = false;
			unloadDelay = -1f;
			EnsureSource();
		}

		private void Start()
		{
			if (playOnStart)
			{
				Play();
			}
		}

		private void Update()
		{
			if (unloadOnStop.Enabled && IsDone)
			{
				unloadDelay -= Time.unscaledDeltaTime;
				if (unloadDelay <= 0f)
				{
					unloadDelay = 0f;
					base.enabled = false;
				}
			}
		}

		private void OnDisable()
		{
			if (source != null)
			{
				source.Stop();
			}
			paused = false;
			unloadDelay = -1f;
		}

		private void OnDestroy()
		{
			players.Remove(this);
		}

		private void EnsureSource()
		{
			if (source == null)
			{
				source = base.gameObject.GetComponent<AudioSource>();
				if (source == null)
				{
					source = base.gameObject.AddComponent<AudioSource>();
				}
				source.playOnAwake = false;
				source.spatialBlend = 0f;
				source.volume = 1f;
				source.ignoreListenerPause = false;
			}
			source.loop = loop.Enabled;
			ApplyPitch();
			if (source.clip == null)
			{
				string clipName = ResolveClipName(song != null ? song.GetFullPath() : string.Empty, channels);
				if (clipName != null)
				{
					source.clip = Resources.Load<AudioClip>("Colon5Midi/" + clipName);
				}
				if (source.clip == null)
				{
					ready = false;
					Logger.LogWarning("No rendered song found for '" + (song != null ? song.ToString() : "?") + "' (channels=" + channels + ")");
				}
				else
				{
					ready = true;
				}
			}
		}

		private void ApplyPitch()
		{
			if (source != null)
			{
				source.pitch = Mathf.Clamp(tempo, 0.01f, 3f);
			}
		}

		private static string ResolveClipName(string path, int channelMask)
		{
			string p = string.IsNullOrEmpty(path) ? string.Empty : path.ToLowerInvariant().Replace('\\', '/');
			string file = p;
			int slash = p.LastIndexOf('/');
			if (slash >= 0)
			{
				file = p.Substring(slash + 1);
			}
			if (file.EndsWith(".mid") || file.EndsWith(".midi"))
			{
				file = file.Substring(0, file.LastIndexOf('.'));
			}
			if (file.Contains("schoolhouseescape"))
			{
				return "escape";
			}
			if (p.Contains("bossloop") || file.Contains("boss"))
			{
				// channel 10 (bit 9) holds the drum track; -65024 -> drums, -513 -> melody
				if ((channelMask & (1 << 9)) != 0)
				{
					return "boss_drums";
				}
				return "boss_melody";
			}
			return null;
		}

		private bool ValidateChannel(int channel)
		{
			if (channel < 1 || channel > 16)
			{
				Logger.LogError("Invalid channel: " + channel);
				return false;
			}
			return true;
		}
	}
}
