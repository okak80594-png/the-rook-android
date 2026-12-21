using UnityEngine.AI;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PNMScript : MonoBehaviour
{
	public bool db;
	public Transform player;
	public PlayerScript ps;
	public Slider PeanutStatus;
	public AILocationSelectorScript wanderer;
	public float coolDown;
	public float ShakinCoolDown;
	public float ClickingCool;
	private NavMeshAgent agent;
	public Animator pnmAnims;
	public bool Angered;
	public bool Shaking;
	public bool endless;
	private Vector2 oldMouseAxis;
	public float shakeProgress;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		Wander();
		ShakinCoolDown = 25f;
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (ShakinCoolDown > 0f && !Angered) ShakinCoolDown -= Time.deltaTime;
		if (Shaking)
		{
			if (PeanutStatus != null) PeanutStatus.value = shakeProgress;
			if (ClickingCool <= 0f)
			{
				if (DaldiMobileInput.PrimaryClickDown())
				{
					shakeProgress += Time.deltaTime * 14f;
					ClickingCool = 0.05f;
				}
			}
			else
			{
				ClickingCool -= Time.deltaTime;
			}
			if (shakeProgress >= 0f) shakeProgress -= Time.deltaTime;
			if (shakeProgress >= 1f)
			{
				Shaking = false;
				ShakinCoolDown = 25f;
				if (PeanutStatus != null && PeanutStatus.gameObject != null) PeanutStatus.gameObject.SetActive(false);
				if (agent != null) agent.isStopped = false;
			}
		}
	}

	private void FixedUpdate()
	{
		if (Shaking && player != null && Vector3.Distance(player.position, transform.position) > 25f)
		{
			StopShaking(true);
		}
		if (player == null)
		{
			return;
		}
		Vector3 origin = transform.position + Vector3.up * 1.5f;
		Vector3 dir = player.position - origin;
		RaycastHit hit;
		bool sees = Physics.Raycast(origin, dir, out hit, float.PositiveInfinity, LayerMask.GetMask(new string[] { "Default", "Window", "Player" })) && hit.transform != null && hit.transform.CompareTag("Player");
		if (sees && (ShakinCoolDown <= 0f || Angered))
		{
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
		if (wanderer != null && agent != null)
		{
			wanderer.GetNewTarget();
			agent.SetDestination(wanderer.transform.position);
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

	private void OnTriggerEnter(Collider col)
	{
		if (col == null || !col.CompareTag("Player"))
		{
			return;
		}
		if (ShakinCoolDown <= 0f && !Shaking && !Angered)
		{
			StartShaking();
		}
		else if (Angered)
		{
			StartCoroutine(Attack());
		}
	}

	public void StartShaking()
	{
		Shaking = true;
		if (agent != null) agent.isStopped = true;
		if (PeanutStatus != null && PeanutStatus.gameObject != null) PeanutStatus.gameObject.SetActive(true);
	}

	public void StopShaking(bool walkedAway = false)
	{
		Shaking = false;
		ShakinCoolDown = 25f;
		if (PeanutStatus != null && PeanutStatus.gameObject != null) PeanutStatus.gameObject.SetActive(false);
		if (!walkedAway)
		{
			if (agent != null) agent.isStopped = false;
		}
		else
		{
			StartCoroutine(AngerStartAnim());
		}
	}

	private IEnumerator AngerStartAnim()
	{
		if (pnmAnims != null) pnmAnims.SetBool("Angered", true);
		yield return new WaitForSeconds(1f);
		Angered = true;
		if (agent != null) agent.isStopped = false;
	}

	private IEnumerator Attack()
	{
		if (agent != null) agent.isStopped = true;
		if (pnmAnims != null) pnmAnims.SetTrigger("attack");
		if (ps != null) ps.hurt(1);
		yield return new WaitForSeconds(0.5f);
		if (!endless)
		{
			Angered = false;
			if (pnmAnims != null) pnmAnims.SetBool("Angered", false);
		}
		if (agent != null) agent.isStopped = false;
	}
}
