using UnityEngine;
using UnityEngine.AI;

public class PrincipalScript : MonoBehaviour
{
	public bool seesRuleBreak;

	public Transform player;

	public Vector3 OfficePos;

	public PlayerScript playerScript;

	public BaldiScript baldiScript;

	public AILocationSelectorScript wanderer;

	public DoorScript officeDoor;

	public float coolDown;

	public float timeSeenRuleBreak;

	public bool angry;

	public bool inOffice;

	[HideInInspector]
	public int detentions;

	private int[] lockTime = new int[] { 15, 30, 45, 60, 90 }; // ISIL uncertain: exact table embedded in metadata

	public AudioClip[] audTimes;

	public AudioClip[] audScolds;

	public AudioClip audDetention;

	public AudioClip audWHYWHY;

	public AudioClip aud_Whistle;

	public AudioClip aud_Delay;

	private AudioSource audioDevice;

	public AudioSource quietAudioDevice;

	private AudioQueueScript audioQueue;

	private NavMeshAgent agent;

	private RaycastHit hit;

	private Vector3 aim;

	public CharacterController cc;

	public Animator sprit;

	public GameControllerScript gc;

	private void Start()
	{
		if (sprit != null)
		{
			sprit.SetBool("cahsin", false);
		}
		agent = GetComponent<NavMeshAgent>();
		audioQueue = GetComponent<AudioQueueScript>();
		audioDevice = GetComponent<AudioSource>();
		if (playerScript != null && playerScript.gc != null && playerScript.gc.mode == "custom" && agent != null)
		{
			agent.speed = (float)PlayerPrefs.GetInt("mark", 0) / 10f * 35f;
		}
	}

	private void Update()
	{
		if (!seesRuleBreak)
		{
			timeSeenRuleBreak = 0f;
			if (coolDown > 0f)
			{
				coolDown -= Time.deltaTime;
			}
			return;
		}
		timeSeenRuleBreak += Time.deltaTime;
		bool wasAngry = angry;
		angry = timeSeenRuleBreak > 0.75f;
		if (!wasAngry && angry)
		{
			seesRuleBreak = false;
			timeSeenRuleBreak = 0f;
			TargetPlayer();
			if (audioQueue != null)
			{
				audioQueue.ClearAudioQueue();
				audioQueue.QueueAudio(audWHYWHY);
			}
		}
	}

	private void FixedUpdate()
	{
		if (angry)
		{
			TargetPlayer();
			return;
		}
		if (player == null)
		{
			return;
		}
		Vector3 dir = player.position - transform.position;
		float dist = dir.magnitude;
		if (dist > 0.001f && Physics.Raycast(transform.position, dir, out hit, float.PositiveInfinity, 769))
		{
			if (hit.transform != null && hit.transform.CompareTag("Player") && playerScript != null)
			{
				if (playerScript.guilt > 0f && !inOffice && coolDown <= 0f)
				{
					seesRuleBreak = true;
					playerScript.principalBugFixer = 1;
					Wander();
				}
				else
				{
					seesRuleBreak = false;
				}
			}
		}
		else
		{
			seesRuleBreak = false;
		}
	}

	private void Wander()
	{
		if (playerScript != null)
		{
			playerScript.principalBugFixer = 1;
		}
		if (wanderer != null && agent != null)
		{
			wanderer.GetNewTarget();
			agent.SetDestination(wanderer.transform.position);
			if (agent.isStopped)
			{
				agent.isStopped = false;
			}
			coolDown = 1f;
			if (Random.Range(0f, 10f) <= 1f && quietAudioDevice != null)
			{
				quietAudioDevice.PlayOneShot(aud_Whistle);
			}
		}
	}

	private void TargetPlayer()
	{
		if (sprit != null)
		{
			sprit.SetBool("cahsin", true);
		}
		if (agent != null && player != null)
		{
			agent.SetDestination(player.position);
		}
		coolDown = 1f;
	}

	private void CorrectPlayer()
	{
		if (audioQueue != null)
		{
			audioQueue.ClearAudioQueue();
			audioQueue.QueueAudio(audWHYWHY);
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null)
		{
			return;
		}
		if (other.name == "Office Trigger")
		{
			inOffice = true;
		}
		if (other.CompareTag("Player") && inOffice && angry)
		{
			if (sprit != null)
			{
				sprit.SetBool("cahsin", false);
			}
			inOffice = true;
			if (playerScript == null)
			{
				return;
			}
			playerScript.principalBugFixer = 0;
			if (agent != null)
			{
				Vector3 warpPos = new Vector3(OfficePos.x, OfficePos.y + 10f, OfficePos.z);
				agent.Warp(warpPos);
				agent.isStopped = true;
			}
			if (cc != null)
			{
				cc.enabled = false;
			}
			other.transform.position = OfficePos;
			transform.LookAt(other.transform.position);
			if (cc != null)
			{
				cc.enabled = true;
			}
			if (audioQueue != null)
			{
				audioQueue.QueueAudio(aud_Delay);
				if (audTimes != null && detentions < audTimes.Length)
				{
					audioQueue.QueueAudio(audTimes[detentions]);
				}
				audioQueue.QueueAudio(audDetention);
				if (audScolds != null && audScolds.Length > 0)
				{
					audioQueue.QueueAudio(audScolds[Random.Range(0, audScolds.Length)]);
				}
			}
			int time = (lockTime != null && detentions < lockTime.Length) ? lockTime[detentions] : 15;
			if (officeDoor != null)
			{
				officeDoor.LockDoor(time);
			}
			StatusEffectDisplayScript status = FindObjectOfType<StatusEffectDisplayScript>();
			if (status != null)
			{
				status.ApplyStatus("Detention", time);
			}
			if (baldiScript != null && baldiScript.isActiveAndEnabled)
			{
				baldiScript.Hear(transform.position, 8f);
			}
			detentions++;
			coolDown = 5f;
			angry = false;
			if (detentions >= 4)
			{
				detentions = 4;
				if (status != null)
				{
					status.ApplyStatus("Self Destruct In", 15f);
				}
				if (playerScript.gc != null)
				{
					playerScript.gc.killing = true;
					playerScript.gc.unlockTask(4);
				}
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other != null && other.name == "Office Trigger")
		{
			inOffice = false;
		}
	}
}
