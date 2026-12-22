using UnityEngine;

public class QuarterDespawnScript : MonoBehaviour
{
	public float timeLeft = 30f;

	private SpriteRenderer sprite;

	private float j;

	private void Start()
	{
		sprite = GetComponentInChildren<SpriteRenderer>();
	}

	private void Update()
	{
		j = Mathf.Sin(timeLeft * 20f) / 10f;
		timeLeft -= Time.deltaTime;
		if (timeLeft < 10f && timeLeft > 0f)
		{
			if (sprite != null)
			{
				float a = (Mathf.Sin(j) <= j) ? 0f : 1f;
				sprite.color = new Color(1f, 1f, 1f, a);
			}
		}
		if (timeLeft <= 0f)
		{
			Destroy(base.gameObject);
		}
	}
}
