using UnityEngine;

public class SwingingDoorScript : MonoBehaviour
{
	public GameControllerScript gc;

	public BaldiScript baldi;

	public MeshCollider barrier;

	public GameObject obstacle;

	public MeshCollider trigger;

	public MeshRenderer inside;

	public MeshRenderer outside;

	public Material closed;

	public Material open;

	public Material locked;

	public AudioClip doorOpen;

	public AudioClip baldiDoor;

	public AudioClip lockSnd;

	private float openTime;

	private float lockTime;

	public bool bDoorOpen;

	public bool bDoorLocked;

	public bool HarHarDar;

	private bool requirementMet;

	private AudioSource myAudio;

	private void Start()
	{
		myAudio = GetComponent<AudioSource>();
		bDoorLocked = true;
		if (HarHarDar)
		{
			requirementMet = true;
			UnlockDoor();
		}
	}

	private void Update()
	{
		if (!requirementMet && gc != null && gc.UnlockYellowDoors)
		{
			requirementMet = true;
			UnlockDoor();
		}
		if (openTime > 0f)
		{
			openTime -= Time.deltaTime;
		}
		if (lockTime <= 0f)
		{
			if (bDoorLocked && requirementMet)
			{
				UnlockDoor();
			}
		}
		else
		{
			lockTime -= Time.deltaTime;
		}
		if (openTime <= 0f && bDoorOpen && !bDoorLocked)
		{
			bDoorOpen = false;
			if (inside != null)
			{
				inside.material = closed;
			}
			if (outside != null)
			{
				outside.material = closed;
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (!bDoorLocked && !HarHarDar)
		{
			bDoorOpen = true;
			if (inside != null)
			{
				inside.material = open;
			}
			if (outside != null)
			{
				outside.material = open;
			}
			openTime = 2f;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (gc != null && gc.UnlockYellowDoors && !bDoorLocked && !bDoorOpen)
		{
			if (myAudio != null)
			{
				myAudio.PlayOneShot(doorOpen);
			}
			if (other != null && other.CompareTag("Player") && baldi != null && baldi.isActiveAndEnabled)
			{
				baldi.Hear(transform.position, 1f);
			}
		}
	}

	public void LockDoor(float time)
	{
		if (barrier != null)
		{
			barrier.enabled = true;
		}
		if (obstacle != null)
		{
			obstacle.SetActive(true);
		}
		lockTime = time;
		bDoorLocked = true;
		if (inside != null)
		{
			inside.material = locked;
		}
		if (outside != null)
		{
			outside.material = locked;
		}
		if (myAudio != null)
		{
			myAudio.PlayOneShot(lockSnd);
		}
	}

	public void UnlockDoor()
	{
		if (barrier != null)
		{
			barrier.enabled = false;
		}
		if (obstacle != null)
		{
			obstacle.SetActive(false);
		}
		bDoorLocked = false;
		if (inside != null)
		{
			inside.material = closed;
		}
		if (outside != null)
		{
			outside.material = closed;
		}
	}
}
