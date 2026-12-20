using UnityEngine;
using UnityEngine.UI;

public class UiSettings : MonoBehaviour
{
	public Toggle sAuto;

	public Toggle sXLarge;

	public Toggle sLarge;

	public Toggle sMed;

	public Toggle sSmall;

	public Toggle hLow;

	public Toggle hMed;

	public Toggle hHigh;

	private int size;

	private int height;

	public void UpdateState()
	{
		if (sAuto.isOn)
		{
			size = 0;
		}
		else if (sXLarge.isOn)
		{
			size = 1;
		}
		else if (sLarge.isOn)
		{
			size = 2;
		}
		else if (sMed.isOn)
		{
			size = 3;
		}
		else if (sSmall.isOn)
		{
			size = 4;
		}
		else
		{
			size = 0;
		}
		PlayerPrefs.SetInt("UiSize", size);
		if (hLow.isOn)
		{
			height = 0;
		}
		else if (hMed.isOn)
		{
			height = 1;
		}
		else if (hHigh.isOn)
		{
			height = 2;
		}
		else
		{
			height = 0;
		}
		PlayerPrefs.SetInt("UiHeight", height);
	}

	public void RestoreState()
	{
		size = PlayerPrefs.GetInt("UiSize", 0);
		height = PlayerPrefs.GetInt("UiHeight", 0);
		Toggle sizeToggle = null;
		switch (size)
		{
		case 0:
			sizeToggle = sAuto;
			break;
		case 1:
			sizeToggle = sXLarge;
			break;
		case 2:
			sizeToggle = sLarge;
			break;
		case 3:
			sizeToggle = sMed;
			break;
		case 4:
			sizeToggle = sSmall;
			break;
		}
		if (sizeToggle != null)
		{
			sizeToggle.isOn = true;
		}
		Toggle heightToggle = null;
		switch (height)
		{
		case 0:
			heightToggle = hLow;
			break;
		case 1:
			heightToggle = hMed;
			break;
		case 2:
			heightToggle = hHigh;
			break;
		}
		if (heightToggle != null)
		{
			heightToggle.isOn = true;
		}
	}
}
