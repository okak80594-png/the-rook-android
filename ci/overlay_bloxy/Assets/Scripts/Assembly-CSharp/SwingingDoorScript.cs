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
		Vector3 toDoor = transform.position - player.position;
		toDoor.y = 0f;
		float dist = toDoor.magnitude;
		if (!bDoorLocked && dist < 4.5f)
		{
			closeDelay = 0.6f;
			if (!bDoorOpen && requirementMet && WantsOpen(toDoor, 4.5f))
			{
				bDoorOpen = true;
				ApplyMat();
				if (myAudio != null && doorOpen != null) myAudio.PlayOneShot(doorOpen, 0.6f);
				if (baldi != null) baldi.Hear(transform.position, 1f);
				if (baldib != null) baldib.Hear(transform.position, 1f);
			}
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

	private bool WantsOpen(Vector3 toDoor, float maxDist)
	{
		float dist = toDoor.magnitude;
		if (dist > maxDist || dist < 0.001f) return false;
		Vector3 flat = toDoor;
		flat.y = 0f;
		if (flat.sqrMagnitude > 0.0001f && Vector3.Dot(player.forward, flat.normalized) < 0.12f) return false;
		BloxyInputManager bim = BloxyInputManager.Instance;
		if (bim == null) return false;
		return bim.GetActionDown("Interact") || bim.PrimaryClickDown();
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
