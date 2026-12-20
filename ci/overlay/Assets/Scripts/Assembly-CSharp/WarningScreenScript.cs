using UnityEngine;
using UnityEngine.SceneManagement;

public class WarningScreenScript : MonoBehaviour
{
	private void Update()
	{
		if (Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0)
		{
			SceneManager.LoadScene("MainMenu");
		}
	}
}
