using TMPro;
using UnityEngine;

public class EndlessTextScript : MonoBehaviour
{
	public TMP_Text text;

	public int modeID;

	private void Start()
	{
		if (text == null)
		{
			return;
		}
		SaveLoadSystem sls = SaveLoadSystem.Get();
		if (sls == null || sls.Data == null)
		{
			return;
		}
		text.text = text.text + "\nHigh Score: " + sls.Data.EndlessHighScore + " Notebooks";
	}
}
