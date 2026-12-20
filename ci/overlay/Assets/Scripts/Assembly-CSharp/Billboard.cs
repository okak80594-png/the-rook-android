using UnityEngine;

public class Billboard : MonoBehaviour
{
	private Transform sprite;

	private Vector3 startPos;

	private Vector3 startSize;

	public bool TransformShake = true;

	public bool RotationShake = true;

	public bool ScaleShake = true;

	public float ShakeAmount = 1.25f;

	public float RotationShakeAmount = 1f;

	private void Awake()
	{
		sprite = base.transform;
		if (sprite != null)
		{
			startPos = sprite.localPosition;
			startSize = sprite.localScale;
		}
	}

	private void Update()
	{
		if (Time.timeScale == 0f)
		{
			return;
		}
		if (RotationShake && sprite != null)
		{
			Vector3 euler = new Vector3(Random.Range(-180f, 180f) * RotationShakeAmount * 0.017453292f, Random.Range(-180f, 180f) * RotationShakeAmount * 0.017453292f, Random.Range(-180f, 180f) * RotationShakeAmount * 0.017453292f);
			sprite.localRotation = Quaternion.Euler(euler);
		}
		float shakeX = Random.Range(0f - ShakeAmount, ShakeAmount);
		float shakeY = Random.Range(0f - ShakeAmount, ShakeAmount);
		float shakeZ = Random.Range(0f - ShakeAmount, ShakeAmount);
		if (TransformShake && sprite != null)
		{
			sprite.localPosition = startPos + new Vector3(shakeX, shakeY, shakeZ);
		}
		if (ScaleShake)
		{
			base.transform.localScale = startSize + new Vector3(shakeX, shakeY, shakeZ);
		}
	}
}
