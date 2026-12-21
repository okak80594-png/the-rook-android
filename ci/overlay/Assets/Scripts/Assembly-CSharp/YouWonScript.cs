using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class YouWonScript : MonoBehaviour
{
	[Serializable]
	public class rankBoard
	{
		public Transform board;
		public TMP_Text rank;
	}

	public int parTime;
	public int WorstTime;
	private AudioSource audioSource;
	public AudioSource MusicSource;
	public AudioClip txtSound;
	public AudioClip snd_showRank;
	public AudioClip mus_victory;
	public AudioClip mus_results;
	public AudioClip mus_WRank;
	public TextMeshProUGUI theText;
	public Animator student;
	public Animator WRankScreen;
	private Transform holder;
	private bool readyToQuit;
	public RectTransform TitleTop;
	public RectTransform TitleBottom;
	public GameObject TitleScrolls;
	private Transform blackBar1;
	private Transform blackBar2;
	private Transform studentShadow;
	private RectTransform spotlight;
	private AudioClip spotlightSFX;
	private Vector3 spotlightTargetPos;
	private TMP_Text clickToContinue;
	public bool WRANK;
	private int curRank;
	public RectTransform sign;
	public Image signRank;
	public Sprite[] signRankSprites;
	public rankBoard[] boards;
	private int currentLaps;
	private float currentTime;
	private int currentDamage;
	private int[] rank;
	private string[] RanksIg;

	private void Start()
	{
		audioSource = GetComponent<AudioSource>();
		if (MusicSource == null) MusicSource = audioSource;
		RanksIg = new string[] { "F", "D", "C", "B", "A", "S", "S+" };
		if (theText != null) theText.text = "";
		if (clickToContinue != null) clickToContinue.gameObject.SetActive(false);
		curRank = 0;
		WRANK = false;
		currentTime = 0f;
		currentLaps = 0;
		currentDamage = 0;
		if (MusicSource != null && mus_results != null)
		{
			MusicSource.clip = mus_results;
			MusicSource.loop = true;
			MusicSource.Play();
		}
		StartCoroutine(Anim());
	}

	private IEnumerator DoTheThingDiscord()
	{
		yield break;
	}

	private void Update()
	{
		UpdateSpotlightPos();
		if (readyToQuit && (Input.GetMouseButtonDown(0) || Input.anyKeyDown || Input.touchCount > 0))
		{
			readyToQuit = false;
			StartCoroutine(ExitToMainMenu());
		}
	}

	private void UpdateSpotlightPos()
	{
		if (spotlight != null)
		{
			spotlight.position = Vector3.Lerp(spotlight.position, spotlightTargetPos, Time.deltaTime * 4f);
		}
	}

	private IEnumerator ExitToMainMenu()
	{
		yield return new WaitForSeconds(0.2f);
		SceneManager.LoadScene("MainMenu");
	}

	private IEnumerator Anim()
	{
		yield return new WaitForSeconds(1f);
		if (holder != null) holder.gameObject.SetActive(true);
		yield return txtStuff("DALDI'S HOUSE");
		yield return txtStuff("CONGRATULATIONS!");
		yield return StatsReveal();
		yield return WRANKAnim();
		if (clickToContinue != null)
		{
			clickToContinue.gameObject.SetActive(true);
		}
		readyToQuit = true;
	}

	private IEnumerator txtStuff(string line)
	{
		if (theText == null) yield break;
		theText.text = "";
		for (int i = 0; i < line.Length; i++)
		{
			theText.text += line[i];
			if (txtSound != null && audioSource != null && i % 2 == 0)
			{
				audioSource.PlayOneShot(txtSound);
			}
			yield return new WaitForSeconds(0.04f);
		}
		yield return new WaitForSeconds(0.5f);
	}

	private IEnumerator StatsReveal()
	{
		rank = RateVars(currentTime, currentLaps, currentDamage);
		if (boards != null)
		{
			for (int i = 0; i < boards.Length; i++)
			{
				if (boards[i] == null) continue;
				string r = (rank != null && i < rank.Length) ? RanksIg[Mathf.Clamp(rank[i], 0, RanksIg.Length - 1)] : "F";
				yield return RotateBoard(boards[i], r);
			}
		}
		yield return new WaitForSeconds(1f);
	}

	public int[] RateVars(float time, int takes, int damage)
	{
		int[] result = new int[3];
		int t = 3;
		if (parTime > 0)
		{
			if (time <= parTime) t = 6;
			else if (time <= parTime * 1.5f) t = 5;
			else if (time <= parTime * 2f) t = 4;
			else if (WorstTime > 0 && time >= WorstTime) t = 0;
			else t = 2;
		}
		if (takes > 5) t = Mathf.Max(0, t - 2);
		else if (takes > 2) t = Mathf.Max(0, t - 1);
		result[0] = t;
		result[1] = Mathf.Clamp(6 - takes / 2, 0, 6);
		result[2] = Mathf.Clamp(6 - damage / 2, 0, 6);
		return result;
	}

	private IEnumerator RotateBoard(rankBoard board, string r)
	{
		if (board == null) yield break;
		float t = 0f;
		while (t < 1f && board.board != null)
		{
			t += Time.deltaTime * 2f;
			board.board.localRotation = Quaternion.Euler(0f, 180f * Mathf.Clamp01(t), 0f);
			yield return null;
		}
		if (board.rank != null) board.rank.text = r;
		if (board.board != null) board.board.localRotation = Quaternion.Euler(0f, 360f, 0f);
		if (snd_showRank != null && audioSource != null) audioSource.PlayOneShot(snd_showRank);
		yield return new WaitForSeconds(0.3f);
	}

	private IEnumerator WRANKAnim()
	{
		if (sign != null)
		{
			if (signRank != null && signRankSprites != null && signRankSprites.Length > 0)
			{
				signRank.sprite = signRankSprites[Mathf.Clamp(curRank, 0, signRankSprites.Length - 1)];
			}
			sign.gameObject.SetActive(true);
		}
		if (WRankScreen != null) WRankScreen.SetTrigger("Show");
		if (MusicSource != null && mus_WRank != null)
		{
			MusicSource.clip = mus_WRank;
			MusicSource.Play();
		}
		yield return new WaitForSeconds(2f);
	}
}
