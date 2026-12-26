using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PTscoredisplayScript : MonoBehaviour
{
	public TextMeshProUGUI scoretext;
	public TextMeshProUGUI scoretextbg;
	public Image RankEmblem;
	public GameControllerScript gc;
	public Sprite[] emblems = new Sprite[6];

	private void Awake()
	{
		EnsureScale();
	}

	private void OnEnable()
	{
		EnsureScale();
	}

	private void Start()
	{
		EnsureScale();
		if (gc == null) gc = CrackHouseFastFind.CachedGameController();
		if (gc == null) gc = Object.FindObjectOfType<GameControllerScript>();
	}

	private void EnsureScale()
	{
		Vector3 ls = transform.localScale;
		if (ls.x != 1f || ls.y != 1f || ls.z != 1f)
		{
			transform.localScale = Vector3.one;
		}
	}

	private void Update()
	{
		// Scene had HardModeScore RectTransform scale (0,0,0), which made the
		// whole Hard score/rank HUD invisible. Repair at runtime as well.
		EnsureScale();
		if (gc == null) gc = CrackHouseFastFind.CachedGameController();
		if (gc == null) return;
		if (RankEmblem != null && emblems != null && emblems.Length > 0)
		{
			int idx = Mathf.Clamp(gc.rank, 0, emblems.Length - 1);
			Sprite s = emblems[idx];
			if (s != null && RankEmblem.sprite != s) RankEmblem.sprite = s;
		}
		string scoreText = gc.score.ToString();
		if (scoretext != null && scoretext.text != scoreText) scoretext.text = scoreText;
		if (scoretextbg != null && scoretextbg.text != scoreText) scoretextbg.text = scoreText;
	}
}
