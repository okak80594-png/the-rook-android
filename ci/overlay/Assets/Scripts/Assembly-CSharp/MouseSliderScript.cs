using UnityEngine;
using UnityEngine.UI;

public class MouseSliderScript : MonoBehaviour
{
	public Slider slider;

	private void Start()
	{
		if (PlayerPrefs.GetFloat("MouseSensitivity", 0f) < 0.1f)
		{
			PlayerPrefs.SetFloat("MouseSensitivity", 1f);
		}
		if (slider != null)
		{
			slider.value = PlayerPrefs.GetFloat("MouseSensitivity", 0f);
		}
	}

	private void Update()
	{
		if (slider != null)
		{
			PlayerPrefs.SetFloat("MouseSensitivity", slider.value);
		}
	}
}
