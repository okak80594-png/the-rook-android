using UnityEngine;
using UnityEngine.UI;

public class ToggleIconSwap : MonoBehaviour
{
	public Toggle toggle;

	public Image icon;

	public Sprite checkSprite;

	public Sprite xSprite;

	private bool lastState;

	private void Start()
	{
		if (toggle != null)
		{
			lastState = toggle.isOn;
			if (icon != null)
			{
				icon.sprite = toggle.isOn ? checkSprite : xSprite;
			}
		}
	}

	private void Update()
	{
		if (toggle != null && toggle.isOn != lastState)
		{
			lastState = toggle.isOn;
			if (icon != null)
			{
				icon.sprite = toggle.isOn ? checkSprite : xSprite;
			}
		}
	}

	private void UpdateIcon()
	{
		if (icon != null && toggle != null)
		{
			icon.sprite = toggle.isOn ? checkSprite : xSprite;
		}
	}
}
