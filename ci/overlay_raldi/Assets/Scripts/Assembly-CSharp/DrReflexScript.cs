using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class DrReflexScript : MonoBehaviour
{
	public bool db;

	public bool chasing;

	public Transform player;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	private NavMeshAgent agent;

	private AudioSource audioDevice;

	public AudioClip aud_ThinkIntro;

	public AudioClip aud_ThinkLoop;

	public bool introPlayed;

	public float speedIncreaseRate;

	public GameControllerScript gc;

	public bool antiHearing;

	public float antiHearingTime;

	public Animator Baldicator;

	public float currentPriority;

	public Animator shit;

	private SubtitleManager sm;

	public PlayerScript ps;

	public Vector3 locationOfSound;

	public bool goingToSound;

	public bool away;

	private void Awake()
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
			GameObject gameObject = new GameObject("DrReflexWanderTarget");
			wanderTarget = gameObject.transform;
		}
		if (Baldicator == null) Baldicator = GetComponent<Animator>();
		if (shit == null) shit = GetComponent<Animator>();
	}

	private void OnEnable()
	{
		if (wanderer != null) Wander();
	}

	private void OnDisable()
	{
		goingToSound = false;
		chasing = false;
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (antiHearingTime > 0f)
		{
			antiHearingTime -= Time.deltaTime;
			if (antiHearingTime <= 0f) antiHearing = false;
		}
		if (audioDevice != null && aud_ThinkLoop != null && !audioDevice.isPlaying) audioDevice.PlayOneShot(aud_ThinkLoop);
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f && coolDown <= 0f)
		{
			goingToSound = false;
			chasing = false;
			Wander();
		}
	}

	private void FixedUpdate()
	{
		if (!antiHearing && player != null && !goingToSound)
		{
			Vector3 direction = player.position - base.transform.position;
			RaycastHit hitInfo;
			if (Physics.Raycast(base.transform.position, direction, out hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.CompareTag("Player") && direction.magnitude < 40f)
			{
				TargetPlayer();
				return;
			}
		}
		if (!goingToSound && !chasing && agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f && coolDown <= 0f)
		{
			Wander();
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

	private void IncreasePitchAndSpeed()
	{
		if (agent != null && speedIncreaseRate != 0f) agent.speed += speedIncreaseRate * Time.deltaTime;
		if (audioDevice != null)
		{
			audioDevice.pitch = 1.2f + Mathf.Sin(Time.time * 5f) * 0.1f;
		}
	}

	public void Hear(Vector3 soundLocation, float priority)
	{
		if (antiHearing || priority < currentPriority) return;
		currentPriority = priority;
		locationOfSound = soundLocation;
		goingToSound = true;
		chasing = false;
		if (agent != null) agent.SetDestination(soundLocation);
		if (Baldicator != null) Baldicator.SetTrigger("See");
	}

	public void ActivateAntiHearing(float t)
	{
		antiHearing = true;
		antiHearingTime = t;
		goingToSound = false;
		if (wanderer != null) Wander();
	}

	private void iiiiiiiiiii()
	{
	}

	public IEnumerator Apple()
	{
		if (agent != null) agent.speed = 0f;
		yield return new WaitForSeconds(3f);
		if (agent != null) agent.speed = 5f;
	}

	private void Opposition()
	{
		away = true;
		if (agent != null && player != null)
		{
			Vector3 vector = base.transform.position - player.position;
			agent.SetDestination(base.transform.position + vector.normalized * 10f);
		}
	}
}
