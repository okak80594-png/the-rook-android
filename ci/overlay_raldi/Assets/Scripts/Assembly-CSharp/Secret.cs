using System;
using System.Collections.Generic;
using UnityEngine;

public class Secret : MonoBehaviour
{
	public string word;

	public string[] codes;

	private Dictionary<string, Action> codeActions;

	public GameObject playButton;

	public GameObject mazePlayButton;

	private void Start()
	{
		word = "";
		codeActions = new Dictionary<string, Action>();
		if (codes != null)
		{
			for (int i = 0; i < codes.Length; i++)
			{
				if (i == 0 && playButton != null)
				{
					codeActions[codes[i].ToLower()] = delegate
					{
						playButton.SetActive(true);
					};
				}
				else if (i == 1 && mazePlayButton != null)
				{
					codeActions[codes[i].ToLower()] = delegate
					{
						mazePlayButton.SetActive(true);
					};
				}
			}
		}
	}

	private void Update()
	{
		if (Input.inputString.Length > 0)
		{
			word += Input.inputString;
			if (word.Length > 32)
			{
				word = word.Substring(word.Length - 32);
			}
			string lower = word.ToLower();
			if (codeActions != null)
			{
				foreach (KeyValuePair<string, Action> codeAction in codeActions)
				{
					if (!string.IsNullOrEmpty(codeAction.Key) && lower.Contains(codeAction.Key))
					{
						codeAction.Value?.Invoke();
						word = "";
						break;
					}
				}
			}
		}
	}
}
