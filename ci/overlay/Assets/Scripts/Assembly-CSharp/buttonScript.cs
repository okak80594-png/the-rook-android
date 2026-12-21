using UnityEngine;
using UnityEngine.Events;

public class buttonScript : MonoBehaviour
{
	public GameControllerScript gc;

	public Transform player;

	public UnityEvent buttonPushed;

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
			if (hit.transform.name == gameObject.name && player != null && Vector3.Distance(player.position, transform.position) <= 15f && buttonPushed != null)
			{
				buttonPushed.Invoke();
			}
		}
	}
}
