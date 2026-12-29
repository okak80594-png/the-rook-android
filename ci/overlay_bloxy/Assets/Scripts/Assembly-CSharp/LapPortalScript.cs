using System.Collections;
using UnityEngine;

public class LapPortalScript : MonoBehaviour
{
	public EntranceScript ES;
	public GameControllerScript GC;
	public bool IsOn;
	public AudioClip EnterPortal;
	public AudioClip ExitPortal;
	public SpriteRenderer LapPortalImage;
	public SpriteRenderer LapTextImage;
	public Transform center;
	private Collider Trigger;
	private AudioSource PortalAudio;
	private bool portalCooldown;
	public float cooldownTime = 2f;

	private void Start()
	{
		if (GC == null) GC = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		Trigger = GetComponent<Collider>();
		PortalAudio = GetComponent<AudioSource>();
		if (cooldownTime <= 0f) cooldownTime = 2f;
		ApplyVisual();
	}

	public void SetOn(bool on)
	{
		IsOn = on;
		ApplyVisual();
	}

	private void ApplyVisual()
	{
		if (Trigger == null) Trigger = GetComponent<Collider>();
		if (Trigger != null) Trigger.enabled = IsOn;
		if (LapPortalImage != null) LapPortalImage.enabled = IsOn;
		if (LapTextImage != null) LapTextImage.enabled = IsOn;
	}

	public void Update()
	{
		if (center != null && IsOn)
		{
			center.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
		}
	}

	public void OnTriggerEnter(Collider other)
	{
		if (!IsOn || portalCooldown || GC == null) return;
		if (other == null) return;
		bool isPlayer = other.CompareTag("Player") || other.GetComponent<PlayerScript>() != null;
		if (!isPlayer) return;
		if (GC.gamePaused || GC.learningActive || GC.gameOver) return;
		StartCoroutine(LapPortal());
	}

	private IEnumerator LapPortal()
	{
		portalCooldown = true;
		if (GC != null)
		{
			GC.LockMouse();
			GC.IncreaseLap(true, true);
		}
		yield return null;
		if (cooldownTime > 0f) yield return new WaitForSeconds(cooldownTime);
		portalCooldown = false;
	}

	private IEnumerator PortalCooldownTimer()
	{
		yield return new WaitForSeconds(cooldownTime);
		portalCooldown = false;
	}
}
