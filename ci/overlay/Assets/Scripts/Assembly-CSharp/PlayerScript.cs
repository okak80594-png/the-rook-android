using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using ControlFreak2;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class PlayerScript : MonoBehaviour
{
	public InputManager _Input;
	private BsodaEffectScript effe;
	public GameControllerScript gc;
	public BaldiScript baldi;
	public studentSpriteScript sprite;
	public DoorScript door;
	public PlaytimeScript playtime;
	public int health;
	public bool gameOver;
	public bool jumpRope;
	public bool fnf;
	public bool outside;
	public bool sweeping;
	public bool hugging;
	public bool bootsActive;
	public bool locked;
	public int principalBugFixer;
	public float sweepingFailsave;
	public float fliparoo;
	public float flipaturn;
	private Quaternion playerRotation;
	public Vector3 frozenPosition;
	private bool sensitivityActive;
	private float sensitivity;
	public float mouseSensitivity;
	public float walkSpeed;
	public float runSpeed;
	public float slowSpeed;
	public float maxStamina;
	public float staminaRate;
	public float guilt;
	public float initGuilt;
	private float moveX;
	private float moveZ;
	private Vector3 moveDirection;
	private float playerSpeed;
	public float SpeedMultiplier;
	public float stamina;
	public CharacterController cc;
	public NavMeshAgent gottaSweep;
	public NavMeshAgent firstPrize;
	public Transform firstPrizeTransform;
	public Slider staminaBar;
	public Slider OverStamBar;
	public float db;
	public string guiltType;
	public GameObject jumpRopeScreen;
	public float height;
	public Material blackSky;
	public Canvas hud;
	public Canvas mobile1;
	public Canvas mobile2;
	public Image[] helthImages;
	public Sprite hpAlive;
	public Sprite hpDead;
	public float ChargeTime;
	public LiveReactionScipt live;
	public float invinceFrames;
	public AudioSource aud;
	public AudioClip[] footstepSounds;
	public AudioClip hurtSFX;
	private float footstepTimer;
	private int footstepID;
	public bool UsedTheThrophyItem;
	public CinemachineVirtualCamera playerVCam;
	public bool holdingObject;
	[SerializeField]
	private HealthBarFloat healthBarFloat;
	private float healthBarShakeIntensity;
	public SaveLoadSystem saveFile;
	public List<Transform> currentHealthbarsLost;
	public List<Transform> HealthbarsLost;
	private List<Vector3> currentHealthbarsLostOriginalPosition;
	public Transform officeTrigger;
	public PlaceableBlockageScript placeableBlockage;
	[HideInInspector]
	public int DamageTaken;

	private void Start()
	{
		if (PlayerPrefs.GetInt("AnalogMove") == 1)
		{
			sensitivityActive = true;
		}
		height = base.transform.position.y;
		stamina = maxStamina;
		playerRotation = base.transform.rotation;
		saveFile = FindObjectOfType<SaveLoadSystem>();
		if (saveFile != null && saveFile.Data != null)
		{
			mouseSensitivity = saveFile.Data.mouseSensitivity;
		}
		if (mouseSensitivity <= 0f)
		{
			mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
		}
		_Input = FindObjectOfType<InputManager>();
		principalBugFixer = 1;
		flipaturn = 1f;
		if (SpeedMultiplier <= 0f)
		{
			SpeedMultiplier = 1f;
		}
		if (firstPrize != null)
		{
			effe = firstPrize.gameObject.GetComponent<BsodaEffectScript>();
		}
		DamageTaken = 0;
		if (currentHealthbarsLost == null)
		{
			currentHealthbarsLost = new List<Transform>();
		}
		if (HealthbarsLost == null)
		{
			HealthbarsLost = new List<Transform>();
		}
		currentHealthbarsLostOriginalPosition = new List<Vector3>();
		currentHealthbarsLostOriginalPosition.Add(officeTrigger != null ? officeTrigger.position : Vector3.zero);
	}

	private void Update()
	{
		if (invinceFrames > 0f)
		{
			invinceFrames -= Time.deltaTime;
		}
		else
		{
			UsedTheThrophyItem = false;
		}
		if (health <= 0)
		{
			gameOver = true;
		}
		else if (health > 3)
		{
			health = 3;
		}
		Vector3 pos = base.transform.position;
		base.transform.position = new Vector3(pos.x, height, pos.z);
		MouseMove();
		PlayerMove();
		FovThing();
		StaminaCheck();
		GuiltCheck();
		if (cc != null && cc.velocity.magnitude > 0.1f)
		{
			if (gc != null)
			{
				gc.LockMouse();
			}
			footstepTimer -= Time.deltaTime;
			if (footstepTimer <= 0f && footstepSounds != null && footstepSounds.Length > 0 && aud != null)
			{
				footstepID = Random.Range(0, footstepSounds.Length);
				if (footstepSounds[footstepID] != null)
				{
					aud.PlayOneShot(footstepSounds[footstepID]);
				}
				footstepTimer = 0.35f;
			}
		}
		if (jumpRope && (base.transform.position - frozenPosition).magnitude >= 1f)
		{
			DeactivateJumpRope();
		}
		if (sweepingFailsave > 0f)
		{
			sweepingFailsave -= Time.deltaTime;
		}
		else
		{
			sweeping = false;
			hugging = false;
		}
	}

	private void MouseMove()
	{
		if (locked)
		{
			return;
		}
		this.playerRotation.eulerAngles = new Vector3(this.playerRotation.eulerAngles.x, this.playerRotation.eulerAngles.y, this.fliparoo);
		float lookX = DaldiMobileInput.ConsumeLookX();
		this.playerRotation.eulerAngles = this.playerRotation.eulerAngles + Vector3.up * lookX * this.mouseSensitivity * Time.timeScale * this.flipaturn;
		base.transform.rotation = this.playerRotation;
	}

	private Vector2 ReadMove()
	{
		if (_Input != null)
		{
			return _Input.MoveInput;
		}
		if (DaldiMobileInput.Move.sqrMagnitude > 0.0001f)
		{
			return DaldiMobileInput.Move;
		}
		float x = CF2Input.GetAxis("Strafe");
		float y = CF2Input.GetAxis("Forward");
		if (Mathf.Abs(x) < 0.01f && Mathf.Abs(y) < 0.01f)
		{
			if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
			if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
			if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
			if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
		}
		return new Vector2(x, y);
	}

	private bool RunHeld()
	{
		if (_Input != null)
		{
			return _Input.GetAction("Run");
		}
		return DaldiMobileInput.RunToggle || CF2Input.GetButton("Run") || Input.GetKey(KeyCode.LeftShift);
	}

	private void PlayerMove()
	{
		if (locked)
		{
			return;
		}
		Vector2 mv = ReadMove();
		Vector3 vector = base.transform.forward * mv.y;
		Vector3 vector2 = base.transform.right * mv.x;
		if (stamina > 0f)
		{
			if (RunHeld())
			{
				playerSpeed = runSpeed;
				sensitivity = 1f;
				if (cc != null && cc.velocity.magnitude > 0.1f && !hugging && !sweeping)
				{
					ResetGuilt("running", 0.1f);
				}
			}
			else
			{
				playerSpeed = walkSpeed;
				sensitivity = sensitivityActive ? Mathf.Clamp((vector2 + vector).magnitude, 0f, 1f) : 1f;
			}
		}
		else
		{
			playerSpeed = walkSpeed;
			sensitivity = sensitivityActive ? Mathf.Clamp((vector2 + vector).magnitude, 0f, 1f) : 1f;
		}
		playerSpeed *= Time.deltaTime;
		moveDirection = (vector + vector2).normalized * playerSpeed * sensitivity * SpeedMultiplier;
		if (sweeping && !bootsActive)
		{
			if (gottaSweep != null)
			{
				moveDirection = gottaSweep.velocity * Time.deltaTime + moveDirection * 0.3f;
			}
		}
		else if (hugging && !bootsActive)
		{
			if (firstPrize != null && firstPrizeTransform != null)
			{
				moveDirection = (firstPrize.velocity * 1.2f * Time.deltaTime + new Vector3(firstPrizeTransform.position.x, height, firstPrizeTransform.position.z) - base.transform.position) * (float)principalBugFixer;
			}
		}
		else if (jumpRope)
		{
			moveDirection = Vector3.zero;
		}
		if (cc != null)
		{
			cc.Move(moveDirection);
		}
	}

	public void Knock(float Force, float duration)
	{
		locked = true;
		base.StartCoroutine(MoveToCoroutine(Force, duration));
	}

	private IEnumerator MoveToCoroutine(float speed, float duration)
	{
		float elapsedTime = 0f;
		Vector3 direction = -base.transform.forward;
		if (cc != null)
		{
			while (elapsedTime < duration)
			{
				cc.Move(direction * speed * Time.deltaTime);
				elapsedTime += Time.deltaTime;
				yield return null;
			}
		}
		locked = false;
	}

	private void FovThing()
	{
		if (playerVCam == null || gc == null)
		{
			return;
		}
		float target = gc.learningActive ? 50f : 65f;
		playerVCam.m_Lens.FieldOfView = Mathf.Lerp(playerVCam.m_Lens.FieldOfView, target, Time.deltaTime * 8f);
	}

	private void StaminaCheck()
	{
		if (cc != null && cc.velocity.magnitude > 0.1f)
		{
			if (RunHeld() && stamina > 0f)
			{
				stamina -= staminaRate * Time.deltaTime;
			}
			if (stamina < -5f)
			{
				stamina = -5f;
			}
		}
		else if (stamina < maxStamina)
		{
			stamina += staminaRate * Time.deltaTime;
			if (stamina > maxStamina)
			{
				stamina = maxStamina;
			}
		}
		if (staminaBar != null)
		{
			staminaBar.value = stamina / maxStamina * 100f;
		}
		if (OverStamBar != null)
		{
			OverStamBar.value = stamina > maxStamina ? (stamina - maxStamina) / maxStamina * 100f : 0f;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || other.transform == null)
		{
			return;
		}
		string n = other.transform.name;
		if (n == "Daldi" || n == "DaldiHead")
		{
			if (gc != null && !gc.debugMode && !gc.god && !gc.bossStart)
			{
				hurt(3);
			}
			return;
		}
		if ((n == "Plagmit" || n == "Playtime") && !jumpRope && playtime != null && playtime.playCool <= 0f)
		{
			ActivateJumpRope();
			return;
		}
		if (n == "ruler" || n == "gull" || n == "OllieCutout" || n == "tudent" || n == "Rock")
		{
			Destroy(other.gameObject);
			hurt(1);
			return;
		}
		if (n == "1st Prize" && invinceFrames <= 0f)
		{
			hurt(1);
			Knock(10f, 0.5f);
		}
	}

	public IEnumerator KeepTheHudOff()
	{
		while (gameOver)
		{
			if (hud != null) hud.enabled = false;
			if (mobile1 != null) mobile1.enabled = false;
			if (mobile2 != null) mobile2.enabled = false;
			if (jumpRopeScreen != null) jumpRopeScreen.SetActive(false);
			yield return new WaitForEndOfFrame();
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		if (other.transform.name == "Gotta Sweep")
		{
			sweeping = true;
			sweepingFailsave = 1f;
		}
		else if (other.transform.name == "1st Prize" && firstPrize != null && firstPrize.velocity.magnitude > 5f)
		{
			hugging = true;
			sweepingFailsave = 1f;
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other == null) return;
		if (other.transform.name == "Gotta Sweep")
		{
			sweeping = false;
		}
		else if (other.transform.name == "1st Prize")
		{
			hugging = false;
		}
	}

	public void ResetGuilt(string type, float amount)
	{
		if (amount >= guilt)
		{
			guilt = amount;
			guiltType = type;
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
		if (jumpRopeScreen != null) jumpRopeScreen.SetActive(true);
		jumpRope = true;
		frozenPosition = base.transform.position;
	}

	public void DeactivateJumpRope()
	{
		if (jumpRopeScreen != null) jumpRopeScreen.SetActive(false);
		jumpRope = false;
	}

	public void ActivateBoots()
	{
		bootsActive = true;
		base.StartCoroutine(BootTimer());
	}

	private IEnumerator BootTimer()
	{
		float time = 15f;
		while (time > 0f)
		{
			time -= Time.deltaTime;
			yield return null;
		}
		bootsActive = false;
	}

	public void hurt(int damage = 1)
	{
		if (invinceFrames > 0f || gc == null || gc.god)
		{
			return;
		}
		if (aud != null && hurtSFX != null)
		{
			aud.PlayOneShot(hurtSFX);
		}
		if (live != null)
		{
			live.ChangeChannelForTime("sad");
		}
		DamageTaken += damage;
		health -= damage;
		invinceFrames = 1f;
		if (health < 0)
		{
			health = 0;
		}
		if (health <= 0)
		{
			gameOver = true;
			if (gc != null) gc.god = gc.god;
		}
		if (helthImages != null)
		{
			for (int i = 0; i < helthImages.Length; i++)
			{
				if (helthImages[i] != null)
				{
					helthImages[i].sprite = (i < health) ? hpAlive : hpDead;
				}
			}
		}
		if (healthBarFloat != null)
		{
			healthBarShakeIntensity = 1f;
		}
	}

	public void heal(int amout = 1)
	{
		health += amout;
		if (health > 3) health = 3;
		UsedTheThrophyItem = true;
	}

	public void ChangePosition(float x, float y, float z)
	{
		if (cc != null) cc.enabled = false;
		base.transform.position = new Vector3(x, y, z);
		height = y;
		if (cc != null) cc.enabled = true;
	}

	private void RemoveHealthBar(Transform healthBar)
	{
		if (currentHealthbarsLost != null && healthBar != null)
		{
			currentHealthbarsLost.Add(healthBar);
		}
	}

	private void AddHealthBar(Transform healthBar)
	{
		if (currentHealthbarsLost != null && healthBar != null)
		{
			currentHealthbarsLost.Remove(healthBar);
		}
	}
}
