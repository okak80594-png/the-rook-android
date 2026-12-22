using UnityEngine;

[ExecuteInEditMode]
public class PickupAnimation2D : MonoBehaviour
{
	[SerializeField]
	private float amplitude = 0.5f;

	[SerializeField]
	private float centerY = 1f;

	private new Transform transform;

	private void Start()
	{
		transform = base.transform;
	}

	private void Update()
	{
		if (transform != null)
		{
			Vector2 localPosition = transform.localPosition;
			localPosition.y = Mathf.Sin(Time.time * 3f) * amplitude + centerY;
			transform.localPosition = localPosition;
		}
	}
}
