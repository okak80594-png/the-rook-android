using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class customNightButtonController : MonoBehaviour
{
	public TMP_Text valueText;
	public TMP_Text pointText;
	public new string name;
	public Image portrait;

	private void Start()
	{
		PlayerPrefs.SetInt(name, 0);
		Set(0);
	}

	public void Add(int value)
	{
		int val = Mathf.FloorToInt(Mathf.Repeat((float)(PlayerPrefs.GetInt(name) + value), 20f));
		if (val < 0) val = 0;
		if (val > 20) val = 20;
		portraitCheck(val);
		PlayerPrefs.SetInt(name, val);
		if (valueText != null)
		{
			valueText.text = val.ToString();
		}
	}

	private void portraitCheck(int val)
	{
		if (portrait == null)
		{
			return;
		}
		Color c = portrait.color;
		c.a = val == 0 ? 0.5f : 1f;
		portrait.color = c;
	}

	public void Set(int val)
	{
		portraitCheck(val);
		PlayerPrefs.SetInt(name, val);
		if (valueText != null)
		{
			valueText.text = val.ToString();
		}
	}
}
