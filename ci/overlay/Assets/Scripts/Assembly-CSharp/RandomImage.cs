using UnityEngine;
using UnityEngine.UI;

public class RandomImage : MonoBehaviour
{
	public Image image;

	public Sprite[] randomImages;

	private void OnEnable()
	{
		if (image != null && randomImages != null && randomImages.Length != 0)
		{
			image.sprite = randomImages[Random.Range(0, randomImages.Length)];
		}
	}
}
