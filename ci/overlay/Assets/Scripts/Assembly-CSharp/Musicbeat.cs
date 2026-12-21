using UnityEngine;
using UnityEngine.Events;

public class Musicbeat : MonoBehaviour
{
	public float BPM;

	private float beatHitTimer;

	public UnityEvent beatHit;

	private void Update()
	{
		if (beatHitTimer > 0f)
		{
			beatHitTimer -= Time.deltaTime;
			return;
		}
		if (beatHit != null)
		{
			beatHit.Invoke();
		}
		beatHitTimer = 60f / (BPM / 60f);
	}

	private void beat()
	{
		if (beatHit != null)
		{
			beatHit.Invoke();
		}
	}
}
