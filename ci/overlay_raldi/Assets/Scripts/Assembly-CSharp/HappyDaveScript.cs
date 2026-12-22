using System.Collections;
using UnityEngine;

public class HappyDaveScript : MonoBehaviour
{
	private SubtitleManager sm;

	[HideInInspector]
	public AudioSource audioDevice;

	public AudioClip[] aud_Hi;

	public AudioClip[] aud_Quarter;

	public PickupScript quarter;

	[HideInInspector]
	public AudioQueueScript queue;

	public LipSync lipSync;

	private void Awake()
	{
		sm = FindObjectOfType<SubtitleManager>();
		audioDevice = GetComponent<AudioSource>();
		queue = GetComponent<AudioQueueScript>();
		if (lipSync == null) lipSync = GetComponent<LipSync>();
	}

	private IEnumerator Wave()
	{
		if (audioDevice != null && aud_Hi != null && aud_Hi.Length > 0)
		{
			AudioClip clip = aud_Hi[Random.Range(0, aud_Hi.Length)];
			audioDevice.PlayOneShot(clip);
			if (sm != null && clip != null) sm.Add3DSubtitle("*Hi!*", clip.length, Color.white, base.transform, audioDevice);
			yield return new WaitForSeconds(clip != null ? clip.length : 1f);
		}
		yield break;
	}

	public void DoQuarterLecture()
	{
		if (!base.gameObject.activeInHierarchy) return;
		StartCoroutine(QuarterDialogue());
	}

	private IEnumerator QuarterDialogue()
	{
		if (audioDevice != null && aud_Quarter != null && aud_Quarter.Length > 0)
		{
			AudioClip clip = aud_Quarter[Random.Range(0, aud_Quarter.Length)];
			audioDevice.PlayOneShot(clip);
			if (sm != null && clip != null) sm.Add3DSubtitle("*Quarter lecture*", clip.length, Color.white, base.transform, audioDevice);
			yield return new WaitForSeconds(clip != null ? clip.length : 1f);
		}
		yield break;
	}
}
