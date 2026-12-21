using UnityEngine;

public class ClickableTest : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
		if (Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame())
		{
			if (Camera.main == null)
			{
				return;
			}
			Ray ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
			if (Physics.Raycast(ray, out RaycastHit hit) && hit.transform != null && hit.transform.name == "MathNotebook")
			{
				gameObject.SetActive(false);
			}
		}
	}
}
