using UnityEngine;
using UnityEngine.SceneManagement;

public class SecretScript : MonoBehaviour
{
	public void LoadScene(string scene = "Secret")
	{
		SceneManager.LoadScene(scene);
	}
}
