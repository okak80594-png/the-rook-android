using UnityEngine;

public class BalloonScript : MonoBehaviour
{
	private SpriteRenderer sprite;

	public Sprite[] balónSprites;

	private void Start()
	{
		sprite = GetComponent<SpriteRenderer>();
		if (sprite != null && balónSprites != null && balónSprites.Length > 0)
		{
			sprite.sprite = balónSprites[Random.Range(0, balónSprites.Length)];
		}
	}
}
