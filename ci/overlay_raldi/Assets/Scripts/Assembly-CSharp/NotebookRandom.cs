using UnityEngine;

public class NotebookRandom : MonoBehaviour
{
	private SpriteRenderer sprite;

	private void Awake()
	{
		sprite = GetComponentInChildren<SpriteRenderer>();
	}

	public void Refresh()
	{
		if (sprite != null)
		{
			sprite.color = new Color(Random.Range(0f, 1f), Random.Range(0f, 1f), Random.Range(0f, 1f), 1f);
		}
	}
}
