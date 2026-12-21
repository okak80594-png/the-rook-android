using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class SlendermanController : MonoBehaviour
{
	public float collectionTimer;
	public bool collectionStarted;
	public int pagesCollected;
	public int pagesToCollect;
	public Animator collecHud;
	public SlendermanScript slend;
	public GameControllerScript gc;
	public GameObject pagePrefab;
	public GameObject jumpscare;
	public TMP_Text pagesCollectedTxt;
	public TMP_Text timeLeftTxt;
	public AudioSource StaticSource;
	private int TimesCollect;
	public Material Static;
	private int[] pagesNeeded;

	public SlendermanController()
	{
		pagesNeeded = new int[4] { 1, 2, 3, 4 };
	}

	private void Update()
	{
		if (!collectionStarted)
		{
			return;
		}
		if (collectionTimer > 0f)
		{
			collectionTimer -= Time.deltaTime;
			if (timeLeftTxt != null)
			{
				System.TimeSpan ts = System.TimeSpan.FromSeconds(collectionTimer);
				timeLeftTxt.text = string.Format("{0:D2}:{1:D2}", ts.Minutes, ts.Seconds);
			}
			if (Static != null) Static.SetFloat("_Blending", 0f);
			if (StaticSource != null) StaticSource.volume = 0f;
			return;
		}
		if (slend == null || !slend.isActiveAndEnabled)
		{
			if (Static != null) Static.SetFloat("_Blending", 0f);
			if (StaticSource != null) StaticSource.volume = 0f;
			return;
		}
		slend.isFuckinMad = true;
		float blending = 0f;
		if (slend.player != null)
		{
			float dist = Vector3.Distance(slend.transform.position, slend.player.position);
			blending = Mathf.Clamp01(1f - dist / 50f);
		}
		if (Static != null) Static.SetFloat("_Blending", blending);
		if (StaticSource != null) StaticSource.volume = blending;
	}

	public void AddCounter()
	{
		if (!collectionStarted)
		{
			return;
		}
		pagesCollected++;
		UpdateCounterText();
		if (pagesCollected >= pagesToCollect)
		{
			if (slend != null && slend.isFuckinMad && StaticSource != null && StaticSource.volume > 0f && gc != null)
			{
				gc.unlockTask(0);
			}
			EndCollect();
		}
	}

	public void StartCollect()
	{
		TimesCollect++;
		pagesCollected = 0;
		pagesToCollect = 8;
		UpdateCounterText();
		for (int i = 0; i < pagesToCollect; i++)
		{
			if (pagePrefab == null)
			{
				continue;
			}
			GameObject obj = Instantiate(pagePrefab, transform.position, Quaternion.identity, transform);
			if (obj == null)
			{
				continue;
			}
			SlenderManPageScript page = obj.GetComponent<SlenderManPageScript>();
			if (page == null)
			{
				continue;
			}
			page.Slen = this;
			page.wanderer = FindObjectOfType<AILocationSelectorScript>();
			GameObject playerObj = GameObject.Find("Player");
			if (playerObj != null)
			{
				page.player = playerObj.transform;
			}
		}
		if (collecHud != null) collecHud.SetBool("on", true);
		collectionTimer = 120f;
		collectionStarted = true;
	}

	public void EndCollect()
	{
		if (collecHud != null) collecHud.SetBool("on", false);
		collectionStarted = false;
		if (slend != null)
		{
			slend.isFuckinMad = false;
			slend.collectionGameCoolDown = 30f;
		}
		List<GameObject> toDestroy = new List<GameObject>();
		foreach (Transform child in transform)
		{
			toDestroy.Add(child.gameObject);
		}
		for (int i = 0; i < toDestroy.Count; i++)
		{
			Destroy(toDestroy[i]);
		}
	}

	public void UpdateCounterText()
	{
		if (pagesCollectedTxt != null)
		{
			pagesCollectedTxt.text = "Pages:" + pagesCollected + "/" + pagesToCollect;
		}
	}

	public IEnumerator jumpTheScare()
	{
		if (jumpscare != null)
		{
			jumpscare.SetActive(true);
		}
		yield return new WaitForSeconds(2.65f);
		if (jumpscare != null)
		{
			jumpscare.SetActive(false);
		}
		if (slend != null && slend.ps != null)
		{
			slend.ps.hurt(1);
		}
	}

	private void OnDisable()
	{
		if (Static != null)
		{
			Static.SetFloat("_Blending", 0f);
		}
	}
}
