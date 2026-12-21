using UnityEngine;
using UnityEngine.SceneManagement;

public class WarningScreenScript : MonoBehaviour
{
	private bool loading;

	private void Update()
	{
		if (loading)
		{
			return;
		}
		if (Input.anyKeyDown || Input.touchCount > 0 || DaldiMobileInput.PrimaryClickDown())
		{
			loading = true;
			SceneManager.LoadScene("PtSaveFiles");
		}
	}
}
