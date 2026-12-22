using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class YouWonScript : MonoBehaviour
{
	public RawImage rankIcon;

	public Texture[] ranks;

	public TMP_Text score;

	private AudioSource audioDevice;

	public AudioClip[] aud_Win;

	private int finalScore;

	private int finalRank;

	public GameObject goldRuler;

	public GameObject goldKnifeAndRuler;

	public GameObject goldClock;

	public Animator goldRulerAnim;

	public Animator goldKnifeAndRulerAnim;

	public Animator goldClockAnim;

	private bool completedTransition;

	public int lapDebug;

	public int scoreDebug;

	public int rankDebug;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		finalScore = PlayerPrefs.GetInt("Score", 0);
		if (ScoreManager.Instance != null && ScoreManager.Instance.scoreText != null)
		{
			int.TryParse(ScoreManager.Instance.scoreText.text, out finalScore);
		}
		if (audioDevice != null && aud_Win != null && aud_Win.Length > 0)
		{
			audioDevice.PlayOneShot(aud_Win[UnityEngine.Random.Range(0, aud_Win.Length)]);
		}
		if (goldRuler != null) goldRuler.SetActive(false);
		if (goldKnifeAndRuler != null) goldKnifeAndRuler.SetActive(false);
		if (goldClock != null) goldClock.SetActive(false);
		finalRank = 0;
		if (ranks != null && ranks.Length > 0)
		{
			float num = (ranks.Length > 1) ? Mathf.Clamp01((float)finalScore / (float)(ranks.Length * 1000)) : 0f;
			finalRank = Mathf.Clamp(Mathf.FloorToInt(num * ranks.Length), 0, ranks.Length - 1);
		}
		UpdateRankIcon(finalScore);
		StartCoroutine(LerpScore());
	}

	private IEnumerator LerpScore()
	{
		int num = 0;
		while (num < finalScore)
		{
			num += Mathf.Max(1, finalScore / 60);
			if (num > finalScore) num = finalScore;
			if (score != null) score.text = num.ToString();
			yield return new WaitForSeconds(0.02f);
		}
		if (score != null) score.text = finalScore.ToString();
		completedTransition = true;
		if (finalRank >= 3 && goldRuler != null) goldRuler.SetActive(true);
		if (finalRank >= 4 && goldKnifeAndRuler != null) goldKnifeAndRuler.SetActive(true);
		if (finalRank >= 5 && goldClock != null) goldClock.SetActive(true);
	}

	private void UpdateRankIcon(int currentScore)
	{
		if (rankIcon == null || ranks == null || ranks.Length == 0) return;
		int num = Mathf.Clamp(finalRank, 0, ranks.Length - 1);
		rankIcon.texture = ranks[num];
	}

	private void Update()
	{
	}
}
