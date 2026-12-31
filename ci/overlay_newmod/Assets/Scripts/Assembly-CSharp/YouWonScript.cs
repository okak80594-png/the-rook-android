using UnityEngine;
using UnityEngine.SceneManagement;

public class YouWonScript : MonoBehaviour
{
	private float delay;

	private void Start()
	{
		delay = 10f;
	}

	private void Update()
	{
		if (NewmodMobileInput.GetKeyDown(KeyCode.Return) || NewmodMobileInput.GetKeyDown(KeyCode.KeypadEnter))
		{
			SceneManager.LoadScene("MainMenu");
			return;
		}
		delay -= Time.deltaTime;
		if (delay <= 0f)
		{
			SceneManager.LoadScene("MainMenu");
		}
	}
}
