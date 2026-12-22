using UnityEngine;

public class NumBallScript : MonoBehaviour
{
	private Transform player;

	[SerializeField]
	private int num;

	[SerializeField]
	private MathMachineScript mathMachine;

	public bool canBePickedUp;

	public bool inClassRoom;

	public float failSave;

	public Collider classRoom;

	private SubtitleManager sm;

	public GameControllerScript gc;

	private SpriteRenderer sprite;

	private Animator balloonAnimator;

	private void Start()
	{
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (gc != null && gc.playerTransform != null) player = gc.playerTransform;
		sm = FindObjectOfType<SubtitleManager>();
		sprite = GetComponent<SpriteRenderer>();
		balloonAnimator = GetComponent<Animator>();
	}

	private void Update()
	{
		if (player == null || !canBePickedUp || inClassRoom) return;
		if (Vector3.Distance(base.transform.position, player.position) < 1.5f)
		{
			if (mathMachine != null) mathMachine.Pickup(num, base.gameObject);
			PlayPopSound();
			base.gameObject.SetActive(false);
		}
	}

	private void FixedUpdate()
	{
		if (player == null || !canBePickedUp || inClassRoom) return;
		Vector3 vector = player.position - base.transform.position;
		if (vector.magnitude < 8f)
		{
			base.transform.position += vector.normalized * Time.fixedDeltaTime * 2f;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.CompareTag("Player") && inClassRoom)
		{
			failSave = 1f;
			TeleportToRandomPositionInClassroom();
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("Player") && inClassRoom)
		{
			failSave = 1f;
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other != null && other.CompareTag("Player"))
		{
			failSave = 0f;
		}
	}

	private void PlayPopSound()
	{
		if (mathMachine != null && mathMachine.pop != null)
		{
			AudioSource component = GetComponent<AudioSource>();
			if (component != null) component.PlayOneShot(mathMachine.pop);
		}
	}

	private void TeleportToRandomPositionInClassroom()
	{
		if (classRoom == null) return;
		Bounds bounds = classRoom.bounds;
		Vector3 position = new Vector3(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y), Random.Range(bounds.min.z, bounds.max.z));
		base.transform.position = position;
	}
}
