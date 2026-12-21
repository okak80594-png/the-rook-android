using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class corruptDaldiTimerScript : MonoBehaviour
{
	public float timer;
	public bool timing = true;
	private int lastTime;
	public TMP_Text timerText;
	public AudioSource aud;
	public AudioClip tick;
	public AudioClip add;

	private void Start()
	{
		if (timerText != null)
		{
			timerText.color = Color.red;
		}
		lastTime = (int)timer;
	}

	private void Update()
	{
		if (!timing)
		{
			return;
		}
		int now = (int)timer;
		if (now != lastTime)
		{
			if (aud != null)
			{
				aud.PlayOneShot(tick);
			}
			if (timerText != null)
			{
				TimeSpan ts = TimeSpan.FromSeconds(timer);
				timerText.text = string.Format("{0:D2}:{1:D2}", ts.Minutes, ts.Seconds);
			}
			lastTime = (int)timer;
		}
		timer -= Time.deltaTime;
	}

	public IEnumerator addTime(float time)
	{
		if (timerText != null)
		{
			timerText.color = Color.green;
		}
		timing = false;
		if (aud != null)
		{
			aud.PlayOneShot(add);
		}
		float newTime = timer + time;
		if (timer == newTime)
		{
			timing = true;
			if (timerText != null)
			{
				timerText.color = Color.red;
			}
			yield break;
		}
		while (timer != newTime)
		{
			timer += 1f;
			if (timerText != null)
			{
				TimeSpan ts = TimeSpan.FromSeconds(timer);
				timerText.text = string.Format("{0:D2}:{1:D2}", ts.Minutes, ts.Seconds);
			}
			if (time > newTime)
			{
				time = newTime;
			}
			yield return new WaitForSeconds(0.05f);
			if (timer == newTime)
			{
				timing = true;
				if (timerText != null)
				{
					timerText.color = Color.red;
				}
				yield break;
			}
		}
		timing = true;
		if (timerText != null)
		{
			timerText.color = Color.red;
		}
	}
}
