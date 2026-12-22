using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class TwoHeadedBaldiScript : MonoBehaviour
{
	[SerializeField]
	private GameControllerScript gc;

	[SerializeField]
	private AudioSource audioSource;

	[SerializeField]
	private AudioClip callBaldiSound;

	[SerializeField]
	private float detectionRange;

	[SerializeField]
	private float cooldownDuration;

	[SerializeField]
	private AILocationSelectorScript wanderer;

	private float callBaldiCooldown;

	private NavMeshAgent agent;

	private Transform player;

	private float lastCallTime;

	private SubtitleManager sm;

	private SpriteRenderer sprite;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		sprite = GetComponent<SpriteRenderer>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (audioSource == null) audioSource = GetComponent<AudioSource>();
		if (gc != null) player = gc.playerTransform;
		Wander();
	}

	private void Update()
	{
		if (callBaldiCooldown > 0f) callBaldiCooldown -= Time.deltaTime;
		if (IsPlayerVisible() && CanCallBaldi())
		{
			CallBaldi();
		}
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f)
		{
			Wander();
		}
	}

	private void Wander()
	{
		if (wanderer != null && agent != null)
		{
			wanderer.GetNewTarget();
			agent.SetDestination(transform.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f)));
		}
	}

	private void CallBaldi()
	{
		lastCallTime = Time.time;
		callBaldiCooldown = cooldownDuration;
		if (audioSource != null && callBaldiSound != null)
		{
			audioSource.PlayOneShot(callBaldiSound);
			if (sm != null) sm.Add3DSubtitle("*Calling Baldi!*", callBaldiSound.length, Color.white, base.transform, audioSource);
		}
		if (gc != null) gc.Hear(base.transform.position, 1f);
		StartCoroutine(WaitForPlayerToStopLooking());
	}

	private IEnumerator WaitForPlayerToStopLooking()
	{
		yield return new WaitForSeconds(1f);
	}

	private bool IsPlayerVisible()
	{
		if (player == null) return false;
		return Vector3.Distance(base.transform.position, player.position) <= detectionRange;
	}

	private bool CanCallBaldi()
	{
		return callBaldiCooldown <= 0f && Time.time - lastCallTime >= cooldownDuration;
	}
}
