using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class retryTheMotherFuckingGame : MonoBehaviour
{
	public TMP_Text funnyText;

	public GameControllerScript gc;

	private void Start()
	{
		if (gc == null || funnyText == null)
		{
			return;
		}
		try
		{
			if (gc.mode == "Endless")
			{
				string[] lines = File.ReadAllText(Application.streamingAssetsPath + "/RetryText.txt").Split(new char[1] { '\n' });
				string text = lines[UnityEngine.Random.Range(0, lines.Length)];
				SaveLoadSystem sls = SaveLoadSystem.Get();
				string playerName = sls != null && sls.Data != null ? sls.Data.name : "";
				funnyText.text = text.Replace("<PlayerName>", playerName ?? "");
			}
			else
			{
				string[] lines = File.ReadAllText(Application.streamingAssetsPath + "/EndlessTips.txt").Split(new char[1] { '\n' });
				funnyText.text = lines[UnityEngine.Random.Range(0, lines.Length)];
			}
		}
		catch (Exception)
		{
			funnyText.text = gc.mode == "Endless" ? "Try again!" : "Tip: Stay calm and keep going.";
		}
	}

	public void retry()
	{
		Time.timeScale = 1f;
		if (gc == null)
		{
			return;
		}
		if (gc.bc == null || !gc.bc.ActuallyInBossBcAllTheseBoolsAreFuckingUseless)
		{
			gc.SaveGeneralStuff();
			PlayerPrefs.SetInt("Restart", 1);
			SceneManager.LoadScene("School");
			return;
		}
		if (gc.player != null)
		{
			gc.player.gameOver = false;
		}
		gc.learningActive = false;
		gc.gameOverDelay = 0.5f;
		gc.UnpauseMusic();
		if (gc.player != null)
		{
			gc.player.height = 4f;
		}
		if (gc.bc != null)
		{
			gc.bc.RestartBoss();
		}
		if (gc.retryMenu != null)
		{
			gc.retryMenu.SetActive(false);
		}
		if (gc.pauseMenu != null)
		{
			gc.pauseMenu.SetActive(false);
		}
	}
}
