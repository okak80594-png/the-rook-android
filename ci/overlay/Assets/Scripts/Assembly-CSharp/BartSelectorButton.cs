using UnityEngine;
using UnityEngine.UI;

public class BartSelectorButton : MonoBehaviour
{
	public Image bartImage;

	public Sprite bartSprite;

	public BartClickerScript bcs;

	public Button button;

	private void Start()
	{
		if (bartImage != null)
		{
			bartImage.sprite = bartSprite;
		}
		if (button != null)
		{
			button.onClick.AddListener(delegate
			{
				if (bcs != null)
				{
					if (bcs.bartImage != null)
					{
						bcs.bartImage.sprite = bartSprite;
					}
					if (bcs.BartClickerMenu != null)
					{
						bcs.BartClickerMenu.SetActive(true);
					}
					if (bcs.BartSelectorMenu != null)
					{
						bcs.BartSelectorMenu.SetActive(false);
					}
				}
			});
		}
	}
}
