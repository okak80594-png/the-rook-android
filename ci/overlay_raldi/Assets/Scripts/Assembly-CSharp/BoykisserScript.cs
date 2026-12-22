using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class BoykisserScript : MonoBehaviour
{
	public bool active;

	public bool db;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	public RawImage screen;

	public Texture[] boykisserImages;

	public float flashTimer;

	public Animator flash;

	public float meowTimer;

	public AudioClip[] aud_Meow;

	public AudioClip aud_mrrp;

	private AudioSource audioDevice;

	private SubtitleManager sm;

	private NavMeshAgent agent;

	public PlayerScript ps;

	public Transform player;

	public float boykissingCooldown;

	private float defaultBoykissingCooldown;

	public float boykissingTime;

	private float defaultBoykissingTime;

	public AudioSource vineBoomSource;

	public AudioSource musicSource;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		agent = GetComponent<NavMeshAgent>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && ps != null) player = ps.transform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("BoykisserWanderTarget");
			wanderTarget = gameObject.transform;
		}
		defaultBoykissingCooldown = boykissingCooldown;
		defaultBoykissingTime = boykissingTime;
		Wander();
	}

	private void Update()
	{
		if (boykissingCooldown > 0f) boykissingCooldown -= Time.deltaTime;
		if (meowTimer > 0f) meowTimer -= Time.deltaTime;
		if (flashTimer > 0f) flashTimer -= Time.deltaTime;
		if (active)
		{
			boykissingTime -= Time.deltaTime;
			if (boykissingTime <= 0f)
			{
				active = false;
				boykissingCooldown = defaultBoykissingCooldown;
				if (flash != null) flash.SetBool("Flash", false);
			}
		}
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f) Wander();
		if (audioDevice != null && meowTimer <= 0f && aud_Meow != null && aud_Meow.Length > 0)
		{
			meowTimer = Random.Range(5f, 12f);
			audioDevice.PlayOneShot(aud_Meow[Random.Range(0, aud_Meow.Length)]);
		}
	}

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null) agent.SetDestination(wanderTarget.position);
	}

	private void TargetPlayer()
	{
		if (player != null && agent != null) agent.SetDestination(player.position);
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTarget();
			if (agent != null) agent.SetDestination(wanderTarget.position);
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || active || boykissingCooldown > 0f) return;
		Activate();
	}

	private void Activate()
	{
		active = true;
		boykissingTime = defaultBoykissingTime;
		FlashImage();
		if (audioDevice != null && aud_mrrp != null) audioDevice.PlayOneShot(aud_mrrp);
		if (vineBoomSource != null) vineBoomSource.Play();
		if (musicSource != null) musicSource.Play();
		if (ps != null) ps.ResetGuilt("boykisser", 0.5f, 0.25f);
	}

	private void FlashImage()
	{
		if (screen == null) return;
		if (boykisserImages != null && boykisserImages.Length > 0)
		{
			screen.texture = boykisserImages[Random.Range(0, boykisserImages.Length)];
		}
		if (flash != null) flash.SetTrigger("Flash");
		flashTimer = 1f;
	}
}
