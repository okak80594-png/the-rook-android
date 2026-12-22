using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FunSettingsJsonScript : MonoBehaviour
{
	[Serializable]
	public class FunSetting
	{
		public string name;

		public bool isOn;
	}

	[Serializable]
	public class FunSettingsWrapper
	{
		public List<FunSetting> settings;
	}

	public GameObject funSettings;

	public string jsonName;

	public GameObject eror;

	private void GetTogglesRecursive(Transform parent, List<Toggle> toggles)
	{
		if (parent == null)
		{
			return;
		}
		foreach (Transform child in parent)
		{
			Toggle t = child.GetComponent<Toggle>();
			if (t != null && toggles != null)
			{
				toggles.Add(t);
			}
			if (child.childCount > 0)
			{
				GetTogglesRecursive(child, toggles);
			}
		}
	}

	public void ExportJson()
	{
		StartCoroutine(ShowSaveFileDialogCoroutine());
	}

	private IEnumerator ShowSaveFileDialogCoroutine()
	{
		FunSettingsWrapper wrapper = new FunSettingsWrapper();
		wrapper.settings = new List<FunSetting>();
		List<Toggle> toggles = new List<Toggle>();
		if (funSettings != null)
		{
			GetTogglesRecursive(funSettings.transform, toggles);
		}
		foreach (Toggle toggle in toggles)
		{
			FunSetting fs = new FunSetting();
			fs.name = toggle.gameObject.name;
			fs.isOn = toggle.isOn;
			wrapper.settings.Add(fs);
		}
		try
		{
			string path = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal), string.IsNullOrEmpty(jsonName) ? "FunSettings.json" : jsonName);
			System.IO.File.WriteAllText(path, JsonUtility.ToJson(wrapper, true));
			if (eror != null)
			{
				eror.SetActive(false);
			}
		}
		catch
		{
			if (eror != null)
			{
				eror.SetActive(true);
			}
		}
		yield break;
	}

	public void ImportJson()
	{
		StartCoroutine(ShowLoadFileDialogCoroutine());
	}

	private IEnumerator ShowLoadFileDialogCoroutine()
	{
		try
		{
			string path = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal), string.IsNullOrEmpty(jsonName) ? "FunSettings.json" : jsonName);
			if (!System.IO.File.Exists(path))
			{
				if (eror != null)
				{
					eror.SetActive(true);
				}
				yield break;
			}
			FunSettingsWrapper wrapper = JsonUtility.FromJson<FunSettingsWrapper>(System.IO.File.ReadAllText(path));
			List<Toggle> toggles = new List<Toggle>();
			if (funSettings != null)
			{
				GetTogglesRecursive(funSettings.transform, toggles);
			}
			if (wrapper != null && wrapper.settings != null)
			{
				foreach (FunSetting fs in wrapper.settings)
				{
					foreach (Toggle toggle in toggles)
					{
						if (toggle.gameObject.name == fs.name)
						{
							toggle.isOn = fs.isOn;
						}
					}
				}
			}
		}
		catch
		{
			if (eror != null)
			{
				eror.SetActive(true);
			}
		}
		yield break;
	}
}
