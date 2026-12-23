using UnityEngine;
using UnityEngine.SceneManagement;

public class BusDoorScript : MonoBehaviour
{
	public GameControllerScript gc;

	private void Update()
	{
		if (!(RaldiMobileInput.PrimaryClickDown() || Input.GetKeyDown(KeyCode.E)))
		{
			return;
		}
		if (Time.timeScale == 0f)
		{
			return;
		}
		Camera main = Camera.main;
		if (main == null)
		{
			return;
		}
		Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (Physics.Raycast(ray, out hit) && hit.transform == base.transform)
		{
			float num = Vector3.Distance(main.transform.position, base.transform.position);
			if (num <= 10f && gc != null && gc.notebooks <= 0)
			{
				SceneManager.LoadScene("ResultsNotWon");
			}
		}
	}
}
