using UnityEngine;

public class LoadScreenPiss : MonoBehaviour
{
	private void Start()
	{
		UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("School");
	}

	private void Update()
	{
	}
}
