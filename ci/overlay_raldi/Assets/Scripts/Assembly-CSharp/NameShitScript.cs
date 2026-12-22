using TMPro;
using UnityEngine;

public class NameShitScript : MonoBehaviour
{
	public TMP_Text shit;

	public string[] texts;

	private void Start()
	{
		string playerName = PlayerPrefs.GetString("Name", "");
		if (PlayerPrefs.GetInt("Played", 0) != 1)
		{
			if (shit != null)
			{
				shit.text = "Welcome to BBIG, " + playerName + "!";
			}
			PlayerPrefs.SetInt("Played", 1);
		}
		else if (texts != null && texts.Length > 0 && shit != null)
		{
			shit.text = texts[Random.Range(0, texts.Length)].Replace("{name}", playerName);
		}
		if (!string.IsNullOrEmpty(playerName))
		{
			string lower = playerName.ToLower();
			if (lower.Contains("pghlfilms") || lower.Contains("lego") || lower.Contains("pghlegofilms"))
			{
				Application.Quit();
				Debug.Log("crashed");
			}
		}
	}

	private void Update()
	{
	}
}
