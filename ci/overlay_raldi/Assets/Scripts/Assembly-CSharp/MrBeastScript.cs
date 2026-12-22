using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class MrBeastScript : MonoBehaviour
{
	public GameObject quarter;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	private NavMeshAgent agent;

	public float quarterCoolDown;

	public Vector3 challengeTeleport;

	public GameObject redCircle;

	public AudioClip aud_Hey;

	public AudioClip aud_ChallengeInstruct;

	public AudioClip aud_Congrats;

	public AudioClip aud_Wait;

	public AudioClip aud_WhoTheFuck;

	public AudioClip aud_WhyDoYou;

	private SubtitleManager sm;

	public float challengeCooldown;

	public bool db;

	private AudioSource audioDevice;

	public bool readyForChallenge;

	public Transform player;

	public bool angry;

	public GameControllerScript gc;

	public bool headingToHome;

	public Vector3 home;

	public Vector3 itemPos;

	public GameObject randomItem;

	public GameObject disable;

	public GameObject enable;

	public Animator beasticator;

	public CreditCard card;

	public float challengeTime;

	public bool doingChallenge;

	public AudioClip aud_MrBeastlovania;

	[SerializeField]
	private float pee;

	private float postTeleportCooldown;

	public PlayerScript ps;

	public GameObject cardUI;

	public AudioSource music;

	public AudioClip aud_MusicNoCopyright;

	public bool alreadyScreamed;

	public float randomCardCheckTimer;

	public bool chasing;

	private void Awake()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		if (sm == null) sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (gc != null)
		{
			if (ps == null) ps = gc.player;
			if (player == null) player = gc.playerTransform;
			if (wanderer == null) wanderer = gc.wanderer;
		}
		if (player == null && ps != null) player = ps.transform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject go = new GameObject("MrBeastWanderTarget");
			wanderTarget = go.transform;
		}
		if (card == null) card = FindObjectOfType<CreditCard>();
		if (challengeTime <= 0f) challengeTime = 60f;
		postTeleportCooldown = 1f;
		randomCardCheckTimer = 1f;
		if (beasticator == null) beasticator = GetComponent<Animator>();
		if (PlayerPrefs.GetInt("StreamerMode", 0) == 1)
		{
			if (music != null && aud_MusicNoCopyright != null)
			{
				if (music.clip != aud_MusicNoCopyright) { music.clip = aud_MusicNoCopyright; music.loop = true; }
				if (!music.isPlaying) music.Play();
			}
		}
		else if (music != null && aud_MrBeastlovania != null)
		{
			if (music.clip != aud_MrBeastlovania) { music.clip = aud_MrBeastlovania; music.loop = true; }
			if (!music.isPlaying) music.Play();
		}
	}

	private void Start()
	{
		if (doingChallenge && challengeTeleport != Vector3.zero)
		{
			base.transform.position = challengeTeleport + new Vector3(4f, 0f, 0f);
		}
		Wander();
	}

	private void Update()
	{
		if (quarterCoolDown > 0f) quarterCoolDown -= Time.deltaTime;
		if (challengeCooldown > 0f) challengeCooldown -= Time.deltaTime;
		if (postTeleportCooldown > 0f) postTeleportCooldown -= Time.deltaTime;
		if (randomCardCheckTimer > 0f) randomCardCheckTimer -= Time.deltaTime;
		if (doingChallenge)
		{
			challengeTime -= Time.deltaTime;
			if (challengeTime <= 0f)
			{
				ChallengeComplete();
			}
			return;
		}
		if (angry)
		{
			chasing = true;
			if (player != null && agent != null && agent.enabled)
			{
				agent.SetDestination(player.position);
			}
			return;
		}
		if (randomCardCheckTimer <= 0f)
		{
			randomCardCheckTimer = 2f;
			if (card != null && card.stolen)
			{
				readyForChallenge = true;
				if (cardUI != null && !cardUI.activeSelf) cardUI.SetActive(true);
				if (!alreadyScreamed)
				{
					alreadyScreamed = true;
					CreditCardStolen(0);
				}
			}
		}
		if (readyForChallenge && !doingChallenge && challengeCooldown <= 0f && postTeleportCooldown <= 0f && player != null)
		{
			float d = Vector3.Distance(base.transform.position, player.position);
			if (d <= 25f)
			{
				ChallengeStart();
			}
		}
		if (readyForChallenge && !doingChallenge && !angry && player != null && agent != null && agent.enabled)
		{
			float d = Vector3.Distance(base.transform.position, player.position);
			if (d <= 15f)
			{
				agent.SetDestination(player.position);
			}
			else if (!agent.pathPending && agent.remainingDistance < 1.5f && challengeCooldown <= 0f)
			{
				Wander();
			}
		}
		else if (!doingChallenge && !angry && agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1.5f && challengeCooldown <= 0f)
		{
			Wander();
		}
		if (beasticator != null)
		{
			beasticator.SetBool("angry", angry);
		}
	}

	private void FixedUpdate()
	{
		if (angry || doingChallenge || player == null || agent == null || !agent.enabled) return;
		if (postTeleportCooldown > 0f) return;
		bool nametag = gc != null && gc.player != null && gc.player.nametagActive;
		if (nametag) return;
		if (!readyForChallenge)
		{
			Vector3 direction = player.position - base.transform.position;
			float dist = direction.magnitude;
			if (dist <= 35f && !alreadyScreamed)
			{
				RaycastHit hitInfo;
				if (Physics.Raycast(base.transform.position + Vector3.up * 2f, direction, out hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.CompareTag("Player"))
				{
					alreadyScreamed = true;
					db = true;
					if (audioDevice != null && aud_Hey != null)
					{
						audioDevice.PlayOneShot(aud_Hey);
						if (sm != null) sm.Add2DSubtitle("*Hey! Do you want to participate in my YouTube challenge?*", aud_Hey.length, Color.white);
					}
					if (agent != null) agent.SetDestination(player.position);
				}
			}
			else if (!agent.pathPending && agent.remainingDistance < 1.5f)
			{
				Wander();
			}
		}
	}

	private void TargetPlayer()
	{
		chasing = true;
		if (player != null && agent != null && agent.enabled)
		{
			agent.SetDestination(player.position);
		}
	}

	private void Wander()
	{
		if (agent == null || !agent.enabled) return;
		if (wanderer != null && wanderTarget != null)
		{
			if (gc != null && gc.mode == "pizza" && gc.wanderTarget != null)
			{
				wanderTarget = gc.wanderTarget;
			}
			wanderer.GetNewTarget();
			agent.SetDestination(wanderTarget.position);
		}
		chasing = false;
		heartbeatWander();
	}

	public void SpawnQuarter()
	{
		if (quarter == null || quarterCoolDown > 0f) return;
		quarterCoolDown = 30f;
		Vector3 offset = new Vector3(Random.Range(-2f, 2f), 2f, Random.Range(-2f, 2f));
		GameObject q = Instantiate(quarter, base.transform.position + offset, Quaternion.identity);
		if (q != null)
		{
			PickupScript pick = q.GetComponent<PickupScript>();
			if (pick != null)
			{
				pick.spawnedByMrBeast = false;
				pick.gc = gc;
				pick.player = player;
			}
		}
	}

	private void ChallengeStart()
	{
		if (doingChallenge || angry || challengeCooldown > 0f) return;
		if (player == null) return;
		doingChallenge = true;
		chasing = false;
		challengeTime = 60f;
		challengeCooldown = 10f;
		if (agent != null && agent.enabled)
		{
			agent.Warp(challengeTeleport + new Vector3(4f, 0f, 0f));
			agent.SetDestination(challengeTeleport + new Vector3(4f, 0f, 0f));
		}
		else
		{
			base.transform.position = challengeTeleport + new Vector3(4f, 0f, 0f);
		}
		player.position = challengeTeleport + new Vector3(-4f, 0f, 0f);
		if (redCircle != null)
		{
			redCircle.SetActive(true);
		}
		if (disable != null) disable.SetActive(false);
		if (enable != null) enable.SetActive(true);
		if (cardUI != null) cardUI.SetActive(false);
		if (audioDevice != null && aud_ChallengeInstruct != null)
		{
			audioDevice.PlayOneShot(aud_ChallengeInstruct);
			if (sm != null) sm.Add2DSubtitle("*I trapped 100 subscribers in Raldi's Basics, and last one to leave gets a random item, starting now!*", aud_ChallengeInstruct.length, Color.white);
		}
		if (beasticator != null) beasticator.SetTrigger("challenge");
	}

	public void ChallengeComplete()
	{
		if (!doingChallenge) return;
		doingChallenge = false;
		chasing = false;
		readyForChallenge = false;
		challengeCooldown = 30f;
		if (redCircle != null) redCircle.SetActive(false);
		if (disable != null) disable.SetActive(false);
		if (enable != null) enable.SetActive(false);
		if (audioDevice != null && aud_Congrats != null)
		{
			audioDevice.PlayOneShot(aud_Congrats);
			if (sm != null) sm.Add2DSubtitle("*Congrats, you won my challenge. Here's your prize, see you next video!*", aud_Congrats.length, Color.white);
		}
		if (gc != null)
		{
			int id = gc.GetRandomItemID();
			bool spawned = false;
			if (randomItem != null)
			{
				Vector3 pos = itemPos != Vector3.zero ? itemPos : (player != null ? player.position + Vector3.up : base.transform.position);
				GameObject item = Instantiate(randomItem, pos, Quaternion.identity);
				if (item != null)
				{
					PickupScript pick = item.GetComponent<PickupScript>();
					if (pick != null)
					{
						pick.ChangeID(id);
						pick.gc = gc;
						pick.player = player;
						spawned = true;
					}
					else
					{
						Destroy(item);
					}
				}
			}
			if (!spawned) gc.CollectItem(id);
		}
		if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(1000, "Won MrBeast's challenge");
	}

	public void ChallengeFailed()
	{
		if (!doingChallenge) return;
		doingChallenge = false;
		readyForChallenge = false;
		challengeCooldown = 25f;
		challengeTime = 0f;
		if (redCircle != null) redCircle.SetActive(false);
		if (disable != null) disable.SetActive(false);
		if (enable != null) enable.SetActive(false);
		StartCoroutine(WhoTheFuck());
		StartCoroutine(WhyDoYou());
		StartCoroutine(FailAngerDelay());
	}

	public void Hear(Vector3 soundLocation)
	{
		if (angry || doingChallenge || agent == null || !agent.enabled) return;
		Vector3 dir = soundLocation - base.transform.position;
		if (dir.magnitude > 80f) return;
		agent.SetDestination(soundLocation);
		if (beasticator != null) beasticator.SetTrigger("Hear");
	}

	private bool CheckForCreditCard(int checkType)
	{
		if (card != null)
		{
			if (card.stolen || card.beenStolen)
			{
				readyForChallenge = true;
				CreditCardStolen(checkType);
				return true;
			}
			return false;
		}
		if (PlayerPrefs.GetInt("ConfusedBeast", 0) == 1)
		{
			readyForChallenge = true;
			return true;
		}
		return false;
	}

	private void CreditCardStolen(int realizationType)
	{
		readyForChallenge = true;
		if (cardUI != null) cardUI.SetActive(true);
		if (realizationType == 1) StartCoroutine(WhyDoYou());
		else if (!alreadyScreamed) StartCoroutine(WhoTheFuck());
		alreadyScreamed = true;
	}

	private IEnumerator WhoTheFuck()
	{
		if (audioDevice == null || aud_WhoTheFuck == null) yield break;
		audioDevice.PlayOneShot(aud_WhoTheFuck);
		if (sm != null) sm.Add2DSubtitle("*WHO THE FUCK STOLE MY CREDIT CARD?!*", aud_WhoTheFuck.length, Color.white);
		yield return new WaitForSeconds(aud_WhoTheFuck.length);
	}

	private IEnumerator WhyDoYou()
	{
		if (audioDevice == null || aud_WhyDoYou == null) yield break;
		audioDevice.PlayOneShot(aud_WhyDoYou);
		if (sm != null) sm.Add2DSubtitle("*Why do you keep doing this to me?*", aud_WhyDoYou.length, Color.white);
		yield return new WaitForSeconds(aud_WhyDoYou.length);
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null || !other.CompareTag("Player")) return;
		if (doingChallenge || angry) return;
		if (readyForChallenge && challengeCooldown <= 0f)
		{
			ChallengeStart();
		}
		else if (card != null && card.stolen && !alreadyScreamed)
		{
			CreditCardStolen(0);
		}
	}
	private void heartbeatWander()
	{
		if (agent == null || !agent.enabled) return;
	}

	private IEnumerator FailAngerDelay()
	{
		yield return new WaitForSeconds(2f);
		if (!doingChallenge)
		{
			angry = true;
			chasing = true;
			if (audioDevice != null && aud_Wait != null) audioDevice.PlayOneShot(aud_Wait);
			TargetPlayer();
		}
	}

}
