using System.Collections;
using UnityEngine;

public class DaldiHeadScript : MonoBehaviour
{
	public Transform player;
	public float speed = 10f;
	public GameControllerScript gc;
	private Rigidbody rig;
	public CapsuleCollider sp;
	public SpriteRenderer headSprit;
	private bool movin;

	private void Start()
	{
		if (gc != null && gc.mode == "Endless")
		{
			speed = 19f;
		}
		rig = GetComponent<Rigidbody>();
	}

	private void OnEnable()
	{
		if (player != null)
		{
			transform.position = player.position;
		}
		StartCoroutine(startin());
	}

	private void Update()
	{
		if (movin)
		{
			Vector3 cur = transform.position;
			Vector3 pos = Vector3.MoveTowards(cur, player.position, speed * Time.fixedDeltaTime);
			if (rig != null)
			{
				rig.MovePosition(pos);
			}
		}
	}

	public IEnumerator startin()
	{
		movin = false;
		if (sp != null)
		{
			sp.enabled = false;
		}
		if (headSprit != null)
		{
			Color c = headSprit.color;
			c.r = 1f; c.g = 1f; c.b = 1f; c.a = 0f;
			headSprit.color = c;
			float t = 0f;
			while (t < 1.5f)
			{
				t += Time.deltaTime;
				c.a = Mathf.Clamp01(t / 1.5f);
				headSprit.color = c;
				yield return null;
			}
			c.a = 1f;
			headSprit.color = c;
		}
		else
		{
			yield return new WaitForSeconds(1.5f);
		}
		if (sp != null)
		{
			sp.enabled = true;
		}
		movin = true;
	}
}
