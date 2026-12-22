using UnityEngine;

public class Ending : MonoBehaviour
{
	private string currentMode;

	public GameObject drReflex;

	public GameObject baldi;

	private void Start()
	{
		currentMode = PlayerPrefs.GetString("ModeShit", "");
		if (currentMode == "thinkfast")
		{
			EndingForThinkFastMode();
		}
		else if (currentMode == "bsoda")
		{
			EndingForBsodaMode();
		}
		else if (currentMode == "noitems")
		{
			EndingForNoItemsMode();
		}
	}

	private void EndingForThinkFastMode()
	{
		if (drReflex != null)
		{
			drReflex.SetActive(true);
		}
		if (baldi != null)
		{
			baldi.SetActive(false);
		}
	}

	private void EndingForBsodaMode()
	{
		if (drReflex != null)
		{
			drReflex.SetActive(false);
		}
		if (baldi != null)
		{
			baldi.SetActive(true);
		}
	}

	private void EndingForNoItemsMode()
	{
		if (drReflex != null)
		{
			drReflex.SetActive(true);
		}
		if (baldi != null)
		{
			baldi.SetActive(false);
		}
	}
}
