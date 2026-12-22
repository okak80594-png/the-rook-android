using UnityEngine;

public class UIObjectShake : MonoBehaviour
{
	public float magnitude = 10f;

	private RectTransform rect;

	private Vector2 originalPos;

	private void Awake()
	{
		rect = GetComponent<RectTransform>();
		if (rect != null)
		{
			originalPos = rect.anchoredPosition;
		}
	}

	private void Update()
	{
		if (rect != null)
		{
			rect.anchoredPosition = originalPos + new Vector2(Random.Range(0f - magnitude, magnitude), Random.Range(0f - magnitude, magnitude));
		}
	}
}
