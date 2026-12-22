using UnityEngine;

public class IgnoreCollisionScript : MonoBehaviour
{
	private Transform player;

	private void Start()
	{
		PlayerScript playerScript = FindObjectOfType<PlayerScript>();
		if (playerScript == null)
		{
			return;
		}
		player = playerScript.transform;
		if (PlayerPrefs.GetInt("BalloonCollision", 0) != 1 && player != null)
		{
			Collider component = player.GetComponent<Collider>();
			Collider component2 = GetComponent<Collider>();
			if (component != null && component2 != null)
			{
				Physics.IgnoreCollision(component, component2);
			}
		}
	}
}
