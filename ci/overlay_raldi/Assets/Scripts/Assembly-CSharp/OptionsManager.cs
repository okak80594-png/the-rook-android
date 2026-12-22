using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsManager : MonoBehaviour
{
	public Slider slider;

	public Slider fov;

	public TMP_Text fovText;

	private void Start()
	{
		if (!PlayerPrefs.HasKey("OptionsSet"))
		{
			PlayerPrefs.SetInt("OptionsSet", 1);
			PlayerPrefs.Save();
			return;
		}
		if (slider != null)
		{
			slider.value = PlayerPrefs.GetFloat("MouseSensitivity", 10f);
		}
		if (fov != null)
		{
			fov.value = PlayerPrefs.GetFloat("FOV", 60f);
		}
	}

	private void Update()
	{
		if (slider != null)
		{
			PlayerPrefs.SetFloat("MouseSensitivity", slider.value);
		}
		if (fov != null)
		{
			PlayerPrefs.SetFloat("FOV", fov.value);
			if (fovText != null)
			{
				string label;
				if (fov.value < 30f) label = "What (" + fov.value.ToString("0.##") + ")";
				else if (fov.value <= 60f) label = "Normal (" + fov.value.ToString("0.##") + ")";
				else if (fov.value == 69f) label = "Nice (" + fov.value.ToString("0.##") + ")";
				else if (fov.value < 110f) label = "Wide (" + fov.value.ToString("0.##") + ")";
				else label = "Quake Pro (" + fov.value.ToString("0.##") + ")";
				fovText.text = label;
			}
		}
	}
}
