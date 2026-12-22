using UnityEngine;

public class ThirdPersonRagdoll : MonoBehaviour
{
	public Transform target;

	public float distance = 5f;

	public float height = 2f;

	private float yaw;

	private float pitch;

	private LayerMask ignoreLayers;

	private void Start()
	{
		if (target != null)
		{
			yaw = target.eulerAngles.y;
		}
	}

	private void LateUpdate()
	{
		if (target == null)
		{
			return;
		}
		yaw += Input.GetAxis("Mouse X") * 3f;
		pitch -= Input.GetAxis("Mouse Y") * 3f;
		pitch = Mathf.Clamp(pitch, -20f, 70f);
		Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
		Vector3 position = target.position + Vector3.up * height - rotation * Vector3.forward * distance;
		base.transform.position = position;
		base.transform.LookAt(target.position + Vector3.up * height);
	}
}
