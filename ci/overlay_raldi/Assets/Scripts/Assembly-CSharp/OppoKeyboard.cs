using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OppoKeyboard : MonoBehaviour
{
	public string bisexual;

	public Button oppoMode;

	private string target;

	public TMP_Text desc;

	public TMP_Text oppoText;

	private bool isFading;

	private void Awake()
	{
		if (PlayerPrefs.GetInt("UnlockedFaker", 0) == 1)
		{
			if (oppoMode != null) oppoMode.interactable = true;
			if (desc != null) desc.text = "Holy Shit!\nthe most shameless fucking self-insert of all time";
		}
		if (string.IsNullOrEmpty(target)) target = "oppo";
	}

	private void Update()
	{
		if (isFading) return;
		string s = Input.inputString;
		for (int i = 0; i < s.Length; i++)
		{
			if (bisexual.Length < 3)
			{
				bisexual += s[i].ToString();
				if (oppoText != null) oppoText.text = bisexual;
				if (bisexual.ToLower().StartsWith(target.ToLower()) && bisexual.Length >= target.Length)
				{
					if (PlayerPrefs.GetInt("UnlockedFaker", 0) != 1)
					{
						PlayerPrefs.SetInt("UnlockedFaker", 1);
						PlayerPrefs.Save();
					}
					if (oppoMode != null) oppoMode.interactable = true;
					if (desc != null) desc.text = "Holy Shit!\nthe most shameless fucking self-insert of all time";
					StartCoroutine(FadeOutText(1f));
				}
			}
		}
	}

	private IEnumerator FadeOutText(float duration)
	{
		isFading = true;
		yield return new WaitForSeconds(2f);
		if (oppoText != null) oppoText.text = "";
		isFading = false;
	}
}
