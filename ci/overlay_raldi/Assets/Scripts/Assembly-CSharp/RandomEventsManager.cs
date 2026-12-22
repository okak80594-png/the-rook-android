using System.Collections;
using UnityEngine;

public class RandomEventsManager : MonoBehaviour
{
	public float eventTimer;

	public BaldiScript baldi;

	public bool triggerEvent;

	public BaldiTVScript btv;

	private AudioSource audioDevice;

	public AudioClip evt_Ruler;

	public AudioClip evt_Fog;

	public AudioClip mus_Fog;

	public bool eventStarted;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		eventTimer = Random.Range(30f, 60f);
	}

	private void Update()
	{
		if (!eventStarted)
		{
			eventTimer -= Time.deltaTime;
			if (eventTimer <= 0f || triggerEvent)
			{
				triggerEvent = false;
				TriggerRandomEvent();
			}
		}
	}

	private void TriggerRandomEvent()
	{
		if (eventStarted) return;
		eventStarted = true;
		int num = Random.Range(0, 2);
		if (num == 0) StartCoroutine(BreakRulerCoroutine());
		else StartCoroutine(AddFogCoroutine());
	}

	private void BreakRuler()
	{
		if (baldi != null) baldi.BreakRuler();
	}

	private IEnumerator BreakRulerCoroutine()
	{
		if (audioDevice != null && evt_Ruler != null) audioDevice.PlayOneShot(evt_Ruler);
		BreakRuler();
		yield return new WaitForSeconds(2f);
		eventStarted = false;
		eventTimer = Random.Range(45f, 90f);
	}

	private void AddFog()
	{
		RenderSettings.fog = true;
		RenderSettings.fogDensity = 0.05f;
	}

	private IEnumerator AddFogCoroutine()
	{
		if (audioDevice != null && evt_Fog != null) audioDevice.PlayOneShot(evt_Fog);
		AddFog();
		float t = 0f;
		while (t < 20f)
		{
			t += Time.deltaTime;
			if (t > 15f) RenderSettings.fogDensity = Mathf.Lerp(0.05f, 0f, (t - 15f) / 5f);
			yield return null;
		}
		RenderSettings.fog = false;
		eventStarted = false;
		eventTimer = Random.Range(45f, 90f);
	}
}
