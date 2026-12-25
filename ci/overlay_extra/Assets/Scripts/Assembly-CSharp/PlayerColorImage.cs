using UnityEngine;
using UnityEngine.UI;

// Optimized replacement: caches PlayerStats and the Image component, and only
// writes the color when the saved RGB values actually change.
public class PlayerColorImage : MonoBehaviour
{
	private Image image;
	private PlayerStats stats;
	private float lastR = -999f;
	private float lastG = -999f;
	private float lastB = -999f;

	private void Start()
	{
		image = GetComponent<Image>();
		stats = CrackHouseFastFind.CachedPlayerStats();
		if (stats != null) stats.TryLoad();
	}

	private void Update()
	{
		if (image == null) image = GetComponent<Image>();
		if (image == null) return;
		if (stats == null)
		{
			stats = CrackHouseFastFind.CachedPlayerStats();
			if (stats != null) stats.TryLoad();
		}
		if (stats == null || stats.data == null) return;
		float r = stats.data.playercolor_r;
		float g = stats.data.playercolor_g;
		float b = stats.data.playercolor_b;
		if (r != lastR || g != lastG || b != lastB)
		{
			lastR = r;
			lastG = g;
			lastB = b;
			image.color = new Color(r / 255f, g / 255f, b / 255f);
		}
	}
}
