using UnityEngine;
using UnityEngine.AI;

public class FirstPrizeScript : MonoBehaviour
{
	public float debug;

	public GameControllerScript gc;

	public float turnSpeed;

	public float str;

	public float angleDiff;

	public float normSpeed;

	public float runSpeed;

	public float currentSpeed;

	public float acceleration;

	public float speed;

	public float autoBrakeCool;

	public float crazyTime;

	public Quaternion targetRotation;

	public float coolDown;

	private float prevSpeed;

	public bool playerSeen;

	public bool hugAnnounced;

	public AILocationSelectorScript wanderer;

	public Transform player;

	public Transform wanderTarget;

	public AudioClip[] aud_Found;

	public AudioClip[] aud_Lost;

	public AudioClip[] aud_Hug;

	public AudioClip[] aud_Random;

	public AudioClip audBang;

	public AudioSource audioDevice;

	public AudioSource motorAudio;

	private NavMeshAgent agent;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		coolDown = 1f;
		Wander();
		if (gc != null && gc.mode == "custom" && agent != null)
		{
			float scale = (float)PlayerPrefs.GetInt("ralsei", 0) / 10f;
			agent.acceleration = agent.acceleration * scale;
			normSpeed *= scale;
			runSpeed *= scale;
		}
	}

	private void Update()
	{
		if (coolDown > 0f)
		{
			coolDown -= Time.deltaTime;
		}
		if (agent == null)
		{
			return;
		}
		float eulerY = transform.eulerAngles.y;
		Vector3 steering = agent.steeringTarget;
		Vector3 pos = transform.position;
		float targetYaw = Mathf.Atan2(steering.x - pos.x, steering.z - pos.z) * 57.29578f;
		float diff = targetYaw - eulerY;
		diff -= Mathf.Floor(diff / 360f) * 360f;
		if (diff < 0f)
		{
			diff = 0f;
		}
		else if (diff > 360f)
		{
			diff = 360f;
		}
		if (diff > 180f)
		{
			diff -= 360f;
		}
		angleDiff = diff;
		if (crazyTime > 0f)
		{
			agent.speed = 0f;
			transform.Rotate(new Vector3(0f, Time.deltaTime * 180f, 0f));
			crazyTime -= Time.deltaTime;
		}
		else if (Mathf.Abs(angleDiff) >= 5f)
		{
			float sign = (angleDiff >= 0f) ? 1f : -1f;
			transform.Rotate(new Vector3(0f, sign * turnSpeed * Time.deltaTime, 0f));
			agent.speed = 0f;
		}
		else
		{
			Vector3 target = new Vector3(steering.x, pos.y, steering.z);
			transform.LookAt(target);
			agent.speed = currentSpeed;
		}
		float velMag = agent.velocity.magnitude;
		if (motorAudio != null)
		{
			motorAudio.pitch = (velMag + 1f) * Time.timeScale;
		}
		if (prevSpeed > 45f && velMag <= 1f)
		{
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(audBang);
			}
			if (gc != null && gc.player != null && gc.player.hugging)
			{
				gc.player.hurt(1);
			}
		}
		prevSpeed = velMag;
	}

	private void FixedUpdate()
	{
		if (player == null)
		{
			return;
		}
		Vector3 origin = transform.position;
		Vector3 dir = player.position - origin;
		RaycastHit hit;
		bool sees = Physics.Raycast(origin, dir, out hit, 1000f, 769, QueryTriggerInteraction.Ignore) && hit.transform != null && hit.transform.CompareTag("Player");
		if (sees)
		{
			if (!playerSeen && audioDevice != null && !audioDevice.isPlaying)
			{
				int idx = Mathf.RoundToInt(Random.Range(0f, 1f));
				if (aud_Found != null && idx < aud_Found.Length && audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_Found[idx]);
				}
			}
			playerSeen = true;
			if (agent != null)
			{
				agent.SetDestination(player.position);
			}
			currentSpeed = runSpeed;
			coolDown = 0.5f;
			return;
		}
		currentSpeed = normSpeed;
		if (playerSeen && coolDown <= 0f)
		{
			if (audioDevice != null && !audioDevice.isPlaying)
			{
				int idx = Mathf.RoundToInt(Random.Range(0f, 1f));
				if (aud_Lost != null && idx < aud_Lost.Length && audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_Lost[idx]);
				}
			}
			playerSeen = false;
			Wander();
			return;
		}
		if (agent != null)
		{
			float velMag = agent.velocity.magnitude;
			float distToDest = (transform.position - agent.destination).magnitude;
			if (coolDown <= 0f && distToDest < 5f && velMag <= 1f)
			{
				Wander();
			}
		}
	}

	private void Wander()
	{
		if (wanderer != null)
		{
			wanderer.GetNewTargetHallway();
		}
		if (wanderTarget != null && agent != null)
		{
			agent.SetDestination(wanderTarget.position);
		}
		hugAnnounced = false;
		int rnd = Mathf.RoundToInt(Random.Range(0f, 9f));
		if (audioDevice != null && rnd == 0 && coolDown <= 0f && !audioDevice.isPlaying)
		{
			int idx = Mathf.RoundToInt(Random.Range(0f, 1f));
			if (aud_Random != null && idx < aud_Random.Length && audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_Random[idx]);
			}
		}
		coolDown = 1f;
	}

	public void TargetPlayer()
	{
		if (player != null && agent != null)
		{
			agent.SetDestination(player.position);
		}
		coolDown = 0.5f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.tag == "Player" && audioDevice != null)
		{
			bool play = !hugAnnounced && !audioDevice.isPlaying;
			if (play)
			{
				int idx = Mathf.RoundToInt(Random.Range(0f, 1f));
				if (aud_Hug != null && idx < aud_Hug.Length && audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_Hug[idx]);
				}
				hugAnnounced = true;
			}
		}
	}

	public void GoCrazy()
	{
		crazyTime = 15f;
		if (gc != null)
		{
			SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
			if (sls != null && sls.Data != null && sls.Data.objectasks != null && sls.Data.objectasks.Length > 3 && !sls.Data.objectasks[3])
			{
				if (gc.audioDevice != null)
				{
					gc.audioDevice.PlayOneShot(gc.aud_objectaskJingle);
				}
				sls.Data.objectasks[3] = true;
				sls.Save("Save", true);
			}
		}
	}
}
