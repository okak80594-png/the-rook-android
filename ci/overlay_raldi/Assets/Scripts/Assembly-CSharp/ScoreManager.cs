using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour
{
	public GameControllerScript gc;

	public TMP_Text scoreText;

	public TMP_Text scoreCause;

	public Texture[] ranks;

	public RawImage rankIcon;

	public bool canGetP;

	public bool canGetL;

	public int[] rankPoints;

	private int score;

	private float displayedScore;

	private Queue<Action> transitionQueue;

	private bool isTransitioning;

	public static ScoreManager Instance { get; private set; }

	private void Awake()
	{
		Instance = this;
		transitionQueue = new Queue<Action>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
	}

	private void Update()
	{
		if (scoreText != null)
		{
			displayedScore = Mathf.MoveTowards(displayedScore, score, Time.unscaledDeltaTime * 100f);
			scoreText.text = Mathf.RoundToInt(displayedScore).ToString();
		}
	}

	private void LateUpdate()
	{
		if (!isTransitioning && transitionQueue != null && transitionQueue.Count > 0)
		{
			Action action = transitionQueue.Dequeue();
			if (action != null) action();
		}
	}

	public void AddScore(int value, string cause)
	{
		score += value;
		if (scoreCause != null) scoreCause.text = cause;
		QueueScoreTransition();
	}

	private void QueueScoreTransition()
	{
		if (transitionQueue == null) transitionQueue = new Queue<Action>();
		if (!isTransitioning)
		{
			transitionQueue.Enqueue(delegate { StartCoroutine(SmoothScoreTransition()); });
			UpdateRank();
		}
	}

	private IEnumerator SmoothScoreTransition()
	{
		isTransitioning = true;
		float start = displayedScore;
		float t = 0f;
		while (t < 1f)
		{
			t += Time.unscaledDeltaTime * 2f;
			displayedScore = Mathf.Lerp(start, score, Mathf.Clamp01(t));
			yield return null;
		}
		displayedScore = score;
		isTransitioning = false;
	}

	public void UpdateRank()
	{
		if (ranks == null || ranks.Length == 0) return;
		int num = ranks.Length - 1;
		if (rankPoints != null)
		{
			for (int i = 0; i < rankPoints.Length && i < ranks.Length; i++)
			{
				if (score >= rankPoints[i])
				{
					num = i;
					break;
				}
			}
		}
		if (rankIcon != null) rankIcon.texture = ranks[Mathf.Clamp(num, 0, ranks.Length - 1)];
	}

	public void SetFinalRank(bool completed = true)
	{
		if (!completed)
		{
			canGetP = false;
			canGetL = true;
		}
		UpdateRank();
	}
}
