using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Globalization;

public class MathGameScript : MonoBehaviour
{
	public GameControllerScript gc;

	public Vector3 playerPosition;

	public GameObject mathGame;

	public Image[] results;

	public Sprite correct;

	public Sprite incorrect;

	public TMP_InputField playerAnswer;

	public TMP_Text questionText;

	public TMP_Text questionText2;

	public TMP_Text questionText3;

	public Animator baldiFeed;

	public AudioClip[] bal_operations;

	public AudioClip bal_equals;

	public AudioClip bal_intro1;

	public AudioClip bal_intro2;

	public AudioClip bal_intro3;

	public AudioClip bal_intro4;

	public AudioClip bal_intro5;

	public AudioClip bal_screech;

	public AudioClip[] bal_numbers;

	public AudioClip[] bal_praises;

	public AudioClip[] bal_problems;

	public AudioClip[] mus_learnNew;

	public Button firstButton;

	private float endDelay;

	private int problem;

	private int audioInQueue;

	private float num1;

	private float num2;

	private float num3;

	private int sign1;

	private int sign2;

	private float solution;

	private string[] hintText;

	private string[] endlessHintText;

	private bool questionInProgress;

	private bool impossibleMode;

	private bool joystickEnabled;

	private int problemsWrong;

	private AudioClip[] audioQueue;

	public AudioSource baldiAudio;

	public bool gettingAngry;

	private SubtitleManager sm;

	public AudioSource learnMusic;

	public AudioSource otherAudioDevice;

	public AudioClip aud_correct;

	public AudioClip aud_incorrect;

	public AudioClip mus_summer;

	public AudioClip ral_summer;

	public AudioClip bal_lipsynctest;

	public bool alreadyGotAngry;

	public bool isCalculatorOpen;

	private string[] subtitles;

	private void Start()
	{
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		sm = FindObjectOfType<SubtitleManager>();
		if (baldiAudio == null) baldiAudio = GetComponent<AudioSource>();
		if (audioQueue == null) audioQueue = new AudioClip[64];
		audioInQueue = 0;
		if (hintText == null || hintText.Length < 2)
		{
			hintText = new string[2] { "I GET ANGRIER FOR EVERY PROBLEM YOU GET WRONG", "I HEAR EVERY DOOR YOU OPEN" };
		}
		if (endlessHintText == null || endlessHintText.Length < 2)
		{
			endlessHintText = new string[2] { "That's more like it...", "Keep up the good work or see me after class..." };
		}
		if (baldiAudio != null && gc != null && PlayerPrefs.GetInt("Raldi", 0) == 1 && ral_summer != null)
		{
			baldiAudio.PlayOneShot(ral_summer);
		}
		if (gc != null && gc.learnMusic != null)
		{
			learnMusic = gc.learnMusic;
		}
		if (gc != null)
		{
			gc.ActivateLearningGame();
			try
			{
				if (gc.notebooks == 1)
				{
					QueueAudio(bal_intro1);
					QueueAudio(bal_intro2);
					QueueAudio(bal_intro3);
					QueueAudio(bal_intro4);
					QueueAudio(bal_intro5);
				}
			}
			catch (System.Exception) { }
		}
		problem = 0;
		problemsWrong = 0;
		alreadyGotAngry = false;
		gettingAngry = false;
		questionInProgress = false;
		joystickEnabled = true;
		if (baldiFeed != null && baldiFeed.gameObject != null) baldiFeed.gameObject.SetActive(gc == null || !gc.spoopMode);
		if (results != null)
		{
			for (int i = 0; i < results.Length; i++)
			{
				if (results[i] != null) results[i].sprite = null;
			}
		}
		NewProblem();
		if (mus_learnNew != null && mus_learnNew.Length > 0 && learnMusic != null)
		{
			StartCoroutine(MoosicWait());
		}
	}

	private void Update()
	{
		if (questionInProgress && (Input.GetKeyDown("return") || Input.GetKeyDown("enter")))
		{
			questionInProgress = false;
			CheckAnswer();
		}
		if (baldiAudio != null && !baldiAudio.isPlaying && audioInQueue > 0 && (gc == null || !gc.spoopMode))
		{
			PlayQueue();
		}
		if (problem > 3)
		{
			if (gc != null && gc.learningActive)
			{
				endDelay -= Time.unscaledDeltaTime;
				if (endDelay <= 0f)
				{
					ExitGame();
				}
			}
		}
	}

