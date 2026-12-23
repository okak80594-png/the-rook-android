using UnityEngine;

public class DoorScript : MonoBehaviour
{
	public float openingDistance;

	public Transform player;

	public BaldiScript baldi;

	public Collider barrier;

	public Collider trigger;

	public Collider invisibleBarrier;

	public MeshRenderer inside;

	public MeshRenderer outside;

	public AudioClip doorOpen;

	public AudioClip doorClose;

	public AudioClip doorLock;

	public AudioClip doorUnlock;

	public AudioClip doorRattle;

	public Material closed;

	public Material open;

	[HideInInspector]
	public bool bDoorOpen;

	private bool bDoorLocked;

	private float openTime;

	public float lockTime;

	public float chipLockTime;

	private AudioSource myAudio;

	private SubtitleManager sm;

	public bool altDoorIn;

	public bool altDoorOut;

	public Material altClosed;

	public Material altOpen;

	public GameControllerScript gc;

	public HudGauge detentionGauge;

	public bool playerInside;

	public bool DoorLocked => bDoorLocked;

	private void Start()
	{
		myAudio = GetComponent<AudioSource>();
		if (myAudio == null)
		{
			myAudio = gameObject.AddComponent<AudioSource>();
		}
		sm = Object.FindObjectOfType<SubtitleManager>();
		if (gc == null)
		{
			gc = Object.FindObjectOfType<GameControllerScript>();
		}
		if (player == null && gc != null)
		{
			player = gc.playerTransform;
		}
		if (player == null)
		{
			PlayerScript ps = Object.FindObjectOfType<PlayerScript>();
			if (ps != null)
			{
				player = ps.transform;
			}
		}
	}

	private void Update()
	{
		if (lockTime > 0f)
		{
			lockTime -= Time.deltaTime * 1.25f;
		}
		if (chipLockTime > 0f)
		{
			chipLockTime -= Time.deltaTime * 1.25f;
		}
		if (lockTime <= 0f && chipLockTime <= 0f && bDoorLocked)
		{
			UnlockDoor();
		}
		if (openTime > 0f)
		{
			openTime -= Time.deltaTime;
		}
		if (openTime <= 0f && bDoorOpen && !playerInside)
		{
			if ((bool)barrier)
			{
				barrier.enabled = true;
			}
			if ((bool)invisibleBarrier)
			{
				invisibleBarrier.enabled = true;
			}
			bDoorOpen = false;
			if ((bool)inside)
			{
				inside.material = altDoorIn ? altClosed : closed;
			}
			if ((bool)outside)
			{
				outside.material = altDoorOut ? altClosed : closed;
			}
			if ((bool)myAudio)
			{
				myAudio.PlayOneShot(doorClose, 1f);
			}
			if ((bool)doorClose && (bool)sm)
			{
				sm.Add3DSubtitle("*SLAM!*", doorClose.length, Color.blue, base.transform, myAudio);
			}
		}
		if (!RaldiMobileInput.PrimaryClickDown() && !Input.GetKeyDown(KeyCode.E))
		{
			return;
		}
		if (Time.timeScale == 0f)
		{
			return;
		}
		Camera cam = Camera.main;
		if (cam == null)
		{
			return;
		}
		Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hitInfo;
		if (!Physics.Raycast(ray, out hitInfo) || hitInfo.collider == null)
		{
			return;
		}
		Collider hitCol = hitInfo.collider;
		bool hitDoor = hitCol == trigger || hitCol == barrier || hitCol == invisibleBarrier || hitInfo.transform == base.transform || hitInfo.transform.IsChildOf(base.transform);
		if (trigger != null && (hitCol == trigger || hitInfo.transform == trigger.transform))
		{
			hitDoor = true;
		}
		if (!hitDoor)
		{
			return;
		}
		if (player == null)
		{
			return;
		}
		if (Vector3.Distance(player.position, base.transform.position) >= openingDistance)
		{
			return;
		}
		if (bDoorLocked)
		{
			if ((bool)myAudio)
			{
				myAudio.PlayOneShot(doorRattle, 1f);
			}
			if ((bool)doorRattle && (bool)sm)
			{
				sm.Add3DSubtitle("*Rattling*", doorRattle.length, Color.blue, base.transform, myAudio);
			}
		}
		else if (!bDoorOpen)
		{
			if ((bool)gc)
			{
				gc.Hear(base.transform.position, 1f);
			}
			OpenDoor();
		}
	}

