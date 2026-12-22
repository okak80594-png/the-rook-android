using UnityEngine;

[ExecuteInEditMode]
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
		if (transform == null)
		{
			return;
		}
		time += Time.deltaTime;
		if (time < waitTime)
		{
			return;
		}
		time = 0f;
		if (Camera.current != null)
		{
			float num = Vector3.Distance(transform.position, Camera.current.transform.position);
			if (num > 125f)
			{
				return;
			}
			waitTime = num / 400f;
		}
		if (amplitude != 0f)
		{
			float num2 = Mathf.Sin(Time.time * 3f) * amplitude + centerY;
			transform.localPosition = Vector3.up * num2;
		}
	}
}
