using UnityEngine;

public class AlarmClockScript : MonoBehaviour
{
	public GameControllerScript gc;

	public float timeLeft;

	private float lifeSpan;

	private bool rang;

	public AudioClip ring;

	public AudioSource audioDevice;

	private SpriteRenderer sprite;

	public Sprite _15;

	public Sprite _30;

	public Sprite _45;

	public Sprite _60;

	public AudioClip aud_Wind;

	private Transform player;

	public float floorLevel;

	private SubtitleManager sm;

	private HudGaugeManager sg;

	public Sprite clockSprite;

	private HudGauge gauge;

	private void Start()
	{
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (gc != null) player = gc.playerTransform;
		audioDevice = GetComponent<AudioSource>();
		sprite = GetComponent<SpriteRenderer>();
		sm = FindObjectOfType<SubtitleManager>();
		sg = FindObjectOfType<HudGaugeManager>();
		if (timeLeft <= 0f) timeLeft = 30f;
		lifeSpan = timeLeft + 5f;
		if (sg != null && clockSprite != null) gauge = sg.ActivateNewGauge(clockSprite, timeLeft);
		UpdateSprite();
		Wind();
	}

	private void Update()
	{
		if (!rang)
		{
			timeLeft -= Time.deltaTime;
			if (gauge != null) gauge.SetValue(timeLeft + Time.deltaTime, Mathf.Max(0f, timeLeft));
			UpdateSprite();
			if (timeLeft <= 0f) Alarm();
		}
		lifeSpan -= Time.deltaTime;
		if (lifeSpan <= 0f) Destroy(base.gameObject);
	}

	private void Alarm()
	{
		rang = true;
		if (audioDevice != null && ring != null)
		{
			audioDevice.clip = ring;
			audioDevice.loop = false;
			audioDevice.Play();
		}
		if (sm != null && ring != null) sm.Add3DSubtitle("*RING RING RING!*", ring.length, Color.white, base.transform, audioDevice);
		if (gc != null) gc.Hear(base.transform.position, 5f);
		if (gauge != null) gauge.Deactivate();
	}

	private void Wind()
	{
		if (audioDevice != null && aud_Wind != null) audioDevice.PlayOneShot(aud_Wind);
	}

	private void UpdateSprite()
	{
		if (sprite == null) return;
		if (timeLeft <= 15f && _15 != null) sprite.sprite = _15;
		else if (timeLeft <= 30f && _30 != null) sprite.sprite = _30;
		else if (timeLeft <= 45f && _45 != null) sprite.sprite = _45;
		else if (_60 != null) sprite.sprite = _60;
	}
}
