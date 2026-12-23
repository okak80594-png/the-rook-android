using System.IO;
using UnityEngine;

public class RandomPosterApplier : MonoBehaviour
{
	// On Android StreamingAssets lives inside the APK jar, so the original
	// desktop random-poster feature cannot enumerate PNGs there. Never apply
	// arbitrary game textures to walls: that scrambled room textures.
	private void Start()
	{
		string postersFolderPath = Path.Combine(Application.streamingAssetsPath, "Posters");
		if (PlayerPrefs.GetInt("ExtraRandomPosters", 0) != 1)
		{
			return;
		}
		if (postersFolderPath.Contains("://") || !Directory.Exists(postersFolderPath))
		{
			return;
		}
	}
}
