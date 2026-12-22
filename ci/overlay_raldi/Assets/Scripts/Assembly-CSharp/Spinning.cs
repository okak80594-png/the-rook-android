using UnityEngine;

[ExecuteInEditMode]
public class Spinning : MonoBehaviour
{
	private Transform itemTransform;

	public float speed = 1f;

	private void Start()
	{
		itemTransform = GetComponent<Transform>();
	}

	private void Update()
	{
		if (itemTransform != null)
		{
			itemTransform.Rotate(0f, Time.deltaTime * speed * 360f, 0f);
		}
	}
}
