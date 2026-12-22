using UnityEngine;

public class DotScript : MonoBehaviour
{
	public GameControllerScript gc;

	public bool up;

	private void Start()
	{
		up = true;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (gc != null && gc.mode == "pacman" && other != null && other.CompareTag("Player"))
		{
			up = false;
			gc.CollectDot();
			base.gameObject.SetActive(false);
		}
	}
}
