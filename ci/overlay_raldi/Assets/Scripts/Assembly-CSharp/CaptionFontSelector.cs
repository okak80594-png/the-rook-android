using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CaptionFontSelector : MonoBehaviour
{
	public TMP_Dropdown tmpDropdown;

	public List<TMP_FontAsset> optionFonts;

	public SubtitleScript ss;

	private void Start()
	{
		InitializeDropdown();
	}

	private void InitializeDropdown()
	{
		UpdateDropdownOptions();
		if (tmpDropdown != null)
		{
			tmpDropdown.onValueChanged.AddListener(UpdateSelectedFont);
			UpdateDropdownFonts();
		}
	}

	private void UpdateSelectedFont(int index)
	{
		if (ss != null && optionFonts != null && index >= 0 && index < optionFonts.Count)
		{
			AddFontToSubtitleFonts(ss, optionFonts[index]);
		}
	}

	private void UpdateDropdownOptions()
	{
		if (tmpDropdown == null)
		{
			return;
		}
		tmpDropdown.ClearOptions();
		List<string> list = new List<string>();
		if (optionFonts != null)
		{
			for (int i = 0; i < optionFonts.Count; i++)
			{
				list.Add(optionFonts[i] != null ? optionFonts[i].name : "None");
			}
		}
		tmpDropdown.AddOptions(list);
	}

	private void UpdateDropdownFonts()
	{
		if (tmpDropdown != null && tmpDropdown.captionText != null && optionFonts != null && optionFonts.Count > 0)
		{
			int value = Mathf.Clamp(tmpDropdown.value, 0, optionFonts.Count - 1);
			tmpDropdown.captionText.font = optionFonts[value];
		}
	}

	public void AddFontsFromResources()
	{
		if (optionFonts == null)
		{
			optionFonts = new List<TMP_FontAsset>();
		}
		UpdateDropdownOptions();
	}

	private void AddFontToAllSubtitleFonts(TMP_FontAsset font)
	{
		if (ss != null)
		{
			AddFontToSubtitleFonts(ss, font);
		}
	}

	private void AddFontToSubtitleFonts(SubtitleScript subtitle, TMP_FontAsset font)
	{
		if (subtitle == null || font == null)
		{
			return;
		}
		List<TMP_FontAsset> list = new List<TMP_FontAsset>();
		if (subtitle.fonts != null)
		{
			list.AddRange(subtitle.fonts);
		}
		if (!list.Contains(font))
		{
			list.Add(font);
		}
		subtitle.fonts = list.ToArray();
		if (subtitle.tmpTxt != null)
		{
			subtitle.tmpTxt.font = font;
		}
	}
}
