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
		SaveLoadSystem sls = SaveLoadSystem.Get();
		if (sls == null || sls.Data == null)
		{
			return;
		}
		PlayerData data = sls.Data;
		for (int i = 0; i < buttons.Length; i++)
		{
			ModeButton mb = buttons[i];
			if (mb == null || mb.buttonObject == null)
			{
				continue;
			}
			bool show = false;
			if (data.daldiPrimeUnlocked && !data.BeatDaldos)
			{
				if (mb.ButtonType == buttonType.AfterHours)
				{
					show = true;
				}
			}
			else
			{
				switch (mb.ButtonType)
				{
				case buttonType.Normal:
					show = true;
					break;
				case buttonType.AfterStory:
					show = data.modeData != null && data.modeData.Length != 0 && data.modeData[0] != null && data.modeData[0].beaten;
					break;
				case buttonType.Jazz:
					show = data.unlockedJazz;
					break;
				case buttonType.Prime:
					show = data.daldiPrimeUnlocked;
					break;
				}
			}
			if (show)
			{
				mb.buttonObject.SetActive(true);
			}
		}
	}
}
