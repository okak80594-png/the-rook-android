using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class HappyRaldiScript : MonoBehaviour
{
	private SubtitleManager sm;

	[HideInInspector]
	public AudioSource audioDevice;

	public AudioClip aud_Rah;

	public AudioClip aud_Gangnam;

	public AudioClip aud_GangnamNoCopyright;

	private Animator raldiAnimator;

	public GameControllerScript gc;

	private Billboard billboard;

	private Seizure seizure;

	public AudioMixerGroup mssic;

	public GameObject caption;

	public Transform player;

	private AudioLowPassFilter lowPassFilter;

	public AudioSource schoolMusic;

	public Transform sprite;

	public float normalCutoffFrequency;

	public float muffledCutoffFrequency;

	private void Awake()
	{
		sm = FindObjectOfType<SubtitleManager>();
		audioDevice = GetComponent<AudioSource>();
		raldiAnimator = GetComponent<Animator>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (sprite == null) sprite = base.transform;
		billboard = sprite.GetComponent<Billboard>();
		seizure = sprite.GetComponent<Seizure>();
		lowPassFilter = GetComponent<AudioLowPassFilter>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (caption != null) caption.SetActive(false);
	}

	private void Update()
	{
		if (player != null)
		{
			float num = Vector3.Distance(base.transform.position, player.position);
			if (num < 15f) MuffleAudio();
			else UnmuffleAudio();
		}
	}

	private IEnumerator Wave()
	{
		if (audioDevice != null && aud_Rah != null)
		{
			audioDevice.PlayOneShot(aud_Rah);
			if (sm != null) sm.Add3DSubtitle("*Rah!*", aud_Rah.length, Color.white, base.transform, audioDevice);
			yield return new WaitForSeconds(aud_Rah.length);
		}
	}

	public void CommitGangnam()
	{
		AudioClip clip = (PlayerPrefs.GetInt("Copyright", 0) == 1 || aud_Gangnam == null) ? aud_GangnamNoCopyright : aud_Gangnam;
		if (audioDevice != null && clip != null)
		{
			audioDevice.PlayOneShot(clip);
			if (sm != null) sm.Add3DSubtitle("*Gangnam Style*", clip.length, Color.white, base.transform, audioDevice);
		}
		if (caption != null) caption.SetActive(true);
		if (billboard != null) billboard.enabled = false;
		if (seizure != null) seizure.enabled = true;
		if (schoolMusic != null) schoolMusic.Pause();
		StartCoroutine(StopAfter(clip));
	}

	private IEnumerator StopAfter(AudioClip clip)
	{
		yield return new WaitForSeconds(clip != null ? clip.length : 3f);
		if (caption != null) caption.SetActive(false);
		if (schoolMusic != null) schoolMusic.UnPause();
	}

	public void MuffleAudio()
	{
		if (lowPassFilter != null) lowPassFilter.cutoffFrequency = muffledCutoffFrequency;
	}

	public void UnmuffleAudio()
	{
		if (lowPassFilter != null) lowPassFilter.cutoffFrequency = normalCutoffFrequency;
	}
}
