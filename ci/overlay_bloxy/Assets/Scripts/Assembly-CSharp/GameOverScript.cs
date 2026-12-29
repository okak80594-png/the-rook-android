using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverScript : MonoBehaviour
{
	private void Start()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
	}

	public void Restart()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		string sc = PlayerPrefs.GetString("bloxy_scene", "LappingSchool");
		if (string.IsNullOrEmpty(sc)) sc = "LappingSchool";
		SceneManager.LoadScene(sc);
	}

	public void Exit()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		SceneManager.LoadScene("MainMenu");
	}
}
