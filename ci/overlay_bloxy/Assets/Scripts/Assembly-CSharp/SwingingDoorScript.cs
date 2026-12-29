using UnityEngine;

public class SwingingDoorScript : MonoBehaviour
{
	public GameControllerScript gc;
	public BaldiScript baldi;
	public NormalBaldiScript baldib;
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
	public bool QuartRequired;
	private Transform player;
	private float closeDelay;

	private void Start()
	{
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (gc != null) player = gc.playerTransform;
		myAudio = GetComponent<AudioSource>();
		requirementMet = !QuartRequired;
		if (barrier != null) barrier.enabled = false;
		ApplyMat();
	}

	private void ApplyMat()
	{
		Material mat = bDoorLocked ? locked : (bDoorOpen ? open : closed);
		if (mat != null)
		{
			if (inside != null) inside.material = mat;
			if (outside != null) outside.material = mat;
		}
	}

	private void Update()
	{
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (bDoorLocked)
		{
			lockTime -= Time.deltaTime;
			if (lockTime <= 0f)
			{
				bDoorLocked = false;
				ApplyMat();
			}
		}
		if (player == null) return;
		float dist = Vector3.Distance(player.position, transform.position);
		if (!bDoorLocked && requirementMet && dist < 4.5f)
		{
			if (!bDoorOpen)
			{
				bDoorOpen = true;
				closeDelay = 0.6f;
				ApplyMat();
				if (myAudio != null && doorOpen != null) myAudio.PlayOneShot(doorOpen, 0.6f);
				if (baldi != null) baldi.Hear(transform.position, 1f);
				if (baldib != null) baldib.Hear(transform.position, 1f);
			}
			closeDelay = 0.6f;
		}
		else if (bDoorOpen)
		{
			closeDelay -= Time.deltaTime;
			if (closeDelay <= 0f)
			{
				bDoorOpen = false;
				ApplyMat();
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		if (other.GetComponent<PlayerScript>() != null) player = other.transform;
	}

	private void OnTriggerEnter(Collider other)
	{
		OnTriggerStay(other);
	}

	public void LockDoor(float time)
	{
		bDoorLocked = true;
		lockTime = Mathf.Max(lockTime, time);
		bDoorOpen = false;
		ApplyMat();
	}

	public void UnlockDoor()
	{
		bDoorLocked = false;
		lockTime = 0f;
		requirementMet = true;
		ApplyMat();
	}
}
