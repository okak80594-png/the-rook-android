using UnityEngine;
using ControlFreak2;

public class BasicCamera : MonoBehaviour
{
	public BasicPlayer ps;

	public float Sens;

	public float TiltAmount;

	public float ShakeAmount;

	public float tempShakeAmount;

	private float timer;

	private float x;

	private float curTilt;

	private void Update()
	{
		if (tempShakeAmount > 0f)
		{
			tempShakeAmount = Mathf.Max(0f, tempShakeAmount - Time.deltaTime);
		}
		else
		{
			tempShakeAmount = 0f;
		}
		x -= CF2Input.GetAxis("Mouse Y") * 0.35f * Sens * Time.timeScale;
		x = Mathf.Clamp(x, -90f, 90f);
		float targetTilt = CF2Input.GetAxis("Strafe") * TiltAmount;
		curTilt = Mathf.Lerp(curTilt, targetTilt, 0.25f);
		transform.localRotation = Quaternion.Euler(x, 0f, curTilt);
		float sx = Random.Range(-ShakeAmount, tempShakeAmount);
		float sy = Random.Range(-ShakeAmount, tempShakeAmount);
		float sz = Random.Range(-ShakeAmount, tempShakeAmount);
		float sx2 = Random.Range(-ShakeAmount, tempShakeAmount);
		float sy2 = Random.Range(-ShakeAmount, tempShakeAmount);
		float sz2 = Random.Range(-ShakeAmount, tempShakeAmount);
		transform.localPosition = new Vector3(sx + sx2, sy + sy2, sz + sz2 + 0.375f);
	}
}
