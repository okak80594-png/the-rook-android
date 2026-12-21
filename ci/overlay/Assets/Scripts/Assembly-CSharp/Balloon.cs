using UnityEngine;

public class Balloon : MonoBehaviour
{
	[SerializeField]
	private Rigidbody rb;
	private float directionTime = 10f;
	public SpriteRenderer sprite;
	public Sprite[] sprites;
	private Vector3 direction;
	public float speed = 10f;

	private void Start()
	{
		ChangeDirection();
		if (sprites != null && sprites.Length > 0 && sprite != null)
		{
			sprite.sprite = sprites[Random.Range(0, sprites.Length)];
		}
	}

	private void Update()
	{
		if (rb == null)
		{
			return;
		}
		if (rb.velocity.magnitude <= 0f)
		{
			ChangeDirection();
		}
		rb.velocity = direction * speed;
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (collision != null && collision.contacts != null && collision.contacts.Length > 0)
		{
			direction = Vector3.Reflect(direction, collision.contacts[0].normal);
		}
	}

	private void ChangeDirection()
	{
		direction = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
		if (direction.magnitude > 0.00001f)
		{
			direction.Normalize();
		}
		else
		{
			direction = Vector3.zero;
		}
	}
}
