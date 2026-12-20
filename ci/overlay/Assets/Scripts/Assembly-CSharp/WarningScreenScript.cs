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
		if (Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0)
		{
			loading = true;
			SceneManager.LoadScene("PtSaveFiles");
		}
	}
}
