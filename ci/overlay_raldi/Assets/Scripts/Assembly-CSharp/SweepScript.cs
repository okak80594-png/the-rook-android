using UnityEngine;
using UnityEngine.AI;

public class SweepScript : MonoBehaviour
{
	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	public float waitTime;

	public float activeTime;

	public bool active;

	private Vector3 origin;

	public AudioClip aud_Sweep;

	public AudioClip aud_Intro;

	private NavMeshAgent agent;

	private AudioSource audioDevice;

	private SubtitleManager sm;

	public Vector3 previous;

	private bool alwaysSweep;

	private float hyperSweepDelay;

	public SpriteRenderer sprite;

	public Sprite ogSprite;

	public GameControllerScript gc;

	public bool isEmo;

	private float activeTimer;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("SweepWanderTarget");
			wanderTarget = gameObject.transform;
		}
		if (sprite == null) sprite = GetComponent<SpriteRenderer>();
		if (sprite != null) ogSprite = sprite.sprite;
		origin = base.transform.position;
		previous = origin;
		activeTimer = activeTime;
		Wander();
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (active)
		{
			activeTimer -= Time.deltaTime;
			if (activeTimer <= 0f) active = false;
		}
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f && coolDown <= 0f)
		{
			if (active || alwaysSweep)
			{
				Wander();
			}
			else
			{
				GoHome();
			}
		}
		if (agent != null && agent.velocity.magnitude > 0.5f && audioDevice != null && aud_Sweep != null && !audioDevice.isPlaying)
		{
			audioDevice.PlayOneShot(aud_Sweep);
		}
	}

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null && agent.enabled) agent.SetDestination(wanderTarget.position);
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTargetHallway();
			if (agent != null) agent.SetDestination(wanderTarget.position);
			coolDown = 1f;
		}
	}

	private void GoHome()
	{
		if (agent != null) agent.SetDestination(origin);
		coolDown = 2f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Player") || other.CompareTag("NPC"))
		{
			active = true;
			activeTimer = activeTime;
			if (audioDevice != null && aud_Sweep != null) audioDevice.PlayOneShot(aud_Sweep);
			if (sm != null && aud_Sweep != null) sm.Add3DSubtitle("*Sweeping!*", aud_Sweep.length, Color.white, base.transform, audioDevice);
			if (other.CompareTag("Player"))
			{
				PlayerScript component = other.GetComponent<PlayerScript>();
				if (component != null) component.ResetGuilt("faculty", 1f, 0.25f);
			}
		}
	}
}
