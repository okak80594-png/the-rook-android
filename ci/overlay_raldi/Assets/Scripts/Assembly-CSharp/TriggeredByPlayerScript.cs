using UnityEngine;

public class TriggeredByPlayerScript : MonoBehaviour
{
	public bool canBeTriggeredByPlayer;

	private void Start()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			Collider component = gameObject.GetComponent<Collider>();
			Collider component2 = GetComponent<Collider>();
			if (component != null && component2 != null && component2.bounds.Intersects(component.bounds))
			{
				canBeTriggeredByPlayer = true;
			}
		}
	}

	private bool IsOverlappingWithPlayer(Collider playerCollider)
	{
		Collider component = GetComponent<Collider>();
		if (component == null || playerCollider == null)
		{
			return false;
		}
		return component.bounds.Intersects(playerCollider.bounds);
	}

	private void OnTriggerExit(Collider other)
	{
		if (other != null && other.tag == "Player")
		{
			canBeTriggeredByPlayer = true;
		}
	}
}
