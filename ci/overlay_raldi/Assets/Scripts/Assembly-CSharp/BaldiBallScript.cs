using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class BaldiBallScript : MonoBehaviour
{
	public float speed;

	private Rigidbody rb;

	private NavMeshAgent disabled;

	private SpriteRenderer sprite;

	public bool happend;

	private HudGaugeManager sg;

	private GameControllerScript gc;

	public Sprite spree;

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		sprite = GetComponent<SpriteRenderer>();
		gc = FindObjectOfType<GameControllerScript>();
		sg = FindObjectOfType<HudGaugeManager>();
		if (rb != null) rb.AddForce(base.transform.forward * speed, ForceMode.VelocityChange);
	}

	private void FixedUpdate()
	{
		if (rb != null && rb.velocity.sqrMagnitude > 0.01f)
		{
			base.transform.rotation = Quaternion.LookRotation(rb.velocity.normalized, Vector3.up);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (happend || other == null) return;
		NavMeshAgent component = other.GetComponent<NavMeshAgent>();
		if (component != null)
		{
			happend = true;
			if (sg != null && spree != null) sg.ActivateNewGauge(spree, 5f);
			StartCoroutine(KillNPC(component, 1f));
		}
	}

	private IEnumerator KillNPC(NavMeshAgent npc, float time)
	{
		if (npc != null) npc.enabled = false;
		yield return new WaitForSeconds(time);
		if (npc != null) Destroy(npc.gameObject);
		yield return new WaitForSeconds(0.5f);
		Destroy(base.gameObject);
	}

	private Sprite ResizeSprite(Sprite original, int width, int height)
	{
		return original;
	}
}
