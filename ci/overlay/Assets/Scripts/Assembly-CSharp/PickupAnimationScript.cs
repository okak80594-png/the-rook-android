using UnityEngine;

public class PickupAnimationScript : MonoBehaviour
{
	private const float UpdateFrequency = 400f;

	private float time;

	private float waitTime;

	[SerializeField]
	private float amplitude = 0.5f;

	[SerializeField]
	private float centerY = 1f;

	private new Transform transform;

	private void Start()
	{
		transform = base.transform;
	}

	private void OnWillRenderObject()
	{
		Camera cam = Camera.current;
		float oldTime = time;
		time += Time.deltaTime;
		if (oldTime + Time.deltaTime < waitTime)
		{
			return;
		}
		time = 0f;
		if (transform == null || cam == null || cam.transform == null)
		{
			return;
		}
		float distance = Vector3.Distance(transform.position, cam.transform.position);
		if (distance > 125f)
		{
			return;
		}
		waitTime = distance / 400f;
		float y = Mathf.Sin(Time.time * 2f) * amplitude + centerY;
		transform.localPosition = Vector3.up * y;
	}
}
