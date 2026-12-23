using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Android-safe replacement for SaveFileCreation: always saves to the new
// SaveLoadManager path, copies the entered player name into PlayerStats and
// still enters the main menu even if saving fails for any reason.
public class SaveFileCreation : MonoBehaviour
{
	public PlayerStats stats;

	private void Update()
	{
		if (stats != null && stats.data != null)
		{
			stats.data.playercolor_r = 124;
			stats.data.playercolor_g = 217;
			stats.data.playercolor_b = 150;
		}
	}

	public void SaveAndMenu()
	{
		try
		{
			PlayerStats ps = stats != null ? stats : UnityEngine.Object.FindObjectOfType<PlayerStats>();
			if (ps != null)
			{
				if (ps.data == null)
				{
					ps.data = new PlayerData();
				}
				TMP_InputField input = GetComponentInChildren<TMP_InputField>(true);
				if (input != null && !string.IsNullOrEmpty(input.text))
				{
					string entered = input.text.Trim();
					if (entered.Length > 0)
					{
						ps.data.name = entered;
					}
				}
				if (string.IsNullOrEmpty(ps.data.name) || ps.data.name == "-")
				{
					ps.data.name = "Player";
				}
				ps.data.playercolor_r = 124;
				ps.data.playercolor_g = 217;
				ps.data.playercolor_b = 150;
				ps.Save();
			}
		}
		catch (Exception ex)
		{
			try
			{
				CrackHouseDiagnostics.ReportError("SaveAndMenu: " + ex.GetType().Name + ": " + ex.Message);
			}
			catch (Exception)
			{
			}
		}
		SceneManager.LoadScene("MainMenu");
	}
}
