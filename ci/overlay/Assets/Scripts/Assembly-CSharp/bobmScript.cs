using UnityEngine;

public class bobmScript : MonoBehaviour
{
	public float speed;
	public GameObject explosion;
	private bool boom;

	private void FixedUpdate()
	{
		transform.position += transform.forward * speed * 0.02f;
	}

	private void OnTriggerEnter(Collider col)
	{
		if (boom || col == null)
		{
			return;
		}
		if (col.CompareTag("NPC") || col.CompareTag("Untagged"))
		{
			DoorScript door = col.GetComponent<DoorScript>();
			if (door != null && door.lockTime > 0f)
			{
				return;
			}
			Destroy(gameObject);
			if (explosion != null)
			{
				Instantiate(explosion, transform.position, Quaternion.identity);
			}
			boom = true;
		}
		else if (col.CompareTag("winder"))
		{
			Destroy(gameObject);
			if (explosion != null)
			{
				Instantiate(explosion, transform.position, Quaternion.identity);
			}
			WinderScript winder = col.GetComponent<WinderScript>();
			if (winder != null)
			{
				winder.boke(true);
			}
			boom = true;
		}
	}

	private void OnCollisionEnter(Collision col)
	{
		if (col == null || col.gameObject == null)
		{
			return;
		}
		DoorScript door = col.gameObject.GetComponent<DoorScript>();
		if (door != null && door.lockTime > 0f)
		{
			return;
		}
		if (boom)
		{
			return;
		}
		Destroy(gameObject);
		if (explosion != null)
		{
			Instantiate(explosion, transform.position, Quaternion.identity);
		}
		boom = true;
	}
}
