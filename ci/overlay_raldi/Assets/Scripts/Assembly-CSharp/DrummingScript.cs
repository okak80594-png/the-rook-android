using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DrummingScript : MonoBehaviour
{
	private AudioQueueScript audioQueue;

	public AudioClip drumSound;

	public AudioClip preDrumSound;

	public float fadeDuration;

	private AudioSource audioSource;

	private SubtitleManager sm;

	private List<AudioSource> otherAudioSources;

	public float timer;

	private void Start()
	{
		audioQueue = GetComponent<AudioQueueScript>();
		audioSource = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		otherAudioSources = new List<AudioSource>();
	}

	private void Update()
	{
		if (timer > 0f) timer -= Time.deltaTime;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || timer > 0f) return;
		timer = 5f;
		StartCoroutine(MuteOtherAudioSourcesAndPlaySound());
	}

	private IEnumerator MuteOtherAudioSourcesAndPlaySound()
	{
		if (preDrumSound != null && audioSource != null)
		{
			audioSource.PlayOneShot(preDrumSound);
			yield return new WaitForSeconds(preDrumSound.length);
		}
		if (drumSound != null && audioSource != null)
		{
			audioSource.PlayOneShot(drumSound);
			if (sm != null) sm.Add3DSubtitle("*Drumming*", drumSound.length, Color.white, base.transform, audioSource);
			yield return new WaitForSeconds(drumSound.length);
		}
	}

	private IEnumerator FadeOutOtherAudioSources()
	{
		yield break;
	}

	private IEnumerator FadeInOtherAudioSources()
	{
		yield break;
	}
}