	public void OpenDoor()
	{
		if (!bDoorOpen)
		{
			if ((bool)myAudio)
			{
				myAudio.PlayOneShot(doorOpen, 1f);
			}
			if ((bool)doorOpen && (bool)sm)
			{
				sm.Add3DSubtitle("*Door opens*", doorOpen.length, Color.blue, base.transform, myAudio);
			}
		}
		if ((bool)barrier)
		{
			barrier.enabled = false;
		}
		if ((bool)invisibleBarrier)
		{
			invisibleBarrier.enabled = false;
		}
		bDoorOpen = true;
		if ((bool)inside)
		{
			inside.material = altDoorIn ? altOpen : open;
		}
		if ((bool)outside)
		{
			outside.material = altDoorOut ? altOpen : open;
		}
		openTime = 3f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null)
		{
			return;
		}
		if (other.CompareTag("Player"))
		{
			playerInside = true;
		}
		if (other.CompareTag("NPC") && other.name == "TestEnemy" && !bDoorOpen && player != null)
		{
			Vector3 origin = player.position;
			Vector3 dir = other.transform.position - origin;
			RaycastHit hit;
			if (Physics.Raycast(origin, dir, out hit, float.PositiveInfinity) && hit.transform == player)
			{
				if ((bool)gc)
				{
					gc.Hear(player.position, 1f);
				}
				OpenDoor();
				UnlockDoor();
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("NPC"))
		{
			OpenDoor();
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other == null)
		{
			return;
		}
		if (other.CompareTag("Player"))
		{
			playerInside = false;
		}
		if (!other.name.Contains("Principal") && !other.name.Contains("Chipfloke"))
		{
			return;
		}
		if (lockTime <= 0f && chipLockTime <= 0f)
		{
			return;
		}
		if (!bDoorLocked)
		{
			if ((bool)myAudio)
			{
				myAudio.PlayOneShot(doorLock, 1f);
			}
			if ((bool)doorLock && (bool)sm)
			{
				sm.Add3DSubtitle("*Click!*", doorLock.length, Color.blue, base.transform, myAudio);
			}
		}
		bDoorLocked = true;
		if (PlayerPrefs.GetInt("FuckYouInparticular", 0) == 1)
		{
			lockTime *= 2f;
		}
		openTime = 0f;
	}

	public void LockDoor(float time, bool chip = false)
	{
		if (!bDoorLocked)
		{
			if ((bool)myAudio)
			{
				myAudio.PlayOneShot(doorLock, 1f);
			}
			if ((bool)doorLock && (bool)sm)
			{
				sm.Add3DSubtitle("*Click!*", doorLock.length, Color.blue, base.transform, myAudio);
			}
		}
		bDoorLocked = true;
		if (PlayerPrefs.GetInt("FuckYouInparticular", 0) == 1)
		{
			time *= 2f;
		}
		if (chip)
		{
			chipLockTime = time;
		}
		else
		{
			lockTime = time;
		}
		openTime = 0f;
	}

	public void UnlockDoor()
	{
		if (bDoorLocked)
		{
			if ((bool)myAudio)
			{
				myAudio.PlayOneShot(doorUnlock, 1f);
			}
			if ((bool)doorUnlock && (bool)sm)
			{
				sm.Add3DSubtitle("*Unclick!", doorUnlock.length, Color.blue, base.transform, myAudio);
			}
		}
		bDoorLocked = false;
	}
}
