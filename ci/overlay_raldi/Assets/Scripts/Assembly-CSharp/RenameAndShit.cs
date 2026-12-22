using UnityEngine;

public class RenameAndShit : MonoBehaviour
{
	public void Go()
	{
		PlayerPrefs.SetInt("Renaming", 1);
		UnityEngine.SceneManagement.SceneManager.LoadScene("Name");
	}
}
