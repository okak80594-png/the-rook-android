using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuScript : MonoBehaviour
{
	public GameControllerScript gc;
	public AudioClip PauseLoop;
	public AudioClip PauseStart;
	private bool usingJoystick => false;

	private void Awake()
	{
		if (gc == null) gc = GameControllerScript.Instance;
	}

	private void OnDisable()
	{
	}

	private void Update()
	{
	}

	public void BTTN_Resume()
	{
		if (gc == null) gc = GameControllerScript.Instance;
		if (gc != null) gc.UnpauseGame();
	}

	public void BTTN_Quit()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		SceneManager.LoadScene("MainMenu");
	}

	public void BTTN_Restart()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		string sc = PlayerPrefs.GetString("bloxy_scene", SceneManager.GetActiveScene().name);
		if (string.IsNullOrEmpty(sc)) sc = SceneManager.GetActiveScene().name;
		SceneManager.LoadScene(sc);
	}
}
