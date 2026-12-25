using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Android-safe replacement for Extra's SaveFileCreation: same serialized
// fields, defaults an empty name to "Player" instead of blocking, saves to
// the Android-safe SaveLoadManager path, keeps the debug unlock enabled and
// always enters MainMenu even if something fails.
public class SaveFileCreation : MonoBehaviour
{
	public PlayerStats stats;

	public InputField text;

	public Image[] menuButtons;

	public GameObject[] menus;

	public int curTab;

	public Image playerColorDisplayer;

	public ColorPicker picker;

	public Animator blankSaveDisclaimer;

	public GameObject loadingScreen;

	private void Awake()
	{
		if (text != null)
		{
			text.text = "";
		}
		MenuButtonColorCheck();
	}

	private void Update()
	{
		PlayerStats ps = ResolveStats();
		if (ps == null || ps.data == null)
		{
			return;
		}
		if (text != null)
		{
			ps.data.name = text.text;
		}
		ps.data.playercolor_r = 124;
		ps.data.playercolor_g = 217;
		ps.data.playercolor_b = 150;
		ps.data.Debug = true;
	}

	public void SaveAndMenu()
	{
		try
		{
			PlayerStats ps = ResolveStats();
			if (ps != null)
			{
				if (ps.data == null)
				{
					ps.data = new PlayerData();
				}
				string entered = text != null ? (text.text ?? "").Trim() : "";
				if (entered.Length == 0 || entered == "-")
				{
					entered = "Player";
				}
				ps.ResetToDefaults();
				if (ps.data == null)
				{
					ps.data = new PlayerData();
				}
				ps.data.name = entered;
				ps.data.playercolor_r = 124;
				ps.data.playercolor_g = 217;
				ps.data.playercolor_b = 150;
				ps.data.Debug = true;
				PlayerPrefs.SetInt("modmenu", 1);
				PlayerPrefs.Save();
				ps.Save();
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[CrackHouseSave] SaveAndMenu: " + ex);
		}
		if (loadingScreen != null)
		{
			loadingScreen.SetActive(true);
		}
		SceneManager.LoadScene("MainMenu");
	}

	public void SwitchCurTab(int newTab)
	{
		curTab = newTab;
		MenuButtonColorCheck();
	}

	private PlayerStats ResolveStats()
	{
		if (stats != null)
		{
			return stats;
		}
		PlayerStats ps = CrackHouseFastFind.CachedPlayerStats();
		if (ps == null)
		{
			ps = UnityEngine.Object.FindObjectOfType<PlayerStats>();
		}
		stats = ps;
		return ps;
	}

	private void MenuButtonColorCheck()
	{
		if (menuButtons == null || menus == null)
		{
			return;
		}
		int n = Mathf.Min(menuButtons.Length, menus.Length);
		for (int i = 0; i < n; i++)
		{
			if (i == curTab)
			{
				if (menuButtons[i] != null) menuButtons[i].color = Color.white;
				if (menus[i] != null) menus[i].SetActive(true);
			}
			else
			{
				if (menuButtons[i] != null) menuButtons[i].color = Color.gray;
				if (menus[i] != null) menus[i].SetActive(false);
			}
		}
	}
}
