using UnityEngine;
using UnityEngine.AI;

public class PolishCowScript : MonoBehaviour
{
	private float teleportCooldown;

	private NavMeshAgent agent;

	private AudioSource audioDevice;

	public AudioClip aud_Teleport;

	public Transform player;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	public PlayerScript ps;

	[SerializeField]
	private float pee;

	private float postTeleportCooldown;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("PolishCowWanderTarget");
			wanderTarget = gameObject.transform;
		}
		Wander();
	}

	private void Update()
	{
		if (teleportCooldown > 0f) teleportCooldown -= Time.deltaTime;
		if (postTeleportCooldown > 0f) postTeleportCooldown -= Time.deltaTime;
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f) Wander();
	}

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null) agent.SetDestination(wanderTarget.position);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.CompareTag("Player") && teleportCooldown <= 0f)
		{
			teleportCooldown = 5f;
			if (audioDevice != null && aud_Teleport != null) audioDevice.PlayOneShot(aud_Teleport);
			Wander();
		}
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTarget();
			if (agent != null) agent.SetDestination(wanderTarget.position);
		}
	}

	public void TargetPlayer()
	{
		if (player != null && agent != null) agent.SetDestination(player.position);
	}
}
