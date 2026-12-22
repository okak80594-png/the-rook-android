using TMPro;
using UnityEngine;

public class ChallengeTextScript : MonoBehaviour
{
	public MrBeastScript mrBeast;

	private TMP_Text text;

	private void Start()
	{
		text = GetComponent<TMP_Text>();
	}

	private void Update()
	{
		if (text == null)
		{
			return;
		}
		if (mrBeast != null && mrBeast.challengeTime > 0f && mrBeast.doingChallenge)
		{
			text.text = "Last to leave this circle wins a free item!\n" + Mathf.CeilToInt(mrBeast.challengeTime) + " seconds remain!";
		}
		else
		{
			text.text = "";
		}
	}
}
