using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PrincipalScript : MonoBehaviour
{
	[Serializable]
	public struct RuleInfo
	{
		public string normalSubtitle;

		public AudioClip normalAudio;

		public string chipSubtitle;

		public AudioClip chipAudio;

		public float chipJailTime;
	}

	public bool seesRuleBreak;

	public Transform player;

	public Transform bully;

	public Transform bullyTrigger;

	public bool bullySeen;

	public bool blokeSeen;

	public PlayerScript playerScript;

	public BullyScript bullyScript;

	public BullyScript blokeScript;

	public Transform bloke;

	public BaldiScript baldiScript;

	public Transform wanderTarget;

	public AILocationSelectorScript wanderer;

	public DoorScript officeDoor;

	public float coolDown;

	public float timeSeenRuleBreak;

	public bool angry;

	public bool inOffice;

	private int detentions;

	private int[] lockTime;

	public AudioClip[] audTimes;

	public AudioClip aud999999999Seconds;

	public AudioClip[] audScolds;

	public AudioClip audDetention;

	public AudioClip audNoDrinking;

	public AudioClip audNoBullying;

	public AudioClip audNoFaculty;

	public AudioClip audNoLockers;

	public AudioClip audNoRunning;

	public AudioClip audNoStabbing;

	public AudioClip audNoEscaping;

	public AudioClip audNoDMing;

	public AudioClip audNoAfterHours;

	public AudioClip aud_Whistle;

	private NavMeshAgent agent;

	private AudioQueueScript audioQueue;

	private AudioSource audioDevice;

	private RaycastHit hit;

	private Vector3 aim;

	public CharacterController cc;

	public GameControllerScript gc;

	private SubtitleManager sm;

	public int num;

	public bool coming;

	public float scoldSubtitleTimer;

	public float officeFailSave;

	public float sensitivity;

	public bool db;

	public bool takingBreak;

	public HudGaugeManager sg;

	public Sprite hourGlass;

	private Coroutine detentionSubtitlesCoroutine;

	private System.Random whistleRng;

	[SerializeField]
	private float whistleChance;

	private float whislteTime;

	public bool isChipfloke;

	public PrincipalScript fren;

	[SerializeField]
	private bool allKnowing;

	public Sprite angrySprite;

	public Sprite neutralSprite;

	public SpriteRenderer spriteRenderer;

	public Animator animator;

	public string currentRuleBreak;

	private Dictionary<string, RuleInfo> rules;

	private void Awake()
	{
		agent = GetComponent<NavMeshAgent>();
		audioQueue = GetComponent<AudioQueueScript>();
		audioDevice = GetComponent<AudioSource>();
		if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		if (animator == null) animator = GetComponentInChildren<Animator>();
		if (sm == null) sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (playerScript == null) playerScript = FindObjectOfType<PlayerScript>();
		if (wanderer == null) wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (baldiScript == null) baldiScript = FindObjectOfType<BaldiScript>();
		if (player == null && playerScript != null) player = playerScript.transform;
		if (gc != null)
		{
			if (sm == null) sm = gc.GetComponent<SubtitleManager>();
			if (wanderer == null) wanderer = gc.wanderer;
			if (wanderTarget == null) wanderTarget = gc.wanderTarget;
			if (baldiScript == null) baldiScript = gc.raldi;
		}
		if (wanderTarget == null)
		{
			GameObject wt = new GameObject("PrincipalWanderTarget");
			wanderTarget = wt.transform;
		}
		if (lockTime == null || lockTime.Length == 0)
		{
			lockTime = new int[5] { 15, 30, 45, 60, 99 };
		}
		if (whistleRng == null) whistleRng = new System.Random();
		if (whistleChance <= 0f) whistleChance = 0.05f;
		allKnowing = PlayerPrefs.GetInt("AllKnowingPrincipal", 0) == 1;
		isChipfloke = base.name.Contains("Chipfloke");
		detentions = 0;
		coming = false;
		inOffice = false;
		officeFailSave = 1f;
		rules = new Dictionary<string, RuleInfo>();
		RuleInfo faculty = new RuleInfo();
		faculty.normalSubtitle = "No entering faculty only rooms in the halls!";
		faculty.normalAudio = audNoFaculty;
		faculty.chipSubtitle = "Don't go in these rooms!";
		faculty.chipAudio = audNoFaculty;
		faculty.chipJailTime = 19f;
		rules["faculty"] = faculty;
		RuleInfo running = new RuleInfo();
		running.normalSubtitle = "No running in the halls!";
		running.normalAudio = audNoRunning;
		running.chipSubtitle = "No running in the halls!";
		running.chipAudio = audNoRunning;
		running.chipJailTime = 19f;
		rules["running"] = running;
		RuleInfo drink = new RuleInfo();
		drink.normalSubtitle = "No drinking drinks in the halls!";
		drink.normalAudio = audNoDrinking;
		drink.chipSubtitle = "No spraying BSODA particles in the halls!";
		drink.chipAudio = audNoDMing != null ? audNoDMing : audNoDrinking;
		drink.chipJailTime = 19f;
		rules["drink"] = drink;
		RuleInfo escape = new RuleInfo();
		escape.normalSubtitle = "No escaping detention in the halls!";
		escape.normalAudio = audNoEscaping;
		escape.chipSubtitle = "<color=red>DON'T YOU FUCKING DARE ESCAPE MY FUCKING JAIL CELL.</color>";
		escape.chipAudio = audNoEscaping;
		escape.chipJailTime = 99f;
		rules["escape"] = escape;
		RuleInfo bullyRule = new RuleInfo();
		bullyRule.normalSubtitle = "No bullying in the halls!";
		bullyRule.normalAudio = audNoBullying;
		bullyRule.chipSubtitle = "Don't be an asshole in the kitchen!";
		bullyRule.chipAudio = audNoBullying;
		bullyRule.chipJailTime = 19f;
		rules["bully"] = bullyRule;
		RuleInfo after = new RuleInfo();
		after.normalSubtitle = "No being in school after hours in the halls!";
		after.normalAudio = audNoAfterHours;
		after.chipSubtitle = "No being in school after hours in the halls!";
		after.chipAudio = audNoAfterHours;
		after.chipJailTime = 19f;
		rules["afterhours"] = after;
	}

	private void Start()
	{
		if (playerScript == null) playerScript = FindObjectOfType<PlayerScript>();
		if (playerScript != null && player == null) player = playerScript.transform;
		if (gc != null)
		{
			if (baldiScript == null) baldiScript = gc.raldi;
			if (wanderer == null) wanderer = gc.wanderer;
			if (wanderTarget == null) wanderTarget = gc.wanderTarget;
		}
		if (spriteRenderer != null) spriteRenderer.sprite = neutralSprite;
		SetAngry(false);
		Wander();
	}

	private void Update()
	{
		if (seesRuleBreak)
		{
			timeSeenRuleBreak += Time.deltaTime;
			if (timeSeenRuleBreak >= 0.5f && !angry)
			{
				angry = true;
				seesRuleBreak = false;
				timeSeenRuleBreak = 0f;
				TargetPlayer();
				CorrectPlayer();
			}
		}
		else
		{
			timeSeenRuleBreak = 0f;
		}
		if (coolDown > 0f) coolDown -= Time.deltaTime;
		if (scoldSubtitleTimer > 0f) scoldSubtitleTimer -= Time.deltaTime;
		if (officeFailSave > 0f) officeFailSave -= Time.deltaTime;
		if (angry && spriteRenderer != null && spriteRenderer.sprite != angrySprite) spriteRenderer.sprite = angrySprite;
		if (!angry && spriteRenderer != null && spriteRenderer.sprite != neutralSprite) spriteRenderer.sprite = neutralSprite;
	}

	public void WhistleChance()
	{
		if (whistleRng == null) whistleRng = new System.Random();
		float chance = whistleChance > 0f ? whistleChance : 0.05f;
		if (whistleRng.NextDouble() < chance)
		{
			if (audioDevice != null && aud_Whistle != null)
			{
				audioDevice.PlayOneShot(aud_Whistle);
				if (sm != null) sm.Add3DSubtitle("*Whistling*", 1f, Color.yellow, base.transform, audioDevice);
			}
			if (sg != null && hourGlass != null)
			{
				HudGauge g = sg.ActivateNewGauge(hourGlass, 10f);
				if (g != null) g.SetMaxValium(10f);
			}
		}
	}

	private void FixedUpdate()
	{
		if (agent == null || !agent.enabled) return;
		if (!angry)
		{
			if (player != null && playerScript != null && !inOffice)
			{
				aim = player.position - base.transform.position;
				bool playerVisible = false;
				if (Physics.Raycast(base.transform.position + Vector3.up * 2f, aim, out hit, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hit.transform != null && hit.transform.CompareTag("Player"))
				{
					playerVisible = true;
				}
				bool committing = playerScript.guilt > 0f || (allKnowing && !string.IsNullOrEmpty(playerScript.guiltType));
				if (committing && !playerScript.nametagActive && (playerVisible || allKnowing) && !angry)
				{
					seesRuleBreak = true;
					currentRuleBreak = playerScript.guiltType;
				}
				else
				{
					seesRuleBreak = false;
				}
			}
			else
			{
				seesRuleBreak = false;
			}
			if (!seesRuleBreak && coolDown <= 0f && agent.velocity.magnitude <= 1f)
			{
				Wander();
			}
			if (bully != null && bullyScript != null && !inOffice && !angry)
			{
				aim = bully.position - base.transform.position;
				if (Physics.Raycast(base.transform.position + Vector3.up * 2f, aim, out hit, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hit.transform != null && hit.transform.name == "Its a Bully" && bullyScript.guilt > 0f && bullyScript.active)
				{
					TargetBully();
				}
			}
			if (bloke != null && blokeScript != null && !inOffice && !angry)
			{
				aim = bloke.position - base.transform.position;
				if (Physics.Raycast(base.transform.position + Vector3.up * 2f, aim, out hit, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hit.transform != null && (hit.transform.name == "Bloke" || hit.transform.CompareTag("Player")) && blokeScript.guilt > 0f && blokeScript.active)
				{
					TargetBloke();
				}
			}
		}
		else
		{
			if (player != null) TargetPlayer();
			if (coolDown <= 0f && seesRuleBreak) CorrectPlayer();
		}
	}

	private void Wander()
	{
		if (playerScript != null) playerScript.principalBugFixer = 1;
		if (wanderer != null) wanderer.GetNewTarget();
		if (wanderTarget != null && agent != null && agent.enabled) agent.SetDestination(wanderTarget.position);
		coolDown = 1f;
		if (audioDevice != null && aud_Whistle != null && UnityEngine.Random.Range(0f, 10f) <= 1f)
		{
			audioDevice.PlayOneShot(aud_Whistle);
			if (sm != null) sm.Add3DSubtitle("*Whistling*", 1f, Color.yellow, base.transform, audioDevice);
		}
	}

	public void TargetPlayer()
	{
		if (player != null && agent != null && agent.enabled) agent.SetDestination(player.position);
		coolDown = 1f;
	}

	public void TargetBully()
	{
		if (!bullySeen && bully != null)
		{
			if (agent != null && agent.enabled) agent.SetDestination(bully.position);
			if (audioQueue != null)
			{
				audioQueue.ClearAudioQueue();
				if (audNoBullying != null) audioQueue.QueueAudio(audNoBullying);
			}
			if (sm != null) sm.Add3DSubtitle("No bullying in the halls!", 2f, Color.yellow, base.transform, audioDevice);
			bullySeen = true;
			coolDown = 1f;
		}
	}

	public void TargetBloke()
	{
		if (!blokeSeen && bloke != null)
		{
			if (agent != null && agent.enabled) agent.SetDestination(bloke.position);
			if (audioQueue != null)
			{
				audioQueue.ClearAudioQueue();
				if (audNoBullying != null) audioQueue.QueueAudio(audNoBullying);
			}
			if (sm != null) sm.Add3DSubtitle("No bullying in the halls!", 2f, Color.yellow, base.transform, audioDevice);
			blokeSeen = true;
			coolDown = 1f;
		}
	}

	private void CorrectPlayer()
	{
		if (playerScript == null) return;
		StopScoldingSubtitles();
		if (audioQueue != null) audioQueue.ClearAudioQueue();
		if (audioDevice != null) audioDevice.Stop();
		string type = playerScript.guiltType;
		currentRuleBreak = type;
		if (string.IsNullOrEmpty(type)) type = "running";
		RuleInfo info = new RuleInfo();
		bool hasRule = rules != null && rules.TryGetValue(type, out info);
		string subtitle = hasRule ? info.normalSubtitle : "No running in the halls!";
		AudioClip clip = hasRule ? info.normalAudio : audNoRunning;
		if (isChipfloke && hasRule)
		{
			if (!string.IsNullOrEmpty(info.chipSubtitle)) subtitle = info.chipSubtitle;
			if (info.chipAudio != null) clip = info.chipAudio;
		}
		if (audioQueue != null && clip != null) audioQueue.QueueAudio(clip);
		if (sm != null && audioDevice != null) sm.Add3DSubtitle(subtitle, 2f, isChipfloke && type == "escape" ? Color.red : Color.yellow, base.transform, audioDevice);
		SetAngry(true);
		coolDown = 1.5f;
		scoldSubtitleTimer = 2f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Player") && coolDown <= 0f && !inOffice && (angry || seesRuleBreak))
		{
			GiveDetention(other.transform);
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		if (other.name == "Office Trigger")
		{
			inOffice = true;
		}
		if (other.CompareTag("Player"))
		{
			if (inOffice || officeFailSave > 0f)
			{
				officeFailSave = 1f;
			}
			Collider own = GetComponent<Collider>();
			if (own != null)
			{
				if (angry && coolDown > 0f) own.enabled = false;
				else if (!angry && coolDown <= 0f) own.enabled = true;
			}
		}
	}

	public void GiveDetention(Transform target)
	{
		if (target == null) return;
		StopScoldingSubtitles();
		if (audioQueue != null) audioQueue.ClearAudioQueue();
		if (audioDevice != null) audioDevice.Stop();
		if (playerScript != null)
		{
			playerScript.principalBugFixer = 0;
		}
		int idx = Mathf.Clamp(detentions, 0, lockTime.Length - 1);
		float jail = lockTime[idx];
		bool chipLock = false;
		if (isChipfloke && rules != null && !string.IsNullOrEmpty(currentRuleBreak))
		{
			RuleInfo ri = new RuleInfo();
			if (rules.TryGetValue(currentRuleBreak, out ri) && ri.chipJailTime > 0f)
			{
				jail = ri.chipJailTime;
				chipLock = true;
			}
		}
		Vector3 officeSpot = new Vector3(10f, 4f, 160f);
		Vector3 principalSpot = new Vector3(10f, 0f, 170f);
		if (officeDoor != null)
		{
			officeSpot = officeDoor.transform.position + officeDoor.transform.forward * 1.5f + Vector3.up * 0.5f;
			principalSpot = officeDoor.transform.position - officeDoor.transform.forward * 1.5f;
		}
		if (playerScript != null && playerScript.cc != null)
		{
			playerScript.cc.enabled = false;
			target.position = officeSpot;
			if (officeDoor != null)
			{
				Vector3 look = officeDoor.transform.position - target.position;
				look.y = 0f;
				if (look.sqrMagnitude > 0.01f) target.rotation = Quaternion.LookRotation(look, Vector3.up);
			}
			playerScript.cc.enabled = true;
		}
		else
		{
			target.position = officeSpot;
		}
		if (agent != null && agent.enabled) agent.Warp(principalSpot);
		if (officeDoor != null) officeDoor.LockDoor(chipLock ? jail * 2f : jail * 1.5f, false);
		if (audioQueue != null)
		{
			if (indexInAudioTimes() && audTimes[detentions] != null) audioQueue.QueueAudio(audTimes[detentions]);
			else if (aud999999999Seconds != null) audioQueue.QueueAudio(aud999999999Seconds);
			if (audDetention != null) audioQueue.QueueAudio(audDetention);
			if (audScolds != null && audScolds.Length > 0)
			{
				AudioClip scold = audScolds[UnityEngine.Random.Range(0, audScolds.Length)];
				if (scold != null) audioQueue.QueueAudio(scold);
			}
		}
		if (sm != null && audioDevice != null) sm.Add3DSubtitle("Detention!", 2f, Color.red, base.transform, audioDevice);
		if (sg != null && hourGlass != null)
		{
			HudGauge gauge = sg.ActivateNewGauge(hourGlass, jail);
			if (gauge != null) gauge.SetMaxValium(jail);
		}
		if (baldiScript != null) baldiScript.Hear(base.transform.position, 8f);
		if (gc != null) gc.Hear(base.transform.position, 8f);
		if (playerScript != null) playerScript.ResetGuilt("escape", jail, 0.25f);
		detentions++;
		if (detentions >= lockTime.Length) detentions = lockTime.Length - 1;
		angry = false;
		seesRuleBreak = false;
		inOffice = true;
		coolDown = 5f;
		officeFailSave = 1f;
		SetAngry(false);
		if (detentionSubtitlesCoroutine != null) StopCoroutine(detentionSubtitlesCoroutine);
		detentionSubtitlesCoroutine = StartCoroutine(DetentionSubtitles());
		StartCoroutine(JailSubtitles());
	}

	private void OnTriggerExit(Collider other)
	{
		if (other == null) return;
		if (other.name == "Office Trigger")
		{
			inOffice = false;
			Collider own = GetComponent<Collider>();
			if (own != null) own.enabled = true;
		}
		if (other.name == "Its a Bully") bullySeen = false;
		if (other.name == "Bloke") blokeSeen = false;
	}

	private IEnumerator DetentionSubtitles()
	{
		yield return new WaitForSeconds(0.5f);
		string title = detentions >= 10 ? "Detention #10+" : string.Format("Detention #{0}", detentions);
		if (sm != null) sm.Add2DSubtitle(title, 2f, Color.yellow);
		yield return new WaitForSeconds(1.5f);
		if (sm != null) sm.Add2DSubtitle("Don't worry, I'm coming!", 2f, Color.yellow);
		yield return new WaitForSeconds(1.5f);
		int idx = Mathf.Clamp(detentions - 1, 0, lockTime.Length - 1);
		if (sm != null) sm.Add2DSubtitle(string.Format("{0}-second long jail time", lockTime[idx]), 2f, Color.yellow);
		detentionSubtitlesCoroutine = null;
	}

	private IEnumerator JailSubtitles()
	{
		float t = 3f;
		while (t > 0f && inOffice)
		{
			t -= Time.deltaTime;
			yield return null;
		}
		if (inOffice && sm != null) sm.Add2DSubtitle("Stay in your seat until detention is over!", 2f, Color.yellow);
	}

	private void RemoveElementsAtIndices(ref AudioClip[] audioArray, ref int[] intArray, int[] indicesToRemove)
	{
		if (audioArray == null || intArray == null || indicesToRemove == null || indicesToRemove.Length == 0) return;
		int aCount = audioArray.Length;
		int iCount = intArray.Length;
		bool[] drop = new bool[Mathf.Max(aCount, iCount)];
		for (int k = 0; k < indicesToRemove.Length; k++)
		{
			int idx = indicesToRemove[k];
			if (idx >= 0 && idx < drop.Length) drop[idx] = true;
		}
		int aNewLen = 0;
		for (int k = 0; k < aCount; k++) if (!drop[k]) aNewLen++;
		AudioClip[] newAudio = new AudioClip[aNewLen];
		int pos = 0;
		for (int k = 0; k < aCount; k++) if (!drop[k]) newAudio[pos++] = audioArray[k];
		int iNewLen = 0;
		for (int k = 0; k < iCount; k++) if (!drop[k]) iNewLen++;
		int[] newInts = new int[iNewLen];
		pos = 0;
		for (int k = 0; k < iCount; k++) if (!drop[k]) newInts[pos++] = intArray[k];
		audioArray = newAudio;
		intArray = newInts;
	}

	private void RandomlyRemoveElementsWithLimit(ref AudioClip[] audioArray, ref int[] intArray)
	{
		if (audioArray == null || intArray == null) return;
		int limit = Mathf.Max(1, intArray.Length);
		if (audioArray.Length <= limit && intArray.Length <= limit) return;
		int dropCount = Mathf.Max(audioArray.Length, intArray.Length) - limit;
		int[] indices = new int[dropCount];
		for (int i = 0; i < dropCount; i++) indices[i] = UnityEngine.Random.Range(0, Mathf.Max(audioArray.Length, intArray.Length));
		RemoveElementsAtIndices(ref audioArray, ref intArray, indices);
	}

	public void Come()
	{
		if (coming) return;
		coming = true;
		if (audioDevice != null && aud_Whistle != null)
		{
			audioDevice.PlayOneShot(aud_Whistle);
			if (sm != null) sm.Add3DSubtitle("*Whistling*", 1f, Color.yellow, base.transform, audioDevice);
		}
		if (sm != null) sm.Add2DSubtitle("Don't worry, I'm coming!", 2f, Color.yellow);
		if (fren != null && fren != this && !fren.coming) fren.Come();
		TargetPlayer();
	}

	private void SetAngry(bool v)
	{
		angry = v;
		if (spriteRenderer != null)
		{
			Sprite target = v ? angrySprite : neutralSprite;
			if (target != null) spriteRenderer.sprite = target;
		}
		if (animator != null)
		{
			animator.SetBool("angry", v);
		}
	}

	public void SetChipVisualAngry(bool v)
	{
		if (spriteRenderer != null)
		{
			Sprite target = v ? angrySprite : neutralSprite;
			if (target != null) spriteRenderer.sprite = target;
		}
		if (animator != null)
		{
			animator.SetBool("angry", v);
			animator.SetBool("chipAngry", v);
		}
	}
	private bool indexInAudioTimes()
	{
		return audTimes != null && detentions >= 0 && detentions < audTimes.Length;
	}

	private void StopScoldingSubtitles()
	{
		if (detentionSubtitlesCoroutine != null)
		{
			StopCoroutine(detentionSubtitlesCoroutine);
			detentionSubtitlesCoroutine = null;
		}
	}

}
