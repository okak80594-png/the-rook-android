using UnityEngine;
using UnityEngine.AI;

public class AgentTest : MonoBehaviour
{
	public bool db;
	public Transform player;
	public Transform wanderTarget;
	public AILocationSelectorScript wanderer;
	public float coolDown;
	private NavMeshAgent agent;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		Wander();
	}

	private void Update()
	{
		if (coolDown > 0f)
		{
			coolDown -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		Vector3 direction = player.position - transform.position;
		RaycastHit hit;
		if (Physics.Raycast(transform.position, direction, out hit, float.PositiveInfinity, 3, QueryTriggerInteraction.Ignore) && hit.transform.tag == "Player")
		{
			db = true;
			TargetPlayer();
		}
		else
		{
			db = false;
			if (agent.velocity.magnitude <= 1f && coolDown <= 0f)
			{
				Wander();
			}
		}
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null && agent != null)
		{
			wanderer.GetNewTarget();
			agent.SetDestination(wanderTarget.position);
			coolDown = 1f;
		}
	}

	private void TargetPlayer()
	{
		if (agent != null && player != null)
		{
			agent.SetDestination(player.position);
			coolDown = 1f;
		}
	}
}
