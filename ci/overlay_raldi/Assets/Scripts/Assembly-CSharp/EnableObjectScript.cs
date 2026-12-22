using UnityEngine;

public class EnableObjectScript : MonoBehaviour
{
	public GameObject objectToEnable;

	public void Enable()
	{
		if (objectToEnable != null)
		{
			objectToEnable.SetActive(true);
		}
	}

	public void Disable()
	{
		if (objectToEnable != null)
		{
			objectToEnable.SetActive(false);
		}
	}
}
