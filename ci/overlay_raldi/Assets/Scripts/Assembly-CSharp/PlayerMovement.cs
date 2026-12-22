using UnityEngine;
using ControlFreak2;

public class PlayerMovement : MonoBehaviour
{
	public CharacterController cc;

	public float walkSpeed;

	public float runSpeed;

	public float stamina;

	public float staminaDrop;

	public float staminaRise;

	public float staminaMax;

	private float sensitivity;

	private float mouseSensitivity;

	private bool running;

	private void Awake()
	{
		mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 0f);
	}

	private void Start()
	{
		stamina = staminaMax;
		Time.timeScale = 1f;
	}

	private void Update()
	{
		running = RaldiMobileInput.RunToggle || RaldiMobileInput.IsHeld("Run") || CF2Input.GetButton("Run");
		MouseMove();
		PlayerMove();
		StaminaUpdate();
	}

	private void MouseMove()
	{
		Vector3 euler = base.transform.rotation.eulerAngles;
		euler.y += RaldiMobileInput.ConsumeLookX();
		base.transform.rotation = Quaternion.Euler(euler.x, euler.y, euler.z);
	}

	private void PlayerMove()
	{
		float speed = walkSpeed;
		if (running && stamina > 0f) speed = runSpeed;
		Vector2 vector = RaldiMobileInput.Move;
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		}
		if (vector.x * vector.x + vector.y * vector.y > 1f)
		{
			float mag = Mathf.Sqrt(vector.x * vector.x + vector.y * vector.y);
			if (mag > 0f) vector = new Vector2(vector.x / mag, vector.y / mag);
		}
		Vector3 direction = base.transform.right * vector.x + base.transform.forward * vector.y;
		sensitivity = Mathf.Clamp01(direction.magnitude);
		if (cc != null) cc.Move(direction.normalized * speed * sensitivity * Time.deltaTime);
	}

	public void StaminaUpdate()
	{
		if (cc == null) return;
		if (cc.velocity.magnitude > 0.1f)
		{
			if (running)
			{
				stamina -= staminaDrop * Time.deltaTime;
				if (stamina < 0f) stamina = 0f;
			}
		}
		else if (stamina < staminaMax)
		{
			stamina += staminaRise * Time.deltaTime;
		}
	}
}
