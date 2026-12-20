using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class PlaytimeScript : MonoBehaviour
{
	public bool db;

	public bool playerSeen;

	public bool disappointed;

	public int audVal;

	public Animator animator;

	public bool CanThrow;

	public GameObject Rock;

	public Transform player;

	public PlayerScript ps;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	public float playCool;

	public float ThrowCool;

	public bool playerSpotted;

	public bool jumpRopeStarted;

	private NavMeshAgent agent;

	public AudioSource audioDevice;

	public AudioSource music;

	public AudioClip[] aud_Numbers;

	public AudioClip[] aud_Random;

	public AudioClip aud_Instrcutions;

	public AudioClip aud_Oops;

	public AudioClip aud_LetsPlay;

	public AudioClip aud_Congrats;

	public AudioClip aud_ReadyGo;

	public AudioClip aud_Sad;

	public AudioClip aud_Throw;

	public AudioClip mus_musicBox;

	public AudioClip mus_flies;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		Wander();
	}

	private void Update()
	{
		if (coolDown > 0f)
		{
			coolDown -= Time.deltaTime;
		}
		if (playCool < 0f)
		{
			if (animator != null && animator.GetBool("disappointed"))
			{
				playCool = 0f;
				animator.SetBool("disappointed", false);
				if (agent != null)
				{
					agent.isStopped = false;
				}
				if (music != null)
				{
					music.clip = mus_musicBox;
					music.loop = true;
					music.Play();
				}
			}
		}
		else
		{
			playCool -= Time.deltaTime;
		}
		if (ThrowCool > 0f)
		{
			ThrowCool -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		if (ps == null)
		{
			return;
		}
		if (ps.jumpRope)
		{
			if (!jumpRopeStarted)
			{
				if (agent != null)
				{
					agent.Warp(transform.position - transform.forward * 10f);
					agent.speed = 0f;
				}
				jumpRopeStarted = true;
				playCool = 15f;
			}
			return;
		}
		if (player == null || agent == null)
		{
			jumpRopeStarted = false;
			return;
		}
		Vector3 origin = transform.position;
		Vector3 dir = player.position - origin;
		bool seesPlayer = false;
		RaycastHit hit;
		if (Physics.Raycast(origin, dir, out hit, 1000f, 769, QueryTriggerInteraction.Ignore))
		{
			if (hit.transform != null && hit.transform.CompareTag("Player") && Vector3.Distance(transform.position, player.position) <= 80f)
			{
				seesPlayer = true;
			}
		}
		if (seesPlayer)
		{
			if (playCool <= 0f)
			{
				playerSeen = true;
				if (animator != null)
				{
					animator.SetBool("disappointed", false);
				}
				agent.SetDestination(player.position);
				float speed = 30f;
				if (ps.gc != null && ps.gc.mode == "custom")
				{
					speed = (float)PlayerPrefs.GetInt("plagmit", 0) / 10f * 30f;
				}
				agent.speed = speed;
				coolDown = 0.2f;
				if (!playerSpotted)
				{
					playerSpotted = true;
					if (audioDevice != null)
					{
						audioDevice.PlayOneShot(aud_LetsPlay);
					}
				}
			}
			if (ThrowCool <= 0f && CanThrow && Rock != null)
			{
				StartCoroutine(ThrowRock());
				ThrowCool = Random.Range(25f, 45f);
			}
			jumpRopeStarted = false;
			return;
		}
		if (playerSeen && coolDown <= 0f)
		{
			playerSeen = false;
			Wander();
			jumpRopeStarted = false;
			return;
		}
		if (coolDown <= 0f && agent.velocity.magnitude <= 1f)
		{
			Wander();
		}
		jumpRopeStarted = false;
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
		float speed = 25f;
		if (ps != null && ps.gc != null && ps.gc.mode == "custom")
		{
			speed = (float)PlayerPrefs.GetInt("plagmit", 0) / 10f * 25f;
		}
		if (agent != null)
		{
			agent.speed = speed;
		}
		playerSpotted = false;
		audVal = Mathf.RoundToInt(Random.Range(0f, 1f));
		if (audioDevice != null && !audioDevice.isPlaying && agent != null && !agent.isStopped && aud_Random != null && audVal >= 0 && audVal < aud_Random.Length)
		{
			audioDevice.PlayOneShot(aud_Random[audVal]);
		}
		coolDown = 1f;
	}

	public void TargetPlayer()
	{
		if (animator != null)
		{
			animator.SetBool("disappointed", false);
		}
		if (player != null && agent != null)
		{
			agent.SetDestination(player.position);
		}
		float speed = 30f;
		if (ps != null && ps.gc != null && ps.gc.mode == "custom")
		{
			speed = (float)PlayerPrefs.GetInt("plagmit", 0) / 10f * 30f;
		}
		if (agent != null)
		{
			agent.speed = speed;
		}
		coolDown = 0.2f;
		if (!playerSpotted)
		{
			playerSpotted = true;
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_LetsPlay);
			}
		}
	}

	public IEnumerator ThrowRock()
	{
		if (agent != null)
		{
			agent.isStopped = true;
		}
		if (animator != null)
		{
			animator.SetTrigger("throw");
		}
		if (music != null)
		{
			music.PlayOneShot(aud_Throw);
		}
		yield return new WaitForSeconds(0.5f);
		if (player != null)
		{
			transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
			if (Rock != null)
			{
				GameObject rock = Instantiate(Rock, transform.position + Vector3.up * 2f, transform.rotation);
				if (rock != null)
				{
					rock.name = "Rock";
				}
			}
		}
		yield return new WaitForSeconds(0.5f);
		if (agent != null)
		{
			agent.isStopped = false;
		}
	}

	public void Disappoint()
	{
		if (animator != null)
		{
			animator.SetBool("disappointed", true);
		}
		if (audioDevice != null)
		{
			audioDevice.Stop();
		}
		if (agent != null)
		{
			agent.isStopped = true;
		}
		if (music != null)
		{
			music.clip = mus_flies;
			music.loop = true;
			music.Play();
		}
		if (ps != null && ps.gc != null)
		{
			ps.gc.unlockTask(1);
		}
	}
}
