using UnityEngine;
using UnityEngine.UI;

public class AntiCheat : MonoBehaviour
{
	public string cheaterPref = "Cheater";

	public GameObject reverseParent;

	private Toggle[] allToggles;

	private Toggle[] reverseToggles;

	private void Awake()
	{
		allToggles = FindObjectsOfType<Toggle>();
		if (reverseParent != null)
		{
			reverseToggles = reverseParent.GetComponentsInChildren<Toggle>(true);
		}
		else
		{
			reverseToggles = new Toggle[0];
		}
	}

	private void Update()
	{
		CheckFunSettings();
	}

	private void CheckFunSettings()
	{
		if (allToggles == null)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < allToggles.Length; i++)
		{
			if (allToggles[i] == null)
			{
				continue;
			}
			bool isOn = allToggles[i].isOn;
			if (reverseToggles != null && System.Array.IndexOf(reverseToggles, allToggles[i]) >= 0)
			{
				isOn = !isOn;
			}
			if (isOn)
			{
				flag = true;
				break;
			}
		}
		PlayerPrefs.SetInt(cheaterPref, flag ? 1 : 0);
	}
}
