using UnityEngine;
using UnityEngine.SceneManagement;

public class WarningScreenScriptAlt : MonoBehaviour
{
	public float delayBeforeTransition = 2f;
	private bool hasTransitioned;
	private float timer;

	private void Start()
	{
		timer = Mathf.Max(0.3f, delayBeforeTransition);
	}

	private void TransitionToMainMenu()
	{
		if (hasTransitioned) return;
		hasTransitioned = true;
		Time.timeScale = 1f;
		AudioListener.pause = false;
		SceneManager.LoadScene("MainMenu");
	}

	private void Update()
	{
		if (hasTransitioned) return;
		timer -= Time.unscaledDeltaTime;
		if (timer <= 0f || Input.touchCount > 0 || Input.GetMouseButtonDown(0))
		{
			TransitionToMainMenu();
		}
	}
}
