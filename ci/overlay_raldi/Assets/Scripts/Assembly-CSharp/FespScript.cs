using UnityEngine;
using UnityEngine.AI;

public class FespScript : MonoBehaviour
{
	public bool db;

	public bool playerSeen;

	public bool disappointed;

	public Animator animator;

	public Transform player;

	public PlayerScript ps;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	private NavMeshAgent agent;

	private AudioSource audioDevice;

	public GameObject explosionSprite;

	public float playCool;

	public GameControllerScript gc;

	public Transform[] windows;

	public Transform[] npcs;

	public Transform[] swingingDoors;

	public bool isTargetingAThing;

	public HudGaugeManager sg;

	public Sprite explosionGaugeSprite;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		animator = GetComponent<Animator>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("FespWanderTarget");
			wanderTarget = gameObject.transform;
		}
		if (explosionSprite != null) explosionSprite.SetActive(false);
		Wander();
	}

	private void Update()
	{
		if (playCool > 0f) playCool -= Time.deltaTime;
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f)
		{
			if (!isTargetingAThing) Wander();
		}
		playerSeen = player != null && Vector3.Distance(base.transform.position, player.position) < 15f;
	}

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null && agent.enabled) agent.SetDestination(wanderTarget.position);
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTarget();
			if (agent != null) agent.SetDestination(wanderTarget.position);
		}
	}

	private void Target(Transform target)
	{
		if (target == null) return;
		isTargetingAThing = true;
		if (agent != null) agent.SetDestination(target.position);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player")) return;
		if (playCool <= 0f)
		{
			playCool = 5f;
			if (animator != null) animator.SetTrigger("Explode");
			if (explosionSprite != null) explosionSprite.SetActive(true);
			if (sg != null && explosionGaugeSprite != null) sg.ActivateNewGauge(explosionGaugeSprite, 5f);
			if (audioDevice != null) audioDevice.Play();
			if (ps != null) ps.GameOver("Fesp");
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("Player") && playCool <= 0f)
		{
			playCool = 5f;
		}
	}
}
