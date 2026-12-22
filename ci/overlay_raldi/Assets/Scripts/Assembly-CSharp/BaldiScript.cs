using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public class BaldiScript : MonoBehaviour
{
	public bool db;

	public float baseTime;

	[SerializeField]
	private float initialSpeed;

	public float speed;

	public float timeToMove;

	public float baldiAnger;

	public float baldiTempAnger;

	public float baldiWait;

	public float baldiSpeedScale;

	public float moveFrames;

	public float currentPriority;

	public bool antiHearing;

	public float antiHearingTime;

	public float vibrationDistance;

	public float angerRate;

	public float angerRateRate;

	public float angerFrequency;

	public float timeToAnger;

	public bool endless;

	public Transform player;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	private AudioSource baldiAudio;

	public AudioClip slap;

	public AudioClip snap;

	public AudioClip[] speech;

	public Animator baldiAnimator;

	public float coolDown;

	private Vector3 previous;

	private bool rumble;

	private NavMeshAgent agent;

	public Animator Baldicator;

	public Vector3[] sounds;

	public GameControllerScript gc;

	private SubtitleManager sm;

	public Vector3 locationOfSound;

	public int baldManCount;

	public TMP_Text baldManText;

	public Animator baldManSlapper;

	public AudioSource gcAudio;

	public AudioClip aud_SlapUI;

	public bool chasing;

	public AudioClip[] praise;

	public Vector3 current;

	public float rulerBrokeTimer;

	public bool rulerBroken;

	public AudioClip[] aud_Crunch;

	public AudioClip aud_Apple;

	public AudioClip aud_YUM;

	public float appleEatingTime;

	public float appleEatingCooldown;

	public bool eatingApple;

	public bool praising;

	public float stepsLeft;

	public BaldiScript raldi;

	public DaveScript dave;

	public MarcelloScript mark;

	public float endlessSpeedMultiplier;

	public bool heKnows;

	public float praiseTimer;

	public LipSync ls;

	public HudGaugeManager sg;

	public bool goingToSound;

	public bool soundIsCorrect;

	public PlayerScript ps;

	private Collider collide;

	public bool isRaldi;

	public AudioClip aud_Style;

	public AudioClip aud_StyleNoCopyright;

	private Billboard billboard;

	private Seizure seizure;

	private AudioLowPassFilter lowPassFilter;

	public float normalCutoffFrequency;

	public float muffledCutoffFrequency;

	public AudioClip aud_Crack;

	public AudioClip aud_High;

	public bool smokingCrack;

	public bool high;

	public bool dripped;

	public GameObject drippedSprite;

	public AudioClip aud_Hello;

	public AudioSource raldiSFX;

	public AudioClip aud_Reveal;

	private int currentPose;

	public GameObject[] poses;

	private Coroutine crackRoutine;

	private Coroutine crackBoostRoutine;

	private void Start()
	{
		baldiAudio = GetComponent<AudioSource>();
		agent = GetComponent<NavMeshAgent>();
		collide = GetComponent<Collider>();
		if (ls == null) ls = GetComponent<LipSync>();
		if (billboard == null) billboard = GetComponent<Billboard>();
		if (seizure == null) seizure = FindObjectOfType<Seizure>();
		lowPassFilter = GetComponent<AudioLowPassFilter>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (sm == null) sm = FindObjectOfType<SubtitleManager>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (gc != null)
		{
			if (ps == null) ps = gc.player;
			if (player == null && gc.playerTransform != null) player = gc.playerTransform;
			if (wanderTarget == null) wanderTarget = gc.wanderTarget;
			if (wanderer == null) wanderer = gc.wanderer;
			if (raldi == null) raldi = gc.raldi;
			if (dave == null) dave = gc.dave;
			if (mark == null) mark = gc.mark;
			if (gcAudio == null) gcAudio = gc.GetComponent<AudioSource>();
		}
		if (ps != null && player == null) player = ps.transform;
		if (wanderTarget == null)
		{
			GameObject go = new GameObject("BaldiWanderTarget");
			wanderTarget = go.transform;
		}
		if (PlayerPrefs.GetInt("SilentSlap", 0) == 1 && baldiAudio != null) baldiAudio.volume = 0f;
		if (PlayerPrefs.GetInt("Rumble", 0) == 1) rumble = true;
		if (speed <= 0f) speed = 3f;
		if (initialSpeed <= 0f) initialSpeed = speed;
		if (baseTime <= 0f) baseTime = 5f;
		if (baldiSpeedScale <= 0f) baldiSpeedScale = 1f;
		if (normalCutoffFrequency <= 0f) normalCutoffFrequency = 22000f;
		if (muffledCutoffFrequency <= 0f) muffledCutoffFrequency = 800f;
		if (lowPassFilter != null) lowPassFilter.cutoffFrequency = normalCutoffFrequency;
		if (Baldicator == null) Baldicator = GetComponentInChildren<Animator>();
		timeToMove = baseTime;
		GetAngry(0f);
		locationOfSound = base.transform.position;
		baldManCount++;
		if (PlayerPrefs.GetInt("NoBaldicator", 0) == 1 && Baldicator != null) Baldicator.gameObject.SetActive(false);
		if (gc != null && gc.mode == "pizza")
		{
			initialSpeed = Mathf.Max(speed, 6f);
			speed = initialSpeed;
			SetPose(1);
			high = true;
			smokingCrack = false;
			rulerBroken = false;
			if (agent != null) agent.speed = speed * Mathf.Max(1f, endlessSpeedMultiplier);
		}
		if (endless)
		{
			ActivateEndlessBehavior();
		}
		UpdateBaldManCouunt();
		Wander();
	}

	private void Update()
	{
		if (praising) return;
		if (timeToMove > 0f)
		{
			if (!eatingApple) timeToMove -= Time.deltaTime;
		}
		else if (!eatingApple)
		{
			Move();
		}
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (baldiTempAnger > 0f)
		{
			baldiTempAnger -= 0.02f * Time.deltaTime;
		}
		else
		{
			baldiTempAnger = 0f;
		}
		if (antiHearingTime > 0f)
		{
			antiHearingTime -= Time.deltaTime;
			if (antiHearingTime <= 0f) antiHearing = false;
		}
		else
		{
			antiHearing = false;
		}
		if (endless && angerFrequency > 0f)
		{
			if (timeToAnger > 0f)
			{
				timeToAnger -= Time.deltaTime;
			}
			else
			{
				timeToAnger = angerFrequency;
				GetAngry(angerRate);
				angerRate += angerRateRate;
			}
		}
		if (rulerBrokeTimer > 0f) rulerBrokeTimer -= Time.deltaTime;
		if (appleEatingCooldown > 0f) appleEatingCooldown -= Time.deltaTime;
		if (high && aud_High != null && baldiAudio != null && !baldiAudio.isPlaying && !eatingApple && Random.Range(0f, 1f) < 0.02f)
		{
			baldiAudio.PlayOneShot(aud_High);
		}
		if (dripped && drippedSprite != null && !drippedSprite.activeSelf) drippedSprite.SetActive(true);
	}

	private void FixedUpdate()
	{
		if (agent == null) return;
		if (moveFrames > 0f)
		{
			moveFrames -= 1f;
			float mult = Mathf.Max(0.1f, baldiSpeedScale);
			if (endless) mult *= Mathf.Max(1f, endlessSpeedMultiplier);
			if (high) mult *= 1.5f;
			agent.speed = speed * mult;
		}
		else
		{
			agent.speed = 0f;
		}
		if (player == null) return;
		Vector3 direction = player.position - base.transform.position;
		RaycastHit hitInfo;
		if (Physics.Raycast(base.transform.position + Vector3.up * 2f, direction, out hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.CompareTag("Player"))
		{
			bool nametag = ps != null && ps.nametagActive;
			if (!nametag)
			{
				db = true;
				if (coolDown <= 0f)
				{
					TargetPlayer();
				}
			}
			else
			{
				db = false;
			}
		}
		else
		{
			db = false;
		}
		if (balanceCheck())
		{
			// no-op marker to keep FixedUpdate logic grouped
		}
	}

	private void Wander()
	{
		if (wanderer != null) wanderer.GetNewTarget();
		if (wanderTarget != null && agent != null && agent.enabled) agent.SetDestination(wanderTarget.position);
		coolDown = 1f;
		currentPriority = 0f;
		chasing = false;
		goingToSound = false;
		if (baldiAnimator != null) baldiAnimator.speed = 1f;
		moveFrames = 0f;
		rumble = false;
	}

	public void TargetPlayer()
	{
		if (player != null && agent != null && agent.enabled) agent.SetDestination(player.position);
		coolDown = 1f;
		currentPriority = 0f;
		chasing = true;
		goingToSound = false;
		if (baldiAnimator != null) baldiAnimator.speed = 1f;
	}

	private void Move()
	{
		if (praising || eatingApple) return;
		if (Vector3.Distance(base.transform.position, previous) < 0.05f && coolDown < 0f)
		{
			Wander();
		}
		moveFrames = 10f;
		timeToMove = baldiWait - baldiTempAnger;
		if (timeToMove < 0.05f) timeToMove = 0.05f;
		previous = base.transform.position;
		AudioSource src = baldiAudio != null ? baldiAudio : gcAudio;
		if (rulerBroken && snap != null)
		{
			if (src != null) src.PlayOneShot(snap);
			if (sm != null) sm.Add3DSubtitle("*SNAP*", 1f, Color.green, base.transform, src);
			stepsLeft -= 1f;
			if (stepsLeft <= 0f)
			{
				rulerBroken = false;
				rulerBrokeTimer = 0f;
			}
		}
		else
		{
			if (src != null && slap != null) src.PlayOneShot(slap);
			if (sm != null) sm.Add3DSubtitle("*SLAP*", 1f, Color.green, base.transform, src);
		}
		if (baldiAnimator != null) baldiAnimator.SetTrigger("slap");
		if (ls != null)
		{
			ls.audioDevice = src;
			if (ls.delay) ls.delayTime = 0.05f;
		}
		if (rumble && player != null)
		{
			float num = Vector3.Distance(base.transform.position, player.position);
			if (num < vibrationDistance && num > 0f && gc != null && gc.warning != null)
			{
				gc.warning.SetActive(true);
			}
		}
	}

	public void GetAngry(float value)
	{
		baldiAnger += value;
		if (baldiAnger < 0.5f) baldiAnger = 0.5f;
		if (baldiAnger > 10f) baldiAnger = 10f;
		baldiWait = -6f * baldiAnger / (baldiAnger + 2f / Mathf.Max(0.05f, baldiSpeedScale)) + 6f;
		if (endless && endlessSpeedMultiplier > 0f)
		{
			baldiSpeedScale = Mathf.Max(baldiSpeedScale, 1f);
		}
		if (chasing && agent != null)
		{
			agent.speed = Mathf.Max(agent.speed, speed * Mathf.Max(0.1f, baldiSpeedScale));
		}
	}

	public void GetTempAngry(float value)
	{
		baldiTempAnger += value;
		if (baldiTempAnger < 0f) baldiTempAnger = 0f;
	}

	public void Hear(Vector3 soundLocation, float priority)
	{
		if (antiHearing)
		{
			if (Baldicator != null) Baldicator.SetTrigger("Think");
			return;
		}
		if (priority < currentPriority)
		{
			if (Baldicator != null) Baldicator.SetTrigger("Think");
			return;
		}
		if (Baldicator != null)
		{
			if (chasing) Baldicator.SetTrigger("Hear");
			else Baldicator.SetTrigger("Baldicator_Look");
		}
		locationOfSound = soundLocation;
		currentPriority = priority;
		goingToSound = true;
		chasing = false;
		coolDown = 1f;
		if (agent != null && agent.enabled)
		{
			agent.SetDestination(soundLocation);
			agent.speed = speed * Mathf.Max(0.1f, baldiSpeedScale);
		}
		if (ps != null && ps.nametagActive) return;
		bool cloningEnabled = heKnows || (gc != null && (gc.mode == "endless" || gc.mode == "pizza")) || PlayerPrefs.GetInt("BaldiCloner", 0) == 1;
		if (cloningEnabled && priority >= 1f && priority <= 4f && Random.Range(0f, 1f) < 0.35f)
		{
			int maxClones = Mathf.Clamp(Mathf.RoundToInt(priority), 1, 3);
			if (baldManCount < 5)
			{
				bool useRaldi = raldi != null && raldi.isActiveAndEnabled && Random.Range(0f, 1f) < 0.5f;
				GameObject original = useRaldi ? raldi.gameObject : base.gameObject;
				Animator baldicator = useRaldi ? raldi.Baldicator : Baldicator;
				CloneCharacter(original, baldicator, priority, priority >= 3f);
			}
		}
		int childCount = 0;
		if (gc != null && gc.transform != null) childCount = gc.transform.childCount;
		// quiet unused warning guard
		if (childCount < 0) return;
	}

	private void CloneCharacter(GameObject original, Animator originalBaldicator, float priority, bool isExtreme)
	{
		if (original == null || priority <= 0f) return;
		int count = Mathf.Clamp(Mathf.RoundToInt(priority), 1, 3);
		for (int i = 0; i < count; i++)
		{
			Vector3 pos = original.transform.position;
			GameObject clone = Instantiate(original, pos, Quaternion.identity);
			if (clone == null) continue;
			BaldiScript cloneScript = clone.GetComponent<BaldiScript>();
			if (cloneScript == null) continue;
			cloneScript.isRaldi = original.name.Contains("Raldi");
			cloneScript.initialSpeed = Mathf.Max(2f, priority + 1f);
			cloneScript.speed = Mathf.Max(speed, priority);
			cloneScript.baldiAnger = Mathf.Max(baldiAnger, priority);
			cloneScript.currentPriority = priority;
			cloneScript.chasing = true;
			cloneScript.timeToMove = 0f;
			cloneScript.locationOfSound = locationOfSound;
			cloneScript.endless = true;
			cloneScript.angerRate = Mathf.Max(angerRate, 0.5f);
			cloneScript.angerFrequency = 0.5f;
			cloneScript.endlessSpeedMultiplier = isExtreme ? 2f : 1f;
			if (cloneScript.agent != null) cloneScript.agent.speed = cloneScript.speed * (isExtreme ? 2f : 1f);
			Animator anim = clone.GetComponentInChildren<Animator>();
			if (anim != null) anim.speed = Random.Range(1f, 2f);
			if (original.name.Contains("Baldi") || original.name.Contains("Raldi"))
			{
				baldManCount++;
				UpdateBaldManCouunt();
			}
			Collider c = clone.GetComponent<Collider>();
			if (c != null) c.enabled = true;
		}
	}

	public void ActivateAntiHearing(float t)
	{
		Wander();
		antiHearing = true;
		antiHearingTime = t;
	}

	private void UpdateBaldManCouunt()
	{
		if (baldManText != null)
		{
			baldManText.text = baldManCount.ToString();
		}
		if (baldManSlapper != null && baldManSlapper.isActiveAndEnabled)
		{
			baldManSlapper.SetTrigger("slap");
		}
	}

	public IEnumerator Praising()
	{
		if (praising) yield break;
		praising = true;
		chasing = false;
		if (agent != null && agent.enabled) agent.speed = 0f;
		if (baldiAnimator != null)
		{
			baldiAnimator.SetTrigger("gangnamstylingonem");
		}
		AudioSource src = baldiAudio != null ? baldiAudio : gcAudio;
		bool noCopyright = PlayerPrefs.GetInt("NoCopyright", 0) == 1;
		AudioClip styleClip = noCopyright ? aud_StyleNoCopyright : aud_Style;
		if (styleClip == null) styleClip = aud_Style;
		if (src != null && styleClip != null)
		{
			src.PlayOneShot(styleClip);
			if (sm != null) sm.Add3DSubtitle("*Gangnam Style Plays*", styleClip.length > 0f ? styleClip.length : 3f, Color.green, base.transform, src);
			float wait = Mathf.Min(styleClip.length * 0.5f, 4f);
			if (wait > 0f) yield return new WaitForSeconds(wait);
		}
		string[] lines = new string[6]
		{
			"Woah, I think you might be smarter than me!",
			"I can't believe it! You're incredible!",
			"You're doing fantastic!",
			"Good one!",
			"Great job! That's right!",
			"Aha! You got it!"
		};
		if (speech != null && speech.Length > 0 && src != null)
		{
			AudioClip clip = praise != null && praise.Length > 0 ? praise[Random.Range(0, praise.Length)] : speech[Random.Range(0, speech.Length)];
			if (clip == null) clip = speech[Random.Range(0, speech.Length)];
			if (clip != null)
			{
				src.PlayOneShot(clip);
				string line = lines[Random.Range(0, lines.Length)];
				if (sm != null) sm.Add3DSubtitle(line, clip.length > 0f ? clip.length : 2f, Color.green, base.transform, src);
				yield return new WaitForSeconds(clip.length > 0f ? clip.length : 2f);
			}
		}
		praising = false;
		if (baldiAnimator != null) baldiAnimator.speed = 1f;
	}

	public void Praise()
	{
		if (praising) return;
		praiseTimer = 0f;
		StartCoroutine(Praising());
	}

	public void BreakRuler()
	{
		if (rulerBroken) return;
		rulerBroken = true;
		stepsLeft = 10f;
		rulerBrokeTimer = 15f;
		AudioSource src = baldiAudio != null ? baldiAudio : gcAudio;
		if (snap != null && src != null)
		{
			src.PlayOneShot(snap);
			if (sm != null) sm.Add3DSubtitle("*SNAP*", 1f, Color.green, base.transform, src);
		}
	}

	public IEnumerator Apple()
	{
		if (eatingApple || appleEatingCooldown > 0f) yield break;
		eatingApple = true;
		timeToMove = 2f;
		moveFrames = 0f;
		if (agent != null) agent.speed = 0f;
		if (baldiAnimator != null) baldiAnimator.SetBool("appleidle", true);
		AudioSource src = baldiAudio != null ? baldiAudio : gcAudio;
		if (src != null && aud_Apple != null) src.PlayOneShot(aud_Apple);
		yield return new WaitForSeconds(0.5f);
		if (baldiAnimator != null)
		{
			baldiAnimator.SetBool("appleidle", false);
			baldiAnimator.SetBool("eatingapple", true);
		}
		float total = appleEatingTime > 0f ? appleEatingTime : 5f;
		while (total > 0f)
		{
			total -= Time.deltaTime;
			if (src != null && aud_Crunch != null && aud_Crunch.Length > 0) src.PlayOneShot(aud_Crunch[0]);
			yield return new WaitForSeconds(0.4f);
		}
		if (baldiAnimator != null) baldiAnimator.SetBool("eatingapple", false);
		eatingApple = false;
		appleEatingCooldown = 15f;
		timeToMove = 0.5f;
	}

	public void Crack(bool skipIntro = false)
	{
		if (crackRoutine != null) StopCoroutine(crackRoutine);
		if (crackBoostRoutine != null) StopCoroutine(crackBoostRoutine);
		crackRoutine = StartCoroutine(CrackRoutine(skipIntro));
	}

	private IEnumerator CrackRoutine(bool skipIntro)
	{
		high = true;
		smokingCrack = true;
		dripped = false;
		AudioSource src = raldiSFX != null ? raldiSFX : baldiAudio;
		if (!skipIntro)
		{
			SetPose(1);
			speed = Mathf.Max(speed, 6f);
			initialSpeed = Mathf.Max(initialSpeed, 6f);
			timeToMove = 1f;
			if (src != null && aud_Crack != null)
			{
				src.PlayOneShot(aud_Crack);
				if (sm != null) sm.Add3DSubtitle("*Crack*", aud_Crack.length > 0f ? aud_Crack.length : 2f, Color.red, base.transform, src);
			}
			if (aud_Reveal != null && src != null) src.PlayOneShot(aud_Reveal);
			yield return new WaitForSeconds(aud_Crack != null && aud_Crack.length > 0f ? aud_Crack.length : 1.5f);
		}
		else
		{
			SetPose(1);
			speed = Mathf.Max(speed, 10f);
			initialSpeed = Mathf.Max(initialSpeed, 10f);
			high = true;
			smokingCrack = true;
			dripped = true;
			if (drippedSprite != null) drippedSprite.SetActive(true);
			yield return null;
		}
		if (crackBoostRoutine != null) StopCoroutine(crackBoostRoutine);
		crackBoostRoutine = StartCoroutine(CrackBoost());
	}

	private IEnumerator CrackBoost()
	{
		while (high)
		{
			speed = Mathf.Min(speed + 1.5f, 30f);
			initialSpeed = Mathf.Min(initialSpeed + 1.5f, 30f);
			endlessSpeedMultiplier = Mathf.Min(endlessSpeedMultiplier + 0.25f, 5f);
			baldiSpeedScale = Mathf.Min(baldiSpeedScale + 0.15f, 4f);
			if (randomChance())
			{
				SetPose(currentPose == 1 ? 0 : 1);
			}
			if (seizure != null && seizure.enabled && gc != null && gc.mode == "pizza")
			{
				seizure.enabled = true;
			}
			yield return new WaitForSeconds(1.5f);
		}
	}

	public void ActivateSickoMode(bool chef)
	{
		if (crackRoutine != null) StopCoroutine(crackRoutine);
		if (crackBoostRoutine != null) StopCoroutine(crackBoostRoutine);
		crackRoutine = null;
		crackBoostRoutine = null;
		high = true;
		smokingCrack = true;
		initialSpeed = float.PositiveInfinity;
		speed = Mathf.Max(speed, 25f);
		SetPose(1);
		if (drippedSprite != null) drippedSprite.SetActive(true);
		dripped = true;
		AudioSource src = raldiSFX != null ? raldiSFX : baldiAudio;
		if (src != null)
		{
			if (src.isPlaying) src.Stop();
			if (aud_Hello != null) src.PlayOneShot(aud_Hello);
		}
		if (agent != null && agent.enabled)
		{
			float s = 25f;
			if (gc != null)
			{
				if (gc.mode == "pizza") s = 30f;
				else if (gc.mode == "bsoda") s = 20f;
			}
			agent.speed = s;
			baldiSpeedScale = Mathf.Max(baldiSpeedScale, 2f);
		}
		endless = true;
		angerFrequency = 0.5f;
		angerRate = 1f;
		angerRateRate = 0.25f;
		timeToAnger = 0.5f;
		AppendText("sicko");
	}

	public void MuffleAudio()
	{
		AudioLowPassFilter lpf = lowPassFilter;
		if (lpf == null) lpf = GetComponent<AudioLowPassFilter>();
		if (lpf != null)
		{
			lpf.cutoffFrequency = muffledCutoffFrequency > 0f ? muffledCutoffFrequency : 800f;
		}
		else if (seizure != null)
		{
			seizure.enabled = false;
		}
	}

	public void UnmuffleAudio()
	{
		AudioLowPassFilter lpf = lowPassFilter;
		if (lpf == null) lpf = GetComponent<AudioLowPassFilter>();
		if (lpf != null)
		{
			lpf.cutoffFrequency = normalCutoffFrequency > 0f ? normalCutoffFrequency : 22000f;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Player") && ps != null && ps.cc != null)
		{
			ps.cc.enabled = false;
			ps.cc.enabled = true;
		}
	}

	public void ActivateEndlessBehavior()
	{
		endless = true;
		if (angerFrequency <= 0f) angerFrequency = 1f;
		if (angerRate <= 0f) angerRate = 0.5f;
		if (angerRateRate <= 0f) angerRateRate = 0.1f;
		if (endlessSpeedMultiplier <= 0f) endlessSpeedMultiplier = 1f;
		if (raldi != null) raldi.endless = true;
		if (dave != null) dave.endless = true;
	}

	public void GetEndlessAngry(float value)
	{
		if (endlessSpeedMultiplier <= 0f) endlessSpeedMultiplier = 1f;
		endlessSpeedMultiplier *= value;
		if (endlessSpeedMultiplier > 5f) endlessSpeedMultiplier = 5f;
		if (raldi != null)
		{
			if (raldi.endlessSpeedMultiplier <= 0f) raldi.endlessSpeedMultiplier = 1f;
			raldi.endlessSpeedMultiplier *= value;
		}
		if (dave != null)
		{
			DaveScript ds = dave;
			if (ds.endlessSpeedMultiplier <= 0f) ds.endlessSpeedMultiplier = 1f;
			ds.endlessSpeedMultiplier *= value;
		}
	}

	public void SetPose(int poseIndex)
	{
		if (poses == null || poses.Length == 0) return;
		if (poseIndex == currentPose) return;
		if (currentPose >= 0 && currentPose < poses.Length && poses[currentPose] != null)
		{
			poses[currentPose].SetActive(false);
		}
		poseIndex = Mathf.Clamp(poseIndex, 0, poses.Length - 1);
		if (poses[poseIndex] != null) poses[poseIndex].SetActive(true);
		currentPose = poseIndex;
	}
	private bool balanceCheck()
	{
		if (agent == null || !agent.enabled) return false;
		if (chasing && player != null && agent.remainingDistance < 1.2f && coolDown < 0f)
		{
			agent.SetDestination(player.position);
		}
		return false;
	}

	private bool randomChance()
	{
		return Random.Range(0f, 1f) < 0.25f;
	}

	private void AppendText(string s)
	{
		if (s == "sicko")
		{
			timeToMove = 0.1f;
		}
	}

}
