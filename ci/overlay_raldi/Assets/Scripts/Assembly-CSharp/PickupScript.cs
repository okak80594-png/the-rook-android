using UnityEngine;

public class PickupScript : MonoBehaviour
{
	public GameControllerScript gc;

	public Transform player;

	public int ID;

	private int initialID;

	private bool lethal;

	private bool isWandering;

	private float moveSpeed;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	public Vector3 target;

	private SubtitleManager sm;

	public float respawnTime;

	public bool up;

	private AudioSource audioDevice;

	public AudioClip respawnSound;

	public bool spawnedByMrBeast;

	public GameObject explosionSprite;

	public bool randomizable;

	private SpriteRenderer sprite;

	public KillbindScirpt ks;

	public bool randomize;

	private void Awake()
	{
		initialID = ID;
		sprite = GetComponent<SpriteRenderer>();
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
	}

	private void Start()
	{
		if (randomize)
		{
			Randomize();
		}
		ChangeItemTexture();
		if (spawnedByMrBeast)
		{
			isWandering = true;
			moveSpeed = 5f;
			if (wanderTarget == null)
			{
				GameObject gameObject = new GameObject("MrBeastItemTarget");
				wanderTarget = gameObject.transform;
			}
			if (wanderer != null) wanderer.GetNewTarget();
		}
	}

	private void Update()
	{
		if (!(Input.GetMouseButtonDown(0) || RaldiMobileInput.PrimaryClickDown()) || Time.timeScale == 0f)
		{
			return;
		}
		Camera main = Camera.main;
		if (main == null || player == null) return;
		Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit) || hit.collider == null) return;
		if (hit.collider.gameObject != base.gameObject && hit.collider.transform != base.transform) return;
		if (Vector3.Distance(player.position, base.transform.position) > 10f) return;
		if (ID == 5 && gc != null && gc.cs != null && gc.cs.isActiveAndEnabled)
		{
			Despawn();
			gc.CollectItem(ID);
			return;
		}
		if (gc != null)
		{
			gc.CollectItem(ID);
		}
		Despawn();
	}

	private void FixedUpdate()
	{
		if (!isWandering || wanderTarget == null) return;
		base.transform.position = Vector3.MoveTowards(base.transform.position, wanderTarget.position, moveSpeed * Time.fixedDeltaTime);
		if ((base.transform.position - wanderTarget.position).magnitude < 1f)
		{
			if (wanderer != null)
			{
				wanderer.GetNewTarget();
				wanderTarget.position = wanderer.transform.position;
			}
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || gc == null) return;
		if (spawnedByMrBeast || lethal)
		{
			gc.CollectItem(ID);
			if (lethal) Explode();
			Despawn();
		}
	}

	private void Explode()
	{
		if (explosionSprite != null)
		{
			GameObject gameObject = Instantiate(explosionSprite, base.transform.position, Quaternion.identity);
			Destroy(gameObject, 2f);
		}
		if (gc != null && gc.player != null) gc.player.GameOver("Explosion");
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("Player") && isWandering && !spawnedByMrBeast)
		{
			base.transform.position = Vector3.MoveTowards(base.transform.position, other.transform.position, moveSpeed * Time.deltaTime);
		}
	}

	public void ChangeItemTexture()
	{
		if (sprite == null) sprite = GetComponent<SpriteRenderer>();
		if (sprite == null || gc == null || gc.itemTextures == null || gc.itemTextures.Length == 0) return;
		int num = Mathf.Clamp(ID, 0, gc.itemTextures.Length - 1);
		Sprite sprite2 = GameControllerScript.ConvertTextureToSprite(gc.itemTextures[num]);
		if (sprite2 != null) sprite.sprite = sprite2;
	}

	private void UseErrorSprite()
	{
		if (sprite != null && gc != null && gc.error != null) sprite.sprite = gc.error;
	}

	private void ChangeItemName()
	{
	}

	public void Randomize()
	{
		ID = Random.Range(1, 34);
		ChangeItemTexture();
	}

	public void ChangeID(int itemID)
	{
		ID = itemID;
		initialID = itemID;
		ChangeItemTexture();
	}

	private void Despawn()
	{
		if (sprite != null) sprite.enabled = false;
		base.gameObject.SetActive(false);
		if (respawnTime > 0f)
		{
			Invoke("Respawn", respawnTime);
		}
	}

	public void Respawn()
	{
		base.gameObject.SetActive(true);
		if (sprite != null) sprite.enabled = true;
		if (audioDevice != null && respawnSound != null) audioDevice.PlayOneShot(respawnSound);
	}
}
