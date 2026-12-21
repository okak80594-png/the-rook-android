using UnityEngine;

public class BasicPlayer : MonoBehaviour
{
	public InputManager _Input;
	[Header("floats")]
	public float Sens = 1f;
	public float Speed = 35f;
	public float RunSpeed = 50f;
	public float Jump = 1f;
	public float Gravity = -9.81f;
	[Header("bools")]
	public bool grounded;
	[Header("transforms/gameObjects")]
	public Transform check;
	public Transform topCheck;
	public GameObject PauseMenu;
	[Header("other")]
	public Vector3 playerVelocity;
	public float dis = 0.2f;
	public BasicCamera cs;
	public LayerMask mask;
	public float stamina;
	private float footstepTimer;
	private Quaternion playerRotation;
	private CharacterController controller;
	private bool paused;
	private float jumpTimer;

	private void Start()
	{
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		controller = GetComponent<CharacterController>();
		_Input = InputManager.Current != null ? InputManager.Current : FindObjectOfType<InputManager>();
	}

	private void Update()
	{
		if (jumpTimer > 0f)
		{
			jumpTimer -= Time.deltaTime;
		}
		HandleMovement();
		if (Input.GetKeyDown(KeyCode.Pause) || Input.GetKeyDown(KeyCode.Escape))
		{
			paused = !paused;
			Time.timeScale = paused ? 0f : 1f;
			if (PauseMenu != null)
			{
				PauseMenu.SetActive(paused);
			}
		}
	}

	private static float Axis(string name)
	{
		try
		{
			return Input.GetAxis(name);
		}
		catch
		{
			return 0f;
		}
	}

	private void HandleMovement()
	{
		float mx = Axis("Mouse X") * Sens * Time.timeScale;
		float my = Axis("Mouse Y") * Sens * Time.timeScale;
		Vector3 euler = playerRotation.eulerAngles;
		euler.y += mx;
		euler.x = Mathf.Clamp(euler.x - my, -90f, 90f);
		playerRotation = Quaternion.Euler(euler);
		transform.rotation = playerRotation;
		grounded = check != null && Physics.CheckSphere(check.position, dis, mask);
		if (topCheck != null && Physics.CheckSphere(topCheck.position, dis, mask))
		{
			playerVelocity.y = -10f;
		}
		if (Input.GetKeyDown(KeyCode.Space) && grounded)
		{
			playerVelocity.y = Jump;
			jumpTimer = 0.1f;
		}
		if (grounded && jumpTimer <= 0f)
		{
			playerVelocity.y = 0f;
		}
		if (_Input != null)
		{
			Vector3 forward = transform.forward;
			Vector3 right = transform.right;
			Vector3 move = right * _Input.MoveInput.x + forward * _Input.MoveInput.y;
			move.y = 0f;
			if (move.magnitude > 1f)
			{
				move.Normalize();
			}
			float speed = _Input.GetAction("Run") ? RunSpeed : Speed;
			if (controller != null)
			{
				controller.Move(move * speed * Time.deltaTime);
			}
		}
		playerVelocity.y += Gravity * Time.deltaTime;
		if (controller != null)
		{
			controller.Move(playerVelocity * Time.deltaTime);
		}
	}
}
