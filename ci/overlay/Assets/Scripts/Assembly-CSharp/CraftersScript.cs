using UnityEngine;
using UnityEngine.AI;

public class CraftersScript : MonoBehaviour
{
	public bool db;
	public bool angry;
	public bool gettingAngry;
	public float anger;
	private float forceShowTime;
	public Transform player;
	public CharacterController cc;
	public Transform playerCamera;
	public Transform baldi;
	public NavMeshAgent baldiAgent;
	public GameObject sprite;
	public GameControllerScript gc;
	[SerializeField]
	private NavMeshAgent agent;
	public Renderer craftersRenderer;
	public SpriteRenderer spriteImage;
	public Sprite angrySprite;
	public Sprite normSprite;
	public Sprite virtualSprite;
	private AudioSource audioDevice;
	public AudioClip aud_happyWheels;
	public AudioClip aud_Virtual;
	public Transform wanderTarget;
	public GameObject explosion;
	public AILocationSelectorScript wanderer;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		if (sprite != null)
		{
			sprite.SetActive(false);
		}
		if (gc != null && gc.mode == "Endless" && agent != null)
		{
			agent.speed = 50f;
		}
	}

	private void Update()
	{
		if (forceShowTime > 0f)
		{
			forceShowTime -= Time.deltaTime;
		}
		if (gettingAngry)
		{
			anger += Time.deltaTime;
			if (anger >= 1f && !angry)
			{
				angry = true;
				bool useVirtual = Random.Range(0, 500) == 420;
				if (audioDevice != null)
				{
					audioDevice.clip = useVirtual ? aud_Virtual : aud_happyWheels;
					audioDevice.Play();
				}
				if (spriteImage != null)
				{
					spriteImage.sprite = useVirtual ? virtualSprite : angrySprite;
				}
			}
		}
		else if (anger > 0f)
		{
			anger -= Time.deltaTime;
		}
		if (angry)
		{
			if (gc == null)
			{
				return;
			}
			if (agent != null)
			{
				if (gc.mode == "custom")
				{
					agent.speed += ((float)PlayerPrefs.GetInt("disabled") / 10f) * 30f * Time.deltaTime;
				}
				else
				{
					agent.speed += 30f * Time.deltaTime;
				}
				TargetPlayer();
			}
			return;
		}
		if (agent == null || sprite == null)
		{
			return;
		}
		float destDist = (transform.position - agent.destination).magnitude;
		float playerDist = player != null ? (transform.position - player.position).magnitude : 999f;
		if ((destDist <= 20f && playerDist >= 60f) || forceShowTime > 0f)
		{
			sprite.SetActive(true);
		}
		else
		{
			sprite.SetActive(false);
		}
	}

	private void FixedUpdate()
	{
		Vector3 direction = player.position - transform.position;
		RaycastHit hit;
		bool seen = Physics.Raycast(transform.position + Vector3.up * 2f, direction, out hit, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore)
			&& hit.transform != null && hit.transform.tag == "Player"
			&& craftersRenderer != null && craftersRenderer.isVisible
			&& sprite != null && sprite.activeSelf;
		gettingAngry = seen;
	}

	public void GiveLocation(Vector3 location, bool flee)
	{
		if (!angry && agent != null && agent.isActiveAndEnabled)
		{
			agent.SetDestination(location);
			if (flee)
			{
				forceShowTime = 3f;
			}
		}
	}

	private void TargetPlayer()
	{
		if (player != null && agent != null)
		{
			agent.SetDestination(player.position);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.tag == "Player" && angry)
		{
			PlayerScript ps = other.GetComponent<PlayerScript>();
			angry = false;
			if (spriteImage != null)
			{
				spriteImage.sprite = normSprite;
			}
			if (gc != null)
			{
				bool endless = gc.mode == "Endless";
				if (agent != null)
				{
					agent.speed = endless ? 50f : 30f;
				}
				if (audioDevice != null)
				{
					audioDevice.Stop();
				}
				if (ps != null)
				{
					if (ps.ChargeTime > 0f)
					{
						ps.invinceFrames = 1f;
						gc.unlockTask(5);
						if (explosion != null)
						{
							Object.Instantiate(explosion, transform.position, Quaternion.identity);
						}
					}
					else if (cc != null && wanderer != null && wanderTarget != null && player != null)
					{
						cc.enabled = false;
						wanderer.GetNewTarget();
						player.position = wanderTarget.position;
						cc.enabled = true;
						if (sprite != null)
						{
							sprite.SetActive(false);
						}
					}
				}
			}
		}
	}
}
