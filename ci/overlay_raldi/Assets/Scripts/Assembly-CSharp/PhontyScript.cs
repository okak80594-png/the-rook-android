using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public class PhontyScript : MonoBehaviour
{
	public bool db;

	public bool chasing;

	public Transform player;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public float coolDown;

	private NavMeshAgent agent;

	private AudioSource audioDevice;

	public GameControllerScript gc;

	private SubtitleManager sm;

	public PlayerScript ps;

	public TMP_Text time;

	public float musicTime;

	public Animator phontySprite;

	public FirstPrizeSpriteScript rotation;

	public DrReflexSpriteScript rotationAnimated;

	public bool active;

	public AudioClip[] aud_Music;

	public AudioClip aud_StartRemembering;

	public AudioClip aud_Angry;

	public AudioClip aud_Wind;

	private float defaultMusicTime;

	public GameObject cloth;

	public float timeSpeed;

	public GameObject shotPlayer;

	public Vector3 locationOfSound;

	public float currentPriority;

	public bool antiHearing;

	public float antiHearingTime;

	public float moveTime;

	public bool moved;

	public bool isWandering;

	private float speed;

	public bool goingToSound;

	public AudioSource musicSource;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		if (musicSource == null) musicSource = audioDevice;
		if (sm == null) sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (gc != null)
		{
			if (ps == null) ps = gc.player;
			if (player == null && gc.playerTransform != null) player = gc.playerTransform;
			if (wanderer == null) wanderer = gc.wanderer;
		}
		if (player == null && ps != null) player = ps.transform;
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject go = new GameObject("PhontyWanderTarget");
			wanderTarget = go.transform;
		}
		if (phontySprite == null) phontySprite = GetComponent<Animator>();
		if (timeSpeed <= 0f) timeSpeed = 1f;
		if (musicTime <= 0f) musicTime = 60f;
		defaultMusicTime = musicTime;
		if (wanderer != null)
		{
			wanderer.Phonty();
			if (agent != null && agent.enabled)
			{
				agent.Warp(wanderer.transform.position + Vector3.up * 4f);
			}
			else
			{
				base.transform.position = wanderer.transform.position + Vector3.up * 4f;
			}
		}
		Vector3 e = base.transform.eulerAngles;
		e.y = Random.Range(0f, 360f);
		base.transform.rotation = Quaternion.Euler(e.x, e.y, e.z);
		if (sm != null) sm.Add3DSubtitle("*Phonograph Music*", 2f, Color.white, base.transform, audioDevice);
		active = true;
		Wind();
		if (PlayerPrefs.GetInt("InstaPhonty", 0) == 1)
		{
			musicTime = Mathf.Min(musicTime, 10f);
		}
		if (time != null) time.text = Mathf.Max(0f, musicTime).ToString();
	}

	private void Update()
	{
		if (active)
		{
			musicTime -= Time.deltaTime * Mathf.Max(0.01f, timeSpeed);
			if (musicTime < 0f) musicTime = 0f;
			if (time != null) time.text = Mathf.Max(0f, musicTime).ToString();
			if (musicSource != null && !musicSource.isPlaying && aud_Music != null && aud_Music.Length > 0 && musicTime > 0f)
			{
				WindNextTrack();
			}
			if (musicTime <= 0f && !chasing)
			{
				StartCoroutine(Activate());
			}
		}
		if (antiHearingTime > 0f)
		{
			antiHearingTime -= Time.deltaTime;
			if (antiHearingTime <= 0f) antiHearing = false;
		}
		if (!(Input.GetMouseButtonDown(0) || RaldiMobileInput.PrimaryClickDown()) || Time.timeScale == 0f) return;
		Camera cam = Camera.main;
		if (cam == null) return;
		Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit) || hit.transform == null) return;
		if (hit.transform != base.transform && !hit.transform.IsChildOf(base.transform)) return;
		if (player != null && Vector3.Distance(player.position, base.transform.position) > 12f) return;
		if (chasing) return;
		musicTime = defaultMusicTime;
		if (time != null) time.text = Mathf.CeilToInt(musicTime).ToString();
		Wind();
	}

	private void FixedUpdate()
	{
		if (!active || agent == null || !agent.enabled) return;
		if (antiHearingTime > 0f)
		{
			antiHearingTime -= Time.deltaTime;
			if (antiHearingTime <= 0f) antiHearing = false;
		}
		if (goingToSound)
		{
			if (locationOfSound != Vector3.zero && !moved)
			{
				agent.SetDestination(locationOfSound);
				moved = true;
				coolDown = 1f;
			}
			if (!agent.pathPending && agent.remainingDistance < 1.5f)
			{
				goingToSound = false;
				moved = false;
				isWandering = false;
				currentPriority = 0f;
				Wander();
			}
			return;
		}
		if (player == null) return;
		Vector3 head = base.transform.position + Vector3.up * 2f;
		Vector3 dir = player.position - head;
		bool los = false;
		RaycastHit hit;
		if (!antiHearing && Physics.Raycast(head, dir, out hit, Mathf.Max(40f, 60f), 769, QueryTriggerInteraction.Ignore) && hit.transform != null && hit.transform.CompareTag("Player"))
		{
			los = true;
		}
		bool nametag = gc != null && gc.player != null && gc.player.nametagActive;
		if (los && !nametag)
		{
			TargetPlayer();
		}
		else if (!agent.pathPending && agent.remainingDistance < 1.5f && coolDown <= 0f)
		{
			Wander();
		}
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (phontySprite != null) phontySprite.SetBool("chasing", chasing);
	}

	private void Wander()
	{
		chasing = false;
		goingToSound = false;
		isWandering = true;
		if (agent == null || !agent.enabled) return;
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.Phonty();
			agent.SetDestination(wanderTarget.position);
		}
		coolDown = 1f;
	}

	public void TargetPlayer()
	{
		if (player == null || agent == null || !agent.enabled) return;
		chasing = true;
		goingToSound = false;
		isWandering = false;
		agent.SetDestination(player.position);
		coolDown = 1f;
		currentPriority = 0f;
	}

	public void Hear(Vector3 soundLocation, float priority)
	{
		if (antiHearing || priority < currentPriority) return;
		if (player != null && Vector3.Distance(soundLocation, base.transform.position) > 80f) return;
		locationOfSound = soundLocation;
		currentPriority = priority;
		goingToSound = true;
		moved = false;
		isWandering = false;
		if (agent != null && agent.enabled)
		{
			agent.SetDestination(soundLocation);
			moved = true;
		}
		coolDown = 1f;
	}

	public void ActivateAntiHearing(float t)
	{
		locationOfSound = Vector3.zero;
		Wander();
		governingResetPriority();
		antiHearing = true;
		antiHearingTime = t;
	}

	private IEnumerator Activate()
	{
		if (chasing) yield break;
		active = true;
		chasing = true;
		goingToSound = false;
		if (aud_StartRemembering != null && audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_StartRemembering);
			if (sm != null) sm.Add3DSubtitle("*Remember...*", aud_StartRemembering.length, Color.white, base.transform, audioDevice);
			yield return new WaitForSeconds(aud_StartRemembering.length);
		}
		if (aud_Angry != null && audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_Angry);
			if (sm != null) sm.Add3DSubtitle("*Phonty is angry!*", aud_Angry.length, Color.red, base.transform, audioDevice);
		}
		if (shotPlayer != null) shotPlayer.SetActive(true);
		StartCoroutine(DarkenAmbientLight());
		StartCoroutine(MuteAllAudioSources(5f));
		Wind();
		if (player != null && agent != null && agent.enabled) agent.SetDestination(player.position);
	}

	private void Wind()
	{
		active = true;
		if (aud_Wind != null && audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_Wind);
		}
		AudioSource src = musicSource != null ? musicSource : audioDevice;
		if (src == null) return;
		if (aud_Music != null && aud_Music.Length > 0)
		{
			AudioClip clip = aud_Music[Random.Range(0, aud_Music.Length)];
			if (clip != null)
			{
				src.clip = clip;
				src.loop = true;
				src.pitch = 1f;
				src.Play();
			}
		}
		else if (src.clip != null)
		{
			src.loop = true;
			src.Play();
		}
	}

	private void OnEnable()
	{
		if (audioDevice == null) return;
		if (musicTime <= 0f) musicTime = 60f;
		if (!audioDevice.isPlaying && audioDevice.clip != null) audioDevice.Play();
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player")) return;
		if (PlayerPrefs.GetInt("WeakBald", 0) == 1) return;
		if (!active) return;
		if (ps == null && other != null) ps = other.GetComponent<PlayerScript>();
		if (ps == null || ps.gameOver) return;
		if (aud_Angry != null && audioDevice != null) audioDevice.PlayOneShot(aud_Angry);
		if (shotPlayer != null) shotPlayer.SetActive(true);
		StartCoroutine(DarkenAmbientLight());
		StartCoroutine(MuteAllAudioSources(5f));
		ps.GameOver("Phonty");
	}

	private IEnumerator DarkenAmbientLight()
	{
		Color from = RenderSettings.ambientLight;
		Color to = new Color(0.05f, 0.05f, 0.05f, 1f);
		float t = 0f;
		while (t < 1f)
		{
			t += Time.deltaTime;
			RenderSettings.ambientLight = Color.Lerp(from, to, Mathf.Clamp01(t));
			yield return null;
		}
		RenderSettings.ambientLight = to;
	}

	private IEnumerator MuteAllAudioSources(float muteTime)
	{
		AudioSource[] sources = FindObjectsOfType<AudioSource>();
		float[] vols = new float[sources.Length];
		for (int i = 0; i < sources.Length; i++)
		{
			if (sources[i] == null) continue;
			vols[i] = sources[i].volume;
			if (sources[i] != audioDevice && sources[i] != musicSource)
			{
				sources[i].volume = 0f;
			}
		}
		yield return new WaitForSeconds(muteTime);
		for (int j = 0; j < sources.Length; j++)
		{
			if (sources[j] != null) sources[j].volume = vols[j];
		}
	}
	private void governingResetPriority()
	{
		currentPriority = 0f;
		goingToSound = false;
		moved = false;
	}

	private void WindNextTrack()
	{
		if (aud_Music == null || aud_Music.Length == 0) return;
		AudioSource src = musicSource != null ? musicSource : audioDevice;
		if (src == null || src.isPlaying) return;
		AudioClip clip = aud_Music[Random.Range(0, aud_Music.Length)];
		if (clip != null)
		{
			src.clip = clip;
			src.loop = true;
			src.Play();
		}
	}

}
