using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class EndlessController : MonoBehaviour
{
	[Serializable]
	public class Character
	{
		public GameObject CharacterObject;
		public Sprite Icon;
		public bool isHeroin;
	}

	public Sprite nosignal;
	public Sprite[] transitionImages;
	public AudioSource aud;
	public AudioSource endlessMusic;
	public AudioMixerGroup sfxMixer;
	public AudioLowPassFilter filter;
	public AudioClip nosignalBeep;
	public AudioClip TransitionSound;
	public AudioClip[] clockTicks;
	public AudioClip ShopOpen;
	public AudioClip twoMin;
	public AudioClip oneMin;
	public AudioClip fortySec;
	public AudioClip fifthteenSec;
	public AudioClip goodbye;
	public AudioClip[] startups;
	public AudioClip[] numbers;
	public AudioClip[] insults;
	public GameObject endlessHud;
	public GameObject HudCharacters;
	public GameObject charIconPrefab;
	public GameObject mindwaveThing;
	public Transform HatTimer;
	public TMP_Text HatTimerText;
	public TMP_Text HatTimerTextSmal;
	public TMP_Text RoundText;
	public Character[] Characters;
	public Sprite[] HerobrineOnlyIcons;
	public bool endlessActive;
	public int CharsThisRound;
	public int MaxChars;
	public int laps;
	public float StartingTime;
	private float CountdownTime;
	private int tickIndex;
	public GameControllerScript gc;
	public PrincipalScript mark;
	private List<GameObject> ActiveCharacters = new List<GameObject>();
	private List<Vector3> CharOgPositions = new List<Vector3>();
	private float tickTimer;
	private float announceTimer;
	private readonly List<GameObject> spawnedIcons = new List<GameObject>();

	public void StartEndless()
	{
		endlessActive = true;
		if (MaxChars <= 0) MaxChars = 3;
		if (CharsThisRound <= 0) CharsThisRound = MaxChars;
		if (StartingTime <= 0f) StartingTime = 120f;
		CountdownTime = StartingTime;
		laps = 0;
		announceTimer = 0f;
		tickIndex = 0;
		if (endlessHud != null) endlessHud.SetActive(true);
		if (HudCharacters != null) HudCharacters.SetActive(true);
		if (endlessMusic != null)
		{
			endlessMusic.loop = true;
			if (!endlessMusic.isPlaying) endlessMusic.Play();
		}
		if (gc != null) gc.mode = "endless";
		RandomizeCharacters();
		UpdateTimerUI();
		if (startups != null && startups.Length > 0)
		{
			StartCoroutine(PlayAnnouncerLine(startups[UnityEngine.Random.Range(0, startups.Length)], false));
		}
	}

	private void UpdateTimerUI()
	{
		int total = Mathf.Max(0, Mathf.CeilToInt(CountdownTime));
		int m = total / 60;
		int s = total % 60;
		string txt = m.ToString("00") + ":" + s.ToString("00");
		if (HatTimerText != null) HatTimerText.text = txt;
		if (HatTimerTextSmal != null) HatTimerTextSmal.text = txt;
		if (RoundText != null) RoundText.text = "Lap " + (laps + 1);
	}

	private void FixedUpdate()
	{
		if (!endlessActive) return;
		CountdownTime -= Time.fixedDeltaTime;
		tickTimer += Time.fixedDeltaTime;
		if (tickTimer >= 1f)
		{
			tickTimer -= 1f;
			TimerTick();
		}
		if (announceTimer > 0f)
		{
			announceTimer -= Time.fixedDeltaTime;
			if (announceTimer <= 0f)
			{
				AudioClip line = fortySec;
				if (CountdownTime <= 15f) line = fifthteenSec;
				else if (CountdownTime <= 40f) line = fortySec;
				else if (CountdownTime <= 90f) line = oneMin;
				else line = twoMin;
				if (line != null) StartCoroutine(PlayAnnouncerLine(line, false));
			}
		}
		UpdateTimerUI();
		if (CountdownTime <= 0f)
		{
			TheCycleContinues();
		}
	}

	public void TheCycleContinues()
	{
		laps++;
		CountdownTime = StartingTime;
		CharsThisRound = Mathf.Clamp(MaxChars + laps, 1, Characters != null ? Characters.Length : MaxChars);
		StartCoroutine(NoSignalTransitionOnly());
		StartCoroutine(TransitionAnimation());
		ClearCharacters();
		RandomizeCharacters();
		if (startups != null && startups.Length > 0)
		{
			StartCoroutine(PlayAnnouncerLine(startups[UnityEngine.Random.Range(0, startups.Length)], false));
		}
		if (numbers != null && numbers.Length > 0)
		{
			StartCoroutine(PlayAnnouncerLine(numbers[UnityEngine.Random.Range(0, numbers.Length)], false));
		}
	}

	public void RandomizeCharacters()
	{
		ActiveCharacters.Clear();
		CharOgPositions.Clear();
		if (Characters == null) return;
		int target = Mathf.Clamp(CharsThisRound, 1, Characters.Length);
		List<int> pool = new List<int>();
		for (int i = 0; i < Characters.Length; i++)
		{
			if (Characters[i] != null && Characters[i].CharacterObject != null) pool.Add(i);
		}
		for (int n = 0; n < target && pool.Count > 0; n++)
		{
			int pick = UnityEngine.Random.Range(0, pool.Count);
			int idx = pool[pick];
			pool.RemoveAt(pick);
			Character c = Characters[idx];
			CharOgPositions.Add(c.CharacterObject.transform.position);
			c.CharacterObject.SetActive(true);
			ActiveCharacters.Add(c.CharacterObject);
			SpawnIcon(c);
		}
		if (mindwaveThing != null) mindwaveThing.SetActive(true);
	}

	private void SpawnIcon(Character c)
	{
		if (HudCharacters == null || charIconPrefab == null) return;
		GameObject icon = Instantiate(charIconPrefab, HudCharacters.transform);
		icon.SetActive(true);
		Image img = icon.GetComponentInChildren<Image>();
		if (img != null)
		{
			if (c.isHeroin && HerobrineOnlyIcons != null && HerobrineOnlyIcons.Length > 0)
			{
				img.sprite = HerobrineOnlyIcons[UnityEngine.Random.Range(0, HerobrineOnlyIcons.Length)];
			}
			else if (c.Icon != null)
			{
				img.sprite = c.Icon;
			}
		}
		spawnedIcons.Add(icon);
	}

	public void ClearCharacters()
	{
		for (int i = 0; i < ActiveCharacters.Count; i++)
		{
			if (ActiveCharacters[i] != null)
			{
				ActiveCharacters[i].SetActive(false);
				if (i < CharOgPositions.Count)
				{
					ActiveCharacters[i].transform.position = CharOgPositions[i];
				}
			}
		}
		ActiveCharacters.Clear();
		CharOgPositions.Clear();
		for (int i = 0; i < spawnedIcons.Count; i++)
		{
			if (spawnedIcons[i] != null) Destroy(spawnedIcons[i]);
		}
		spawnedIcons.Clear();
		if (mindwaveThing != null) mindwaveThing.SetActive(false);
	}

	public IEnumerator TransitionAnimation()
	{
		if (aud != null && TransitionSound != null) aud.PlayOneShot(TransitionSound);
		if (mindwaveThing != null)
		{
			mindwaveThing.SetActive(true);
			yield return new WaitForSeconds(0.4f);
			mindwaveThing.SetActive(false);
		}
		yield return new WaitForSeconds(0.3f);
	}

	public IEnumerator NoSignalTransitionOnly()
	{
		if (filter != null) filter.cutoffFrequency = 500f;
		if (aud != null && nosignalBeep != null)
		{
			aud.outputAudioMixerGroup = sfxMixer;
			aud.PlayOneShot(nosignalBeep);
		}
		yield return new WaitForSeconds(0.5f);
		if (filter != null) filter.cutoffFrequency = 22000f;
	}

	public void TimerTick()
	{
		if (aud != null && clockTicks != null && clockTicks.Length > 0)
		{
			aud.outputAudioMixerGroup = sfxMixer;
			aud.PlayOneShot(clockTicks[tickIndex % clockTicks.Length]);
			tickIndex++;
		}
		announceTimer = 1f;
	}

	public IEnumerator PlayAnnouncerLine(AudioClip line, bool insult = true)
	{
		if (line == null) yield break;
		if (insult && insults != null && insults.Length > 0 && UnityEngine.Random.value < 0.35f)
		{
			line = insults[UnityEngine.Random.Range(0, insults.Length)];
		}
		if (aud != null)
		{
			aud.outputAudioMixerGroup = sfxMixer;
			aud.PlayOneShot(line);
		}
		yield return new WaitForSeconds(Mathf.Min(3f, line.length));
	}
}
