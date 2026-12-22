using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PizzaTimer : MonoBehaviour
{
	[Serializable]
	public struct NamedClip
	{
		public string name;

		public AudioClip clip;

		public float bpm;
	}

	public float time;

	public bool pizzaTime;

	public bool pizzaTimeEnded;

	private AudioSource audioDevice;

	private AudioSource audioDevice2;

	public GameControllerScript gc;

	private Animator cockAnimator;

	public CameraScript cs;

	public Transform player;

	public AudioClip aud_Speedrun;

	public float curBpm;

	public NamedClip[] levelThemes;

	public AudioClip[] aud_PizzaTimeClips;

	public AudioClip[] aud_MorbinTimeClips;

	public float shitTimer;

	public bool debugPizzaTime;

	public Animator baldiTime;

	public PlayerScript ps;

	public AudioClip aud_Lap2;

	public AudioClip aud_Lap2_Raldi;

	public AudioClip aud_Lap3;

	public AudioClip aud_Lap3_Raldi;

	public AudioClip aud_Lap4;

	public AudioClip[] aud_Lap5Clips;

	public GameObject clocks;

	public BaldiScript baldi;

	public BaldiScript raldi;

	public AudioClip aud_WarTheme;

	public bool war;

	public bool lap2;

	public bool lap3;

	public bool lap4;

	public bool lap5;

	public AudioClip aud_TimeUpMusic;

	public GameObject priSprite;

	public GameObject chipSprite;

	public GameObject countDown;

	public bool nuked;

	public AudioClip aud_Beep;

	public Animator nowPlaying;

	public TMP_Text nowPlayingSong;

	public string nowPlayingSongText;

	public string nowPlayingComposerText;

	public bool raldiThemed;

	public Image lap2Sprite;

	public Image lap3Sprite;

	public Image lap4Sprite;

	public Image lap5Sprite;

	public Sprite spr_Lap2_Raldi;

	public Sprite spr_Lap3_Raldi;

	public Sprite spr_Lap4_Raldi;

	public Sprite spr_Lap5_Raldi;

	public Image white;

	public bool activatedCountdown;

	public GameObject clock;

	private void Awake()
	{
		audioDevice = GetComponent<AudioSource>();
		if (audioDevice == null) audioDevice = gameObject.AddComponent<AudioSource>();
		audioDevice.playOnAwake = false;
		audioDevice.loop = true;
		if (audioDevice2 == null)
		{
			audioDevice2 = gameObject.AddComponent<AudioSource>();
			audioDevice2.playOnAwake = false;
			audioDevice2.loop = true;
			audioDevice2.volume = 0f;
		}
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (cs == null) cs = FindObjectOfType<CameraScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (gc != null)
		{
			if (ps == null) ps = gc.player;
			if (player == null) player = gc.playerTransform;
			if (baldi == null) baldi = gc.baldiScrpt;
			if (raldi == null) raldi = gc.raldi;
		}
		if (player == null && ps != null) player = ps.transform;
		raldiThemed = PlayerPrefs.GetInt("RaldiThemedPM", 0) == 1;
		if (raldiThemed)
		{
			if (lap2Sprite != null && spr_Lap2_Raldi != null) lap2Sprite.sprite = spr_Lap2_Raldi;
			if (lap3Sprite != null && spr_Lap3_Raldi != null) lap3Sprite.sprite = spr_Lap3_Raldi;
			if (lap4Sprite != null && spr_Lap4_Raldi != null) lap4Sprite.sprite = spr_Lap4_Raldi;
			if (lap5Sprite != null && spr_Lap5_Raldi != null) lap5Sprite.sprite = spr_Lap5_Raldi;
		}
		if (white != null)
		{
			Color c = white.color;
			c.a = 0f;
			white.color = c;
		}
		if (clock == null) clock = base.gameObject;
		if (clocks != null) clocks.SetActive(gc != null && gc.mode == "pizza");
		if (countDown != null) countDown.SetActive(false);
		if (nowPlayingSong != null) nowPlayingComposerText = string.Empty;
		curBpm = 1f;
	}

	private void Start()
	{
		if (time <= 0f) time = 60f;
		if (white != null)
		{
			Color c = white.color;
			c.a = 0f;
			white.color = c;
		}
		if (gc != null && gc.mode == "pizza" && !pizzaTime && !pizzaTimeEnded)
		{
			StartWarTimer(true);
		}
		UpdateText();
	}

	private void Update()
	{
		if (activatedCountdown && white != null)
		{
			Color c = white.color;
			if (c.a > 0f)
			{
				c.a = Mathf.MoveTowards(c.a, 0f, Time.unscaledDeltaTime * 2f);
				white.color = c;
				if (c.a <= 0.001f && white.gameObject.activeSelf) white.gameObject.SetActive(false);
			}
		}
		if (!pizzaTime) return;
		if (!pizzaTimeEnded)
		{
			time -= Time.deltaTime;
			if (time <= 0f)
			{
				time = 0f;
				TimerEnded();
			}
		}
		UpdateText();
		if (gc != null && gc.mode == "pizza" && countDown != null)
		{
			bool show = true;
			if (countDown.activeSelf != show) countDown.SetActive(show);
		}
		if (pizzaTime && !pizzaTimeEnded && audioDevice != null && !audioDevice.isPlaying)
		{
			if (war && aud_WarTheme != null)
			{
				audioDevice.clip = aud_WarTheme;
				audioDevice.loop = true;
				audioDevice.pitch = 1f;
				audioDevice.Play();
			}
			else if (aud_PizzaTimeClips != null && aud_PizzaTimeClips.Length > 0)
			{
				AudioClip clip = aud_PizzaTimeClips[UnityEngine.Random.Range(0, aud_PizzaTimeClips.Length)];
				if (clip != null)
				{
					audioDevice.clip = clip;
					audioDevice.loop = true;
					audioDevice.pitch = 1f;
					audioDevice.Play();
					NowPlaying(clip.name, string.Empty);
				}
			}
		}
		if (nowPlayingSong != null && pizzaTime && !pizzaTimeEnded && (nowPlayingSongText == null || nowPlayingSongText == string.Empty) && aud_PizzaTimeClips != null && aud_PizzaTimeClips.Length > 0)
		{
			// keep the clock text updated even without a playing song
			UpdateText();
		}
	}

	public void StartPizzaTime()
	{
		if (pizzaTimeEnded) return;
		pizzaTime = true;
		activatedCountdown = true;
		war = false;
		if (time <= 0f) time = 60f;
		if (clocks != null) clocks.SetActive(true);
		if (countDown != null) countDown.SetActive(true);
		if (baldiTime != null) baldiTime.SetTrigger("up");
		if (aud_Beep != null && audioDevice != null) audioDevice.PlayOneShot(aud_Beep);
		StartCoroutine(Music());
		UpdateText();
	}

	public void StartWarTimer(bool playTheme = true)
	{
		time = 60f;
		pizzaTime = true;
		pizzaTimeEnded = false;
		war = true;
		activatedCountdown = true;
		if (clocks != null) clocks.SetActive(true);
		if (countDown != null) countDown.SetActive(true);
		if (playTheme && aud_WarTheme != null && audioDevice != null)
		{
			audioDevice.clip = aud_WarTheme;
			audioDevice.loop = true;
			audioDevice.pitch = 1f;
			audioDevice.Play();
			NowPlaying("War Theme", string.Empty);
		}
		else
		{
			StartCoroutine(Music());
		}
		StartCoroutine(WarAmbientColorChange());
		UpdateText();
	}

	public void ActivateLap(int lap)
	{
		bool newLap = false;
		if (lap >= 2 && !lap2) { lap2 = true; newLap = true; if (lap2Sprite != null) lap2Sprite.gameObject.SetActive(true); }
		if (lap >= 3 && !lap3) { lap3 = true; newLap = true; if (lap3Sprite != null) lap3Sprite.gameObject.SetActive(true); }
		if (lap >= 4 && !lap4) { lap4 = true; newLap = true; if (lap4Sprite != null) lap4Sprite.gameObject.SetActive(true); }
		if (lap >= 5 && !lap5) { lap5 = true; newLap = true; if (lap5Sprite != null) lap5Sprite.gameObject.SetActive(true); }
		if (!newLap) return;
		RespawnEverything();
		SmashAllWindows();
		if (gc != null) gc.GetAngry(1f);
		if (baldi != null && player != null)
		{
			baldi.transform.position = player.position + new Vector3(15f, 0f, 15f);
			baldi.GetAngry(1f);
		}
		if (raldi != null && player != null)
		{
			raldi.transform.position = player.position + new Vector3(-15f, 0f, 15f);
			raldi.GetAngry(1f);
		}
		if (lap >= 5)
		{
			StartCoroutine(Lap5Music());
		}
		else if (lap == 4)
		{
			PlayClip(aud_Lap4, null, 1f, 1f);
		}
		else if (lap == 3)
		{
			PlayClip(aud_Lap3, aud_Lap3_Raldi, 1.2f, 1.2f);
		}
		else if (lap == 2)
		{
			PlayClip(aud_Lap2, aud_Lap2_Raldi, 1.1f, 1.1f);
		}
		FlashScreen();
		UpdateText();
	}

	private void RespawnEverything()
	{
		PickupScript[] pickups = FindObjectsOfType<PickupScript>();
		for (int i = 0; i < pickups.Length; i++)
		{
			if (pickups[i] != null) pickups[i].Respawn();
		}
		VendingMachineScript[] machines = FindObjectsOfType<VendingMachineScript>();
		for (int j = 0; j < machines.Length; j++)
		{
			if (machines[j] != null) machines[j].ReFill();
		}
	}

	private void PlayClip(AudioClip normal, AudioClip raldi, float bpmNormal, float bpmRaldi)
	{
		AudioClip clip = normal;
		float bpm = bpmNormal;
		if (raldiThemed && raldi != null)
		{
			clip = raldi;
			bpm = bpmRaldi;
		}
		if (clip == null) return;
		curBpm = bpm;
		AudioSource src = audioDevice != null ? audioDevice : audioDevice2;
		if (src == null) return;
		src.clip = clip;
		src.loop = true;
		src.pitch = 1f;
		src.Play();
		NowPlaying(clip.name, nowPlayingComposerText);
	}

	private void PlayClip(AudioClip normal, float bpmNormal)
	{
		PlayClip(normal, null, bpmNormal, bpmNormal);
	}

	private void SmashAllWindows()
	{
		WindowScript[] windows = FindObjectsOfType<WindowScript>();
		for (int i = 0; i < windows.Length; i++)
		{
			if (windows[i] != null && !windows[i].broken) windows[i].BreakWindow(false);
		}
	}

	private IEnumerator WarAmbientColorChange()
	{
		Color baseColor = Color.white;
		Color warColor = new Color(0.75f, 0.25f, 0.25f, 1f);
		float t = 0f;
		while (pizzaTime && !pizzaTimeEnded && war)
		{
			t += Time.deltaTime * 2f;
			float k = (Mathf.Sin(t) + 1f) * 0.5f;
			RenderSettings.ambientLight = Color.Lerp(baseColor, warColor, k * 0.6f);
			yield return null;
		}
		RenderSettings.ambientLight = baseColor;
	}

	private IEnumerator ChangeAmbientColor(Color fromColor, Color toColor, float duration)
	{
		if (duration <= 0f)
		{
			RenderSettings.ambientLight = toColor;
			yield break;
		}
		float t = 0f;
		while (t < duration)
		{
			t += Time.deltaTime;
			RenderSettings.ambientLight = Color.Lerp(fromColor, toColor, Mathf.Clamp01(t / duration));
			yield return null;
		}
		RenderSettings.ambientLight = toColor;
	}

	private void TimerEnded()
	{
		if (pizzaTimeEnded) return;
		pizzaTimeEnded = true;
		pizzaTime = false;
		war = false;
		activatedCountdown = false;
		if (countDown != null) countDown.SetActive(false);
		if (baldiTime != null) baldiTime.SetTrigger("up");
		if (audioDevice != null)
		{
			if (aud_TimeUpMusic != null)
			{
				audioDevice.clip = aud_TimeUpMusic;
				audioDevice.loop = true;
				audioDevice.pitch = 1f;
				audioDevice.Play();
				NowPlaying("Time Up", string.Empty);
			}
			else
			{
				audioDevice.Stop();
			}
		}
		if (gc != null) gc.GetAngry(1f);
		FlashScreen();
		UpdateText();
	}

	public void AddTime(float time)
	{
		this.time += time;
		if (this.time < 0f) this.time = 0f;
		UpdateText();
	}

	private IEnumerator Music()
	{
		int last = -1;
		while (pizzaTime && !pizzaTimeEnded && !war)
		{
			AudioSource src = audioDevice;
			if (src == null) yield break;
			if (aud_PizzaTimeClips != null && aud_PizzaTimeClips.Length > 0)
			{
				int idx = UnityEngine.Random.Range(0, aud_PizzaTimeClips.Length);
				if (aud_PizzaTimeClips.Length > 1 && idx == last) idx = (idx + 1) % aud_PizzaTimeClips.Length;
				last = idx;
				AudioClip clip = aud_PizzaTimeClips[idx];
				if (clip != null)
				{
					src.clip = clip;
					src.loop = true;
					src.pitch = 1f;
					src.Play();
					NowPlaying(clip.name, string.Empty);
					float len = clip.length > 0f ? clip.length : 5f;
					while (pizzaTime && !pizzaTimeEnded && !war && len > 0f)
					{
						len -= Time.deltaTime;
						yield return null;
					}
					continue;
				}
			}
			yield return new WaitForSeconds(0.5f);
		}
	}

	private IEnumerator Lap5Music()
	{
		while (pizzaTime && !pizzaTimeEnded)
		{
			if (aud_Lap5Clips == null || aud_Lap5Clips.Length == 0)
			{
				yield return new WaitForSeconds(0.5f);
				continue;
			}
			AudioClip clip = aud_Lap5Clips[UnityEngine.Random.Range(0, aud_Lap5Clips.Length)];
			if (clip == null) { yield return new WaitForSeconds(0.5f); continue; }
			if (audioDevice != null)
			{
				audioDevice.clip = clip;
				audioDevice.loop = true;
				audioDevice.pitch = 1f;
				audioDevice.Play();
				NowPlaying(clip.name, string.Empty);
			}
			float len = clip.length > 0f ? clip.length : 5f;
			while (pizzaTime && !pizzaTimeEnded && len > 0f)
			{
				len -= Time.deltaTime;
				yield return null;
			}
		}
	}

	private void NowPlaying(string songName, string composerName)
	{
		nowPlayingSongText = songName;
		nowPlayingComposerText = composerName;
		UpdateText();
	}

	public void UpdateText()
	{
		if (nowPlayingSong != null)
		{
			if (!string.IsNullOrEmpty(nowPlayingSongText) && pizzaTime && !pizzaTimeEnded)
			{
				if (!string.IsNullOrEmpty(nowPlayingComposerText)) nowPlayingSong.text = nowPlayingSongText + "\n" + nowPlayingComposerText;
				else nowPlayingSong.text = nowPlayingSongText;
			}
			else
			{
				nowPlayingSong.text = Mathf.Max(0, Mathf.CeilToInt(time)).ToString();
			}
		}
	}

	private IEnumerator Crossfade(AudioSource fromSource, AudioSource toSource, AudioClip toClip, float duration)
	{
		if (toSource == null) yield break;
		float fromStart = fromSource != null ? fromSource.volume : 0f;
		toSource.clip = toClip;
		toSource.loop = true;
		toSource.volume = 0f;
		if (toClip != null) toSource.Play();
		if (duration <= 0f)
		{
			if (fromSource != null) { fromSource.Stop(); fromSource.volume = fromStart; }
			toSource.volume = 1f;
			yield break;
		}
		float t = 0f;
		while (t < duration)
		{
			t += Time.unscaledDeltaTime;
			float k = Mathf.Clamp01(t / duration);
			toSource.volume = k;
			if (fromSource != null) fromSource.volume = fromStart * (1f - k);
			yield return null;
		}
		if (fromSource != null) { fromSource.Stop(); fromSource.volume = fromStart; }
		toSource.volume = 1f;
	}

	private void FlashScreen()
	{
		StartCoroutine(FlashScreenCoroutine(0.5f));
	}

	private IEnumerator FlashScreenCoroutine(float duration)
	{
		if (white == null) yield break;
		white.gameObject.SetActive(true);
		Color c = white.color;
		c.a = 1f;
		white.color = c;
		float t = 0f;
		while (t < duration)
		{
			t += Time.unscaledDeltaTime;
			c.a = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
			white.color = c;
			yield return null;
		}
		c.a = 0f;
		white.color = c;
		white.gameObject.SetActive(false);
	}
}
