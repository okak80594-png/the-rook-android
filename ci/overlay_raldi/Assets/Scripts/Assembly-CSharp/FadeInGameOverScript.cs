using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FadeInGameOverScript : MonoBehaviour
{
	public GameObject root;

	private List<Image> images;

	private List<RawImage> rawImages;

	private List<TMP_Text> tmpTexts;

	private void Start()
	{
		images = new List<Image>();
		rawImages = new List<RawImage>();
		tmpTexts = new List<TMP_Text>();
		if (root != null)
		{
			images.AddRange(root.GetComponentsInChildren<Image>(true));
			rawImages.AddRange(root.GetComponentsInChildren<RawImage>(true));
			tmpTexts.AddRange(root.GetComponentsInChildren<TMP_Text>(true));
		}
		SetAlpha(0f);
		StartCoroutine(FadeInCoroutine(1f));
	}

	private void SetAlpha(float alpha)
	{
		if (images != null)
		{
			for (int i = 0; i < images.Count; i++)
			{
				if (images[i] != null)
				{
					Color color = images[i].color;
					color.a = alpha;
					images[i].color = color;
				}
			}
		}
		if (rawImages != null)
		{
			for (int j = 0; j < rawImages.Count; j++)
			{
				if (rawImages[j] != null)
				{
					Color color2 = rawImages[j].color;
					color2.a = alpha;
					rawImages[j].color = color2;
				}
			}
		}
		if (tmpTexts != null)
		{
			for (int k = 0; k < tmpTexts.Count; k++)
			{
				if (tmpTexts[k] != null)
				{
					Color color3 = tmpTexts[k].color;
					color3.a = alpha;
					tmpTexts[k].color = color3;
				}
			}
		}
	}

	private IEnumerator FadeInCoroutine(float duration)
	{
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			SetAlpha(Mathf.Clamp01(elapsed / duration));
			yield return null;
		}
		SetAlpha(1f);
	}
}
