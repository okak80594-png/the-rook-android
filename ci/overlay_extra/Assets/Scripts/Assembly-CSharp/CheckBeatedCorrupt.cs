using UnityEngine;
using UnityEngine.UI;

// Extra corrupted-Killdare toggle, without the data.Debug hide (Secret is
// passed in this port, so it is always available).
public class CheckBeatedCorrupt : MonoBehaviour
{
	public Toggle toggle;

	private void Start()
	{
		if (!gameObject.activeSelf)
		{
			gameObject.SetActive(true);
		}
		if (toggle != null)
		{
			toggle.isOn = PlayerPrefs.GetInt("killdare") == 1;
		}
	}

	public void ChangedToggle()
	{
		if (toggle == null)
		{
			return;
		}
		if (!toggle.isOn)
		{
			PlayerPrefs.SetInt("killdare", 0);
		}
		else
		{
			PlayerPrefs.SetInt("killdare", 1);
		}
	}
}
