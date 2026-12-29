using UnityEngine;

public class ExitTriggerScript : MonoBehaviour
{
	public GameControllerScript gc;

	private void Start()
	{
		if (gc == null) gc = GameControllerScript.Instance;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (gc == null) gc = GameControllerScript.Instance;
		if (gc == null || other == null) return;
		if (other.CompareTag("Player") || other.GetComponent<PlayerScript>() != null)
		{
			gc.ExitReached();
		}
	}
}
