using UnityEngine;

public class LifetimeScript : MonoBehaviour
{
	public float lifetime;

	private void Update()
	{
		if (lifetime <= 0f)
		{
			Destroy(base.gameObject);
		}
		else
		{
			lifetime = Time.deltaTime;
		}
	}
}
