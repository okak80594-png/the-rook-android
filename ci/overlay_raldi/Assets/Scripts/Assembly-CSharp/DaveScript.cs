using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class DaveScript : MonoBehaviour
{
	public float debug;

	public float turnSpeed;

	public float str;

	public float angleDiff;

	public float normSpeed;

	public float fastSpeed;

	public float currentSpeed;

	public float acceleration;

	public float normSpeedTemp;

	public float fastSpeedTemp;

	public float accelerationTemp;

	public float turnSpeedTemp;

	public float speed;

	public float autoBrakeCool;

	public float crazyTime;

	public float coolDown;

	private float prevSpeed;

	public bool playerSeen;

	public Transform player;

	public AudioClip[] aud_Found;

	public AudioClip[] aud_Lost;

	public AudioClip aud_Hammer;

	public AudioClip aud_Virus;

	public AudioClip audBang;

	public AudioSource audioDevice;

	public AudioSource motorAudio;

	private NavMeshAgent agent;

	public GameControllerScript gc;

	public bool autoBraking;

	public bool atSlamSpeed;

	private SubtitleManager sm;

	public float currentPriority;

	public bool chasing;

	public bool db;

	public AudioClip[] praise;

	public LipSync lipSync;

	public bool praising;

	public float stopTime;

	public bool closeToDave;

	public AudioClip whoosh;

	public bool whooshSoundPlayed;

	private CapsuleCollider daveCollider;

	private float defaultColliderRadius;

	public AudioClip metal;

	public AudioSource daveSFX;

	public float pizzaTime;

	public float pizzaCooldown;

	public bool eatingPizza;

	public Animator daveAnimator;

	public AudioClip aud_Pizza;

	public AudioClip aud_YUM;

	public AudioClip[] aud_Chomp;

	public AudioClip aud_PIZZA;

	public float angerRate;

	public float angerRateRate;

	public float angerFrequency;

	public float timeToAnger;

	public bool endless;

	public float endlessSpeedMultiplier;

	public GameObject bang;

	public HudGaugeManager sg;

	private void Awake()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		daveCollider = GetComponent<CapsuleCollider>();
		if (audioDevice == null) audioDevice = GetComponentInChildren<AudioSource>();
		if (sm == null) sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (gc != null)
		{
			if (player == null) player = gc.playerTransform;
			if (gc.wanderer == null) gc.wanderer = FindObjectOfType<AILocationSelectorScript>();
		}
		if (player == null)
		{
			PlayerScript ps = FindObjectOfType<PlayerScript>();
			if (ps != null) player = ps.transform;
		}
		if (daveCollider != null) defaultColliderRadius = daveCollider.radius;
		if (PlayerPrefs.GetInt("SilentSlap", 0) == 1)
		{
			if (audioDevice != null) audioDevice.volume = 0f;
			if (daveSFX != null) daveSFX.volume = 0f;
		}
		normSpeedTemp = normSpeed;
		fastSpeedTemp = fastSpeed;
		accelerationTemp = acceleration;
		turnSpeedTemp = turnSpeed;
		currentSpeed = normSpeed;
		coolDown = 1f;
		pizzaTime = 0f;
		pizzaCooldown = 0f;
		if (daveAnimator == null) daveAnimator = GetComponent<Animator>();
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (pizzaCooldown > 0f) pizzaCooldown -= Time.deltaTime;
		if (pizzaTime > 0f) pizzaTime -= Time.deltaTime;
		if (stopTime > 0f) stopTime -= Time.deltaTime;
		if (crazyTime > 0f) crazyTime -= Time.deltaTime;
		if (autoBrakeCool > 0f) autoBrakeCool -= Time.deltaTime;
		if (praising) return;
		if (eatingPizza)
		{
			if (agent != null && agent.enabled) agent.speed = 0f;
			return;
		}
		if (endless)
		{
			if (timeToAnger > 0f)
			{
				timeToAnger -= Time.deltaTime;
			}
			else
			{
				timeToAnger = Mathf.Max(1f, angerFrequency);
				MakeAngrier(angerRate, angerRate, angerRateRate, 1f);
				angerRate += angerRateRate;
			}
		}
		if (endless && endlessSpeedMultiplier > 0f)
		{
			currentSpeed = Mathf.Min(normSpeed * endlessSpeedMultiplier, Mathf.Max(normSpeed, 20f));
			if (agent != null) agent.speed = Mathf.Max(agent.speed, currentSpeed);
		}
		if (closeToDave && player != null && !playerSeen && coolDown <= 0f)
		{
			playerSeen = true;
			TargetPlayer();
		}
		if (agent != null && agent.enabled && agent.velocity.magnitude > 0.1f)
		{
			Vector3 look = agent.velocity;
			look.y = 0f;
			if (look.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.LookRotation(look, Vector3.up);
			}
		}
		if (daveAnimator != null)
		{
			daveAnimator.SetBool("chasing", chasing && !praising && !eatingPizza);
		}
	}

	private void FixedUpdate()
	{
		if (agent == null || !agent.enabled || player == null) return;
		if (praising || eatingPizza || stopTime > 0f)
		{
			agent.speed = 0f;
			return;
		}
		Vector3 direction = player.position - base.transform.position;
		float dist = direction.magnitude;
		bool los = false;
		RaycastHit hitInfo;
		if (Physics.Raycast(base.transform.position + Vector3.up * 2f, direction, out hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.CompareTag("Player"))
		{
			los = true;
		}
		bool nametag = gc != null && gc.player != null && gc.player.nametagActive;
		if (los && dist <= 35f && !nametag)
		{
			if (!playerSeen)
			{
				playerSeen = true;
				TargetPlayer();
				if (aud_Found != null && aud_Found.Length > 0)
				{
					PlayVoiceline(aud_Found[Random.Range(0, aud_Found.Length)], "*Dave found you!*");
				}
			}
			chasing = true;
			agent.SetDestination(player.position);
			agent.speed = Mathf.Max(agent.speed, normSpeed) + (fastSpeed - normSpeed) * 0.5f;
			agent.speed = Mathf.Min(agent.speed + acceleration * Time.fixedDeltaTime, Mathf.Max(fastSpeed, normSpeed));
			return;
		}
		if (playerSeen)
		{
			playerSeen = false;
			chasing = false;
			if (aud_Lost != null && aud_Lost.Length > 0)
			{
				PlayVoiceline(aud_Lost[Random.Range(0, aud_Lost.Length)], "*Dave lost you.*");
			}
		}
		if (agent.speed > normSpeed)
		{
			agent.speed = Mathf.MoveTowards(agent.speed, normSpeed, acceleration * Time.fixedDeltaTime);
		}
		else
		{
			agent.speed = normSpeed;
		}
		if (!agent.pathPending && agent.remainingDistance < 1.5f && coolDown <= 0f)
		{
			WanderAround();
		}
		closeToDave = dist <= 15f;
	}

	private void TargetPlayer()
	{
		if (player == null || agent == null || !agent.enabled) return;
		chasing = true;
		playerSeen = true;
		db = true;
		agent.SetDestination(player.position);
		coolDown = 1f;
		currentPriority = 0f;
		if (agent.speed < normSpeed) agent.speed = normSpeed;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Window") && agent != null && agent.velocity.magnitude > 5f)
		{
			WindowScript w = other.GetComponent<WindowScript>();
			if (w != null)
			{
				w.BreakWindow(true);
				if (audBang != null && audioDevice != null) audioDevice.PlayOneShot(audBang);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other != null && other.CompareTag("Player"))
		{
			closeToDave = false;
		}
	}

	public void Attack(int attackIndex)
	{
		if (praising || eatingPizza || stopTime > 0f) return;
		PlayerScript ps = gc != null ? gc.player : null;
		if (ps == null && player != null) ps = player.GetComponent<PlayerScript>();
		if (ps == null || ps.gameOver) return;
		if (coolDown > 0f) return;
		coolDown = 1f;
		if (aud_Hammer != null)
		{
			AudioClip hit = aud_Hammer;
			PlayVoiceline(hit, "*CLANK!*");
			if (daveSFX != null) daveSFX.PlayOneShot(hit);
			else if (audioDevice != null) audioDevice.PlayOneShot(hit);
		}
		if (bang != null) bang.SetActive(true);
		if (ps.nametagActive) return;
		ps.GameOver("Dave");
		if (gc != null) gc.GetAngry(1f);
	}

	public void Praise()
	{
		if (praising || eatingPizza) return;
		StartCoroutine(Praising());
	}

	private IEnumerator Praising()
	{
		praising = true;
		chasing = false;
		playerSeen = false;
		if (agent != null && agent.enabled) agent.speed = 0f;
		AudioClip clip = null;
		if (praise != null && praise.Length > 0) clip = praise[Random.Range(0, praise.Length)];
		if (clip != null)
		{
			PlayVoiceline(clip, "*Dave is happy!*");
			yield return new WaitForSeconds(clip.length);
		}
		else
		{
			yield return new WaitForSeconds(1f);
		}
		praising = false;
	}

	public void PlayVoiceline(AudioClip clip, string subtitle)
	{
		if (clip == null) return;
		if (audioDevice != null) audioDevice.PlayOneShot(clip);
		if (lipSync != null && lipSync.audioDevice == null) lipSync.audioDevice = audioDevice;
		if (sm != null && !string.IsNullOrEmpty(subtitle))
		{
			sm.Add3DSubtitle(subtitle, clip.length > 0f ? clip.length : 2f, Color.white, base.transform, audioDevice);
		}
	}

	public void MakeAngrier(float speedMod, float fastSpeedMod, float accelerationMod, float turnSpeedMod)
	{
		speedMod = Mathf.Max(0f, speedMod);
		fastSpeedMod = Mathf.Max(0f, fastSpeedMod);
		normSpeed += speedMod;
		fastSpeed += fastSpeedMod;
		acceleration = Mathf.Max(0.5f, acceleration + Mathf.Max(0f, accelerationMod));
		turnSpeed = Mathf.Max(0.5f, turnSpeed + Mathf.Max(0f, turnSpeedMod));
		normSpeedTemp = normSpeed;
		fastSpeedTemp = fastSpeed;
		accelerationTemp = acceleration;
		turnSpeedTemp = turnSpeed;
		if (agent != null)
		{
			agent.speed = Mathf.Max(agent.speed, normSpeed);
			agent.acceleration = Mathf.Max(agent.acceleration, acceleration);
		}
		angerRate += 0.01f;
	}

	public void MakeTempAngrier(float speedMod, float fastSpeedMod, float accelerationMod, float turnSpeedMod)
	{
		normSpeedTemp += speedMod;
		fastSpeedTemp += fastSpeedMod;
		accelerationTemp += accelerationMod;
		turnSpeedTemp += turnSpeedMod;
		if (normSpeedTemp < 1f) normSpeedTemp = 1f;
		if (fastSpeedTemp < normSpeedTemp) fastSpeedTemp = normSpeedTemp;
		if (agent != null) agent.speed = Mathf.Max(agent.speed, normSpeedTemp);
	}

	public IEnumerator Pizza()
	{
		if (eatingPizza) yield break;
		eatingPizza = true;
		chasing = false;
		playerSeen = false;
		if (agent != null && agent.enabled) agent.speed = 0f;
		if (daveAnimator != null) daveAnimator.SetTrigger("eat");
		if (aud_PIZZA != null && audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_PIZZA);
			if (sm != null) sm.Add3DSubtitle("*Pizza time!*", aud_PIZZA.length, Color.white, base.transform, audioDevice);
		}
		float t = pizzaTime > 0f ? pizzaTime : 5f;
		float chompTimer = 0.4f;
		while (t > 0f)
		{
			t -= Time.deltaTime;
			chompTimer -= Time.deltaTime;
			if (chompTimer <= 0f)
			{
				chompTimer = 0.4f;
				if (aud_Chomp != null && aud_Chomp.Length > 0 && audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_Chomp[Random.Range(0, aud_Chomp.Length)]);
				}
			}
			yield return null;
		}
		if (aud_YUM != null && audioDevice != null) audioDevice.PlayOneShot(aud_YUM);
		eatingPizza = false;
		pizzaCooldown = 10f;
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Player"))
		{
			closeToDave = true;
			if ((chasing || playerSeen) && !praising && !eatingPizza && !(gc != null && gc.player != null && gc.player.nametagActive))
			{
				Attack(0);
			}
		}
	}
	private void WanderAround()
	{
		if (agent == null || !agent.enabled) return;
		if (gc != null && gc.wanderer != null && gc.wanderTarget != null)
		{
			gc.wanderer.GetNewTargetHallway();
			agent.SetDestination(gc.wanderTarget.position);
		}
		else if (gc != null && gc.wanderer != null)
		{
			gc.wanderer.GetNewTargetHallway();
			Vector3 p = gc.wanderer.transform.position;
			agent.SetDestination(p);
		}
		coolDown = 1.5f;
	}

}
