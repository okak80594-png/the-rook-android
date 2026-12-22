using TMPro;
using UnityEngine;

public class DisplayPlayerPrefs : MonoBehaviour
{
	public TextMeshProUGUI textDisplay;

	private void Start()
	{
		DisplayAllPlayerPrefs();
	}

	private void DisplayAllPlayerPrefs()
	{
		string text = "";
		string[] array = PlayerPrefs.GetString("PlayerPrefsKeys", "").Split(';');
		for (int i = 0; i < array.Length; i++)
		{
			if (!string.IsNullOrEmpty(array[i]) && PlayerPrefs.HasKey(array[i]))
			{
				text = text + array[i] + ": " + PlayerPrefs.GetString(array[i], "") + "\n";
			}
		}
		if (textDisplay != null)
		{
			textDisplay.text = text;
		}
	}
}