	private void NewProblem()
	{
		if (playerAnswer != null)
		{
			playerAnswer.text = string.Empty;
			playerAnswer.ActivateInputField();
		}
		problem++;
		questionInProgress = false;
		impossibleMode = false;
		if (problem <= 3)
		{
			if (questionText2 != null) questionText2.text = string.Empty;
			if (questionText3 != null) questionText3.text = string.Empty;
			bool hard = false;
			if (gc != null)
			{
				if (gc.mode == "story" && problem == 3 && gc.notebooks > 1) hard = true;
				if (gc.mode == "endless" && problem == 3 && gc.notebooks != 2) hard = true;
			}
			if (!hard)
			{
				sign1 = Random.Range(0, 2);
				sign2 = -1;
				num1 = Mathf.RoundToInt(Random.Range(1f, 10f));
				num2 = Mathf.RoundToInt(Random.Range(1f, 10f));
				if (sign1 == 0)
				{
					solution = num1 + num2;
				}
				else
				{
					if (num2 > num1)
					{
						float tmp = num1; num1 = num2; num2 = tmp;
					}
					solution = num1 - num2;
				}
				if (questionText != null)
				{
					string formula = GenerateText(sign1, 0, num1, num2, 0f, true);
					questionText.text = "SOLVE MATH Q" + problem + ": \n \n" + formula;
				}
				QueueAudio(GetClip(bal_numbers, Mathf.Clamp(Mathf.RoundToInt(num1), 0, bal_numbers != null ? bal_numbers.Length - 1 : 0)));
				QueueAudio(GetOpClip(sign1));
				QueueAudio(GetClip(bal_numbers, Mathf.Clamp(Mathf.RoundToInt(num2), 0, bal_numbers != null ? bal_numbers.Length - 1 : 0)));
				QueueAudio(bal_equals);
			}
			else
			{
				impossibleMode = true;
				sign1 = Random.Range(0, 4);
				sign2 = Random.Range(0, 4);
				num1 = Random.Range(1f, 99f);
				num2 = Random.Range(1f, 99f);
				num3 = Random.Range(1f, 99f);
				if (sign1 == 3 || sign2 == 3)
				{
					num2 = Mathf.Max(1f, Mathf.Round(num2));
					num3 = Mathf.Max(1f, Mathf.Round(num3));
					if (sign1 == 3) num1 = num2 * Mathf.Round(Random.Range(1f, 10f));
					if (sign2 == 3) num2 = num3 * Mathf.Round(Random.Range(1f, 10f));
				}
				solution = CalculateWithoutParentheses(sign1, sign2, num1, num2, num3);
				bool innerFirst = Random.Range(0, 2) == 0;
				if (questionText != null)
				{
					questionText.text = "SOLVE MATH Q" + problem + ": \n \n" + GenerateTextWithParentheses(sign1, sign2, num1, num2, num3, innerFirst, true);
				}
				QueueAudio(bal_operations != null && bal_operations.Length > 0 ? bal_operations[Mathf.Clamp(sign1, 0, bal_operations.Length - 1)] : null);
				QueueAudio(bal_problems != null && bal_problems.Length > 0 ? bal_problems[Mathf.Clamp(problem - 1, 0, bal_problems.Length - 1)] : null);
				QueueAudio(bal_equals);
			}
			questionInProgress = true;
			if (firstButton != null) firstButton.Select();
			return;
		}
		endDelay = 5f;
		questionInProgress = false;
		if (gc == null) return;
		if (!gc.spoopMode)
		{
			if (questionText != null) questionText.text = "WOW! YOU EXIST!";
		}
		else if (gc.mode == "endless" && problemsWrong <= 0)
		{
			int idx = Random.Range(0, endlessHintText.Length);
			if (questionText != null) questionText.text = endlessHintText[idx];
		}
		else if (gc.mode == "story" && problemsWrong >= 3)
		{
			if (questionText != null) questionText.text = "I HEAR MATH THAT BAD";
			if (questionText2 != null) questionText2.text = string.Empty;
			if (questionText3 != null) questionText3.text = string.Empty;
			gc.failedNotebooks++;
			gc.Hear(playerPosition, 7f);
		}
		else
		{
			int idx = Random.Range(0, hintText.Length);
			if (questionText != null) questionText.text = hintText[idx];
			if (questionText2 != null) questionText2.text = string.Empty;
			if (questionText3 != null) questionText3.text = string.Empty;
		}
	}

	private void LateUpdate()
	{
		if (isCalculatorOpen && playerAnswer != null && playerAnswer.text != null && playerAnswer.text.Length > 16)
		{
			playerAnswer.text = playerAnswer.text.Substring(0, 16);
		}
	}

