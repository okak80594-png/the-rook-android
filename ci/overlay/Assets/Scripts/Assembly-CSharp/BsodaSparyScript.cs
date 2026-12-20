using UnityEngine;

public class BsodaSparyScript : MonoBehaviour
{
	public float speed;

	public float lifeSpan;

	private Rigidbody rb;

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		if (rb != null)
		{
			rb.velocity = transform.forward * speed;
		}
	}

	private void Update()
	{
		if (rb != null)
		{
			rb.velocity = transform.forward * speed;
		}
		lifeSpan -= Time.deltaTime;
		if (lifeSpan < 0f)
		{
			Destroy(gameObject);
		}
	}
}
