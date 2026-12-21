using UnityEngine;

public class janeScript : MonoBehaviour
{
	public transitionScript ts;

	public Transform player;

	public GameObject upgradeMenu;

	public GameControllerScript gc;

	private void Update()
	{
		if (!(Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame()) || Time.timeScale == 0f)
		{
			return;
		}
		Camera cam = Camera.main;
		if (cam == null)
		{
			return;
		}
		Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		if (Physics.Raycast(ray, out RaycastHit hit) && hit.transform != null)
		{
			if (hit.transform.name == transform.name && player != null && Vector3.Distance(player.position, transform.position) <= 25f && gc != null)
			{
				gc.PauseGame(upgradeMenu);
				gc.learningActive = true;
			}
		}
	}
}
