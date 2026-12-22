using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class BlockyScript : MonoBehaviour
{
	public bool db;

	public Transform player;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	private NavMeshAgent agent;

	public GameControllerScript gc;

	private AudioSource audioDevice;

	public AudioClip aud_ForAPrank;

	public AudioClip aud_Laughing;

	private SubtitleManager sm;

	public float stealItemCooldown;

	public bool chasing;

	public Animator animator;

	private bool isPranking;

	public PlayerScript ps;

	public SpriteRenderer itemSprite;

	private Sprite itemSpriteDefault;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		animator = GetComponent<Animator>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("BlockyWanderTarget");
			wanderTarget = gameObject.transform;
		}
		if (itemSprite != null) itemSpriteDefault = itemSprite.sprite;
		Wander();
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (stealItemCooldown > 0f) stealItemCooldown -= Time.deltaTime;
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f && coolDown <= 0f && !isPranking)
		{
			Wander();
		}
	}

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null) agent.SetDestination(wanderTarget.position);
	}

	private IEnumerator ForAPrankSequence()
	{
		isPranking = true;
		if (audioDevice != null && aud_ForAPrank != null)
		{
			audioDevice.PlayOneShot(aud_ForAPrank);
			if (sm != null) sm.Add3DSubtitle("*For a prank!*", aud_ForAPrank.length, Color.white, base.transform, audioDevice);
		}
		yield return new WaitForSeconds(1f);
		if (audioDevice != null && aud_Laughing != null) audioDevice.PlayOneShot(aud_Laughing);
		if (animator != null) animator.SetTrigger("Prank");
		isPranking = false;
		stealItemCooldown = 10f;
		Wander();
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
		chasing = true;
		if (player != null && agent != null) agent.SetDestination(player.position);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || isPranking || stealItemCooldown > 0f) return;
		StartCoroutine(ForAPrankSequence());
	}
}
