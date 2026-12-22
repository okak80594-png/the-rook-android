using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class TrumpScript : MonoBehaviour
{
	public GameObject wall;

	public float minCooldown;

	public float maxCooldown;

	public bool isCooldown;

	public float cooldownTimer;

	private AudioSource audioDevice;

	public AudioClip build;

	public GameObject sprite;

	private NavMeshAgent agent;

	private Seizure seizureScript;

	private Billboard billboardScript;

	public GameControllerScript gc;

	private SubtitleManager sm;

	public AudioClip[] aud_Idle;

	public AudioClip[] aud_PreBuild;

	public AudioClip[] aud_PostBuild;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		agent = GetComponent<NavMeshAgent>();
		sprite = (sprite != null) ? sprite : base.gameObject;
		seizureScript = sprite.GetComponent<Seizure>();
		billboardScript = sprite.GetComponent<Billboard>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("TrumpWanderTarget");
			wanderTarget = gameObject.transform;
		}
		if (wall != null) wall.SetActive(false);
		Wander();
	}

	private void Update()
	{
		if (isCooldown)
		{
			cooldownTimer -= Time.deltaTime;
			if (cooldownTimer <= 0f) isCooldown = false;
		}
		if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1f)
		{
			if (!isCooldown && !PlaceWallBusy)
			{
				StartCoroutine(PlaceWallDelay());
			}
			else
			{
				Wander();
			}
		}
	}

	private bool PlaceWallBusy;

	private void FixedUpdate()
	{
		if (agent != null && wanderTarget != null) agent.SetDestination(wanderTarget.position);
	}

	private IEnumerator PlaceWallDelay()
	{
		PlaceWallBusy = true;
		isCooldown = true;
		cooldownTimer = Random.Range(minCooldown, maxCooldown);
		if (audioDevice != null && aud_PreBuild != null && aud_PreBuild.Length > 0)
		{
			AudioClip clip = aud_PreBuild[Random.Range(0, aud_PreBuild.Length)];
			audioDevice.PlayOneShot(clip);
			yield return new WaitForSeconds(clip != null ? clip.length : 0.5f);
		}
		PlaceWall();
		if (audioDevice != null && build != null) audioDevice.PlayOneShot(build);
		if (audioDevice != null && aud_PostBuild != null && aud_PostBuild.Length > 0) audioDevice.PlayOneShot(aud_PostBuild[Random.Range(0, aud_PostBuild.Length)]);
		PlaceWallBusy = false;
		Wander();
	}

	private void PlaceWall()
	{
		if (wall == null) return;
		wall.transform.position = base.transform.position + base.transform.forward * 2f;
		wall.SetActive(true);
	}

	public void Wander()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTarget();
			if (agent != null) agent.SetDestination(wanderTarget.position);
		}
	}
}
