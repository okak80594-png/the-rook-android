using UnityEngine;
using UnityEngine.AI;

public class HorseyScript : MonoBehaviour
{
	public Transform player;

	private NavMeshAgent agent;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public PlayerScript ps;

	public float coolDown;

	public bool db;

	private Vector3 previous;

	public GameControllerScript gc;

	private AudioSource audioDevice;

	public AudioClip aud_HorseNoCopyright;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("HorseyWanderTarget");
			wanderTarget = gameObject.transform;
		}
		previous = base.transform.position;
		Wander();
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f) Wander();
	}

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null) agent.SetDestination(wanderTarget.position);
		if (Vector3.Distance(base.transform.position, previous) > 0.01f)
		{
			previous = base.transform.position;
			if (audioDevice != null && aud_HorseNoCopyright != null && !audioDevice.isPlaying) audioDevice.Play();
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
