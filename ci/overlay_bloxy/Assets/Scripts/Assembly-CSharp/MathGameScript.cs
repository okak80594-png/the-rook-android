using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MathGameScript : MonoBehaviour
{
	public GameControllerScript gc;
	public BaldiScript baldiScript;
	public Vector3 playerPosition;
	public GameObject mathGame;
	public RawImage[] results;
	public Texture correct;
	public Texture incorrect;
	public TMP_InputField playerAnswer;
	public TMP_Text questionText;
	public TMP_Text questionText2;
	public TMP_Text questionText3;
	public Animator baldiFeed;
	public Transform baldiFeedTransform;
	public AudioClip bal_plus;
	public AudioClip bal_minus;
	public AudioClip bal_times;
	public AudioClip bal_divided;
	public AudioClip bal_equals;
	public AudioClip bal_howto;
	public AudioClip bal_intro;
	public AudioClip bal_screech;
	public AudioClip[] bal_numbers;
	public AudioClip[] bal_praises;
	public AudioClip[] bal_problems;
	public Button firstButton;

	private float endDelay;
	private int problem;
	private int audioInQueue;
	private float num1;
	private float num2;
	private float num3;
	private int sign;
	private float solution;
	private string[] hintText;
	private string[] endlessHintText;
	private bool questionInProgress;
	private bool impossibleMode;
	private bool joystickEnabled;
	private int problemsWrong;
	private AudioClip[] audioQueue;
	public AudioSource baldiAudio;

	private const int TotalProblems = 3;
	private bool finishing;
	private bool lockedInput;
	private GUIStyle keyStyle;
	private GUIStyle ansStyle;

	private void Start()
	{
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (mathGame == null) mathGame = gameObject;
		if (baldiScript == null && gc != null) baldiScript = gc.baldiScrpt;
		foreach (Button b in GetComponentsInChildren<Button>(true))
		{
			if (b != null) b.interactable = false;
		}
		if (playerAnswer != null)
		{
			playerAnswer.interactable = false;
			playerAnswer.text = "";
		}
		if (results != null)
		{
			foreach (RawImage r in results)
			{
				if (r != null) r.enabled = false;
			}
		}
		if (baldiAudio == null) baldiAudio = GetComponent<AudioSource>();
		problem = 0;
		problemsWrong = 0;
		finishing = false;
		lockedInput = false;
		PlaySound(bal_intro);
		NewProblem();
	}

	private void PlaySound(AudioClip clip, float volume = 1f)
	{
		if (clip == null) return;
		if (baldiAudio != null) baldiAudio.PlayOneShot(clip, volume);
		else AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : Vector3.zero, volume);
	}

	private void NewProblem()
	{
		questionInProgress = false;
		if (playerAnswer != null) playerAnswer.text = "";
		if (results != null)
		{
			foreach (RawImage r in results)
			{
				if (r != null) r.enabled = false;
			}
		}
		int a, b;
		int level = problem;
		sign = Random.Range(0, level == 0 ? 2 : 3);
		if (sign == 0)
		{
			a = Random.Range(2, 10 + level * 8 + (int)(gc != null ? gc.Lap * 4 : 0));
			b = Random.Range(2, 10 + level * 8 + (int)(gc != null ? gc.Lap * 4 : 0));
			num1 = a;
			num2 = b;
			solution = a + b;
			if (questionText != null) questionText.text = a + " + " + b + " = ?";
			PlaySound(bal_plus);
		}
		else if (sign == 1)
		{
			a = Random.Range(8, 16 + level * 8 + (int)(gc != null ? gc.Lap * 4 : 0));
			b = Random.Range(1, a - 1);
			num1 = a;
			num2 = b;
			solution = a - b;
			if (questionText != null) questionText.text = a + " - " + b + " = ?";
			PlaySound(bal_minus);
		}
		else
		{
			a = Random.Range(2, 6 + level * 4 + (int)(gc != null ? gc.Lap * 2 : 0));
			b = Random.Range(2, 7 + level * 3 + (int)(gc != null ? gc.Lap * 2 : 0));
			num1 = a;
			num2 = b;
			solution = a * b;
			if (questionText != null) questionText.text = a + " x " + b + " = ?";
			PlaySound(bal_times);
		}
		if (questionText2 != null) questionText2.text = "Question " + (problem + 1) + "/" + TotalProblems;
		if (questionText3 != null) questionText3.text = "";
		questionInProgress = true;
	}

	private void Update()
	{
		if (!questionInProgress || finishing || lockedInput) return;
		for (int i = 0; i < Input.touchCount; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				Vector2 gp = new Vector2(t.position.x, Screen.height - t.position.y);
				int key = KeyAt(gp);
				if (key >= 0)
				{
					TriggerKey(key);
					break;
				}
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			Vector2 gp = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
			int key = KeyAt(gp);
			if (key >= 0) TriggerKey(key);
		}
		if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) OKButton();
		for (int i = 0; i < Input.inputString.Length; i++)
		{
			char c = Input.inputString[i];
			if (c >= '0' && c <= '9') ButtonPress(c - '0');
			else if (c == '-') ButtonPress(-1);
			else if (c == '\b') ButtonPress(10);
		}
	}

	private void TriggerKey(int key)
	{
		if (key == 12) OKButton();
		else if (key == 9) ButtonPress(10);
		else if (key == 11) ButtonPress(-1);
		else if (key == 10) ButtonPress(0);
		else ButtonPress(key + 1);
	}

	private Rect AnswerRect()
	{
		float w = Mathf.Min(Screen.width * 0.34f, 460f);
		return new Rect(Screen.width * 0.02f, Screen.height * 0.16f, w, Screen.height * 0.12f);
	}

	private Rect KeyRect(int index)
	{
		float w = Mathf.Min(Screen.width * 0.34f, 460f);
		float gap = Mathf.Max(4f, w * 0.02f);
		float cw = (w - gap * 3f) / 4f;
		float ch = Mathf.Max(40f, Screen.height * 0.105f);
		float x0 = Screen.width * 0.02f;
		float y0 = Screen.height * 0.31f;
		int col = index % 4;
		int row = index / 4;
		return new Rect(x0 + col * (cw + gap), y0 + row * (ch + gap), cw, ch);
	}

	private int KeyAt(Vector2 guiPos)
	{
		if (new Rect(0f, 0f, Screen.width * 0.42f, Screen.height).Contains(guiPos) == false) return -1;
		for (int i = 0; i < 13; i++)
		{
			if (KeyRect(i).Contains(guiPos)) return i;
		}
		return -1;
	}

	private void OnGUI()
	{
		if (!questionInProgress && !finishing) return;
		if (keyStyle == null)
		{
			keyStyle = new GUIStyle(GUI.skin.box);
			keyStyle.alignment = TextAnchor.MiddleCenter;
			keyStyle.fontStyle = FontStyle.Bold;
			keyStyle.normal.textColor = Color.white;
			ansStyle = new GUIStyle(GUI.skin.box);
			ansStyle.alignment = TextAnchor.MiddleCenter;
			ansStyle.fontStyle = FontStyle.Bold;
			ansStyle.normal.textColor = Color.black;
		}
		keyStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(Screen.height * 0.048f));
		ansStyle.fontSize = Mathf.Max(20, Mathf.RoundToInt(Screen.height * 0.06f));
		Color prev = GUI.color;
		Rect ans = AnswerRect();
		GUI.color = new Color(1f, 1f, 1f, 0.96f);
		GUI.DrawTexture(ans, Texture2D.whiteTexture);
		GUI.color = Color.black;
		string txt = playerAnswer != null ? playerAnswer.text : "";
		if (string.IsNullOrEmpty(txt)) txt = "_";
		GUI.Label(ans, txt, ansStyle);
		string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "-", "OK" };
		for (int i = 0; i < 13; i++)
		{
			Rect r = KeyRect(i);
			GUI.color = i == 12 ? new Color(0.2f, 0.7f, 0.25f, 0.92f) : new Color(0.12f, 0.12f, 0.16f, 0.92f);
			GUI.DrawTexture(r, Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUI.Label(r, labels[i], keyStyle);
		}
		GUI.color = prev;
	}

	private IEnumerator AdvanceRoutine(bool wasCorrect)
	{
		lockedInput = true;
		yield return new WaitForSecondsRealtime(0.85f);
		lockedInput = false;
		if (finishing) yield break;
		problem++;
		if (problem >= TotalProblems)
		{
			ExitGame();
		}
		else
		{
			NewProblem();
		}
	}

	public void OKButton()
	{
		if (!questionInProgress || finishing || lockedInput) return;
		CheckAnswer();
	}

	public void CheckAnswer()
	{
		if (!questionInProgress) return;
		string raw = playerAnswer != null ? playerAnswer.text : "";
		float ans;
		bool parsed = float.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out ans);
		bool ok = parsed && Mathf.Abs(ans - solution) < 0.001f;
		questionInProgress = false;
		PlaySound(bal_equals);
		if (results != null && results.Length > 0 && results[0] != null)
		{
			results[0].texture = ok ? correct : incorrect;
			results[0].enabled = true;
		}
		if (ok)
		{
			if (bal_praises != null && bal_praises.Length > 0)
			{
				PlaySound(bal_praises[Random.Range(0, bal_praises.Length)]);
			}
		}
		else
		{
			problemsWrong++;
			if (bal_screech != null) PlaySound(bal_screech);
			if (gc != null) gc.GetAngry(1f);
			if (baldiScript != null) baldiScript.GetAngry(1f);
		}
		StartCoroutine(AdvanceRoutine(ok));
	}

	private void QueueAudio(AudioClip sound)
	{
		PlaySound(sound);
	}

	private void PlayQueue()
	{
	}

	private void UnqueueAudio()
	{
	}

	private void ClearAudioQueue()
	{
	}

	private void ExitGame()
	{
		if (finishing) return;
		finishing = true;
		questionInProgress = false;
		Time.timeScale = 1f;
		if (gc != null)
		{
			gc.DeactivateLearningGame(mathGame != null ? mathGame : gameObject);
		}
		else
		{
			Destroy(mathGame != null ? mathGame : gameObject);
		}
	}

	public void ButtonPress(int value)
	{
		if (playerAnswer == null || !questionInProgress) return;
		string cur = playerAnswer.text ?? "";
		if (value == 10)
		{
			cur = "";
		}
		else if (value == -1)
		{
			if (cur.Length < 8 && !cur.StartsWith("-")) cur = "-" + cur;
		}
		else if (value >= 0 && value <= 9)
		{
			if (cur.Length < 8) cur += value.ToString();
			if (bal_numbers != null && value < bal_numbers.Length)
			{
				PlaySound(bal_numbers[value], 0.7f);
			}
		}
		playerAnswer.text = cur;
	}

	private IEnumerator CheatText(string text)
	{
		if (playerAnswer != null) playerAnswer.text = text;
		yield break;
	}
}
