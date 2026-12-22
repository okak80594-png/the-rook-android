using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class PlayerScript : MonoBehaviour
{
	public enum StaminaChangeMode
	{
		Add = 0,
		Remove = 1,
		Multiply = 2,
		Divide = 3,
		Set = 4
	}

	public GameControllerScript gc;

	public BaldiScript baldi;

	public BaldiScript raldi;

	public DoorScript door;

	public PlaytimeScript playtime;

	public PlaytimeScript unrealPlaytime;

	public bool gameOver;

	public bool jumpRope;

	public bool jumpingJacks;

	public bool sweeping;

	public bool weeping;

	public bool sweeping0thPrize;

	public bool hugging;

	public bool bootsActive;

	public int principalBugFixer;

	public float sweepingFailsave;

	public float fliparoo;

	public float flipaturn;

	[HideInInspector]
	public Quaternion playerRotation;

	public Vector3 frozenPosition;

	private bool sensitivityActive;

	private float sensitivity;

	public float mouseSensitivity;

	public float walkSpeed;

	public float runSpeed;

	public float slowSpeed;

	public float maxStamina;

	public float staminaDrop;

	public float staminaRise;

	public float guilt;

	public float initGuilt;

	private float moveX;

	private float moveZ;

	private Vector3 moveDirection;

	private float playerSpeed;

	public float stamina;

	public CharacterController cc;

	public NavMeshAgent gottaSweep;

	public NavMeshAgent gottaWeep;

	public FirstPrizeScript firstPrizeScript;

	public BsodaEffectScript firstPrizeBsoda;

	public NavMeshAgent firstPrize;

	public Transform firstPrizeTransform;

	public Slider staminaBar;

	public Slider classicStaminaBar;

	public float db;

	public string guiltType;

	public GameObject jumpRopeScreen;

	public GameObject jumpingJacksScreen;

	public float height;

	public Material blackSky;

	public Canvas hud;

	public Canvas gaugeHud;

	public Canvas mobile1;

	public Canvas mobile2;

	public string killer;

	public float jumpRopeSpeedMultiplier;

	public PrincipalScript principal;

	public bool inChalk;

	public bool inOffice;

	public PhontyScript phonty;

	public bool inBsoda;

	public NavMeshAgent _0thPrize;

	public Vector3 jumpPosition;

	public bool nametagActive;

	public float prizeForwardFactor;

	public bool lastInChalk;

	public HudScript hudScript;

	public float chalkFailSave;

	public float staminaPending;

	public bool isSliding;

	public float slideSpeed;

	public bool slipping;

	private SubtitleManager sm;

	public int bananas;

	public Vector3 direction;

	public bool gummed;

	public int gums;

	public GameObject gumScreen;

	public AudioClip aud_Splat;

	public int boots;

	public float officeFailSave;

	public HudGaugeManager sg;

	public Sprite gumSprite;

	private List<HudGauge> gumTimers;

	public int craftersBugFixer;

	private bool _inCar;

	[CompilerGenerated]
	private Action m_OnExitCar;

	public Transform car;

	public Vector3 carBack;

	public int cowBugFixer;

	public int beastBugFixer;

	public MrBeastScript mrBeast;

	public bool inCar
	{
		get
		{
			return false;
		}
		set
		{
		}
	}

	public event Action OnExitCar
	{
		[CompilerGenerated]
		add
		{
		}
		[CompilerGenerated]
		remove
		{
		}
	}

	private void Start()
	{
		if (gc != null)
		{
			base.transform.position = new Vector3(base.transform.position.x, height != 0f ? height : base.transform.position.y, base.transform.position.z);
		}
		sensitivityActive = PlayerPrefs.GetInt("AnalogMove", 0) == 1;
		height = base.transform.position.y;
		stamina = maxStamina;
		playerRotation = base.transform.rotation;
		mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 10f);
		principalBugFixer = 1;
		craftersBugFixer = 1;
		flipaturn = PlayerPrefs.GetInt("Mirror", 0) == 1 ? -1f : 1f;
		sm = UnityEngine.Object.FindObjectOfType<SubtitleManager>();
		if (PlayerPrefs.GetInt("ClassicStamina", 0) == 1)
		{
			if (staminaBar != null) staminaBar.gameObject.SetActive(false);
			staminaBar = classicStaminaBar;
			if (staminaBar != null) staminaBar.gameObject.SetActive(true);
		}
		else
		{
			if (classicStaminaBar != null) classicStaminaBar.gameObject.SetActive(false);
		}
		staminaRise = staminaDrop;
		if (gc != null && gc.mode != "pizza" && gc.mode != "reflex" && gc.mode != "pacman" && gc.mode != "oppo" && PlayerPrefs.GetInt("Raldi", 0) == 1)
		{
			base.transform.position = new Vector3(5f, 4f, -20f);
		}
		else if (gc != null && gc.mode != "pizza" && gc.mode != "reflex" && gc.mode != "pacman" && gc.mode != "oppo" && !gc.extreme)
		{
			base.transform.position = new Vector3(5f, 4f, 5f);
		}
		if (gumTimers == null)
		{
			gumTimers = new List<HudGauge>();
		}
	}

	private void Update()
	{
		if (PlayerPrefs.HasKey("MouseSensitivity"))
		{
			mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", mouseSensitivity);
		}
		if (!gummed && !slipping && !inCar)
		{
			base.transform.position = new Vector3(base.transform.position.x, height, base.transform.position.z);
		}
		if (!inCar)
		{
			MouseMove();
			PlayerMove();
		}
		GuiltCheck();
		if (cc != null && cc.velocity.magnitude > 0.1f && gc != null)
		{
			gc.LockMouse();
		}
		if (jumpRope && playtime != null)
		{
			if ((base.transform.position - jumpPosition).magnitude > 6f || (base.transform.position - playtime.transform.position).magnitude > 20f)
			{
				DeactivateJumpRope();
				playtime.Disappoint();
			}
		}
		if (jumpingJacks && unrealPlaytime != null)
		{
			if ((base.transform.position - jumpPosition).magnitude > 6f || (base.transform.position - unrealPlaytime.transform.position).magnitude > 20f)
			{
				DeactivateJumpingJacks();
			}
		}
		if (sweepingFailsave > 0f)
		{
			sweepingFailsave -= Time.deltaTime;
		}
		else
		{
			sweeping = false;
			weeping = false;
			sweeping0thPrize = false;
			inBsoda = false;
			slipping = false;
		}
		if (inChalk != lastInChalk && hudScript != null)
		{
			lastInChalk = inChalk;
			if (inChalk)
			{
				hudScript.DarkenHud();
			}
			else
			{
				hudScript.UnDarkenHud();
			}
		}
		if (chalkFailSave > 0f)
		{
			chalkFailSave -= Time.deltaTime;
		}
		else
		{
			inChalk = false;
		}
		if (officeFailSave > 0f)
		{
			officeFailSave -= Time.deltaTime;
		}
		else
		{
			inOffice = false;
		}
		if (slipping)
		{
			slideSpeed = Mathf.MoveTowards(slideSpeed, 0f, 20f * Time.deltaTime);
			if (cc != null)
			{
				cc.Move(direction.normalized * slideSpeed * Time.deltaTime);
			}
		}
		if (bootsActive && boots > 0)
		{
			boots--;
		}
		if (nametagActive && playtime != null)
		{
			playtime.playCool = 5f;
		}
		if (gums > 0 && gumScreen != null && !gumScreen.activeSelf)
		{
			gumScreen.SetActive(true);
		}
		if (gummed && gums <= 0 && gumScreen != null && gumScreen.activeSelf)
		{
			gumScreen.SetActive(false);
		}
	}

	private void FixedUpdate()
	{
		StaminaCheck();
	}

	private void MouseMove()
	{
		float desktopLook = Input.touchSupported ? 0f : Input.GetAxis("Mouse X");
		float mobileLook = RaldiMobileInput.ConsumeLookX();
		playerRotation.eulerAngles = new Vector3(playerRotation.eulerAngles.x, playerRotation.eulerAngles.y, fliparoo);
		playerRotation.eulerAngles += Vector3.up * (desktopLook * mouseSensitivity + mobileLook) * Time.timeScale * flipaturn;
		base.transform.rotation = playerRotation;
	}

	private void PlayerMove()
	{
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.zero;
		float axisV = Input.GetAxis("Vertical");
		float axisH = Input.GetAxis("Horizontal");
		Vector2 mob = RaldiMobileInput.Move;
		if (mob.sqrMagnitude > 0.0001f)
		{
			axisV += mob.y;
			axisH += mob.x;
		}
		vector = base.transform.forward * axisV;
		vector2 = base.transform.right * axisH;
		if (PlayerPrefs.GetInt("Mirror", 0) == 1)
		{
			vector2 *= -1f;
		}
		bool runHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetButton("Run") || RaldiMobileInput.RunToggle;
		if (!gummed && !slipping && stamina > 0f)
		{
			if (runHeld && !weeping)
			{
				playerSpeed = runSpeed;
				sensitivity = 1f;
				if (cc != null && cc.velocity.magnitude > 0.1f && !hugging && !sweeping && !sweeping0thPrize)
				{
					ResetGuilt("running", 0.1f, 1f);
				}
			}
			else
			{
				playerSpeed = walkSpeed;
				if (sensitivityActive)
				{
					sensitivity = Mathf.Clamp((vector2 + vector).magnitude, 0f, 1f);
				}
				else
				{
					sensitivity = 1f;
				}
			}
		}
		else
		{
			playerSpeed = walkSpeed;
			if (sensitivityActive)
			{
				sensitivity = Mathf.Clamp((vector2 + vector).magnitude, 0f, 1f);
			}
			else
			{
				sensitivity = 1f;
			}
		}
		if (bootsActive)
		{
			playerSpeed *= 1.5f;
		}
		if (sweeping0thPrize)
		{
			playerSpeed *= 1.3f;
		}
		if (weeping)
		{
			playerSpeed *= 0.5f;
		}
		playerSpeed *= Time.deltaTime;
		moveDirection = (vector + vector2).normalized * playerSpeed * sensitivity;
		if (sweeping && !bootsActive && gottaSweep != null)
		{
			moveDirection = gottaSweep.velocity * Time.deltaTime + moveDirection * 0.3f;
		}
		else if (weeping && !bootsActive && gottaWeep != null)
		{
			moveDirection = gottaWeep.velocity * Time.deltaTime + moveDirection * 0.3f;
		}
		else if (hugging && !bootsActive && firstPrize != null && firstPrizeTransform != null)
		{
			moveDirection = firstPrize.velocity * 1.2f * Time.deltaTime + (new Vector3(firstPrizeTransform.position.x, height, firstPrizeTransform.position.z) + new Vector3(Mathf.RoundToInt(firstPrizeTransform.forward.x), 0f, Mathf.RoundToInt(firstPrizeTransform.forward.z)) * 3f - base.transform.position) * principalBugFixer;
		}
		else if (jumpRope)
		{
			Camera cam = Camera.main;
			CameraScript camScript = cam != null ? cam.GetComponent<CameraScript>() : null;
			float jumpH = camScript != null ? camScript.jumpHeight : 0f;
			if (jumpH <= 0f)
			{
				moveDirection = Vector3.zero;
			}
			else
			{
				moveDirection *= 0.5f;
			}
		}
		else if (jumpingJacks)
		{
			moveDirection = Vector3.zero;
		}
		if (gummed || slipping || inCar)
		{
			moveDirection = Vector3.zero;
		}
		if (cc != null && cc.enabled)
		{
			cc.Move(moveDirection);
		}
	}

	private void StaminaCheck()
	{
		bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetButton("Run") || RaldiMobileInput.RunToggle;
		bool moving = (Mathf.Abs(Input.GetAxis("Horizontal")) + Mathf.Abs(Input.GetAxis("Vertical")) > 0.1f) || RaldiMobileInput.Move.sqrMagnitude > 0.01f || (cc != null && cc.velocity.magnitude > 0.1f);
		float dt = Time.fixedDeltaTime;
		if (moving && running && stamina > 0f && !gummed)
		{
			stamina -= staminaDrop * dt;
			if (stamina < 0f && stamina > -5f)
			{
				stamina = -5f;
			}
		}
		else if (stamina < maxStamina)
		{
			stamina += staminaRise * dt;
			if (stamina > maxStamina)
			{
				stamina = maxStamina;
			}
		}
		if (stamina < -5f)
		{
			stamina = -5f;
		}
		if (staminaBar != null)
		{
			float pct = Mathf.Clamp01(stamina / maxStamina) * 100f;
			staminaBar.value = Mathf.MoveTowards(staminaBar.value, pct, 50f * dt);
		}
		if (classicStaminaBar != null && classicStaminaBar != staminaBar)
		{
			float pct2 = Mathf.Clamp01(stamina / maxStamina) * 100f;
			classicStaminaBar.value = Mathf.MoveTowards(classicStaminaBar.value, pct2, 50f * dt);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null)
		{
			return;
		}
		string n = other.name;
		string tag = other.tag;
		if ((n == "Baldi" || n == "Raldi" || n == "Baldi(Clone)" || n == "Raldi(Clone)" || n == "Dr Reflex" || n == "Pac-Man" || n == "Horsey" || n == "Dave" || n == "Marcello" || n == "Clocky" || n.Contains("Oppo") || n == "MrBeast") && !gameOver)
		{
			bool canKill = true;
			if (n == "Baldi" && gc != null && gc.debugMode)
			{
				canKill = false;
			}
			if (n == "MrBeast" && mrBeast != null && !mrBeast.angry)
			{
				canKill = false;
			}
			if (n == "Baldi" && baldi != null && baldi.eatingApple)
			{
				canKill = false;
			}
			if (n == "Dr Reflex" && tag == "NPC" && gc != null && gc.sunGlassesActive)
			{
				canKill = false;
			}
			if (n == "Dave" && tag == "NPC" && gc != null && gc.item != null && (gc.item[0] == 25 || gc.item[1] == 25 || gc.item[2] == 25))
			{
				DaveScript ds = UnityEngine.Object.FindObjectOfType<DaveScript>();
				if (ds != null)
				{
					StartCoroutine(ds.Pizza());
				}
				LoseItemByID(25);
				canKill = false;
			}
			if (n == "Dr Reflex" && tag != "NPC")
			{
				if (gc != null && gc.item != null && (gc.item[0] == 31 || gc.item[1] == 31 || gc.item[2] == 31))
				{
					LoseItemByID(31);
					StartCoroutine(gc.drReflex.Apple());
					canKill = false;
				}
			}
			if (n == "Baldi" || n == "Raldi" || n == "Baldi(Clone)" || n == "Raldi(Clone)")
			{
				if (gc != null && gc.item != null && (gc.item[0] == 14 || gc.item[1] == 14 || gc.item[2] == 14) && baldi != null && baldi.appleEatingTime <= 0f)
				{
					LoseItemByID(14);
					BaldiScript target = n.StartsWith("Raldi") && raldi != null ? raldi : baldi;
					if (target != null)
					{
						StartCoroutine(target.Apple());
					}
					canKill = false;
				}
			}
			if (canKill)
			{
				GameOver(n);
				return;
			}
		}
		if (n == "Playtime")
		{
			if (playtime != null && playtime.playCool <= 0f && !nametagActive && !jumpRope)
			{
				ActivateJumpRope();
			}
		}
		else if (n == "UnrealPlaytime")
		{
			if (unrealPlaytime != null && unrealPlaytime.playCool <= 0f && !nametagActive && !jumpingJacks)
			{
				ActivateJumpingJacks();
			}
		}
		else if (n == "Banana")
		{
			StartCoroutine(NanaPeel(other.transform));
		}
		else if (n == "Gum")
		{
			StartCoroutine(Gum(other.gameObject));
		}
		else if (n == "DoorPackage" && door != null)
		{
			door.OpenDoor();
		}
	}

	private void LoseItemByID(int id)
	{
		if (gc == null || gc.item == null)
		{
			return;
		}
		for (int i = 0; i < gc.item.Length; i++)
		{
			if (gc.item[i] == id)
			{
				gc.LoseItem(i);
				return;
			}
		}
	}

	public void GameOver(string killer = "Baldi")
	{
		if (gameOver)
		{
			return;
		}
		if (PlayerPrefs.GetInt("WeakBald", 0) == 1 && (killer == "Baldi" || killer == "Raldi"))
		{
			// soft mode ignores first hit from baldi in weakbald fun setting
		}
		PlayerPrefs.SetInt("KilledBy" + killer, PlayerPrefs.GetInt("KilledBy" + killer, 0) + 1);
		gameOver = true;
		this.killer = killer;
		RenderSettings.skybox = blackSky;
		Camera cam = Camera.main;
		if (cam != null)
		{
			Transform sprite = cam.transform.Find("PlayerSprite");
			if (sprite != null) sprite.gameObject.SetActive(true);
		}
		if (gc != null)
		{
			StartCoroutine(gc.EndSequence());
		}
		StartCoroutine(KeepTheHudOff());
	}

	public IEnumerator KeepTheHudOff()
	{
		while (gameOver)
		{
			if (hud != null) hud.enabled = false;
			if (gaugeHud != null) gaugeHud.enabled = false;
			if (mobile1 != null) mobile1.enabled = false;
			if (mobile2 != null) mobile2.enabled = false;
			if (jumpRopeScreen != null) jumpRopeScreen.SetActive(false);
			if (jumpingJacksScreen != null) jumpingJacksScreen.SetActive(false);
			if (gumScreen != null) gumScreen.SetActive(false);
			yield return new WaitForEndOfFrame();
		}
		if (hud != null) hud.enabled = true;
		if (gaugeHud != null) gaugeHud.enabled = true;
		if (mobile1 != null) mobile1.enabled = true;
		if (mobile2 != null) mobile2.enabled = true;
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null)
		{
			return;
		}
		string n = other.name;
		if (n == "Office Trigger")
		{
			inOffice = true;
			officeFailSave = 1f;
		}
		else if (n == "Gotta Sweep")
		{
			sweeping = true;
			sweepingFailsave = 1f;
		}
		else if (n == "Gotta Weep")
		{
			weeping = true;
			sweepingFailsave = 1f;
		}
		else if (n.Contains("1st Prize"))
		{
			NavMeshAgent agent = other.GetComponent<NavMeshAgent>();
			FirstPrizeScript fps = other.GetComponent<FirstPrizeScript>();
			BsodaEffectScript bs = other.GetComponent<BsodaEffectScript>();
			if (agent != null)
			{
				firstPrize = agent;
				firstPrizeTransform = other.transform;
			}
			if (fps != null) firstPrizeScript = fps;
			if (bs != null) firstPrizeBsoda = bs;
			if (agent != null && agent.velocity.magnitude > 5f && !nametagActive)
			{
				hugging = true;
				sweepingFailsave = 1f;
			}
			else
			{
				hugging = false;
			}
		}
		else if (n == "0th Prize")
		{
			sweeping0thPrize = true;
			sweepingFailsave = 1f;
		}
		else if (other.CompareTag("EvilBSODA"))
		{
			inBsoda = true;
			Rigidbody rb = other.GetComponent<Rigidbody>();
			if (rb != null && cc != null)
			{
				cc.Move(rb.velocity * Time.deltaTime);
			}
			sweepingFailsave = 1f;
		}
		else if (other.CompareTag("Chalk"))
		{
			inChalk = true;
			chalkFailSave = 1f;
		}
		else if (n == "FuckassRedCircle" && mrBeast != null)
		{
			mrBeast.ChallengeFailed();
		}
	}

	public void ApplyFirstPrize(Transform targetPrize)
	{
		if (targetPrize == null)
		{
			return;
		}
		firstPrize = targetPrize.GetComponent<NavMeshAgent>();
		firstPrizeScript = targetPrize.GetComponent<FirstPrizeScript>();
		firstPrizeTransform = targetPrize;
		firstPrizeBsoda = targetPrize.GetComponent<BsodaEffectScript>();
	}

	private void OnTriggerExit(Collider other)
	{
		if (other == null)
		{
			return;
		}
		string n = other.name;
		if (n == "Office Trigger")
		{
			inOffice = false;
			if (door != null && door.lockTime > 0f)
			{
				ResetGuilt("escape", door.lockTime, 0.25f);
			}
		}
		else if (n == "Gotta Sweep")
		{
			sweeping = false;
		}
		else if (n == "Gotta Weep")
		{
			weeping = false;
		}
		else if (n == "0th Prize")
		{
			sweeping0thPrize = false;
		}
		else if (n == "1st Prize")
		{
			hugging = false;
		}
		else if (other.CompareTag("EvilBSODA"))
		{
			inBsoda = false;
		}
		else if (other.CompareTag("Chalk"))
		{
			inChalk = false;
		}
		else if (n == "FuckassRedCircle" && mrBeast != null)
		{
			mrBeast.ChallengeFailed();
		}
	}

	public void ResetGuilt(string type, float amount, float sensitivity)
	{
		if (amount >= guilt || type == guiltType)
		{
			guilt = amount;
			guiltType = type;
			this.sensitivity = sensitivity;
		}
		if (phonty != null)
		{
			phonty.locationOfSound = base.transform.position;
			phonty.currentPriority = 1f;
		}
	}

	private void GuiltCheck()
	{
		if (guilt > 0f)
		{
			guilt -= Time.deltaTime;
		}
	}

	public void ActivateJumpRope()
	{
		jumpRope = true;
		jumpPosition = base.transform.position;
		if (jumpRopeScreen != null)
		{
			jumpRopeScreen.SetActive(true);
		}
	}

	public void DeactivateJumpRope()
	{
		jumpRope = false;
		if (jumpRopeScreen != null)
		{
			jumpRopeScreen.SetActive(false);
		}
	}

	public void ActivateJumpingJacks()
	{
		jumpingJacks = true;
		jumpPosition = base.transform.position;
		if (jumpingJacksScreen != null)
		{
			jumpingJacksScreen.SetActive(true);
		}
	}

	public void DeactivateJumpingJacks()
	{
		jumpingJacks = false;
		if (jumpingJacksScreen != null)
		{
			jumpingJacksScreen.SetActive(false);
		}
		if (playtime != null)
		{
			playtime.playCool = 15f;
		}
	}

	public void ActivateBoots()
	{
		bootsActive = true;
		boots = 15;
		StartCoroutine(BootTimer());
	}

	private IEnumerator BootTimer()
	{
		float time = 15f;
		while (time > 0f)
		{
			time -= Time.deltaTime;
			boots = Mathf.CeilToInt(time);
			yield return null;
		}
		bootsActive = false;
		boots = 0;
	}

	public void SetStamina(StaminaChangeMode s, float value)
	{
		switch (s)
		{
		case StaminaChangeMode.Add:
			stamina += value;
			break;
		case StaminaChangeMode.Remove:
			stamina -= value;
			break;
		case StaminaChangeMode.Multiply:
			stamina *= value;
			break;
		case StaminaChangeMode.Divide:
			if (value != 0f) stamina /= value;
			break;
		case StaminaChangeMode.Set:
			stamina = value;
			break;
		}
		if (stamina > maxStamina) stamina = maxStamina;
		if (stamina < -5f) stamina = -5f;
		if (staminaBar != null)
		{
			staminaBar.value = Mathf.Clamp01(stamina / maxStamina) * 100f;
		}
		StartCoroutine(StaminometerSlide());
	}

	private IEnumerator StaminometerSlide()
	{
		yield return null;
	}

	private IEnumerator NanaPeel(Transform banana)
	{
		if (banana == null) yield break;
		if (bootsActive)
		{
			PlaySplat();
			UnityEngine.Object.Destroy(banana.gameObject);
			yield break;
		}
		if (slipping) yield break;
		slipping = true;
		bananas++;
		Vector3 dir = base.transform.forward;
		if (cc != null && cc.velocity.sqrMagnitude > 0.01f)
		{
			dir = cc.velocity.normalized;
		}
		direction = dir;
		slideSpeed = 60f;
		PlaySplat();
		if (sm != null && aud_Splat != null)
		{
			sm.Add2DSubtitle("*SLIP*", aud_Splat.length, Color.yellow);
		}
		yield return new WaitForSeconds(1.5f);
		slipping = false;
		bananas = Mathf.Max(0, bananas - 1);
		if (banana != null)
		{
			UnityEngine.Object.Destroy(banana.gameObject);
		}
	}

	private IEnumerator Gum(GameObject gum)
	{
		if (gum == null) yield break;
		if (bootsActive)
		{
			UnityEngine.Object.Destroy(gum);
			yield break;
		}
		if (gummed) yield break;
		gummed = true;
		gums++;
		if (gumScreen != null)
		{
			gumScreen.SetActive(true);
		}
		PlaySplat();
		yield return new WaitForSeconds(3f);
		if (gummed && gums <= 1)
		{
			ResetGum();
		}
		if (gum != null)
		{
			UnityEngine.Object.Destroy(gum);
		}
	}

	private void PlaySplat()
	{
		if (aud_Splat == null)
		{
			return;
		}
		AudioSource src = GetComponent<AudioSource>();
		if (src != null)
		{
			src.PlayOneShot(aud_Splat);
		}
		else if (gc != null)
		{
			gc.Hear(base.transform.position, 1f);
		}
	}

	public void ResetGum()
	{
		if (gumTimers != null)
		{
			for (int i = 0; i < gumTimers.Count; i++)
			{
				if (gumTimers[i] != null)
				{
					gumTimers[i].Deactivate();
				}
			}
			gumTimers.Clear();
		}
		gums = 0;
		if (gumScreen != null)
		{
			gumScreen.SetActive(false);
		}
		gummed = false;
	}
}
