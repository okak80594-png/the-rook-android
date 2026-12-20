using UnityEngine;

public class StatusEffectDisplayScript : MonoBehaviour
{
	public GameObject statusPrefab;

	public Transform statusParent;

	public void ApplyStatus(string effect, float time)
	{
		Debug.Log("Added Status: " + effect);
		foreach (Transform child in transform)
		{
			if (child != null && child.name == effect)
			{
				Destroy(child.gameObject);
			}
		}
		GameObject statusObject = Instantiate(statusPrefab, statusParent);
		if (statusObject != null)
		{
			statusObject.SetActive(true);
			statusObject.name = effect;
			StatusScriptThing status = statusObject.GetComponent<StatusScriptThing>();
			if (status != null)
			{
				status.Status = effect;
				status.time = time;
			}
		}
	}
}
