using UnityEngine;
using ControlFreak2;

public class CameraScript : MonoBehaviour
{
	public GameObject player;

	public PlayerScript ps;

	public Transform baldi;

	public float initVelocity;

	public float velocity;

	public float gravity;

	private int lookBehind;

	private float lookPitch;

	public Vector3 offset;

	public float jumpHeight;

	public Vector3 jumpHeightV3;

	public float ShakeAmount;

	public float TempShakeAmount;

	public float bobSpeed = 1.5f;

	private float bobAmount;

	private float tergBobAmount;

	private float timer;

	private void Start()
	{
		if (player != null)
		{
			offset = transform.position - player.transform.position;
		}
	}

	private void Update()
	{
		if (ps != null)
		{
			bool runHeld = ps._Input != null ? ps._Input.GetAction("Run") : (DaldiMobileInput.RunToggle || CF2Input.GetButton("Run"));
			float moveSpeed = (ps.stamina > 0f && runHeld) ? ps.runSpeed : ps.walkSpeed;
			timer += Time.deltaTime * moveSpeed * ps.SpeedMultiplier * 0.3f;
			bool moving = ps._Input != null && ps._Input.MoveInput.sqrMagnitude > 0.0001f;
			if (moving && Time.timeScale != 0f)
			{
				tergBobAmount = Mathf.Sin(timer) / bobSpeed;
			}
			else
			{
				tergBobAmount = 0f;
			}
			bobAmount += (tergBobAmount - bobAmount) * 0.1f;
		}
		if (TempShakeAmount > 0f)
		{
			TempShakeAmount -= Time.deltaTime;
		}
		else
		{
			TempShakeAmount = 0f;
		}
		if (ps != null && ps.jumpRope)
		{
			velocity -= gravity * Time.deltaTime;
			jumpHeight += velocity * Time.deltaTime;
			if (jumpHeight < 0f)
			{
				jumpHeight = 0f;
				velocity = initVelocity;
			}
			jumpHeightV3 = new Vector3(0f, jumpHeight, 0f);
		}
		if (ps != null && ps._Input != null)
		{
			lookBehind = ps._Input.GetAction("LookBehind") ? 180 : 0;
		}
		float lookY = DaldiMobileInput.ConsumeLookY();
		if (lookY != 0f && Time.timeScale != 0f)
		{
			lookPitch = Mathf.Clamp(lookPitch - lookY, -80f, 80f);
		}
	}

	private void LateUpdate()
	{
		if (player == null)
		{
			return;
		}
		float shakeTotal = ShakeAmount + TempShakeAmount;
		Vector3 shake = new Vector3(Random.Range(-shakeTotal, shakeTotal), Random.Range(-shakeTotal, shakeTotal), Random.Range(-shakeTotal, shakeTotal));
		if (ps != null && ps.jumpRope)
		{
			transform.position = player.transform.position + offset + jumpHeightV3 + shake;
			transform.rotation = player.transform.rotation * Quaternion.Euler(lookPitch, lookBehind, 0f);
			return;
		}
		Vector3 pos = player.transform.position + offset + shake;
		pos += transform.up * bobAmount;
		transform.position = pos;
		transform.rotation = player.transform.rotation * Quaternion.Euler(lookPitch, lookBehind, 0f);
	}
}
