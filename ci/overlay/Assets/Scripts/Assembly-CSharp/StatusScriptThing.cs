using System;
using TMPro;
using UnityEngine;

public class StatusScriptThing : MonoBehaviour
{
	public TMP_Text Name;

	public TMP_Text Timer;

	public string Status;

	public float time;

	private void Start()
	{
		if (Name != null)
		{
			Name.text = Status;
		}
	}

	private void Update()
	{
		if (time <= 0f)
		{
			Destroy(gameObject);
			return;
		}
		time -= Time.deltaTime;
		UpdateTimer();
	}

	private void UpdateTimer()
	{
		if (Timer != null)
		{
			Timer.text = string.Format("{0:D2}:{1:D2}", TimeSpan.FromSeconds(time).Minutes, TimeSpan.FromSeconds(time).Seconds);
		}
	}
}
