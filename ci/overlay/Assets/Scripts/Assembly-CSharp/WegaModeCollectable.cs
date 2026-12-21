using UnityEngine;

public class WegaModeCollectable : MonoBehaviour
{
	public WegaController wc;

	public void OnTriggerEnter(Collider col)
	{
		if (col != null && col.CompareTag("Player") && wc != null)
		{
			wc.Collectables--;
			if (wc.CollectableCounter != null)
			{
				wc.CollectableCounter.text = wc.Collectables + " Left";
			}
			Destroy(gameObject);
		}
	}
}
