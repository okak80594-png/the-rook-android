using UnityEngine;
using UnityEngine.AI;

public class GullScript : MonoBehaviour
{
	private NavMeshAgent agent;

	public Transform player;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
	}

	private void FixedUpdate()
	{
		if (player != null && agent != null)
		{
			Vector3 p = player.position;
			agent.SetDestination(new Vector3(p.x + Random.Range(-2f, 2f), p.y + Random.Range(-2f, 2f), p.z));
		}
	}
}
