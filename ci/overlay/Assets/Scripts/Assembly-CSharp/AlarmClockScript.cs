using UnityEngine;

public class AlarmClockScript : MonoBehaviour
{
	public float timeLeft;

	private float lifeSpan;

	private bool rang;

	public BaldiScript baldi;

	public AudioClip ring;

	public AudioSource audioDevice;

	private void Start()
	{
		timeLeft = 30f;
		lifeSpan = 35f;
	}

	private void Update()
	{
		if (timeLeft >= 0f)
		{
			timeLeft -= Time.deltaTime;
		}
		else if (!rang)
		{
			Alarm();
		}
		if (lifeSpan < 0f)
		{
			Destroy(gameObject);
		}
		else
		{
			lifeSpan -= Time.deltaTime;
		}
	}

	private void Alarm()
	{
		rang = true;
		if (baldi != null && baldi.isActiveAndEnabled)
		{
			baldi.Hear(transform.position, 1000f);
		}
		if (audioDevice != null)
		{
			audioDevice.clip = ring;
			audioDevice.loop = false;
			audioDevice.Play();
		}
	}
}
