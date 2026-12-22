using UnityEngine;
using UnityEngine.AI;

public class NMASpeedFirstPrize : MonoBehaviour
{
	public float baseTurnSpeed;

	public float baseAcceleration;

	private NavMeshAgent agent;

	private FirstPrizeScript prize;

	private DaveScript dave;

	public bool isDave;

	private void Awake()
	{
		agent = GetComponent<NavMeshAgent>();
		if (!isDave)
		{
			prize = GetComponent<FirstPrizeScript>();
			if (prize != null)
			{
				baseTurnSpeed = prize.turnSpeed;
			}
		}
		else
		{
			dave = GetComponent<DaveScript>();
			if (dave != null)
			{
				baseTurnSpeed = dave.turnSpeed;
			}
		}
		if (agent != null)
		{
			baseAcceleration = agent.acceleration;
		}
	}

	private void FixedUpdate()
	{
		float timeScale = (TimeNPC.Instance != null) ? TimeNPC.Instance.timeScale : 1f;
		float num = baseTurnSpeed * timeScale;
		if (!isDave)
		{
			if (prize != null && prize.turnSpeed != num)
			{
				prize.turnSpeed = num;
			}
		}
		else if (dave != null && dave.turnSpeed != num)
		{
			dave.turnSpeed = num;
		}
		if (agent != null)
		{
			float acceleration = baseAcceleration * timeScale;
			if (agent.acceleration != acceleration)
			{
				agent.acceleration = acceleration;
			}
		}
	}
}
