using System.Collections;
using UnityEngine;

public class PlayIntroThenLoop : MonoBehaviour
{
	private AudioSource audioDevice;

	public AudioClip aud_Intro;

	public AudioClip aud_Loop;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		if (audioDevice != null && aud_Intro != null)
		{
			audioDevice.clip = aud_Intro;
			audioDevice.Play();
			StartCoroutine(WaitForIntro());
		}
	}

	private IEnumerator WaitForIntro()
	{
		yield return new WaitForSeconds(aud_Intro.length);
		if (audioDevice != null && aud_Loop != null)
		{
			audioDevice.clip = aud_Loop;
			audioDevice.loop = true;
			audioDevice.Play();
		}
	}
}
