using UnityEngine;

public class SwingingDoorScript : MonoBehaviour
{
	public GameControllerScript gc;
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
	private float openTime;
	private float lockTime;
	public bool bDoorOpen;
	public bool bDoorLocked;
	private bool requirementMet;
	private AudioSource myAudio;
	public DrReflexScript drReflex;
	private SubtitleManager sm;
	public Material coin;
	public bool coinLocked;
	public bool isExitDoor;
	public GameObject npcEnabler;

	private void Start()
	{
		myAudio = GetComponent<AudioSource>();
		if (myAudio == null) myAudio = gameObject.AddComponent<AudioSource>();
		sm = Object.FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = Object.FindObjectOfType<GameControllerScript>();
		if (gc != null && gc.mode == "pizza")
		{
			requirementMet = true;
			UnlockDoor();
		}
		else if (!requirementMet)
		{
			bDoorLocked = true;
		}
	}

	private void Update()
	{
		if (!requirementMet && gc != null && gc.notebooks >= 2)
		{
			requirementMet = true;
			UnlockDoor();
		}
		if (openTime > 0f) openTime -= Time.deltaTime;
		if (lockTime > 0f) lockTime -= Time.deltaTime;
		else if (bDoorLocked && requirementMet && !coinLocked) UnlockDoor();
		if (openTime <= 0f && bDoorOpen && !bDoorLocked)
		{
			bDoorOpen = false;
			if (inside != null) inside.material = closed;
			if (outside != null) outside.material = closed;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null || bDoorLocked) return;
		if (!other.CompareTag("Player") && !other.CompareTag("NPC")) return;
		bDoorOpen = true;
		if (inside != null) inside.material = open;
		if (outside != null) outside.material = open;
		openTime = 2f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null) return;
		bool isPlayer = other.CompareTag("Player");
		bool isNpc = other.CompareTag("NPC");
		if ((isPlayer || isNpc) && !bDoorLocked && !bDoorOpen)
		{
			if (myAudio != null) myAudio.PlayOneShot(doorOpen, 1f);
			if (doorOpen != null && sm != null) sm.Add3DSubtitle("*Swinging door opens*", doorOpen.length, Color.yellow, base.transform, myAudio);
			if (isPlayer && gc != null) gc.Hear(base.transform.position, 1f);
		}
		if (isPlayer && isExitDoor && npcEnabler != null && !npcEnabler.activeSelf)
		{
			if (PlayerPrefs.GetInt("Raldi", 0) == 1 && gc != null && gc.mode != "reflex" && gc.mode != "pacman" && gc.mode != "oppo") npcEnabler.SetActive(true);
		}
	}

	public void LockDoor(float time)
	{
		if (barrier != null) barrier.enabled = true;
		if (obstacle != null) obstacle.SetActive(true);
		lockTime = time;
		bDoorLocked = true;
		if (inside != null) inside.material = locked;
		if (outside != null) outside.material = locked;
	}

	public void UnlockDoor()
	{
		if (barrier != null) barrier.enabled = false;
		if (obstacle != null) obstacle.SetActive(false);
		bDoorLocked = false;
		coinLocked = false;
		if (inside != null) inside.material = closed;
		if (outside != null) outside.material = closed;
	}

	public void CoinLockDoor()
	{
		if (barrier != null) barrier.enabled = true;
		if (obstacle != null) obstacle.SetActive(true);
		bDoorLocked = true;
		coinLocked = true;
		if (inside != null) inside.material = coin;
		if (outside != null) outside.material = coin;
	}
}
