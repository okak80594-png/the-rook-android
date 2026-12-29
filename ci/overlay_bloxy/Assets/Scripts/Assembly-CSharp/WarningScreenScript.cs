using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WarningScreenScript : MonoBehaviour
{
	private bool hasStarted;
	private bool hasTransitioned;
	private float timer;

	private void Start()
	{
		timer = 1.2f;
	}

	private IEnumerator WaitToStart()
	{
		yield return new WaitForSecondsRealtime(1f);
		hasStarted = true;
	}

	private void Update()
	{
		if (hasTransitioned) return;
		timer -= Time.unscaledDeltaTime;
		bool tapped = Input.touchCount > 0 || Input.GetMouseButtonDown(0) || Input.anyKeyDown;
		if (timer <= 0f || tapped)
		{
			hasTransitioned = true;
			Time.timeScale = 1f;
			AudioListener.pause = false;
			SceneManager.LoadScene("MainMenu");
		}
	}
}
