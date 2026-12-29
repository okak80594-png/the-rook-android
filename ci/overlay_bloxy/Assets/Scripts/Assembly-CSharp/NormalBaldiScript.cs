using UnityEngine;
using UnityEngine.AI;

public class NormalBaldiScript : MonoBehaviour
{
	public float baseTime = 2f;
	public float speed = 5f;
	public float timeToMove = 2f;
	public float baldiAnger;
	public float baldiTempAnger;
	public float baldiWait;
	public float baldiSpeedScale = 1f;
	private float moveFrames;
	private float currentPriority;
	public float antiHearingTime;
	public float vibrationDistance = 20f;
	public float angerRate = 1f;
	public float angerRateRate;
	public float angerFrequency;
	public float timeToAnger;
	public bool antiHearing;
	public bool db;
	public bool endless;
	public Transform player;
	public Transform wanderTarget;
	public AILocationSelectorScript wanderer;
	private AudioSource baldiAudio;
	public AudioClip slap;
	public AudioClip[] speech;
	public Animator baldiAnimator;
	public Animator BloxyCator;
	public float coolDown;
	private Vector3 previous;
	private bool rumble;
	private NavMeshAgent agent;
	private float repathTimer;
	private Vector3 heardTarget;
	private float heardTimer;
	private PlayerScript playerScript;
	private float soundTimer;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
		baldiAudio = GetComponent<AudioSource>();
		if (baldiAnimator == null) baldiAnimator = GetComponent<Animator>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		GameControllerScript gc = GameControllerScript.Instance;
		if (player == null && gc != null) player = gc.playerTransform;
		if (baseTime <= 0f) baseTime = 2f;
		if (speed <= 0f) speed = 5f;
		if (baldiSpeedScale <= 0f) baldiSpeedScale = 1f;
		if (timeToMove <= 0f) timeToMove = baseTime;
		previous = transform.position;
		agent.enabled = true;
		EnsureOnNavMesh();
	}

	private void EnsureOnNavMesh()
	{
		if (agent == null || !agent.enabled) return;
		if (agent.isOnNavMesh) return;
		NavMeshHit hit;
		if (NavMesh.SamplePosition(transform.position, out hit, 12f, NavMesh.AllAreas))
		{
			agent.Warp(hit.position);
		}
	}

	private void Update()
	{
		if (db) return;
		GameControllerScript gc = GameControllerScript.Instance;
		if (gc == null || gc.gamePaused || gc.learningActive || gc.gameOver) return;
		if (player == null) player = gc.playerTransform;
		if (player == null) return;
		if (playerScript == null) playerScript = player.GetComponent<PlayerScript>();
		if (antiHearingTime > 0f)
		{
			antiHearingTime -= Time.deltaTime;
			antiHearing = antiHearingTime > 0f;
		}
		if (agent == null || !agent.enabled) return;
		if (!agent.isOnNavMesh)
		{
			EnsureOnNavMesh();
			if (!agent.isOnNavMesh) return;
		}
		Move();
	}

	private void FixedUpdate()
	{
	}

	private void Wander()
	{
		if (wanderer == null || agent == null || !agent.isOnNavMesh) return;
		Vector3 t = wanderer.GetNewTarget();
		if (t != Vector3.zero) agent.SetDestination(t);
	}

	private bool ShouldChase()
	{
		GameControllerScript gc = GameControllerScript.Instance;
		if (gc == null || player == null) return false;
		if (gc.spoopMode || gc.finaleMode) return true;
		if (gc.notebooks >= Mathf.Max(1, gc.notebooksBeforeStart)) return true;
		return Vector3.Distance(transform.position, player.position) < 24f;
	}

	public void TargetPlayer()
	{
		heardTimer = 6f;
		if (player != null) heardTarget = player.position;
	}

	private void Move()
	{
		GameControllerScript gc = GameControllerScript.Instance;
		if (gc == null || player == null) return;
		float distToPlayer = Vector3.Distance(transform.position, player.position);
		Vector3 destination;
		if (heardTimer > 0f)
		{
			heardTimer -= Time.deltaTime;
			destination = heardTarget;
		}
		else if (ShouldChase())
		{
			destination = player.position;
		}
		else
		{
			repathTimer -= Time.deltaTime;
			if (repathTimer <= 0f || wanderTarget == null)
			{
				repathTimer = 3f;
				if (wanderer != null)
				{
					Vector3 t = wanderer.GetNewTarget();
					if (t != Vector3.zero) destination = t;
					else destination = transform.position;
				}
				else
				{
					destination = transform.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
				}
			}
			else
			{
				destination = wanderTarget != null ? wanderTarget.position : transform.position;
			}
		}
		float rawSpeed = (speed > 0f ? speed : 5f) * (baldiSpeedScale > 0f ? baldiSpeedScale : 1f);
		float baseSpeed = Mathf.Clamp(rawSpeed, 2.5f, 8.5f);
		float angerBoost = 1f + baldiAnger * 0.12f + baldiTempAnger * 0.08f;
		agent.speed = Mathf.Clamp(baseSpeed * angerBoost, 2.5f, 14f);
		agent.SetDestination(destination);
		bool moving = agent.velocity.sqrMagnitude > 0.04f || (destination - transform.position).sqrMagnitude > 0.25f;
		soundTimer -= Time.deltaTime;
		if (moving && soundTimer <= 0f && baldiAudio != null && slap != null)
		{
			soundTimer = 1.1f;
			baldiAudio.PlayOneShot(slap, 0.55f);
		}
		if (distToPlayer < 1.9f && Time.timeScale > 0f && playerScript != null)
		{
			playerScript.Die("Baldi");
		}
	}

	public void GetAngry(float value)
	{
		baldiAnger = Mathf.Clamp(baldiAnger + value, 0f, 10f);
	}

	public void SlowDown(float value)
	{
		baldiTempAnger = Mathf.Max(0f, baldiTempAnger - value);
		baldiAnger = Mathf.Max(0f, baldiAnger - value);
	}

	public void GetTempAngry(float value)
	{
		baldiTempAnger = Mathf.Clamp(baldiTempAnger + value, 0f, 10f);
	}

	public void Hear(Vector3 soundLocation, float priority)
	{
		if (antiHearing) return;
		heardTarget = soundLocation;
		heardTimer = Mathf.Clamp(priority * 3f, 3f, 12f);
	}

	public void ActivateAntiHearing(float t)
	{
		antiHearingTime = t;
		antiHearing = t > 0f;
	}
}
