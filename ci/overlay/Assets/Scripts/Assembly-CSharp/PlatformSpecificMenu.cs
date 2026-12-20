using UnityEngine;

public class PlatformSpecificMenu : MonoBehaviour
{
	public GameObject pC;

	public GameObject mobile;

	private void Start()
	{
		if (pC != null)
		{
			pC.SetActive(true);
		}
	}
}
