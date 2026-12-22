using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class HappyHolidaysScript : MonoBehaviour
{
	public AudioSource audioSource;

	public AudioClip itemSound;

	private SubtitleManager sm;

	public bool db;

	public Transform player;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	private NavMeshAgent agent;

	public GameControllerScript gc;

	public float CooldownDuration;

	public bool IsAvailable;

	public SpriteRenderer sprite;

	public PlayerScript ps;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		sm = FindObjectOfType<SubtitleManager>();
		if (audioSource == null) audioSource = GetComponent<AudioSource>();
		if (sprite == null) sprite = GetComponent<SpriteRenderer>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("HappyHolidaysWanderTarget");
			wanderTarget = gameObject.transform;
		}
		IsAvailable = true;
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
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || !IsAvailable) return;
		IsAvailable = false;
		if (audioSource != null) audioSource.Play();
		PlayItemSound();
		if (ps != null) ps.ResetGuilt("faculty", 1f, 0.5f);
		StartCoroutine(StartCooldown());
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTarget();
			if (agent != null) agent.SetDestination(wanderTarget.position);
		}
	}

	private void TargetPlayer()
	{
		if (player != null && agent != null) agent.SetDestination(player.position);
	}

	public IEnumerator StartCooldown()
	{
		yield return new WaitForSeconds(CooldownDuration);
		IsAvailable = true;
	}

	private void PlayItemSound()
	{
		if (audioSource != null && itemSound != null)
		{
			audioSource.PlayOneShot(itemSound);
			if (sm != null) sm.Add3DSubtitle("*Holiday jingle!*", itemSound.length, Color.white, base.transform, audioSource);
		}
	}
}
