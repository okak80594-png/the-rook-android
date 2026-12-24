using TMPro;
using UnityEngine;

// Android-safe replacement: never dereference a missing OpenFile singleton.
public class LoadedAudio : MonoBehaviour
{
	public TextMeshProUGUI AudioText;

	public TextMeshProUGUI ImageText;

	private bool lastAudio;
	private bool lastImage;
	private bool textInit;

	private void Update()
	{
		OpenFile lm = OpenFile.LapMaker;
		bool audio = lm != null && lm.AudioLoaded;
		bool image = lm != null && lm.ImageLoaded;
		if (!textInit || audio != lastAudio)
		{
			lastAudio = audio;
			if (AudioText != null) AudioText.text = audio ? "True" : "False";
		}
		if (!textInit || image != lastImage)
		{
			lastImage = image;
			if (ImageText != null) ImageText.text = image ? "True" : "False";
		}
		textInit = true;
	}
}
