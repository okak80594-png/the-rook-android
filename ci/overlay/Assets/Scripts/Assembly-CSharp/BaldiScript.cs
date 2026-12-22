using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class BaldiScript : MonoBehaviour
{
	public bool db;

	public float baseTime;

	public float speed;

	public float timeToMove;

	public float baldiAnger;

	public float baldiTempAnger;

	public float baldiWait;

	public float baldiSpeedScale;

	private float moveFrames;

	private float currentPriority;

	public bool antiHearing;

	public float antiHearingTime;

	public float vibrationDistance;

	public float angerRate;

	public float angerRateRate;

	public float angerFrequency;

	public float timeToAnger;

	public bool endless;

	public bool prime;

	public Transform player;

	public AILocationSelectorScript wanderer;

	public AudioSource baldiAudio;

	public AudioClip slap;

	public AudioClip primeSlap;

	public AudioClip parry;

	public AudioClip[] speech;

	public Animator baldiAnimator;

	public RuntimeAnimatorController primeAnimator;

	public Animator daldicator;

	public RuntimeAnimatorController primeicator;

	public float coolDown;

	private Vector3 previous;

	private bool rumble;

	private NavMeshAgent agent;

	private float ThrowDelay;

	public GameControllerScript gc;

	public GameObject projectile;

	private float sayshitcooldown;

	public void Start()
	{
		baldiAudio = GetComponent<AudioSource>();
		agent = GetComponent<NavMeshAgent>();
		timeToMove = baseTime;
		Wander();
		if (prime)
		{
			if (baldiAnimator != null)
			{
				baldiAnimator.runtimeAnimatorController = primeAnimator;
			}
			if (daldicator != null)
			{
				daldicator.runtimeAnimatorController = primeicator;
			}
			slap = primeSlap;
			sayshitcooldown = UnityEngine.Random.Range(30f, 120f);
		}
	}

	private void Update()
	{
		if (prime)
		{
			if (sayshitcooldown <= 0f)
			{
				canTalkLikeANormalPerson();
			}
			else if (gc != null && gc.notebooks >= 2)
			{
				sayshitcooldown -= Time.deltaTime;
			}
		}
		if (ThrowDelay > 0f && prime)
		{
			ThrowDelay -= Time.deltaTime;
		}
		else if (db && !prime)
		{
			StartCoroutine(Throw());
			ThrowDelay = UnityEngine.Random.Range(25f, 30f);
		}
		if (timeToMove > 0f)
		{
			timeToMove -= Time.deltaTime;
		}
		else
		{
			Vector3 pos = transform.position;
			float distSq = (pos.x - previous.x) * (pos.x - previous.x) + (pos.y - previous.y) * (pos.y - previous.y) + (pos.z - previous.z) * (pos.z - previous.z);
			if (!(distSq < 1e-10f && coolDown <= 0f))
			{
				Wander();
			}
			moveFrames = 10f;
			if (prime)
			{
				moveFrames = 50f;
			}
			timeToMove = baldiWait - baldiTempAnger;
			previous = transform.position;
			if (baldiAudio != null)
			{
				baldiAudio.PlayOneShot(slap);
			}
			if (baldiAnimator != null)
			{
				baldiAnimator.SetTrigger("slap");
			}
		}
		if (coolDown > 0f)
		{
			coolDown -= Time.deltaTime;
		}
		if (baldiTempAnger > 0f)
		{
			baldiTempAnger -= Time.deltaTime * 0.02f;
		}
		else
		{
			baldiTempAnger = 0f;
		}
		if (antiHearingTime > 0f)
		{
			antiHearingTime -= Time.deltaTime;
		}
		else
		{
			antiHearing = false;
		}
		if (endless)
		{
			if (timeToAnger <= 0f)
			{
				timeToAnger = angerFrequency;
				float rate = angerRate;
				if (PlayerPrefs.GetInt("Hard") == 1)
				{
					rate *= 1.3f;
				}
				baldiAnger += rate;
				if (baldiAnger < 0.5f)
				{
					baldiAnger = 0.5f;
				}
				baldiWait = (-3f * baldiAnger) / (1f + baldiAnger) + 3f;
				angerRate += angerRateRate;
			}
			else
			{
				timeToAnger -= Time.deltaTime;
			}
		}
	}

	private void FixedUpdate()
	{
		if (agent != null)
		{
			if (moveFrames > 0f)
			{
				moveFrames -= 1f;
				agent.speed = speed;
			}
			else
			{
				agent.speed = 0f;
			}
		}
		if (player == null || agent == null)
		{
			return;
		}
		string[] layerNames = prime ? new string[2] { "Default", "Player" } : new string[3] { "Default", "Window", "Player" };
		int mask = LayerMask.GetMask(layerNames);
		Vector3 origin = transform.position + Vector3.up * 2f;
		Vector3 target = player.position + Vector3.up * 1.5f;
		Vector3 dir = target - origin;
		RaycastHit hit;
		if (Physics.Raycast(origin, dir.normalized, out hit, 1000f, mask) && hit.transform != null && hit.transform.CompareTag("Player"))
		{
			db = true;
			agent.SetDestination(player.position);
			coolDown = 1f;
			currentPriority = 0f;
		}
		else
		{
			db = false;
		}
	}

	private void Wander()
	{
		if (wanderer != null)
		{
			wanderer.GetNewTarget();
			if (agent != null)
			{
				agent.SetDestination(wanderer.transform.position);
			}
		}
		coolDown = 1f;
		currentPriority = 0f;
	}

	public void TargetPlayer()
	{
		if (player != null && agent != null)
		{
			agent.SetDestination(player.position);
		}
		coolDown = 1f;
		currentPriority = 0f;
	}

	private void Move()
	{
	}

	private void canTalkLikeANormalPerson()
	{
		if (sayshitcooldown <= 0f)
		{
			if (speech != null && speech.Length > 0 && baldiAudio != null)
			{
				int idx = UnityEngine.Random.Range(0, speech.Length);
				if (idx < speech.Length)
				{
					baldiAudio.PlayOneShot(speech[idx]);
				}
				sayshitcooldown = UnityEngine.Random.Range(60f, 120f);
			}
		}
		else if (gc != null && gc.notebooks >= 2)
		{
			sayshitcooldown -= Time.deltaTime;
		}
	}

	public void GetAngry(float value)
	{
		if (PlayerPrefs.GetInt("Hard") == 1)
		{
			value *= 1.3f;
		}
		baldiAnger += value;
		if (baldiAnger < 0.5f)
		{
			baldiAnger = 0.5f;
		}
		baldiWait = (-3f * baldiAnger) / (1f + baldiAnger) + 3f;
	}

	public void GetTempAngry(float value)
	{
		if (PlayerPrefs.GetInt("Hard") == 1)
		{
			value *= 1.3f;
		}
		baldiTempAnger += value;
	}

	public void Hear(Vector3 soundLocation, float priority)
	{
		if (antiHearing)
		{
			if (daldicator != null)
			{
				daldicator.SetTrigger("DontSee");
			}
			return;
		}
		if (priority < currentPriority)
		{
			return;
		}
		if (daldicator != null)
		{
			daldicator.SetTrigger("see");
		}
		if (agent != null)
		{
			agent.SetDestination(soundLocation);
		}
		currentPriority = priority;
	}

	public void ActivateAntiHearing(float t)
	{
		Wander();
		antiHearingTime = t;
		antiHearing = true;
	}

	public IEnumerator Throw()
	{
		if (agent != null)
		{
			agent.isStopped = true;
		}
		if (baldiAnimator != null)
		{
			baldiAnimator.SetTrigger("throw");
		}
		yield return new WaitForSeconds(0.5f);
		if (baldiAnimator != null)
		{
			baldiAnimator.SetTrigger("throwEnd");
		}
		if (player != null)
		{
			transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
			if (projectile != null)
			{
				GameObject obj = Instantiate(projectile, transform.position + Vector3.up * 4f, transform.rotation);
				daldiPrimeRulerThrowScript ruler = obj.GetComponent<daldiPrimeRulerThrowScript>();
				if (ruler != null)
				{
					ruler.player = player;
				}
				obj.name = "ruler";
			}
		}
		if (agent != null)
		{
			agent.isStopped = false;
		}
	}
}
