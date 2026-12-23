using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FunSettingScript : MonoBehaviour
{
	private Toggle funSetting;

	public string settingName;

	public bool defaultOn;

	public bool ignoreRandom;

	public Toggle requirement;

	public List<Toggle> requiredFor;

	private bool forcedByRequirement;

	private void Awake()
	{
		if (string.IsNullOrEmpty(settingName) && base.gameObject != null)
		{
			settingName = base.gameObject.name;
		}
		funSetting = GetComponent<Toggle>();
		if (!PlayerPrefs.HasKey(settingName))
		{
			if (defaultOn && funSetting != null)
			{
				funSetting.isOn = true;
				PlayerPrefs.SetInt(settingName, 1);
				PlayerPrefs.Save();
			}
		}
		else if (funSetting != null)
		{
			funSetting.isOn = PlayerPrefs.GetInt(settingName, 0) == 1;
		}
		if (requirement != null)
		{
			FunSettingScript funSettingScript = requirement.GetComponent<FunSettingScript>();
			if (funSettingScript != null && funSettingScript.requiredFor != null)
			{
				funSettingScript.requiredFor.Add(funSetting);
			}
		}
		if (funSetting != null && funSetting.onValueChanged != null)
		{
			funSetting.onValueChanged.AddListener(OnToggleValueChanged);
		}
	}

	private void OnToggleValueChanged(bool isOn)
	{
		PlayerPrefs.SetInt(settingName, isOn ? 1 : 0);
		if (!isOn)
		{
			forcedByRequirement = false;
			if (requiredFor != null)
			{
				for (int i = 0; i < requiredFor.Count; i++)
				{
					Toggle toggle = requiredFor[i];
					if (!(toggle != null))
					{
						continue;
					}
					toggle.isOn = false;
					FunSettingScript funSettingScript = toggle.GetComponent<FunSettingScript>();
					if (funSettingScript != null && funSettingScript.forcedByRequirement)
					{
						if (funSettingScript.funSetting != null)
						{
							funSettingScript.funSetting.isOn = false;
						}
						funSettingScript.forcedByRequirement = false;
					}
				}
			}
		}
		else if (requirement != null && !requirement.isOn)
		{
			requirement.isOn = true;
			forcedByRequirement = true;
		}
		PlayerPrefs.Save();
	}

	public void OnRequirementDisabled()
	{
		if (forcedByRequirement)
		{
			if (funSetting != null)
			{
				funSetting.isOn = false;
			}
			forcedByRequirement = false;
		}
	}

	private void OnDestroy()
	{
		if (funSetting != null && funSetting.onValueChanged != null)
		{
			funSetting.onValueChanged.RemoveListener(OnToggleValueChanged);
		}
	}
}
