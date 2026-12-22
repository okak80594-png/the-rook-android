using System;
using UnityEngine;

public class UnlockModeScript : MonoBehaviour
{
	public enum buttonType
	{
		Normal = 0,
		AfterStory = 1,
		Jazz = 2,
		AfterHours = 3,
		Prime = 4
	}

	[Serializable]
	public class ModeButton
	{
		[SerializeField]
		public buttonType ButtonType;

		[SerializeField]
		public GameObject buttonObject;
	}

	public ModeButton[] buttons;

	private void Start()
	{
		if (buttons == null)
		{
			return;
		}
		for (int i = 0; i < buttons.Length; i++)
		{
			ModeButton mb = buttons[i];
			if (mb != null && mb.buttonObject != null)
			{
				mb.buttonObject.SetActive(true);
			}
		}
	}
}
