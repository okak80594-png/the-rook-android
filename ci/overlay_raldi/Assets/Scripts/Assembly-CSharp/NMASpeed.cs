using UnityEngine;
using UnityEngine.AI;

public class NMASpeed : MonoBehaviour
{
	public float baseSpeed;

	private NavMeshAgent agent;

	private void Awake()
	{
		agent = GetComponent<NavMeshAgent>();
		if (agent != null)
		{
			baseSpeed = agent.speed;
		}
	}

	private void FixedUpdate()
	{
		if (agent != null)
		{
			float timeScale = (TimeNPC.Instance != null) ? TimeNPC.Instance.timeScale : 1f;
			float num = baseSpeed * timeScale;
			if (agent.speed != num)
			{
				agent.speed = num;
			}
		}
	}
}
