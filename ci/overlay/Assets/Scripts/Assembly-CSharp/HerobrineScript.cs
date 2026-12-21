using UnityEngine;
using UnityEngine.AI;

public class HerobrineScript : MonoBehaviour
{
	public AILocationSelectorScript wanderer;
	public PlayerScript ps;
	private NavMeshAgent agent;
	private Renderer renderer;
	private Camera cam;
	private Plane[] cameraFrustum;
	public float wait = 30f;
	public float seeTimer = 1f;
	public float speed = 100f;
	public bool chasing;

	private void Start()
	{
		renderer = GetComponent<Renderer>();
		cam = Camera.main;
		agent = GetComponent<NavMeshAgent>();
		if (agent != null)
		{
			agent.speed = 0f;
		}
	}

	private void Update()
	{
		if (ps == null || ps.transform == null)
		{
			return;
		}
		if (agent != null)
		{
			agent.SetDestination(ps.transform.position);
		}
		if (wait > 0f)
		{
			wait -= Time.deltaTime;
		}
		else if (!chasing)
		{
			Teleport();
		}
		if (ps == null || ps.transform == null)
		{
			return;
		}
		Vector3 playerPos = ps.transform.position;
		Vector3 dir = playerPos - transform.position;
		int mask = LayerMask.GetMask(new string[] { "Default", "Player" });
		RaycastHit hit;
		bool ray = Physics.Raycast(transform.position + Vector3.up * 2f, dir, out hit, float.PositiveInfinity, mask, QueryTriggerInteraction.Ignore);
		cameraFrustum = GeometryUtility.CalculateFrustumPlanes(cam);
		bool visible = renderer != null && GeometryUtility.TestPlanesAABB(cameraFrustum, renderer.bounds) && ray && hit.transform != null && hit.transform.CompareTag("Player");
		if (visible)
		{
			if (seeTimer <= 0f)
			{
				if (agent != null)
				{
					agent.speed = speed;
				}
				chasing = true;
			}
			else
			{
				seeTimer -= Time.deltaTime;
				chasing = false;
			}
		}
		else
		{
			seeTimer = 1f;
		}
	}

	private void OnTriggerEnter(Collider col)
	{
		if (col != null && col.CompareTag("Player"))
		{
			if (ps != null)
			{
				ps.hurt(1);
			}
			Teleport();
		}
	}

	public void Teleport()
	{
		if (wanderer != null)
		{
			wanderer.GetNewTarget();
			transform.position = wanderer.transform.position;
		}
		if (agent != null)
		{
			agent.speed = 0f;
		}
		seeTimer = 1f;
		wait = 30f;
		chasing = false;
	}
}
