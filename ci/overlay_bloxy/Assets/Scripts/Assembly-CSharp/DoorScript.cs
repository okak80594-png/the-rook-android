using UnityEngine;

public class DoorScript : MonoBehaviour
{
	public float openingDistance = 6f;
	public Transform player;
	public BaldiScript baldi;
	public NormalBaldiScript baldib;
	public MeshCollider barrier;
	public MeshCollider trigger;
	public MeshCollider invisibleBarrier;
	public MeshRenderer inside;
	public MeshRenderer outside;
	public AudioClip doorOpen;
	public AudioClip doorClose;
	public Material closed;
	public Material open;
	private bool bDoorOpen;
	private bool bDoorLocked;
	public int silentOpens;
	private float openTime;
	public float lockTime;
	private AudioSource myAudio;
	public bool DoorLocked => bDoorLocked;
	private float closeDelay;

	private void Start()
	{
		if (player == null)
		{
			GameControllerScript gc = GameControllerScript.Instance;
			if (gc != null) player = gc.playerTransform;
		}
		myAudio = GetComponent<AudioSource>();
		SetOpen(false);
	}

	private void Update()
	{
		if (bDoorLocked)
		{
			lockTime -= Time.deltaTime;
			if (lockTime <= 0f)
			{
				bDoorLocked = false;
			}
		}
		if (player == null)
		{
			GameControllerScript gc = GameControllerScript.Instance;
			if (gc != null) player = gc.playerTransform;
		}
		if (player == null) return;
		float dist = Vector3.Distance(player.position, transform.position);
		if (!bDoorLocked && dist < openingDistance)
		{
			if (!bDoorOpen) OpenDoor();
			closeDelay = 0.8f;
		}
		else if (bDoorOpen)
		{
			closeDelay -= Time.deltaTime;
			if (closeDelay <= 0f)
			{
				SetOpen(false);
				if (myAudio != null && doorClose != null && silentOpens <= 0) myAudio.PlayOneShot(doorClose, 0.5f);
				if (silentOpens > 0) silentOpens--;
			}
		}
	}

	public void OpenDoor()
	{
		if (bDoorLocked || bDoorOpen) return;
		SetOpen(true);
		if (myAudio != null && doorOpen != null && silentOpens <= 0) myAudio.PlayOneShot(doorOpen, 0.6f);
		if (silentOpens > 0) silentOpens--;
		if (baldi != null) baldi.Hear(transform.position, 1f);
		if (baldib != null) baldib.Hear(transform.position, 1f);
	}

	private void SetOpen(bool o)
	{
		bDoorOpen = o;
		if (barrier != null) barrier.enabled = !o;
		if (invisibleBarrier != null) invisibleBarrier.enabled = !o;
		Material mat = o ? open : closed;
		if (mat != null)
		{
			if (inside != null) inside.material = mat;
			if (outside != null) outside.material = mat;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		PlayerScript ps = other.GetComponent<PlayerScript>();
		if (ps != null) player = ps.transform;
	}

	public void LockDoor(float time)
	{
		bDoorLocked = true;
		lockTime = Mathf.Max(lockTime, time);
		if (bDoorOpen) SetOpen(false);
	}

	public void UnlockDoor()
	{
		bDoorLocked = false;
		lockTime = 0f;
	}

	public void SilenceDoor()
	{
		silentOpens++;
	}
}
