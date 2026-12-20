using UnityEngine;

public class DoorScript : MonoBehaviour
{
	public float openingDistance;

	public Transform player;

	public BaldiScript baldi;

	public MeshCollider barrier;

	public MeshCollider trigger;

	public MeshCollider invisibleBarrier;

	public MeshRenderer inside;

	public MeshRenderer outside;

	public AudioClip doorOpen;

	public AudioClip doorClose;

	public Material closedInside;

	public Material openInside;

	public Material closedOutside;

	public Material openOutside;

	public bool bDoorOpen;

	private bool bDoorLocked;

	public int silentOpens;

	public float lockTime;

	private AudioSource myAudio;

	public bool DoorLocked => bDoorLocked;

	public float openTime { get; private set; }

	private void Start()
	{
		myAudio = GetComponent<AudioSource>();
	}

	private void Update()
	{
		if (lockTime > 0f)
		{
			lockTime -= Time.deltaTime;
		}
		else if (bDoorLocked)
		{
			bDoorLocked = false;
		}
		if (openTime > 0f)
		{
			openTime -= Time.deltaTime;
		}
		if (openTime <= 0f && bDoorOpen)
		{
			if (silentOpens <= 0)
			{
				myAudio.PlayOneShot(doorClose);
			}
			barrier.enabled = true;
			invisibleBarrier.enabled = true;
			bDoorOpen = false;
			inside.material = closedInside;
			outside.material = closedOutside;
		}
		if (Input.GetMouseButtonDown(0) && Time.timeScale != 0f)
		{
			Camera main = Camera.main;
			Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
			RaycastHit hit;
			if (Physics.Raycast(ray, out hit) && hit.collider == trigger && !bDoorLocked && openingDistance > Vector3.Distance(player.position, transform.position))
			{
				if (!bDoorOpen && baldi.isActiveAndEnabled && silentOpens <= 0)
				{
					baldi.Hear(transform.position, 1f);
				}
				OpenDoor();
				if (silentOpens > 0)
				{
					silentOpens--;
				}
			}
		}
	}

	public void OpenDoor()
	{
		if (silentOpens <= 0 && !bDoorOpen)
		{
			myAudio.PlayOneShot(doorOpen);
		}
		barrier.enabled = false;
		invisibleBarrier.enabled = false;
		bDoorOpen = true;
		inside.material = openInside;
		outside.material = openOutside;
		openTime = 3f;
	}

	public void CloseDoor()
	{
		if (silentOpens <= 0)
		{
			myAudio.PlayOneShot(doorClose);
		}
		barrier.enabled = true;
		invisibleBarrier.enabled = true;
		bDoorOpen = false;
		inside.material = closedInside;
		outside.material = closedOutside;
	}

	private void OnTriggerStay(Collider other)
	{
		if (!bDoorLocked && other.CompareTag("NPC"))
		{
			OpenDoor();
		}
	}

	public void LockDoor(float time)
	{
		lockTime = time;
		bDoorLocked = true;
	}

	public void UnlockDoor()
	{
		bDoorLocked = false;
	}

	public void SilenceDoor()
	{
		silentOpens = 4;
	}
}
