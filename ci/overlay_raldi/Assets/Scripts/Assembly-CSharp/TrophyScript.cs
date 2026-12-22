using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TrophyScript : MonoBehaviour
{
	public string mode;

	public Sprite purpleTrophy;

	public GameObject goldRuler;

	public GameObject goldKnifeAndRuler;

	public GameObject goldClock;

	public RawImage rankIcon;

	public Texture[] ranks;

	public TMP_Text score;

	private void Start()
	{
		if (PlayerPrefs.GetInt("ModeCompleted" + mode, 0) == 0)
		{
			return;
		}
		if (mode == "pizza")
		{
			if (PlayerPrefs.GetInt("BeatLap3", 0) == 1 && goldRuler != null) goldRuler.SetActive(true);
			if (PlayerPrefs.GetInt("BeatLap4", 0) == 1 && goldKnifeAndRuler != null) goldKnifeAndRuler.SetActive(true);
			if (PlayerPrefs.GetInt("BeatLap5", 0) == 1 && goldClock != null) goldClock.SetActive(true);
		}
		if (PlayerPrefs.HasKey("BestRank" + mode) && PlayerPrefs.HasKey("BestScore" + mode))
		{
			if (rankIcon != null && rankIcon.gameObject != null)
			{
				rankIcon.gameObject.SetActive(true);
			}
			int rank = PlayerPrefs.GetInt("BestRank" + mode, 0);
			if (PlayerPrefs.GetInt("GotPRank", 0) == 1 && mode == "pizza")
			{
				if (ranks != null && ranks.Length > 0 && rankIcon != null) rankIcon.texture = ranks[0];
			}
			else if (ranks != null && rankIcon != null)
			{
				if (rank > 0 && rank < ranks.Length) rankIcon.texture = ranks[rank];
				else if (ranks.Length > 0) rankIcon.texture = ranks[0];
			}
			if (score != null)
			{
				score.gameObject.SetActive(true);
				score.text = PlayerPrefs.GetInt("BestScore" + mode, 0).ToString();
			}
		}
		bool extreme = PlayerPrefs.GetInt("Extreme", 0) == 1;
		if (goldRuler != null) goldRuler.SetActive(PlayerPrefs.GetInt("ModeCompleted" + mode, 0) == 1 && !extreme);
	}
}
