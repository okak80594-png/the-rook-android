using UnityEngine;

public class MovingBallon : MonoBehaviour
{
	private Rigidbody rb;

	private Vector3 direction;

	[SerializeField]
	private float speed;

	private float originalSpeed;

	private bool inBsoda;

	private float failSave;

	private Vector3 otherVelocity;

	private GameObject balloonHold;

	private CharacterController cc;

	private void Awake()
	{
		rb = GetComponent<Rigidbody>();
		originalSpeed = speed;
		ChangeBallonDirection();
	}

	private void Update()
	{
		if (inBsoda)
		{
			failSave -= Time.deltaTime;
			if (failSave <= 0f)
			{
				inBsoda = false;
				if (rb != null) rb.velocity = otherVelocity;
			}
		}
	}

	private void FixedUpdate()
	{
		if (!inBsoda && rb != null) rb.velocity = direction * speed;
		if (base.transform.position.y < -10f) Destroy(base.gameObject);
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (collision != null && collision.contacts != null && collision.contacts.Length > 0)
		{
			direction = Vector3.Reflect(direction, collision.contacts[0].normal);
		}
		else
		{
			ChangeBallonDirection();
		}
	}

	private void ChangeBallonDirection()
	{
		float angle = Random.Range(0f, 360f) * 0.0174533f;
		direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.CompareTag("Bsoda"))
		{
			inBsoda = true;
			failSave = 1f;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("Bsoda"))
		{
			inBsoda = true;
			failSave = 1f;
			BsodaSparyScript component = other.GetComponent<BsodaSparyScript>();
			if (component != null && rb != null)
			{
				otherVelocity = rb.velocity;
				rb.velocity = other.transform.forward * 10f;
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other != null && other.CompareTag("Bsoda"))
		{
			inBsoda = false;
			if (rb != null) rb.velocity = otherVelocity;
			failSave = 0f;
		}
	}
}
