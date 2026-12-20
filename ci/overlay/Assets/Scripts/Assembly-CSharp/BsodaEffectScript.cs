using UnityEngine;
using UnityEngine.AI;

public class BsodaEffectScript : MonoBehaviour
{
	private NavMeshAgent agent;

	private Vector3 otherVelocity;

	[HideInInspector]
	public bool inBsoda;

	private float failSave;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
	}

	private void Update()
	{
		if (inBsoda && agent != null)
		{
			agent.velocity = otherVelocity;
			failSave -= Time.deltaTime;
			if (failSave <= 0f)
			{
				inBsoda = false;
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null)
		{
			return;
		}
		if (other.CompareTag("BSODA"))
		{
			inBsoda = true;
			Rigidbody otherRb = other.GetComponent<Rigidbody>();
			if (otherRb != null)
			{
				otherVelocity = otherRb.velocity;
				failSave = 1f;
			}
		}
		else if (other.transform.name == "Sanic")
		{
			inBsoda = true;
			if (agent != null)
			{
				otherVelocity = transform.forward * agent.speed * 1.5f;
				NavMeshAgent otherAgent = other.GetComponent<NavMeshAgent>();
				if (otherAgent != null)
				{
					otherVelocity = otherAgent.velocity + transform.forward * agent.speed * 1.5f;
				}
				failSave = 1f;
			}
		}
	}

	private void OnTriggerExit()
	{
		inBsoda = false;
	}
}