	public void OKButton()
	{
		if (questionInProgress)
		{
			questionInProgress = false;
			CheckAnswer();
		}
	}

	public void CheckAnswer()
	{
		if (problem > 3 || playerAnswer == null) return;
		string answer = (playerAnswer.text == null) ? string.Empty : playerAnswer.text.Trim();
		if (answer == "31718")
		{
			StopAllCoroutines();
			StartCoroutine(CheatText("THIS IS WHERE IT ALL BEGAN"));
			return;
		}
		if (answer == "53045009")
		{
			StartCoroutine(CheatText("USE THESE TO STICK TO THE CEILING!"));
			if (gc != null) gc.Fliparoo();
			return;
		}
		float parsed = 0f;
		bool numeric = float.TryParse(answer, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed);
		bool correctAnswer = !impossibleMode && (answer == solution.ToString() || (numeric && Mathf.Abs(parsed - solution) < 0.01f));
		if (correctAnswer)
		{
			if (results != null && problem - 1 >= 0 && problem - 1 < results.Length && results[problem - 1] != null)
			{
				results[problem - 1].sprite = correct;
			}
			if (baldiAudio != null) baldiAudio.Stop();
			ClearAudioQueue();
			if (sm != null) sm.RemoveSubtitle("*Math problem*");
			if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(50, "Solved a math problem");
			if (bal_praises != null && bal_praises.Length > 0)
			{
				QueueAudio(bal_praises[Random.Range(0, bal_praises.Length)]);
			}
			if (aud_correct != null)
			{
				if (otherAudioDevice != null) otherAudioDevice.PlayOneShot(aud_correct);
				else if (baldiAudio != null) baldiAudio.PlayOneShot(aud_correct);
			}
			NewProblem();
			return;
		}
		problemsWrong++;
		if (results != null && problem - 1 >= 0 && problem - 1 < results.Length && results[problem - 1] != null)
		{
			results[problem - 1].sprite = incorrect;
		}
		gettingAngry = true;
		if (baldiFeed != null && (gc == null || !gc.spoopMode))
		{
			baldiFeed.SetTrigger("angry");
		}
		if (gc != null)
		{
			if (!gc.spoopMode) gc.ActivateSpoopMode();
			if (gc.mode == "story")
			{
				if (problem == 3) gc.GetAngry(1f);
				else gc.GetTempAngry(0.25f);
			}
			else
			{
				gc.GetAngry(1f);
			}
		}
		alreadyGotAngry = true;
		if (aud_incorrect != null && otherAudioDevice != null) otherAudioDevice.PlayOneShot(aud_incorrect);
		if (baldiAudio != null) baldiAudio.Stop();
		ClearAudioQueue();
		if (bal_screech != null) QueueAudio(bal_screech);
		if (sm != null) sm.RemoveSubtitle("*Math problem*");
		if (ScoreManager.Instance != null && problemsWrong >= 1)
		{
			// score is only added for correct answers
		}
		NewProblem();
	}

	private void QueueAudio(AudioClip sound)
	{
		if (sound == null) return;
		if (audioQueue == null || audioQueue.Length == 0) audioQueue = new AudioClip[64];
		if (audioInQueue >= audioQueue.Length)
		{
			AudioClip[] bigger = new AudioClip[audioQueue.Length * 2];
			for (int i = 0; i < audioQueue.Length; i++) bigger[i] = audioQueue[i];
			audioQueue = bigger;
		}
		audioQueue[audioInQueue] = sound;
		audioInQueue++;
	}

	private void PlayQueue()
	{
		if (audioInQueue <= 0 || baldiAudio == null) return;
		AudioClip clip = audioQueue[0];
		audioQueue[0] = null;
		UnqueueAudio();
		if (clip == null) return;
		baldiAudio.clip = clip;
		baldiAudio.Play();
	}

	private void UnqueueAudio()
	{
		if (audioInQueue <= 0) return;
		for (int i = 1; i < audioInQueue; i++)
		{
			audioQueue[i - 1] = audioQueue[i];
		}
		audioInQueue--;
		if (audioInQueue < 0) audioInQueue = 0;
		audioQueue[audioInQueue] = null;
	}

	private void ClearAudioQueue()
	{
		audioInQueue = 0;
		if (audioQueue != null)
		{
			for (int i = 0; i < audioQueue.Length; i++) audioQueue[i] = null;
		}
	}

	private void ExitGame()
	{
		if (gc == null) return;
		if (problemsWrong <= 0 && gc.mode == "endless")
		{
			gc.GetAngry(-1f);
		}
		gc.DeactivateLearningGame(base.gameObject);
	}

