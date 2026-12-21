using System.Collections;
using UnityEngine;

public class randoevento : MonoBehaviour
{
	public float eventTimer;
	public float eventCooldown;
	public bool eventStarted;
	private int eventChance;
	public GameControllerScript gc;
	public GameObject[] funnt;
	public float[] funntTimes;

	private void Start()
	{
		if (funnt != null && funnt.Length > 0)
		{
			eventChance = Random.Range(0, funnt.Length);
		}
	}

	private void Update()
	{
		if (gc == null)
		{
			return;
		}
		if (gc.finaleMode)
		{
			if (!eventStarted)
			{
				StartCoroutine(StopEvent());
			}
			return;
		}
		if (eventCooldown > 0f)
		{
			eventCooldown -= Time.deltaTime;
		}
		else if (!eventStarted)
		{
			StartCoroutine(StartEvent());
		}
		if (eventTimer > 0f)
		{
			eventTimer -= Time.deltaTime;
		}
		else if (eventStarted)
		{
			StartCoroutine(StopEvent());
		}
	}

	public IEnumerator StartEvent()
	{
		if (funnt != null)
		{
			eventStarted = true;
			eventChance = Random.Range(0, funnt.Length);
			if (eventChance < funnt.Length && funnt[eventChance] != null)
			{
				funnt[eventChance].SetActive(true);
			}
			if (funntTimes != null && eventChance < funntTimes.Length)
			{
				eventTimer = funntTimes[eventChance];
			}
		}
		yield break;
	}

	public IEnumerator StopEvent()
	{
		if (funnt != null)
		{
			eventStarted = false;
			if (eventChance < funnt.Length && funnt[eventChance] != null)
			{
				funnt[eventChance].SetActive(false);
			}
			eventCooldown = Random.Range(5f, 15f);
		}
		yield break;
	}
}
