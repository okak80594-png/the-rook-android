using TMPro;
using UnityEngine;

public class LappingMenuScript : MonoBehaviour
{
	public GameControllerScript gc;
	public TMP_Text lapButtonText;

	private void OnEnable()
	{
		if (gc == null) gc = GameControllerScript.Instance;
		if (lapButtonText != null && gc != null)
		{
			lapButtonText.text = "Lap " + (gc.Lap + 1) + "/" + (Mathf.RoundToInt(gc.MaxLap) + 1);
		}
	}

	public void NextLap()
	{
		if (gc == null) gc = GameControllerScript.Instance;
		if (gc != null) gc.IncreaseLap(true, true);
		gameObject.SetActive(false);
	}

	public void Leave()
	{
		gameObject.SetActive(false);
	}
}
