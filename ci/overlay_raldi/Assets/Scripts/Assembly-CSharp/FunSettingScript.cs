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
		if (string.IsNullOrEmpty(settingName))
		{
			settingName = base.gameObject.name;
		}
		funSetting = GetComponent<Toggle>();
		if (!PlayerPrefs.HasKey(settingName))
		{
			if (defaultOn && funSetting != null)
			{
				funSetting.isOn = true;
			}
			PlayerPrefs.SetInt(settingName, defaultOn ? 1 : 0);
			PlayerPrefs.Save();
		}
		else if (funSetting != null)
		{
			funSetting.isOn = PlayerPrefs.GetInt(settingName, 0) == 1;
		}
		if (requirement != null && requiredFor != null)
		{
			requiredFor.Add(funSetting);
		}
		if (funSetting != null)
		{
			funSetting.onValueChanged.AddListener(OnToggleValueChanged);
		}
	}

	private void OnToggleValueChanged(bool isOn)
	{
		PlayerPrefs.SetInt(settingName, isOn ? 1 : 0);
		if (!forcedByRequirement)
		{
			if (requiredFor != null)
			{
				for (int i = 0; i < requiredFor.Count; i++)
				{
					Toggle t = requiredFor[i];
					if (t == null) continue;
					FunSettingScript other = t.GetComponent<FunSettingScript>();
					if (isOn && other != null && !other.forcedByRequirement)
					{
						other.funSetting.isOn = true;
					}
				}
			}
			if (requirement != null && !requirement.isOn)
			{
				forcedByRequirement = true;
				requirement.isOn = true;
			}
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
		if (funSetting != null)
		{
			funSetting.onValueChanged.RemoveListener(OnToggleValueChanged);
		}
	}
}
