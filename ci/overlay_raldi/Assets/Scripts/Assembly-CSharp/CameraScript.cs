using UnityEngine;

public class CameraScript : MonoBehaviour
{
	public GameObject player;

	public PlayerScript ps;

	public Transform baldi;

	public float initVelocity;

	public float velocity;

	public float gravity;

	private int lookBehind;

	public Vector3 offset;

	public float jumpHeight;

	public Vector3 jumpHeightV3;

	public Transform reflex;

	public float walkSpeed;

	public float runSpeed;

	public GameControllerScript gc;

	public PrincipalScript principal;

	private bool spaceToJump;

	private float fov;

	public Transform pacman;

	public Transform phonty;

	public Transform horsey;

	public Transform raldi;

	public Transform dave;

	public Transform clock;

	public Transform beast;

	public Camera[] cams;

	public float bobSpeed;

	public float bobAmount;

	public float runFovMultiply;

	public float fovLerpSpeed;

	private float bobTimer;

	private float baseFov;

	private float currentBobOffset;

	private void Start()
	{
		if (player != null)
		{
			offset = base.transform.position - player.transform.position;
		}
		spaceToJump = PlayerPrefs.GetInt("SpaceToJump", 0) == 1;
		baseFov = PlayerPrefs.GetFloat("FOV", 60f);
		if (cams != null)
		{
			for (int i = 0; i < cams.Length; i++)
			{
				if (cams[i] != null)
				{
					cams[i].fieldOfView = PlayerPrefs.GetFloat("FOV", 60f);
				}
			}
		}
		fov = baseFov;
		if (ps != null)
		{
			walkSpeed = 0f;
			runSpeed = 0f;
		}
	}

	private void Update()
	{
		bool dyn = PlayerPrefs.GetInt("DynamicCamShit", 0) == 1;
		if (cams != null)
		{
			for (int i = 0; i < cams.Length; i++)
			{
				if (!(cams[i] != null))
				{
					continue;
				}
				if (!dyn)
				{
					float target = PlayerPrefs.GetFloat("FOV", 60f);
					if (Mathf.Abs(cams[i].fieldOfView - target) > 0.01f)
					{
						cams[i].fieldOfView = Mathf.Lerp(cams[i].fieldOfView, target, Time.deltaTime * (fovLerpSpeed > 0f ? fovLerpSpeed : 10f));
					}
				}
				else if (ps != null && ps.cc != null)
				{
					float target = PlayerPrefs.GetFloat("FOV", 60f);
					Vector3 v = ps.cc.velocity;
					float speed = Mathf.Sqrt(v.x * v.x + v.z * v.z);
					if (speed > walkSpeed && speed <= runSpeed)
					{
						target *= (runFovMultiply > 0f ? runFovMultiply : 1.1f);
					}
					cams[i].fieldOfView = Mathf.Lerp(cams[i].fieldOfView, target, Time.deltaTime * (fovLerpSpeed > 0f ? fovLerpSpeed : 10f));
				}
			}
		}
		bool wantJump = PlayerPrefs.GetInt("SpaceToJump", 0) == 1;
		if (wantJump != spaceToJump)
		{
			spaceToJump = wantJump;
		}
		if (ps == null)
		{
			return;
		}
		if (ps.jumpRope)
		{
			velocity -= gravity * Time.deltaTime;
			jumpHeight += velocity * Time.deltaTime * 2.7f;
			if (jumpHeight <= 0f)
			{
				jumpHeight = 0f;
				if (!ps.gameOver)
				{
					bool pressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0) || RaldiMobileInput.PrimaryClickDown();
					if (pressed && Time.timeScale != 0f)
					{
						velocity = initVelocity;
					}
				}
			}
			jumpHeightV3 = new Vector3(0f, jumpHeight, 0f);
		}
		else
		{
			jumpHeight = 0f;
			velocity = 0f;
		}
		lookBehind = (Input.GetButton("Look Behind") || RaldiMobileInput.IsHeld("LookBehind")) ? 180 : 0;
	}

	private void LateUpdate()
	{
		if (player == null || ps == null)
		{
			return;
		}
		Vector3 basePos = player.transform.position + offset;
		if (ps.gameOver)
		{
			if (baldi != null)
			{
				base.transform.position = baldi.position + baldi.forward * 2f + new Vector3(0f, 5f, 0f);
				base.transform.LookAt(new Vector3(baldi.position.x, baldi.position.y + 4.5f, baldi.position.z));
			}
			return;
		}
		if (ps.jumpRope)
		{
			base.transform.position = basePos + jumpHeightV3;
			base.transform.rotation = player.transform.rotation;
			return;
		}
		float bob = 0f;
		if (ps.cc != null && ps.cc.velocity.magnitude > 0.5f && bobAmount > 0f)
		{
			bobTimer += Time.deltaTime * (bobSpeed > 0f ? bobSpeed : 8f);
			bob = Mathf.Sin(bobTimer) * bobAmount;
		}
		currentBobOffset = bob;
		base.transform.position = basePos + new Vector3(0f, bob, 0f);
		base.transform.rotation = player.transform.rotation * Quaternion.Euler(0f, lookBehind, 0f);
	}
}
