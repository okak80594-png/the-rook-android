using TMPro;
using UnityEngine;

public class UpgradeMenuScript : MonoBehaviour
{
	public moneyManager mm;
	public PlayerScript ps;
	public GameControllerScript gc;
	public TMP_Text speedText;
	public TMP_Text multiText;
	public TMP_Text disText;
	public GameObject jane;
	public float storedCoins;
	public float Speed = 1f;
	public float multiplier = 1f;
	public float pickupDistance = 15f;

	private void Awake()
	{
	}

	public void Initalize()
	{
		if (jane != null)
		{
			jane.SetActive(true);
		}
		SaveLoadSystem sl = FindObjectOfType<SaveLoadSystem>();
		if (sl != null && sl.Data != null)
		{
			Speed = sl.Data.speed;
			multiplier = sl.Data.multiplier;
			pickupDistance = sl.Data.distance;
			if (disText != null) disText.text = (pickupDistance * 2f).ToString() + " coins";
			if (multiText != null) multiText.text = (multiplier * 100f).ToString() + " coins";
			if (speedText != null) speedText.text = (Speed * 40f).ToString() + " coins";
			UpdateValues();
		}
	}

	private void UpdateValues()
	{
		if (ps != null)
		{
			ps.SpeedMultiplier = Speed;
		}
		if (mm != null)
		{
			mm.updateCounter();
		}
		if (gc != null)
		{
			gc.pickupDistance = pickupDistance;
		}
		SaveLoadSystem sl = FindObjectOfType<SaveLoadSystem>();
		if (sl != null && sl.Data != null)
		{
			sl.Data.speed = Speed;
			sl.Data.multiplier = multiplier;
			sl.Data.distance = pickupDistance;
			if (mm != null)
			{
				sl.Data.coins = mm.money;
			}
			sl.Save("Save", true);
		}
	}

	public void buySpeed()
	{
		if (mm != null && mm.money >= Speed * 40f)
		{
			mm.money -= Speed * 40f;
			Speed += 0.125f;
			if (speedText != null)
			{
				speedText.text = (Speed * 40f).ToString() + " coins";
			}
			UpdateValues();
		}
	}

	public void buyMulti()
	{
		if (mm != null && mm.money >= multiplier * 100f)
		{
			mm.money -= multiplier * 100f;
			multiplier += 1f;
			if (multiText != null)
			{
				multiText.text = (multiplier * 100f).ToString() + " coins";
			}
			UpdateValues();
		}
	}

	public void buyDistance()
	{
		if (mm != null && mm.money >= pickupDistance * 2f)
		{
			mm.money -= pickupDistance * 2f;
			pickupDistance += 5f;
			if (disText != null)
			{
				disText.text = (pickupDistance * 2f).ToString() + " coins";
			}
			UpdateValues();
		}
	}

	public void sell()
	{
		if (mm != null)
		{
			mm.giveMon(storedCoins);
			storedCoins = 0f;
		}
	}

	public void Exit()
	{
		if (gc != null)
		{
			gc.UnpauseGame(gameObject);
			gc.learningActive = false;
		}
	}
}
