using UnityEngine;
using UnityEngine.UI;

public class HudElementScript : MonoBehaviour
{
	private HudScript hud;

	private void Awake()
	{
		hud = FindObjectOfType<HudScript>();
		if (hud == null)
		{
			return;
		}
		RawImage component = GetComponent<RawImage>();
		if (component != null)
		{
			hud.AddRawImage(component);
		}
		Image component2 = GetComponent<Image>();
		if (component2 != null)
		{
			hud.AddImage(component2);
		}
	}

	private void OnDestroy()
	{
		if (hud == null)
		{
			return;
		}
		RawImage component = GetComponent<RawImage>();
		if (component != null)
		{
			hud.RemoveRawImage(component);
		}
		Image component2 = GetComponent<Image>();
		if (component2 != null)
		{
			hud.RemoveImage(component2);
		}
	}
}
