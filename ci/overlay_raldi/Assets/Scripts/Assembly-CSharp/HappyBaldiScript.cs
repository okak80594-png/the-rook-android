using System.Collections;
using UnityEngine;

public class HappyBaldiScript : MonoBehaviour
{
	private SubtitleManager sm;

	[HideInInspector]
	public AudioSource audioDevice;

	public AudioClip aud_Hi;

	public AudioClip[] aud_Quarter;

	public HappyRaldiScript raldi;

	public HappyDaveScript dave;

	public HappyMarcelloScript mark;

	public bool raldiExists;

	public bool daveExists;

	public bool markExists;

	public PickupScript quarter;

	[HideInInspector]
	public AudioQueueScript queue;

	private Animator baldiAnimator;

	private LipSync lipSync;

	public GameControllerScript gc;

	public Transform baldSprite;

	public GameObject wave;

	public GameObject talk;

	private void Awake()
	{
		sm = FindObjectOfType<SubtitleManager>();
		audioDevice = GetComponent<AudioSource>();
		queue = GetComponent<AudioQueueScript>();
		baldiAnimator = GetComponent<Animator>();
		lipSync = GetComponent<LipSync>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		raldiExists = raldi != null;
		daveExists = dave != null;
		markExists = mark != null;
	}

	private IEnumerator Wave()
	{
		if (wave != null) wave.SetActive(true);
		if (audioDevice != null && aud_Hi != null)
		{
			audioDevice.PlayOneShot(aud_Hi);
			if (sm != null) sm.Add3DSubtitle("*Hi!*", aud_Hi.length, Color.white, base.transform, audioDevice);
			yield return new WaitForSeconds(aud_Hi.length);
		}
		if (wave != null) wave.SetActive(false);
	}

	public void DoQuarterLecture()
	{
		StartCoroutine(QuarterDialogue());
		if (dave != null) dave.DoQuarterLecture();
		if (mark != null) mark.IsGoingToDoSomethingImportant();
	}

	private IEnumerator QuarterDialogue()
	{
		if (talk != null) talk.SetActive(true);
		if (audioDevice != null && aud_Quarter != null && aud_Quarter.Length > 0)
		{
			AudioClip clip = aud_Quarter[Random.Range(0, aud_Quarter.Length)];
			audioDevice.PlayOneShot(clip);
			if (sm != null && clip != null) sm.Add3DSubtitle("*Quarter lecture*", clip.length, Color.white, base.transform, audioDevice);
			yield return new WaitForSeconds(clip != null ? clip.length : 1f);
		}
		if (talk != null) talk.SetActive(false);
	}

	private void OnDisable()
	{
		if (wave != null) wave.SetActive(false);
		if (talk != null) talk.SetActive(false);
		StopAllCoroutines();
	}
}
