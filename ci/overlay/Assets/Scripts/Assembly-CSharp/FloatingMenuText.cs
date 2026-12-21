using UnityEngine;

public class FloatingMenuText : MonoBehaviour
{
	public float floatStrength;

	public float speed = 1f;

	public bool yfloat = true;

	public bool xfloat;

	private Vector3 floatY;

	private Vector3 floatX;

	private float originalY;

	private float originalX;

	private void Start()
	{
		Vector3 p = transform.localPosition;
		originalY = p.y;
		if (xfloat)
		{
			originalX = transform.localPosition.x;
		}
	}

	private void Update()
	{
		Vector3 p = transform.localPosition;
		float x = xfloat ? originalX : p.x;
		float y = originalY;
		if (yfloat)
		{
			y = originalY + Mathf.Sin(Time.time * speed) * floatStrength;
		}
		if (xfloat)
		{
			x = originalX + Mathf.Sin(Time.time * speed * 0.5f) * (floatStrength * 2f);
		}
		transform.localPosition = new Vector3(x, y, p.z);
	}
}
