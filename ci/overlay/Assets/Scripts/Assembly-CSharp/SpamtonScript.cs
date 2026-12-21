using UnityEngine.AI;
using System.Collections;
using UnityEngine;

public class SpamtonScript : MonoBehaviour
{
	public bool db;
	public Transform player;
	public Transform wanderTarget;
	public AILocationSelectorScript wanderer;
	public GameControllerScript gc;
	public float coolDown;
	public float dropCoolDown;
	public float stealCoolDown;
	public GameObject coinPrefab;
	public moneyManager mm;
	public AudioSource aud;
	public AudioClip laugh;
	public AudioClip see;
	public AudioClip spambreak;
	private bool stunned;
	public Animator spamtonAnim;
	private NavMeshAgent agent;

	private void Start()
	{
		stealCoolDown = Random.Range(25f, 45f);
		dropCoolDown = Random.Range(20f, 40f);
		agent = GetComponent<NavMeshAgent>();
		if (gc != null && gc.mode == "Custom" && agent != null)
		{
			agent.speed = (float)PlayerPrefs.GetInt("spamton", 0) / 10f * 20f;
		}
		Wander();
	}

	private void Update()
	{
		if (stealCoolDown > 0f) stealCoolDown -= Time.deltaTime;
		if (dropCoolDown <= 0f)
		{
			if (coinPrefab != null)
			{
				GameObject coin = Instantiate(coinPrefab, transform.position, Quaternion.identity);
				if (coin != null)
				{
					coin.transform.position = coin.transform.position + transform.up * 2f;
					PickupScript pickup = coin.GetComponent<PickupScript>();
					if (pickup != null)
					{
						pickup.gc = gc;
						if (gc != null) pickup.player = gc.playerTransform;
					}
					dropCoolDown = Random.Range(20f, 40f);
				}
			}
		}
		else
		{
			dropCoolDown -= Time.deltaTime;
		}
		if (coolDown > 0f) coolDown -= Time.deltaTime;
	}

	private void FixedUpdate()
	{
		if (player == null)
		{
			return;
		}
		Vector3 origin = transform.position + Vector3.up * 1.5f;
		Vector3 dir = player.position - origin;
		RaycastHit hit;
		bool sees = Physics.Raycast(origin, dir, out hit, float.PositiveInfinity, LayerMask.GetMask(new string[] { "Default", "Window", "Player" })) && hit.transform != null && hit.transform.CompareTag("Player");
		if (sees && stealCoolDown <= 0f && mm != null && mm.money >= 1f)
		{
			if (!db && aud != null) aud.PlayOneShot(see);
			db = true;
			if (agent != null) agent.SetDestination(player.position);
			coolDown = 1f;
			return;
		}
		db = false;
		if (agent != null && (coolDown <= 0f || agent.velocity.magnitude < 1f))
		{
			Wander();
		}
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null && agent != null)
		{
			wanderer.GetNewTarget();
			agent.SetDestination(wanderTarget.position);
			coolDown = 1f;
		}
	}

	private void TargetPlayer()
	{
		if (player != null && agent != null)
		{
			agent.SetDestination(player.position);
			coolDown = 1f;
		}
	}

	public void OnTriggerEnter(Collider col)
	{
		if (col == null || !col.CompareTag("Player"))
		{
			return;
		}
		if (stealCoolDown > 0f || mm == null || mm.money < 1f)
		{
			return;
		}
		if (gc != null && gc.adBlocked && !stunned)
		{
			StartCoroutine(GETBLOCKEDBITCH());
			if (aud != null) aud.PlayOneShot(spambreak);
			return;
		}
		mm.money = Mathf.Clamp(Mathf.Round(mm.money * 0.5f), 0f, 5f);
		mm.updateCounter();
		Wander();
		if (aud != null) aud.PlayOneShot(laugh);
		stealCoolDown = Random.Range(25f, 40f);
	}

	public IEnumerator GETBLOCKEDBITCH()
	{
		stunned = true;
		if (agent != null) agent.isStopped = true;
		if (spamtonAnim != null) spamtonAnim.SetBool("Stunned", true);
		yield return new WaitForSeconds(10f);
		stunned = false;
		if (agent != null) agent.isStopped = false;
		if (spamtonAnim != null) spamtonAnim.SetBool("Stunned", false);
	}
}
