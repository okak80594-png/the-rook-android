using UnityEngine;
using UnityEngine.AI;

public class SweepScript : MonoBehaviour
{
	public Transform wanderTarget;
	public AILocationSelectorScript wanderer;
	public float coolDown;
	public float waitTime;
	public int wanders;
	public bool active;
	private Vector3 origin;
	public AudioClip[] aud_Sweep;
	public Animator sanicSprit;
	private NavMeshAgent agent;
	private AudioSource audioDevice;
	private GameControllerScript gc;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		origin = transform.position;
		gc = FindObjectOfType<GameControllerScript>();
		if (gc != null && gc.mode == "custom" && agent != null)
		{
			agent.speed = agent.speed * ((float)PlayerPrefs.GetInt("sanic") / 10f);
		}
	}

	private void Update()
	{
		if (coolDown > 0f && agent != null && agent.velocity.magnitude <= 0.1f)
		{
			coolDown -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		if (agent != null && agent.velocity.magnitude <= 0.1f && coolDown <= 0f)
		{
			if (wanderer != null && wanderTarget != null)
			{
				wanderer.GetNewTargetHallway();
				agent.SetDestination(wanderTarget.position);
				coolDown = 1f;
			}
		}
	}

	private void Wander()
	{
		if (wanderer != null && wanderTarget != null && agent != null)
		{
			wanderer.GetNewTargetHallway();
			agent.SetDestination(wanderTarget.position);
			coolDown = 1f;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && (other.tag == "NPC" || other.tag == "Player"))
		{
			if (audioDevice != null && aud_Sweep != null && aud_Sweep.Length > 0)
			{
				audioDevice.PlayOneShot(aud_Sweep[Random.Range(0, aud_Sweep.Length)]);
			}
			if (sanicSprit != null)
			{
				sanicSprit.Play("dash");
			}
		}
	}
}
