using UnityEngine;
using UnityEngine.AI;

public class BaldiScript : MonoBehaviour
{
	public float EndlessSpeedOverTime;
	public bool db;
	public float baseTime = 2f;
	public float speed = 5f;
	public float baldiAnger;
	public float baldiTempAnger;
	public float baldiWait;
	public float baldiSpeedScale = 1f;
	public bool antiHearing;
	public float antiHearingTime;
	public float vibrationDistance = 20f;
	public float angerRate = 1f;
	public float angerRateRate;
	public float angerFrequency;
	public float timeToAnger;
	public bool endless;
	public GameObject Normal;
	public GameObject Crack;
	public Transform player;
	public AILocationSelectorScript wanderer;
	public NavMeshAgent agent;
	public AudioClip[] Runs;
	public Animator baldiAnimator;
	public Animator BloxyCator;
	public float coolDown;
	public AudioSource baldiAudio;
	private Vector3 previous;
	private float moveFrames;
	private float currentPriority;
	private bool rumble;
	private int lastSoundIndex;
	public GameControllerScript gc;
	private float repathTimer;
	private Vector3 heardTarget;
	private float heardTimer;
	private PlayerScript playerScript;
	private float soundTimer;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
		if (baldiAnimator == null) baldiAnimator = GetComponent<Animator>();
		if (baldiAudio == null) baldiAudio = GetComponent<AudioSource>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (baseTime <= 0f) baseTime = 2f;
		if (speed <= 0f) speed = 5f;
		if (baldiSpeedScale <= 0f) baldiSpeedScale = 1f;
		previous = transform.position;
		if (agent != null) agent.enabled = true;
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
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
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
		float distToPlayer = Vector3.Distance(transform.position, player.position);
		Vector3 destination = player.position;
		if (heardTimer > 0f)
		{
			heardTimer -= Time.deltaTime;
			destination = heardTarget;
		}
		else if (gc.spoopMode || gc.finaleMode || gc.notebooks >= Mathf.Max(1, gc.notebooksBeforeStart) || distToPlayer < 24f)
		{
			destination = player.position;
		}
		else
		{
			repathTimer -= Time.deltaTime;
			if (repathTimer <= 0f)
			{
				repathTimer = 3f;
				if (wanderer != null)
				{
					Vector3 t = wanderer.GetNewTarget();
					if (t != Vector3.zero) destination = t; else destination = transform.position;
				}
			}
			else
			{
				destination = transform.position;
			}
		}
		float rawSpeed = (speed > 0f ? speed : 5f) * (baldiSpeedScale > 0f ? baldiSpeedScale : 1f);
		float baseSpeed = Mathf.Clamp(rawSpeed, 2.5f, 8.5f);
		float sp = baseSpeed * (1f + baldiAnger * 0.12f + baldiTempAnger * 0.08f);
		if (endless) sp += EndlessSpeedOverTime * Time.timeSinceLevelLoad;
		agent.speed = Mathf.Clamp(sp, 2.5f, 14f);
		agent.SetDestination(destination);
		bool moving = agent.velocity.sqrMagnitude > 0.04f || (destination - transform.position).sqrMagnitude > 0.25f;
		soundTimer -= Time.deltaTime;
		if (moving && soundTimer <= 0f && Runs != null && Runs.Length > 0 && baldiAudio != null)
		{
			soundTimer = 1.5f;
			lastSoundIndex = (lastSoundIndex + 1) % Runs.Length;
			if (Runs[lastSoundIndex] != null) baldiAudio.PlayOneShot(Runs[lastSoundIndex], 0.6f);
		}
		if (distToPlayer < 1.9f && Time.timeScale > 0f && playerScript != null)
		{
			playerScript.Die("Baldi");
		}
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

	public void TargetPlayer()
	{
		heardTimer = 6f;
		if (player != null) heardTarget = player.position;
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

	private void PlayRunSound(int index)
	{
		if (baldiAudio != null && Runs != null && Runs.Length > 0 && index >= 0 && index < Runs.Length && Runs[index] != null)
		{
			baldiAudio.PlayOneShot(Runs[index], 0.7f);
		}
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
