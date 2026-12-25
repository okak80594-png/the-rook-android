using System.Collections.Generic;
using UnityEngine;

// Extra's in-game debug/mod menu (same serialized fields and behavior).
// Tab is fed through the mobile input bridge so the on-screen TAB button
// toggles it; Start still respects PlayerPrefs "modmenu" (1 by default).
public class DebugIsOn : MonoBehaviour
{
	public GameObject ModMenu;

	public GameObject DebugText;

	public gCheatItemListScript itemlist;

	private bool on;

	private List<AudioSource> pausedSources = new List<AudioSource>();

	public bool EnableDebugEditor;

	private void Start()
	{
		if (DebugText != null)
		{
			DebugText.SetActive(PlayerPrefs.GetInt("modmenu") == 1);
		}
	}

	private void Update()
	{
		if (CrackHouseMobileInput.GetKeyDown(KeyCode.Tab) && (PlayerPrefs.GetInt("modmenu") == 1 || EnableDebugEditor))
		{
			if (!on && Time.timeScale != 0f)
			{
				ShowModmenu();
			}
			else if (on && (PauseMenuScript.current == null || !PauseMenuScript.current.paused))
			{
				HideModmenu();
			}
		}
	}

	private void ShowModmenu()
	{
		AudioSource[] array = Object.FindObjectsOfType<AudioSource>();
		foreach (AudioSource audioSource in array)
		{
			if (audioSource.isPlaying)
			{
				audioSource.Pause();
			}
			else
			{
				pausedSources.Add(audioSource);
			}
		}
		on = true;
		if (ModMenu != null) ModMenu.SetActive(true);
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		Time.timeScale = 0f;
		if (GameControllerScript.current != null)
		{
			if (GameControllerScript.current.itemList != null)
			{
				GameControllerScript.current.itemList.SetActive(true);
				RectTransform ilrt = GameControllerScript.current.itemList.transform as RectTransform;
				if (ilrt != null) ilrt.localScale = new Vector3(1.6f, 1.6f, 1f);
			}
		}
		if (itemlist != null) itemlist.PopulatePage();
	}

	private void HideModmenu()
	{
		AudioSource[] array = Object.FindObjectsOfType<AudioSource>();
		foreach (AudioSource audioSource in array)
		{
			if (!pausedSources.Contains(audioSource))
			{
				audioSource.UnPause();
			}
		}
		pausedSources.Clear();
		if (GameControllerScript.current != null && GameControllerScript.current.itemList != null)
		{
			GameControllerScript.current.itemList.SetActive(false);
		}
		on = false;
		if (ModMenu != null) ModMenu.SetActive(false);
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		Time.timeScale = 1f;
	}
}
