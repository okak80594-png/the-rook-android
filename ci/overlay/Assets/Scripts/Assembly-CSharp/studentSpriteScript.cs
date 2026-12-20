using UnityEngine;

public class studentSpriteScript : MonoBehaviour
{
	public bool show;

	public float debug;

	public int angle;

	public float angleF;

	private SpriteRenderer sprite;

	public PlayerScript player;

	public Transform cam;

	public Transform body;

	public Sprite[] idle = new Sprite[8];

	public Sprite[] run1 = new Sprite[8];

	public Sprite[] run2 = new Sprite[8];

	private float walkTimerThing = 4f;

	private void Start()
	{
		sprite = GetComponent<SpriteRenderer>();
		cam = Camera.main.transform;
	}

	private void Update()
	{
		if (sprite == null)
		{
			return;
		}
		if (!show)
		{
			sprite.enabled = false;
			return;
		}
		sprite.enabled = true;
		angleF = Mathf.Atan2(cam.position.z - body.position.z, cam.position.x - body.position.x) * 57.29578f;
		if (angleF < 0f)
		{
			angleF += 360f;
		}
		debug = body.eulerAngles.y;
		angleF += body.eulerAngles.y;
		angle = Mathf.RoundToInt(angleF / 45f);
		while (angle < 0)
		{
			angle += 8;
		}
		while (angle >= 8)
		{
			angle -= 8;
		}
		if (!(player.cc.velocity.magnitude > 0f))
		{
			sprite.sprite = idle[angle];
			return;
		}
		float num;
		if (player._Input.GetAction("Run") && player.stamina > 0f)
		{
			num = player.runSpeed;
		}
		else
		{
			num = player.walkSpeed;
		}
		walkTimerThing -= num * 0.25f * Time.deltaTime;
		if (walkTimerThing <= 0f)
		{
			walkTimerThing = 4f;
		}
		if (walkTimerThing > 0f && walkTimerThing < 1f)
		{
			sprite.sprite = run2[angle];
		}
		else if (walkTimerThing >= 1f && walkTimerThing < 2f)
		{
			sprite.sprite = idle[angle];
		}
		else if (walkTimerThing >= 2f && walkTimerThing < 3f)
		{
			sprite.sprite = run1[angle];
		}
		else if (walkTimerThing >= 3f && walkTimerThing < 4f)
		{
			sprite.sprite = idle[angle];
		}
	}
}
