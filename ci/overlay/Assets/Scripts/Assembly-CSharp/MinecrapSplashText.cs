using System;
using System.IO;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class MinecrapSplashText : MonoBehaviour
{
	private bool corrupted;

	private TextMeshProUGUI text;

	private static readonly string[] FallbackSplashes = new string[]
	{
		"Also try Daldi's House!",
		"Now on mobile!",
		"100% organic!",
		"Watch out for the principal!",
		"Baldi is watching!"
	};

	private void Start()
	{
		text = GetComponent<TextMeshProUGUI>();
		if (text == null)
		{
			return;
		}
		string[] lines = null;
		try
		{
			string content = File.ReadAllText(Application.streamingAssetsPath + "/SplashText.txt");
			if (!string.IsNullOrEmpty(content))
			{
				lines = content.Split('\n');
			}
		}
		catch (Exception)
		{
			corrupted = true;
		}
		if (lines != null && lines.Length != 0)
		{
			text.text = lines[UnityEngine.Random.Range(0, lines.Length)].Trim();
		}
		else
		{
			text.text = FallbackSplashes[UnityEngine.Random.Range(0, FallbackSplashes.Length)];
		}
	}
}
