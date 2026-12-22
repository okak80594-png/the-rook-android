using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BaldiTVScript : MonoBehaviour
{
	private Queue<(bool, AudioClip)> _requestQueue;

	private bool _isProcessing;

	public GameControllerScript gc;

	public AudioSource AudioGC;

	public AudioSource Audio;

	public AudioSource AudioEnd;

	public AudioSource AudioAlert;

	public Animator BaldiTVAnimator;

	public bool isBaldiTV;

	public bool isBaldiTVEnd;

	public bool triggerAnim;

	public bool triggerAnimSkipAlert;

	public Animator baldi;

	public AudioClip aud_Alert;

	public AudioClip aud_Static;

	public AudioClip aud_BaldiFunny;

	public AudioClip aud_BaldiFunnyRaldi;

	public AudioClip aud_BaldiFunnyGeneric;

	public AudioClip aud_BaldiFunnyGenericGETOUT;

	public AudioClip aud_BaldiFunnyGenericOHNO;

	public bool sevenNotebookTVDone;

	public AudioClip aud_BaldiMinecraft;

	public AudioClip aud_BaldiSteve;

	public int chance;

	public BaldiTVScript rtv;

	public bool isRaldiTV;

	public float speed;

	public AudioClip aud_Ring;

	public AudioClip aud_ClassDismissed;

	private SubtitleManager sm;

	public bool didTimeUp;

	public PizzaTimer pt;

	public bool inQueue;

	private int lastNotebookPrefValue;

	public Transform notebookCountTransform;

	public AudioClip testClip;

	public bool test;

	public bool testExclamation;

	public int testSound;

	private void Start()
	{
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (_requestQueue == null) _requestQueue = new Queue<(bool, AudioClip)>();
		lastNotebookPrefValue = PlayerPrefs.GetInt("NotebookCountOverBaldiTV", 0);
		UpdateHierarchyOrder();
		if (isBaldiTV && AudioGC == null && gc != null) AudioGC = gc.GetComponent<AudioSource>();
	}

	private void Update()
	{
		int pref = PlayerPrefs.GetInt("NotebookCountOverBaldiTV", 0);
		if (pref != lastNotebookPrefValue)
		{
			bool increased = pref > lastNotebookPrefValue;
			lastNotebookPrefValue = pref;
			UpdateHierarchyOrder();
			if (increased)
			{
				QueueRequest(false, 0, null);
			}
		}
		if (test && testClip != null)
		{
			test = false;
			bool skip = testExclamation;
			testExclamation = false;
			AudioClip clip = testClip;
			testClip = null;
			QueueRequest(skip, testSound, clip);
			testSound = 0;
		}
		if (didTimeUp)
		{
			didTimeUp = false;
			AudioClip line = aud_ClassDismissed;
			if (line == null) line = aud_BaldiFunnyRaldi;
			QueueRequest(true, 0, line);
		}
		if (triggerAnim)
		{
			triggerAnim = false;
			if (BaldiTVAnimator != null) BaldiTVAnimator.SetTrigger("up");
			StartCoroutine(WaitForAnimationToFinish("BaldiTVUp"));
		}
		if (triggerAnimSkipAlert)
		{
			triggerAnimSkipAlert = false;
			if (BaldiTVAnimator != null) BaldiTVAnimator.SetTrigger("up");
			StartCoroutine(WaitForAnimationToFinish("BaldiTVUp"));
		}
		if (inQueue && !_isProcessing && _requestQueue != null && _requestQueue.Count > 0)
		{
			StartCoroutine(ProcessQueue());
		}
	}

	public void QueueRequest(bool skipAlert, int alertSound, AudioClip line = null)
	{
		if (_requestQueue == null) _requestQueue = new Queue<(bool, AudioClip)>();
		if (!skipAlert)
		{
			AudioClip alert = aud_Alert;
			if (alert == null) alert = aud_Ring;
			if (alert != null)
			{
				AudioSource src = AudioAlert != null ? AudioAlert : Audio;
				if (src != null) src.PlayOneShot(alert);
				if (sm != null) sm.Add2DSubtitle("*RIIIING!*", alert.length + 0.5f, Color.white);
			}
		}
		_requestQueue.Enqueue((skipAlert, line));
		inQueue = true;
		if (!_isProcessing)
		{
			StartCoroutine(ProcessQueue());
		}
	}

	private IEnumerator ProcessQueue()
	{
		if (_isProcessing) yield break;
		_isProcessing = true;
		inQueue = true;
		while (_requestQueue != null && _requestQueue.Count > 0)
		{
			var req = _requestQueue.Dequeue();
			bool skipAlert = req.Item1;
			AudioClip line = req.Item2;
			if (!skipAlert)
			{
				AudioClip alert = aud_Alert;
				if (alert == null) alert = aud_Ring;
				AudioSource src = AudioAlert != null ? AudioAlert : Audio;
				if (alert != null && src != null)
				{
					src.PlayOneShot(alert);
					if (sm != null) sm.Add2DSubtitle("*RIIIING!*", alert.length + 0.5f, Color.white);
					if (alert.length > 0f) yield return new WaitForSeconds(alert.length);
				}
			}
			if (line != null)
			{
				AudioSource src2 = Audio != null ? Audio : AudioGC;
				if (src2 != null)
				{
					src2.loop = false;
					src2.clip = line;
					src2.Play();
				}
				if (sm != null && line.length > 0f)
				{
					sm.Add2DSubtitle("*" + line.name + "*", line.length, Color.white);
				}
				if (line.length > 0f) yield return new WaitForSeconds(line.length);
				else yield return null;
			}
			else
			{
				yield return StartCoroutine(BaldiSequence());
			}
		}
		_isProcessing = false;
		inQueue = false;
		if (isBaldiTVEnd && AudioEnd != null && aud_Static != null)
		{
			AudioEnd.PlayOneShot(aud_Static);
		}
	}

	private IEnumerator BaldiSequence()
	{
		AudioClip clip = null;
		if (isRaldiTV && aud_BaldiFunnyRaldi != null)
		{
			clip = aud_BaldiFunnyRaldi;
		}
		else if (sevenNotebookTVDone && chance > 0 && aud_BaldiFunnyGenericOHNO != null)
		{
			clip = aud_BaldiFunnyGenericOHNO;
		}
		else if (sevenNotebookTVDone && aud_BaldiFunnyGenericGETOUT != null)
		{
			clip = aud_BaldiFunnyGenericGETOUT;
		}
		else if (aud_BaldiFunny != null)
		{
			clip = aud_BaldiFunny;
		}
		else if (aud_BaldiFunnyGeneric != null)
		{
			clip = aud_BaldiFunnyGeneric;
		}
		if (clip == null && aud_Static != null)
		{
			clip = aud_Static;
		}
		if (BaldiTVAnimator != null) BaldiTVAnimator.SetBool("processing", true);
		if (baldi != null) baldi.SetTrigger("talk");
		if (clip != null)
		{
			AudioSource src = Audio != null ? Audio : AudioGC;
			if (src != null)
			{
				src.loop = false;
				src.clip = clip;
				src.Play();
			}
			if (sm != null) sm.Add2DSubtitle("*" + clip.name + "*", clip.length > 0f ? clip.length : 2f, Color.white);
			float len = clip.length > 0f ? clip.length : 2f;
			yield return new WaitForSeconds(len);
		}
		else
		{
			yield return new WaitForSeconds(1f);
		}
		if (BaldiTVAnimator != null) BaldiTVAnimator.SetBool("processing", false);
		OnBaldiTVUpEnd();
	}

	private void WaitUntilAnimationIsOver(string animation)
	{
		StartCoroutine(WaitForAnimationToFinish(animation));
	}

	private IEnumerator WaitForAnimationToFinish(string animation)
	{
		yield return new WaitForSeconds(0.5f);
		if (BaldiTVAnimator != null)
		{
			BaldiTVAnimator.SetBool("processing", false);
		}
		OnBaldiTVUpEnd();
	}

	private void OnBaldiTVUpEnd()
	{
		if (baldi != null)
		{
			baldi.SetTrigger("talked");
		}
		if (BaldiTVAnimator != null)
		{
			BaldiTVAnimator.SetTrigger("talked");
		}
		triggerAnim = false;
		triggerAnimSkipAlert = false;
		isBaldiTVEnd = false;
	}

	private void UpdateHierarchyOrder()
	{
		if (notebookCountTransform == null) return;
		if (PlayerPrefs.GetInt("NotebookCountOverBaldiTV", 0) == 1)
		{
			notebookCountTransform.SetAsLastSibling();
		}
	}
}