	public void ButtonPress(int value)
	{
		if (playerAnswer == null) return;
		string t = playerAnswer.text == null ? string.Empty : playerAnswer.text;
		if (value >= 0 && value <= 9)
		{
			t += value;
		}
		else if (value == -1)
		{
			if (t.StartsWith("-")) t = t.Substring(1);
			else t = "-" + t;
		}
		else
		{
			t = string.Empty;
		}
		playerAnswer.text = t;
		playerAnswer.ActivateInputField();
		if (questionInProgress && value == -2) CheckAnswer();
	}

	private IEnumerator CheatText(string text)
	{
		while (true)
		{
			if (questionText != null) questionText.text = text;
			if (questionText2 != null) questionText2.text = string.Empty;
			if (questionText3 != null) questionText3.text = string.Empty;
			yield return new WaitForEndOfFrame();
		}
	}

	private float CalculateWithoutParentheses(int sign1, int sign2, float num1, float num2, float num3)
	{
		if (sign2 >= 2)
		{
			float t = ApplyOp(sign2, num2, num3);
			return ApplyOp(sign1, num1, t);
		}
		float left = ApplyOp(sign1, num1, num2);
		return ApplyOp(sign2, left, num3);
	}

	private float CalculateWithParentheses(int sign1, int sign2, float num1, float num2, float num3, bool innerFirst)
	{
		if (innerFirst)
		{
			return ApplyOp(sign1, num1, ApplyOp(sign2, num2, num3));
		}
		return ApplyOp(sign2, ApplyOp(sign1, num1, num2), num3);
	}

	private string GenerateText(int sign1, int sign2, float num1, float num2, float num3, bool includeEquals = true)
	{
		string[] ops = new string[4] { "+", "-", "×", "÷" };
		string s = Fmt(num1) + ops[Mathf.Clamp(sign1, 0, 3)] + Fmt(num2);
		if (sign2 >= 0)
		{
			s += ops[Mathf.Clamp(sign2, 0, 3)] + Fmt(num3);
		}
		if (includeEquals) s += "=";
		return s;
	}

	private string GenerateTextWithParentheses(int sign1, int sign2, float num1, float num2, float num3, bool innerFirst, bool includeEquals = true)
	{
		string[] ops = new string[4] { "+", "-", "×", "÷" };
		string o1 = ops[Mathf.Clamp(sign1, 0, 3)];
		string o2 = ops[Mathf.Clamp(sign2, 0, 3)];
		string s;
		if (innerFirst)
		{
			s = Fmt(num1) + o1 + "(" + Fmt(num2) + o2 + Fmt(num3) + ")";
		}
		else
		{
			s = "(" + Fmt(num1) + o1 + Fmt(num2) + ")" + o2 + Fmt(num3);
		}
		if (includeEquals) s += "=";
		return s;
	}

	private IEnumerator Moosic()
	{
		int last = -1;
		while (gc != null && gc.learningActive && !gc.spoopMode)
		{
			if (learnMusic != null && !learnMusic.isPlaying && mus_learnNew != null && mus_learnNew.Length > 0)
			{
				int idx = Random.Range(0, mus_learnNew.Length);
				if (mus_learnNew.Length > 1 && idx == last) idx = (idx + 1) % mus_learnNew.Length;
				last = idx;
				learnMusic.clip = mus_learnNew[idx];
				learnMusic.loop = true;
				learnMusic.Play();
			}
			yield return new WaitForSeconds(0.5f);
		}
	}

	private IEnumerator MoosicWait()
	{
		yield return new WaitForSeconds(0.25f);
		yield return StartCoroutine(Moosic());
	}
	private AudioClip GetClip(AudioClip[] arr, int idx)
	{
		if (arr == null || arr.Length == 0) return null;
		return arr[Mathf.Clamp(idx, 0, arr.Length - 1)];
	}

	private AudioClip GetOpClip(int sign)
	{
		if (bal_operations == null || bal_operations.Length == 0) return null;
		return bal_operations[Mathf.Clamp(sign, 0, bal_operations.Length - 1)];
	}

	private float ApplyOp(int sign, float a, float b)
	{
		if (sign == 1) return a - b;
		if (sign == 2) return a * b;
		if (sign == 3) return Mathf.Abs(b) < 0.0001f ? 0f : a / b;
		return a + b;
	}

	private string Fmt(float v)
	{
		if (Mathf.Abs(v - Mathf.Round(v)) < 0.001f) return Mathf.RoundToInt(v).ToString();
		return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
	}

}
