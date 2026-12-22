using UnityEngine;
using UnityEngine.UI;

public class AllFunSettingsScript : MonoBehaviour
{
	private Toggle[] funSettings;

	private void Start()
	{
		funSettings = GetComponentsInChildren<Toggle>(true);
	}

	private void ApplyAll(bool on)
	{
		if (funSettings == null)
		{
			return;
		}
		for (int i = 0; i < funSettings.Length; i++)
		{
			if (funSettings[i] != null)
			{
				funSettings[i].isOn = on;
			}
		}
	}

	public void AllOn()
	{
		ApplyAll(true);
	}

	public void AllOff()
	{
		ApplyAll(false);
	}

	public void RandomOn()
	{
		if (funSettings == null)
		{
			return;
		}
		for (int i = 0; i < funSettings.Length; i++)
		{
			Toggle t = funSettings[i];
			if (t == null) continue;
			FunSettingScript fss = t.GetComponent<FunSettingScript>();
			if (fss != null && fss.ignoreRandom) continue;
			t.isOn = Random.value < 0.5f;
		}
	}

	public void DefaultOn()
	{
		if (funSettings == null)
		{
			return;
		}
		for (int i = 0; i < funSettings.Length; i++)
		{
			Toggle t = funSettings[i];
			if (t == null) continue;
			FunSettingScript fss = t.GetComponent<FunSettingScript>();
			if (fss != null && fss.defaultOn)
			{
				t.isOn = true;
			}
		}
	}
}
