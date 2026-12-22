using System;
using UnityEngine;

[Serializable]
public class PlayerData
{
	[SerializeField]
	public string name;

	[SerializeField]
	public float time;

	[SerializeField]
	public string version;

	[SerializeField]
	[Header("Player Color")]
	public float playerColor_r;

	[SerializeField]
	public float playerColor_g;

	[SerializeField]
	public float playerColor_b;

	[SerializeField]
	[Header("progress")]
	public ModeData[] modeData;

	[SerializeField]
	public int EndlessHighScore;

	[SerializeField]
	public bool foundWaster;

	[SerializeField]
	public bool GotGameboy;

	[SerializeField]
	public bool[] objectasks;

	[SerializeField]
	public bool unlockedJazz;

	[SerializeField]
	public bool daldiPrimeUnlocked;

	[SerializeField]
	public bool BeatDaldos;

	[SerializeField]
	[Header("bart progress")]
	public int barts;

	[SerializeField]
	public int bartsPerClick;

	[SerializeField]
	public int bartsPerSecond;

	[Header("Jazztronauts")]
	[SerializeField]
	public float coins;

	[SerializeField]
	public float speed;

	[SerializeField]
	public float multiplier;

	[SerializeField]
	public float distance;

	[SerializeField]
	[Header("Settings")]
	public float mouseSensitivity;

	[SerializeField]
	public float sfx;

	[SerializeField]
	public float mus;

	[SerializeField]
	public bool jebus;

	[SerializeField]
	public bool bloodEffects;

	[SerializeField]
	public bool WalkSound;

	[SerializeField]
	public string endlessTrackPath;

	public PlayerData()
	{
		name = "student";
		version = "0.10";
		playerColor_r = 0.47843137f;
		playerColor_g = 0.7882353f;
		playerColor_b = 0.42352942f;
		modeData = new ModeData[8];
		for (int i = 0; i < modeData.Length; i++)
		{
			modeData[i] = new ModeData();
			modeData[i].beaten = true;
			modeData[i].rank = 0;
			modeData[i].takes = 0;
		}
		objectasks = new bool[6];
		for (int j = 0; j < objectasks.Length; j++)
		{
			objectasks[j] = true;
		}
		foundWaster = true;
		GotGameboy = true;
		unlockedJazz = true;
		daldiPrimeUnlocked = true;
		BeatDaldos = true;
		bartsPerClick = 1;
		speed = 1f;
		multiplier = 1f;
		distance = 15f;
		mouseSensitivity = 2f;
		bloodEffects = true;
		WalkSound = true;
		endlessTrackPath = "Default";
	}
}
