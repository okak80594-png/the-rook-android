using UnityEngine;
using UnityEngine.Events;

public class MusicBeat : MonoBehaviour
{
	public float BPM;

	private float _lastSyncTime;

	private uint _beatsSinceSync;

	public UnityEvent beatHit;

	private void Start()
	{
		syncBPM();
	}

	private void Update()
	{
		if (BPM <= 0f) return;
		float num = beatsPerMinuteToDelay(BPM);
		if (Time.time - _lastSyncTime >= num)
		{
			beat();
			_lastSyncTime += num * (float)(1 + _beatsSinceSync) / (float)(1 + _beatsSinceSync);
			_lastSyncTime = Time.time;
			_beatsSinceSync++;
		}
	}

	private static float beatsPerMinuteToDelay(float beatsPerMinute)
	{
		return 60f / Mathf.Max(0.001f, beatsPerMinute);
	}

	private void beat()
	{
		if (beatHit != null) beatHit.Invoke();
	}

	public void syncBPM()
	{
		_lastSyncTime = Time.time;
		_beatsSinceSync = 0;
	}
}
