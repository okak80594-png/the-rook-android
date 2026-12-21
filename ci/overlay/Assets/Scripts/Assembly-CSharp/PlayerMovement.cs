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
		running = DaldiMobileInput.RunToggle || CF2Input.GetButton("Run");
		MouseMove();
		PlayerMove();
		StaminaUpdate();
	}

	private void MouseMove()
	{
		Vector3 euler = transform.rotation.eulerAngles;
		euler.y += DaldiMobileInput.ConsumeLookX();
		transform.rotation = Quaternion.Euler(euler.x, euler.y, euler.z);
	}

	private void PlayerMove()
	{
		float speed = walkSpeed;
		if (running && stamina > 0f)
		{
			speed = runSpeed;
		}
		Vector2 mv = DaldiMobileInput.Move;
		if (mv.sqrMagnitude < 0.0001f)
		{
			mv = new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		}
		if (mv.sqrMagnitude > 1f)
		{
			mv.Normalize();
		}
		Vector3 direction = transform.right * mv.x + transform.forward * mv.y;
		sensitivity = Mathf.Clamp01(direction.magnitude);
		Vector3 normalized = direction.normalized;
		if (cc != null)
		{
			cc.Move(normalized * speed * sensitivity * Time.deltaTime);
		}
	}

	public void StaminaUpdate()
	{
		if (cc == null)
		{
			return;
		}
		if (cc.velocity.magnitude > cc.minMoveDistance)
		{
			if (running)
			{
				stamina -= staminaDrop * Time.deltaTime;
				if (stamina < 0f)
				{
					stamina = 0f;
				}
			}
		}
		else if (stamina < staminaMax)
		{
			stamina += staminaRise * Time.deltaTime;
		}
	}
}
