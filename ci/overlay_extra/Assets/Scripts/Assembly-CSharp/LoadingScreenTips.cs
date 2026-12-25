using TMPro;
using UnityEngine;

// Android port: StreamingAssets lives inside the APK jar, so
// File.ReadAllText(Application.streamingAssetsPath + "/LoadingTips.txt")
// always threw DirectoryNotFoundException and aborted the loading screen
// setup. Read the tips from Resources instead (copied during prepare).
[RequireComponent(typeof(TextMeshProUGUI))]
public class LoadingScreenTips : MonoBehaviour
{
	private static readonly string[] FallbackTips = new string[]
	{
		"Tip: keep an eye on your stamina!",
		"Tip: use the map button to find notebooks.",
		"Tip: don't let Baldi hear the doors.",
		"Tip: you can hide in lockers when chased."
	};

	private void Start()
	{
		TextMeshProUGUI label = GetComponent<TextMeshProUGUI>();
		if (label == null) return;
		TextAsset tips = null;
		try
		{
			tips = Resources.Load<TextAsset>("LoadingTips");
		}
		catch (System.Exception)
		{
		}
		if (tips != null && !string.IsNullOrEmpty(tips.text))
		{
			string[] lines = tips.text.Split('\n');
			if (lines.Length > 0)
			{
				string pick = lines[Random.Range(0, lines.Length)].Trim();
				if (pick.Length > 0)
				{
					label.text = pick;
					return;
				}
			}
		}
		label.text = FallbackTips[Random.Range(0, FallbackTips.Length)];
	}
}
