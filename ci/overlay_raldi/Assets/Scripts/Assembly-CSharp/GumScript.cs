using UnityEngine;

public class GumScript : MonoBehaviour
{
	public float speed;

	public float lifeSpan;

	private Rigidbody rb;

	public float failSave;

	public bool crashed;

	private AudioSource audioDevice;

	public AudioSource whooshAudioDevice;

	public AudioClip aud_Spit;

	public AudioClip aud_Splat;

	public bool usedByPlayer;

	private SubtitleManager sm;

	private Collider hitBox;

	public bool inBsoda;

	private Vector3 otherVelocity;

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		hitBox = GetComponent<Collider>();
		if (usedByPlayer && audioDevice != null && aud_Spit != null) audioDevice.PlayOneShot(aud_Spit);
		if (whooshAudioDevice != null && whooshAudioDevice.clip != null) whooshAudioDevice.Play();
	}

	private void Update()
	{
		if (crashed) return;
		lifeSpan -= Time.deltaTime;
		if (lifeSpan <= 0f)
		{
			crashed = true;
			Destroy(base.gameObject);
		}
		if (inBsoda)
		{
			failSave -= Time.deltaTime;
			if (failSave <= 0f)
			{
				inBsoda = false;
				if (rb != null) rb.velocity = otherVelocity;
			}
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || crashed) return;
		if (other.CompareTag("Player") || other.CompareTag("NPC"))
		{
			crashed = true;
			if (audioDevice != null && aud_Splat != null) audioDevice.PlayOneShot(aud_Splat);
			if (sm != null && aud_Splat != null) sm.Add3DSubtitle("*Splat!*", aud_Splat.length, Color.white, base.transform, audioDevice);
			if (other.CompareTag("Player"))
			{
				PlayerScript component = other.GetComponent<PlayerScript>();
				if (component != null) component.ResetGum();
			}
			Destroy(base.gameObject);
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null || !other.CompareTag("Bsoda")) return;
		inBsoda = true;
		failSave = 0.5f;
		BsodaSparyScript component = other.GetComponent<BsodaSparyScript>();
		if (component != null && rb != null)
		{
			otherVelocity = rb.velocity;
			rb.velocity = other.transform.forward * 5f;
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other != null && other.CompareTag("Bsoda"))
		{
			inBsoda = false;
			if (rb != null) rb.velocity = otherVelocity;
			failSave = 0f;
		}
	}
}
