using UnityEngine.AI;
using UnityEngine;

public class SlendermanScript : MonoBehaviour
{
	public bool db;
	public Transform player;
	public AILocationSelectorScript wanderer;
	public GameControllerScript gc;
	public float coolDown;
	public float collectionGameCoolDown;
	private NavMeshAgent agent;
	public PlayerScript ps;
	public SlendermanController sc;
	public bool isFuckinMad;
	public GameObject collec;
	public GameObject jumpscare;
	public SpriteRenderer sprit;
	public Sprite NormalSprite;
	public Sprite ANGERSprite;
	public Sprite diethSprite;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		Wander();
		if (gc != null && gc.mode == "Custom" && agent != null)
		{
			agent.speed = (float)PlayerPrefs.GetInt("slender", 0) / 10f * 20f;
		}
	}

	private void Update()
	{
		if (collectionGameCoolDown > 0f) collectionGameCoolDown -= Time.deltaTime;
		if (coolDown > 0f) coolDown -= Time.deltaTime;
	}

	private void FixedUpdate()
	{
		if (player == null)
		{
			return;
		}
		if (!isFuckinMad)
		{
			if (collectionGameCoolDown >= 0f && sprit != null)
			{
				sprit.sprite = NormalSprite;
			}
			Vector3 origin = transform.position + Vector3.up * 1.5f;
			Vector3 dir = player.position - origin;
			RaycastHit hit;
			bool sees = Physics.Raycast(origin, dir, out hit, float.PositiveInfinity, LayerMask.GetMask(new string[] { "Default", "Window", "Player" })) && hit.transform != null && hit.transform.CompareTag("Player");
			if (sees && sc != null && !sc.collectionStarted && collectionGameCoolDown <= 0f)
			{
				db = true;
				TargetPlayer();
				return;
			}
			db = false;
			if (agent != null && (coolDown <= 0f || agent.velocity.magnitude < 1f))
			{
				Wander();
			}
		}
		else
		{
			if (agent != null)
			{
				agent.SetDestination(player.position);
			}
			coolDown = 1f;
			if (sprit != null)
			{
				sprit.sprite = ANGERSprite;
			}
		}
	}

	private void Wander()
	{
		if (wanderer != null && agent != null)
		{
			wanderer.GetNewTarget();
			agent.SetDestination(wanderer.transform.position);
			coolDown = 1f;
		}
	}

	private void TargetPlayer()
	{
		if (player != null && agent != null)
		{
			agent.SetDestination(player.position);
			coolDown = 1f;
		}
	}

	private void OnTriggerEnter(Collider col)
	{
		if (col == null || !col.CompareTag("Player"))
		{
			return;
		}
		if (sc != null && !sc.collectionStarted && collectionGameCoolDown <= 0f)
		{
			bool hasDeathItem = false;
			if (gc != null && gc.item != null && gc.itemSelected >= 0 && gc.itemSelected < gc.item.Length && gc.item[gc.itemSelected] != null && gc.item[gc.itemSelected].ID == 19)
			{
				hasDeathItem = true;
			}
			if (hasDeathItem)
			{
				collectionGameCoolDown = 25f;
				if (sprit != null) sprit.sprite = diethSprite;
			}
			else
			{
				if (collec != null)
				{
					collec.SetActive(false);
					collec.SetActive(true);
				}
				if (sc != null) sc.StartCollect();
			}
		}
		else if (sc != null && sc.collectionStarted && sc.collectionTimer <= 0f)
		{
			StartCoroutine(sc.jumpTheScare());
			sc.EndCollect();
		}
	}
}
