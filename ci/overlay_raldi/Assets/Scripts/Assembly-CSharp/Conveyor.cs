using UnityEngine;

public class Conveyor : MonoBehaviour
{
	public float speed;

	public float visualSpeedScalar;

	private Vector3 direction;

	private float currentScroll;

	private void Update()
	{
		currentScroll += Time.deltaTime * speed * visualSpeedScalar;
		Renderer component = GetComponent<Renderer>();
		if (component != null && component.material != null)
		{
			component.material.mainTextureOffset = new Vector2(0f, currentScroll);
		}
	}
}
