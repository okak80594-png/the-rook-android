using UnityEngine;
using UnityEngine.AI;

public class PacmanScript : MonoBehaviour
{
	public bool db;

	public bool chasing;

	public Transform player;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	private NavMeshAgent agent;

	private AudioSource audioDevice;

	public GameControllerScript gc;

	public bool antiHearing;

	public float antiHearingTime;

	public Animator Baldicator;

	public float currentPriority;

	private SubtitleManager sm;

	public PlayerScript ps;

	public Vector3 locationOfSound;

	public GameObject oldPacman;

	public GameObject newPacman;

	public bool goingToSound;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("PacmanWanderTarget");
			wanderTarget = gameObject.transform;
		}
		Wander();
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (antiHearingTime > 0f)
		{
			antiHearingTime -= Time.deltaTime;
			if (antiHearingTime <= 0f) antiHearing = false;
		}
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f && coolDown <= 0f)
		{
			goingToSound = false;
			chasing = false;
			Wander();
		}
	}

	private void LateUpdate()
	{
		bool flag = player != null && Vector3.Distance(base.transform.position, player.position) < 30f;
		if (oldPacman != null) oldPacman.SetActive(!flag);
		if (newPacman != null) newPacman.SetActive(flag);
	}

	private void FixedUpdate()
	{
		if (!antiHearing && player != null && !goingToSound)
		{
			Vector3 direction = player.position - base.transform.position;
			RaycastHit hitInfo;
			if (Physics.Raycast(base.transform.position, direction, out hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.CompareTag("Player"))
			{
				TargetPlayer();
			}
		}
	}

	private void Wander()
	{
		chasing = false;
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTargetHallway();
			if (agent != null) agent.SetDestination(wanderTarget.position);
		}
		coolDown = 1f;
	}

	public void TargetPlayer()
	{
		chasing = true;
		goingToSound = false;
		if (player != null && agent != null) agent.SetDestination(player.position);
		coolDown = 0.5f;
	}

	public void Hear(Vector3 soundLocation, float priority)
	{
		if (antiHearing || priority < currentPriority) return;
		currentPriority = priority;
		locationOfSound = soundLocation;
		goingToSound = true;
		chasing = false;
		if (agent != null) agent.SetDestination(soundLocation);
	}

	public void ActivateAntiHearing(float t)
	{
		antiHearing = true;
		antiHearingTime = t;
		goingToSound = false;
		Wander();
	}
}
