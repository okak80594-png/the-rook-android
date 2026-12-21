using UnityEngine;
using UnityEngine.AI;

public class OllieCutoutScript : MonoBehaviour
{
	private NavMeshAgent agent;
	private float coolDown;
	public Transform player;
	public SpriteRenderer cutoutSprite;
	public Sprite[] rareSprites;
	private Renderer renderer;
	private Camera cam;
	private Plane[] cameraFrustum;

	private void Start()
	{
		renderer = GetComponent<Renderer>();
		cam = Camera.main;
		agent = GetComponent<NavMeshAgent>();
	}

	private void OnEnable()
	{
		if (Random.Range(0, 100) <= 5 && rareSprites != null && rareSprites.Length > 0 && cutoutSprite != null)
		{
			cutoutSprite.sprite = rareSprites[Random.Range(0, rareSprites.Length)];
		}
	}

	private void Update()
	{
		if (coolDown > 0f)
		{
			coolDown -= Time.deltaTime;
			return;
		}
		if (player == null)
		{
			return;
		}
		Vector3 origin = transform.position + Vector3.up * 2f;
		Vector3 dir = player.position - transform.position;
		int mask = LayerMask.GetMask(new string[] { "Default", "Player" });
		RaycastHit hit;
		bool sees = Physics.Raycast(origin, dir, out hit, float.PositiveInfinity, mask, QueryTriggerInteraction.Ignore)
			&& hit.transform != null && hit.transform.CompareTag("Player");
		if (cam != null)
		{
			cameraFrustum = GeometryUtility.CalculateFrustumPlanes(cam);
		}
		if (renderer != null && cameraFrustum != null)
		{
			sees = sees && GeometryUtility.TestPlanesAABB(cameraFrustum, renderer.bounds);
		}
		if (agent != null)
		{
			if (sees)
			{
				agent.speed = 0f;
			}
			else
			{
				agent.speed = 40f;
				agent.SetDestination(player.position);
			}
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.transform != null && other.transform.CompareTag("Player"))
		{
			coolDown = 2.5f;
		}
	}
}
