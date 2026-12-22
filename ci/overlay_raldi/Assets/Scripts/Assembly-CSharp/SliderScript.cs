using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SliderScript : MonoBehaviour
{
	private Slider sliderSetting;

	public string settingName;

	public TMP_Text value;

	public string valueText;

	private void Awake()
	{
		if (string.IsNullOrEmpty(settingName))
		{
			settingName = base.gameObject.name;
		}
		sliderSetting = GetComponent<Slider>();
		if (!PlayerPrefs.HasKey(settingName))
		{
			if (sliderSetting != null)
			{
				PlayerPrefs.SetFloat(settingName, sliderSetting.value);
			}
			PlayerPrefs.Save();
		}
		else if (sliderSetting != null)
		{
			sliderSetting.value = PlayerPrefs.GetFloat(settingName, sliderSetting.value);
		}
		if (sliderSetting != null && value != null)
		{
			string txt = valueText != null ? valueText : "{value}";
			value.text = txt.Replace("{value}", sliderSetting.value.ToString("0.##"));
		}
		if (sliderSetting != null)
		{
			sliderSetting.onValueChanged.AddListener(OnSliderValueChanged);
		}
	}

	private void OnSliderValueChanged(float newValue)
	{
		PlayerPrefs.SetFloat(settingName, newValue);
		if (value != null)
		{
			string txt = valueText != null ? valueText : "{value}";
			value.text = txt.Replace("{value}", newValue.ToString("0.##"));
		}
		PlayerPrefs.Save();
	}

	private void OnDestroy()
	{
		if (sliderSetting != null)
		{
			sliderSetting.onValueChanged.RemoveListener(OnSliderValueChanged);
		}
	}
}
