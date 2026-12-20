using UnityEngine;

public class RotatingMenuText : MonoBehaviour
{
	public float tiltAngle = 30f;

	public float tiltSpeed = 20f;

	private float currentTiltAngle;

	private void Update()
	{
		currentTiltAngle = Mathf.Sin(Time.time * tiltSpeed) * tiltAngle;
		Vector3 euler = transform.localEulerAngles;
		euler.z = currentTiltAngle;
		transform.localRotation = Quaternion.Euler(euler.x, euler.y, euler.z);
	}
}
