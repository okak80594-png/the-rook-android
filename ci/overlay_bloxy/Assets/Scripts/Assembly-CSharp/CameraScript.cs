using UnityEngine;

public class CameraScript : MonoBehaviour
{
	public GameObject player;
	public PlayerScript ps;
	public Transform baldi;
	public float initVelocity = 5f;
	public float velocity;
	public float gravity = 10f;
	public float jumpHeight;
	public Vector3 jumpHeightV3;
	private bool isJumping;
	private bool wantToJump;
	public int bpm = 225;
	public bool bpmtypecrap;
	private bool bpmJustEnabled;
	private float timerbpm;
	private int beats;
	private int lookBehind;
	public Vector3 offset;
	public float ShakeAmount;
	public float TempShakeAmount;
	public float bobSpeed = 1.5f;
	private float bobAmount;
	private float tergBobAmount;
	private float timer;
	private float pitch;
	private float lookBehindAngle;
	private Vector3 baseLocalPos;
	private bool baseCaptured;

	public static CameraScript Instance { get; private set; }

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		Instance = this;
		if (ps == null && player != null) ps = player.GetComponent<PlayerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && ps != null) player = ps.gameObject;
		baseLocalPos = transform.localPosition;
		baseCaptured = true;
		pitch = 0f;
	}

	public void SetPitch(float value)
	{
		pitch = value;
	}

	public void AddShake(float amount)
	{
		TempShakeAmount = Mathf.Max(TempShakeAmount, amount);
	}

	private void Beat()
	{
	}

	private void LateUpdate()
	{
		if (ps == null) return;
		if (!baseCaptured)
		{
			baseLocalPos = transform.localPosition;
			baseCaptured = true;
		}
		float targetYaw = 0f;
		BloxyInputManager bim = BloxyInputManager.Instance;
		if (bim != null && bim.GetAction("LookBehind")) targetYaw = 180f;
		lookBehindAngle = Mathf.MoveTowardsAngle(lookBehindAngle, targetYaw, 1080f * Time.unscaledDeltaTime);
		transform.localRotation = Quaternion.Euler(pitch, lookBehindAngle, 0f);

		float speed = 0f;
		if (ps.cc != null)
		{
			Vector3 v = ps.cc.velocity;
			speed = new Vector2(v.x, v.z).magnitude;
		}
		if (speed > 0.5f && Time.timeScale > 0f)
		{
			timer += Time.deltaTime * bobSpeed * Mathf.Clamp(speed / 10f, 0.6f, 2f);
			bobAmount = Mathf.Lerp(bobAmount, Mathf.Sin(timer * 7f) * 0.025f, Time.deltaTime * 12f);
		}
		else
		{
			bobAmount = Mathf.Lerp(bobAmount, 0f, Time.deltaTime * 10f);
		}

		if (TempShakeAmount > 0f)
		{
			TempShakeAmount = Mathf.MoveTowards(TempShakeAmount, 0f, Time.deltaTime * 3f);
		}
		if (ShakeAmount > 0f)
		{
			ShakeAmount = Mathf.MoveTowards(ShakeAmount, 0f, Time.deltaTime * 2f);
		}
		float shake = TempShakeAmount + ShakeAmount;
		Vector3 jitter = Vector3.zero;
		if (shake > 0.0001f)
		{
			jitter = new Vector3(Mathf.PerlinNoise(Time.unscaledTime * 35f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.unscaledTime * 35f) - 0.5f, 0f) * shake;
		}
		transform.localPosition = baseLocalPos + offset + new Vector3(0f, bobAmount, 0f) + jitter;
	}
}
