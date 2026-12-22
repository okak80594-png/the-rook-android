using UnityEngine;

public class DrReflexSpriteScript : MonoBehaviour
{
	public Transform cam;

	public Transform body;

	private Animator animator;

	public float angle;

	private void Start()
	{
		animator = GetComponent<Animator>();
	}

	private void LateUpdate()
	{
		if (cam == null || body == null)
		{
			return;
		}
		Vector3 vector = cam.position - body.position;
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.0001f)
		{
			body.rotation = Quaternion.LookRotation(-vector, Vector3.up);
			angle = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
		}
	}
}
