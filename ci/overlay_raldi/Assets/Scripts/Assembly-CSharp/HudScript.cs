using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HudScript : MonoBehaviour
{
	public List<RawImage> rawImages;

	public List<Image> images;

	private bool isDarkened;

	private Color32 currentDarkColor;

	public void DarkenHud()
	{
		if (isDarkened) return;
		isDarkened = true;
		StopAllCoroutines();
		StartCoroutine(HudDarkness(true));
	}

	public void UnDarkenHud()
	{
		if (!isDarkened) return;
		isDarkened = false;
		StopAllCoroutines();
		StartCoroutine(HudDarkness(false));
	}

	public void AddRawImage(RawImage newRawImage)
	{
		if (rawImages == null) rawImages = new List<RawImage>();
		if (newRawImage != null && !rawImages.Contains(newRawImage)) rawImages.Add(newRawImage);
	}

	public void AddImage(Image newImage)
	{
		if (images == null) images = new List<Image>();
		if (newImage != null && !images.Contains(newImage)) images.Add(newImage);
	}

	public void RemoveRawImage(RawImage rawImageToRemove)
	{
		if (rawImages != null) rawImages.Remove(rawImageToRemove);
	}

	public void RemoveImage(Image imageToRemove)
	{
		if (images != null) images.Remove(imageToRemove);
	}

	private IEnumerator HudDarkness(bool darken)
	{
		Color target = darken ? Color.black : Color.white;
		float t = 0f;
		while (t < 1f)
		{
			t += Time.unscaledDeltaTime * 5f;
			SetLight(Color.Lerp(darken ? Color.white : Color.black, target, t));
			yield return null;
		}
		SetLight(target);
	}

	private void SetLight(Color newColor)
	{
		currentDarkColor = newColor;
		if (rawImages != null)
		{
			for (int i = 0; i < rawImages.Count; i++)
				if (rawImages[i] != null) rawImages[i].color = newColor;
		}
		if (images != null)
		{
			for (int j = 0; j < images.Count; j++)
				if (images[j] != null) images[j].color = newColor;
		}
	}
}
