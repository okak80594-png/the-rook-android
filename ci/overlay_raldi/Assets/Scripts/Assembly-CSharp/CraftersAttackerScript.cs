using UnityEngine;

public class CraftersAttackerScript : MonoBehaviour
{
	[SerializeField]
	private float speed;

	[SerializeField]
	private float accel;

	private float echoDistance;

	private Vector3 currentAngle;

	private float time;

	[SerializeField]
	private float attackTime;

	[SerializeField]
	private Transform[] echo;

	[SerializeField]
	private float echoIncrease;

	[SerializeField]
	private Sprite craftersSprite;

	[SerializeField]
	private float spinDistance;

	private HudGauge gaugeInstance;

	public Transform playerTransform;

	public GameObject crafters;

	public CraftersScript craftersScript;

	private float attackTimer;

	private void Start()
	{
		attackTimer = attackTime;
		if (crafters == null) crafters = base.gameObject;
		if (craftersScript == null) craftersScript = crafters.GetComponent<CraftersScript>();
	}

	private void Update()
	{
		if (playerTransform == null) return;
		attackTimer -= Time.deltaTime;
		time += Time.deltaTime;
		echoDistance += echoIncrease * Time.deltaTime;
		currentAngle = new Vector3(0f, time * speed, 0f);
		UpdateTeleportAnimation(playerTransform, currentAngle, echoDistance);
		if (attackTimer <= 0f)
		{
			attackTimer = attackTime;
			if (craftersScript != null) craftersScript.TargetPlayer();
		}
	}

	private void UpdateTeleportAnimation(Transform player, Vector3 currentAngle, float echoDistance)
	{
		if (echo == null) return;
		for (int i = 0; i < echo.Length; i++)
		{
			if (echo[i] == null) continue;
			float angle = currentAngle.y + i * 60f;
			Vector3 position = player.position + new Vector3(Mathf.Cos(angle * 0.0174533f), 0f, Mathf.Sin(angle * 0.0174533f)) * (spinDistance + echoDistance);
			echo[i].position = Vector3.Lerp(echo[i].position, position, Time.deltaTime * 10f);
			echo[i].LookAt(player);
		}
	}
}
