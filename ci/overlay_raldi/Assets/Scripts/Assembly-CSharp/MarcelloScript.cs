using UnityEngine;
using UnityEngine.AI;

public class MarcelloScript : MonoBehaviour
{
	public bool db;

	public Transform player;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	private NavMeshAgent agent;

	private AudioSource audioDevice;

	public GameControllerScript gc;

	private SubtitleManager sm;

	public PlayerScript ps;

	public AudioClip aud_SomethingRash;

	public Sprite angeySprite;

	public float praiseTime;

	public GameObject ambient;

	public LipSync lipSync;

	public SpriteRenderer sprite;

	public AudioClip aud_NiceOne;

	public bool praising;

	public float anger;

	public float tempAnger;

	public float angerRate;

	public float angerRateRate;

	public float angerFrequency;

	public float timeToAnger;

	public bool endless;

	public float endlessSpeedMultiplier;

	private Sprite neutralSprite;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		if (sprite == null) sprite = GetComponent<SpriteRenderer>();
		if (sprite != null) neutralSprite = sprite.sprite;
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("MarcelloWanderTarget");
			wanderTarget = gameObject.transform;
		}
		if (ambient != null) ambient.SetActive(true);
		Wander();
	}

	private void Update()
	{
		if (praiseTime > 0f)
		{
			praiseTime -= Time.deltaTime;
			if (praiseTime <= 0f) praising = false;
		}
		if (praising) return;
		if (tempAnger > 0f) tempAnger -= Time.deltaTime * angerRate;
		anger += tempAnger * Time.deltaTime * 0.1f;
		if (anger > timeToAnger)
		{
			anger = 0f;
			TargetPlayer();
		}
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f) Wander();
	}

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null && agent.enabled && !praising) agent.SetDestination(wanderTarget.position);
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

	public void Praise()
	{
		praising = true;
		praiseTime = 3f;
		if (audioDevice != null && aud_NiceOne != null)
		{
			audioDevice.PlayOneShot(aud_NiceOne);
			if (sm != null) sm.Add3DSubtitle("*Nice one!*", aud_NiceOne.length, Color.white, base.transform, audioDevice);
		}
		if (sprite != null && neutralSprite != null) sprite.sprite = neutralSprite;
	}

	public void GetAngry(float value)
	{
		anger += value;
		if (anger > timeToAnger)
		{
			anger = 0f;
			if (endless) TargetPlayer();
		}
	}

	public void GetTempAngry(float value)
	{
		tempAnger += value;
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || praising) return;
		if (agent != null) agent.SetDestination(other.transform.position);
	}
}
