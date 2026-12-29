using UnityEngine;

public class NearExitTriggerScript : MonoBehaviour
{
	public GameControllerScript gc;
	public EntranceScript es;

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
