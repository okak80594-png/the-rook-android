using System.Collections;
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

	public Transform raldi;

	public Transform dave;

	public Transform mark;

	public NavMeshAgent baldiAgent;

	public NavMeshAgent raldiAgent;

	public NavMeshAgent daveAgent;

	public NavMeshAgent markAgent;

	public GameObject sprite;

	public GameControllerScript gc;

	[SerializeField]
	private NavMeshAgent agent;

	public Renderer craftersRenderer;

	public SpriteRenderer spriteImage;

	private Sprite neutralSprite;

	public Sprite angrySprite;

	private AudioSource audioDevice;

	public AudioSource buzzSource;

	public AudioClip aud_Intro;

	public AudioClip aud_Loop;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	public float coolDown;

	private Vector3 previous;

	private SubtitleManager sm;

	private CapsuleCollider trigger;

	public float angerCooldown;

	public PlayerScript ps;

	public GameObject attackingCrafters;

	private float fadeDuration;

	private float fadeTimer;

	private bool isFadingIn;

	private bool isFadingOut;

	[SerializeField]
	private float pee;

	private float postAngerCooldown;

	public bool isMexican;

	public Color lastCol;

	public GameObject[] sprites;

	public NavMeshAgent Agent => agent != null ? agent : (agent = GetComponent<NavMeshAgent>());

	private void Start()
	{
		if (agent == null) agent = GetComponent<NavMeshAgent>();
		if (audioDevice == null) audioDevice = GetComponent<AudioSource>();
		if (sm == null) sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (ps == null && player != null) ps = player.GetComponent<PlayerScript>();
		if (wanderTarget == null)
		{
			GameObject go = new GameObject("CraftersWanderTarget");
			wanderTarget = go.transform;
		}
		if (trigger == null) trigger = GetComponent<CapsuleCollider>();
		if (spriteImage != null) neutralSprite = spriteImage.sprite;
		if (sprite != null) sprite.SetActive(false);
		if (angrySprite == null && sprites != null && sprites.Length > 0)
		{
			// optional alternate sprites are left as configured in the scene
		}
		if (agent != null && agent.enabled)
		{
			agent.speed = 15f;
		}
		previous = base.transform.position;
		fadeDuration = 0.25f;
		Wander();
	}

	private void Update()
	{
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (angerCooldown > 0f) angerCooldown -= Time.deltaTime;
		if (postAngerCooldown > 0f) postAngerCooldown -= Time.deltaTime;
		if (forceShowTime > 0f) forceShowTime -= Time.deltaTime;
		if (gettingAngry && !angry)
		{
			anger += Time.deltaTime;
			if (anger >= 1f && postAngerCooldown <= 0f)
			{
				angry = true;
				anger = 1f;
				angerCooldown = 0f;
				if (audioDevice != null && aud_Intro != null)
				{
					audioDevice.PlayOneShot(aud_Intro);
				}
				if (sm != null) sm.Add3DSubtitle("*Arts and Crafters growls!*", 1.5f, Color.white, base.transform, audioDevice);
				if (spriteImage != null && angrySprite != null) spriteImage.sprite = angrySprite;
				if (sprite != null) sprite.SetActive(true);
				TargetPlayer();
			}
		}
		else if (!angry && anger > 0f)
		{
			anger -= Time.deltaTime * 0.5f;
			if (anger < 0f) anger = 0f;
		}
		if (angry)
		{
			if (agent != null && agent.enabled)
			{
				agent.speed = Mathf.Min(agent.speed + 60f * Time.deltaTime, 100f);
			}
			TargetPlayer();
			if (audioDevice != null && aud_Loop != null)
			{
				if (audioDevice.clip != aud_Loop) { audioDevice.clip = aud_Loop; audioDevice.loop = true; }
				if (!audioDevice.isPlaying) audioDevice.Play();
			}
			if (spriteImage != null)
			{
				Color c = spriteImage.color;
				c.r = 1f; c.g = 1f; c.b = 1f; c.a = 1f;
				spriteImage.color = c;
			}
			if (sprite != null && !sprite.activeSelf) sprite.SetActive(true);
		}
		else if (sprite != null)
		{
			bool show = false;
			if (player != null)
			{
				float dist = Vector3.Distance(base.transform.position, player.position);
				show = forceShowTime > 0f || (gettingAngry && dist <= 40f) || (anger > 0.05f && dist <= 30f);
			}
			if (show && !sprite.activeSelf)
			{
				sprite.SetActive(true);
				FadeInSprite();
			}
			else if (!show && sprite.activeSelf && forceShowTime <= 0f)
			{
				FadeOutSprite();
			}
			if (spriteImage != null && isFadingIn)
			{
				Color c = spriteImage.color;
				c.a = Mathf.MoveTowards(c.a, 1f, Time.deltaTime * (1f / Mathf.Max(0.01f, fadeDuration)));
				spriteImage.color = c;
				if (c.a >= 0.999f) isFadingIn = false;
			}
			else if (spriteImage != null && isFadingOut)
			{
				Color c = spriteImage.color;
				c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * (1f / Mathf.Max(0.01f, fadeDuration)));
				spriteImage.color = c;
				if (c.a <= 0.001f)
				{
					isFadingOut = false;
					if (!angry) sprite.SetActive(false);
				}
			}
		}
		if (spriteImage != null && !isFadingIn && !isFadingOut)
		{
			lastCol = spriteImage.color;
		}
	}

	private void FixedUpdate()
	{
		if (player == null) return;
		bool visible = true;
		if (craftersRenderer != null) visible = craftersRenderer.isVisible;
		bool line = false;
		Vector3 direction = player.position - base.transform.position;
		RaycastHit hitInfo;
		if (Physics.Raycast(base.transform.position + Vector3.up * 2f, direction, out hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.CompareTag("Player"))
		{
			line = true;
		}
		bool aggressive = PlayerPrefs.GetInt("AggressiveCrafters", 0) == 1;
		bool nametag = gc != null && gc.player != null && gc.player.nametagActive;
		if (angry)
		{
			if (player != null && agent != null && agent.enabled)
			{
				agent.SetDestination(player.position);
			}
			return;
		}
		bool canGetAngry = false;
		if (gc != null && !nametag)
		{
			if (aggressive) canGetAngry = line && visible && Vector3.Distance(base.transform.position, player.position) < 60f;
			else canGetAngry = gc.notebooks >= 7 && line && visible && sprite != null && sprite.activeSelf;
		}
		gettingAngry = canGetAngry && postAngerCooldown <= 0f;
		if (!gettingAngry && agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 1.5f && coolDown <= 0f)
		{
			Wander();
		}
		if (!gettingAngry && sprite != null && !sprite.activeSelf && forceShowTime <= 0f && agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance > 5f)
		{
			// keep invisible when far away
		}
	}

	private void KillNPCs()
	{
		StartCoroutine(KillSingleNPC(baldiAgent));
		StartCoroutine(KillSingleNPC(raldiAgent));
		StartCoroutine(KillSingleNPC(daveAgent));
		StartCoroutine(KillSingleNPC(markAgent));
		if (baldiAgent == null && baldi != null) StartCoroutine(KillSingleNPC(baldi.GetComponent<NavMeshAgent>()));
		if (raldiAgent == null && raldi != null) StartCoroutine(KillSingleNPC(raldi.GetComponent<NavMeshAgent>()));
		if (daveAgent == null && dave != null) StartCoroutine(KillSingleNPC(dave.GetComponent<NavMeshAgent>()));
		if (markAgent == null && mark != null) StartCoroutine(KillSingleNPC(mark.GetComponent<NavMeshAgent>()));
	}

	private IEnumerator KillSingleNPC(NavMeshAgent npc)
	{
		if (npc == null || !npc.gameObject.activeSelf) yield break;
		Vector3 pos = npc.transform.position;
		if (Vector3.Distance(pos, base.transform.position) > 50f) yield break;
		if (sm != null) sm.Add3DSubtitle("*Poof!*", 1f, Color.white, npc.transform);
		Vector3 far = pos + Vector3.down * 100f;
		if (npc.enabled) npc.Warp(far);
		yield return new WaitForSeconds(0.1f);
		if (npc != null) npc.gameObject.SetActive(false);
	}

	public void GiveLocation(Vector3 location, bool flee)
	{
		if (angry || agent == null || !agent.enabled) return;
		agent.SetDestination(location);
		forceShowTime = flee ? 3f : 1f;
		if (flee)
		{
			gettingAngry = false;
		}
	}

	public void TargetPlayer()
	{
		if (player == null || agent == null || !agent.enabled) return;
		agent.SetDestination(player.position);
		coolDown = 0.5f;
	}

	private void Wander()
	{
		if (agent == null || !agent.enabled) return;
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTarget();
			agent.SetDestination(wanderTarget.position);
		}
		coolDown = 1f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Player") && angry)
		{
			GiveConsequence();
		}
	}

	public void Reset()
	{
		angry = false;
		gettingAngry = false;
		anger = 0f;
		forceShowTime = 0f;
		postAngerCooldown = 10f;
		angerCooldown = 0f;
		isFadingIn = false;
		isFadingOut = false;
		if (audioDevice != null) audioDevice.Stop();
		if (spriteImage != null)
		{
			if (neutralSprite != null) spriteImage.sprite = neutralSprite;
			Color c = spriteImage.color;
			c.r = 1f; c.g = 1f; c.b = 1f; c.a = 0f;
			spriteImage.color = c;
		}
		if (sprite != null) sprite.SetActive(false);
		if (agent != null && agent.enabled)
		{
			agent.speed = 15f;
		}
		Wander();
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Player") && angry)
		{
			GiveConsequence();
		}
	}

	public void GiveConsequence()
	{
		if (postAngerCooldown > 5f) return;
		if (sm != null) sm.Add3DSubtitle("*STATIC*", 1.5f, Color.white, base.transform, audioDevice);
		if (gc != null)
		{
			if (gc.mode != "endless" && gc.mode != "pizza")
			{
				gc.DespawnCrafters();
			}
			if (gc.wanderer != null && ps != null && !ps.gameOver)
			{
				gc.wanderer.Teleport();
				Vector3 dest = gc.wanderer.transform.position;
				Vector3 p = dest + Vector3.up * 4f;
				if (ps.cc != null)
				{
					ps.cc.enabled = false;
					ps.transform.position = p;
					ps.cc.enabled = true;
				}
				else
				{
					ps.transform.position = p;
				}
			}
		}
		if (ScoreManager.Instance != null)
		{
			ScoreManager.Instance.AddScore(500, "Survived the Crafters");
		}
		if (sm != null) sm.RemoveSubtitle("*STATIC*");
		Reset();
	}

	private IEnumerator IntroThenLoop(AudioClip introClip, AudioClip loopClip)
	{
		if (audioDevice == null) yield break;
		if (introClip != null)
		{
			audioDevice.loop = false;
			audioDevice.clip = introClip;
			audioDevice.Play();
			yield return new WaitForSeconds(introClip.length);
		}
		if (loopClip != null)
		{
			audioDevice.loop = true;
			audioDevice.clip = loopClip;
			audioDevice.Play();
		}
	}

	private void FadeInSprite()
	{
		isFadingIn = true;
		isFadingOut = false;
		if (spriteImage != null)
		{
			Color c = spriteImage.color;
			c.a = 0f;
			spriteImage.color = c;
		}
	}

	private void FadeOutSprite()
	{
		isFadingOut = true;
		isFadingIn = false;
	}
}
