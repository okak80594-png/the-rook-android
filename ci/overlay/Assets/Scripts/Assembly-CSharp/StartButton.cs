using UnityEngine;
using UnityEngine.SceneManagement;

public class StartButton : MonoBehaviour
{
	public enum Mode
	{
		Story = 0,
		Endless = 1,
		Party = 2,
		CustomNight = 3,
		Jazz = 4,
		Dladi = 5,
		Prime = 6,
		HarHarDar = 7,
		Crazy = 8,
		Wega = 9
	}

	public Mode currentMode;

	public void StartGame()
	{
		if (currentMode != Mode.HarHarDar)
		{
			string modeName = (currentMode == Mode.Story) ? "Story" : currentMode.ToString();
			PlayerPrefs.SetString("CurrentMode", modeName);
			PlayerPrefs.SetInt("Restart", 0);
			PlayerPrefs.Save();
			SceneManager.LoadSceneAsync("School");
		}
		else
		{
			PlayerPrefs.SetString("CurrentMode", "Story");
			PlayerPrefs.SetInt("Restart", 0);
			PlayerPrefs.Save();
			SceneManager.LoadSceneAsync("HarHarDar");
		}
	}
}
