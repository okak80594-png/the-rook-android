using System;
using System.Collections;
using System.IO;
using DaldisHouseUD;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;

public class EscapeManager : MonoBehaviour
{
	public bool EscapeActivated;

	public AudioSource aud;

	public float EscapeTime;

	public TMP_Text TimerTXT;

	public PlayerScript ps;

	public GameControllerScript gc;

	public AudioClip placeholder;

	public PlayableDirector takeFlag;

	public PlayableAsset take2;

	public PlayableAsset take3;

	private bool lap3On;

	public EscapeMusic[] musica;

	private string[] paths;

	private void Start()
	{
		for (int i = 0; i < musica.Length; i++)
		{
			if (musica[i] == null)
			{
				continue;
			}
			musica[i].intro = placeholder;
			musica[i].loop = placeholder;
			if (paths != null && i < paths.Length)
			{
				string introPath = paths[i] + "/Intro.ogg";
				if (File.Exists(introPath))
				{
					musica[i].intro = ExtraFuctions.LoadSound(introPath);
				}
				string loopPath = paths[i] + "/Loop.ogg";
				if (File.Exists(loopPath))
				{
					musica[i].loop = ExtraFuctions.LoadSound(loopPath);
				}
			}
		}
	}

	private void Update()
	{
		if (!EscapeActivated || lap3On)
		{
			return;
		}
		if (EscapeTime <= 0f)
		{
			if (ps != null)
			{
				ps.hurt(3);
			}
			return;
		}
		EscapeTime -= Time.deltaTime;
		TimeSpan span = TimeSpan.FromSeconds(EscapeTime);
		if (TimerTXT != null)
		{
			TimerTXT.text = string.Format("{0:D2}:{1:D2}", span.Minutes, span.Seconds);
		}
	}

	public void ActivateEscape()
	{
		if (gc != null)
		{
			RenderSettings.skybox = gc.escapeSky;
		}
		EscapeActivated = true;
		if (gc != null && musica != null)
		{
			int index = gc.lap - 1;
			if (index >= 0 && index < musica.Length && musica[index] != null)
			{
				StartCoroutine(musicIntro(musica[index].intro, musica[index].loop));
			}
		}
	}

	public void ShowTakeFlag(int lap)
	{
		if (takeFlag != null)
		{
			takeFlag.playableAsset = lap == 2 ? take2 : take3;
			takeFlag.gameObject.SetActive(false);
			takeFlag.gameObject.SetActive(true);
		}
	}

	private IEnumerator musicIntro(AudioClip intro, AudioClip loop)
	{
		if (aud != null)
		{
			aud.Stop();
			if (intro != null)
			{
				aud.PlayOneShot(intro);
				yield return new WaitForSeconds(intro.length);
			}
			aud.clip = loop;
			aud.loop = true;
			aud.Play();
		}
	}
}
