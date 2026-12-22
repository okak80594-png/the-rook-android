using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class OppoScript : MonoBehaviour
{
	public bool chasing;

	public bool db;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public Transform player;

	public PlayerScript ps;

	private NavMeshAgent agent;

	private SubtitleManager sm;

	public Vector3 locationOfSound;

	public bool goingToSound;

	public GameControllerScript gc;

	public float currentPriority;

	public bool antiHearing;

	public float antiHearingTime;

	public float coolDown;

	public bool allKnowing;

	private Animator shitass;

	public float walkSpeed;

	public float runSpeed;

	public bool debugRun;

	private AudioSource audioDevice;

	public AudioClip[] aud_Spammer;

	public float barTimer;

	public int currentBar;

	private HashSet<int> playedBars;

	public AudioSource musicSource;

	private bool Running => false;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		shitass = GetComponent<Animator>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("OppoWanderTarget");
			wanderTarget = gameObject.transform;
		}
		playedBars = new HashSet<int>();
		if (walkSpeed <= 0f) walkSpeed = 5f;
		if (runSpeed <= 0f) runSpeed = 10f;
		if (musicSource == null) musicSource = audioDevice;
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
		barTimer += Time.deltaTime;
		if (barTimer >= 1f)
		{
			barTimer -= 1f;
			currentBar++;
			HandleVoicelineBar(currentBar);
		}
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f && coolDown <= 0f)
		{
			goingToSound = false;
			chasing = false;
			Wander();
		}
		if (agent != null) agent.speed = (chasing || allKnowing) ? runSpeed : walkSpeed;
	}

	private void FixedUpdate()
	{
		if (allKnowing && player != null && agent != null)
		{
			TargetPlayer();
		}
		else if (!antiHearing && player != null && !goingToSound)
		{
			Vector3 direction = player.position - base.transform.position;
			RaycastHit hitInfo;
			if (Physics.Raycast(base.transform.position, direction, out hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.CompareTag("Player") && direction.magnitude < 35f)
			{
				TargetPlayer();
			}
		}
	}

	private void HandleVoicelineBar(int bar)
	{
		if (aud_Spammer == null || aud_Spammer.Length == 0 || audioDevice == null) return;
		if (playedBars == null) playedBars = new HashSet<int>();
		if (!playedBars.Contains(bar))
		{
			playedBars.Add(bar);
			AudioClip clip = aud_Spammer[Random.Range(0, aud_Spammer.Length)];
			if (clip != null) audioDevice.PlayOneShot(clip);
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
	}

	public void ActivateAntiHearing(float t)
	{
		antiHearing = true;
		antiHearingTime = t;
		goingToSound = false;
		Wander();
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
}
