using UnityEngine;

public class daldiPrimeRulerThrowScript : MonoBehaviour
{
	public float speed;

	public float lifeSpan;

	public Transform player;

	private Rigidbody rb;

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		rb.velocity = transform.forward * speed;
	}

	private void Update()
	{
		if (player != null)
		{
			Quaternion look = Quaternion.LookRotation(player.position - transform.position);
			transform.rotation = Quaternion.Lerp(transform.rotation, look, Time.time * 0.0004f);
		}
		rb.velocity = transform.forward * speed;
		lifeSpan -= Time.deltaTime;
		if (lifeSpan < 0f)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.CompareTag("BSODA"))
		{
			Object.Destroy(transform.gameObject);
		}
	}
}
