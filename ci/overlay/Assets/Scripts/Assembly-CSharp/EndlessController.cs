using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using DG.Tweening;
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

	public void StartEndless()
	{
		if (Characters != null)
		{
			if (CharOgPositions.Count != Characters.Length)
			{
				CharOgPositions.Clear();
				for (int i = 0; i < Characters.Length; i++)
				{
					Character ch = Characters[i];
					Vector3 pos = (ch != null && ch.CharacterObject != null) ? ch.CharacterObject.transform.position : Vector3.zero;
					CharOgPositions.Add(pos);
				}
			}
		}
		if (gc != null)
		{
			if (gc.playerTransform != null)
			{
				gc.playerTransform.position = gc.InstaStartPos;
			}
			if (gc.player != null)
			{
				gc.player.SpeedMultiplier = 1f;
			}
			if (gc.baldiScrpt != null)
			{
				gc.baldiScrpt.baldiWait = 2.158273f;
				gc.baldiScrpt.baldiAnger = 0f;
			}
			gc.ActivateSpoopMode();
			if (gc.skyEffects != null)
			{
				gc.skyEffects.flashSkyEffect = true;
			}
		}
		CountdownTime = StartingTime;
		if (endlessHud != null)
		{
			endlessHud.SetActive(true);
		}
		RandomizeCharacters();
		if (RoundText != null)
		{
			RoundText.text = "ROUND " + laps;
		}
		SaveLoadSystem sls = SaveLoadSystem.Get();
		if (sls != null && sls.Data != null)
		{
			string trackPath = sls.Data.endlessTrackPath;
			if (!string.IsNullOrEmpty(trackPath) && trackPath != "Default" && File.Exists(trackPath))
			{
				AudioClip customClip = DaldisHouseUD.ExtraFuctions.LoadSound(trackPath);
				if (endlessMusic != null)
				{
					endlessMusic.clip = customClip;
				}
			}
		}
		if (endlessMusic != null)
		{
			endlessMusic.Play();
		}
		endlessActive = true;
	}

	private void FlashTimer()
	{
		if (HatTimer == null)
		{
			return;
		}
		HatTimer.localScale = new Vector3(2.25f, 2.25f, 0f);
		DOTween.To(() => 2.25f, delegate(float x)
		{
			if (HatTimer != null)
			{
				HatTimer.localScale = new Vector3(x, x, 0f);
			}
		}, 2f, 0.25f);
	}

	private void FixedUpdate()
	{
		if (!endlessActive)
		{
			return;
		}
		CountdownTime -= 0.02f;
		int whole = Mathf.FloorToInt(CountdownTime);
		float frac = CountdownTime - (float)whole;
		if (HatTimerText != null)
		{
			HatTimerText.text = whole.ToString();
		}
		if (HatTimerTextSmal != null)
		{
			HatTimerTextSmal.text = Mathf.FloorToInt(frac * 100f).ToString();
		}
		if (frac <= 0.02f)
		{
			if (clockTicks != null && clockTicks.Length > 0 && tickIndex >= 0 && tickIndex < clockTicks.Length)
			{
				DaldisHouseUD.SimpleSoundPlayer.PlaySound(clockTicks[tickIndex], 1f, sfxMixer);
				tickIndex = (tickIndex + 1) % clockTicks.Length;
			}
			FlashTimer();
			if (whole >= 2 && whole <= 11 && numbers != null && whole - 2 < numbers.Length && aud != null)
			{
				aud.PlayOneShot(numbers[whole - 2]);
			}
			if (whole == 0 && aud != null)
			{
				aud.PlayOneShot(goodbye);
			}
			if (whole == 16)
			{
				StartCoroutine(PlayAnnouncerLine(fifthteenSec, false));
			}
			if (whole == 41)
			{
				StartCoroutine(PlayAnnouncerLine(fortySec, true));
			}
			if (whole == 81)
			{
				StartCoroutine(PlayAnnouncerLine(oneMin, true));
			}
			if (whole == 121)
			{
				StartCoroutine(PlayAnnouncerLine(twoMin, true));
			}
			if (whole <= 0 && gc != null && gc.player != null)
			{
				gc.player.hurt(3);
			}
		}
	}

	public void TheCycleContinues()
	{
		ClearCharacters();
		if (gc != null)
		{
			if (gc.playerTransform != null)
			{
				gc.playerTransform.position = gc.InstaStartPos;
			}
			if (gc.player != null)
			{
				gc.player.SpeedMultiplier = 1f;
			}
			if (gc.baldiScrpt != null)
			{
				gc.baldiScrpt.baldiWait = 2.158273f;
				gc.baldiScrpt.baldiAnger = 0f;
			}
		}
		if (mark != null)
		{
			mark.detentions = 0;
		}
		CountdownTime = StartingTime;
		if (gc != null)
		{
			gc.maxNotebooks += 12;
			gc.exitsReached = 0;
			gc.UpdateNotebookCount();
			if (gc.bookIconAnimator != null)
			{
				gc.bookIconAnimator.SetTrigger("doorg");
			}
		}
		CharsThisRound = Mathf.Clamp(CharsThisRound + 1, 1, MaxChars);
		if (gc != null && gc.notebookScripts != null)
		{
			for (int i = 0; i < gc.notebookScripts.Length; i++)
			{
				NotebookScript notebook = gc.notebookScripts[i];
				if (notebook != null)
				{
					notebook.Respawn();
				}
			}
		}
		laps++;
		if (RoundText != null)
		{
			RoundText.text = "ROUND " + laps;
		}
		RandomizeCharacters();
		StartCoroutine(TransitionAnimation());
	}

	public void RandomizeCharacters()
	{
		if (Characters == null || Characters.Length == 0)
		{
			return;
		}
		List<int> available = new List<int>();
		for (int i = 0; i < Characters.Length; i++)
		{
			Character candidate = Characters[i];
			if (candidate == null) continue;
			if (candidate.CharacterObject == null) continue;
			if (ActiveCharacters.Contains(candidate.CharacterObject)) continue;
			available.Add(i);
		}
		int target = CharsThisRound;
		if (target > available.Count) target = available.Count;
		for (int n = 0; n < target; n++)
		{
			int pick = UnityEngine.Random.Range(0, available.Count);
			Character c = Characters[available[pick]];
			available.RemoveAt(pick);
			if (c == null) continue;
			if (c.CharacterObject == null) continue;
			c.CharacterObject.SetActive(true);
			SpawnCharacterIcon(c);
			ActiveCharacters.Add(c.CharacterObject);
		}
	}

	private void SpawnCharacterIcon(Character c)
	{
		if (c == null) return;
		if (charIconPrefab == null) return;
		if (HudCharacters == null) return;
		GameObject icon = Instantiate(charIconPrefab, HudCharacters.transform);
		if (icon == null) return;
		if (!icon.activeSelf) icon.SetActive(true);
		Image img = icon.GetComponent<Image>();
		if (img == null) return;
		if (c.isHeroin)
		{
			if (HerobrineOnlyIcons != null && HerobrineOnlyIcons.Length > 0)
			{
				int idx = UnityEngine.Random.Range(0, HerobrineOnlyIcons.Length);
				img.sprite = HerobrineOnlyIcons[idx];
			}
			return;
		}
		img.sprite = c.Icon;
	}

	public void ClearCharacters()
	{
		if (ActiveCharacters != null)
		{
			ActiveCharacters.Clear();
		}
		if (Characters != null)
		{
			for (int i = 0; i < Characters.Length; i++)
			{
				Character c = Characters[i];
				if (c == null || c.CharacterObject == null)
				{
					continue;
				}
				if (CharOgPositions != null && i < CharOgPositions.Count)
				{
					c.CharacterObject.transform.position = CharOgPositions[i];
				}
				c.CharacterObject.SetActive(false);
			}
		}
		if (HudCharacters != null)
		{
			Transform hudTransform = HudCharacters.transform;
			for (int i = hudTransform.childCount - 1; i >= 0; i--)
			{
				Destroy(hudTransform.GetChild(i).gameObject);
			}
		}
		if (gc != null && gc.killedNpcs != null)
		{
			for (int i = 0; i < gc.killedNpcs.Count; i++)
			{
				Coroutine routine = gc.killedNpcs[i];
				if (routine != null)
				{
					gc.StopCoroutine(routine);
				}
			}
			gc.killedNpcs.Clear();
		}
	}

	public IEnumerator TransitionAnimation()
	{
		if (gc != null)
		{
			gc.learningActive = true;
		}
		if (filter != null)
		{
			DOTween.To(() => filter.cutoffFrequency, delegate(float x)
			{
				if (filter != null)
				{
					filter.cutoffFrequency = x;
				}
			}, 2500f, 0.5f);
		}
		StartCoroutine(DaldisHouseUD.ExtraFuctions.ImageStay(0.5f, nosignal, nosignalBeep, sfxMixer, true));
		yield return new WaitForSecondsRealtime(0.5f);
		if (TransitionSound != null && transitionImages != null && transitionImages.Length > 0)
		{
			Sprite chosen = transitionImages[UnityEngine.Random.Range(0, transitionImages.Length)];
			float length = TransitionSound.length;
			StartCoroutine(DaldisHouseUD.ExtraFuctions.ImageStay(length, chosen, TransitionSound, sfxMixer, false));
			yield return new WaitForSecondsRealtime(length);
		}
		StartCoroutine(DaldisHouseUD.ExtraFuctions.ImageStay(0.5f, nosignal, nosignalBeep, sfxMixer, true));
		yield return new WaitForSecondsRealtime(0.5f);
		if (filter != null)
		{
			DOTween.To(() => filter.cutoffFrequency, delegate(float x)
			{
				if (filter != null)
				{
					filter.cutoffFrequency = x;
				}
			}, 22000f, 0.5f);
		}
		if (gc != null)
		{
			gc.learningActive = false;
		}
	}

	public IEnumerator NoSignalTransitionOnly()
	{
		if (gc != null)
		{
			gc.learningActive = true;
		}
		if (filter != null)
		{
			DOTween.To(() => filter.cutoffFrequency, delegate(float x)
			{
				if (filter != null)
				{
					filter.cutoffFrequency = x;
				}
			}, 2500f, 0.25f);
		}
		StartCoroutine(DaldisHouseUD.ExtraFuctions.ImageStay(0.5f, nosignal, nosignalBeep, sfxMixer, true));
		yield return new WaitForSecondsRealtime(0.5f);
		if (filter != null)
		{
			DOTween.To(() => filter.cutoffFrequency, delegate(float x)
			{
				if (filter != null)
				{
					filter.cutoffFrequency = x;
				}
			}, 22000f, 0.25f);
		}
		if (gc != null)
		{
			gc.learningActive = false;
		}
	}

	public void TimerTick()
	{
		if (clockTicks != null && clockTicks.Length > 0)
		{
			if (tickIndex >= 0 && tickIndex < clockTicks.Length)
			{
				DaldisHouseUD.SimpleSoundPlayer.PlaySound(clockTicks[tickIndex], 1f, sfxMixer);
			}
			tickIndex = (tickIndex + 1) % clockTicks.Length;
		}
		FlashTimer();
	}

	public IEnumerator PlayAnnouncerLine(AudioClip line, bool insult = true)
	{
		if (line == null)
		{
			yield break;
		}
		if (startups != null && startups.Length > 0 && aud != null)
		{
			AudioClip startup = startups[UnityEngine.Random.Range(0, startups.Length)];
			if (startup != null)
			{
				aud.PlayOneShot(startup);
				yield return new WaitForSeconds(startup.length);
			}
		}
		if (aud != null)
		{
			aud.PlayOneShot(line);
			if (insult)
			{
				yield return new WaitForSeconds(line.length);
				if (insults != null && insults.Length > 0)
				{
					AudioClip insultClip = insults[UnityEngine.Random.Range(0, insults.Length)];
					if (insultClip != null)
					{
						aud.PlayOneShot(insultClip);
					}
				}
			}
		}
	}
}
