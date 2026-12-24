using TMPro;
using UnityEngine;

// Android-safe replacement: never dereference a missing OpenFile singleton.
public class LoadedAudio : MonoBehaviour
{
	public TextMeshProUGUI AudioText;

	public TextMeshProUGUI ImageText;

	private void Update()
	{
		OpenFile lm = OpenFile.LapMaker;
		bool audio = lm != null && lm.AudioLoaded;
		bool image = lm != null && lm.ImageLoaded;
		if (AudioText != null) AudioText.text = audio.ToString();
		if (ImageText != null) ImageText.text = image.ToString();
	}
}
