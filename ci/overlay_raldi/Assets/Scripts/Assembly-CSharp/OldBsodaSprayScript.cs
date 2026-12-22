using UnityEngine;

public class OldBsodaSprayScript : MonoBehaviour
{
	private SpriteRenderer sprite;

	private Sprite newSprite;

	public Sprite oldSprite;

	private void Start()
	{
		sprite = GetComponent<SpriteRenderer>();
		if (sprite != null)
		{
			newSprite = sprite.sprite;
			if (PlayerPrefs.GetInt("OldBsodaSprite", 0) == 1 && sprite.sprite != oldSprite)
			{
				sprite.sprite = oldSprite;
				base.transform.rotation = Quaternion.identity;
			}
		}
	}
}
