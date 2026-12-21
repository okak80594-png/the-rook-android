using System;
using System.Collections.Generic;
using System.IO;
using FluidMidi;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class OptionsManager : MonoBehaviour
{
	public Slider slider;

	public Slider vol;

	public Slider volMus;

	public AudioMixer Sfx;

	public AudioMixer Music;

	public Toggle fullscreen;

	public Toggle jesus;

	public Toggle blood;

	public Toggle walk;

	public TMP_Dropdown resDrop;

	public Slider playerColorSliderR;

	public Slider playerColorSliderG;

	public Slider playerColorSliderB;

	public TMP_Text playerColorTextR;

	public TMP_Text playerColorTextG;

	public TMP_Text playerColorTextB;

	public Image StudentPreview;

	private Resolution[] reses;

	public TMP_Text endlessTrackText;

	public Transform DecalParent;

	public Transform TrackSelectParent;

	public GameObject trackSelectPrefab;

	public GameObject trackSelectorMenu;

	public GameObject optionsMenu;

	private bool DONTUPDATE;

	public bool isPauseOptions;

	public void Start()
	{
		SetSettings();
		DONTUPDATE = false;
		UpdateSettings();
	}

	[ContextMenu("SetSettings")]
	public void SetSettings()
	{
		List<string> list = new List<string>();
		reses = Screen.resolutions;
		int num = 0;
		if (reses != null)
		{
			for (int i = 0; i < reses.Length; i++)
			{
				list.Add(reses[i].width.ToString() + " x " + reses[i].height.ToString());
				if (reses[i].width == Screen.currentResolution.width && reses[i].height == Screen.currentResolution.height)
				{
					num = i;
				}
			}
		}
		if (resDrop != null)
		{
			resDrop.ClearOptions();
			resDrop.AddOptions(list);
			resDrop.value = num;
			resDrop.RefreshShownValue();
		}
		SaveLoadSystem sls = SaveLoadSystem.Get();
		PlayerData data = sls != null ? sls.Data : null;
		if (data == null)
		{
			return;
		}
		slider.value = data.mouseSensitivity;
		vol.value = data.sfx;
		volMus.value = data.mus;
		jesus.isOn = data.jebus;
		walk.isOn = data.WalkSound;
		blood.isOn = data.bloodEffects;
		Screen.fullScreen = fullscreen.isOn;
		Sfx.SetFloat("volume", vol.value);
		Music.SetFloat("volume", volMus.value);
		playerColorSliderR.value = data.playerColor_r;
		playerColorSliderG.value = data.playerColor_g;
		playerColorSliderB.value = data.playerColor_b;
		CheckEndlessTrackButton();
	}

	public void OnColorChanged()
	{
		SaveLoadSystem sls = SaveLoadSystem.Get();
		PlayerData data = sls != null ? sls.Data : null;
		if (data == null)
		{
			return;
		}
		data.playerColor_r = playerColorSliderR.value;
		data.playerColor_g = playerColorSliderG.value;
		data.playerColor_b = playerColorSliderB.value;
		playerColorTextR.text = Mathf.RoundToInt(playerColorSliderR.value * 255f).ToString();
		playerColorTextG.text = Mathf.RoundToInt(playerColorSliderG.value * 255f).ToString();
		playerColorTextB.text = Mathf.RoundToInt(playerColorSliderB.value * 255f).ToString();
		StudentPreview.color = new Color(playerColorSliderR.value, playerColorSliderG.value, playerColorSliderB.value, 1f);
		SaveLoadSystem.Get().Save("Save", true);
	}

	public void ResetColor()
	{
		playerColorSliderR.value = 0.47843137f;
		playerColorSliderG.value = 0.7882353f;
		playerColorSliderB.value = 0.42352942f;
		OnColorChanged();
	}

	public void UpdateSettings()
	{
		if (DONTUPDATE)
		{
			return;
		}
		SaveLoadSystem sls = SaveLoadSystem.Get();
		PlayerData data = sls != null ? sls.Data : null;
		if (data != null)
		{
			data.playerColor_r = playerColorSliderR.value;
			data.playerColor_g = playerColorSliderG.value;
			data.playerColor_b = playerColorSliderB.value;
			data.mouseSensitivity = slider.value;
			data.jebus = jesus.isOn;
			data.bloodEffects = blood.isOn;
			data.WalkSound = walk.isOn;
			data.sfx = vol.value;
			data.mus = volMus.value;
		}
		if (!blood.isOn && isPauseOptions && DecalParent != null)
		{
			for (int i = DecalParent.childCount - 1; i >= 0; i--)
			{
				Destroy(DecalParent.GetChild(i).gameObject);
			}
		}
		Sfx.SetFloat("volume", vol.value);
		Music.SetFloat("volume", volMus.value);
		if (isPauseOptions && Music != null)
		{
			float volume = 0f;
			Music.GetFloat("volume", out volume);
			SongPlayer[] songs = FindObjectsOfType<SongPlayer>();
			if (songs != null)
			{
				for (int i = 0; i < songs.Length; i++)
				{
					if (songs[i] != null)
					{
						songs[i].Gain = volume / 40f + 1f;
					}
				}
			}
		}
		fullscreen.isOn = Screen.fullScreen;
		if (!Application.isMobilePlatform && resDrop != null && reses != null && resDrop.value >= 0 && resDrop.value < reses.Length)
		{
			Resolution res = reses[resDrop.value];
			Screen.SetResolution(res.width, res.height, fullscreen.isOn);
		}
		if (sls != null)
		{
			sls.Save("Save", true);
		}
	}

	public void CheckEndlessTrackButton()
	{
		if (isPauseOptions)
		{
			return;
		}
		SaveLoadSystem sls = SaveLoadSystem.Get();
		PlayerData data = sls != null ? sls.Data : null;
		if (data == null || endlessTrackText == null)
		{
			return;
		}
		string path = string.IsNullOrEmpty(data.endlessTrackPath) ? "Default" : data.endlessTrackPath;
		try
		{
			endlessTrackText.text = "Endless Track - " + new DirectoryInfo(path).Name;
		}
		catch (Exception)
		{
			endlessTrackText.text = "Endless Track - Default";
		}
	}

	public void OpenTackMenu()
	{
		if (TrackSelectParent != null)
		{
			for (int i = TrackSelectParent.childCount - 1; i >= 0; i--)
			{
				Destroy(TrackSelectParent.GetChild(i).gameObject);
			}
		}
		GameObject defaultButton = Instantiate(trackSelectPrefab, TrackSelectParent);
		if (defaultButton != null)
		{
			TMP_Text defaultText = defaultButton.GetComponentInChildren<TMP_Text>();
			if (defaultText != null)
			{
				defaultText.text = "Default";
			}
			Button defaultBtn = defaultButton.GetComponentInChildren<Button>();
			if (defaultBtn != null)
			{
				defaultBtn.onClick.AddListener(delegate
				{
					ChangeMusic("Default");
					CheckEndlessTrackButton();
					if (trackSelectorMenu != null)
					{
						trackSelectorMenu.SetActive(false);
					}
					if (optionsMenu != null)
					{
						optionsMenu.SetActive(true);
					}
				});
			}
		}
		string[] files = null;
		try
		{
			files = Directory.GetFiles(Application.streamingAssetsPath + "/audio/endlessMusic/");
		}
		catch (Exception)
		{
			files = null;
		}
		if (files == null)
		{
			return;
		}
		for (int i = 0; i < files.Length; i++)
		{
			string path = files[i];
			if (!path.EndsWith("ogg"))
			{
				continue;
			}
			GameObject trackButton = Instantiate(trackSelectPrefab, TrackSelectParent);
			if (trackButton == null)
			{
				continue;
			}
			TMP_Text trackText = trackButton.GetComponentInChildren<TMP_Text>();
			if (trackText != null)
			{
				try
				{
					trackText.text = new DirectoryInfo(path).Name;
				}
				catch (Exception)
				{
				}
			}
			Button trackBtn = trackButton.GetComponentInChildren<Button>();
			if (trackBtn != null)
			{
				string captured = path;
				trackBtn.onClick.AddListener(delegate
				{
					ChangeMusic(captured);
					CheckEndlessTrackButton();
					if (trackSelectorMenu != null)
					{
						trackSelectorMenu.SetActive(false);
					}
					if (optionsMenu != null)
					{
						optionsMenu.SetActive(true);
					}
				});
			}
		}
	}

	public void ChangeMusic(string path)
	{
		SaveLoadSystem sls = SaveLoadSystem.Get();
		if (sls == null || sls.Data == null)
		{
			return;
		}
		sls.Data.endlessTrackPath = path;
		sls.Save("Save", true);
	}
}
