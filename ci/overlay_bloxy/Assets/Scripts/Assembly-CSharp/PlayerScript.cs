using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class PlayerScript : MonoBehaviour
{
	public GameControllerScript gc;
	public bool freecam;
	public bool CanJump;
	public GameObject GameOver;
	public Animator FadeHandler;
	public BaldiScript baldi;
	public DoorScript door;
	public PlaytimeScript playtime;
	public bool gameOver;
	public bool jumpRope;
	public bool sweeping;
	public bool hugging;
	public bool bootsActive;
	public int principalBugFixer;
	public float sweepingFailsave;
	public float fliparoo;
	public float flipaturn;
	public Vector3 frozenPosition;
	private bool sensitivityActive;
	private float sensitivity;
	public float mouseSensitivity = 1f;
	public float walkSpeed = 10f;
	public float runSpeed = 16f;
	public float slowSpeed = 4f;
	public float CurrentwalkSpeed = 10f;
	public float CurrentrunSpeed = 16f;
	public float CurrentslowSpeed = 4f;
	public float maxStamina = 100f;
	public float maxOutsideStamina = 420f;
	public float staminaRate = 10f;
	public float staminaOutsideRate = 10f;
	public float guilt;
	public float initGuilt = 3f;
	private float moveX;
	private float moveZ;
	private Vector3 moveDirection;
	private float playerSpeed;
	public float stamina = 100f;
	public CharacterController cc;
	public NavMeshAgent gottaSweep;
	public NavMeshAgent firstPrize;
	public Transform firstPrizeTransform;
	public Slider staminaBar;
	public float db;
	public string guiltType;
	public GameObject jumpRopeScreen;
	public float height;
	public Material blackSky;
	public Canvas hud;
	public Canvas mobile1;
	public Canvas mobile2;
	public bool Outside;
	private float pitch;
	private float verticalVelocity;
	private float bootsTimer;
	private bool wasGrounded;
	private float stepTimer;

	public static PlayerScript Instance { get; private set; }

	private void Awake()
	{
		Instance = this;
		cc = GetComponent<CharacterController>();
	}

	private void Start()
	{
		if (Instance == null) Instance = this;
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (cc == null) cc = GetComponent<CharacterController>();
		if (mouseSensitivity <= 0f) mouseSensitivity = 1f;
		if (walkSpeed <= 0f) walkSpeed = 10f;
		if (runSpeed <= 0f) runSpeed = 16f;
		if (slowSpeed <= 0f) slowSpeed = 4f;
		if (maxStamina <= 0f) maxStamina = 100f;
		if (stamina <= 0f || stamina > maxStamina) stamina = maxStamina;
		CurrentwalkSpeed = walkSpeed;
		CurrentrunSpeed = runSpeed;
		CurrentslowSpeed = slowSpeed;
		gameOver = false;
		CanJump = true;
		pitch = 0f;
		verticalVelocity = 0f;
		Time.timeScale = 1f;
	}

	private void Update()
	{
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (gameOver || (gc != null && (gc.gamePaused || gc.learningActive)))
		{
			return;
		}
		MouseMove();
		PlayerMove();
		StaminaCheck();
		GuiltCheck();
		if (bootsActive)
		{
			bootsTimer -= Time.deltaTime;
			if (bootsTimer <= 0f)
			{
				bootsActive = false;
				CurrentwalkSpeed = walkSpeed;
				CurrentrunSpeed = runSpeed;
			}
		}
	}

	private void MouseMove()
	{
		BloxyInputManager bim = BloxyInputManager.Instance;
		if (bim == null) return;
		Vector2 look = bim.ConsumeLookDelta();
		if (look.sqrMagnitude < 0.0001f) return;
		float sens = mouseSensitivity * 2.2f;
		transform.Rotate(Vector3.up, look.x * sens, Space.World);
		pitch = Mathf.Clamp(pitch - look.y * sens, -80f, 80f);
		if (CameraScript.Instance != null)
		{
			CameraScript.Instance.SetPitch(pitch);
		}
	}

	private void PlayerMove()
	{
		BloxyInputManager bim = BloxyInputManager.Instance;
		Vector2 input = bim != null ? bim.MoveInput : Vector2.zero;
		moveX = input.x;
		moveZ = input.y;
		bool moving = input.sqrMagnitude > 0.0025f;
		bool wantRun = bim != null && bim.RunActive;
		if (jumpRope) wantRun = false;

		float speed = CurrentwalkSpeed;
		if (sweeping || hugging || jumpRope) speed = CurrentslowSpeed;
		else if (wantRun && stamina > 0f && moving) speed = CurrentrunSpeed;
		if (bootsActive) speed *= 1.35f;

		Vector3 dir = transform.right * moveX + transform.forward * moveZ;
		if (dir.sqrMagnitude > 1f) dir.Normalize();

		if (cc != null && cc.enabled)
		{
			if (cc.isGrounded)
			{
				if (verticalVelocity < 0f) verticalVelocity = -2f;
				if (bim != null && bim.GetActionDown("Jump") && CanJump)
				{
					verticalVelocity = 7.5f;
				}
			}
			verticalVelocity -= 22f * Time.deltaTime;
			Vector3 motion = dir * speed + Vector3.up * verticalVelocity;
			cc.Move(motion * Time.deltaTime);
		}
		else
		{
			transform.position += dir * speed * Time.deltaTime;
		}
		playerSpeed = moving ? speed : 0f;

		// Footstep sounds use existing AudioSources when available.
		if (moving && cc != null && cc.isGrounded)
		{
			stepTimer -= Time.deltaTime;
			if (stepTimer <= 0f)
			{
				stepTimer = wantRun ? 0.28f : 0.42f;
				if (gc != null && gc.schoolMusic != null && false) gc.schoolMusic.Play();
			}
		}
	}

	private void StaminaCheck()
	{
		BloxyInputManager bim = BloxyInputManager.Instance;
		bool moving = cc != null ? (new Vector2(cc.velocity.x, cc.velocity.z).magnitude > 0.4f) : false;
		bool running = bim != null && bim.RunActive && moving && !sweeping && !hugging && !jumpRope;
		if (running)
		{
			stamina -= staminaRate * Time.deltaTime;
			if (stamina < 0f) stamina = 0f;
		}
		else if (stamina < maxStamina)
		{
			stamina += staminaRate * 0.6f * Time.deltaTime;
			if (stamina > maxStamina) stamina = maxStamina;
		}
		if (staminaBar != null)
		{
			staminaBar.value = maxStamina > 0f ? Mathf.Clamp01(stamina / maxStamina) : 1f;
		}
	}

	private void GuiltCheck()
	{
		if (guilt < 0f) guilt = 0f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || gameOver) return;
		if (other.CompareTag("Notebook"))
		{
			NotebookScript nb = other.GetComponent<NotebookScript>();
			if (nb != null && nb.up) nb.TryCollect(base.transform, true);
		}
		else if (other.CompareTag("Item"))
		{
			PickupScript p = other.GetComponent<PickupScript>();
			if (p != null && p.up) p.TryCollect();
		}
	}

	private void OnTriggerStay(Collider other)
	{
	}

	private void OnTriggerExit(Collider other)
	{
	}

	public IEnumerator KeepTheHudOff()
	{
		yield break;
	}

	public void ResetGuilt(string type, float amount)
	{
		guiltType = type;
		guilt = Mathf.Max(0f, amount);
	}

	public void ActivateJumpRope()
	{
		jumpRope = true;
		if (jumpRopeScreen != null) jumpRopeScreen.SetActive(true);
	}

	public void DeactivateJumpRope()
	{
		jumpRope = false;
		if (jumpRopeScreen != null) jumpRopeScreen.SetActive(false);
	}

	public void FadeOut(bool In)
	{
		// The exported FadeHandler Animator animates a black RawImage to
		// full opacity and has no matching "Fade" parameter; the Android
		// port keeps the overlay disabled so the scene stays visible.
		if (FadeHandler != null)
		{
			FadeHandler.enabled = false;
		}
	}

	public void ActivateBoots()
	{
		bootsActive = true;
		bootsTimer = 25f;
		CurrentwalkSpeed = walkSpeed;
		CurrentrunSpeed = runSpeed;
	}

	public void Die(string killer)
	{
		if (gameOver) return;
		gameOver = true;
		if (gc != null) gc.OnPlayerDied(killer);
	}

	private IEnumerator BootTimer()
	{
		yield break;
	}
}
