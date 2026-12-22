using System.Collections;
using TMPro;
using UnityEngine;

public class MathMachineScript : MonoBehaviour
{
	private BaldiScript bs;

	private BaldiScript rs;

	private GameControllerScript gc;

	[HideInInspector]
	public GameObject disabled;

	private SubtitleManager sm;

	[SerializeField]
	private int num1;

	[SerializeField]
	private int sign;

	[SerializeField]
	private int num3;

	[SerializeField]
	private int correct;

	[SerializeField]
	private AudioClip gen;

	public AudioClip pop;

	[SerializeField]
	private AudioClip err;

	[SerializeField]
	private AudioClip gen_A;

	[SerializeField]
	private AudioClip err_A;

	[SerializeField]
	private AudioSource audioSource;

	[SerializeField]
	private AudioSource baldiAudio;

	[SerializeField]
	private MeshRenderer meshRenderer;

	[SerializeField]
	private Material neutral;

	[SerializeField]
	private Material right;

	[SerializeField]
	private Material wrong;

	public bool won;

	private Transform player;

	[SerializeField]
	private TextMeshPro text1;

	[SerializeField]
	private TextMeshPro textsign;

	[SerializeField]
	private TextMeshPro text3;

	[SerializeField]
	private TextMeshPro text4;

	[SerializeField]
	private GameObject prize;

	[SerializeField]
	private GameObject bonusQuestionDisplay;

	[SerializeField]
	private GameObject[] balls;

	public bool canImpossible;

	public bool impossible;

	private float cooldown;

	public bool completedBonusQuestion;

	public bool isLastSolved;

	public GameObject plusBalls;

	private float playerAnswer;

	public GameObject popAnim;

	public void Pickup(int num, GameObject gameObject)
	{
		if (won || cooldown > 0f) return;
		playerAnswer = playerAnswer * 10f + (float)num;
		if (text4 != null) text4.text = playerAnswer.ToString();
		if (playerAnswer == (float)correct)
		{
			StartCoroutine(Win());
		}
		else if (playerAnswer > (float)correct || playerAnswer > 999f)
		{
			StartCoroutine(Lose());
		}
	}

	private void GetNewProblem()
	{
		sign = Random.Range(0, 2);
		num1 = Random.Range(1, 10);
		num3 = Random.Range(1, 10);
		if (sign == 0)
		{
			correct = num1 + num3;
		}
		else
		{
			if (num1 < num3)
			{
				int num = num1;
				num1 = num3;
				num3 = num;
			}
			correct = num1 - num3;
		}
		playerAnswer = 0f;
		if (text1 != null) text1.text = num1.ToString();
		if (textsign != null) textsign.text = (sign == 0) ? "+" : "-";
		if (text3 != null) text3.text = num3.ToString();
		if (text4 != null) text4.text = "";
		if (meshRenderer != null && neutral != null) meshRenderer.material = neutral;
	}

	private void Start()
	{
		gc = FindObjectOfType<GameControllerScript>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc != null)
		{
			bs = gc.baldiScrpt;
			rs = gc.raldi;
			player = gc.playerTransform;
		}
		if (audioSource == null) audioSource = GetComponent<AudioSource>();
		GetNewProblem();
		if (prize != null) prize.SetActive(false);
		if (popAnim != null) popAnim.SetActive(false);
	}

	private void Update()
	{
		if (cooldown > 0f) cooldown -= Time.deltaTime;
	}

	public IEnumerator Win()
	{
		won = true;
		if (meshRenderer != null && right != null) meshRenderer.material = right;
		if (audioSource != null && pop != null) audioSource.PlayOneShot(pop);
		if (audioSource != null && gen_A != null) audioSource.PlayOneShot(gen_A);
		if (popAnim != null) popAnim.SetActive(true);
		if (prize != null) prize.SetActive(true);
		if (plusBalls != null) plusBalls.SetActive(true);
		if (balls != null)
		{
			for (int i = 0; i < balls.Length; i++) if (balls[i] != null) balls[i].SetActive(false);
		}
		if (bs != null) bs.Hear(base.transform.position, 1f);
		yield return new WaitForSeconds(1f);
		if (text4 != null) text4.text = correct.ToString();
	}

	public IEnumerator Lose()
	{
		cooldown = 1.5f;
		if (meshRenderer != null && wrong != null) meshRenderer.material = wrong;
		if (audioSource != null && err != null) audioSource.PlayOneShot(err);
		if (audioSource != null && err_A != null) audioSource.PlayOneShot(err_A);
		if (baldiAudio != null) baldiAudio.Play();
		if (sm != null) sm.Add3DSubtitle("*Wrong answer!*", 1f, Color.white, base.transform);
		yield return new WaitForSeconds(1.5f);
		GetNewProblem();
	}

	private IEnumerator Pop()
	{
		yield return new WaitForSeconds(0.5f);
	}

	public void ResetMachine()
	{
		won = false;
		cooldown = 0f;
		playerAnswer = 0f;
		if (meshRenderer != null && neutral != null) meshRenderer.material = neutral;
		if (prize != null) prize.SetActive(false);
		if (popAnim != null) popAnim.SetActive(false);
		GetNewProblem();
	}

	public void Leave()
	{
		playerAnswer = 0f;
		if (text4 != null) text4.text = "";
	}
}
