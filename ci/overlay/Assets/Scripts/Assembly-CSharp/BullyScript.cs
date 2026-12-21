using UnityEngine;

public class BullyScript : MonoBehaviour
{
	public Transform player;

	public GameControllerScript gc;

	public Renderer bullyRenderer;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float waitTime;

	public float activeTime;

	public float guilt;

	public bool active;

	public bool spoken;

	private AudioSource audioDevice;

	public AudioClip[] aud_Taunts = new AudioClip[2];

	public AudioClip[] aud_Thanks = new AudioClip[2];

	public AudioClip aud_Denied;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		waitTime = Random.Range(60f, 120f);
	}

	private void Update()
	{
		if (waitTime > 0f)
		{
			waitTime -= Time.deltaTime;
		}
		else if (!active)
		{
			Activate();
		}
		if (active)
		{
			activeTime += Time.deltaTime;
			if (player != null && (Vector3.Distance(transform.position, player.position) > 120f || activeTime >= 180f))
			{
				Reset();
			}
		}
		if (guilt > 0f)
		{
			guilt -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		if (!active || player == null)
		{
			return;
		}
		Vector3 origin = transform.position + Vector3.up * 4f;
		Vector3 dir = player.position - origin;
		float dist = dir.magnitude;
		if (dist > 0.001f && Physics.Raycast(origin, dir, out RaycastHit hit, float.PositiveInfinity, 769) && hit.transform != null && hit.transform.CompareTag("Player") && dist <= 30f)
		{
			if (!spoken)
			{
				if (aud_Taunts != null && aud_Taunts.Length > 0 && audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_Taunts[Random.Range(0, aud_Taunts.Length)]);
				}
				spoken = true;
			}
			guilt = 10f;
		}
	}

	private void Activate()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTargetHallway();
			transform.position = new Vector3(wanderTarget.position.x, wanderTarget.position.y + 6f, wanderTarget.position.z);
			if (player != null && Vector3.Distance(transform.position, player.position) < 120f)
			{
				active = true;
				return;
			}
			// keep searching for a valid hallway spot
			int tries = 0;
			while (tries++ < 10 && player != null && Vector3.Distance(transform.position, player.position) < 120f)
			{
				wanderer.GetNewTargetHallway();
				transform.position = new Vector3(wanderTarget.position.x, wanderTarget.position.y + 6f, wanderTarget.position.z);
			}
			active = true;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || other.transform == null || !other.tag.Equals("Player") || gc == null || gc.item == null || gc.item.Length == 0)
		{
			return;
		}
		int chosen = -1;
		for (int tries = 0; tries < 10; tries++)
		{
			int idx = Random.Range(0, gc.item.Length);
			if (idx < gc.item.Length && gc.item[idx] != null && gc.item[idx].ID != 0)
			{
				chosen = idx;
				break;
			}
		}
		if (chosen >= 0)
		{
			gc.LoseItem(chosen);
			if (aud_Thanks != null && aud_Thanks.Length > 0 && audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_Thanks[Random.Range(0, aud_Thanks.Length)]);
			}
			Reset();
		}
		else if (audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_Denied);
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.transform != null && other.transform.name == "Principal of the Thing" && guilt > 0f)
		{
			Reset();
		}
	}

	private void Reset()
	{
		Vector3 p = transform.position;
		transform.position = new Vector3(p.x, p.y - 4f, p.z);
		waitTime = Random.Range(60f, 120f);
		active = false;
		activeTime = 0f;
		spoken = false;
	}
}
