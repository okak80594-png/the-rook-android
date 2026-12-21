using UnityEngine;

public class MouseAppearingScript : MonoBehaviour
{
	public GameObject MouseCursor;

	public Transform playerTransform;

	private Camera helpMeGod;

	private void Awake()
	{
		helpMeGod = Camera.main;
	}

	private void FixedUpdate()
	{
		if (helpMeGod == null)
		{
			return;
		}
		Ray ray = helpMeGod.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		if (Physics.Raycast(ray, out RaycastHit hit))
		{
			Transform hitTransform = hit.transform;
			if (hitTransform != null && playerTransform != null && Vector3.Distance(playerTransform.position, hitTransform.position) <= 15f && hit.collider != null)
			{
				string tag = hit.collider.tag;
				if (tag == "Door" || tag == "Notebook" || tag == "Item")
				{
					if (MouseCursor != null)
					{
						MouseCursor.SetActive(true);
					}
					return;
				}
			}
		}
		if (MouseCursor != null)
		{
			MouseCursor.SetActive(false);
		}
	}
}
