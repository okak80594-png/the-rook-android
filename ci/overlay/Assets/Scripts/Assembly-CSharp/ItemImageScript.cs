using UnityEngine;
using UnityEngine.UI;

public class ItemImageScript : MonoBehaviour
{
	public RawImage sprite;

	[SerializeField]
	private Texture noItemSprite;

	[SerializeField]
	private Texture blankSprite;

	public GameControllerScript gs;

	private void Update()
	{
		if (gs != null && gs.itemSlot != null)
		{
			RawImage rawImage = gs.itemSlot[gs.itemSelected];
			Texture texture = rawImage != null ? rawImage.texture : null;
			if (sprite != null)
			{
				sprite.texture = texture != blankSprite ? texture : noItemSprite;
			}
		}
		else if (sprite != null)
		{
			sprite.texture = noItemSprite;
		}
	}
}
